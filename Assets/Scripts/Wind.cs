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
}
