using UnityEngine;

/// What the line meets besides fish: sunken wood, reeds and stones that hold a lure, and the hull that a fish runs under.
public partial class Angler
{
    enum Grab { Wood, Weed, Ground }

    /// The lure is lost, and the line ends in nothing. Another is in the pocket (Knotting) or hangs at the rod rest.
    public bool Bare { get; private set; }

    public const int Pocket = 2; // spare lures it holds
    /// Spare lures still in the pocket; the rod rest fills it again (Rods).
    [System.NonSerialized] public int Spares = Pocket;
    /// Where the next lure is, for whoever may lose this one.
    public string NextLure => Spares > 0 ? $"여벌 루어는 주머니에 {Spares}개 있습니다" : "새 루어는 야영지에 있습니다";

    const float Parts = 20, Warning = 12; // newtons: the line's breaking load, and when one is told
    const float Patience = 3; // seconds of hauling past the warning before the line goes
    static readonly Collider[] touched = new Collider[8];
    Grab hold;
    /// The lure hangs in sunken wood, not on stone or in weed.
    public bool SnagInWeed => Sim is { Stuck: true } && hold == Grab.Weed;
    public bool SnagOnWood => Sim.Stuck && hold == Grab.Wood;
    Vector3 caughtWay;
    float chafe, strain, spared, singing; // singing: seconds the line has been hauled past the warning
    bool tying, warned;
    int shakes; // in vain, on the snag it hangs in
    public bool Fast => Sim.Stuck && shakes >= Vain;
    const int Vain = 7;

    void LoseLure()
    {
        Bare = true;
        bool own = Carved >= 0;
        Carving.Lose(Carved);
        Carved = -1;
        lure.gameObject.SetActive(false);
        Say((own ? "줄이 끊어졌다. 손수 깎은 루어를 잃었다. " : "줄이 끊어졌다. 루어를 잃었다. ") + (Spares > 0 ? $"휠을 굴려 주머니의 새 루어를 다세요. 여벌이 {Spares}개 있습니다" : "주머니도 비었다. 새 루어는 야영지의 낚싯대 받침에 있다"));
    }

    /// The spare is on the line: one like the one that was lost.
    public void TieSpare()
    {
        Spares--;
        TakeUp(Way, true, Wooden);
        Say("새 루어를 달았다. " + (Spares > 0 ? $"주머니에 {Spares}개 남았다" : "마지막 여벌이다. 야영지의 낚싯대 받침에서 다시 채울 수 있다"));
    }

    /// Whether something takes hold of the lure, and how what has it lets go.
    void Snag(Vector3 at, float ground, float dt)
    {
        if (Sim.Stuck) { Held(at, dt); return; }
        Sim.Drag = 8;
        if (chase?.State == ChaseState.Taken) return; // it is in a fish's mouth
        if ((spared -= dt) > 0 || moving is < 0.15f or > 3 || Sim.LineLength < 4) return;
        bool Chance(float perSecond) => Random.value < dt * perSecond;
        Grab? by = null;
        bool low = at.y < ground + 0.12f, stone = false;
        for (int i = Physics.OverlapSphereNonAlloc(at, 0.09f, touched, ~0, QueryTriggerInteraction.Ignore) - 1; i >= 0; i--)
            if (touched[i] is not (TerrainCollider or CharacterController) && !touched[i].GetComponentInParent<Boat>())
                // A brook's bed is a mesh of its own (StreamBuilder): it is ground like the lake's, not a thing that holds. A stone does now and then, wood always.
                if (touched[i].name is "rock bed" or "rock pool") low = true;
                else if (touched[i].name.Contains("rock")) stone = true;
                else by = Grab.Wood;
        if (by == null && stone && Chance(Reel ? 0.06f : 0.2f)) by = Grab.Ground; // wound on steadily it rides over round stones; let lie among them it finds a gap. Half of all casts on the brook touch one (WadeCheck)
        if (by == null && last == water)
        {
            var cover = Shallows.At(at);
            if (cover.weeds > 0.45f && Chance(0.3f * cover.weeds)) by = Grab.Weed;
            // Sunken wood has more arms than one sees.
            else if (cover.timber > 0.97f && at.y < ground + 0.7f && Chance(0.3f)) by = Grab.Wood;
        }
        if (by == null && low && Chance((new Vector2(at.x, at.z) - Sites.Bay).magnitude < 90 ? 0.2f : 0.03f)) by = Grab.Ground;
        if (by == null) return;
        (hold, Sim.Stuck, strain, singing, warned, shakes, caughtWay) = (by.Value, true, 0, 0, false, 0, Flat(tip - at));
        if (chase != null) Lose();
        bendSpeed += (at - tip).normalized * 5;
        Did?.Invoke(TackleSound.Snag, at);
        if (hold == Grab.Weed) Teach("weed", "물풀에 걸렸다. 오른쪽 버튼으로 꾸준히 당기면 뜯겨 나옵니다", "물풀에 걸렸다. 오른쪽 버튼으로 꾸준히 당기세요");
        else Teach("snag", "무언가에 걸렸다. 물고기가 아니니 그만 감고, 빠질 때까지 왼쪽 버튼을 톡톡 누르세요", "바닥에 걸렸다. 그만 감고 왼쪽 버튼으로 톡톡 터세요" + (waterAt - ground < 1.2f ? ". 얕은 데서는 닿자마자 쉬지 않고 감아야 덜 걸립니다" : ""));
    }

    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

    /// Came down on something other than water, and lies there.
    public bool Aground => thrown && cameDown && !splashed && Sim.LineLength > 2;
    Vector3 rigAt; // where the rig was a frame ago
    float under, jammed, still; // height of what lies close under the rig; seconds it has been wound against something without coming on

    /// Stones, logs and the bank stop the rig: it lies on them, slides off where they are steep, and is drawn up their side as it is wound in. It flew and was wound through them, and lay inside a boulder.
    void Bump(float dt)
    {
        Vector3 from = rigAt, at = rigAt = Sim.FloatPosition, way = at - from;
        under = float.NegativeInfinity;
        if (!thrown || Sim.Stuck || Sim.LineBroken || Sim.Fish != FishState.None || chase?.State == ChaseState.Taken || way.sqrMagnitude > 9) { jammed = 0; return; }
        still = splashed ? 0 : global::Snag.Still(still, way.magnitude, dt);
        cameDown |= still > 2;
        const float Off = 0.02f;
        bool met = Meets(from, way, way.magnitude + Off, out var hit);
        jammed = met && Reel && way.magnitude < 0.1f * dt ? jammed + dt : Mathf.Max(0, jammed - 2 * dt);
        // shortcut: under an overhang the line would hold it for good; after a second it slips through. A wedge one has to pull out from another side, if that is ever wanted.
        if (met && jammed < 1)
        {
            cameDown = true;
            // Where it is flat enough, up to some 41 degrees, what only creeps is held where it lies; the line drawn tight or a twitch still moves it.
            bool lies = hit.normal.y > 0.75f && !Reel && way.magnitude < 0.3f * dt;
            Sim.Rest(rigAt = lies ? from : hit.point + hit.normal * Off, hit.normal, lies ? 0 : hit.normal.y > 0.75f && !Reel ? Mathf.Exp(-30 * dt) : Mathf.Exp(-3 * dt));
        }
        if (Meets(rigAt + Vector3.up * 0.05f, Vector3.down, 0.3f, out hit)) under = hit.point.y;
    }

    bool Meets(Vector3 from, Vector3 way, float far, out RaycastHit hit) =>
        Physics.Raycast(from, way, out hit, far, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore) && hit.collider is not CharacterController && !hit.collider.GetComponentInParent<Boat>();

    void Held(Vector3 at, float dt)
    {
        // Hauled in, the hand on the spool: the line sings for a while under the breaking load, and only goes when the reeling does not stop.
        float pull = Sim.Tension;
        singing = Reel && pull > Warning ? singing + dt : Mathf.Max(0, singing - dt);
        Sim.Drag = !Reel ? 8 : singing < Patience ? Warning + 4 : Parts * 1.5f;
        bendSpeed += (at - tip).normalized * ((Mathf.PerlinNoise(clock * 7, 11) - 0.5f) * pull * 0.8f * dt * 60 * 0.15f);
        strain = pull > 5 ? strain + dt : Mathf.Max(0, strain - dt);
        if (pull > Warning && !warned) { warned = true; Say(hold == Grab.Weed ? "물풀이 버틴다. 오른쪽 버튼을 놓지 말고 꾸준히 당기세요" : (Carved >= 0 ? "손수 깎은 루어다! " : "줄이 운다! ") + "오른쪽 버튼에서 손을 떼고, 왼쪽 버튼으로 톡톡 터세요"); }
        if (hold == Grab.Weed && strain > 1) { Free("물풀이 뜯겨 나왔다"); return; }
        // From another side, or from right above, the hook slips out as it went in.
        if (global::Snag.Slips(Flat(tip - at), caughtWay, tip.y - at.y, pull, hold == Grab.Wood)) Free("다른 쪽에서 당기니 빠져나왔다");
    }

    /// The rod tip twitched. On a line that is hauled tight it does nothing.
    void Shake()
    {
        bendSpeed += (Sim.FloatPosition - tip).normalized * 6;
        Did?.Invoke(TackleSound.Snag, tip);
        if (Reel) return;
        if (Random.value < (hold == Grab.Wood ? 0.2f : 0.4f)) Free("빠져나왔다");
        else if (++shakes == Vain)
        {
            warned = true; // hauling until it parts is what is told now
            Say("좀처럼 빠지지 않는다. 물가를 따라 옆으로 간 뒤 오른쪽 버튼으로 살짝 감아 보고, 그래도 안 되면 오른쪽 버튼을 누르고 버텨 줄을 끊으세요. " + NextLure);
        }
    }

    void Free(string how)
    {
        (Sim.Stuck, Sim.Drag, spared) = (false, 8, 2.5f);
        bendSpeed += (tip - Sim.FloatPosition).normalized * 5; // the rod springs back
        Did?.Invoke(TackleSound.Change, tip);
        Say(how);
    }

    /// From the boat: a fish on fly or lure makes for the shadow of the hull, and the line then saws at the keel until the rod goes over to its side.
    void Hull(float dt)
    {
        var boat = Way == Tackle.Float ? null : Rower.Under;
        (Sim.Shelter, Sim.Barred) = (null, false);
        if (!boat || Sim.Fish != FishState.Hooked) { chafe = 0; return; }
        Sim.Shelter = boat.Sim.At;
        for (int i = 1; i < 10 && !Sim.Barred; i++)
        {
            var p = Vector3.Lerp(tip, Sim.FishPosition, i / 10f);
            Sim.Barred = boat.Round(p) != p;
        }
        if (!Sim.Barred) { chafe = Mathf.Max(0, chafe - dt * 0.5f); return; }
        Teach("keel", "물고기가 배 밑으로 들어가 줄이 쓸린다. 물고기 쪽으로 돌아서고 천천히 감으세요", chafe == 0 ? "배 밑으로 들어갔다" : null);
        chafe += dt * Sim.Tension / 6;
        bendSpeed += Random.insideUnitSphere * (Mathf.Min(Sim.Tension, 12) * 2.5f * Mathf.Sqrt(dt / 60)); // the root: thrown anew every frame, such knocks add up by it
        if (chafe > 7) Sim.Break();
    }
}
