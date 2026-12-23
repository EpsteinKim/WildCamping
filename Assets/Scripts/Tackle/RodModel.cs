using System;
using UnityEngine;

/// One of the three rods of Tools/make_rods.py, put together by RodBuilder. Its own space: +z from the butt to the tip, the reel at -y, the crank at -x, the right hand at `hold`.
/// Everything but the blank with its guides is stiff. `Lay` bends the blank.
public class RodModel : MonoBehaviour
{
    /// Where the tip ring and the first bending place are, metres along z; `radii` is the blank's radius at each bone.
    public float length, free;
    public Transform hold, foot, crank, knob, rotor, bail, spool, roller, keeper;
    /// The middle of every ring from the reel out; the last is the tip ring. The line goes through them.
    public Transform[] guides;
    /// All children of the rod, none of each other. The blank hangs on `fat`, a child of each bone that can be thicker; the guides on the bones.
    public Transform[] bones, fat;
    public float[] places, radii;
    /// Where each guide's ring lies when the rod is straight.
    public Vector3[] rings;

    /// Bones stand closer together towards the tip. The first three lie in the stiff part, one lies past the tip: four of them carry every place.
    public static float Place(int bone, float free, float length) { float t = (bone - 2) / (Bones - 4f); return free + (length - free) * t * (1.35f - 0.35f * t); }
    public const int Bones = 24;

    /// The four bones that carry the place z, and how much each: a cubic B-spline, so that no joint shows.
    public static (int first, Vector4 weights) Carried(float z, float free, float length)
    {
        float t = Mathf.Max(0, (1.35f - Mathf.Sqrt(Mathf.Max(0, 1.35f * 1.35f - 1.4f * (z - free) / (length - free)))) / 0.7f), at = t * (Bones - 4) + 2;
        if (z < free) at = 1;
        int i = Mathf.Clamp((int)at, 1, Bones - 3);
        float f = Mathf.Clamp01(at - i), g = 1 - f;
        return (i - 1, new Vector4(g * g * g, 3 * f * f * f - 6 * f * f + 4, 3 * g * g * g - 6 * g * g + 4, f * f * f) / 6);
    }

    /// Bends the rod. `at` gives where the blank's middle at z metres lies, in the rod's own space, for z from 0 to `length`; up to `free` it should stay (0, 0, z).
    /// Returns the tip ring's place in the world. With `eye` the far blank is drawn no thinner than a pixel.
    public Vector3 Lay(Func<float, Vector3> at, Camera eye = null)
    {
        const float step = 0.006f;
        var turn = Quaternion.identity;
        var ahead = Vector3.forward;
        float pixel = eye ? 2 * Mathf.Tan(eye.fieldOfView * 0.5f * Mathf.Deg2Rad) / eye.pixelHeight : 0;
        var end = at(length);
        for (int i = 0; i < Bones; i++)
        {
            float z = places[i];
            var p = z > length ? end : at(z);
            var way = z <= free ? Vector3.forward : ((z + step > length ? end : at(z + step)) - at(Mathf.Min(z, length) - step)).normalized;
            if (z > length) p += way * (z - length);
            turn = Quaternion.FromToRotation(ahead, way) * turn; // no twist
            ahead = way;
            bones[i].SetLocalPositionAndRotation(p, turn);
            float thick = eye ? Mathf.Clamp(0.55f * pixel * Vector3.Distance(eye.transform.position, bones[i].position) / radii[i], 1, 4) : 1;
            fat[i].localScale = new Vector3(thick, thick, 1);
        }
        for (int g = 0; g < guides.Length; g++)
        {
            var (first, w) = Carried(rings[g].z, free, length);
            Vector3 p = default, up = default;
            for (int k = 0; k < 4; k++)
            {
                var b = bones[first + k];
                p += w[k] * (b.localPosition + b.localRotation * (rings[g] - new Vector3(0, 0, places[first + k])));
                up += w[k] * (b.localRotation * Vector3.up);
            }
            guides[g].SetLocalPositionAndRotation(p, Quaternion.LookRotation(Vector3.Cross(bones[first + 1].localRotation * Vector3.right, up), up));
        }
        return guides[^1].position;
    }
}
