using System;
using UnityEngine;

/// One of the three rods of Tools/make_rods.py, put together by RodBuilder. Its own space: +z from the butt to the tip, the reel at -y, the crank at -x, the right hand at `hold`.
/// Everything but the blank with its guides is stiff. `Lay` bends the blank.
public class RodModel : MonoBehaviour
{
    /// Where the tip ring and the first bending place are, metres along z; `radii` is the blank's radius at each bone.
    public float length, free;
    public Transform hold, foot, crank, knob, rotor, bail, spool, wound, roller, keeper;
    /// The other hand's place on the grip, the butt's end, and the underside of the blank where a rod rest takes it.
    public Transform left, tail, fork;
    /// The middle of every ring from the reel out; the last is the tip ring. The line goes through them.
    public Transform[] guides;
    /// All children of the rod, none of each other. The blank hangs on `fat`, a child of each bone that can be thicker; the guides on the bones.
    public Transform[] bones, fat;
    public float[] places, radii;
    /// Where each guide's ring lies when the rod is straight.
    public Vector3[] rings;

    /// Bones stand close together where the blank leaves the grip and at the tip, wider between. The first three lie in the stiff part, one past the tip: four of them carry every place.
    public static float Place(float bone, float free, float length)
    {
        float t = (bone - 2) / (Bones - 4f), c = Mathf.Clamp01(t);
        return free + (length - free) * (c * (0.15f + c * (2 - c * 4 / 3)) + 0.15f * (t - c)) / (0.15f + 2 / 3f);
    }
    public const int Bones = 32;

    /// The four bones that carry the place z, and how much each: a cubic B-spline, so that no joint shows.
    public static (int first, Vector4 weights) Carried(float z, float free, float length)
    {
        float low = 1, high = Bones - 2;
        if (z < free) high = 1; // the grip and what lies in it stay stiff
        for (int k = 0; k < 24; k++) { float mid = (low + high) / 2; if (Place(mid, free, length) < z) low = mid; else high = mid; }
        int i = Mathf.Clamp((int)high, 1, Bones - 3);
        float f = Mathf.Clamp01(high - i), g = 1 - f;
        return (i - 1, new Vector4(g * g * g, 3 * f * f * f - 6 * f * f + 4, 3 * g * g * g - 6 * g * g + 4, f * f * f) / 6);
    }

    /// Where a point of the straight rod lies now, in the rod's own space, and which way is up there. The skin is bent by the same sum.
    public Vector3 Bent(Vector3 straight, out Quaternion turn)
    {
        var (first, w) = Carried(straight.z, free, length);
        Vector3 p = default, up = default, ahead = default;
        for (int k = 0; k < 4; k++)
        {
            var b = bones[first + k];
            p += w[k] * (b.localPosition + b.localRotation * (straight - new Vector3(0, 0, places[first + k])));
            up += w[k] * (b.localRotation * Vector3.up);
            ahead += w[k] * (b.localRotation * Vector3.forward);
        }
        turn = Quaternion.LookRotation(ahead, up);
        return p;
    }

    /// The line's way in the world, from the winding on the spool over the roller and through every ring to the tip: `guides.Length + 2` points. Call it after Lay.
    public int Thread(Vector3[] into)
    {
        (into[0], into[1]) = (wound.position, roller.position);
        for (int i = 0; i < guides.Length; i++) into[i + 2] = guides[i].position;
        return guides.Length + 2;
    }

    /// Bends the rod. `at` gives where the blank's middle at z metres lies, in the rod's own space, for z from 0 to `length`; up to `free` it should stay (0, 0, z).
    /// Returns the tip ring's place in the world. With `eye` the far blank is drawn no thinner than a pixel.
    public Vector3 Lay(Func<float, Vector3> at, Camera eye = null)
    {
        const float step = 0.006f;
        var turn = Quaternion.identity;
        var ahead = Vector3.forward;
        float pixel = eye ? Angler.Pixel(eye) : 0;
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
            // Never under 1.3 pixels wide: thinner, the tip broke into dots as it fell between them (up to 12 times, for the last of a 3.7 m tip far off).
            // The upper half never under 2: at 1.3 its bend was a dark hair lost before dark water and wood, and the line seemed to hang in the air.
            float least = Mathf.Lerp(0.65f, 1, Mathf.InverseLerp(0.35f, 0.5f, z / length));
            float thick = eye ? Mathf.Clamp(least * pixel * Vector3.Distance(eye.transform.position, bones[i].position) / radii[i], 1, 12) : 1;
            fat[i].localScale = new Vector3(thick, thick, 1);
        }
        for (int g = 0; g < guides.Length; g++) guides[g].SetLocalPositionAndRotation(Bent(rings[g], out var way), way);
        return guides[^1].position;
    }
}
