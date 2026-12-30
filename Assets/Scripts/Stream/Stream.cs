using UnityEngine;
using UnityEngine.Rendering;

/// The stream and the fall while the game runs: how much water comes down, the light on it, what flies about in the air, and how it sounds.
/// Falling water is drawn without renderers, so the GPU drawer's list never changes because of it.
[DefaultExecutionOrder(-30)] // after Day and Rain
public class Stream : MonoBehaviour
{
    public Mesh sheets, farSheets;
    public Material sheet, air;
    /// Stones in the water, for Brook.
    public Vector3[] rocks;
    /// How high its pools stand, for Brook too.
    public Vector2[] pools;
    public AudioClip roar, rumble, cave, trickle, rush;

    /// How much water runs: 0.85 in dry weather, up to 1.8 during and after steady rain.
    public static float Flow { get; private set; } = 0.85f;
    /// How coloured the water runs after rain, 0 to 1 (Spate.At).
    public static float Muddy { get; private set; }
    /// 1 with feet just out of the water, 0 once they have dried.
    public static float Damp { get; private set; }

    const float Close = 260, Mid = 700;
    const float High = Brook.Lip - Brook.Floor;
    /// Metres below the lip where most of the water strikes a step in the wall.
    public const float Strike = 13.3f;

    static readonly int BrookId = Shader.PropertyToID("_Brook"), FootId = Shader.PropertyToID("_FallFoot"), RightId = Shader.PropertyToID("_FallRight"), FaceId = Shader.PropertyToID("_FallFace"),
        SunId = Shader.PropertyToID("_FallSun"), WayId = Shader.PropertyToID("_FallWay"), ShadeId = Shader.PropertyToID("_FallShade"), WindId = Shader.PropertyToID("_FallWind"), SunLight = Shader.PropertyToID("_SunLight");

    static Wildlife life;
    readonly Material[] kinds = new Material[4];
    readonly Vector3[] lit = new Vector3[3];
    Vector3 foot, shade = Vector3.one, shadeNow = Vector3.one;
    Transform eye, feet;
    Day day;
    Bounds bounds;
    AudioSource near, far, behind, quiet, quick;
    float look, time, run, calm;
    int turn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { Flow = 0.85f; Muddy = 0; Damp = 0; life = null; }

    void Awake() => (Brook.Rocks, Brook.Pools) = (rocks, pools);

    void Start()
    {
        eye = Camera.main.transform;
        feet = eye.root;
        day = FindAnyObjectByType<Day>();
        life = FindAnyObjectByType<Wildlife>();
        foot = new Vector3(Brook.Foot.x, Brook.Floor, Brook.Foot.y);
        Vector3 right = new(Brook.Right.x, 0, Brook.Right.y), face = new(Brook.Face.x, 0, Brook.Face.y);
        Shader.SetGlobalVector(FootId, new Vector4(foot.x, foot.y, foot.z, High));
        Shader.SetGlobalVector(RightId, new Vector4(right.x, 0, right.z, Strike));
        Shader.SetGlobalVector(FaceId, new Vector4(face.x, 0, face.z, Brook.Landing));
        for (int i = 0; i < kinds.Length; i++) { kinds[i] = new Material(air); kinds[i].SetFloat("_Kind", i); kinds[i].SetFloat("_Mark", i == 2 ? 0 : 2); }
        for (int i = 0; i < 3; i++) lit[i] = foot + face * (Brook.Landing + 1.5f) + Vector3.up * (High * (1 - i * 0.5f) + (i == 2 ? 1.5f : -1));
        bounds = new Bounds(foot + face * 8 + Vector3.up * High * 0.5f, new Vector3(46, High + 14, 46));

        near = Voices.Source("Fall", transform, roar, 4000);
        far = Voices.Source("Fall from afar", transform, rumble, 4000);
        behind = Voices.Source("Behind the fall", transform, cave, 4000);
        quiet = Voices.Source("Stream", transform, trickle, 2.2f);
        quick = Voices.Source("Stream over a step", transform, rush, 2.6f);
        near.transform.position = far.transform.position = foot + face * Brook.Landing + Vector3.up * 4;
        behind.transform.position = foot + face * 3 + Vector3.up * 9;
        Light(true);
    }

    void OnDestroy() { foreach (var k in kinds) Destroy(k); }

    void Update()
    {
        var sky = Weather.Now;
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        // Rain reaches the stream slowly and runs off for hours; Puddles fill and drain at the same pace.
        // The side streams keep it up and brown for a day and more after the rain (Spate).
        Muddy = Spate.At(Save.Clock());
        Flow = 0.85f + Mathf.Max(0.7f * sky.Puddles, 0.6f * Muddy) + 0.25f * sky.Rain;
        time += dt;
        run += dt * Flow; // what drifts on it is quicker after rain too
        float a = Wind.Heading * Mathf.Deg2Rad, blow = Wind.Force * 0.3f;
        Shader.SetGlobalVector(BrookId, new Vector4(Flow, time, run, Muddy));
        Shader.SetGlobalVector(WindId, new Vector4(Mathf.Cos(a), Mathf.Sin(a)) * blow);

        Wade(dt);
        float away = Vector3.Distance(eye.position, bounds.center);
        if ((look -= dt) < 0) { look = 0.12f; Light(false); Nearest(); }
        shadeNow = Vector3.Lerp(shadeNow, shade, 1 - Mathf.Exp(-2.5f * dt));
        Shader.SetGlobalVector(ShadeId, shadeNow);
        Draw(away);
        Sound(away, sky);
    }

    void Draw(float away)
    {
        var mesh = away < Close ? sheets : farSheets;
        Graphics.RenderMesh(new RenderParams(sheet) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off }, mesh, 0, Matrix4x4.identity);
        void Fly(int kind, int count) =>
            Graphics.RenderPrimitives(new RenderParams(kinds[kind]) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off }, MeshTopology.Triangles, 6, count);
        if (away < Close) { Fly(1, 1500); Fly(3, 1200); }
        if (away < Mid) Fly(2, away < Close ? 30 : 16);
    }

    /// The light on white water: the sun, or the moon once it leads, and whether the rock keeps it off. One ray at a time.
    void Light(bool all)
    {
        var sun = Shader.GetGlobalVector(SunLight);
        sun.w = 1; // the sun, not the moon: Fall.shader dims by night only
        Vector3 way = -day.sun.transform.forward;
        var moon = day.moon;
        float shine = moon.isActiveAndEnabled ? moon.intensity * Weather.Now.Sun * Mathf.Clamp01(-moon.transform.forward.y * 8) / Mathf.PI : 0;
        if (!day.sun.isActiveAndEnabled || shine > sun.y) (sun, way) = (new Vector4(0.8f, 0.92f, 1) * shine, -moon.transform.forward);
        Shader.SetGlobalVector(SunId, sun);
        Shader.SetGlobalVector(WayId, way);
        for (int i = all ? 0 : 2; i < 3; i++, turn = (turn + 1) % 3) shade[turn] = way.y > 0 && Physics.Raycast(lit[turn], way, 400, ~0, QueryTriggerInteraction.Ignore) ? 0 : 1;
        if (all) Shader.SetGlobalVector(ShadeId, shadeNow = shade); // for pictures without Update too
    }

    // ---- sound

    /// Puts the two voices of the stream on its nearest quiet and its nearest broken water.
    void Nearest()
    {
        var here = eye.position;
        float still = float.MaxValue, loud = 0;
        foreach (var run in new[] { Brook.Down, Brook.Up })
            for (int i = 0; i < run.Length; i += 3)
            {
                ref var k = ref run[i];
                float d = new Vector3(k.at.x - here.x, k.level - here.y, k.at.y - here.z).sqrMagnitude + 1, force = k.drop * k.drop / d;
                d *= 1 + 5 * (1 - Waterside.Broken(k)); // it sounds where it breaks, and a glide has a voice of its own (Waterside)
                if (d < still) { still = d; calm = k.speed; quiet.transform.position = new Vector3(k.at.x, k.level, k.at.y); }
                if (force > loud) { loud = force; step = new Vector3(k.at.x, k.level, k.at.y); drop = k.drop; }
            }
        float there = Mathf.Sqrt(still);
        quiet.spread = Mathf.Lerp(140, 30, there / 25);
        real = Vector3.Distance(here, quiet.transform.position);
    }

    Vector3 step;
    float drop, real; // real: metres to the nearest quiet water

    void Sound(float away, Weather.Sky sky)
    {
        float level = SoundLevels.Ambience, full = Mathf.Lerp(0.8f, 1.15f, Mathf.InverseLerp(0.85f, 1.7f, Flow));
        float gap = Vector3.Distance(eye.position, near.transform.position);
        var local = Brook.Local(new Vector2(eye.position.x, eye.position.z));
        float inside = Mathf.Abs(eye.position.y - Brook.Floor - 4) < 4 ? Mathf.InverseLerp(4.5f, 1.5f, local.y) * Mathf.InverseLerp(13, 8, Mathf.Abs(local.x)) : 0;
        // High tones are lost on the way; what is left is a hum that carries over the lake on a still evening and drowns in wind by day.
        float still = Mathf.InverseLerp(5.4f, 3.4f, Wind.Force) * (1 - sky.Rain), evening = Mathf.Max(Ambience.Between(17, 8, 2), 0.35f);
        float carries = Mathf.Lerp(0.25f, 1, still * evening);
        if (Land.Small)
        {
            // The camp lies 114 m off and has it in the ear all day: a roar only within some 25 m, a hush from the tent.
            Voices.Run(near, level * full * Mathf.Min(1, Mathf.Pow(25 / Mathf.Max(gap, 1), 1.7f)) * Mathf.Exp(-gap / 160) * (1 - 0.55f * inside));
            Voices.Run(far, gap > 700 ? 0 : level * full * Mathf.Min(0.3f, 9 / Mathf.Max(gap, 1)) * Mathf.Lerp(0.6f, 1, carries) * Mathf.InverseLerp(700, 500, gap));
        }
        else
        {
        Voices.Run(near, gap > 420 ? 0 : level * full * Mathf.Min(1, 15 / Mathf.Max(gap, 1)) * Mathf.Exp(-gap / 160) * (1 - 0.55f * inside));
        Voices.Run(far, gap > 1600 ? 0 : level * full * Mathf.Min(0.75f, 90 / Mathf.Max(gap, 1)) * Mathf.Lerp(1, carries, Mathf.InverseLerp(120, 500, gap)) * Mathf.InverseLerp(1600, 1200, gap) * Mathf.Lerp(0.3f, 1, Mathf.InverseLerp(25, 120, gap)));
        }
        near.spread = far.spread = Mathf.Lerp(130, 12, gap / 90);
        Voices.Run(behind, level * full * 0.9f * inside);
        behind.spread = 150;

        // Far off its murmur sinks into the air more slowly than the source's own fall-off has it: faint at 150 m, just there on the camp's shore, gone at 260.
        float left = Mathf.InverseLerp(260, 190, real);
        quiet.minDistance = Mathf.Lerp(2.2f, 9, Mathf.InverseLerp(20, 140, real));
        Voices.Run(quiet, level * full * Mathf.Lerp(0.35f, 0.75f, calm / 2) * Mathf.Lerp(1, Mathf.Max(0.6f, carries), Mathf.InverseLerp(60, 200, real)) * left);
        quick.transform.position = Vector3.MoveTowards(quick.transform.position, step, (quick.transform.position - step).sqrMagnitude > 900 ? 1e6f : 9 * Time.deltaTime); // slides from one step to the next
        Voices.Run(quick, real > 90 ? 0 : level * full * Mathf.Clamp01(0.25f + drop * 0.9f));
    }

    // ---- wading


    void Wade(float dt)
    {
        Brook.Push(feet.position, out float depth);
        bool lake = feet.position.y < -0.05f;
        Damp = depth > 0.04f || lake ? 1 : Mathf.Max(0, Damp - dt / 30);
    }

    /// A foot that comes down in the stream throws up drops.
    public static void Splash(Vector3 at, float force)
    {
        float y = Brook.Level(at);
        if (life && !float.IsNaN(y)) life.Get<Rings>().Spray(new Vector3(at.x, y + 0.02f, at.z), force > 0.6f ? 3 : 1);
    }
}
