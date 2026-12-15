using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The one wind that trees, water and clouds share.
[ExecuteAlways]
public class Wind : MonoBehaviour
{
    /// Degrees counter-clockwise from +x, the convention of HDRP water and clouds. Blows in from the lake.
    public const float Heading = 12;
    const float Usual = 5;

    /// m/s right now.
    public static float Speed { get; private set; } = Usual;

    static readonly int Id = Shader.PropertyToID("_Wind");

    // Gusts have travelled Speed * time + lead metres; lead takes up every change of speed so they never jump.
    double lead;
    WaterSurface water;
    VisualEnvironment sky;
    float waves, ripples, clouds;

    // The clock HDRP gives to shaders.
    static double Clock => Application.isPlaying ? Time.timeAsDouble : Time.realtimeSinceStartupAsDouble;

    void OnEnable()
    {
        Speed = Usual;
        lead = 0;
        Send();
    }

    /// Changes the speed of everything the wind moves.
    public void Blow(float speed)
    {
        if (!water)
        {
            // Water and clouds keep the proportions to the wind that the scene was built with.
            water = FindAnyObjectByType<WaterSurface>();
            GetComponent<Volume>().profile.TryGet(out sky);
            waves = water.largeWindSpeed / Usual;
            ripples = water.ripplesWindSpeed / Usual;
            clouds = sky.windSpeed.value / Usual;
        }
        lead += (Speed - speed) * Clock;
        Speed = speed;
        Send();
        water.largeWindSpeed = speed * waves;
        water.ripplesWindSpeed = speed * ripples;
        sky.windSpeed.value = speed * clouds;
    }

    void Send()
    {
        float a = Heading * Mathf.Deg2Rad;
        Shader.SetGlobalVector(Id, new Vector4(Mathf.Cos(a), Mathf.Sin(a), Speed, (float)lead));
    }

    /// 0..1 at a place right now: the gusts that Wind.hlsl bends the trees with, for sound.
    public static float Gust(Vector3 at)
    {
        var wind = Shader.GetGlobalVector(Id);
        float x = at.x - wind.x * wind.z * Time.time, z = at.z - wind.y * wind.z * Time.time;
        return Noise(x / 70, z / 70) * 0.7f + Noise(x / 23, z / 23) * 0.3f;
    }

    /// m/s right now.
    public static float Force => Shader.GetGlobalVector(Id).z;

    static float Noise(float x, float z)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z);
        float u = Mathf.SmoothStep(0, 1, x - i), v = Mathf.SmoothStep(0, 1, z - j);
        return Mathf.Lerp(Mathf.Lerp(Cell(i, j), Cell(i + 1, j), u), Mathf.Lerp(Cell(i, j + 1), Cell(i + 1, j + 1), u), v);
    }

    static float Cell(int x, int z)
    {
        unchecked
        {
            uint h = (uint)x * 0x9E3779B1u ^ (uint)z * 0x85EBCA77u;
            h = (h ^ h >> 15) * 0x2C1B3C6Du;
            h = (h ^ h >> 12) * 0x297A2D39u;
            return ((h ^ h >> 15) >> 8) / 16777216f;
        }
    }
}
