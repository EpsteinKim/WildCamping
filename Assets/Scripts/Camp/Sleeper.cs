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

    static readonly (string when, float hour)[] Wakes = { ("동틀 무렵", 5), ("아침", 7.5f), ("한낮", 12.5f), ("노을 질 때", 18), ("깊은 밤", 23) };

    enum Act { None, Down, Lie, Shut, Sleep, Open, Up }

    Act act;
    float t, hours, yaw, pitch, rolling, told;
    int wake;
    Vector3 stood, eyeStood, lies;
    Lids lids;

    public override bool Busy => act != Act.None;

    public override string Offer(CampSpot spot) => act switch
    {
        // Out of the way of the sky after a while; any key or the wheel brings it back.
        Act.Lie when told > 0 => $"{Wakes[wake].when}에 깨기   E  눈 감기   휠  다른 때   A D  돌아눕기   W  일어나기",
        Act.None when Is(spot, CampSpot.Kind.Bed) && !camper.Seated => "E  눕기",
        _ => "",
    };

    public override void Use(CampSpot spot)
    {
        if (act == Act.Lie) { Go(Act.Shut); return; }
        if (act != Act.None || !Is(spot, CampSpot.Kind.Bed) || camper.Seated) return;
        walker.Seated = true;
        Go(Act.Down);
        (stood, eyeStood, yaw, pitch) = (transform.position, eye.localPosition, transform.eulerAngles.y, walker.Pitch);
        lies = bag.TransformPoint(pillow);
        GetComponent<CharacterController>().enabled = false;
        Next();
        Lay?.Invoke(true);
    }

    /// Offers the next part of the day that is not just now.
    void Next()
    {
        float least = 25;
        for (int i = 0; i < Wakes.Length; i++)
        {
            float wait = Mathf.Repeat(Wakes[i].hour - Wildlife.Hour(), 24);
            if (wait > 1.5f && wait < 23.5f && wait < least) (least, wake) = (wait, i);
        }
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
                    walker.Pitch += (-16 - pitch) * (k - last);
                }
                else walker.Pitch += 12 * (k - last);
                float way = act == Act.Down ? t / long_ : 1 - t / long_;
                var foot = new Vector3(lies.x, camper.ground.SampleHeight(lies) + camper.ground.transform.position.y, lies.z);
                transform.position = Vector3.Lerp(stood, foot, Mathf.SmoothStep(0, 1, way * 1.1f));
                eye.localPosition = Vector3.Lerp(eyeStood, Vector3.up * (lies.y - foot.y), Mathf.SmoothStep(0, 1, way * 1.25f - 0.12f));
                if (t < long_) return;
                if (act == Act.Down) { Go(Act.Lie); told = 9; return; }
                GetComponent<CharacterController>().enabled = true;
                walker.Seated = false;
                act = Act.None;
                break;
            case Act.Lie:
                if (Mathf.Abs(press.push) > 0.5f) wake = (wake + (press.push > 0 ? 1 : Wakes.Length - 1)) % Wakes.Length;
                told = press.push != 0 || press.roll != 0 || Keyboard.current?.anyKey.wasPressedThisFrame == true ? Mathf.Max(told, 5) : told - dt;
                rolling = Mathf.Lerp(rolling, press.roll * 75, 1 - Mathf.Exp(-5 * dt));
                transform.Rotate(0, rolling * dt, 0);
                if (press.leave && press.roll == 0) { Go(Act.Up); rolling = 0; Lay?.Invoke(false); }
                break;
            case Act.Shut:
                // Heavy lids: down, a little up again, and shut.
                Shut(Mathf.Max(0.55f * Ease(0, 0.9f, t) * (1 - 0.5f * Ease(0.9f, 1.5f, t)), Ease(1.5f, 2.8f, t)));
                if (t < 3.1f) break;
                hours = Mathf.Max(0.2f, Mathf.Repeat(Wakes[wake].hour - Wildlife.Hour(), 24));
                Day.SkipTo(Wakes[wake].hour, 3.5f);
                FellAsleep?.Invoke();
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
                Woke?.Invoke();
                Go(Act.Open);
                break;
            case Act.Open:
                Shut(1 - Mathf.Max(0.35f * Ease(0.2f, 0.8f, t) * (1 - Ease(0.9f, 1.2f, t)), Ease(1.5f, 2.9f, t)));
                if (t < 3) break;
                Go(Act.Lie);
                told = 9;
                Next();
                Frame.RestHere();
                break;
        }
    }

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
