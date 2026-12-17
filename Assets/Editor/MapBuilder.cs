using UnityEngine;

/// The hand-drawn map in the notebook. Call it after PlacesBuilder and StreamBuilder.
public static class MapBuilder
{
    public static void Add(GameObject player, Terrain ground)
    {
        player.AddComponent<SketchMap>().ground = ground;
        player.GetComponent<Journal>().rustles = SoundBuilder.Takes("Camp/page");
        Debug.Log("MAP ADDED");
    }
}
