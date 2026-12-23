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
        Debug.Log("GUIDE ADDED");
    }
}
