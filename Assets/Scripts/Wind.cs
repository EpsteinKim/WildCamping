using UnityEngine;

/// The one wind that trees, water and clouds share.
[ExecuteAlways]
public class Wind : MonoBehaviour
{
    /// Degrees counter-clockwise from +x, the convention of HDRP water and clouds. Blows in from the lake.
    public const float Heading = 12;
    public const float Speed = 5; // m/s

    static readonly int Id = Shader.PropertyToID("_Wind");

    void OnEnable()
    {
        float a = Heading * Mathf.Deg2Rad;
        Shader.SetGlobalVector(Id, new Vector4(Mathf.Cos(a), Mathf.Sin(a), Speed, 0));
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
