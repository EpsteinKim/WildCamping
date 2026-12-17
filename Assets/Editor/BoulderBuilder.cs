using System.Linq;
using UnityEditor;
using UnityEngine;

/// Large rocks in the lake within a cast of the shore, for the mandarin fish that lie between them. They are trees of the terrain like all other rocks, so the fish, the fry and the boat find them by themselves.
/// Call it after everything that clears trees away.
public static class BoulderBuilder
{
    /// The middle of each heap, on ground one to two metres under water. Found with SpeciesCheck.Heaps.
    public static readonly Vector2[] Heaps = { };

    public static void Add(GameObject player, Terrain ground) => Lay(ground, Heaps);

    public static void Lay(Terrain ground, Vector2[] heaps)
    {
        var data = ground.terrainData;
        var origin = ground.transform.position;
        var trees = data.treeInstances.ToList();
        // How high each rock stands over its foot when unscaled; the flat ones are of no use here.
        var tall = data.treePrototypes.Select((p, i) => (i, box: Box(p.prefab))).Where(r => r.i is >= 5 and < 18)
            .OrderByDescending(r => r.box.max.y / Mathf.Max(r.box.size.x, r.box.size.z)).Take(6).ToArray();
        var rng = new System.Random(8);
        float R(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());
        foreach (var heap in heaps)
            for (int i = 0; i < 5; i++)
            {
                // Three come through the surface and are seen from the shore, the others lie below.
                var at = heap + (Vector2)(Quaternion.Euler(0, 0, i * 72 + R(-18, 18)) * Vector2.right) * (i == 0 ? 0 : R(1.9f, 2.9f));
                float bed = ground.SampleHeight(new Vector3(at.x, 0, at.y)) + origin.y, top = i == 0 ? 0.85f : i == 2 ? 0.45f : i == 3 ? 0.2f : R(-0.7f, -0.35f);
                var (kind, box) = tall[rng.Next(tall.Length)];
                float size = Mathf.Max(0.75f, (top - bed) / box.max.y), wide = Mathf.Min(size, 3.4f / Mathf.Max(box.size.x, box.size.z));
                // Trees.Stand sinks it on a slope by its width.
                var up = data.GetInterpolatedNormal((at.x - origin.x) / data.size.x, (at.y - origin.z) / data.size.z);
                size += wide * 0.4f * Mathf.Sqrt(Mathf.Max(0, 1 - up.y * up.y)) / up.y / box.max.y;
                Debug.Log($"BOULDER {kind} of {box.size} high {box.max.y:0.00}, bed {bed:0.0}, size {size:0.0} by {wide:0.0}");
                trees.Add(new TreeInstance
                {
                    position = new Vector3((at.x - origin.x) / data.size.x, 0, (at.y - origin.z) / data.size.z), prototypeIndex = kind, rotation = R(0, Mathf.PI * 2),
                    widthScale = Mathf.Max(0.75f, wide), heightScale = size, color = Color.white, lightmapColor = Color.white,
                });
            }
        data.SetTreeInstances(trees.ToArray(), true);
        Debug.Log($"BOULDERS LAID {heaps.Length} heaps");
    }

    static Bounds Box(GameObject prefab)
    {
        var parts = prefab.GetComponentsInChildren<MeshFilter>();
        var box = new Bounds(parts[0].transform.TransformPoint(parts[0].sharedMesh.bounds.center), Vector3.zero);
        foreach (var v in parts[0].sharedMesh.vertices) box.Encapsulate(parts[0].transform.TransformPoint(v));
        return box;
    }
}
