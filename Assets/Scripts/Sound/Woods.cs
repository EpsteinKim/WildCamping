using System.Collections.Generic;
using UnityEngine;

/// Where the firs stand: how dense they are around a place, and trees for birds to sit in.
public class Woods
{
    const float Cell = 32, Dense = 18; // trees in a cell of closed forest
    const int Side = (int)(Landscape.Size / Cell), Firs = 3; // Forest.Plant puts the fir kinds first

    readonly List<Vector3>[] cells = new List<Vector3>[Side * Side];

    static Woods last;
    static Terrain of;
    /// Counted once for everyone who asks.
    public static Woods On(Terrain ground)
    {
        if (last == null || of != ground) (last, of) = (new Woods(ground), ground);
        return last;
    }

    Woods(Terrain ground)
    {
        for (int i = 0; i < cells.Length; i++) cells[i] = new List<Vector3>();
        var data = ground.terrainData;
        var origin = ground.transform.position;
        foreach (var t in data.treeInstances)
            if (t.prototypeIndex < Firs)
            {
                var at = origin + Vector3.Scale(t.position, data.size);
                cells[Index(Part(at.x), Part(at.z))].Add(at);
            }
    }

    static float Part(float metres) => (metres + Landscape.Size / 2) / Cell;
    static int Index(float x, float z) => Mathf.Clamp((int)z, 0, Side - 1) * Side + Mathf.Clamp((int)x, 0, Side - 1);

    /// 0 in the open, 1 in closed forest.
    public float Density(Vector3 at)
    {
        float x = Part(at.x) - 0.5f, z = Part(at.z) - 0.5f, u = x - Mathf.Floor(x), v = z - Mathf.Floor(z);
        float low = Mathf.Lerp(cells[Index(x, z)].Count, cells[Index(x + 1, z)].Count, u);
        float high = Mathf.Lerp(cells[Index(x, z + 1)].Count, cells[Index(x + 1, z + 1)].Count, u);
        return Mathf.Clamp01(Mathf.Lerp(low, high, v) / Dense);
    }

    /// The foot of some fir between two distances. False where there is none.
    public bool Tree(Vector3 around, float from, float to, out Vector3 tree)
    {
        for (int i = 0; i < 24; i++)
        {
            var p = around + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(from, to);
            var here = cells[Index(Part(p.x), Part(p.z))];
            if (here.Count == 0) continue;
            tree = here[Random.Range(0, here.Count)];
            float away = new Vector2(tree.x - around.x, tree.z - around.z).magnitude;
            if (away >= from && away <= to) return true;
        }
        tree = default;
        return false;
    }
}
