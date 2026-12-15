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
}
