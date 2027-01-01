using UnityEngine;

/// How warm the player is from food, drink and sleep. It is never shown as a number: breath and hands tell.
public class Warmth : MonoBehaviour
{
    /// 0 to 1. Climbing reads it: warm hands tremble less and recover faster.
    public static float Level { get; private set; }
    /// 0 to 1, how much the hands shake from cold.
    public static float Shiver => cold * (1 - Level);

    const float Lasts = 600; // seconds from full to nothing, six hours of the game's day

    public ParticleSystem vapour;

    /// 0 to 1, how deep the warmth of a bath has gone. While any of it is left, what warms lasts three times as long.
    public static float Deep { get; private set; }
    /// 0 to 1, how wet the clothes are after it: breath and body steam in the cold until they have dried.
    public static float Wet;
    /// One sits on a pad of deer hair (Stool): what warms lasts as long as after a bath.
    public static bool Padded;
    /// One sits with the trader's blanket round the knees (Trader).
    public static bool Wrapped;

    /// 0 to 1, what is left of a meal in the belly: while there is any, what warms lasts twice as long.
    public static float Fed { get; private set; }
    public static void Feed(float amount) => Fed = Mathf.Clamp01(Fed + amount);

    const float FedLasts = 900; // s, most of a night
    const float DeepLasts = 900, Dries = 100;

    static float cold;
    Transform eye;
    Climber climber;
    float breath;

    /// Warm water round the body for a while.
    public static void Steep(float seconds)
    {
        Add(seconds / 25);
        Deep = Mathf.Clamp01(Deep + seconds / 40);
        Wet = 1;
    }

    public static void Add(float amount) => Level = Mathf.Clamp01(Level + amount);

    /// A burning fire near by (FireSim.Warms).
    public static void Glow(float seconds) => Level = FireSim.Warms(Level, seconds, Gear.Level(Gear.Thing.Wall) > 0);

    void Awake() => (Level, Deep, Wet, Padded, Wrapped, Fed) = (0, 0, 0, false, false, 0);

    void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        climber = GetComponent<Climber>();
        Save.Part("warmth", () => Level, v => Level = Mathf.Clamp01(v));
        Save.Part("warmthFed", () => Fed, v => Fed = Mathf.Clamp01(v));
        Save.Part("warmthDeep", () => Deep, v => Deep = Mathf.Clamp01(v));
    }

    /// Nights, early mornings and heights are cold.
    public static float ColdAt(float height)
    {
        float night = 0.5f + 0.5f * Mathf.Cos((Wildlife.Hour() - 3.5f) * Mathf.PI / 12);
        return Mathf.Clamp01(night * 1.1f - 0.25f + Mathf.Max(0, height) / 700);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        Level = Mathf.Max(0, Level - dt / Lasts * (Padded ? Gear.Cools : Deep > 0 ? 0.33f : 1) * (Wrapped ? 0.6f : 1) * (Fed > 0 ? 0.5f : 1));
        Fed = Mathf.Max(0, Fed - dt / FedLasts);
        Deep = Mathf.Max(0, Deep - dt / DeepLasts);
        Wet = Mathf.Max(0, Wet - dt / Dries);
        cold = ColdAt(eye.position.y);
        float effort = climber && climber.Climbing ? climber.Sim.Effort : 0;
        if ((breath += dt * Mathf.Lerp(0.24f, 0.7f, effort)) < 1) return;
        breath -= 1;
        float seen = Mathf.Clamp01(cold * 1.3f - 0.2f) * Mathf.Max(1 - 0.85f * Level, 1.3f * Wet);
        seen *= seen; // it thickens fast with the cold: in a mild 08:00 a breath lay before the reel like a grey lump
        if (seen < 0.05f) return;
        vapour.transform.SetPositionAndRotation(eye.TransformPoint(0, -0.13f, 0.3f), eye.rotation);
        var puff = new ParticleSystem.EmitParams { startColor = new Color(0.9f, 0.92f, 0.95f, 0.22f * seen), applyShapeToPosition = true };
        for (int i = 0; i < 7; i++)
        {
            puff.velocity = eye.forward * Random.Range(0.25f, 0.6f) + Vector3.down * 0.06f;
            vapour.Emit(puff, 1);
        }
    }
}
