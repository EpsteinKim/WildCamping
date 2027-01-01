using UnityEngine;

/// From the water into the hands. A landed fish is brought within reach by the net, through the water to the feet, or on the line; there it stays until a
/// hand has closed round it, and from then on it goes only where that hand goes.
public partial class Angler
{
    const float Taken = 0.6f; // of the lift: within reach
    const float Clear = 0.75f; // of the lift: out of the bag, over the rim
    /// A hand has closed round it.
    public bool InHand { get; private set; }
    /// The left hand is round it: told by Hands.
    public bool Grasped { private get; set; }
    /// Out of the net or the water the right hand takes it first, by the root of the tail, and the left comes under it after. On the line that hand has the rod: the left goes first.
    public bool TailFirst => tailFirst && Sim.Fish == FishState.Landed;
    /// The left hand goes to the fish: to one on the line while it still comes up, to one drawn ashore at once; it stayed at the knob, open round nothing, until the right hand had the tail.
    public bool LeftToFish => Sim.Fish == FishState.Landed && (InHand || ashore || !TailFirst && lift >= (Eel ? 0.45f : 0.15f) * Taken); // early: later the hand crossed before the fish as it came in
    /// One that comes up on the line has not got there yet: the hand waits for it. And where, and how, it will hang.
    public bool Comes => lift < Taken * 0.95f;
    public Pose Hangs => new(eye.TransformPoint(Hung) + Vector3.up * (Belly * fish.Length), Swung(Vector3.up, Armful().lie));
    /// How far the fish on the line still has to come to where it is taken: the hand sets off to that place, not after the fish.
    public Vector3 StillToCome { get; private set; }
    /// 0: the right hand reaches down over the rim of the net, 1: the fish is up in both hands. The fist that took it from above turns it upright on the way.
    public float OutOfNet => fromNet && tailFirst && Sim.Fish == FishState.Landed ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Taken, 1, lift)) : 1;
    /// How far the body bends down to the fish, metres.
    public float Bowed { get; private set; }

    bool aboard; // drawn to the side of the boat, the angler leaning out over it as for letting go (Knees)
    public bool Overboard => Rower.Under && (Kneeling || aboard && lift < 1); // leaning out over the gunwale, looking down
    float leansOut;
    Vector3 alongside; // that place in the boat's own space: she drifts
    bool ashore, fromNet, tailFirst, toKeep; // drawn to the feet; pressed before it was in the hands
    float reaching;
    float swungY; // the small one's height on its way in
    Vector3 landedAt; // where it was when landed: it comes in from there
    Vector3 toFeet; // what a fish drawn ashore still has to come
    Vector3 heldFrom; Quaternion lainFrom; // the point it is held by, and how it lay, when the hand closed

    /// Landed: from here on it is on its way to the hands.
    void Brought()
    {
        (InHand, Grasped, toKeep, reaching, StillToCome) = (false, false, false, 0, Vector3.zero);
        landedAt = Sim.FishPosition + Vector3.up * raised;
        swungY = float.MinValue;
        // A fly rod lifts no fish for two hands: it stays in the water, led to the hand that goes down to it (hwX8vfjP_60, 15 to 38 s). Up on the line, the hand went past before it and came back from the side.
        aboard = Rower.Under && (Big || Way == Tackle.Fly && InArms) && !Eel && !Sim.NetOnly && Bank(out bank);
        ashore = aboard || (Big || Way == Tackle.Fly && InArms) && !Eel && !Sim.NetOnly && !Rower.Under && eye.position.y - waterAt < 2.1f; // from a high rock no hand reaches the water: up on the line
        fromNet = Sim.NetOnly;
        tailFirst = !Eel && InArms && (fromNet || ashore);
        if (fromNet) Netted();
        leansOut = 0;
        if (aboard)
        {
            upright = eye.localPosition;
            alongside = Rower.Under.transform.InverseTransformPoint(bank);
            var side = Flat(bank - transform.position);
            facing = Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg);
        }
    }

    /// Out over the side with the fish drawn there, and back with it in the hands.
    void LeanOut()
    {
        if (Rower.Under) { float level = bank.y; bank = Rower.Under.transform.TransformPoint(alongside); bank.y = level; }
        float was = leansOut, to = lift <= Taken ? lift / Taken : Mathf.InverseLerp(1, Taken, lift);
        leansOut = Mathf.SmoothStep(0, 1, to);
        eye.localPosition = Vector3.Lerp(upright, Knees(), leansOut);
        if (lift <= Taken) transform.Rotate(0, facing * (leansOut - was), 0);
    }

    void ToHands(float dt, int n)
    {
        var body = fish.transform;
        // Measured on the fish as it is bent now, from its snout.
        var hold = TailFirst ? fish.Stem.position : body.TransformPoint(0, 0, Eel ? 0 : Belly);
        // Up on the line within reach in 0.8 s (a big one 1.1 s), the rod lifting it: in 0.66 s the mouth came up 1.3 m in a quarter of a second (RodLiftTip).
        if (aboard && lift < 1) LeanOut();
        if (lift < Taken) lift = netted ? netUp : Mathf.Min(Taken, lift + dt / (Big ? 1.9f : aboard ? 2.2f : netted || ashore ? 1.33f : 1.33f * Mathf.Clamp(Vector3.Distance(landedAt, eye.position) / 3.5f, 1, 1.4f))); // a small one swung in from 4 m: drawn over the water at 6 m/s it was at the hand in 0.6 s (m0101)
        else if (!InHand)
        {
            InHand = TailFirst ? Carried >= 1 : Grasped || reaching > 1.2f;
            reaching += dt;
            if (InHand && !Eel) fish.Struggle();
            (heldFrom, lainFrom) = (hold, body.rotation);
        }
        else lift = Mathf.Min(1, lift + dt * (1 - Taken) / (aboard ? 1.3f : InArms ? 0.8f : 0.55f));

        if (InHand && Eel) fish.Hang(Vector3.Lerp(heldFrom, eye.TransformPoint(Hung), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Taken, 1, lift))), eye.position, dt, Who.nature.wriggle, true);
        else if (InHand)
        {
            float c = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Taken, 1, lift));
            var (at, lie) = Armful();
            var off = Quaternion.Inverse(body.rotation) * (hold - body.position);
            var turn = Quaternion.Slerp(lainFrom, lie, c);
            if (!TailFirst)
            {
                // Taken off the line it is swung over by its axis, as the hand holds it, and rolled into the grip meanwhile.
                Vector3 hung = lainFrom * Vector3.forward, way = Vector3.Slerp(hung, lie * Vector3.forward, c);
                float roll = Vector3.SignedAngle(Swung(hung, lie) * Vector3.up, lainFrom * Vector3.up, hung);
                turn = Quaternion.AngleAxis(roll * (1 - Mathf.SmoothStep(0, 1, c * 1.6f)), way) * Swung(way, lie);
            }
            float taking = Mathf.Sin(Mathf.PI * Mathf.Min(1, Mathf.InverseLerp(Taken, 1, lift) * 1.8f)); // the hands give under its weight before they lift it
            // By the tail alone its head hangs, until the other hand is under it: so it also leaves the net, the head last. Not from the ground, where it lies on that hand: it sank away from the eye before it came up.
            if (TailFirst) turn = Quaternion.AngleAxis((ashore ? 0 : 38) * Mathf.Sin(Mathf.PI * Mathf.Pow(c, 0.6f)), Vector3.Cross(turn * Vector3.forward, Vector3.down)) * turn;
            body.rotation = turn;
            fish.Carry(Vector3.Lerp(heldFrom, at + lie * off, c) - turn * off + (aboard ? 0.3f * Mathf.Sin(c * Mathf.PI) * Vector3.up : Vector3.zero) + Vector3.down * ((ashore ? 0 : 0.006f + 0.016f * Load) * taking * taking), turn, dt, fromNet ? 7 * Mathf.Max(0, 1 - 2 * c) : 0);
        }
        else if (netted)
        {
            var (inBag, lying) = InBag();
            float slide = Mathf.SmoothStep(0, 1, air / 0.35f);
            fish.Carry(inBag + slid * (1 - slide) + Vector3.up * (0.12f * Mathf.Sin(slide * Mathf.PI)), lying, dt, 7);
        }
        else if (ashore)
        {
            var (_, lie) = Armful();
            var feet = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0, 0, 0.42f) + lie * Vector3.forward * (fish.Length * 0.48f);
            Vector3 Lies(Vector3 p) => new(p.x, Mathf.Max(waterAt - 0.03f, GroundAt(p) - BellySize.y), p.z);
            var at = Lies(Vector3.Lerp(Sim.FishPosition, feet, Mathf.SmoothStep(0, 1, lift / Taken)));
            if (aboard) for (int i = 0; i < 60 && Rower.Under && Rower.Under.Covers(at); i++) at += Flat(bank - transform.position).normalized * 0.04f; // round the hull, not through it
            fish.Carry(at, lie, dt);
            toFeet = Lies(feet) - at;
        }
        else
        {
            float up = Mathf.SmoothStep(0, 1, lift / Taken);
            // Swung up in an arc out before the angler, in sight all the way: lifted straight from the feet to the hand it sank below the view for
            // 0.3 s as the hop over it died away (RodLiftTip, second row).
            // Up first, then in: lifted out it rises to the height of the hands while still out over the water, and comes in at that height. Drawn
            // in and up together it was 0.9 m under the eye 1.4 m off, below the view for 0.3 s (RodLiftTip, second row).
            // From where it was landed, not from the sim's fish, which the raised line throws up over two metres (m0101 landsmall: 2.61 m at 0.5 s).
            Vector3 from = landedAt, to = eye.TransformPoint(Hung);
            var swung = Vector3.Lerp(from, to, up);
            if (!Rower.Under)
            {
                if (Big) swung.y = Mathf.Lerp(from.y, to.y, 1 - Mathf.Pow(1 - up, 3));
                else
                {
                    // A small one comes over the surface, then up to the hand from some 2.6 m off, never over it (as filmed: drawn in skimming, lifted the last of the way).
                    // Over the gravel of the beach it hangs on the line above the stones, not through them; and it rises at most 3.5 m/s: from 1.5 m it jumped 1.5 m in 0.2 s.
                    float left = Vector2.Distance(new Vector2(swung.x, swung.z), new Vector2(to.x, to.z)), rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.6f, 0.25f, left));
                    float ground = GroundAt(swung), low = Mathf.Max(from.y, waterAt + 0.02f, ground + 0.05f);
                    swungY = Mathf.MoveTowards(Mathf.Max(swungY, low), Mathf.Min(to.y, Mathf.Lerp(low, to.y, rise)), 3.5f * dt);
                    swung.y = Mathf.Min(to.y, swungY);
                    if (ground < waterAt - 0.02f && swung.y < waterAt + 0.08f && life && (skimIn -= dt) < 0) { skimIn = 0.14f; life.Get<global::Rings>().Drop(new Vector3(swung.x, waterAt, swung.z), 0.35f + fish.Length, 0.5f); } // skimming it cuts and skips over the top
                }
            }
            else swung += Vector3.up * (0.6f * Mathf.Sin(up * Mathf.PI));
            // It hangs from the tip on the line: never up beside it or over it, where the line ran up from the tip to the mouth (RodLiftTip 0.55 s).
            if (!Rower.Under) swung.y = Mathf.Min(swung.y, tip.y - 0.12f - 0.5f * fish.Length);
            // On its line it swings in past the hand and back, a little across, and dies away while the hand closes. Second: from three quarters of the way up, as it comes over.
            float late = (lift - 0.75f * Taken) * (Big ? 1.9f : 1.33f) + reaching;
            if (late > 0 && !Rower.Under)
            {
                Vector3 comes = Vector3.ProjectOnPlane(to - from, Vector3.up).normalized, across = new(comes.z, 0, -comes.x);
                swung += Mathf.Exp(-2.2f * late) * (0.11f * Mathf.Sin(6 * late) * comes + 0.05f * Mathf.Sin(5 * late) * across);
            }
            fish.Hang(swung, eye.position, dt, Who.nature.wriggle, Eel, OneHand, reaching > 0.1f); // in the boat over the rail; still only as the hand closes
        }
        (Cradle, Stem) = (body.TransformPoint(0, 0, Belly), fish.Stem);
        // Where its belly will be once it hangs plumb before the hand; the last of the way the hand goes to the fish itself, which swings.
        StillToCome = InHand || netted ? Vector3.zero : ashore ? toFeet : (eye.TransformPoint(Hung) + Vector3.up * (Belly * fish.Length) - Cradle) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1, lift / Taken)));
        Bowed = Mathf.MoveTowards(Bowed, TailFirst && lift >= Taken * 0.7f ? Mathf.Clamp(eye.position.y - 0.72f - Stem.position.y, 0, 0.9f) : 0, dt * 2.2f);
        ToMouth(dt, n, netted || InHand ? 1 : Mathf.SmoothStep(0, 1, lift / Taken));
    }
}
