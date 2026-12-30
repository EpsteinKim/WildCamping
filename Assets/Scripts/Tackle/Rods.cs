using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// The rods of the camp: one in the hand, one more on the back, the others on their rest by the tent. E at the rest takes one, Q changes the two that are carried.
public class Rods : Chore
{
    /// The rods on the rest, in the order of Tackle.
    public GameObject[] resting;
    /// The lures that hang there, spoon and wooden minnow; the one on the line is missing.
    public GameObject[] lures;

    Angler angler;
    int spare = -1;
    /// The one on the back, in the order of Tackle, or -1.
    public int Slung => spare;
    Knotting knotting;
    bool bare;
    float calm; // seconds nothing has gone on, while the word of the rod on the back is still owed
    float asked; // seconds the wheel's wish for a spare still holds: right after the loss the rod is not ready yet

    void Awake()
    {
        angler = GetComponent<Angler>(); // Start asks it, and may come before Begin
        if (!TryGetComponent(out knotting)) knotting = gameObject.AddComponent<Knotting>();
    }

    void Start() => Save.Part("rods", () => new List<int> { (int)angler.Way, spare, (angler.Bare ? 2 : 0) + (angler.Plain ? 1 : 0), angler.Spares }, list =>
    {
        bool good = list is { Count: >= 2 } && Enum.IsDefined(typeof(Tackle), list[0]) && list[0] != list[1];
        angler.TakeUp(good ? (Tackle)list[0] : Tackle.Float, true, good && list.Count > 2 && (list[2] & 1) != 0, good && list.Count > 2 && (list[2] & 2) != 0);
        angler.Spares = good && list.Count > 3 ? Mathf.Clamp(list[3], 0, Angler.Pocket) : Angler.Pocket;
        spare = good && Enum.IsDefined(typeof(Tackle), list[1]) ? list[1] : -1;
        Lay((int)angler.Way);
        Hang(angler.Plain);
    });

    /// `hand` is the rod in the hand, or about to be.
    void Lay(int hand) { for (int i = 0; i < resting.Length; i++) resting[i].SetActive(i != hand && i != spare); }

    /// With none on the line both hang there. There is always another.
    void Hang(bool wooden) { bare = angler.Bare; lures[0].SetActive(wooden || bare); lures[1].SetActive(!wooden || bare); }
    bool CanTie(CampSpot spot) => Is(spot, CampSpot.Kind.Lure) && angler.Way == Tackle.Lure;

    bool Wood(CampSpot spot) => spot.transform == lures[1].transform;

    static int At(CampSpot spot) => Is(spot, CampSpot.Kind.Rod) ? spot.transform.GetSiblingIndex() : -1;

    public override string Offer(CampSpot spot) => CanTie(spot) ? (Wood(spot) ? "E  나무 루어" : "E  스푼(쇠 숟가락) 루어") + (angler.Bare ? " 달기" : "로 바꿔 달기") + (angler.Spares < Angler.Pocket ? "   주머니의 여벌도 채웁니다" : "") : At(spot) switch { 0 => "E  찌낚싯대 들기   찌와 미끼로 기다린다", 1 => "E  플라이 낚싯대 들기   깃털 파리를 물에 띄운다", 2 => "E  루어 낚싯대 들기   가짜 물고기를 던져 감는다", _ => "" };

    public override void Use(CampSpot spot)
    {
        if (CanTie(spot)) { bool wood = Wood(spot); if (angler.Tie(wood)) { lures[0].SetActive(wood); lures[1].SetActive(!wood); } return; }
        int take = At(spot), had = (int)angler.Way;
        // The first one taken leaves the old rod on the back; after that the one in the hand goes to the rest.
        if (take < 0 || !angler.Change((Tackle)take, spare < 0 ? null : resting[had].transform, resting[take].transform, () =>
        {
            if (spare < 0) { spare = had; Hint.Once("rods", "새 낚싯대를 들고, 쓰던 것은 등에 멨습니다. Q를 누르면 둘을 바꿔 듭니다"); }
            Lay(take);
        })) return;
    }

    public override void Tick(float dt, Press press)
    {
        if (bare != angler.Bare && angler.Idle) Hang(angler.Plain);
        asked = press.push != 0 && angler.Bare && angler.Way == Tackle.Lure && camper.HandsFree ? 4 : asked - dt;
        if (asked > 0 && angler.Idle)
        {
            asked = 0;
            if (angler.Spares > 0) knotting.Begin(); else Hint.Say("주머니에 여벌이 없다. 새 루어는 야영지의 낚싯대 받침에 있다");
        }
        // A throw came before the word of the rod on the back (Guide.Casts): the key is told once nothing else goes on.
        calm = spare >= 0 && !Hint.Told("rods") && angler.Idle && !angler.LineOut && !angler.Casting && camper.HandsFree && Hint.Clear ? calm + dt : 0;
        if (calm > 3) Hint.Once("rods", "낚싯대 하나를 등에 메고 있습니다. Q를 누르면 손에 든 것과 바꿔 듭니다");
        if (Controls.Pressed(Key.Q) && Cursor.lockState == CursorLockMode.Locked) Swap();
    }

    public void Swap()
    {
        int had = (int)angler.Way;
        // Before any rod was taken from the rest there is nothing on the back: say where the others are, not nothing.
        if (spare < 0) { Hint.Say("등에 멘 낚싯대가 없습니다. 다른 낚싯대는 야영지의 낚싯대 받침에 있습니다"); return; }
        if (!camper.HandsFree) { Hint.Say(Crafts.First(camper.Down)); return; }
        if (!angler.Idle) { Hint.Say("먼저 오른쪽 버튼으로 줄을 감아 들이세요"); return; }
        angler.Change((Tackle)spare, swapped: () => { spare = had; Hint.Done("rods"); });
    }
}
