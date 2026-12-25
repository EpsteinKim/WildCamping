using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// Lying in the sleeping bag: looking about, rolling over, choosing when to wake, closing the eyes.
public class Sleeper : Chore
{
    public Transform bag;
    /// In the bag's own space: where the eyes are when lying down.
    public Vector3 pillow;

    /// For sound. Lay gives true when lying down and false when getting up.
    public event Action<bool> Lay;
    public event Action FellAsleep, Woke;

    enum Act { None, Down, Lie, Sleep, Up }

    Act act;
    float t, yaw, pitch, rolling, told;
    bool rested; // awake again: getting up comes first now
    Vector3 stood, eyeStood, lies;
    readonly Nap nap = new();

    public override bool Busy => act != Act.None;

    public override string Offer(CampSpot spot) => act switch
    {
        // Out of the way of the sky after a while; any key or the wheel brings it back.
        Act.Lie when told > 0 => rested ? $"W  일어나기   E  {nap.Until}까지 더 자기   휠  깰 때 바꾸기   A D  돌아눕기" : $"E  {nap.Until}까지 자기   휠  깰 때 바꾸기   A D  돌아눕기   W  일어나기",
        Act.None when Is(spot, CampSpot.Kind.Bed) && !camper.Seated => "E  눕기",
        _ => "",
    };

    public override void Use(CampSpot spot)
    {
        if (act == Act.Lie) { nap.Begin(); Go(Act.Sleep); return; }
        if (act != Act.None || !Is(spot, CampSpot.Kind.Bed) || camper.Seated) return;
        walker.Seated = walker.Gazing = true;
        Go(Act.Down);
        (stood, eyeStood, yaw, pitch) = (transform.position, eye.localPosition, transform.eulerAngles.y, walker.Pitch);
        lies = bag.TransformPoint(pillow);
        GetComponent<CharacterController>().enabled = false;
        nap.Next();
        rested = false;
        Lay?.Invoke(true);
    }

    void Go(Act next) => (act, t) = (next, 0);

    public override void Tick(float dt, Press press)
    {
        if (act == Act.None) return;
        float before = t;
        t += dt;
        switch (act)
        {
            case Act.Down:
            case Act.Up:
                const float long_ = 2.6f;
                float k = Mathf.SmoothStep(0, 1, t / long_), last = Mathf.SmoothStep(0, 1, before / long_);
                if (act == Act.Down)
                {
                    // Sits first, then leans back and looks out of the open end, over the lake to the sky.
                    transform.Rotate(0, Mathf.DeltaAngle(yaw, Mathf.Atan2(bag.position.x - lies.x, bag.position.z - lies.z) * Mathf.Rad2Deg) * (k - last), 0);
                    walker.Pitch += (-10 - pitch) * (k - last); // the opening of the tent in the middle of the view
                }
                else walker.Pitch += 6 * (k - last);
                float way = act == Act.Down ? t / long_ : 1 - t / long_;
                var foot = new Vector3(lies.x, camper.ground.SampleHeight(lies) + camper.ground.transform.position.y, lies.z);
                transform.position = Vector3.Lerp(stood, foot, Mathf.SmoothStep(0, 1, way * 1.1f));
                eye.localPosition = Vector3.Lerp(eyeStood, Vector3.up * (lies.y - foot.y), Mathf.SmoothStep(0, 1, way * 1.25f - 0.12f));
                if (t < long_) return;
                if (act == Act.Down) { Go(Act.Lie); told = 9; return; }
                GetComponent<CharacterController>().enabled = true;
                walker.Seated = walker.Gazing = false;
                act = Act.None;
                break;
            case Act.Lie:
                nap.Turn(press.push);
                told = press.push != 0 || press.roll != 0 || Keyboard.current?.anyKey.wasPressedThisFrame == true || Controls.Any() ? Mathf.Max(told, 5) : told - dt;
                rolling = Mathf.Lerp(rolling, press.roll * 75, 1 - Mathf.Exp(-5 * dt));
                transform.Rotate(0, rolling * dt, 0);
                if (press.leave && press.roll == 0) { Go(Act.Up); rolling = 0; Lay?.Invoke(false); }
                break;
            case Act.Sleep:
                Hint.Hold(); // nothing is read behind shut lids
                if (!nap.Tick(dt, camper, FellAsleep, Woke)) break;
                Go(Act.Lie);
                told = 9;
                rested = true;
                break;
        }
    }
}

/// Letting time pass with the eyes shut: until when, heavy lids, the hours gone by, and awake again. For whoever lies in the bag or in warm water.
public class Nap
{
    static readonly (string when, float hour)[] Wakes = { ("동틀 무렵", 5), ("아침", 7.5f), ("한낮", 12.5f), ("노을 질 때", 18), ("깊은 밤", 23) };

    enum Act { Shut, Sleep, Open }

    Act act;
    float t, hours;
    int wake;
    Lids lids;

    public string Until => Wakes[wake].when;

    /// Offers the next part of the day that is not just now. Whoever lies down in the evening means to sleep through: offered the deep night, they woke in the dark.
    public void Next()
    {
        if (Wildlife.Hour() is > 19 or < 3) { wake = 0; return; }
        float least = 25;
        for (int i = 0; i < Wakes.Length; i++)
        {
            float wait = Mathf.Repeat(Wakes[i].hour - Wildlife.Hour(), 24);
            if (wait > 1.5f && wait < 23.5f && wait < least) (least, wake) = (wait, i);
        }
    }

    /// One notch of the wheel: another part of the day.
    public void Turn(float push) { if (Mathf.Abs(push) > 0.5f) wake = (wake + (push > 0 ? 1 : Wakes.Length - 1)) % Wakes.Length; }

    public void Begin() => Go(Act.Shut);

    void Go(Act next) => (act, t) = (next, 0);

    /// True once, when the eyes are open again. The player wakes here from now on, and the journey is saved.
    public bool Tick(float dt, Camper camper, Action fellAsleep = null, Action woke = null)
    {
        t += dt;
        switch (act)
        {
            case Act.Shut:
                // Heavy lids: down, a little up again, and shut.
                Shut(Mathf.Max(0.55f * Ease(0, 0.9f, t) * (1 - 0.5f * Ease(0.9f, 1.5f, t)), Ease(1.5f, 2.8f, t)));
                if (t < 3.1f) break;
                hours = Mathf.Max(0.2f, Mathf.Repeat(Wakes[wake].hour - Wildlife.Hour(), 24));
                Day.SkipTo(Wakes[wake].hour, 3.5f);
                fellAsleep?.Invoke();
                Go(Act.Sleep);
                break;
            case Act.Sleep:
                if (t < 1 || Day.Skipping && t < 6) break;
                // The fire burned down meanwhile and the pot went cold; both run on real seconds, 100 to an hour.
                for (float gone = 0; gone < hours * 100; gone += 10)
                {
                    camper.kettle.pot.Pass(10);
                    if (camper.stone) camper.stone.Pass(10);
                    camper.fire.Sim.Tick(10);
                }
                Warmth.Add(Mathf.Max(0, 0.45f - Warmth.Level));
                woke?.Invoke();
                // Behind shut lids: the clouds keep the evening's light for seconds where twigs stand before them, bright spots in the night (TreeCheck.DuskLeft).
                UnityEngine.Rendering.HighDefinition.HDCamera.GetOrCreate(Camera.main).Reset();
                Go(Act.Open);
                break;
            case Act.Open:
                Shut(1 - Mathf.Max(0.35f * Ease(0.2f, 0.8f, t) * (1 - Ease(0.9f, 1.2f, t)), Ease(1.5f, 2.9f, t)));
                if (t < 3) break;
                Next();
                Frame.RestHere();
                return true;
        }
        return false;
    }

    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

    void Shut(float how)
    {
        lids ??= new GameObject("Lids").AddComponent<Lids>();
        lids.Shut = how;
    }
}

/// Eyelids over the view.
public class Lids : MonoBehaviour
{
    float shut;
    Texture2D lid;

    /// 0 open to 1 closed. Draws nothing while open.
    public float Shut { get => shut; set { shut = value; enabled = value > 0; } }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (!lid)
        {
            // Opaque above an edge that arches over the eye and fades out softly.
            const int w = 128, h = 128;
            lid = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (w - 1f) * 2 - 1, edge = 0.32f * (1 - u * u), a = Mathf.SmoothStep(0, 1, (y / (h - 1f) - edge) / 0.16f);
                    lid.SetPixel(x, y, new Color(0.012f, 0.004f, 0.003f, a));
                }
            lid.Apply(false, true);
        }
        GUI.depth = -90;
        GUI.color = Color.white;
        float high = Screen.height;
        GUI.DrawTexture(new Rect(0, Mathf.Lerp(-high * 1.2f, -high * 0.15f, shut), Screen.width, high * 1.2f), lid);
        GUI.DrawTextureWithTexCoords(new Rect(0, Mathf.Lerp(high, high * 0.12f, shut), Screen.width, high), lid, new Rect(0, 1, 1, -1));
        if (shut < 0.9f) return;
        GUI.color = new Color(0.012f, 0.004f, 0.003f, Mathf.InverseLerp(0.9f, 1, shut));
        GUI.DrawTexture(new Rect(0, 0, Screen.width, high), Texture2D.whiteTexture);
    }
}
