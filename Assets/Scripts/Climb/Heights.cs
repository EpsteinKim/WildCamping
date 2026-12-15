using UnityEngine;

/// What height does to the player: wind that grows and pushes, snow blowing over ledges and ridges, breath that shows in the cold.
[DefaultExecutionOrder(62)]
public class Heights : MonoBehaviour
{
    public ParticleSystem drift, breath;
    public AudioClip howl;

    const float Low = 420, High = 1150, SnowLine = 720;

    Climber climber;
    Transform eye;
    AudioSource wind;
    Vector3 was;
    float lee = 1, look, puff, speed, owed;

    void Start()
    {
        climber = GetComponent<Climber>();
        eye = GetComponentInChildren<Camera>().transform;
        was = transform.position;
        wind = Voices.Source("Howling wind", transform, howl, 0);
        climber.Sim.Happened += (e, at, effort) => { if (e == ClimbEvent.Breath) Breathe(0.4f + 0.6f * effort); };
    }

    /// 0 below the wall, 1 at the summit.
    public static float Share(float y) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Low, High, y));

    /// m/s of wind at a place right now, in its own gusts.
    public static Vector3 At(Vector3 p)
    {
        float turn = Wind.Heading * Mathf.Deg2Rad, high = Share(p.y), gust = Wind.Gust(p);
        return new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * (Wind.Force * (0.35f + 0.65f * gust) * (1 + 1.7f * high));
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt == 0) return;
        var here = eye.position;
        var blow = At(here);
        float high = Share(here.y);
        if ((look -= dt) < 0)
        {
            // Behind a rib it is calm.
            look = 0.4f;
            lee = Physics.Raycast(here, -blow.normalized, 14, ~0, QueryTriggerInteraction.Ignore) ? 0.35f : 1;
        }
        blow *= lee;

        // Pressure of air on a body, 0.6 m2 across.
        climber.Sim.Push = climber.Climbing ? blow.normalized * Mathf.Min(0.36f * blow.sqrMagnitude, 70) * high : Vector3.zero;

        float strong = Mathf.Clamp01(blow.magnitude / 13);
        wind.pitch = 0.85f + 0.5f * strong;
        Voices.Run(wind, SoundLevels.Ambience * high * strong * 0.9f);

        speed = Mathf.Lerp(speed, (transform.position - was).magnitude / dt, 1 - Mathf.Exp(-dt));
        was = transform.position;
        if (!climber.Climbing && (puff -= dt) < 0)
        {
            float effort = Mathf.Clamp01(speed / 6);
            puff = Mathf.Lerp(3.8f, 1.7f, effort);
            Breathe(0.3f + 0.4f * effort);
        }
        Drift(dt, here, blow, Mathf.InverseLerp(SnowLine, SnowLine + 160, here.y) * Mathf.Clamp01(blow.magnitude / 9 - 0.25f));
    }

    /// 0 mild, 1 freezing.
    static float Cold(float y) => Mathf.Clamp01(Share(y) * 0.75f + (Day.IsNight ? 0.35f : 0) + 0.3f * Ambience.Between(3, 8, 1.5f));

    void Breathe(float deep)
    {
        float cold = Cold(eye.position.y);
        if (cold < 0.15f) return;
        var blow = At(eye.position) * lee;
        for (int i = 0; i < 9; i++)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = eye.position - eye.up * 0.11f + eye.forward * (0.16f + 0.015f * i) + Random.insideUnitSphere * 0.015f,
                velocity = eye.forward * Mathf.Lerp(0.75f, 0.25f, i / 8f) * (0.6f + deep) - eye.up * 0.08f + blow * 0.12f,
                startColor = new Color(0.93f, 0.95f, 1, 0.16f * cold * (0.5f + deep)),
                startLifetime = 0.9f + 0.9f * deep,
            };
            breath.Emit(p, 1);
        }
    }

    readonly RaycastHit[] hit = new RaycastHit[1];

    /// Loose snow runs along the ground and leaves it at edges. It starts upwind, so that it passes the player.
    void Drift(float dt, Vector3 here, Vector3 blow, float much)
    {
        owed += much * 70 * dt;
        for (; owed >= 1; owed--)
        {
            var side = Vector3.Cross(Vector3.up, blow.normalized);
            var from = here - blow.normalized * Random.Range(-3f, 9f) + side * Random.Range(-9f, 9f) + Vector3.up * 5;
            if (Physics.RaycastNonAlloc(from, Vector3.down, hit, 14, ~0, QueryTriggerInteraction.Ignore) == 0 || hit[0].normal.y < 0.6f) continue;
            var p = new ParticleSystem.EmitParams
            {
                position = hit[0].point + Vector3.up * Random.Range(0.05f, 0.35f),
                velocity = blow * Random.Range(0.6f, 1f) + Vector3.up * Random.Range(0.1f, 0.9f),
                startColor = new Color(0.95f, 0.97f, 1, Random.Range(0.06f, 0.2f)),
                startSize = Random.Range(0.35f, 1.3f),
            };
            drift.Emit(p, 1);
        }
    }
}
