using System;
using UnityEngine;
using UnityEngine.Rendering;

/// The lantern carried by its handle, swinging with the steps.
public class Lantern : Chore
{
    public Transform lantern;
    public Light flame;
    /// Lights the ground all round, evenly to some five metres (Spread); the flame's own light would burn out what is next to it and leave the rest black.
    public Light beam;

    /// For sound: taken up, put down, and the flame lit or put out.
    public event Action Took, SetDown;
    public event Action<bool> Lit;

    /// A wick burns at 2000 K, but an eye that has sat by it takes half of that for white: at 2000 a grey card on the ground came out brick red.
    public const float Kelvin = 2700;
    const float Standing = 2.3f, Carried = 0.06f, Burns = 62, InBoat = 7, OnPole = 24, Indoors = 9; // candela of white: with this colour the same lux as 3, 0.08, 80 and 9 gave at 2000 K
    /// The wick's light through a glass as clean as it is (Gear).
    static float Beam => Burns * Gear.Light;
    /// How far over the flame the beam is while the lantern stands: from the flame itself every pebble would shade the ground behind it.
    const float Over = 0.6f, OverIndoors = 0.3f;
    /// Under a roof the light goes up as well, and from lower: from where it lights the open ground it stood close before the tent's cloth, a white blot with a straight edge over it. From the flame itself it grazed the blanket, which looked like foil.
    public const float Up = 0.55f;
    /// In the open less of it, or arms that stand over it burn: with none above 22 degrees they were blue and black over orange pebbles.
    const float Open = 0.25f;
    public bool Roofed => !carried && !boat && Rain.Cover(lantern.position + Vector3.up * 0.3f) > 0;
    /// On the thwart behind the rower, in the boat's own space: it lights hands, hull and water and does not stand before the float.
    public static readonly Vector3 Aboard = new(0, 0.21f, -1.5f);

    /// Whoever leaves the camp in the afternoon or later leaves the lantern burning low, to find the way back by. It gathers no fish (Lamplight) and goes out at sunrise.
    public bool Low { get; private set; }
    const float Turned = 0.15f; // the share of its light that is left
    bool near, refused, tell; // tell: words of it wait for the dark. The player was at it; and put it out by hand this night, which holds

    [Serializable] struct State { public Vector3 at; public Quaternion turn; public bool lit, aboard, low; }

    bool carried, was;
    Stool stool;
    /// On the stick beside one's own seat.
    bool Hung => !carried && !boat && stool && stool.Holds(lantern.position, top);
    Pose? Hook => (stool || TryGetComponent(out stool)) ? stool.Hook(top) : null;
    /// On the pole at the bow, as long as somebody sits in the boat: left at the shore it stands on the thwart, where it can be reached.
    Pose? Pole => boat && boat.Crewed ? boat.Hook(top) : null;
    bool poled;
    Transform ashore; // what it belongs to while it is not in the boat
    Boat boat;
    Cubemap standing, inHand, roofed, dished;
    Grip grip;
    HandHold onHandle;
    float reach; // the hand on its way to the handle, 0 to 1; only then it is lifted
    LensFlareComponentSRP star;
    float held, top, swing, swingSpeed, roll, rollSpeed;
    Vector3 before, pace;

    public override bool Busy => carried;
    public override string Down => "E로";

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        ashore = lantern.parent;
        top = lantern.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.max.y;
        star = Star(flame.gameObject);
        foreach (var r in lantern.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => m && m.name.EndsWith("glass") ? glass ??= new Material(m) { name = "lantern glass" } : m);
        Gear.Changed += Rubbed;
        Rubbed();
        onHandle = new HandHold(lantern, new Vector3(0, top - 0.004f, 0), Vector3.right, new Vector3(0, 1, -0.3f), 0.004f);
    }

    Material glass;
    void OnDestroy() => Gear.Changed -= Rubbed;
    /// Smoked by many evenings, until it is rubbed clean.
    void Rubbed()
    {
        if (!this) { Gear.Changed -= Rubbed; return; } // of a world left behind, as in Angler.ShowGear
        if (glass) glass.SetColor("_BaseColor", Color.Lerp(new Color(0.03f, 0.018f, 0.008f, 0.42f), new Color(0.03f, 0.03f, 0.03f, 0.06f), 0.5f * Gear.Level(Gear.Thing.Lantern)));
        if (standing && spread == Gear.Light) return; // the four meshes took 10 to 14 ms at every thing made
        spread = Gear.Light;
        if (standing) { Pot.Discard(standing); Pot.Discard(inHand); Pot.Discard(roofed); Pot.Discard(dished); }
        (standing, inHand, roofed, dished) = (Spread(Slope, up: Open), Spread(Slope, back: 0), Spread(Slope, up: Up), Spread(Slope, up: Up, back: 0.12f)); // the brass dish on the pole keeps it from the rower, all but what the bow and the water give back
        Light(flame.enabled);
    }
    float spread; // the light the meshes were laid out for
    static float Slope => 0.2466f / Mathf.Pow(Gear.Light, 1 / 3f);

    /// By night a small flame is seen from far across the water, because the eye spreads it: drawn at its true size it was less than a pixel from the boat, and nobody could find back by it.
    static LensFlareComponentSRP Star(GameObject at)
    {
        LensFlareDataElementSRP Disc(float size, float bright, float soft) => new()
        {
            flareType = SRPLensFlareType.Circle, position = 0, uniformScale = size, localIntensity = bright, fallOff = soft, edgeOffset = 1, modulateByLightColor = false, tint = new Color(1, 0.36f, 0.1f), // linear
        };
        var data = ScriptableObject.CreateInstance<LensFlareDataSRP>();
        data.elements = new[] { Disc(0.14f, 2, 1), Disc(0.9f, 0.8f, 0.6f) };
        var made = at.TryGetComponent<LensFlareComponentSRP>(out var old) ? old : at.AddComponent<LensFlareComponentSRP>();
        (made.lensFlareData, made.useOcclusion, made.occlusionRadius, made.occlusionOffset, made.sampleCount, made.enabled) = (data, true, 0.1f, 0.2f, 8, false);
        made.distanceAttenuationCurve = made.scaleByDistanceCurve = AnimationCurve.Constant(0, 1, 1);
        return made;
    }

    /// From some ten metres on, where the flame itself begins to be too small, and after sunset only.
    void Shine()
    {
        Tell();
        float bright = flame.enabled && !carried ? Mathf.InverseLerp(10, 40, Vector3.Distance(eye.position, lantern.position)) * Mathf.InverseLerp(2.3f, 4, Day.Raise) : 0;
        star.intensity = 1.5f * bright;
        if (star.enabled != bright > 0) star.enabled = bright > 0;
    }

    void Start()
    {
        var first = new Pose(lantern.position, lantern.rotation);
        Save.Part("lantern", Keep, s =>
        {
            if (s.aboard && FindAnyObjectByType<Boat>() is { } b) { Board(b); Light(s.lit); return; }
            // Set down on the gravel in the plunge pool, which is gone since 2026-12-22, it would hang over deep water out of reach: back to the first camp.
            if (!camper.Within(s.at) || Brook.InPool(s.at) && !Physics.Raycast(s.at + Vector3.up * 0.1f, Vector3.down, 0.5f, ~0, QueryTriggerInteraction.Ignore)) (s.at, s.turn) = (first.position, first.rotation);
            if (carried) Drop(new Pose(s.at, s.turn)); else lantern.SetPositionAndRotation(s.at, s.turn);
            Low = s.low; // after Drop, which clears it with a flame that is out
            tell = Low && !Day.IsNight;
            Light(s.lit);
        }, s => { s.at = Land.At(s.at, camper.ground); return s; });
    }

    State Keep()
    {
        // Saved while carried, it stands where the player stood.
        var at = carried ? new Vector3(transform.position.x, camper.ground.SampleHeight(transform.position) + camper.ground.transform.position.y, transform.position.z) : lantern.position;
        return new State { aboard = carried ? Rower.Under : boat, at = at, turn = carried ? Quaternion.Euler(0, transform.eulerAngles.y, 0) : lantern.rotation, lit = aside?.lit ?? flame.enabled, low = aside?.low ?? Low };
    }

    void Light(bool on)
    {
        flame.enabled = on;
        flame.transform.GetChild(0).gameObject.SetActive(on);
        Low &= on && !carried && !boat;
        flame.intensity = (carried ? Carried : Standing) * (Low ? Turned : 1);
        flame.range = carried ? 1.5f : 7;
        beam.enabled = on;
        bool under = Roofed, hung = Hung || (poled = Pole != null); // hung up it lights the rod to its tip: from the ground none of it goes up
        Bounce.Lamp = on && carried ? Mathf.CorrelatedColorTemperatureToRGB(beam.colorTemperature) * 0.17f : Color.black; // by eye: at 0.31 the hand lost its shape
        beam.intensity = poled ? OnPole * Gear.Light * Gear.Shade : boat ? InBoat : (under ? Indoors : Beam) * (Low ? Turned : 1); // there the hands are close before it
        if (poled && Gear.Shade > 1) flame.intensity *= 0.3f; // behind the dish: it lit the boat's inside through the brass
        beam.cookie = carried ? inHand : poled && Gear.Shade > 1 ? dished : under || hung ? roofed : standing;
        beam.transform.SetPositionAndRotation(flame.transform.position + Vector3.up * (carried || poled ? 0 : under ? OverIndoors : Over), poled ? Quaternion.Euler(0, boat.transform.eulerAngles.y, 0) : Level);
        Tell();
    }

    /// The stick stands there now, or is about to be taken away.
    public void Settle() { if (!carried && (stool || TryGetComponent(out stool))) Light(flame.enabled); }
    public void Unhook()
    {
        if (!Hung) return;
        var at = lantern.position;
        at.y = camper.ground.SampleHeight(at) + camper.ground.transform.position.y;
        Drop(new Pose(at, lantern.rotation));
        SetDown?.Invoke();
    }

    (bool lit, bool low)? aside;
    /// Taken up to have its glass wiped (Making shows it in the hand): out, and gone from where it stood; then back as it was.
    public void Aside(bool taken)
    {
        if (taken == aside.HasValue) return;
        foreach (var r in lantern.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = taken;
        if (taken) { aside = (flame.enabled, Low); Light(false); return; }
        var was = aside.Value;
        (aside, Low) = (null, was.low);
        Light(was.lit);
    }

    static readonly int LanternId = Shader.PropertyToID("_Lantern"), FlameId = Shader.PropertyToID("_LanternFlame");
    /// For what throws its light back, and for its own tin (Wet.hlsl).
    void Tell()
    {
        Vector3 at = beam.transform.position, own = flame.transform.position;
        Shader.SetGlobalVector(LanternId, new Vector4(at.x, at.y, at.z, beam.enabled ? beam.intensity : 0));
        Shader.SetGlobalVector(FlameId, new Vector4(own.x, own.y, own.z, !flame.enabled ? 0 : Low ? 0.4f : 1));
        if (flame.enabled && eye) flame.transform.GetChild(0).rotation = Upright(own - eye.position);
    }

    /// The flame is a sheet: it stands upright and faces the eye.
    public static Quaternion Upright(Vector3 look) => Quaternion.LookRotation(Vector3.ProjectOnPlane(look, Vector3.up) + Vector3.forward * 1e-4f);

    Quaternion Level => Quaternion.Euler(0, transform.eulerAngles.y, 0);

    /// The share of the beam that goes each way: little down, so that the ground is as bright three metres off as at the foot, all of it out to the sides, and none up into the hand and the face.
    /// In the hand none goes back either, where the arm is close to it and the body stands.
    /// The campfire shares it: `level` is the slope downwards (sine) from which the share falls, as its power `fall` (3: the ground evenly lit, less: brighter towards the foot); its light goes up too, and falls the same way from the slope `up`.
    internal static Cubemap Spread(float level = 0.2466f, float fall = 3, float up = 0, float back = 1, float down = 1)
    {
        const int n = 64;
        var made = new Cubemap(n, TextureFormat.RGBAHalf, false) { name = "Light spread", wrapMode = TextureWrapMode.Clamp };
        var side = new Color[n * n];
        for (int f = 0; f < 6; f++)
        {
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) * 2 / n - 1, v = (j + 0.5f) * 2 / n - 1;
                    float rise = (f == 2 ? 1 : f == 3 ? -1 : -v) / Mathf.Sqrt(1 + u * u + v * v);
                    float share = Share(rise, level, fall, up) * Mathf.Lerp(1, down, Ease(0.15f, 0.7f, -rise));
                    if (back < 1) share *= Mathf.Lerp(1, back, Ease(0, 0.5f, (f == 5 ? 1 : f == 4 ? -1 : f == 0 ? u : f == 1 ? -u : f == 2 ? -v : v) / Mathf.Sqrt(1 + u * u + v * v)));
                    side[j * n + i] = new Color(share, share, share);
                }
            made.SetPixels(side, (CubemapFace)f);
        }
        made.Apply(false);
        return made;
    }

    static float Share(float rise, float level = 0.2466f, float fall = 3, float up = 0) => rise < 0 ? Mathf.Min(1, Mathf.Pow(level / -rise, fall)) : up > 0 ? Mathf.Min(1, Mathf.Pow(up / Mathf.Max(rise, 0.01f), fall)) : 1 - Ease(0, 0.37f, rise);

    /// Lux that it throws on something at `at` while it stands. In the hand its light goes neither up nor back to it.
    public float Lux(Vector3 at)
    {
        if (carried || !flame.enabled) return 0;
        Vector3 low = at - flame.transform.position, high = at - beam.transform.position;
        return flame.intensity / Mathf.Max(0.02f, low.sqrMagnitude) + beam.intensity * Share(high.normalized.y, Slope, up: beam.cookie == roofed || beam.cookie == dished ? Up : Open) / Mathf.Max(0.02f, high.sqrMagnitude);
    }

    void Board(Boat to)
    {
        Drop(new Pose(to.transform.TransformPoint(Aboard), to.transform.rotation));
        lantern.SetParent(to.transform, true);
        boat = to;
        Hang();
        Light(flame.enabled);
    }

    /// Plumb, whatever the boat does.
    void Hang() { if (Pole is { } hook) { lantern.SetPositionAndRotation(hook.position, hook.rotation); Tell(); } }

    void Drop(Pose at)
    {
        (carried, boat) = (false, null);
        lantern.SetParent(ashore, true);
        lantern.SetPositionAndRotation(at.position, at.rotation);
        foreach (var c in lantern.GetComponentsInChildren<Collider>()) c.enabled = true;
        Light(flame.enabled);
    }

    void Leave()
    {
        bool evening = Day.IsNight || Day.Hour > 14; // an afternoon at the water often lasts into the night
        if (!evening)
        {
            refused = false;
            if (Low) Light(false);
        }
        float away = Vector3.Distance(transform.position, lantern.position);
        if (away < 8) (near, tell) = (true, false);
        // Not as one leaves: those were the first words at the water, before how to cast, and spoke of a light behind the back that day still hides.
        if (tell && Day.IsNight && !(TryGetComponent<Angler>(out var angler) && angler.Engaged))
        {
            tell = false;
            if (Low) { Hint.Done("night"); Hint.Say("해가 졌다. 등불을 들고 물가로 오면 밤낚시를 할 수 있습니다. 돌아갈 때는 야영지에 켜 둔 등불을 보고 걸으세요"); } // the guide says the second half too
        }
        if (away < 12 || !near) return;
        near = false;
        if (!evening || refused || boat || flame.enabled || Vector3.Distance(lantern.position, camper.fire.transform.position) > 15) return;
        Low = tell = true;
        Light(true);
    }

    public override string Offer(CampSpot spot)
    {
        if (!carried) return Is(spot, CampSpot.Kind.Lantern) ? "E  등불 들기" : "";
        // Said for the first moments only; after that it would be in the way of the night.
        bool hook = !Into(spot) && Hook != null;
        return held > 5 && !Into(spot) && !hook ? "" : (Into(spot) ? (Into(spot).Hook(top) != null ? "E  뱃머리 장대에 등불 걸기" : "E  배에 등불 놓기") : hook ? "E  갈래 막대에 등불 걸기" : "E  등불 내려놓기") + "   왼쪽 버튼  " + (flame.enabled ? "끄기" : "켜기");
    }

    /// The boat one sits in or looks at.
    static Boat Into(CampSpot spot) => Rower.Under ? Rower.Under : Is(spot, CampSpot.Kind.Boat) ? spot.GetComponentInParent<Boat>() : null;

    public override void Use(CampSpot spot)
    {
        if (carried)
        {
            if (Into(spot) is { } into) { Board(into); SetDown?.Invoke(); return; }
            if (Hook is { } hook) { Drop(hook); SetDown?.Invoke(); return; }
            if (!Floor(out var at, out _)) { Hint.Say("여기에는 등불을 내려놓을 자리가 없습니다"); return; }
            Drop(new Pose(at, Quaternion.Euler(0, transform.eulerAngles.y, 0)));
            SetDown?.Invoke();
            return;
        }
        if (!Is(spot, CampSpot.Kind.Lantern)) return;
        (carried, boat) = (true, null);
        lantern.SetParent(ashore, true);
        held = reach = 0;
        foreach (var c in lantern.GetComponentsInChildren<Collider>()) c.enabled = false;
        grip = new Grip(lantern, eye);
        (before, swing, roll, swingSpeed, rollSpeed) = (transform.position, 0, 0, 0, 0);
        if (!flame.enabled) Lit?.Invoke(true);
        Light(true);
        Took?.Invoke();
    }

    public override void Tick(float dt, Press press)
    {
        bool click = press.hold && !was;
        was = press.hold;
        Shine();
        if (!carried)
        {
            if (boat && Pole != null != poled) Board(boat);
            if (poled && flame.enabled) Gear.Used(Gear.Thing.Bowlamp);
            Hang();
            Leave();
            return;
        }
        held += dt;
        reach = Mathf.Min(1, reach + dt / 0.6f);
        onHandle.Closed = reach;
        camper.Held[0] = onHandle;
        if (click && grip.There) { Light(!flame.enabled); Lit?.Invoke(flame.enabled); held = 0; refused = !flame.enabled; }

        // A pendulum pushed by every change of pace and by each step.
        var speed = dt > 0 ? (transform.position - before) / dt : Vector3.zero;
        before = transform.position;
        if (speed.sqrMagnitude > 400) speed = Vector3.zero; // moved at once, not walked
        var push = Quaternion.Inverse(transform.rotation) * Vector3.ClampMagnitude(speed - pace, 1.5f);
        pace = speed;
        float walk = Mathf.Min(1, new Vector2(speed.x, speed.z).magnitude / 4);
        swingSpeed += push.z * 70;
        rollSpeed += push.x * 70;
        for (float left = dt; left > 0; left -= 0.005f)
        {
            float h = Mathf.Min(left, 0.005f);
            swingSpeed += (-38 * swing - 1.8f * swingSpeed + walk * 110 * Mathf.Sin(Time.time * 11)) * h;
            rollSpeed += (-38 * roll - 1.8f * rollSpeed + walk * 90 * Mathf.Sin(Time.time * 5.5f)) * h;
            swing = Mathf.Clamp(swing + swingSpeed * h, -35, 35);
            roll = Mathf.Clamp(roll + rollSpeed * h, -35, 35);
        }
        var hang = grip.Plumb(0.8f) * Quaternion.Euler(swing, 20, roll);
        // Held out so far that one sees it hang from the hand, its flame at the lower edge of the view.
        if (reach >= 1) grip.Hold(dt, new Vector3(-0.35f, -0.1f, 0.52f) + hang * Vector3.down * top, hang, 0.8f);
        beam.transform.SetPositionAndRotation(flame.transform.position, Level); // it swings along, its light stays level
        // Its strength is meant for level ground. What rises before it stood in the full beam, and the pale sand of a path up a bank burnt.
        beam.intensity = Mathf.MoveTowards(beam.intensity, Beam * Mathf.Lerp(1, 0.5f, Mathf.InverseLerp(0.3f, 0.9f, Mathf.Max(Rise(-40), Rise(40)))), Beam * dt);
        Tell(); // after it has moved: a step's lag is more than the tubes' distance from the flame
    }

    /// Metres by which the ground three metres off is higher than here, `turn` degrees from straight ahead.
    float Rise(float turn) => camper.ground.SampleHeight(transform.position + Quaternion.Euler(0, transform.eulerAngles.y + turn, 0) * Vector3.forward * 3) - camper.ground.SampleHeight(transform.position);
}
