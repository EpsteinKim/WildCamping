using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Sunlight that comes back from the lit shore, wood and water to the things near the eye.
/// The ambient light of the scene knows only the sky over a flat dark earth. Against a low sun everything that faces the player is turned to the
/// other half, where in truth the sunlit trees and slopes behind the player shine, so hands, fish and rod went black. This adds that half for them alone.
/// Works only with Light Probe Groups chosen in HDRP.asset: with adaptive probe volumes all things share one ambient light. No probes are baked either way.
/// It is a share of the sun's own light: nothing remains of it at night.
/// In a wood what is held gets as little of the night's raised sky as the trunks beside it (Day.SkyInWood), or the hands shine there.
[DefaultExecutionOrder(90)]
public class Bounce : MonoBehaviour
{
    public Light sun;
    /// Things that stand about the camp. They must not be given a property block by anything else.
    public Renderer[] props;

    const float Pace = 0.25f; // seconds between updates; the sun moves slowly

    static readonly List<Renderer> held = new(), served = new();
    static readonly HashSet<Renderer> cloth = new(), gear = new(), dusky = new();
    static readonly Dictionary<Renderer, Fish> fishes = new();
    static bool fresh, serve = true; // serve: for props and food
    float boarded; SphericalHarmonicsL2 camped; // as last given to them

    /// What comes back from the ground and the things that a lantern in the hand lights. Its own light goes neither up nor back, and the hand over it was grey as stone.
    public static Color Lamp { get => lamp; set { fresh |= value != lamp; lamp = value; } }
    static Color lamp;
    int close; // how many of the held things are within reach

    MaterialPropertyBlock block;
    float wait;
    SphericalHarmonicsL2 given;
    float shared = 1, shaded, burnt = 1, heat, warmed, taken, dipped;
    float beside; // the same, with the fire to the side or behind: then a hand has a lit side and a dark one
    /// The same for the moon, which Day makes a wide patch meanwhile: under the coat below, a mirror, it stood on every pore of the hands as a white speck.
    public static float AtHearth { get; private set; }
    float reds, redden; // 0 to 1: hands held up between the eye and the hearth, by its light alone; and as last given
    Terrain ground;
    Campfire fire;
    Day hours;
    HDAdditionalLightData moonMore;
    float hearthsided; // by the fire at dusk, 0 to 1
    float mooned = 1; // the moon's part of `burnt`
    Lantern lantern;
    Angler angler;
    Transform caught;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { held.Clear(); served.Clear(); cloth.Clear(); gear.Clear(); dusky.Clear(); fishes.Clear(); lamp = default; serve = true; opened = AtHearth = 0; Arm.Open = 1; }

    /// For everything made while playing that is held before the eye. `dusk`: only by a fire at dusk, as `hearthside` goes; else it stays under the scene's own light.
    public static void On(Component thing, bool dusk = false)
    {
        dusky.RemoveWhere(r => !r);
        foreach (var r in thing.GetComponentsInChildren<Renderer>(true)) if (r is MeshRenderer or SkinnedMeshRenderer)
        {
            held.Add(r);
            if (dusk) dusky.Add(r);
            if (r.name is "sleeve" or "Shoulder" or "Yoke" or "jacket") cloth.Add(r);
            if (r.GetComponentInParent<RodModel>(true)) gear.Add(r);
            if (r.GetComponentInParent<Fish>(true) is { } fish) fishes[r] = fish;
        }
        fresh = true;
    }

    /// For food made while playing that lies by the fire: at dusk it has the light of the boards there, else the scene's own.
    public static void By(Component thing) { served.AddRange(thing.GetComponentsInChildren<Renderer>(true)); fresh = serve = true; }

    /// What is let go but stays in the world has the scene's light again, and its property block is free for its new owner.
    public static void Off(Component thing)
    {
        foreach (var r in thing.GetComponentsInChildren<Renderer>(true)) if (held.Remove(r))
        {
            r.SetPropertyBlock(null);
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
        }
    }

    void OnDisable() { foreach (var r in All()) r.lightProbeUsage = LightProbeUsage.BlendProbes; fresh = serve = true; }

    void LateUpdate()
    {
        if ((wait -= Time.deltaTime) > 0 && !fresh) return;
        wait = Pace;
        Refresh();
    }

    IEnumerable<Renderer> All()
    {
        held.RemoveAll(r => !r);
        served.RemoveAll(r => !r);
        foreach (var r in held) yield return r;
        foreach (var r in served) yield return r;
        foreach (var r in props) if (r) yield return r;
    }

    public void Refresh()
    {
        block ??= new MaterialPropertyBlock();
        if (!ground) (ground, fire, angler, lantern) = (GetComponent<Camper>().ground, GetComponent<Camper>().fire, GetComponent<Angler>(), GetComponent<Lantern>());
        if (!hours && (hours = FindAnyObjectByType<Day>())) moonMore = hours.moon.GetComponent<HDAdditionalLightData>();
        // In sixteenths, so that walking through a wood gives few new blocks.
        float wood = Mathf.Round(Woods.On(ground).Density(transform.position) * 16) / 16;
        // Under the crowns the lit slopes behind the player are hidden by trunks, and only flecks of the floor shine back.
        var toSun = sun.isActiveAndEnabled ? -sun.transform.forward : Vector3.down;
        var back = Returned(toSun, sun.intensity * Weather.Now.Shine, Nearness());
        // On a rock wall nothing sunlit shines on the hands from its shaded side.
        bool wall = TryGetComponent<Climber>(out var climber) && climber.Climbing;
        shaded = wall ? Mathf.MoveTowards(shaded, Physics.Raycast(transform.position + Vector3.up * 1.5f, toSun, 200) ? 1 : 0, 0.2f) : 0;
        var light = RenderSettings.ambientProbe + back * (Mathf.Lerp(1, 0.35f, wood) * (1 - shaded));
        // And the grey rock before them gives back sky and earth mixed: by the brown earth alone the wrist over the eye glowed orange.
        if (wall) light = Tinted(light, Vector3.one, 0.8f);
        // By day the blue of the sky comes through crowns and off brown needles as warm light; in the sky's own colour a hand in the wood was grey plaster.
        else light = Tinted(light, UnderCrowns, 0.8f * wood * Mathf.InverseLerp(2.2f, 1.2f, Day.Raise));
        // At dusk the crowns hide most of the sky that is still bright, and the hand shone chalk white before dark trunks; by night the raise alone is taken back.
        // On the open shore a little too: there the hand came out as bright as the brightest water.
        float open = Mathf.Lerp(1, 0.7f, Day.Twilight), under = Day.SkyInWood * Mathf.Lerp(1, 0.2f, Day.Twilight), plain = Mathf.Lerp(open, under, wood);
        Ask();
        held.RemoveAll(r => !r);
        // Slowly by the fire, or the hands would flicker against it.
        // But hands that have just come up have it at once: they stood black before the flames for two seconds.
        float gives = Firelight(out var from, out float kelvin);
        // And those that go down from a near lantern into the water must not keep for three seconds what was right beside it: they were black there.
        heat = Mathf.Lerp(heat, gives, !Application.isPlaying || heat < 0.4f * gives ? 1 : heat > 2 * gives ? 0.6f : 0.2f);
        var glow = Mathf.CorrelatedColorTemperatureToRGB(kelvin) * heat;
        // Once the dusk is gone nothing on the open water keeps the raise (Wet.hlsl takes it from boat and shingle): with it hand, sleeve and cork were cut out white before them.
        // Not beside a fire or with the lantern in the hand, which are measured against it; one that stands lights the arms itself. In eighths, for the flames flicker.
        float away = lamp == Color.black ? hearth ? 1 - Mathf.Round(Mathf.InverseLerp(5, 18, heat) * 8) / 8 : 1 : 0, sunk = Day.ToSun(Day.Clock).y;
        float deep = Mathf.InverseLerp(-0.14f, -0.19f, sunk) * away; // the sun 8 to 11 degrees down
        // The sky's share is taken from sunset on, as OpenNight takes it from the stones: in the dusk the hands had three times theirs and shone chalk white over a dark ground.
        float dim = Mathf.InverseLerp(0.01f, -0.035f, sunk) * away;
        float Shared(float pale) => Mathf.Lerp(Mathf.Lerp(open, Mathf.Min(open, Mathf.Max(0.24f, 2.2f / Day.Raise) * Mathf.Lerp(1, pale, Mathf.InverseLerp(-0.27f, -0.16f, sunk))), dim), under, wood);
        float share = Shared(0.5f); // skin is twice as pale as stone, and the twilight's own sky still strong
        float afar = Mathf.Lerp(Mathf.Lerp(open, Mathf.Min(open, 2.2f / Day.Raise), deep), under, wood); // what lies out on the water keeps more of it: float and fly must be found there
        float day = toSun.y > 0 && sun.isActiveAndEnabled ? Through(toSun, sun.intensity * Weather.Now.Shine).g : 0;
        float evening = Mathf.InverseLerp(-0.26f, -0.16f, Day.ToSun(Day.Clock).y);
        // The boards by the fire too: they lay lilac in the raised sky, amid moss and shavings that the flames made gold. And the food on the stone.
        // For themselves, only when their own light has moved: not for each flicker on the hands.
        float hearthlit = ByFire(fire ? fire.glow.transform.position + Vector3.right * 2 : default);
        if (serve || Mathf.Abs(hearthlit - boarded) > 0.05f || !Alike(light, camped))
        {
            (serve, boarded, camped) = (false, hearthlit, light);
            foreach (var r in props) if (r) Give(r, Hearthlit(light, ByFire(r.bounds.ClosestPoint(fire ? fire.glow.transform.position : default))));
            served.RemoveAll(r => !r);
            foreach (var r in served) Give(r, Hearthlit(RenderSettings.ambientProbe, ByFire(r.bounds.ClosestPoint(fire ? fire.glow.transform.position : default))));
        }
        float ByFire(Vector3 at)
        {
            if (!fire || !fire.glow.enabled) return 0;
            float lux = fire.glow.intensity / Mathf.Max(0.1f, (at - fire.glow.transform.position).sqrMagnitude), green = lux * Mathf.CorrelatedColorTemperatureToRGB(fire.glow.colorTemperature).g;
            return green / Mathf.Max(day + green, 1e-6f) * Mathf.InverseLerp(1, 8, lux) * evening;
        }
        reds = hearth ? glow.g / Mathf.Max(day + glow.g, 1e-6f) : 0;
        beside = reds * (1 - Before(fire ? fire.glow.transform.position : default));
        AtHearth = reds -= beside;
        FireBeside = beside;
        float bears = Bears(day, glow.g, beside);
        Held = bears;
        // The moon shines as fully on boards and shingle, but skin and cork throw back twice as much of it, and by an eye open for the night they were chalk: of what goes past `pale` an eighth of the stops is taken (at a sixth the hand was 0.6 stops over the boards, and grey). The dark end of the film makes twice as much of it: with 0.7 of them the hand was a black glove.
        const float pale = 0.28f;
        float moonlight = hours && hours.moon.isActiveAndEnabled ? hours.moon.intensity * moonMore.lightDimmer * 0.35f / Mathf.PI * opened : 0;
        mooned = Mathf.Lerp(1, Mathf.Pow(Mathf.Max(1, moonlight / pale), -1 / 8f), deep * (1 - wood));
        bears *= mooned;
        // Only the fish in the hands bears less: one in the brook has to be found. Within a second, or it would flash as it comes to hand and as it goes.
        var fishNow = angler.Sim != null ? angler.Caught : null; // the camp's checks never wake the angler
        if (caught != fishNow) (caught, taken) = (fishNow, 0);
        float was = taken;
        taken = Mathf.MoveTowards(taken, (angler.Holding || angler.Kneeling || angler.Keeping) && angler.Opened < 0.5f ? 1 : 0, Application.isPlaying ? 0.25f : 1);
        // A hand in the lake by the lantern was brighter than any stone beside it, and glowed: under water skin is taken down by the lamp's share of the light. Not the cloth, which is dark enough.
        bool dips = false;
        foreach (var r in held) if (r.name == "skin" && Seen(r) && r.GetComponentInParent<Arm>() is { Dived: true }) dips = true;
        float dry = dipped;
        dipped = Mathf.MoveTowards(dipped, dips ? 1 : 0, Application.isPlaying ? 0.25f : 1);
        fresh |= taken != was || dipped != dry;
        var middle = Hands();
        bool Within(Renderer r) => (r.bounds.center - middle).sqrMagnitude < 1.5f;
        int nearby = 0;
        foreach (var r in held) if (Within(r)) nearby++;
        fresh |= nearby != close; // the float comes in to the hand
        close = nearby;
        // Every block given makes the engine sort every tree again, so only for a difference one could see.
        if (!fresh && Mathf.Abs(share - shared) < 0.01f && Mathf.Abs(bears / burnt - 1) < 0.08f && Mathf.Abs(heat - warmed) <= 0.1f * Mathf.Max(heat, warmed, 0.3f) && Mathf.Abs(reds - redden) < 0.08f && Alike(light, given)) return;
        fresh = false;
        (given, shared, burnt, warmed, redden) = (light, share, bears, heat, reds);
        // The olive of the sleeve turned bottle green in the light that is right for skin. With skin's half of the twilight it was a black shape without folds, with all of it paler than the wet stones.
        SphericalHarmonicsL2 dusk = Paler(light, 1 - 0.4f * dim * Day.Twilight) * share, sleeve = Paler(light, 0.35f) * Shared(0.75f), near = default, warm = default;
        var bright = lamp / Day.Raise; // Day raises all light from round about by night, for the sky's sake: a lamp needs none of it, and burnt the hand to a yellow flat
        near.AddAmbientLight(bright * 0.5f);
        near.AddDirectionalLight(Vector3.down, bright, 0.5f);
        // The moonlit bank and water throw some back as they do by day (`back`): without it the sleeve's side away from the moon was a black hole. The raise is not for it.
        SphericalHarmonicsL2 moonback = default;
        if (moonlight > 0)
        {
            var moon = Returned(-hours.moon.transform.forward, hours.moon.intensity * moonMore.lightDimmer, Nearness()) * (2.2f * deep * (1 - wood) / Day.Raise);
            for (int c = 0; c < 3; c++) for (int i = 0; i < 9; i++) moonback[c, i] = moon[1, i] * hours.moon.color.linear[c]; // grey ground: by its earth brown the sleeve was olive under a blue moon
        }
        float wan = Mathf.Pow(mooned, Mathf.Lerp(1.6f, 0.8f, Mathf.InverseLerp(0.3f, 1, heat))); // skin alone is so pale; less off beside a lantern, whose pebbles are bright
        // Lit pebbles and the player's own face and coat: before the flames a hand was black. Half from all round, or the far side is given less than nothing, and what stood there turned blue.
        var thrown = glow / (Mathf.PI * Day.Raise);
        if (hearth) thrown *= Mathf.Lerp(2, 3.4f, reds); // the stones of the hearth itself, close under the hands: without it what is held beside the fire, and the backs of hands held out to it, were black shapes
        // On hands held out to it it comes level from the player's own face and coat, hardly from all round: the backs are lit, their sides, the wrists and the forearms less. They were one flat orange.
        var level = Vector3.Slerp(from, (Vector3.ProjectOnPlane(from, Vector3.up).normalized + Vector3.down * 0.15f).normalized, reds);
        warm.AddAmbientLight(thrown * Mathf.Lerp(0.05f, 0.015f, reds));
        warm.AddDirectionalLight(level, thrown * Mathf.Lerp(0.1f, 0.11f, reds), 0.5f);
        // Pebbles by a lantern that stands throw back a quarter of what falls on them. Skin is pale enough with the little above; the dark cloth, turned from the lamp, was a black shape.
        var clothes = warm;
        if (!hearth && lamp == Color.black)
        {
            clothes.AddAmbientLight(thrown * 0.02f);
            clothes.AddDirectionalLight(level, thrown * 0.25f, 0.5f);
            // A lantern at the feet lights a sleeve from below, and its upper side, which is what one sees, lay in an even light without a fold: there too the lit bank throws some up, aslant.
            // Wet cloth is a fifth to a half as bright as dry, in photographs too, but its folds show. Under water it was one flat black: there it has more from the lamp's side, which the lit water and bed spread round it.
            clothes.AddDirectionalLight((Vector3.up - Vector3.ProjectOnPlane(from, Vector3.up).normalized).normalized, thrown * Mathf.Lerp(0.5f, 1.2f, dipped), 0.5f);
            // An eye used to the lamp still sees olive: in the lamp's full orange the cloth was mustard.
            clothes = Tinted(clothes, new(0.98f, 1.05f, 0.5f), 0.4f);
        }
        Arm.Open = Mathf.Lerp(1, 0.35f, wood);
        // The picture keeps a thing's own colour in 8 bits. Turned down to 0.04 skin had so few steps left that it came out in yellow patches: before the hearth it keeps 0.15, and lets as much less of the fire through.
        // What of the fire falls on the backs from above is more by as much, and what comes back from the player half.
        float kept = Mathf.Max(bears, 0.15f * reds), lets = reds * bears / kept, half = 1 - 0.7f * (1 - bears / kept);
        // By a fire at dusk the raised sky, even without its violet, made plaster of the hands: beside the flames one sees that sky dimmer, and what it lights warm. Not by day, nor in deep night, when little of the sky is left.
        float hearthside = (reds + beside) * Mathf.InverseLerp(1, 8, heat) * evening;
        hearthsided = hearthside;
        // One lamp for all that is held: the sky dimmer and with less of its hue, and from the fire's side a warm light. On the skin alone it was an orange hand round a grey stick.
        lets *= 1 - 0.7f * hearthside; // what comes through made one wax of the hand's two sides, and where it is thick (`Facing`) a blue bruise
        SphericalHarmonicsL2 firelit = default;
        if (hearthside > 0)
        {
            var red = new Color(1.4f, 0.82f, 0.5f) * (dusk[1, 0] * 0.7f * hearthside);
            firelit.AddAmbientLight(red * 0.05f);
            firelit.AddDirectionalLight((fire.glow.transform.position - middle).normalized, red, 1);
        }
        float lampUnder = dipped * glow.g / Mathf.Max(day + glow.g, 1e-6f) * Mathf.InverseLerp(0.3f, 2, heat), sunken = Mathf.Lerp(1, 0.7f, lampUnder); // none by day and at dusk
        foreach (var r in held)
        {
            var own = cloth.Contains(r) ? sleeve : dusk;
            // An arm's own colour is turned down and the light from all round up by as much: only what comes straight from the sun is less.
            // So with the rod in it: the cork burnt white beside a hand that did not.
            bool arm = Arms(r) || gear.Contains(r);
            float keeps = r.name == "skin" ? kept : arm ? bears : 1, here = 1;
            if (fishes.TryGetValue(r, out var fish))
            {
                here = fish.transform == caught ? taken : 0;
                float shown = here * (1 - lampUnder); // what it bears less is for its gleam in the air; held under water it has none, and was lost against the bed
                own = Paler(light, 1) * Mathf.Lerp(plain, share, shown);
                fish.Firelit = (beside + reds) * here;
                fish.Bears = keeps = Mathf.Lerp(1, bears / mooned, shown); // it paints itself; dark as it is, it may have all of the moon
            }
            else if (!arm && !Within(r)) own = Paler(light, 1) * afar;
            own += moonback * (here * (r.name == "skin" ? 0.5f : 1));
            if (r.name == "skin") { keeps *= wan; own *= wan; keeps *= sunken; }
            if (arm || Within(r)) own = Hearthlit(own, hearthside * here) + firelit * here; // not the fish and flies far off
            own = (own + near + (cloth.Contains(r) ? clothes : warm) * (arm ? Mathf.Lerp(1, 0.8f, beside) * (r.name == "skin" ? half : 1) : here)) * (1 / keeps); // on hands beside the fire as much again as the flames gave made one flat orange of them
            if (dusky.Contains(r)) own = RenderSettings.ambientProbe * (1 - hearthside) + own * hearthside;
            Give(r, r.name == "skin" ? Facing(own * (1 / Arm.Open), 0.42f * lets) : own, arm ? keeps : 0, lets, arm || fish ? 0 : hearthside);
        }
    }

    /// What a thing held before the eye keeps of the light of sun and fire, as the gear in the hands does (Bears): Camper's roast fish takes it while it is eaten.
    public static float Held { get; private set; } = 1;
    /// The fire's share of the light when it lies behind or beside (AtHearth is then 0): what a thing held turned from it still takes of the fire.
    public static float FireBeside { get; private set; }

    static bool Arms(Renderer r) => r.name is "skin" or "sleeve" or "Shoulder" or "Yoke" or "jacket";

    /// Lux that the fire, or the lantern that stands beside the angler, throws on the nearer arm, and where what it lights throws some of that back from: beside the player and below.
    float Firelight(out Vector3 back, out float kelvin)
    {
        (back, kelvin, hearth) = (Vector3.down, 2000, false);
        float lux = 0;
        if (fire && fire.glow.enabled)
        {
            var at = fire.glow.transform.position;
            float near = Mathf.Infinity; // not 100: past ten metres the fire no longer grew dimmer, and out on the lake the hand was orange
            foreach (var r in held) if (Seen(r)) near = Mathf.Min(near, (r.bounds.ClosestPoint(at) - at).sqrMagnitude);
            (lux, back, kelvin, hearth) = (fire.glow.intensity / Mathf.Max(0.1f, near), Beside(at), fire.glow.colorTemperature, fire.glow.shadows != LightShadows.None);
        }
        if (!lantern) return lux;
        float lamp = 0;
        foreach (var r in held) if (r.name == "skin" && Seen(r)) lamp = Mathf.Max(lamp, lantern.Lux(r.bounds.center)); // at the hands: in the boat it stands close behind the jacket, and by the jacket's light the hands were turned down to brown
        if (lamp <= lux) return lux;
        (back, kelvin, hearth) = (Beside(lantern.flame.transform.position), lantern.beam.colorTemperature, false);
        return lamp;
    }
    bool hearth; // the light named by Firelight is the fire's, and casts shadows
    /// How nearly a hand stands between the eye and the fire: 1 held out to it, 0 with the fire to the side or behind.
    float Before(Vector3 at)
    {
        if (!Camera.main) return 0;
        var eye = Camera.main.transform.position;
        float most = 0;
        foreach (var r in held) if (r.name == "skin" && Seen(r)) most = Mathf.Max(most, Vector3.Dot((r.bounds.center - eye).normalized, (at - r.bounds.center).normalized));
        return Mathf.InverseLerp(0.65f, 0.85f, most);
    }
    Vector3 Hands()
    {
        var (sum, n) = (Vector3.zero, 0);
        foreach (var r in held) if (r.name == "skin" && Seen(r)) (sum, n) = (sum + r.bounds.center, n + 1);
        return n > 0 ? sum / n : transform.position;
    }
    static bool Seen(Renderer r) => Arms(r) && r.enabled && r.gameObject.activeInHierarchy;
    Vector3 Beside(Vector3 at) => (Vector3.ProjectOnPlane(transform.position - at, Vector3.up).normalized + Vector3.down).normalized;

    /// How much of the light of sun, fire and lantern an arm keeps. Among trees the camera opens for a dark floor, half of it in shade; skin in the sun came out up to six times brighter than
    /// white, sleeve and all, and by night the more beside a fire. The eye that looks sees it a stop or two over the floor: what goes past `most` counts half, stop by stop,
    /// and of a fire behind the hand next to nothing: its edge along a hand was a broken white line, where flesh glows red.
    static float Bears(float day, float fire, float beside)
    {
        const float skin = 0.35f / Mathf.PI, most = 0.7f;
        float lux = day + fire, over = Mathf.Max(1, lux * skin * opened / most);
        return (1 + Mathf.Lerp(0.5f, Mathf.Lerp(0.1f, 0.35f, beside), fire / Mathf.Max(lux, 1e-6f)) * Mathf.Log(over, 2)) / over;
    }

    /// What luminance is multiplied by on its way into the picture, as the camera has settled for now; 0 as long as it is not known.
    static float opened;
    static readonly PropertyInfo exposures = typeof(HDCamera).GetProperty("currentExposureTextures", BindingFlags.Instance | BindingFlags.NonPublic); // HDRP tells it to nobody
    static readonly FieldInfo current = exposures?.PropertyType.GetField("current", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    static readonly System.Action<AsyncGPUReadbackRequest> answer = r => { if (!r.hasError) opened = r.GetData<Vector2>()[0].x; };
    static void Ask()
    {
        if (Camera.main && current?.GetValue(exposures.GetValue(HDCamera.GetOrCreate(Camera.main))) is RTHandle { rt: { } rt }) AsyncGPUReadback.Request(rt, 0, TextureFormat.RGFloat, answer);
    }

    static readonly int BaseColour = Shader.PropertyToID("_BaseColor"), Smoothest = Shader.PropertyToID("_SmoothnessRemapMax"), Lets = Shader.PropertyToID("_TransmissionMask"), Coat = Shader.PropertyToID("_CoatMask"), Metal = Shader.PropertyToID("_MetallicRemapMax"), InHand = Shader.PropertyToID("_InHand");
    static readonly List<Material> looks = new();
    void Give(Renderer r, SphericalHarmonicsL2 light, float bears = 0, float lets = 0, float dull = -1)
    {
        r.GetPropertyBlock(block);
        Write(block, light);
        // Steel mirrors the raised sky, which no light given here reaches: at dusk the knife was deep blue in a warm hand. As far as `dull` goes it is lit as a grey thing instead.
        if (dull >= 0 && r.sharedMaterial && r.sharedMaterial.HasProperty(Metal)) block.SetFloat(Metal, r.sharedMaterial.GetFloat(Metal) * (1 - 0.7f * dull));
        block.SetFloat(InHand, held.Contains(r) && !dusky.Contains(r) ? 1 : 0); // Wet.hlsl takes the raised sky from all else
        r.SetPropertyBlock(block);
        if (bears > 0)
        {
            r.GetSharedMaterials(looks);
            float gleams = Mathf.InverseLerp(0.15f, 1, bears / mooned), red = 1 - 0.2f * (1 - mooned), blue = 1 + 0.1f * (1 - mooned); // the moon keeps its gleam, by which the form is read, and takes some of the red
            for (int i = 0; i < looks.Count; i++)
            {
                if (!looks[i] || !looks[i].HasProperty(Smoothest)) continue;
                var own = looks[i].GetColor(BaseColour);
                block.SetColor(BaseColour, new Color(own.r * bears * red, own.g * bears, own.b * bears * blue, own.a)); // the rods are drawn as glass is: with less alpha they were seen through
                block.SetFloat(Smoothest, looks[i].GetFloat(Smoothest) * gleams); // the gleam goes by no colour
                if (r.name == "skin")
                {
                    // Beside the fire skin is cream and not orange on a photograph (more blue than this, and its dark side was mauve), and shows its nails and creases by their gleam.
                    block.SetColor(BaseColour, new Color(own.r * bears * red, own.g * bears * (1 + 0.08f * beside + 0.12f * reds), own.b * bears * blue * (1 + 0.15f * beside + 0.25f * reds), own.a));
                    block.SetFloat(Smoothest, looks[i].GetFloat(Smoothest) * Mathf.Max(gleams, 0.5f * beside));
                    block.SetFloat(Lets, lets);
                    block.SetFloat(Coat, reds * (1 - hearthsided)); // none at dusk, when nothing is turned down yet and it drew a thin bright line round wrist and thumb. Else: under a coat HDRP reckons next to no mirror for the skin itself: the colour is turned down before the hearth, its mirror was not, and burnt every edge cream. Lit from the front the coat is lacquer
                }
                r.SetPropertyBlock(block, i);
            }
        }
        r.lightProbeUsage = LightProbeUsage.CustomProvided;
    }

    /// Day.cs raises the sky's light up to sixteenfold after sunset so that the ground can be read; raised so, its violet turned skin purple.
    /// What is held keeps the brightness and trades most of that hue, the more the higher the raise, for `White`: what looks white in the picture of a dusk. Plain grey light looks green there.
    static readonly Vector3 White = new(1.08f, 1, 0.88f);
    static SphericalHarmonicsL2 Paler(SphericalHarmonicsL2 sky, float most)
    {
        // Deep night is no violet dusk any more: warm light there made the hand orange.
        float night = Mathf.InverseLerp(4.5f, 9, Day.Raise) * (1 - Day.Twilight), pale = Mathf.InverseLerp(2.2f, 4, Day.Raise) * Mathf.Lerp(0.9f, 0.45f, night) * most;
        var white = Vector3.Lerp(White, Vector3.one, night);
        return Tinted(sky, white, pale);
    }

    /// Beside a fire at dusk: the sky dimmer to an eye that sees flames, and warm. In plain `White` skin was ashen, and fresh wood, dimmed to 0.42, looked olive before the flames.
    static SphericalHarmonicsL2 Hearthlit(SphericalHarmonicsL2 sky, float share) => Tinted(sky, new(1.25f, 0.94f, 0.73f), 0.8f * share) * Mathf.Lerp(1, 0.6f, share);

    static readonly Vector3 UnderCrowns = new(1.12f, 1, 0.68f);
    /// As bright, `share` of its hue traded for `white`.
    static SphericalHarmonicsL2 Tinted(SphericalHarmonicsL2 light, Vector3 white, float share)
    {
        for (int i = 0; i < 9; i++)
        {
            float grey = 0.2126f * light[0, i] + 0.7152f * light[1, i] + 0.0722f * light[2, i];
            for (int c = 0; c < 3; c++) light[c, i] = Mathf.Lerp(light[c, i], grey * white[c], share);
        }
        return light;
    }

    /// HDRP also lets the light from round about through a hand that lets the fire's through, as if it were all as thin as a web: a red glove.
    /// `through` is the red it lets by at the skin's least thickness (BodyBuilder); this takes away beforehand what comes from behind.
    static SphericalHarmonicsL2 Facing(SphericalHarmonicsL2 light, float through)
    {
        for (int i = 0; i < 9; i++) light[0, i] /= i is > 0 and < 4 ? 1 - through : 1 + through; // the three that turn over with the direction
        return light;
    }

    static bool Alike(in SphericalHarmonicsL2 a, in SphericalHarmonicsL2 b)
    {
        float most = 0, off = 0;
        for (int c = 0; c < 3; c++)
            for (int i = 0; i < 9; i++) { most = Mathf.Max(most, Mathf.Abs(b[c, i])); off = Mathf.Max(off, Mathf.Abs(a[c, i] - b[c, i])); }
        return off <= most * 0.01f;
    }

    // MaterialPropertyBlock.CopySHCoefficientArraysFrom writes arrays for instanced drawing, which a single renderer does not read.
    static readonly int[] A = { Shader.PropertyToID("unity_SHAr"), Shader.PropertyToID("unity_SHAg"), Shader.PropertyToID("unity_SHAb") }, B = { Shader.PropertyToID("unity_SHBr"), Shader.PropertyToID("unity_SHBg"), Shader.PropertyToID("unity_SHBb") };
    static readonly int C = Shader.PropertyToID("unity_SHC");

    public static void Write(MaterialPropertyBlock to, SphericalHarmonicsL2 l)
    {
        for (int c = 0; c < 3; c++)
        {
            to.SetVector(A[c], new Vector4(l[c, 3], l[c, 1], l[c, 2], l[c, 0] - l[c, 6]));
            to.SetVector(B[c], new Vector4(l[c, 4], l[c, 5], l[c, 6] * 3, l[c, 7]));
        }
        to.SetVector(C, new Vector4(l[0, 8], l[1, 8], l[2, 8], 1));
    }

    /// What the air leaves of the sun: it crosses some 38 times as much of it at the horizon as overhead.
    static Color Through(Vector3 toSun, float lux)
    {
        float degrees = Mathf.Asin(toSun.y) * Mathf.Rad2Deg, air = 1 / (toSun.y + 0.15f * Mathf.Pow(degrees + 3.885f, -1.253f));
        return new Color(Mathf.Exp(-0.15f * air), Mathf.Exp(-0.22f * air), Mathf.Exp(-0.36f * air)) * lux;
    }

    float Nearness() => transform.position.y > 12 ? 0 : Mathf.InverseLerp(60, 10, Ambience.Shore(transform.position, out _));

    /// `lake` is 1 at the water and 0 far from it.
    public static SphericalHarmonicsL2 Returned(Vector3 toSun, float lux, float lake)
    {
        var sum = new SphericalHarmonicsL2();
        float high = Mathf.Max(0, toSun.y);
        if (high <= 0) return sum;
        var light = Through(toSun, lux / Mathf.PI);
        var level = new Vector3(toSun.x, 0, toSun.z).normalized;
        // Upright things take a low sun full on, the ground a high one. The slopes of the basin and the wood fill what is seen that way to well above
        // the eye, and light goes to and fro between them more than once.
        var earth = new Color(0.2f, 0.17f, 0.12f) * (1.15f * (0.65f * Mathf.Sqrt(1 - high * high) + 0.35f * high));
        sum.AddDirectionalLight(Vector3.Slerp(Vector3.up * 0.7f - level, Vector3.down, high).normalized, light * earth, 1);
        // The lake is a rough mirror: the lower the sun, the more of it comes back from below.
        float mirror = 0.02f + 0.98f * Mathf.Pow(1 - high, 5);
        sum.AddDirectionalLight(new Vector3(toSun.x, -high, toSun.z), light * (0.5f * mirror * lake), 1);
        return sum;
    }
}
