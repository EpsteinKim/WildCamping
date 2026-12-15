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

    // The sky shifts slowly; walking moves the near shore sooner.
    const float Period = 5, Step = 5, Soonest = 2;
    const int Frames = 8; // six faces and the filtering, one a frame

    HDAdditionalReflectionData probe;
    Transform eye;
    Vector3 from;
    float age = float.MaxValue, look;
    int busy;

    void Start()
    {
        probe = GetComponent<HDAdditionalReflectionData>();
        eye = Camera.main.transform;
    }

    void LateUpdate()
    {
        if (RenderPipelineManager.currentPipeline is not HDRenderPipeline drawing) return; // nothing is drawn yet
        probe.enabled = water.isActiveAndEnabled;
        age += Time.deltaTime;
        look -= Time.deltaTime;
        if (busy > 0)
        {
            // The probe's six cameras count time only while they draw, so left alone they would light the land with a sky minutes old.
            drawing.RequestSkyEnvironmentUpdate();
            busy--;
            return; // all faces must come from one place
        }
        if (!probe.enabled || look > 0) return;
        bool due = age > Period || Day.Skipping || age > Soonest && (eye.position - from).sqrMagnitude > Step * Step;
        if (!due) return;
        look = 0.2f;
        if (!Seen()) return;
        from = eye.position;
        age = 0;
        busy = Frames;
        drawing.RequestSkyEnvironmentUpdate();
        float high = from.y - water.transform.position.y;
        transform.position = from + Vector3.down * 2 * high;
        // The box ends just above the water, or the probe would light the whole country.
        var box = probe.influenceVolume;
        box.boxSize = new Vector3(box.boxSize.x, 2 * (high + Above), box.boxSize.z);
        // Mist glows wherever no mountain shades it; in clear air the shadows would cost more than they show.
        probe.frameSettings.SetEnabled(FrameSettingsField.ShadowMaps, Day.Misty);
        probe.RequestRenderNextUpdate();
    }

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
                if (Covers(p) && ground.SampleHeight(p) + ground.transform.position.y < level && !Physics.Linecast(eye.position, p)) return true;
            }
        return false;
    }

    bool Covers(Vector3 p)
    {
        if (water.geometryType == WaterGeometryType.Infinite) return true;
        var d = water.transform.InverseTransformPoint(p);
        return Mathf.Abs(d.x) < 0.5f && Mathf.Abs(d.z) < 0.5f;
    }
}
