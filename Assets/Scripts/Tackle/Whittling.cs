using UnityEngine;
using static Carving;

/// Whittling a wooden lure by the camp fire (Pouch begins it with twigs and a feather or deer hair in it): the wood held up in the left hand and worked with the right.
/// The wheel changes what is asked, E lets the hands do it (Carving.Work), Tab puts the wood back in the pouch. Then it is on the line, or in the box when the line is out.
public class Whittling : Chore
{
    const float Stroke = 1.1f;
    static readonly Quaternion Upright = Quaternion.LookRotation(HandHold.Ahead(-1), Vector3.up), Inside = Quaternion.Inverse(Upright);

    Angler angler;
    Pouch pouch;
    Transform wood, fingers;
    Grip grip;
    HandHold onWood, onStuff;
    Work work;
    Food tail;
    int strokes;
    /// For sound: a stroke, of the knife or of the fingers with the paint; and it is made (true) or put down.
    public event System.Action<bool> Stroked;
    public event System.Action<bool> Ended;

    public override bool Busy => work != null;
    public override bool Fine => work != null;
    /// Out of the pouch until it is made; a save writes them back into it.
    public Food[] Holds => work is { Made: false } ? new[] { Food.Twigs, tail } : new Food[0];
    public Work Now => work;

    void Awake() => (angler, pouch) = (GetComponent<Angler>(), GetComponent<Pouch>());

    public override string Offer(CampSpot spot) => work?.Says ?? "";
    public override void Use(CampSpot spot) => work?.Next();

    public void Begin(Food with)
    {
        if (!pouch) Awake();
        (work, tail, strokes) = (new Work(with == Food.Hair ? Cut.Hair : 0), with, -1);
        Hint.Past(); // of what was made before
        wood = new GameObject("Lure under the knife").transform;
        wood.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        angler.LureCopy(wood);
        grip = new Grip(wood, eye, 0.7f);
        onWood = HandHold.Pinch(wood, Vector3.zero, Vector3.forward, Inside * HandHold.ThumbSide(-1));
        fingers = new GameObject("Knife hand").transform;
        onStuff = HandHold.Pinch(fingers, Vector3.zero, Inside * HandHold.Ahead(1), Inside * HandHold.ThumbSide(1));
    }

    public override void Tick(float dt, Press press)
    {
        if (work == null) return;
        if (press.pouch && !work.Made) { End(false); return; }
        if (Mathf.Abs(press.push) > 0.5f) work.Turn();
        bool made = work.Made;
        var was = work.Step;
        work.Tick(dt);
        if (work.Step != was) strokes = -1;
        if (work.Made && !made)
        {
            angler.Keep(work.Cut);
            Hint.Say(Name(work.Cut) + "를 깎았다. " + (angler.Carved == All.Count - 1 ? "루어 낚싯대에 달았다. 물가에서 휠로 바꿔 답니다" : "물가에서 휠로 바꿔 답니다"));
        }
        if (work.Step == Step.Done) { End(true); return; }
        bool busy = !work.Choosing && !work.Made;
        int n = (int)(work.T / Stroke);
        if (busy && n != strokes) { strokes = n; Stroked?.Invoke(work.Step == Step.Carve); }

        grip.Hold(dt, new Vector3(-0.045f, -0.035f, 0.36f), Upright);
        float f = work.T / Stroke - n, away = Mathf.Lerp(-0.02f, 0.03f, f < 0.6f ? Ease(0.1f, 0.6f, f) : 1 - Ease(0.6f, 1, f));
        fingers.SetPositionAndRotation(wood.TransformPoint(0, 0.012f, away), wood.rotation);
        camper.Held[0] = onWood;
        if (busy) camper.Held[1] = onStuff;
    }

    void End(bool made)
    {
        work = null;
        Ended?.Invoke(made);
        Pot.Discard(wood.gameObject);
        Pot.Discard(fingers.gameObject);
        if (!made) { pouch.Put(Food.Twigs); pouch.Put(tail); }
    }
}
