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

    static float cold;
    Transform eye;
    Climber climber;
    float breath;

    public static void Add(float amount) => Level = Mathf.Clamp01(Level + amount);

    void Awake() => Level = 0;

    void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        climber = GetComponent<Climber>();
        Save.Part("warmth", () => Level, v => Level = Mathf.Clamp01(v));
    }

    /// Nights, early mornings and heights are cold.
    static float ColdAt(float height)
    {
        float night = 0.5f + 0.5f * Mathf.Cos((Wildlife.Hour() - 3.5f) * Mathf.PI / 12);
        return Mathf.Clamp01(night * 1.1f - 0.25f + Mathf.Max(0, height) / 700);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        Level = Mathf.Max(0, Level - dt / Lasts);
        cold = ColdAt(eye.position.y);
        float effort = climber && climber.Climbing ? climber.Sim.Effort : 0;
        if ((breath += dt * Mathf.Lerp(0.24f, 0.7f, effort)) < 1) return;
        breath -= 1;
        float seen = Mathf.Clamp01(cold * 1.3f - 0.2f) * (1 - 0.85f * Level);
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
