using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// The lake behind the summit, which nobody sees from below.
public class Tarn : MonoBehaviour
{
    public static readonly Vector2 Centre = new Vector2(-366, 1811) + Land.North;
    public const float Level = 834, Reach = 60; // metres above the lake; nothing of its water lies further from the middle
    const float Long = 42, Wide = 25; // half axes

    /// From the last stretch of the climb, right under the summit, to the camp: x and z; the height falls evenly along it.
    public static readonly Vector2[] Way = System.Array.ConvertAll(new Vector2[]
    {
        new(-103, 1843.9f), new(-116, 1850), new(-127, 1843), new(-133, 1828), new(-139, 1812), new(-143, 1796), new(-151, 1780), new(-160, 1767), new(-169, 1768), new(-172, 1780),
        new(-168, 1796), new(-161, 1812), new(-159, 1828), new(-161, 1844), new(-170, 1858), new(-186, 1866), new(-200, 1861), new(-206, 1846), new(-205, 1828), new(-210, 1812),
        new(-219, 1799), new(-229, 1800), new(-236, 1814), new(-242, 1830), new(-251, 1845), new(-265, 1852), new(-278, 1844), new(-282, 1828), new(-284, 1812), new(-283, 1797),
        new(-288, 1789), new(-296, 1794), new(-301, 1808), new(-306, 1817), new(-312, 1813), new(-310, 1800), new(-308, 1788), new(-314, 1782), new(-322, 1783),
    }, p => p + Land.North);

    /// The path in steps of about two metres, rounded at the turns.
    public static List<Vector2> Curve()
    {
        var line = new List<Vector2>();
        for (int i = 0; i < Way.Length - 1; i++)
        {
            Vector2 a = Way[Mathf.Max(0, i - 1)], b = Way[i], c = Way[i + 1], d = Way[Mathf.Min(Way.Length - 1, i + 2)];
            int n = Mathf.CeilToInt((c - b).magnitude / 2);
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)n;
                line.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t)));
            }
        }
        line.Add(Way[^1]);
        return line;
    }

    public Transform player, ring;
    public Terrain ground;
    public WaterSurface water;
    public AudioClip lapping;
    public AudioClip[] stones;

    /// Its surface while it is drawn, else null.
    public static WaterSurface Water { get; private set; }
    /// Whether a place belongs to its water and the shore right beside it.
    public static bool Holds(Vector3 p) => !Land.Small && Mathf.Abs(p.y - Level) < 25 && Out(new Vector2(p.x, p.z)) < 3;

    /// About how many metres a place on the map lies outside its waterline; negative on the water.
    public static float Out(Vector2 p)
    {
        var d = p - Centre;
        float far = d.magnitude;
        if (far > 300) return far;
        d /= Mathf.Max(far, 0.01f);
        // Coves and points, never the same on two sides.
        float coves = (Mathf.PerlinNoise(d.x * 1.3f + 7.3f, d.y * 1.3f + 2.1f) - 0.5f) * 0.5f + (Mathf.PerlinNoise(d.x * 4 + 31, d.y * 4 + 17) - 0.5f) * 0.16f;
        return far - (1 + coves) / new Vector2(d.x / Long, d.y / Wide).magnitude;
    }

    CharacterController body;
    AudioSource shore;
    Vector3 edge, fell;
    float look, stone = 30, echo = -1;
    bool rested;

    void Start()
    {
        body = player.GetComponent<CharacterController>();
        shore = Voices.Source("Tarn lapping", transform, lapping, 5);
        SketchMap.Place("산정 호수", new Vector3(Centre.x, Level + 1, Centre.y), Marks.Tarn, Reach + 12, 900);
    }

    void OnDisable() => Water = null;

    void Update()
    {
        var p = player.position;
        float away = Vector3.Distance(p, new Vector3(Centre.x, Level, Centre.y));
        // A further water surface costs as much as the lake itself, and from below its level nobody can see it.
        water.enabled = away < 700 && p.y > Level - 4;
        Water = water.enabled ? water : null;

        Voices.Run(shore, away < 260 ? SoundLevels.Ambience * Mathf.Lerp(0.1f, 0.65f, Wind.Gust(p) * Wind.Force / Wind.Speed) : 0); // in a calm it lies like glass
        if (away < 260) Sounds(p);

        float far = (p - ring.position).magnitude;
        if (far > 30) rested = false;
        if (rested || far > 5.5f || !body.enabled || !body.isGrounded) return; // one wakes where one stands
        rested = true;
        Frame.RestHere();
    }

    void Sounds(Vector3 p)
    {
        if ((look -= Time.deltaTime) < 0)
        {
            // The waterline towards the listener, or beside him when he stands in it.
            look = 0.5f;
            var out_ = p - new Vector3(Centre.x, 0, Centre.y); out_.y = 0;
            out_ = out_.sqrMagnitude > 1 ? out_.normalized : Vector3.forward;
            edge = new Vector3(Centre.x, Level, Centre.y);
            for (int i = 0; i < Reach && ground.SampleHeight(edge) + ground.transform.position.y < Level; i++) edge += out_;
        }
        shore.transform.position = Vector3.Lerp(shore.transform.position, edge, 1 - Mathf.Exp(-3 * Time.deltaTime));
        // Now and then frost or the sun lets go of a stone on the slopes around, and the hollow gives the sound back.
        if ((stone -= Time.deltaTime) < 0)
        {
            stone = Random.Range(45f, 160f);
            fell = new Vector3(Centre.x, Level + 35, Centre.y) + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * 130;
            Voices.Play(stones, fell, 0.5f, 40, 0.75f, 0.1f, ambience: true);
            echo = 0.65f;
        }
        if (echo > 0 && (echo -= Time.deltaTime) <= 0) Voices.Play(stones, 2 * new Vector3(Centre.x, fell.y, Centre.y) - fell, 0.16f, 40, 0.7f, 0.05f, ambience: true);
    }
}
