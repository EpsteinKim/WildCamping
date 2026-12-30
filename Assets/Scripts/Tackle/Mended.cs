using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// What is made for the tackle at the fire (Gear), as it is seen on it: the float rod's grip wound with cord, the long wooden handle on its reel, the mended net.
public partial class Angler
{
    const float Longer = 0.018f; // m by which the new arm of the crank is longer
    GameObject cordFore, cordRear;
    bool carvedHandle;

    /// Any plain stuff in one colour, for small things made in code.
    internal Material Stained(Color colour, float smooth)
    {
        var m = new Material(whiteSkin);
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0);
        return m;
    }

    void ShowMended()
    {
        var rod = models[0];
        int wound = Gear.Level(Gear.Thing.Grip);
        if (wound > 0 && !cordFore)
        {
            var cord = Stained(new Color(0.42f, 0.29f, 0.16f), 0.3f);
            // Turned cork before and behind the reel (make_rods.py, `rear` and `fore`): the cord lies on it, turn beside turn.
            cordFore = Wound("Cord on the fore grip", 0.236f, 0.284f, 0.0126f, 0.0114f, cord, rod.transform);
            cordRear = Wound("Cord on the rear grip", 0.012f, 0.074f, 0.0125f, 0.0128f, cord, rod.transform);
        }
        if (cordFore) { cordFore.SetActive(wound > 0); cordRear.SetActive(wound > 1); }
        if (Gear.Level(Gear.Thing.Reel) > 2 && !carvedHandle) Handle(rod);
        netWet = -1; // coloured anew when it is next in the hand
    }

    /// A close winding of cord round the rod from one place to another. `from` and `to` in metres along it, with the radius under the cord at both.
    static GameObject Wound(string name, float from, float to, float thickFrom, float thickTo, Material skin, Transform rod)
    {
        const float half = 0.0012f;
        const int round = 14;
        int n = Mathf.CeilToInt((to - from) / (half * 1.95f) * round);
        var path = new Vector3[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, a = i * Mathf.PI * 2 / round, r = Mathf.Lerp(thickFrom, thickTo, u) + half * 0.8f;
            path[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Mathf.Lerp(from, to, u));
        }
        return Small(name, Tube.Along(path, _ => half, 5), skin, rod);
    }

    internal static GameObject Small(string name, Mesh mesh, Material skin, Transform parent)
    {
        var part = Part(name, mesh, skin, parent);
        part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        Bounce.On(part);
        return part.gameObject;
    }

    /// The arm of the crank longer by a third, and a knob whittled of a twig on its pin.
    void Handle(RodModel rod)
    {
        carvedHandle = true;
        if (!rod.crank.TryGetComponent<MeshFilter>(out var arm)) return;
        var mesh = Instantiate(arm.sharedMesh);
        float end = rod.knob.localPosition.y; // how far below the axle the pin is
        mesh.vertices = Array.ConvertAll(mesh.vertices, v => new Vector3(v.x, v.y - Longer * Mathf.InverseLerp(end * 0.2f, end * 0.85f, v.y), v.z));
        mesh.RecalculateBounds();
        arm.sharedMesh = mesh;
        rod.knob.localPosition += Vector3.down * Longer;
        foreach (var r in rod.knob.GetComponentsInChildren<Renderer>()) r.enabled = false;
        // Along the pin, outwards at -x: a waist by the arm, the belly where the fingers close, a cut end.
        var path = new List<Vector3>();
        for (int i = 0; i <= 14; i++) path.Add(Vector3.right * Mathf.Lerp(0.015f, -0.019f, i / 14f));
        Small("Whittled knob", Tube.Along(path, u => 0.006f + 0.0036f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 1.3f)), 11), Stained(new Color(0.4f, 0.3f, 0.2f), 0.35f), rod.knob);
    }

    /// The mended net: its rim wound with cord, new pale meshes knotted in.
    void Mesh(Color cord)
    {
        bool mended = Gear.Level(Gear.Thing.Net) > 0;
        netCord.SetColor("_BaseColor", mended ? cord * new Color(1.3f, 1.12f, 0.8f) : cord);
        netRim.SetColor("_BaseColor", mended ? new Color(0.42f, 0.29f, 0.16f) : new Color(0.62f, 0.63f, 0.62f));
        netRim.SetFloat("_Metallic", mended ? 0 : 0.9f);
    }
}
