using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The one way to ask how high the water stands somewhere.
/// HDRP's own query lies after the render pipeline is rebuilt, which a resized window or another quality setting does (Settings.Fit): AsyncTextureSynchronizer frees
/// its buffers but keeps m_CurrentBuffer, then allocates new ones uninitialised and hands them out as valid until the first readback. The query then
/// returns true with NaN or any other number.
public static class WaterLevel
{
    static int frame = -1000;
    static float time = -1000;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Watch()
    {
        (frame, time) = (-1000, -1000);
        RenderPipelineManager.activeRenderPipelineCreated -= Rebuilt;
        RenderPipelineManager.activeRenderPipelineCreated += Rebuilt;
    }

    /// Height of the water at rest where somebody stands: a stream, the tarn, or else the lake.
    public static float Still(Vector3 p) => Brook.Level(p) is var stream && !float.IsNaN(stream) ? stream : Tarn.Holds(p) ? Tarn.Level : 0;

    static void Rebuilt() => (frame, time) = (Time.frameCount, Time.unscaledTime);

    public static float Read(WaterSurface water, WaterSearchParameters search, ref WaterSearchResult found)
    {
        float level = water.transform.position.y;
        if (!WaterReading.Settled(Time.frameCount - frame, Time.unscaledTime - time)) return level;
        bool any = water.ProjectPointOnWaterSurface(search, out found);
        return WaterReading.Sound(any, found.projectedPositionWS.y, level);
    }
}
