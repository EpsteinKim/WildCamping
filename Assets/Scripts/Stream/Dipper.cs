using UnityEngine;

/// The cup that someone left on the rock behind the fall. It is held out into the falling water, drunk from, and put back for whoever comes next.
public class Dipper : Chore
{
    public Transform cup;
    public AudioClip[] splashes;
    public Renderer water; // in the cup

    const float Out = 1.1f, Full = 2.3f, Sip = 4.1f, Empty = 5.9f, Done = 6.8f;
    static readonly Vector3 Rest = new(-0.07f, -0.2f, 0.36f), Seen = new(-0.03f, -0.17f, 0.27f);
    static readonly int BrothId = Shader.PropertyToID("_Broth"), BoilId = Shader.PropertyToID("_Boil");

    Grip grip;
    HandHold hand;
    Vector3 stood;
    Quaternion turned;
    float t = -1, yaw, pitch, turn, look;

    public override bool Busy => t >= 0;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (stood, turned) = (cup.position, cup.rotation);
        hand = new HandHold(cup, new Vector3(0, -0.012f, 0), Vector3.up, Vector3.left, 0.037f, 0.03f); // as Flask holds it
        water.gameObject.SetActive(false);
    }

    public override string Offer(CampSpot spot) => !Busy && Is(spot, CampSpot.Kind.Cup) ? "E  컵으로 물 받기" : "";

    public override void Use(CampSpot spot)
    {
        if (Busy || !Is(spot, CampSpot.Kind.Cup)) return;
        t = 0;
        grip = new Grip(cup, eye);
        var face = new Vector3(Brook.Face.x, 0, Brook.Face.y);
        (yaw, pitch, turn, look) = (Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(face).eulerAngles.y), 4 - walker.Pitch, 0, 0);
        walker.Seated = true; // the rock is slippery: the feet stay where they are
    }

    public override void Tick(float dt, Press press)
    {
        if (!Busy) return;
        float was = t;
        t += dt;
        bool Now(float at) => was < at && t >= at;
        // Round to the water with the cup, and back again to put it down. Only the change is added, so the eyes stay free.
        float way = Ease(0.35f, Out, t) * (1 - Ease(Empty - 0.2f, Done - 0.2f, t));
        transform.Rotate(0, yaw * (way - turn), 0);
        walker.Pitch += pitch * (way - turn);
        turn = way;
        // A look into the full cup before it is drunk.
        float down = Ease(Full + 0.2f, Full + 0.8f, t) * (1 - Ease(Sip, Sip + 0.5f, t));
        walker.Pitch += 20 * (down - look);
        look = down;
        Fill(Ease(Out + 0.1f, Full - 0.2f, t) * (1 - Ease(Sip + 0.5f, Empty - 0.3f, t)), 1 - Ease(Full, Full + 1.6f, t));
        if (t < Empty)
        {
            float reach = Ease(0.5f, Out, t) * (1 - Ease(Full, Full + 0.7f, t)), drink = Ease(Sip, Sip + 0.6f, t) * (1 - Ease(Empty - 0.5f, Empty, t));
            float heavy = reach * Mathf.Sin(t * 31) * 0.006f; // the fall beats on it
            var at = Vector3.Lerp(Vector3.Lerp(t < Out ? Rest : Seen, new Vector3(-0.1f, -0.1f + heavy, 0.62f), reach), new Vector3(0, -0.125f, 0.125f), drink);
            grip.Hold(dt, at, Quaternion.Euler(-42 * drink, 0, 0), 1 - drink * 0.9f);
        }
        else
        {
            float k = Mathf.SmoothStep(0, 1, (t - Empty) / (Done - Empty));
            if (Now(Empty)) grip.Again();
            cup.SetPositionAndRotation(Vector3.Lerp(cup.position, stood, k), Quaternion.Slerp(cup.rotation, turned, k));
        }
        if (Now(Out)) Voices.Play(splashes, cup.position, 0.8f, 2, 1.3f);
        if (Now(Sip + 1)) Hint.Say(Hint.First("cup") ? "이가 시리게 차다. 바닥에 글씨가 긁혀 있다. 「마시고 엎어 둘 것」" : "이가 시리게 차다");
        camper.Held[0] = hand;
        if (t < Done) return;
        cup.SetPositionAndRotation(stood, turned);
        walker.Seated = false;
        t = -1;
    }

    /// How full the cup is, and how much the water in it still moves.
    void Fill(float full, float stir)
    {
        if (water.gameObject.activeSelf != full > 0.02f) water.gameObject.SetActive(full > 0.02f);
        if (full <= 0.02f) return;
        water.transform.localPosition = Vector3.up * Mathf.Lerp(0.006f, 0.05f, full);
        water.transform.localScale = Vector3.one * Mathf.Lerp(0.0275f, 0.0325f, full); // the cup is wider at the top, as in Flask.Level
        var block = new MaterialPropertyBlock();
        block.SetVector(BrothId, new Vector4(0.13f, 0.19f, 0.2f, 0.85f)); // clear and cold over grey steel
        block.SetVector(BoilId, new Vector4(0, 0, 0, 0));
        water.SetPropertyBlock(block);
        // Level whatever the hand does, and rocking while it is fresh.
        water.transform.rotation = Quaternion.Euler(4 * stir * Mathf.Sin(t * 17), 0, 4 * stir * Mathf.Sin(t * 13 + 1));
    }
}
