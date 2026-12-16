using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// What height does to the player: wind that grows and pushes, and snow blowing over ledges and ridges. Breath and cold are in Warmth.
[DefaultExecutionOrder(62)]
public class Heights : MonoBehaviour
{
    public ParticleSystem drift;
    public AudioClip howl;

    const float Low = 420, High = 1150, SnowLine = 720;

    Climber climber;
    Fog fog;
    Transform eye;
    AudioSource wind;
    float lee = 1, look, owed;

    void Start()
    {
        climber = GetComponent<Climber>();
        FindAnyObjectByType<Wind>().GetComponent<Volume>().profile.TryGet(out fog);
        eye = GetComponentInChildren<Camera>().transform;
        wind = Voices.Source("Howling wind", transform, howl, 0);
    }

    /// 0 below the wall, 1 at the summit.
    public static float Share(float y) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Low, High, y));

    /// m/s of wind at a place right now, in its own gusts.
    public static Vector3 At(Vector3 p)
    {
        float turn = Wind.Heading * Mathf.Deg2Rad, high = Share(p.y), gust = Wind.Gust(p);
        return new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * (Wind.Force * (0.35f + 0.65f * gust) * (1 + 1.7f * high));
    }

    /// The mist in the valley is thin enough to fish in. Looked down upon it has to be a sea, so it thickens as one climbs out of it; Day sets it anew every frame.
    public static void Sea(Fog fog, float y)
    {
        float k = Day.Mist * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(330, 620, y));
        fog.meanFreePath.value *= Mathf.Pow(12 / fog.meanFreePath.value, k);
        fog.maximumHeight.value = Mathf.Lerp(fog.maximumHeight.value, 230, k);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt == 0) return;
        var here = eye.position;
        Sea(fog, here.y);
        var blow = At(here);
        float high = Share(here.y);
        if ((look -= dt) < 0)
        {
            // Behind a rib it is calm, and so it is in the hollow of the tarn.
            look = 0.4f;
            lee = Tarn.Out(new Vector2(here.x, here.z)) < 35 || Physics.Raycast(here, -blow.normalized, 14, ~0, QueryTriggerInteraction.Ignore) ? 0.35f : 1;
        }
        blow *= lee;

        // Pressure of air on a body, 0.6 m2 across.
        climber.Sim.Push = climber.Climbing ? blow.normalized * Mathf.Min(0.36f * blow.sqrMagnitude, 70) * high : Vector3.zero;

        float strong = Mathf.Clamp01(blow.magnitude / 13);
        wind.pitch = 0.85f + 0.5f * strong;
        Voices.Run(wind, SoundLevels.Ambience * high * strong * 0.9f);

        Drift(dt, here, blow, Mathf.InverseLerp(SnowLine, SnowLine + 160, here.y) * Mathf.Clamp01(blow.magnitude / 9 - 0.25f));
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
