using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Looks at the shallows in edit mode. Pictures and measurements go to Logs/shallows.
public static class ShallowsCheck
{
    static Terrain Ground => GameObject.Find("Ground").GetComponent<Terrain>();

    /// The world without the shallows, kept as a scene of its own, and its heights and stones as plain numbers.
    public static void World()
    {
        WorldBuilder.Build();
        Directory.CreateDirectory("Logs/shallows");
        var data = Ground.terrainData;
        int n = data.heightmapResolution;
        var h = data.GetHeights(0, 0, n, n);
        using (var f = new BinaryWriter(File.Create("Logs/shallows/heights.f32")))
            foreach (float y in h) f.Write(y * Landscape.Height + Landscape.Bottom);
        File.WriteAllLines("Logs/shallows/trees.txt", data.treeInstances.Select(t => $"{t.prototypeIndex} {t.position.x * data.size.x - Landscape.Size / 2:0.0} {t.position.z * data.size.z - Landscape.Size / 2:0.0} {t.widthScale:0.00}"));
        var player = GameObject.Find("Player").transform.position;
        var boat = Object.FindAnyObjectByType<Boat>();
        Debug.Log($"HEIGHTS {n} player {player} boat {boat.home.position} isle {boat.isle.position}");
        Debug.Log("SURVEYED");
    }
}
