using UnityEngine;
using UnityEngine.Rendering;

/// The old float of somebody before (OldFloat): from the thirteenth day it rides on the water before the camp. A line cast beyond it and wound in takes it along; from the boat it is lifted out by hand. Then it stands by the bench, and its three fish are in the notebook.
public class Adrift : Chore
{
    const float Out = 18, Takes = 0.55f, Arm = 2.6f, Seen = 4.2f; // m from the bank; m beside the line that it is caught; m it is reached from; s it is looked at
    const float Tall = 0.3f;

    Angler angler;
    Wildlife life;
    Transform look;
    Grip grip;
    HandHold hold;
    bool caught;
    float t = -1, wait;
    int landed = -1;
    Glow.Shape mark;

    public override bool Busy => t >= 0;
    /// While it is on the water.
    public Vector3? At => look && OldFloat.Drifts(Save.Clock()) ? look.position : null;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        angler = GetComponent<Angler>();
        Save.Part("old float", OldFloat.Keep, kept => { OldFloat.Restore(kept); (t, caught, landed) = (-1, false, -1); Show(); });
    }

    void Show()
    {
        bool drifts = OldFloat.Drifts(Save.Clock());
        if (!drifts && !OldFloat.Found) { if (look) look.gameObject.SetActive(false); return; }
        if (drifts && !OldFloat.Keep().placed && !Place()) return;
        if (!look) look = Made();
        look.gameObject.SetActive(true);
        if (OldFloat.Found && !Busy) Lay();
    }

    bool Place()
    {
        if (!Bankside.Find(camper, out var stand, out var over)) return false;
        foreach (int turn in new[] { 32, -32, 24, -24, 40, -40, 16, -16 })
        {
            var p = stand + Quaternion.Euler(0, turn, 0) * over * Out;
            if (!Bankside.Free(camper.ground, p)) continue;
            var kept = OldFloat.Keep();
            (kept.x, kept.z, kept.placed) = (p.x, p.z, true);
            return true;
        }
        return false;
    }

    /// Cork once painted red and white, the red gone to brick and worn through at its shoulder, on a stem of hazel; three notches with the marks of a knife under each, a rag of weed.
    Transform Made()
    {
        var all = new GameObject("Old float").transform;
        static Mesh Turned(float from, float to, System.Func<float, float> wide, int rows, int sides = 14)
        {
            var path = new Vector3[rows];
            for (int i = 0; i < rows; i++) path[i] = new Vector3(0, Mathf.Lerp(from, to, i / (rows - 1f)), 0);
            return Tube.Along(path, k => wide(Mathf.Lerp(from, to, k)), sides);
        }
        Angler.Small("Stem", Turned(-Tall * 0.53f, Tall * 0.47f, y => y > 0.108f ? 0.0068f : 0.0055f + 0.02f * Mathf.Min(0, y + 0.1f), 30), angler.Stained(new Color(0.3f, 0.2f, 0.11f), 0.2f), all);
        Angler.Small("Painted tip", Turned(0.109f, 0.1425f, _ => 0.0072f, 5), angler.Stained(new Color(0.46f, 0.07f, 0.035f), 0.2f), all);
        // Seen from the side the picture lies on it once, and again on its back: no seam.
        var cork = Turned(Foot, Foot + Body, y => 0.039f * Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow((y - 0.014f) / 0.0745f, 2))) + 0.0045f, 30, 28);
        cork.uv = System.Array.ConvertAll(cork.vertices, v => new Vector2(v.x / 0.09f + 0.5f, (v.y - Foot) / Body));
        cork.RecalculateTangents();
        var paint = angler.Stained(Color.white, 0.16f);
        paint.SetTexture("_BaseColorMap", Paint());
        Angler.Small("Cork", cork, paint, all);
        var weed = new Vector3[12];
        for (int i = 0; i < weed.Length; i++) weed[i] = new Vector3(0.01f + 0.012f * i, -0.075f - 0.002f * i * i * 0.5f, 0.01f * Mathf.Sin(i * 0.9f));
        Angler.Small("Weed", Tube.Along(weed, k => 0.006f * (1 - 0.8f * k), 6, 0.3f), angler.Stained(new Color(0.08f, 0.13f, 0.025f), 0.5f), all);
        return all;
    }

    const float Foot = -0.06f, Body = 0.148f; // m: where the cork begins under the middle, and how long it is

    /// Old paint: red above and bone white below, both dulled by sun and water, chipped to the cork most at the shoulder and the waterline, and three notches cut through the white with char rubbed in.
    static Texture2D Paint()
    {
        const int w = 128, h = 192;
        var map = new Texture2D(w, h, TextureFormat.RGB24, true) { name = "Old paint", wrapMode = TextureWrapMode.Clamp };
        var dots = new Color[w * h];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                float y = j / (float)h, broad = Mathf.PerlinNoise(i * 0.045f + 3, j * 0.045f + 7), fine = Mathf.PerlinNoise(i * 0.19f + 30, j * 0.19f + 11), grain = Mathf.PerlinNoise(i * 0.55f, j * 0.55f + 50);
                bool red = y > 0.5f + 0.006f * (fine - 0.5f);
                var c = red ? Color.Lerp(new Color(0.5f, 0.085f, 0.045f), new Color(0.6f, 0.2f, 0.13f), broad * 0.8f) : Color.Lerp(new Color(0.69f, 0.64f, 0.52f), new Color(0.5f, 0.45f, 0.33f), broad * 0.5f + 0.5f * Mathf.InverseLerp(0.2f, 0, y));
                float worn = Mathf.Max(Mathf.Exp(-Mathf.Pow((y - 0.82f) / 0.07f, 2)), 0.9f * Mathf.Exp(-Mathf.Pow((y - 0.5f) / 0.025f, 2))) * 0.3f;
                if (broad * 0.55f + fine * 0.45f > 0.74f - worn) c = Color.Lerp(new Color(0.4f, 0.28f, 0.16f), new Color(0.25f, 0.16f, 0.09f), grain);
                for (int k = 0; k < 3; k++) if (Mathf.Abs(y - (0.38f - 0.1f * k) - 0.012f * (broad - 0.5f)) < 0.009f + 0.004f * (fine - 0.5f)) c = new Color(0.07f, 0.055f, 0.045f);
                dots[j * w + i] = c * (0.86f + 0.22f * grain);
            }
        map.SetPixels(dots);
        map.Apply(true, true);
        return map;
    }

    /// Beside the bench by the fire, its stem stuck in the ground.
    void Lay()
    {
        if (!TryGetComponent<Workbench>(out var bench) || !bench.Top) { look.gameObject.SetActive(false); return; }
        look.SetParent(bench.Top, false);
        look.SetLocalPositionAndRotation(new Vector3(0.235f, 0.115f, 0.05f), Quaternion.Euler(9, 20, -11));
        foreach (var r in look.GetComponentsInChildren<Renderer>()) if (r.name == "Weed") r.enabled = false;
    }

    // ---- on the water

    public override void Tick(float dt, Press press)
    {
        if (Busy) { Hold(dt); return; }
        if ((wait -= dt) < 0) { wait = 1; if (!look || !look.gameObject.activeSelf) Show(); Tell(); }
        if (At is not { } at) return;
        var kept = OldFloat.Keep();
        if (Bankside.Rig(angler) is { } rig && angler.Sim is { Fish: FishState.None, Stuck: false })
        {
            Vector2 p = new(kept.x, kept.z), a = new(rig.x, rig.z), b = new(transform.position.x, transform.position.z), along = (b - a).normalized;
            if (!caught && angler.Reel)
            {
                // The line lies over it and draws on till the hook comes up: from as far as five metres beyond.
                float on = Mathf.Clamp(Vector2.Dot(p - a, along), 0, 5);
                if ((a + along * on - p).sqrMagnitude < Takes * Takes) { caught = true; Hint.Say("옛 찌가 줄에 걸렸다. 그대로 끝까지 감으세요"); if (life) life.Get<Rings>()?.Drop(at, 0.6f, 0.4f); }
            }
            if (caught && Vector2.Dot(p - a, along) < 0.12f) (kept.x, kept.z) = (a.x - along.x * 0.12f, a.y - along.y * 0.12f);
        }
        else if (caught && !angler.Thrown && !angler.LineOut)
        {
            caught = false;
            if (Far(at) < 4.5f) { Take(); return; }
        }
        else if (angler.Sim is { Fish: not FishState.None }) caught = false; // a fish has the line now
        var still = new Vector3(kept.x, 0, kept.z);
        if (Far(still) > 90) return;
        if (!life) life = FindAnyObjectByType<Wildlife>();
        float now = Time.time, level = life ? life.WaterAt(still) : 0;
        still.y = Mathf.Max(level - 0.012f + 0.008f * Mathf.Sin(now * 1.9f), Bankside.Height(camper.ground, still) + 0.05f);
        look.SetPositionAndRotation(still, Quaternion.Euler(13 + 5 * Mathf.Sin(now * 1.1f) + (caught ? 25 : 0), 40 + 12 * Mathf.Sin(now * 0.17f), 6 * Mathf.Sin(now * 1.4f)));
        if (Settings.Now.guide > 0 && Far(still) < 45 && !angler.Engaged) mark = Glow.At(still + Vector3.up * 0.08f, 0.45f, Glow.Warm, 0.2f, -1.3f, mark);
    }

    float Far(Vector3 p) => Vector3.ProjectOnPlane(p - transform.position, Vector3.up).magnitude;

    void Tell()
    {
        // Counted from when it is there, so that what was caught before is not news.
        if (Angler.Catches.Count != landed) { if (landed >= 0 && Angler.Catches.Count > landed && OldFloat.News(Angler.Catches) is { } news) Hint.Explain(news); landed = Angler.Catches.Count; }
        if (At is not { } at || Far(at) > 60) return;
        if (!Hint.Told("old float") && Hint.Rested && Hint.Clear && camper.HandsFree && !(angler && angler.Engaged)) Hint.Once("old float", "야영지 앞 물에 옛 찌가 떠 있다. 그 너머로 던져 오른쪽 버튼으로 감으면 걸려 옵니다");
    }

    public override string Offer(CampSpot spot) => !Busy && At is { } at && Within(at) ? "E  옛 찌 건지기" : "";
    bool Within(Vector3 at) => !walker.HandsFull && !(angler && angler.Engaged) && Far(at) < Arm && Vector3.Angle(at - eye.position, eye.forward) < 25;
    public override void Use(CampSpot spot) { if (!Busy && At is { } at && Within(at)) Take(); }

    void Take()
    {
        OldFloat.Fetched(Save.Clock());
        t = 0;
        grip = new Grip(look, eye, 0.8f);
        hold = HandHold.Pinch(look, new Vector3(0, -0.1f, 0), Vector3.forward, Vector3.left);
        int n = OldFloat.Passed(Angler.Catches);
        Hint.Explain("먼저 여기서 낚던 이의 찌다. 제일 큰 세 마리를 칼로 새겨 두었다. " + (n == 0 ? "N을 눌러 수첩에서 견주어 보세요" : n == 3 ? "셋 다 이미 넘어섰다" : $"그중 {n}마리는 이미 넘어섰다"));
    }

    /// Before the eyes, turned once round so that the notches are seen.
    void Hold(float dt)
    {
        t += dt;
        grip.Hold(dt, new Vector3(-0.03f, -0.045f, 0.4f), Quaternion.Euler(-14, 150 + 75 * Ease(0.8f, 3.6f, t), 10));
        camper.Held[0] = hold;
        if (t < Seen) return;
        t = -1;
        Show();
    }
}
