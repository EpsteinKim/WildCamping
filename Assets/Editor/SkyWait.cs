using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// The sky's soft light is worked out on the GPU and read back, and without play mode nothing lets it arrive: every picture tool drew the shade with none, or with that of the hour before.
[InitializeOnLoad]
static class SkyWait
{
    internal static bool Off;
    static SkyWait() { if (Application.isBatchMode) RenderPipelineManager.endContextRendering += (_, _) => { if (!Off) AsyncGPUReadback.WaitAllRequests(); }; }
}
