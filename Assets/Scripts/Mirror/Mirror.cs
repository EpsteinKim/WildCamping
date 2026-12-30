using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// What the water mirrors where the screen does not show it: past the edges of the picture and behind the rod, a hand or a midge.
/// The picture is taken from the eye's own mirror image below the surface. Every ray that leaves the eye and bounces off flat water runs on a line
/// through that point, so the mountains stand in it exactly where the screen-space reflection puts them, whichever way the eye turns.
public class Mirror : MonoBehaviour
{
    public WaterSurface water;
    public Terrain ground;
    public ComputeShader clean; // MirrorClean.compute

    // The sky shifts slowly; walking moves the near shore sooner.
    const float Period = 5, Step = 5, Soonest = 2;
    // Six faces and the filtering. The big terrain keeps 190 MB for every camera that draws it, and HDRP takes a camera back only after three frames:
    // a face a frame needs three cameras, a face every third frame always gets the same one.
    const double Never = -1e9, Stale = 0.2, Wrong = 0.5; // hours: to draw it anew, and not to show it any more
    const int Gap = 3, Frames = 8 * Gap;

    /// HDRP draws no face of a probe in a frame that stands here already.
    static readonly FieldInfo Drawn = typeof(HDProbe).GetField("m_LastStepFrameCount", BindingFlags.NonPublic | BindingFlags.Instance);
    /// Lake and pond take turns, for the same reason.
    static Mirror drawing;

    HDAdditionalReflectionData probe;
    Transform eye;
    Vector3 from;
    double hour, shown = Never; // of the picture that is being drawn, and of the one on the water
    float age = float.MaxValue, look;
    int busy;
    bool again;

    void Start()
    {
        probe = GetComponent<HDAdditionalReflectionData>();
        eye = Camera.main.transform;
    }

    void LateUpdate()
    {
        if (RenderPipelineManager.currentPipeline is not HDRenderPipeline pipeline) return; // nothing is drawn yet
        if (probe.enabled && !water.isActiveAndEnabled)
        {
            probe.enabled = false;
            if (probe.realtimeTexture) probe.realtimeTexture.Release(); // HDRP makes it anew when it is drawn again
            (age, busy, shown) = (float.MaxValue, 0, Never);
            if (drawing == this) drawing = null;
        }
        // After a leap in time, by sleep or a loaded save, the old picture would lie on the water, that of the night pitch-black in the morning.
        // Until there is a new one the plain sky is mirrored. Without any weight HDRP would not draw the probe either.
        probe.weight = System.Math.Abs(Save.Clock() - shown) < Wrong ? 1 : 0.001f;
        bool rests = Time.frameCount % Gap != 0;
        if (rests) Drawn?.SetValue(probe, Time.frameCount);
        age += Time.deltaTime;
        look -= Time.deltaTime;
        if (busy > 0)
        {
            // The probe's six cameras count time only while they draw, so left alone they would light the land with a sky minutes old.
            if (!rests) pipeline.RequestSkyEnvironmentUpdate();
            if (--busy > 0) return; // all faces must come from one place
            drawing = null;
            if (again) age = float.MaxValue; else shown = hour;
            return;
        }
        if (!water.isActiveAndEnabled || look > 0 || drawing) return;
        bool due = age > Period || Day.Skipping || System.Math.Abs(Save.Clock() - hour) > Stale || age > Soonest && (eye.position - from).sqrMagnitude > Step * Step;
        if (!due) return;
        look = 0.2f;
        if (!Seen()) return;
        probe.enabled = true; // not before: HDRP draws a probe unasked when it is switched on, and at a place and an hour of its own
        from = eye.position;
        // HDRP lights the land in a face with the sky's light as it was when that face was last drawn. Who comes out of the woods at dusk would for five seconds
        // see the land and the mist of an hour ago shine in the water, far brighter than the sky: then it is drawn twice, and only the second is shown.
        again = System.Math.Abs(Save.Clock() - hour) > Stale;
        hour = Save.Clock();
        age = 0;
        busy = Frames;
        drawing = this;
        pipeline.RequestSkyEnvironmentUpdate();
        float high = from.y - water.transform.position.y;
        transform.position = from + Vector3.down * 2 * high;
        // The box ends just above the water, or the probe would light the whole country.
        var box = probe.influenceVolume;
        box.boxSize = new Vector3(box.boxSize.x, 2 * (high + Above), box.boxSize.z);
        // Mist glows wherever no mountain shades it; in clear air the shadows would cost more than they show.
        probe.frameSettings.SetEnabled(FrameSettingsField.ShadowMaps, Day.Misty);
        probe.RequestRenderNextUpdate();
    }

    void OnEnable() => Watch(true);
    void OnDisable() { Watch(false); if (drawing == this) drawing = null; }

    const int Most = 16384;
    ComputeBuffer bad;
    int told; // faces already spoken of

    /// The checks, which play nothing, call it round their pictures (MirrorBuilder.Take).
    public void Watch(bool on)
    {
        RenderPipelineManager.endCameraRendering -= Clean;
        if (on) RenderPipelineManager.endCameraRendering += Clean;
        else { bad?.Release(); bad = null; }
    }

    /// A face is drawn, and not yet blurred: HDRP does that with the next camera. One pixel that is no number, of any material, would spoil all that stands by the water.
    /// It is blotted out, and named: the material that made it has to be mended.
    void Clean(ScriptableRenderContext context, Camera by)
    {
        if (by.cameraType != CameraType.Reflection || !clean || (by.transform.position - transform.position).sqrMagnitude > 1e-4f) return;
        if (!probe) probe = GetComponent<HDAdditionalReflectionData>();
        var picture = probe.realtimeTexture;
        if (!picture) return;
        var way = by.transform.forward;
        int face = Mathf.Abs(way.x) > 0.7f ? way.x > 0 ? 0 : 1 : Mathf.Abs(way.y) > 0.7f ? way.y > 0 ? 2 : 3 : way.z > 0 ? 4 : 5;
        bad ??= new ComputeBuffer(Most + 1, 4);
        var cmd = CommandBufferPool.Get("Mirror clean");
        cmd.SetBufferData(bad, None, 0, 0, 1);
        cmd.SetComputeIntParam(clean, "_Face", face);
        cmd.SetComputeIntParam(clean, "_Size", picture.width);
        for (int pass = 0; pass < 2; pass++) cmd.SetComputeBufferParam(clean, pass, "_Bad", bad);
        cmd.SetComputeTextureParam(clean, 0, "_Seen", picture);
        cmd.DispatchCompute(clean, 0, picture.width / 8, picture.width / 8, 1);
        cmd.SetComputeTextureParam(clean, 1, "_Mirror", picture, 0);
        cmd.DispatchCompute(clean, 1, Most / 64, 1, 1);
        if ((told & 1 << face) == 0) cmd.RequestAsyncReadback(bad, 8, 0, read =>
        {
            if (read.hasError || (told & 1 << face) != 0 || read.GetData<uint>() is var n && n[0] == 0) return;
            told |= 1 << face;
            Debug.LogWarning($"MIRROR {name}: {n[0]} pixels of {(CubemapFace)face} are no number, one at {n[1] & 2047},{n[1] >> 11 & 2047}, seen from {transform.position} at {Save.Clock():0.0} h. They are blotted out; the material there is to be mended.");
        });
        context.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }
    static readonly uint[] None = { 0 };

    public const float Above = 0.7f;

    /// Whether any water lies open before the eye. In the forest the picture is not needed and the frame has no time to spare.
    bool Seen()
    {
        float level = water.transform.position.y;
        if (eye.position.y < level) return false;
        for (int yaw = -50; yaw <= 50; yaw += 10)
            for (float away = 4; away < 3000; away *= 1.6f)
            {
                var p = eye.position + Quaternion.Euler(0, eye.eulerAngles.y + yaw, 0) * Vector3.forward * away;
                p.y = level;
                if (Open(p)) return true;
            }
        // Far below, the water is small and not in line with the horizon: look where the eye looks, or at a pond itself.
        if (eye.position.y - level < 30) return false;
        if (water.geometryType != WaterGeometryType.Infinite)
        {
            var middle = water.transform.position;
            return Vector3.Angle(middle - eye.position, eye.forward) < 60 && Open(middle);
        }
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 1; y++)
            {
                var way = eye.rotation * new Vector3(x * 0.48f, y * 0.28f, 1);
                if (way.y < -0.02f && Open(eye.position + way * ((level - eye.position.y) / way.y))) return true;
            }
        return false;
    }

    /// Water there, and nothing between. The eye sits within the player's own collider, which can stop the ray at once: then it starts in front of it.
    bool Open(Vector3 p)
    {
        if (!Covers(p) || ground.SampleHeight(p) + ground.transform.position.y > p.y + 0.01f) return false;
        if (!Physics.Linecast(eye.position, p, out var hit)) return true;
        return hit.transform.root == eye.root && !Physics.Linecast(eye.position + (p - eye.position).normalized * 2, p);
    }

    bool Covers(Vector3 p)
    {
        if (water.geometryType == WaterGeometryType.Infinite) return true;
        var d = water.transform.InverseTransformPoint(p);
        return Mathf.Abs(d.x) < 0.5f && Mathf.Abs(d.z) < 0.5f;
    }
}
