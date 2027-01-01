using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The turning sky: sun, moon, stars, mist, clouds, wind strength and exposure, all following one clock.
[DefaultExecutionOrder(-50)]
public class Day : MonoBehaviour
{
    /// Real minutes in one day, and the hour the game starts at.
    public const float Minutes = 90, Start = 17.7f;

    // With these the sun stands at Start exactly where the evening scene was built.
    const float Latitude = 42, SunTilt = 14.55f, MoonTilt = -8;
    // The moon runs ahead of midnight so that its path of light lies on the lake, seen from the camp, around midnight, and leaves the last hours before dawn to the stars.
    const float MoonSouth = 21;
    const float Moonlight = 1; // lux
    // Below this altitude the sun reaches neither the peaks nor the clouds, so the moon can take over the shadows unseen.
    const float Handover = -3;

    public Light sun, moon;
    public LocalVolumetricFog wisps;

    /// 0 to 24.
    public static float Hour => (float)(clock % 24);
    /// Hours since the first midnight.
    public static double Clock => clock;
    public static bool IsNight { get; private set; }
    /// 0 to 1: the mist over the lake before and after sunrise.
    public static float Mist { get; private set; }
    public static bool Misty { get; private set; }
    /// How many times over the sky's light is given, so that the ground can be read after sunset.
    public static float Raise { get; private set; } = 1;
    public static bool Skipping => skipLeft > 0;
    public static event Action Sunrise, Sunset;

    static double clock = Start, skipFrom, skipTo; // hours since the first midnight
    static float skipLeft, skipSeconds;

    static readonly Vector3 Pole = new(0, Mathf.Sin(Latitude * Mathf.Deg2Rad), Mathf.Cos(Latitude * Mathf.Deg2Rad)); // north is +z

    static readonly int NetId = Shader.PropertyToID("_LightNet"), MoonId = Shader.PropertyToID("_MoonLight"), OvercastId = Shader.PropertyToID("_Overcast"), GlowId = Shader.PropertyToID("_CloudGlow"), DuskId = Shader.PropertyToID("_CloudDusk"), DuskTakenId = Shader.PropertyToID("_DuskTaken"), HighId = Shader.PropertyToID("_HighSun");

    Wind wind;
    PhysicallyBasedSky sky;
    VolumetricClouds clouds;
    Fog fog;
    Exposure exposure;
    ColorAdjustments colours;
    Campfire fire;
    TextureCurve pure; // the same by how much colour it has
    TextureCurve fading; // how much of its colour a thing keeps (half: all of it), by its brightness
    float colourLeft = 1, golden;
    float clear; // 1 under a high sun in an open sky
    float seeing; // 0 in the dark, 1 within two or three metres of a good fire

    /// How much warm light reaches the eye, 0 (some 12 m from a fire) to 1 (within 2 or 3 m of a good one), on a log scale as the eye takes it.
    float Warmth()
    {
        if (!eye) return 0;
        if (!fire) fire = FindAnyObjectByType<Campfire>();
        float lux = 0;
        if (fire) lux += fire.Lit / Mathf.Max((fire.transform.position + Vector3.up * 0.3f - eye.position).sqrMagnitude, 0.25f);
        if (Lamplight.Lit is { } lamp && lamp.flame) lux += lamp.flame.intensity / Mathf.Max((lamp.flame.transform.position - eye.position).sqrMagnitude, 0.25f);
        return Mathf.Clamp01(Mathf.InverseLerp(Mathf.Log(7), Mathf.Log(120), Mathf.Log(Mathf.Max(lux, 1e-3f))));
    }
    IndirectLightingController bounce;
    /// 1 while the sun is gone and the sky still bright, 0 by day and in deep night.
    public static float Twilight { get; private set; }
    /// The share of the raised light of the sky that is left under trees, as trunks and leaves have it (Crowded in SkyShare.hlsl); 1 by day but for noon.
    public static float SkyInWood { get; private set; } = 1;
    /// 0 to 1: how far a full moon lights the ground, for what must stand out on water that it lights as well.
    public static float Moonlit { get; private set; }
    ShadowsMidtonesHighlights deep;
    CloudLayer veil;
    HDAdditionalLightData sunMore, moonMore;
    Transform eye;
    Angler angler;
    Color moonColour;
    float thick, clearView, hazeTop, glare, skyPeriod, brightness, darkest, toLight;

    /// Runs time forward to the next time it is `hour`, easing in and out over `seconds`.
    public static void SkipTo(float hour, float seconds = 8)
    {
        skipFrom = clock;
        skipTo = clock + Mathf.Repeat(hour - Hour, 24);
        skipLeft = skipSeconds = Mathf.Max(seconds, 0.01f);
    }

    /// How far the sky has turned since noon.
    public static Quaternion Turn(double hour) => Quaternion.AngleAxis((float)((hour - 12) % 24) * 15, Pole);

    static Vector3 South(float tilt) => new(0, Mathf.Cos((Latitude - tilt) * Mathf.Deg2Rad), -Mathf.Sin((Latitude - tilt) * Mathf.Deg2Rad));

    public static Vector3 ToSun(double hour) => Turn(hour) * South(SunTilt);
    static Vector3 ToMoon(double hour) => Turn(hour - MoonSouth + 12) * South(MoonTilt);

    static float Altitude(Vector3 to) => Mathf.Asin(to.y) * Mathf.Rad2Deg;
    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

    void Awake()
    {
        skipLeft = 0;
        Ambience.Hour = () => Hour;
        Save.Clock = () => clock;
        Wildlife.Hour = () => Hour;
        Show(Start);
    }

    // Not from Start(), because that name is taken by the hour the game starts at.
    void OnEnable() => Save.Part("day", () => clock, hours => { skipLeft = 0; Show(double.IsFinite(hours) && hours >= 0 ? hours : Start); });

    float pageSince; // when the page by night was opened

    void Update()
    {
        double now = clock + Time.deltaTime * 24 / (Minutes * 60);
        if (Skipping)
        {
            skipLeft -= Time.deltaTime;
            now = skipFrom + (skipTo - skipFrom) * Mathf.SmoothStep(1, 0, skipLeft / skipSeconds);
        }
        bool night = IsNight;
        Glasses.Tick(Time.deltaTime);
        Show(now);
        if (IsNight != night) (IsNight ? Sunset : Sunrise)?.Invoke();
    }

    /// Sets everything to a moment, given in hours since the first midnight.
    public void Show(double hours)
    {
        if (!wind) Find();
        clock = hours;
        float hour = Hour;
        if (!eye && Camera.main) eye = Camera.main.transform;
        var weather = Weather.Now = Weather.At(clock, eye ? Rain.Late(eye.position) : 0);
        Vector3 toSun = ToSun(clock), toMoon = ToMoon(clock);
        float height = Altitude(toSun);
        IsNight = height < 0;

        bool moonLeads = height < Handover;
        sun.color = Color.Lerp(Color.white, new Color(0.92f, 1, 1.25f), Ease(9, 3, height) * Ease(-5, 2, height)); // HDRP's air leaves the last sun red as a brick; on photographs rock turns gold first
        sun.transform.rotation = Quaternion.LookRotation(-toSun);
        sun.gameObject.SetActive(height > -19); // the end of twilight
        sun.shadows = moonLeads ? LightShadows.None : LightShadows.Soft;
        moon.transform.rotation = Quaternion.LookRotation(-toMoon, Pole);
        moon.gameObject.SetActive(height < 5 && toMoon.y > -0.02f);
        float lit = Moon.Lit(clock);
        // The air under closed cloud would glow in the moon's blue as on a clear night: this evens out what air makes of it, and leaves it grey.
        moon.color = Color.Lerp(moonColour, new Color(0.78f, 0.76f, 0.72f), weather.Cloud);
        moon.intensity = Moonlight * Ease(5, -6, height) * Moon.Light(lit); // as before at the half moon
        moonMore.moonPhase = 1 - (float)(Moon.Age(clock) / Moon.Month); // HDRP's turn round the month: 0 new, 0.5 full; counted backwards, a waxing moon is lit on its right
        // Dimmed for the ground only: above the clouds the sun shines on, and they stay bright with it.
        moonMore.lightDimmer = moonMore.volumetricDimmer = weather.Sun;
        // The raised light of the sky (Raise) drowned every shadow, and the night of the full moon looked like that of the new: on photographs its shadows are as sharp as the sun's. The sky grows brighter with it, by less than twice; Moon.Light stays, for fish see by it.
        float moonlit = Ease(0.5f, 1, lit) * Ease(3, 20, Altitude(toMoon)) * weather.Sun;
        Moonlit = moonlit * Ease(0, -12, height);
        moonMore.lightDimmer *= 1 + 2 * moonlit;
        // A low sun goes through closed cloud the long way and does not come out: a mountain side burned orange under a grey sky.
        float through = sunMore.lightDimmer = weather.Shine * (1 - 0.98f * Ease(25, 6, height) * Ease(0.3f, 0.7f, weather.Cloud));
        // HDRP does not know that mountains stand before a low sun: its red light filled every bit of mist in the valley, and the whole picture was one orange.
        sunMore.volumetricDimmer = through * Ease(-1, 6, height);
        // Even the hundredth part of the sun that comes through closed cloud would stand in smooth water as a white disc.
        // And the light that stands in for the stars around new moon has no disc to mirror.
        // From 0.4 on, where the lake has let go of it (WaterLighting.compute): spread as wide as below it lay on every slope that stands against the light, ten times brighter than the grass itself, and after the rain the hills burned white like snow.
        sunMore.affectSpecular = weather.Cloud < 0.4f;
        // Through closed cloud sun and moon are a wide pale patch: as points they lay on wet rock in white scraps like torn paper. (Their discs in the sky have a size of their own.)
        // Before it is shut off the sun's patch is spread until nothing of it is seen (80 is HDRP's roughest): over the clear brook it lay as a brown film, and hand and fish stood in milk.
        float wide = Mathf.Lerp(0.6f, 40, weather.Cloud * weather.Cloud);
        sunMore.angularDiameter = Mathf.Lerp(wide, 80, Ease(0.3f, 0.4f, weather.Cloud));
        sunMore.softnessScale = wide / sunMore.angularDiameter; // its shadows stay as they were
        // For hands held to the fire too, whose every pore had the moon in it, but only with the moon behind the eye: before it the lake became one pale sheet.
        float behind = eye ? Mathf.InverseLerp(0.2f, -0.3f, Vector3.Dot(Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized, toMoon)) : 0;
        moonMore.angularDiameter = Mathf.Lerp(1.3f, 40, Mathf.Max(weather.Cloud * weather.Cloud, Bounce.AtHearth * behind));
        moonMore.affectSpecular = weather.Sun > 0.02f && lit > 0.08f;
        float open = weather.Shine * Ease(8, 30, height);
        clear = weather.Shine * Ease(20, 35, height);
        Shader.SetGlobalFloat(NetId, open);
        Campfire.TellSun(sun);
        var shine = moon.color.linear * (moon.intensity * moonMore.lightDimmer * Ease(-0.02f, 0.05f, toMoon.y) / Mathf.PI);
        Shader.SetGlobalVector(MoonId, new Vector4(shine.r, shine.g, shine.b, Ease(-6, -12, height)));
        moon.shadows = moonLeads ? LightShadows.Soft : LightShadows.None;
        sky.spaceRotation.value = Turn(clock).eulerAngles;
        sky.updatePeriod.value = Skipping ? 0 : skyPeriod;

        // Mist gathers before dawn in a thin layer over the water and burns off once the sun is well up.
        float mist = Ease(2.5f, 4.6f, hour) * (1 - Ease(6.4f, 8.5f, hour));
        mist = Mathf.Max(mist, Tomorrow.Mist(clock)); // a still evening's mist on the water before a midge morning
        Mist = mist;
        float dark = Ease(2, -10, height);
        float evening = Ease(-5, 2, height) * Ease(22, 10, height) * (1 - weather.Cloud); // or morning: what the low sun does not reach is lit by the blue sky alone
        exposure.limitMin.value = Mathf.Lerp(darkest, -5, dark);
        // Under closed cloud a camera set for the land leaves the sky nearly white. Ours met so much sky and water at the lake that the stones at one's feet were black under a mid-grey sky.
        // Under a high sun it stays set for what the sun lights, however much sky is in the picture: closing for the sky, it made noon at the lake dimmer than the morning.
        // Photographs under closed cloud have a sky brighter than anything it lights, white paper too. Ours was drawn dimmer than the light it gave: the boat shone on a grey lake. So less light, and the eye open by as much: the land stays as it was and the sky turns pale.
        float closed = weather.Cloud * Ease(0, 12, height);
        exposure.limitMax.value = Mathf.Lerp(15 - 1.5f * clear - 2.8f * Ease(-5, 2, height) * Ease(30, 14, height), 11 - 0.5f * closed - 0.6f * weather.Wet, weather.Cloud * (1 - dark));
        // On an evening of rain a pale lake before a boat closed the eye until her wet boards, as well lit as at noon, were nearly black: it stays as open as at noon, and at the last half a stop less.
        exposure.limitMax.value -= weather.Wet * weather.Cloud * (1 - dark) * (0.7f * Ease(40, 21, height) + 0.4f * Ease(21, 5, height));
        // Towards evening too: with sky and lake before it the eye closed a stop and more further than over grass, and the shore was nearly black.
        // But the eye does not make good all that goes: under closed cloud 18:30 looked like 13:00. Half a stop darker, and bluer (colorFilter).
        float gloom = Ease(0.75f, 1, weather.Cloud) * Ease(14, 2, height) * (1 - dark);
        exposure.limitMax.value = Mathf.Min(exposure.limitMax.value, Mathf.Lerp(15, 7.7f + 2 * weather.Cloud + 0.5f * gloom, Ease(12, 4, height) * Ease(0.4f, 0.7f, weather.Cloud)));
        float twilight = Twilight = Ease(-1, -5, height) * Ease(-16, -9, height);
        // Sunlit mist is itself a lamp: it lights what stands in it from all sides, and it is bright.
        float glow = mist * (1 - weather.Cloud) * Ease(0, 10, height);
        // Under cloud half a stop more, but not over soaked ground: looked down at, wet wood was as pale as dry; `limitMax` holds the wet shore up against the sky instead.
        exposure.compensation.value = 0.5f * twilight - 0.5f * gloom + Mathf.Lerp(brightness + 0.3f * evening * Ease(4, 11, height) + 0.6f * Ease(20, 45, height) + 0.5f * mist + glow + 0.4f * weather.Cloud * (1 - weather.Wet), -0.5f + 0.4f * moonlit - 0.3f * (1 - lit) * (1 - weather.Cloud), dark);
        // When the sun comes out over soaked ground, dark wet rock in the shade opened the eye until all in the sun burned white: then more of the dark part of the picture is left out.
        exposure.histogramPercentages.Override(new Vector2(40 + 15 * weather.Wet * weather.Sun, 90));
        // Leaning over dark water to let a fish go, the eye must not open up for it: hands and sleeves in the sun would burn white. Standing again, it goes on at its own pace.
        // Nor does the eye close for a low sun before it: the pale yellow round it sank to brown, and the land to black.
        // Under a low sun nothing burns, and held it would leave them in the dark.
        // Over a page by night it stands still both ways: it closed for the paper, and the camp round it went black.
        // But for the first two seconds it may still open: opened straight after a bright sky, all round the page stayed black until it was shut.
        bool page = IsNight && Journal.Reading;
        if (!page) pageSince = Time.time;
        exposure.adaptationSpeedLightToDark.Override(page && Time.time - pageSince > 2 ? 0.001f : angler && angler.Kneeling ? Mathf.Lerp(1, 0.001f, Ease(3, 12, height)) : 1);
        exposure.adaptationSpeedDarkToLight.Override(page ? 0.001f : toLight);
        // With no moon, or one that stands behind the mountains, as under closed cloud: the way, the water's edge and the float must still be found.
        float moonless = 1 - Ease(2, 15, Altitude(toMoon)) * Ease(0, 0.3f, lit);
        // Keeps the ground readable under stars alone. A low sun lights whole mountainsides, and their glow fills the shade opposite; without it shade is black.
        bounce.indirectDiffuseLightingMultiplier.value = Raise = 1.1f + 0.4f * Ease(8, 28, height) * (1 - weather.Cloud) - 0.4f * clear + (8 + 7 * Mathf.Max(weather.Cloud, moonless)) * dark + 3 * twilight + 1.1f * Ease(28, 8, height) * (1 - dark) + 1.5f * glow;
        bounce.indirectDiffuseLightingMultiplier.value = Raise *= 1 - 0.35f * closed;
        SkyInWood = Mathf.Pow(Mathf.Clamp(2.2f / Raise, 0.24f, 1), 0.9f) * Mathf.Lerp(1, 0.6f, open);
        // Round sunset the light of HDRP's sky is violet (0.79 : 1 : 2.02 from above, 1.14 : 1 : 1.38 from the west), and all grey wood and stone was lilac; on photographs of that hour it is grey. Taken from what lies bare under the sky (OpenNight), not from the sky itself.
        Shader.SetGlobalVector(DuskTakenId, new Vector4(0.1f, 0, 0.28f) * (Ease(4, -0.5f, height) * Ease(-5, -1.5f, height) * (1 - weather.Cloud)));
        // Eyes lose colour in the dark, but not beside a fire or a burning lantern: the loss fades with the warm light that reaches the eye.
        float warm = Warmth();
        seeing = Application.isPlaying ? Mathf.MoveTowards(seeing, warm, Time.deltaTime / 1.5f) : warm;
        float grey = weather.Cloud * dark * Mathf.Clamp01(1 - 3 * seeing); // closed cloud leaves less colour still, but not in what a fire lights from some way off
        // Only what is dark loses its colour: taken from the whole picture, it made a fire white with a pink rim from some metres off and in its first seconds.
        // The shade of an evening too: grass in it was emerald. And the blue hour: grey stones were cobalt, red to blue 0.18; photographs taken after sunset have 0.6 to 1, the eye takes the blue back.
        float left = 1 - 0.3f * dark * (1 - seeing) - 0.15f * grey - 0.4f * evening * (1 - dark) - 0.35f * Ease(-1, -6, height) * Ease(-16, -9, height) * (1 - weather.Cloud);
        // From the middle of the afternoon to sunset only the shade loses it, and what the sun lights gains some. Photographs of a low sun show grass, stone and bark no darker than ours but a third to a half more colourful: sunlit grass had lost its green with the shade, stones were cream.
        float gold = Ease(42, 20, height) * Ease(-1, 3, height) * (1 - weather.Cloud);
        if (Mathf.Abs(left - colourLeft) > 0.005f || Mathf.Abs(gold - golden) > 0.02f)
        {
            (colourLeft, golden) = (left, gold); // each change draws the curve anew
            // Not the pure paint of a float, nor a flame: with half its colour the orange float was salmon pink at dusk.
            pure.MoveKey(2, new Keyframe(0.94f, Mathf.Min(1, 0.5f / left), 0, 0));
            pure.MoveKey(3, new Keyframe(1, Mathf.Min(1, 0.5f / left), 0, 0));
            fading.MoveKey(0, new Keyframe(0, left / 2, 0, 0));
            fading.MoveKey(1, new Keyframe(Mathf.Lerp(0.12f, 0.08f, gold), left / 2, 0, 0));
            fading.MoveKey(2, new Keyframe(Mathf.Lerp(0.45f, 0.32f, gold), 0.5f + 0.1f * gold, 0, 0));
        }
        colours.saturation.value = -10 * weather.Cloud * (1 - dark); // under cloud no glare washes the green out: in photographs it is deeper than in the sun

        // The grey of closed cloud by day (Overcast) gives way to the night's over an hour, with all that keeps the night from being brown: with the sun 4 degrees down half of it was the night's, and the land went from grey to ink blue in half an hour and back again.
        float late = Ease(-4, -17, height), shut = weather.Cloud * (1 - late);
        colours.colorFilter.value = Glasses.Tint * Color.Lerp(Color.white, new Color(0.94f, 0.98f, 1.02f), weather.Cloud * late)
            * Color.Lerp(Color.white, new Color(0.94f, 0.985f, 1.05f), gloom)
            * Color.Lerp(Color.white, new Color(0.9f, 1, 1.12f), grey * late) // HDRP's closed cloud lights the ground brown
            * Color.Lerp(Color.white, new Color(1.07f, 1, 0.95f), Ease(0.5f, -3, height) * Ease(-6.2f, -4, height) * (1 - weather.Cloud)) // the first quarter of an hour after sunset is its bluest: grass and paths were turquoise; (1.2, 0.97, 0.88) made them pink
            * Color.Lerp(Color.white, new Color(0.94f, 0.99f, 1.085f), twilight * (1 - shut)); // HDRP's twilight, without the ozone that makes the real one blue, is brown
        // Low over the horizon the air takes the blue out of starlight, and HDRP has no glow of the air itself to make up for it: sky and lake were brown as over a town.
        sky.alphaSaturation.Override(1 - moonless * dark);
        // Eyes used to the dark find shapes where a film shows black: the deepest shade by night is lifted, what fire and moon light is not.
        // Not in the evening: lifted there, nothing under trees and behind stems was dark any more (its darkest twentieth 45 of 255, on photographs 18).
        deep.shadows.value = new Vector4(1, 1, 1, 0.2f * dark);
        mist *= 1 - weather.Cloud;
        // Under a high sun a thin haze reaches far up, so that distant ranges turn blue; low sun keeps its glow near the water.
        float high = Ease(15, 40, height), view = Mathf.Lerp(clearView, 5000 + 3000 * clear, high);
        fog.meanFreePath.value = view * Mathf.Pow(130 / view, mist) * Mathf.Lerp(1, 0.6f, weather.Rain);
        float early = Mathf.Min(1, 2 * mist) * Ease(3, -1, height) * Ease(-17, -12, height); // mist before sunrise, from the first dawn on
        // Light bounces many times inside real mist; HDRP counts one bounce, so thick mist comes out grey without this.
        fog.tint.value = fog.albedo.value = wisps.parameters.albedo = Color.Lerp(Color.white, new Color(0.72f, 0.84f, 1), Mathf.Max(high, 0.35f * mist, evening)) * (1 + 0.9f * mist)
            * Color.Lerp(Color.white, new Color(0.8f, 1.15f, 1.02f), early); // a little blue against the first warm light; and before it HDRP's sky lacks green, and the mist was mauve
        // Before sunrise it shines alike to all sides: the red low in the east, which the mountains hide, coloured the mist on that side pink.
        fog.anisotropy.value = Mathf.Lerp(Mathf.Lerp(glare, 0.1f, high), 0.15f, mist) * (1 - early);
        fog.maximumHeight.value = Mathf.Lerp(Mathf.Lerp(hazeTop, 6000, high), 100, mist);
        wisps.gameObject.SetActive(Misty = mist > 0.02f);
        wisps.parameters.meanFreePath = 35 / Mathf.Max(mist, 0.02f);

        // Cover drifts over hours between nearly clear and broken cloud.
        clouds.shapeFactor.value = 0.95f - 0.06f * Ease(0.45f, 0.8f, Mathf.PerlinNoise((float)(clock / 5 % 256), 3.3f));
        Overcast(weather, dark, late, shut, height, evening);

        // Calm before dawn, strongest in mid afternoon, never quite steady.
        float daily = 3.78f + 1.82f * Mathf.Cos((hour - 14.5f) * 15 * Mathf.Deg2Rad);
        wind.Blow(daily * (0.8f + 0.4f * Mathf.PerlinNoise((float)(clock * 1.3 % 256), 7.7f)) * weather.Wind);
    }

    void Overcast(Weather.Sky weather, float dark, float late, float shut, float height, float evening)
    {
        clouds.shapeFactor.value = Mathf.Lerp(clouds.shapeFactor.value, 0.45f + 0.18f * dark, weather.Cloud);
        // A closed deck by night has no light and shade to show it, only thicker and thinner places. What else tells it from a clear sky is that it hides the peaks, though never the place where one stands.
        clouds.bottomAltitude.Override(Mathf.Lerp(2200, eye ? Mathf.Max(500, eye.position.y + 350) : 500, weather.Cloud * dark));
        clouds.erosionOcclusion.Override(Mathf.Lerp(0.1f, 1, weather.Cloud * dark));
        // Under a high sun denser and less lit through: white where the sun is on them, grey beneath, with an edge. They were flat lilac smears.
        clouds.densityMultiplier.value = Mathf.Lerp(thick + 0.5f * clear, 0.6f, weather.Cloud);
        clouds.multiScattering.Override(0.5f - 0.25f * clear);
        clouds.ambientLightProbeDimmer.Override(1 - 0.35f * clear);
        // By day closed cloud is lit from above (Assets/Shaders/VolumetricCloudsTrace.compute), and the air under it has little colour of its own.
        // By night it is HDRP's, lit by the moon and the land, brown without this.
        clouds.scatteringTint.value = Color.Lerp(Color.black, new Color(0.42f, 0.2f, 0), weather.Cloud * late);
        Shader.SetGlobalFloat(OvercastId, shut);
        Shader.SetGlobalFloat(GlowId, 0.0065f * weather.Cloud * dark);
        Shader.SetGlobalFloat(DuskId, Ease(4, -1, height) * Ease(-16, -9, height) * (1 - weather.Cloud)); // until the moon lights them: a quarter of an hour after sunset they were ink blue
        sky.colorSaturation.Override(1 - 0.8f * shut);
        // HDRP lets the sun shine into the air under closed cloud: a white glow hung in the rain where the sun would stand. Now only a wide faint brightening is left.
        // The sky's tables are made anew at each change, so it changes in steps.
        sky.aerosolAnisotropy.Override(0.8f - 0.1f * Mathf.Round(3 * weather.Cloud));
        // The land all round lies in the shade of the cloud. HDRP lets the sun shine on it, and it lit the boulders from below.
        // Under a high sun pale gravel and rock throw much light back: without it a shaded side by the hearth was five stops under the sunlit one, on photographs it is three to four.
        var land = Color.Lerp(new Color(0.12f, 0.1f, 0.09f), new Color(0.21f, 0.18f, 0.155f), Mathf.Round(4 * Ease(8, 28, height)) / 4);
        // After sunset HDRP's land glows in the last red light and its sky is violet nearly down to the ground: grey stones and needles were pink. In a real dusk the high sky alone lights them, and it is blue.
        float after = Ease(-16, -9, height) * Ease(4, -2, height) * (1 - weather.Cloud);
        // In a clear evening the floor of the valley lies in the shade and throws back the blue of the sky. HDRP's plain lies in the full red sun: it lit all that stands, in the shade too, and the whole world was one brown.
        float shade = Mathf.Round(8 * evening) / 8;
        land = Color.Lerp(land, new Color(0.05f, 0.072f, 0.12f), shade);
        // Its dust glowed tan a third of the way round the sky from the sun, and over every far slope.
        sky.aerosolTint.Override(Color.Lerp(new Color(0.9f, 0.9f, 0.9f), new Color(0.6f, 0.76f, 1), shade));
        land = Color.Lerp(land, new Color(0.05f, 0.1f, 0.12f), Mathf.Round(4 * after) / 4);
        // HDRP's plain lies in the full sun under any cloud: an hour before the rain more light came from below than from the sky, and orange. It is given what comes through, and the grey sky's own.
        float shaded = Mathf.Round(8 * Mathf.Log(0.05f + 0.95f * weather.Shine, 0.05f)) / 8;
        sky.groundTint.Override(Color.Lerp(land, land * Mathf.Pow(0.05f, shaded), 1 - late));
        // The thin cloud is painted again whenever it changes, so it changes in steps.
        // Overhead a real twilight is blue however red the sun, and so is the shade; HDRP's sky is brown there. Near the horizon it keeps its fire.
        float low = Ease(-16, -9, height) * Ease(16, 2, height) * (1 - weather.Cloud);
        // Under a high sun the real sky is brighter than the land and pales towards the hills; HDRP's was slate blue down to the ridges, darker than rock in the sun.
        Shader.SetGlobalFloat(HighId, clear);
        // Three quarters of the light on level ground come from the lower sky: with the top alone made blue, HDRP's red and blue without green between them lit shingle violet.
        sky.horizonTint.Override(Color.Lerp(Color.Lerp(Color.white, new Color(4, 3.5f, 2.8f), clear), new Color(0.79f, 1.05f, 0.9f), low));
        sky.zenithTint.Override(Color.Lerp(Color.Lerp(Color.Lerp(Color.white, new Color(1.05f, 1.2f, 1.4f), clear), new Color(0.5f, 1.1f, 1.1f), low), new Color(0.32f, 1.05f, 1.8f), after));
        sky.horizonZenithShift.Override(-0.25f * clear - 0.35f * after);
        if (!veil) return;
        // A real veil of thin cloud glows near a low sun only; HDRP's is lit alike on every side, and at dawn the whole land stood in orange light.
        veil.layerA.tint.Override(Color.Lerp(Color.white, new Color(0.08f, 0.25f, 1), low));
        veil.opacity.value = Mathf.Round(weather.High * (1 - weather.Cloud) * 28) / 40;
    }

    void Find()
    {
        wind = FindAnyObjectByType<Wind>();
        angler = FindAnyObjectByType<Angler>();
        if (FindAnyObjectByType<Rain>() is { } rain) rain.Tell();
        var profile = wind.GetComponent<Volume>().profile;
        profile.TryGet(out sky);
        profile.TryGet(out clouds);
        profile.TryGet(out fog);
        profile.TryGet(out exposure);
        profile.TryGet(out colours);
        profile.TryGet(out bounce);
        if (!profile.TryGet(out deep)) deep = profile.Add<ShadowsMidtonesHighlights>();
        deep.shadows.overrideState = true;
        if (!profile.TryGet(out ColorCurves curves)) curves = profile.Add<ColorCurves>();
        curves.satVsSat.Override(pure = new TextureCurve(new[] { new Keyframe(0, 0.5f, 0, 0), new Keyframe(0.8f, 0.5f, 0, 0), new Keyframe(0.94f, 0.5f, 0, 0), new Keyframe(1, 0.5f, 0, 0) }, 0.5f, false, new Vector2(0, 1)));
        curves.lumVsSat.Override(fading = new TextureCurve(new[] { new Keyframe(0, 0.5f, 0, 0), new Keyframe(0.12f, 0.5f, 0, 0), new Keyframe(0.45f, 0.5f, 0, 0), new Keyframe(1, 0.5f, 0, 0) }, 0.5f, false, new Vector2(0, 1)));
        deep.shadowsStart.Override(0);
        deep.shadowsEnd.Override(0.05f);
        clearView = fog.meanFreePath.value;
        hazeTop = fog.maximumHeight.value;
        glare = fog.anisotropy.value;
        skyPeriod = sky.updatePeriod.value;
        brightness = exposure.compensation.value;
        darkest = exposure.limitMin.value;
        toLight = exposure.adaptationSpeedDarkToLight.value;
        profile.TryGet(out veil);
        moonColour = moon.color;
        thick = clouds.densityMultiplier.value;
        sunMore = sun.GetComponent<HDAdditionalLightData>();
        (sunMore.flareSize, sunMore.flareFalloff) = (1.5f, 8); // HDRP's glare, as bright as the disc, burned a white hole four degrees wide into the evening sky
        moonMore = moon.GetComponent<HDAdditionalLightData>();
    }
}
