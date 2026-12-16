using UnityEngine;

/// The cup that someone left on the rock behind the fall. It is held out into the falling water, drunk from, and put back for whoever comes next.
public class Dipper : Chore
{
    public Transform cup;
    public AudioClip[] splashes;

    const float Out = 1.1f, Full = 2.3f, Sip = 3.3f, Empty = 5.1f, Done = 6;
    static readonly Vector3 Rest = new(-0.07f, -0.2f, 0.36f);

    Grip grip;
    HandHold hand;
    Vector3 stood;
    Quaternion turned;
    float t = -1;

    public override bool Busy => t >= 0;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (stood, turned) = (cup.position, cup.rotation);
        hand = new HandHold(cup, new Vector3(0, 0.03f, 0), Vector3.up, Vector3.left, 0.034f, 0.03f);
    }

    public override string Offer(CampSpot spot) => !Busy && Is(spot, CampSpot.Kind.Cup) ? "E  컵으로 물 받기" : "";

    public override void Use(CampSpot spot)
    {
        if (Busy || !Is(spot, CampSpot.Kind.Cup)) return;
        t = 0;
        grip = new Grip(cup, eye);
        walker.Seated = true; // the rock is slippery: the feet stay where they are
    }

    public override void Tick(float dt, Press press)
    {
        if (!Busy) return;
        float was = t;
        t += dt;
        bool Now(float at) => was < at && t >= at;
        if (t < Empty)
        {
            float reach = Ease(0.5f, Out, t) * (1 - Ease(Full, Full + 0.7f, t)), drink = Ease(Sip, Sip + 0.6f, t) * (1 - Ease(Empty - 0.5f, Empty, t));
            float heavy = reach * Mathf.Sin(t * 31) * 0.006f; // the fall beats on it
            var at = Vector3.Lerp(Vector3.Lerp(Rest, new Vector3(-0.1f, -0.1f + heavy, 0.62f), reach), new Vector3(0, -0.125f, 0.125f), drink);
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
}
