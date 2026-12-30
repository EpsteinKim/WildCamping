using System;
using UnityEngine;

/// A dried fish out of the pouch, held by the tail and torn off bite by bite with the left button: what one has with one hand while the rod lies on its rest and the bell is listened for.
/// It leaves the pouch with the last bite; put away before, it goes on from there.
public class Nibbling : Chore
{
    /// For sound: a bite torn off.
    public event Action Bit;

    const int Bites = 3;
    const float Torn = 0.5f, Chewed = 1.5f, Tail = 0.06f; // s from the press to the tear, and to the next; m from the fish's middle to the fingers
    static readonly float[] Cuts = { 0.09f, 0.042f, 0.008f, -0.03f }; // along the fish, whose snout is at 0.08, after so many bites
    static readonly Vector3 Out = HandHold.Ahead(1).normalized;

    enum Act { None, Hold, Bite, Away }
    Act act;
    float t;
    int bitten;
    bool was;
    Transform fingers, fish;
    HandHold hold;
    Grip grip;
    Mesh whole, left, raw;
    Pouch pouch;
    Angler angler;
    Food food = Food.Dried; // or smoked: the same tearing, another taste and more warmth

    public override bool Busy => act != Act.None;
    public override string Down => act is Act.Hold or Act.Bite && !(angler && angler.Rung) ? "Tab으로" : null; // the strike itself puts it away

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (pouch, angler) = (GetComponent<Pouch>(), GetComponent<Angler>());
    }

    public override string Offer(CampSpot spot) => act is Act.None or Act.Away ? "" : angler && angler.Rung ? "왼쪽 버튼  내려놓고 채기" : "왼쪽 버튼  뜯어 먹기   Tab  넣기";

    public override void Use(CampSpot spot) { }

    public void Take(Food what = Food.Dried)
    {
        if (fingers && what != food) { Destroy(fingers.gameObject); (fingers, raw) = (null, null); bitten = 0; }
        food = what;
        if (!fingers)
        {
            fingers = new GameObject("Dried fish in the hand").transform;
            fish = Instantiate(pouch.shapes[(int)food], fingers).transform;
            fish.SetLocalPositionAndRotation(Out * Tail, Quaternion.LookRotation(Out, new Vector3(0, 1, -0.35f))); // a flank up to the eye, the tail flat between thumb and finger
            var look = fish.GetComponentInChildren<MeshFilter>();
            whole = look.sharedMesh;
            look.sharedMesh = left = Instantiate(whole);
            var flesh = fish.Find("flesh");
            if (flesh)
            {
                flesh.gameObject.SetActive(true);
                flesh.GetComponent<MeshFilter>().sharedMesh = raw = new Mesh();
            }
            Bounce.On(fish);
            hold = HandHold.Pinch(fingers, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1));
        }
        Tear();
        fingers.gameObject.SetActive(true);
        fingers.SetPositionAndRotation(eye.TransformPoint(0.25f, -0.6f, 0.3f), eye.rotation);
        grip = new Grip(fingers, eye);
        (act, t, was) = (Act.Hold, 0, true);
    }

    void Tear()
    {
        if (raw) { TornFish.Tear(whole, left, raw, Cuts[bitten]); return; }
        // A world built before 2026-12-30 has no flesh: the skin is drawn in to a ragged end. Goes when all worlds are newer.
        var at = whole.vertices;
        float cut = Cuts[bitten];
        for (int i = 0; i < at.Length; i++)
        {
            float end = cut + 0.0035f * Mathf.Sin(at[i].x * 700) + 0.002f * Mathf.Sin(at[i].x * 1900 + at[i].y * 900);
            if (at[i].z > end) at[i] = new Vector3(at[i].x * 0.8f, 0.006f + (at[i].y - 0.006f) * 0.6f, end);
        }
        left.vertices = at;
        if (bitten == 0) left.normals = whole.normals; else left.RecalculateNormals();
    }

    public override void Tick(float dt, Press press)
    {
        bool click = press.hold && !was;
        was = press.hold;
        if (act == Act.None) return;
        Hint.Hold(); // nothing new is explained to one who eats
        float before = t;
        t += dt;
        if (act == Act.Away)
        {
            grip.Hold(dt, new Vector3(0.25f, -0.7f, 0.3f), Quaternion.identity, 0.6f);
            if (t < 0.5f) camper.Held[1] = hold; else { fingers.gameObject.SetActive(false); act = Act.None; }
            return;
        }
        camper.Held[1] = hold;
        bool strikes = click && angler && angler.Rung; // the bell rings hard: nobody chews up first
        if (strikes) angler.Answers = true;
        if (press.pouch || strikes) { Leave(); return; }
        float up = act == Act.Bite ? Ease(0, Torn - 0.08f, t) * (1 - Ease(Torn, Torn + 0.45f, t)) : 0, jerk = act == Act.Bite ? Ease(Torn - 0.06f, Torn, t) * (1 - Ease(Torn, Torn + 0.3f, t)) : 0;
        // The end still there comes to the mouth, and is torn off with a short pull down and away.
        var mouth = new Vector3(0, -0.105f, 0.2f) - Out * (Mathf.Min(Cuts[bitten], 0.08f) + Tail);
        grip.Hold(dt, Vector3.Lerp(new Vector3(0.1f, -0.2f, 0.4f), mouth, up) + new Vector3(0.03f, -0.025f, 0.01f) * jerk, Quaternion.Euler(0, 0, -14 * jerk), 0.6f);
        if (act == Act.Hold) { if (click && grip.There) (act, t) = (Act.Bite, 0); return; }
        if (before < Torn && t >= Torn)
        {
            bitten++;
            Tear();
            Warmth.Add(food == Food.Smoked ? 0.1f : 0.07f);
            Warmth.Feed(1f / Bites);
            Bit?.Invoke();
        }
        if (t < Chewed) return;
        (act, t) = (Act.Hold, 0);
        if (bitten < Bites) return;
        bitten = 0;
        pouch.Spend(food);
        bool smoked = food == Food.Smoked;
        var drying = Drying.Of(gameObject, smoked);
        if (Waits(angler, this) && drying) Diary.Saw((smoked ? "supper smoked " : "supper dried ") + drying.Kind, Save.Clock());
        Hint.Say((drying ? drying.Eat() : "") + (smoked ? ". 연기 맛이 입에 남고 속이 따뜻해진다" : Hint.First("supper") ? ". 속이 든든하니 몸이 천천히 식는다" : "")); // in one: beside the rod its key words stand all the time, and an explanation of its own never got its turn
        Leave();
    }

    void Leave()
    {
        grip.Again();
        (act, t) = (Act.Away, 0);
    }

    /// Eaten or drunk beside a rod that waits, or on one's own seat: that is what the notebook tells of the night.
    public static bool Waits(Angler angler, Component who) => angler && angler.Laid || who.TryGetComponent<Stool>(out var stool) && stool.Sat;

    void OnDestroy() { if (left) { Destroy(left); if (raw) Destroy(raw); } }
}
