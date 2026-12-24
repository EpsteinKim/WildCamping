using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// Lets stones down until they lie on what is under them. Several of the forest's thirteen stand on a narrow foot, and on a knoll or a bank the slope at the middle says little
/// about the ground under the rim: light showed under them, and from low down one looked straight through.
public static class StoneBed
{
    const int Cells = 8;
    const float Share = 0.72f, Gap = 0.08f; // so much of its breadth has to come this near the ground; beyond that a stone bulges anyway
    const float Edge = 0.45f; // of its height: one that hangs by more lies over an edge
    static readonly Regex Stone = new(@"^rock_\d+_look");
    static readonly Dictionary<Mesh, Vector3[]> shapes = new();

    /// How far a stone hangs too high, in metres, and how high it is itself. `under` measures from a point down to what is there.
    static float Hang(GameObject look, Vector3 at, Quaternion turn, Vector3 scale, System.Func<Vector3, float> under, out float high)
    {
        var part = look.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("LOD1"));
        if (!shapes.TryGetValue(part.sharedMesh, out var shape))
            shapes[part.sharedMesh] = shape = part.sharedMesh.vertices.Select(v => look.transform.InverseTransformPoint(part.transform.TransformPoint(v))).ToArray();
        var points = shape.Select(v => at + turn * Vector3.Scale(v, scale)).ToArray();
        var (least, most) = (points[0], points[0]);
        foreach (var p in points) (least, most) = (Vector3.Min(least, p), Vector3.Max(most, p));
        high = most.y - least.y;
        var low = new Vector3?[Cells * Cells];
        foreach (var p in points)
        {
            int cell = Mathf.Min((int)((p.x - least.x) / (most.x - least.x) * Cells), Cells - 1) * Cells + Mathf.Min((int)((p.z - least.z) / (most.z - least.z) * Cells), Cells - 1);
            if (low[cell] is not { } l || p.y < l.y) low[cell] = p;
        }
        var gaps = low.Where(p => p != null).Select(p => under(p.Value)).OrderBy(g => g).ToArray();
        return gaps[(int)((gaps.Length - 1) * Share)] - Gap;
    }

    /// A stone of the scene, on the ground or on another stone, no further than to its middle.
    public static float LetDown(GameObject stone, Terrain ground)
    {
        Physics.SyncTransforms();
        float Under(Vector3 p)
        {
            float gap = p.y - ground.SampleHeight(p) - ground.transform.position.y;
            foreach (var hit in Physics.RaycastAll(p + Vector3.up * 0.02f, Vector3.down, Mathf.Max(0, gap), ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(stone.transform) && hit.collider is not CharacterController) gap = Mathf.Min(gap, hit.distance);
            return gap;
        }
        var t = stone.transform;
        float hang = Hang(stone, t.position, t.rotation, t.lossyScale, Under, out float high);
        if (hang <= 0) return 0;
        t.position += Vector3.down * Mathf.Min(hang, high * Edge);
        return hang;
    }

    /// Every stone there is. Call it after the last change to the ground and its trees: whenever the list of trees is set anew, they are put back on the ground's height.
    public static void Settle(Terrain ground)
    {
        PlacesBuilder.Follow(ground);
        int let = 0, gone = 0;
        // From below upwards, for some lie on others.
        foreach (var g in Object.FindObjectsByType<LODGroup>().Where(g => Stone.IsMatch(g.name) && g.GetComponentInChildren<MeshRenderer>().bounds.size.y > 0.35f).OrderBy(g => g.transform.position.y))
            if (LetDown(g.gameObject, ground) > 0) let++;
        Debug.Log($"STONES of the scene let down: {let}");

        var data = ground.terrainData;
        var looks = Object.FindAnyObjectByType<Trees>().looks;
        var kept = new List<TreeInstance>();
        let = 0;
        // What frost broke off a great block lies at its foot.
        var rng = new System.Random(31);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        var chips = new List<TreeInstance>();
        foreach (var t in data.treeInstances.Where(t => t.prototypeIndex >= 5 && t.widthScale > 1.2f && t.position.y * data.size.y + ground.transform.position.y is > -0.2f and < 400))
            for (int i = rng.Next(2, 5); i > 0; i--)
            {
                float way = R(0, Mathf.PI * 2), off = t.widthScale * R(0.75f, 1.15f), size = R(0.12f, 0.34f);
                var at = t.position + new Vector3(Mathf.Sin(way) * off / data.size.x, 0, Mathf.Cos(way) * off / data.size.z);
                at.y = data.GetInterpolatedHeight(at.x, at.z) / data.size.y;
                chips.Add(new TreeInstance { position = at, prototypeIndex = 5 + rng.Next(13), rotation = R(0, 6.28f), widthScale = size, heightScale = size * R(0.7f, 1), color = Color.white, lightmapColor = Color.white });
            }
        Debug.Log($"STONES chips at the feet of great ones: {chips.Count}");
        foreach (var t in data.treeInstances.Concat(chips))
        {
            var tree = t;
            if (t.prototypeIndex >= 5)
            {
                var stand = Trees.Stand(data, ground.transform.position, t);
                float hang = Hang(looks[t.prototypeIndex], stand.position, stand.rotation, new Vector3(t.widthScale, t.heightScale, t.widthScale), p => p.y - ground.SampleHeight(p) - ground.transform.position.y, out float high);
                bool lake = stand.position.y < -0.3f; // those in the lake keep their tops where they were laid, over the water or just under it
                if (hang > high * Edge && !lake) { gone++; continue; } // it would long have rolled off
                if (hang > 0)
                {
                    tree.position.y -= hang / data.size.y;
                    if (lake) tree.heightScale *= 1 + hang / high;
                    let++;
                }
            }
            kept.Add(tree);
        }
        data.SetTreeInstances(kept.ToArray(), false);
        Debug.Log($"STONES of the forest let down: {let}, taken from edges: {gone}");
    }
}
