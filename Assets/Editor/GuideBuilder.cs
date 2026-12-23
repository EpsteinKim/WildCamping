using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// What to do next, where, and with which thing: the guide on the player and the pass that draws its outlines. Call it last, after the map, the rods and the boat.
public static class GuideBuilder
{
    public static void Add(GameObject player, Terrain ground)
    {
        var go = new GameObject("Glow");
        var volume = go.AddComponent<CustomPassVolume>();
        volume.isGlobal = true;
        volume.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;
        volume.targetCamera = player.GetComponentInChildren<Camera>();
        var pass = (GlowPass)volume.AddPassOfType(typeof(GlowPass));
        pass.name = "Glow";
        pass.shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/Glow.shader");
        var guide = player.AddComponent<Guide>();
        (guide.ground, guide.glow, guide.ink) = (ground, volume, AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/Ink.shader"));
        Survey(player.GetComponent<SketchMap>());
        Debug.Log("GUIDE ADDED");
    }

    /// The map takes its measure from the places and gets its faint country, from the land as it is now.
    public static void Survey(SketchMap map)
    {
        const string at = "Assets/World/map_faint.bytes";
        File.WriteAllBytes(at, map.Survey());
        AssetDatabase.ImportAsset(at, ImportAssetOptions.ForceUpdate);
        map.faint = AssetDatabase.LoadAssetAtPath<TextAsset>(at);
        EditorUtility.SetDirty(map);
        Debug.Log($"GUIDE map {map.dot:0.00} m to a dot from {map.corner}, {map.faint.bytes.Length >> 10} KB");
    }
}
