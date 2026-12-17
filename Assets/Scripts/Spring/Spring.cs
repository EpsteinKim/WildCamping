using UnityEngine;
using UnityEngine.Rendering;

/// The hot spring while the game runs: its steam near and from afar, the rings on its water, and how it sounds.
/// Steam is drawn without renderers, as the spray of the fall is.
[DefaultExecutionOrder(-29)] // after Stream, which finds the light on white water
public class Spring : MonoBehaviour
{
    public Material steam;
    public AudioClip bubble, spill, under;

    const float Close = 150, Far = 5500;

    static readonly int RingsId = Shader.PropertyToID("_SpringRings"), PoolsId = Shader.PropertyToID("_SpringPools"), SteamId = Shader.PropertyToID("_Steam"), WindId = Shader.PropertyToID("_SteamWind"), ShadeId = Shader.PropertyToID("_SteamShade"), WayId = Shader.PropertyToID("_FallWay");

    /// 0 to 1: how low in the water the ears are. Bather sets it.
    public static float Sunk;

    static readonly Vector4[] rings = new Vector4[12];
    static int next;

    Material low, high;
    Transform eye;
    AudioSource gurgle, fall, lastFall, depth;
    AudioLowPassFilter ears;
    Vector3 middle;
    Vector2 wind, drift, shade = Vector2.one, shadeNow = Vector2.one;
    float time, wait, look;
    int turn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { Sunk = 0; for (int i = 0; i < rings.Length; i++) rings[i] = new Vector4(0, 0, 99, 0); }

    /// A ring spreads on the warm water.
    public static void Ring(Vector3 at, float force) => rings[next++ % rings.Length] = new Vector4(at.x, at.z, 0, force);

    static Vector3 On(in Basins.Pool k) => new(k.At.x, k.Level, k.At.y);

    void Start()
    {
        eye = Camera.main.transform;
        middle = On(Basins.Main);
        SketchMap.Place("산속 온천", middle, Marks.Spring, reach: 30, seen: 600);
        Vector4 Pool(in Basins.Pool k) => new(k.At.x, k.Level, k.At.y, k.Short);
        Shader.SetGlobalVectorArray(PoolsId, new[] { Pool(Basins.Last), Pool(Basins.Main), Pool(Basins.Source) });
        (low, high) = (new Material(steam), new Material(steam));
        high.SetFloat("_Kind", 1);
        gurgle = Voices.Source("Hot spring", transform, bubble, 1.6f);
        fall = Voices.Source("Spill", transform, spill, 1.3f);
        lastFall = Voices.Source("Lower spill", transform, spill, 1.5f);
        depth = Voices.Source("Under water", transform, under, 0);
        lastFall.pitch = 0.86f;
        gurgle.pitch = 0.8f;
        gurgle.transform.position = On(Basins.Source);
        var p = Basins.Along(0, 0.6f, out _);
        fall.transform.position = new Vector3(p.x, Basins.Main.Level + 0.3f, p.y);
        p = Basins.Along(1, 0.7f, out _);
        lastFall.transform.position = new Vector3(p.x, Basins.Last.Level + 0.4f, p.y);
        ears = eye.gameObject.AddComponent<AudioLowPassFilter>();
        ears.enabled = false;
    }

    void OnDestroy() { Destroy(low); Destroy(high); }

    /// 0 to 1, how much the column shows from afar: cold air and calm, and after rain.
    public static float Column
    {
        get
        {
            var sky = Weather.Now;
            float cold = Mathf.Max(0.95f * Ambience.Between(17.2f, 9.6f, 1.7f), 0.8f * sky.Steam, Mathf.InverseLerp(0.55f, 1, Warmth.ColdAt(Basins.Main.Level)));
            return (0.1f + 0.9f * cold) * Mathf.Lerp(1, 0.55f, Mathf.InverseLerp(3, 7, Wind.Force)) * (1 - 0.6f * sky.Rain);
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.1f), away = Vector3.Distance(eye.position, middle);
        time += dt;
        // Walls on three sides keep most of the wind out.
        float a = Wind.Heading * Mathf.Deg2Rad;
        wind = Vector2.Lerp(wind, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Wind.Force * 0.42f), 1 - Mathf.Exp(-dt / 5));
        drift += wind * dt;
        if ((look -= dt) < 0) { look = 0.3f; Light(); }
        shadeNow = Vector2.Lerp(shadeNow, shade, 1 - Mathf.Exp(-2 * dt));

        float column = Column;
        bool near = away < Close;
        if (near || away < Far && column > 0.03f)
        {
            Shader.SetGlobalVector(WindId, new Vector4(wind.x, wind.y, drift.x, drift.y));
            Shader.SetGlobalVector(ShadeId, shadeNow);
            Draw(high, new Bounds(middle + Vector3.up * 36, new Vector3(140, 96, 140)), away < 700 ? 34 : 28, column);
            // From within it fills the view, so fewer clouds do.
            if (near) Draw(low, new Bounds(middle + Vector3.up * 1.5f, new Vector3(24, 8, 24)), away < 2.5f ? 20 : 36, Mathf.Lerp(0.35f, 1, Warmth.ColdAt(middle.y)));
        }
        if (near) Water(dt);
        Sound(away);
    }

    void Draw(Material kind, Bounds bounds, int count, float thick)
    {
        kind.SetVector(SteamId, new Vector4(thick, time, Sunk));
        Graphics.RenderPrimitives(new RenderParams(kind) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off }, MeshTopology.Triangles, 6, count);
    }

    /// Whether the mountain keeps sun or moon off, down at the water and up where the column stands. One ray at a time.
    void Light()
    {
        Vector3 way = Shader.GetGlobalVector(WayId);
        turn = 1 - turn;
        shade[turn] = way.y > 0 && Physics.Raycast(middle + Vector3.up * (turn == 0 ? 1.2f : 28), way, 2500, ~0, QueryTriggerInteraction.Ignore) ? 0 : 1;
    }

    /// Gas comes up in the spring above, now and then a string of it here, and where water falls in it never rests.
    void Water(float dt)
    {
        for (int i = 0; i < rings.Length; i++) rings[i].z += dt;
        if ((wait -= dt) < 0)
        {
            wait = Random.Range(0.12f, 0.5f);
            float what = Random.value;
            if (what < 0.5f)
            {
                float round = Random.value * 6.28f;
                Ring(On(Basins.Source) + new Vector3(Mathf.Cos(round), 0, Mathf.Sin(round)) * Random.Range(0.1f, 0.55f), Random.Range(0.25f, 0.6f));
            }
            else
            {
                var p = Basins.Along(what < 0.85f ? 0 : 1, 0.97f, out float half) + Random.insideUnitCircle * half;
                Ring(new Vector3(p.x, 0, p.y), Random.Range(0.2f, 0.45f));
            }
        }
        Shader.SetGlobalVectorArray(RingsId, rings);
    }

    void Sound(float away)
    {
        float level = SoundLevels.Ambience;
        Voices.Run(gurgle, away > 60 ? 0 : 0.5f * level);
        Voices.Run(fall, away > 70 ? 0 : 0.42f * level);
        Voices.Run(lastFall, away > 70 ? 0 : 0.36f * level);
        // With the ears at the water the world goes dull, and the spring is heard through it.
        Voices.Run(depth, 0.5f * level * Sunk);
        ears.enabled = Sunk > 0.01f;
        ears.cutoffFrequency = 18000 * Mathf.Pow(1600f / 18000, Sunk);
    }
}
