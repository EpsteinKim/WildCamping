using System;
using System.Collections.Generic;
using UnityEngine;

/// The pot in the hands: filling it at the lake, hanging it over the fire, stirring, ladling out and eating.
public class Kettle : Chore
{
    public Pot pot;
    public Transform bowl, spoon, stream;
    public Renderer bowlBroth;

    /// For sound.
    public event Action Took, SetDown, Filled, Poured, Dropped, Stirred, Ladled, Sipped, Notched;
    /// The meal is over: the line about its taste.
    public event Action<string> Ate;

    enum Act { None, Carry, Fill, Pour, Ladle, Eat, Sip, Done }

    const int Spoonfuls = 4;
    static readonly int BrothId = Shader.PropertyToID("_Broth"), BoilId = Shader.PropertyToID("_Boil");

    Act act;
    Grip held, bowlHeld;
    Vector3 shore;
    float t, warmth, stir, round;
    bool done, was;
    int left;
    string taste;
    Color broth;
    readonly List<GameObject> served = new();
    MaterialPropertyBlock block;
    HandHold onPot, onBowl, onSpoon, onLever;

    readonly Handing handing = new();
    public override bool Busy => act != Act.None || handing.Busy;
    public override bool Wants(CampSpot spot) => Busy || Is(spot, CampSpot.Kind.Pot) && pot.Sim.water > 0.05f;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        block = new MaterialPropertyBlock();
        onPot = new HandHold(pot.bail, new Vector3(0, 0.117f, 0), Vector3.left, new Vector3(0, 1, -0.25f), 0.004f) { Turns = 100 }; // the bail turns in the fist
        onBowl = HandHold.Pinch(bowl, Vector3.zero, new Vector3(-0.8f, 0, 0.6f), Vector3.down, Grips.Bowl); // it stands in the palm, the thumb on its rim
        onSpoon = new HandHold(spoon, new Vector3(0, 0.012f, -0.2f), Vector3.back, new Vector3(1, 0.2f, 0), 0.007f);
        onLever = new HandHold(spoon, new Vector3(0, 0.012f, -0.2f), Vector3.forward, new Vector3(-1, 0.2f, 0), 0.007f);
        Show(bowl, false); Show(spoon, false); Show(stream, false);
        Show(bowlBroth.transform, false);
    }

    static void Show(Transform what, bool on) { if (what.gameObject.activeSelf != on) what.gameObject.SetActive(on); }

    /// The lake within arm's reach of one who bends down, deep enough to dip the pot.
    bool Lake()
    {
        if (eye.forward.y > -0.12f || transform.position.y > 0.45f) return false;
        shore = transform.position + transform.forward * 0.85f;
        return camper.ground.SampleHeight(shore) + camper.ground.transform.position.y < -0.03f;
    }

    public override string Offer(CampSpot spot)
    {
        if (handing.Busy) return "넣는 중";
        var sim = pot.Sim;
        if (act == Act.Carry)
        {
            string pour = sim.water > 0.02f ? "   왼쪽 버튼  쏟기" : "";
            if (Is(spot, CampSpot.Kind.Fire)) return "E  불 위에 걸기" + pour;
            if (sim.water < 0.95f && Lake()) return "E  물 뜨기" + pour;
            string empty = sim.water < 0.05f ? "빈 냄비입니다. 호숫가에서 물을 내려다보고 E로 뜨세요" : "모닥불을 보면 불 위에 걸 수 있습니다";
            return Floor(out _, out _) ? empty + "   E  내려놓기" + pour : empty + pour;
        }
        if (act == Act.Eat) return "왼쪽 버튼  떠먹기";
        if (act != Act.None || !Is(spot, CampSpot.Kind.Pot)) return "";
        string more = (sim.water > 0.05f && sim.temperature > 40 ? "   왼쪽 버튼  젓기" : "") + (pot.Hung ? "   휠  높이기, 낮추기" : "");
        string state = pot.Hung ? Pot.Line(sim) + "   " : ""; // on the fire: what it is doing, before what the keys do
        if (Fishable) return state + "E  생선 넣기" + more;
        return state + (sim.Edible ? "E  그릇에 뜨기" : camper.FishInBag > 0 && sim.water < 0.05f ? "E  냄비 들기. 물을 떠서 불에 걸면 생선을 끓입니다" : "E  냄비 들기") + more;
    }

    bool Fishable => camper.FishInBag > 0 && pot.Sim.pieces.Count < StewSim.Most && pot.Sim.water > 0.3f && !pot.Sim.Has(Food.Fish);

    public override void Use(CampSpot spot)
    {
        if (handing.Busy) return;
        var sim = pot.Sim;
        if (act == Act.Carry)
        {
            if (Is(spot, CampSpot.Kind.Fire)) { pot.Hang(); (act, placing) = (Act.None, 1.05f); SetDown?.Invoke(); }
            else if (sim.water < 0.95f && Lake()) Go(Act.Fill);
            else if (Floor(out var at, out var up)) { pot.Stand(new Pose(at, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, transform.eulerAngles.y, 0))); (act, placing) = (Act.None, 0.8f); SetDown?.Invoke(); }
            return;
        }
        if (act != Act.None || !Is(spot, CampSpot.Kind.Pot)) return;
        if (Fishable)
        {
            pot.White = Species.Of(camper.NextFish.kind) is { white: true };
            var cuts = pot.White && pot.whiteChunks is { Length: > 0 } ? pot.whiteChunks : pot.chunks is { Length: > 0 } ? pot.chunks : pot.steaks;
            handing.Begin(eye, cuts[0], 1, null, pot.transform.position + Vector3.up * 0.1f, () =>
            {
                if (!Fishable) return;
                // Half roasted on the stick and put down, it goes on in the pot from there: done on the stick at 0.75 a side is done in the pot at 1.
                var (_, kind) = camper.TakeFish(out var was);
                if (pot.Sim.Add(Food.Fish, kind, was == null ? 0 : Mathf.Min(1.2f, (was.Left.Cooked + was.Right.Cooked) / 2 / 0.75f))) Dropped?.Invoke();
            });
        }
        else if (sim.Edible) { Go(Act.Ladle); bowlHeld = Raise(bowl, new Vector3(-0.3f, -0.8f, 0.3f)); stir = 0; }
        else
        {
            pot.Take();
            held = new Grip(pot.transform, eye);
            Show(spoon, false);
            act = Act.Carry;
            Took?.Invoke();
        }
    }

    /// Puts something into the water. False when the pot cannot take it.
    public bool Drop(Food food)
    {
        if (!pot.Sim.Add(food)) return false;
        Dropped?.Invoke();
        return true;
    }

    Grip Raise(Transform what, Vector3 from)
    {
        Show(what, true);
        what.position = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * from;
        return new Grip(what, eye);
    }

    float placing; // seconds left in which the hand goes with the pot to where it is hung or stood, and comes back

    /// Before the thighs of one who looks down at it; higher, at the edge of the view, for one who looks ahead: always so, the raised sleeve filled half the view.
    Vector3 Carried => Vector3.Lerp(new Vector3(0.05f, -0.45f, 0.5f), new Vector3(0.09f, -0.68f, 0.42f), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5, 45, Mathf.DeltaAngle(0, eye.eulerAngles.x))));

    void Go(Act next) => (act, t, done) = (next, 0, false);

    public override void Tick(float dt, Press press)
    {
        t += dt;
        bool click = press.hold && !was;
        was = press.hold;
        if (act is Act.Carry or Act.Fill or Act.Pour || placing > 0.55f) camper.Held[1] = onPot;
        if (placing > 0)
        {
            placing = Mathf.Max(0, placing - dt);
            if (pot.Hung) Lean(0.5f * Ease(0, 0.45f, placing) * (1 - Ease(0.65f, 1.05f, placing)));
        }
        if (pot.Hung && (Is(press.spot, CampSpot.Kind.Pot) || act == Act.Eat)) camper.fire.Show(act == Act.Eat ? bowl.position : pot.transform.position, eye.position, true); // what is in it shows by night
        // eating, it is the bowl: held before the body with the fire behind it, it was a black ring by night
        switch (act)
        {
            case Act.None: Around(dt, press); break;
            case Act.Carry:
                held.Hold(dt, Carried, Quaternion.identity, 1);
                if (click && held.There && pot.Sim.water > 0.02f) Go(Act.Pour);
                break;
            case Act.Fill: Fill(dt); break;
            case Act.Pour: Pour(dt); break;
            default: Meal(dt, click); break;
        }
        handing.Tick(dt, camper, eye);
    }

    // --- at the fire

    void Around(float dt, Press press)
    {
        bool here = Is(press.spot, CampSpot.Kind.Pot);
        if (here && pot.Hung && Mathf.Abs(press.push) > 0.5f && pot.Shift(press.push > 0 ? 1 : -1)) Notched?.Invoke();
        bool stirring = here && press.hold && pot.Sim.water > 0.05f && pot.Sim.temperature > 40;
        float stirred = stir;
        stir = Mathf.MoveTowards(stir, stirring ? 1 : 0, dt / 0.35f);
        if (stir > 0 || stirred > 0) Lean(Mathf.SmoothStep(0, 1, stir));
        if (stir <= 0) { Show(spoon, false); return; }
        Show(spoon, true);
        spoon.localScale = Vector3.one;
        float before = round;
        round += dt * 3.6f * stir;
        if (stirring)
        {
            pot.Stir(dt);
            if (Mathf.Floor(before / Mathf.PI) != Mathf.Floor(round / Mathf.PI)) Stirred?.Invoke();
        }
        camper.Held[1] = onSpoon;
        Spoon(InPot(), Mathf.SmoothStep(0, 1, stir), Vector3.zero);
    }

    Vector3 InPot() => pot.transform.TransformPoint(new Vector3(Mathf.Cos(round) * 0.05f, Mathf.Max(0.014f, pot.Level - 0.035f), Mathf.Sin(round) * 0.05f));

    /// The scoop at a place, the handle up towards the right hand. `there` 0 is out of sight below the view.
    void Spoon(Vector3 scoop, float there, Vector3 tip, float steep = 1.1f)
    {
        var hand = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.24f, act is Act.Eat or Act.Sip ? -0.4f : -0.28f, 0.22f);
        var along = (hand - scoop).normalized;
        along = (along + Vector3.up * steep).normalized; // enough to clear the rim
        spoon.SetPositionAndRotation(Vector3.Lerp(hand + Vector3.down * 0.5f, scoop, there), Quaternion.LookRotation(-along, Vector3.up) * Quaternion.Euler(tip));
    }

    /// Leans forward and down until the eyes are at a height, so that the arm can reach.
    void Bend(float how, float height, float ahead = 0.35f)
    {
        if (camper.Seated) return;
        eye.localPosition = Vector3.Lerp(Vector3.up * Camper.Standing, new Vector3(0, Mathf.Min(Camper.Standing, height - transform.position.y), ahead), how);
    }

    /// The height from which the hand stirs comfortably.
    float OverPot => pot.transform.position.y + 0.68f;
    float ToPot { get { var to = pot.transform.position - transform.position; to.y = 0; return Mathf.Clamp(to.magnitude - 0.55f, 0, 0.75f); } }

    /// Bends over the hanging pot, `how` far from 0 to 1.
    public void Lean(float how) => Bend(how, OverPot, ToPot);

    // --- water

    void Fill(float dt)
    {
        const float long_ = 1.9f;
        float down = Ease(0, 0.6f, t) * (1 - Ease(1.2f, long_, t)), tilt = Ease(0.35f, 0.7f, t) * (1 - Ease(0.95f, 1.3f, t));
        var home = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * Carried;
        var dip = new Vector3(shore.x, -0.07f, shore.z);
        pot.transform.SetPositionAndRotation(Vector3.Lerp(home, dip, down), Quaternion.Euler(0, eye.eulerAngles.y, 0) * Quaternion.Euler(62 * tilt, 0, 0));
        Bend(down, transform.position.y + Camper.Standing - 0.9f);
        if (!done && t > 0.7f) { done = true; pot.Sim.Fill(); Filled?.Invoke(); }
        if (t < long_) return;
        Bend(0, 0);
        held.Again();
        act = Act.Carry;
    }

    void Pour(float dt)
    {
        float tilt = Ease(0.15f, 0.7f, t) * (1 - Ease(1.7f, 2.15f, t));
        // The bail stays upright in the fist and the pot turns in its ears; its hot bottom is pushed up with the spoon.
        Quaternion ahead = Quaternion.Euler(0, eye.eulerAngles.y, 0), tipped = ahead * Quaternion.Euler(112 * tilt, 0, 0);
        Vector3 ears = new(0, 0.128f, 0), left = eye.position + ahead * new Vector3(-0.2f, -0.62f, 0.2f);
        pot.transform.SetPositionAndRotation(eye.position + ahead * (Carried + new Vector3(0, 0.05f, 0.05f + 0.1f * tilt)) + ears - tipped * ears, tipped);
        pot.bail.localRotation = Quaternion.Euler(-112 * tilt, 0, 0);
        var under = pot.transform.TransformPoint(-0.03f, -0.012f, -0.07f);
        Show(spoon, t < 2.2f);
        spoon.localScale = Vector3.one;
        spoon.SetPositionAndRotation(Vector3.Lerp(left + Vector3.down * 0.5f, under, Ease(0, 0.25f, t) * (1 - Ease(1.95f, 2.2f, t))), Quaternion.LookRotation(under - left, Vector3.up));
        camper.Held[0] = onLever;
        bool runs = t is > 0.6f and < 1.6f;
        Show(stream, runs);
        if (runs)
        {
            var lip = pot.transform.TransformPoint(0, 0.142f, 0.1f);
            Stream(stream, lip, camper.ground.SampleHeight(lip) + camper.ground.transform.position.y, Mathf.Lerp(0.026f, 0.008f, t - 0.6f), pot.Sim.Colour);
        }
        if (!done && t > 0.6f) { done = true; Poured?.Invoke(); }
        if (t > 1.6f && pot.Sim.water > 0) pot.Sim.Empty();
        if (t < 2.2f) return;
        held.Again();
        act = Act.Carry;
    }

    static MaterialPropertyBlock water;

    /// A thread of water falling from a lip. The shape is a cylinder two units tall.
    public static void Stream(Transform stream, Vector3 from, float floor, float thick, Color colour)
    {
        float fall = Mathf.Max(0.01f, from.y - floor);
        stream.SetPositionAndRotation(from + Vector3.down * fall / 2, Quaternion.identity);
        stream.localScale = new Vector3(thick, fall / 2, thick);
        water ??= new MaterialPropertyBlock();
        water.SetColor("_BaseColor", Color.Lerp(new Color(0.75f, 0.82f, 0.85f, 0.35f), new Color(colour.r, colour.g, colour.b, 0.85f), colour.a));
        stream.GetComponent<Renderer>().SetPropertyBlock(water);
    }

    // --- the meal

    void Meal(float dt, bool click)
    {
        bool away = act == Act.Done;
        // While one eats the bowl is held before the chest, 30 to 35 cm off, tilted a little to the eye, and the eye goes down to it: what is in it
        // is seen, and how it goes down (at the lower edge of the view only its rim was, and by night a dark lump). It comes up a little for each spoonful.
        float raised = act == Act.Ladle ? 1 : act == Act.Sip ? Ease(0, 0.4f, t) * (1 - Ease(0.95f, 1.5f, t)) : 0;
        if (act == Act.Eat && t < 0.9f) walker.Pitch = Mathf.MoveTowards(walker.Pitch, Mathf.Max(walker.Pitch, Mathf.Lerp(walker.Pitch, 42, Settings.HeadMovement)), 70 * dt); // once, as the meal begins, the eye goes down to it, as to the hook; after that one looks where one likes
        (camper.Held[0], camper.Held[1]) = (onBowl, onSpoon);
        var eating = Vector3.Lerp(new Vector3(-0.05f, -0.27f, 0.33f), new Vector3(-0.04f, -0.22f, 0.3f), raised);
        bowlHeld.Hold(dt, away ? new Vector3(-0.2f, -0.75f, 0.35f) : act == Act.Ladle ? new Vector3(-0.25f, -0.31f, 0.34f) : eating, act == Act.Ladle || away ? Quaternion.Euler(0, 20, 0) : Quaternion.Euler(-16, 12, 0), 0.5f); // while it is filled beside the fire: before the body the fingers were in the flames
        var inBowl = bowl.TransformPoint(0.012f, 0.032f, -0.008f);
        if (act == Act.Ladle)
        {
            Show(spoon, true);
            spoon.localScale = Vector3.one;
            round += dt;
            Lean(Ease(0, 0.5f, t) * (1 - Ease(1.7f, 2.4f, t)));
            float into = Ease(0, 0.5f, t), over = Ease(1, 1.6f, t);
            var dip = InPot() + Vector3.up * (0.12f * (1 - Ease(0.4f, 0.7f, t)));
            var carry = Vector3.Lerp(dip, inBowl + Vector3.up * 0.05f, over) + Vector3.up * (0.14f * over * (1 - over) * 4);
            Spoon(carry, into, new Vector3(0, 0, 70 * Ease(1.6f, 1.85f, t) * (1 - Ease(2, 2.3f, t))));
            if (!done && t > 1.75f) { done = true; Serve(); }
            if (t > 2.4f) { Bend(0, 0); Go(Act.Eat); }
            return;
        }
        spoon.localScale = Vector3.one * 0.62f; // eaten with a smaller one than it is stirred with
        // Between spoonfuls the spoon rests in the bowl.
        float up = act == Act.Sip ? Ease(0.15f, 0.6f, t) * (1 - Ease(1.05f, 1.45f, t)) : 0;
        var mouth = eye.TransformPoint(0, -0.2f, 0.29f); // at the lower edge of the view, so that the hand does not fill it
        camper.Nod(up);
        if (away) { Show(spoon, t < 0.5f); Show(bowl, t < 0.5f); }
        Spoon(Vector3.Lerp(inBowl, mouth, up) + Vector3.up * (0.03f * up * (1 - up) * 4), 1, Vector3.zero, Mathf.Lerp(1.1f, 0.3f, up));
        if (act == Act.Eat && click && bowlHeld.There) Go(Act.Sip);
        if (act == Act.Sip && !done && t > 0.75f) { done = true; left--; Sipped?.Invoke(); Level(); }
        if (act == Act.Sip && t > 1.5f)
        {
            if (left > 0) { act = Act.Eat; return; }
            Warmth.Add(warmth);
            Hint.Say(taste);
            Ate?.Invoke(taste);
            Go(Act.Done);
            bowlHeld.Again();
        }
        if (away && t > 0.6f) { Clear(); act = Act.None; }
    }

    void Serve()
    {
        var sim = pot.Sim;
        taste = sim.Taste();
        bool cooked = sim.pieces.Exists(x => x.food == Food.Fish && x.cooked >= 0.6f); // both before Ladle takes the pieces out
        broth = pot.Look();
        broth.a = Mathf.Min(broth.a, 0.3f); // a clear broth: the wood of the bowl seen through it
        // The ladle stirs up what has settled: a fish soup is served pale and cloudy. In the pot's clear gold, three centimetres deep over yellow birch, one saw no soup at all.
        // The colour does it: Heat.hlsl clouds a pale broth and leaves a strongly coloured one clear.
        if (cooked) broth = Color.Lerp(broth, new Color(0.82f, 0.68f, 0.32f, broth.a), 0.7f); // faintly yellow and clear: Heat.hlsl leaves a strongly coloured broth clear, a pale one milky
        warmth = sim.temperature < 45 ? 0.08f : 0.4f + 0.12f * (sim.Has(Food.Fish) ? 2 : 0) + 0.1f * (sim.Has(Food.Mushroom) ? 1 : 0) + 0.08f * (sim.Has(Food.Garlic) ? 1 : 0);
        left = Spoonfuls;
        Clear();
        int n = 0;
        foreach (var food in sim.Ladle())
            for (int i = 0; i < Pot.Count[(int)food] && n < 6; i++, n++)
            {
                var bit = Instantiate(pot.Served(food, n), bowl).transform; // a boiled chunk, not a smooth white disc (marshmallows, the judge)
                bool spread = Pot.Count[(int)food] == 1;
                float a = n * 2.4f;
                bit.localPosition = new Vector3(Mathf.Cos(a) * (spread ? 0 : 0.02f), 0.044f + 0.002f * n - (food == Food.Fish ? 0.008f : 0), Mathf.Sin(a) * (spread ? 0 : 0.02f));
                bool chunk = food == Food.Fish && pot.Served(food, n) != pot.bits[(int)food];
                bit.localRotation = chunk ? Quaternion.Euler(0, n * 77, 0) * Quaternion.Euler(180, 0, 0) * pot.Served(food, n).transform.localRotation : Quaternion.Euler(food == Food.Fish ? 84 : 5, n * 77, 0); // a chunk as it floats in the pot, its cut faces up
                bit.localScale = Vector3.one * (chunk ? 0.58f : spread ? 0.45f : 0.8f); // at 0.32 two crumbs were all one saw, at 0.6 shells; 0.45 not yet looked at
                if (chunk) bit.localPosition += Vector3.up * 0.002f; // half sunk in the cloudy broth, the broth seen round it
                pot.Tint(bit, food, cooked);
                served.Add(bit.gameObject);
            }
        Level();
        Ladled?.Invoke();
    }

    void Level()
    {
        float full = left / (float)Spoonfuls;
        Show(bowlBroth.transform, full > 0);
        bowlBroth.transform.localPosition = Vector3.up * Mathf.Lerp(0.014f, 0.044f, full);
        float high = Mathf.Lerp(0.014f, 0.044f, full);
        bowlBroth.transform.localScale = Vector3.one * (0.0645f * Mathf.Sqrt((high - 0.004f) / 0.056f) - 0.0004f); // to the wall of the turned bowl (Tools/make_birch_bowl.py, inner)
        block.SetVector(BrothId, broth);
        block.SetVector(BoilId, new Vector4(0, 0.4f, 1));
        bowlBroth.SetPropertyBlock(block);
        while (served.Count > Mathf.CeilToInt(full * 6)) { Pot.Discard(served[^1]); served.RemoveAt(served.Count - 1); }
        foreach (var bit in served) bit.transform.localPosition += Vector3.down * (full < 1 ? 0.0075f : 0);
    }

    void Clear()
    {
        foreach (var bit in served) Pot.Discard(bit);
        served.Clear();
        Show(bowlBroth.transform, false);
    }
}
