using UnityEngine;

/// The smoke off what burns on the hot stone (HotStone), drawn as a few rising ribbons a piece instead of particles: seen from the kneeling
/// cook's eye small puffs read as a row of balls by day and as nothing by night. Each ribbon is a line of points from the piece up to 70 cm,
/// 1 cm wide at its foot and 10 at the top, each point carried by a slow curl of noise and by the wind; Smoke.shader (_Ribbon) scrolls long
/// soft streaks up it and lights it with the fire. One material for all, nothing allocated once made.
public class StoneSmoke : MonoBehaviour
{
    const int Places = 6, Each = 3, Points = 12;
    const float High = 0.7f;
    static readonly int WindId = Shader.PropertyToID("_Wind");

    LineRenderer[] lines;
    readonly Vector3[] path = new Vector3[Points];
    readonly float[] wanted = new float[Places], shown = new float[Places];
    readonly Vector3[] feet = new Vector3[Places], along = new Vector3[Places];
    float clock;

    void Make()
    {
        var look = new Material(Shader.Find("WildCamping/Smoke"));
        look.SetFloat("_Ribbon", 1);
        var width = new AnimationCurve(new Keyframe(0, 0.01f), new Keyframe(0.35f, 0.04f), new Keyframe(1, 0.1f));
        lines = new LineRenderer[Places * Each];
        for (int i = 0; i < lines.Length; i++)
        {
            var line = new GameObject("smoke ribbon").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = look;
            (line.useWorldSpace, line.positionCount, line.widthCurve, line.widthMultiplier) = (true, Points, width, 1);
            (line.alignment, line.textureMode, line.numCapVertices, line.numCornerVertices) = (LineAlignment.View, LineTextureMode.Stretch, 0, 0);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            lines[i] = line;
        }
    }

    /// Each step, for the place on the stone a piece lies in: its middle, the way its length runs, and how much it smokes (0 to 1).
    public void Rise(int place, Vector3 middle, Vector3 length, float smoke)
    {
        if (place < 0 || place >= Places) return;
        (feet[place], along[place]) = (middle, length);
        wanted[place] = Mathf.Max(wanted[place], smoke);
    }

    public void Step(float dt)
    {
        if (lines == null) Make();
        clock += dt;
        var wind = Shader.GetGlobalVector(WindId);
        var drift = new Vector3(wind.x, 0, wind.y) * Mathf.Min(wind.z, 8) * 0.05f; // metres at the top per metre a second of wind
        for (int s = 0; s < Places; s++)
        {
            // It thickens as the piece burns and thins slowly when it is turned or taken.
            shown[s] = Mathf.MoveTowards(shown[s], wanted[s], dt * (wanted[s] > shown[s] ? 0.8f : 0.3f));
            wanted[s] = 0;
            for (int r = 0; r < Each; r++)
            {
                var line = lines[s * Each + r];
                // One ribbon as it begins, three by the time it burns.
                float k = Mathf.Clamp01(shown[s] * 3 - r * 0.9f);
                bool on = k > 0.01f;
                if (line.enabled != on) line.enabled = on;
                if (!on) continue;
                float seed = s * 7.31f + r * 2.17f;
                var foot = feet[s] + along[s] * ((r - 1) * 0.045f) + Vector3.up * 0.01f;
                for (int j = 0; j < Points; j++)
                {
                    float h = j / (Points - 1f), lag = clock * 0.35f - h * 1.6f;
                    // Two turns of curl, a slow wide one and a quicker small one: with only the first the ribbons stood as straight as rain.
                    var curl = new Vector3(Mathf.PerlinNoise(seed + lag, 0.37f) - 0.5f, 0, Mathf.PerlinNoise(0.71f, seed + lag) - 0.5f) * (0.015f + 0.16f * h)
                        + new Vector3(Mathf.PerlinNoise(seed * 2 + lag * 2.7f, 3.1f) - 0.5f, 0, Mathf.PerlinNoise(5.3f, seed * 2 + lag * 2.7f) - 0.5f) * (0.07f * h);
                    path[j] = foot + Vector3.up * (h * High) + drift * (h * h) + curl;
                }
                line.SetPositions(path);
                float grey = Mathf.Lerp(0.85f, 0.62f, shown[s]);
                var colour = new Color(grey, grey, grey, Mathf.Clamp01(k * (0.35f + 0.65f * shown[s])));
                (line.startColor, line.endColor) = (colour, colour);
            }
        }
    }
}
