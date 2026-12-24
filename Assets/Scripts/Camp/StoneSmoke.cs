using UnityEngine;

/// The smoke off what burns on the hot stone (HotStone), drawn as ribbons instead of particles: seen from the kneeling cook's eye small puffs
/// read as a row of balls by day and as nothing by night. As smoke off a pan or an incense stick: a narrow smooth band for the first 15 cm, then
/// it waves in bends that grow with height and travel upward, widens to 15 to 20 cm and thins to nothing; one thick ribbon and one thin a piece,
/// crossing and parting; the wind takes it only from 15 cm up. Smoke.shader (_Ribbon) gives it soft edges and lights it with the fire.
/// One material for all, nothing allocated once made. HotStone.Step calls it every frame, so ribbons fade when a piece is taken or cools.
public class StoneSmoke : MonoBehaviour
{
    const int Places = 6, Each = 2, Points = 18;
    const float High = 0.7f, Calm = 0.15f;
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
        // Narrow and even while it rises straight, then wide: 1.2 cm at the foot, 2 cm at 15 cm, 18 cm at the top.
        var width = new AnimationCurve(new Keyframe(0, 0.012f), new Keyframe(Calm / High, 0.02f), new Keyframe(0.55f, 0.12f), new Keyframe(1, 0.28f)); // wider as it rises, or it read as a rod of light
        lines = new LineRenderer[Places * Each];
        for (int i = 0; i < lines.Length; i++)
        {
            var line = new GameObject("smoke ribbon").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = look;
            (line.useWorldSpace, line.positionCount, line.widthCurve, line.widthMultiplier) = (true, Points, width, i % Each == 0 ? 1 : 0.55f);
            (line.alignment, line.textureMode, line.numCapVertices, line.numCornerVertices) = (LineAlignment.View, LineTextureMode.Stretch, 0, 2);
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
        var drift = new Vector3(wind.x, 0, wind.y) * Mathf.Min(wind.z, 8) * 0.06f; // metres at the top per metre a second of wind
        // The bends lie across the view: a ribbon faces the eye, and one bent towards it or away was seen as a straight rod.
        var eye = Camera.main;
        Vector3 across = eye ? Vector3.ProjectOnPlane(eye.transform.right, Vector3.up).normalized : Vector3.right, deep = Vector3.Cross(across, Vector3.up);
        for (int s = 0; s < Places; s++)
        {
            // It thickens as the piece burns and thins slowly when it is turned, taken or cools.
            shown[s] = Mathf.MoveTowards(shown[s], wanted[s], dt * (wanted[s] > shown[s] ? 0.8f : 0.3f));
            wanted[s] = 0;
            for (int r = 0; r < Each; r++)
            {
                var line = lines[s * Each + r];
                // The thick one as it begins, the thin one too once it burns.
                float k = Mathf.Clamp01(shown[s] * 2.5f - r * 0.8f);
                bool on = k > 0.01f;
                if (line.enabled != on) line.enabled = on;
                if (!on) continue;
                float seed = s * 7.31f + r * 2.17f;
                var foot = feet[s] + along[s] * (r == 0 ? -0.02f : 0.035f) + Vector3.up * 0.005f;
                // The slow lean of the whole column, so that the two cross and part.
                var lean = new Vector3(Mathf.PerlinNoise(seed, clock * 0.07f) - 0.5f, 0, Mathf.PerlinNoise(clock * 0.07f, seed) - 0.5f);
                for (int j = 0; j < Points; j++)
                {
                    float h = j / (Points - 1f), y = h * High, free = Mathf.Max(0, y - Calm) / (High - Calm);
                    // Bends that travel upward and grow with height: 12 cm long low down, 25 cm at the top, as wide as a third of their length.
                    float wave = y / Mathf.Lerp(0.12f, 0.25f, free) * Mathf.PI * 2 - clock * 2.2f + seed;
                    var bend = (across * Mathf.Sin(wave) + deep * (0.4f * Mathf.Cos(wave * 0.83f + seed))) * (0.16f * free * (0.6f + 0.4f * Mathf.PerlinNoise(seed + clock * 0.3f, h * 2))); // 5 cm was lost from the kneeling eye, which looks down along it
                    path[j] = foot + Vector3.up * y + (drift + lean * 0.12f) * (free * free) + bend;
                }
                line.SetPositions(path);
                float grey = Mathf.Lerp(0.82f, 0.62f, shown[s]);
                var colour = new Color(grey, grey, grey, Mathf.Clamp01(k * (0.3f + 0.55f * shown[s])));
                (line.startColor, line.endColor) = (colour, colour);
            }
        }
    }
}
