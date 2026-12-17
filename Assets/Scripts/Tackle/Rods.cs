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

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        angler = GetComponent<Angler>();
    }

    void Start() => Save.Part("rods", () => new List<int> { (int)angler.Way, spare, angler.Wooden ? 1 : 0 }, list =>
    {
        bool good = list is { Count: >= 2 } && Enum.IsDefined(typeof(Tackle), list[0]) && list[0] != list[1];
        angler.TakeUp(good ? (Tackle)list[0] : Tackle.Float, true, good && list.Count > 2 && list[2] == 1);
        spare = good && Enum.IsDefined(typeof(Tackle), list[1]) ? list[1] : -1;
        Lay((int)angler.Way);
        Hang(angler.Wooden);
    });

    /// `hand` is the rod in the hand, or about to be.
    void Lay(int hand) { for (int i = 0; i < resting.Length; i++) resting[i].SetActive(i != hand && i != spare); }

    void Hang(bool wooden) { lures[0].SetActive(wooden); lures[1].SetActive(!wooden); }
    bool CanTie(CampSpot spot) => Is(spot, CampSpot.Kind.Lure) && angler.Way == Tackle.Lure;

    static int At(CampSpot spot) => Is(spot, CampSpot.Kind.Rod) ? spot.transform.GetSiblingIndex() : -1;

    public override string Offer(CampSpot spot) => CanTie(spot) ? angler.Wooden ? "E  스푼 루어로 바꿔 달기" : "E  나무 루어로 바꿔 달기" : At(spot) switch { 0 => "E  찌낚싯대 들기", 1 => "E  플라이 낚싯대 들기", 2 => "E  루어 낚싯대 들기", _ => "" };

    public override void Use(CampSpot spot)
    {
        if (CanTie(spot)) { if (angler.Tie(!angler.Wooden)) Hang(!angler.Wooden); return; }
        int take = At(spot), had = (int)angler.Way;
        if (take < 0 || !angler.Change((Tackle)take)) return;
        // The first one taken leaves the old rod on the back; after that the one in the hand goes to the rest.
        if (spare < 0) { spare = had; Hint.Once("rods", "Q  손에 든 낚싯대와 등에 멘 낚싯대를 바꿉니다"); }
        Lay(take);
    }

    public override void Tick(float dt, Press press)
    {
        if (Keyboard.current is { } keys && keys.qKey.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked) Swap();
    }

    public void Swap()
    {
        int had = (int)angler.Way;
        if (spare < 0 || !angler.Idle || !angler.Change((Tackle)spare)) return;
        spare = had;
    }
}
