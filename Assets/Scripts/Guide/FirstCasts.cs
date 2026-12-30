using UnityEngine;

/// The first casts with the fly and the lure rod: what the float shows by itself has to be told here. When to let the fly line go forward, why it fell in a heap, that a dragged fly is not taken, that a lure lying still
/// is none, and the take. Until two fish have been landed with that rod; what spoiled a cast always. It reads the rod and changes nothing.
public partial class Guide
{
    Stroke.Act beat; // what the hand on the fly rod should do now
    bool spoilt; // the last throw fell in a heap, and one was told to throw again: the corner said to let it drift
    int own, ownOf = -1; // fish landed with the rod in the hand, counted for so many catches of all
    object ownList;
    Tackle ownWay;
    float home, room, longest; // home: seconds the fly has lain near the feet, wound in to where no fish comes (Angler.Drift); room: metres of water ahead when this cast began; longest: metres of line it had out
    float fresh = 9; // seconds since the fly came down on the water (LineSign shows where)
    int empty, tip; // casts with the lure from one spot, wound in with nothing on it; after how many of them something was last said
    Vector2 spot;
    float lying, dragged, dry, almost, aground, bare; // bare: seconds the line has ended in nothing; almost: seconds the rig has hung just short of the tip; aground: it has lain on a stone or the bank
    bool midcast; // it was in the air, or the button held for it, a moment ago
    bool taking, explained, wound, snagged, flying, over; // over: the fly has come down beyond the water, and the line is still too long

    /// Fish landed with the rod in the hand.
    int Own
    {
        get
        {
            var all = Angler.Catches;
            if (ownList == all && ownOf == all.Count && ownWay == angler.Way) return own;
            (own, ownOf, ownWay, ownList) = (0, all.Count, angler.Way, all);
            foreach (var c in all) if (c.by != null && (ownWay == Tackle.Lure ? Beats.Way(c.by) == "lure" : ownWay == Tackle.Fly && (c.by == "nymph" || c.by.StartsWith("fly") || c.by.StartsWith("tied")))) own++;
            return own;
        }
    }

    void Casts(float dt)
    {
        beat = Stroke.Act.None;
        bool throws = angler && (angler.Casting || flying);
        if (throws) { if (!midcast) { Hint.Past(); Hint.Stale("rods"); } Hint.Hold(); } // the eyes are on the throw
        midcast = throws;
        // Out of the water, it looks wound in, but a press throws only from the tip: nothing happened, and nothing said why.
        almost = angler && angler.isActiveAndEnabled && angler.Sim is { Fish: FishState.None, Stuck: false } && angler.Almost && !angler.Reel ? Then(almost, 1, dt) : 0;
        if (Due(almost, 1)) Hint.Offer("거의 다 감았다. 오른쪽 버튼을 눌러 끝까지 감아야 다시 던질 수 있습니다");
        aground = angler && angler.isActiveAndEnabled && angler.Way != Tackle.Fly && angler.Aground && !angler.Reel ? Then(aground, 2, dt) : 0;
        string rig = angler && angler.Way == Tackle.Lure ? "루어가" : "찌가";
        if (Due(aground, 2)) Hint.Offer(atBrook && angler.Sim.LineLength > 6 // over the water onto the other bank: a brook is a few steps wide
            ? $"{rig} 물을 넘어갔다. 오른쪽 버튼을 누르고 감은 뒤, 왼쪽 버튼을 짧게 눌렀다 놓으면 가까이 떨어집니다"
            : $"{rig} 물에 닿지 않았다. 오른쪽 버튼을 누르고 감은 뒤{(away ? ", 물가까지 걸어가" : "")} 다시 던지세요");
        bool on = angler && angler.isActiveAndEnabled && angler.Way != Tackle.Float && angler.Sim is { Fish: FishState.None };
        bool taken = on && angler.Pursuit?.State == ChaseState.Taken;
        if (angler.Pursuit != null) empty = 0; // there are fish here
        if (empty == 0) tip = 0;
        if (taken && !taking) explained = Hint.Explaining; // the first of its kind has words of its own
        // Missed or struck, what the take said is over; it came back after the news and spoke of a fish long gone.
        if (!taken && taking) { Hint.Drop("덜컥!"); Hint.Drop("파리를 삼켰다"); Hint.Drop("털뭉치가 멈칫"); Hint.Drop("약한 입질"); }
        if (taken != taking) wait = 0; // the corner says it at once, not a quarter of a second later
        taking = taken;
        bool stuck = on && angler.Sim is { Stuck: true, LineBroken: false };
        if (!stuck && snagged) { Hint.Drop("무언가에 걸렸다"); Hint.Drop("물풀에 걸렸다"); Hint.Drop("바닥에 걸렸다"); }
        snagged = stuck;
        if (!on) { lying = dragged = home = 0; empty = 0; wound = flying = false; return; }
        bool lure = angler.Way == Tackle.Lure, learning = Own < Learnt;
        if (taken)
        {
            if (learning && !explained) Hint.Offer(angler.SoftTake ? "약한 입질! 바로 왼쪽 버튼으로 챕니다" : lure ? "덜컥! 왼쪽 버튼으로 채세요" : angler.Nymph ? "털뭉치가 멈칫했다! 바로 왼쪽 버튼으로 챕니다" : "파리를 삼켰다! '하나' 하고 왼쪽 버튼으로 챕니다");
            return;
        }
        if (lure) Lured(dt, learning); else if (angler.Loop is { } line) Flown(line, dt, learning);
    }

    float sunk; // seconds the lure has been in the water
    void Lured(float dt, bool learning)
    {
        float far = angler.Sim.LineLength;
        sunk = angler.InWater && far > 1.5f ? sunk + dt : 0;
        if (angler.Bare) wound = false;
        bare = angler.Bare && angler.Idle ? Then(bare, 1, dt) : 0;
        if (angler.Spares > 0 && Due(bare, 1)) Hint.Offer($"휠  주머니에서 새 루어 꺼내 달기   여벌 {angler.Spares}개");
        if (wound && far < 1.5f)
        {
            wound = false;
            if ((Flat(transform.position) - spot).sqrMagnitude > 10 * 10) (spot, empty) = (Flat(transform.position), 0);
            empty++;
        }
        // After four empty casts there was silence for half a minute. Said when what stands there has been read.
        if (learning && empty > tip && (empty is 2 or 4 || empty % 6 == 0) && !Hint.Teaching) { tip = empty; Hint.Explain(Change()); }
        wound |= angler.InWater && far > 2.5f; // a click lays it three metres off
        lying = far < 2 || angler.Reel || angler.Jigging || Rower.Under || angler.Hold ? 0 : Then(lying, Lies, dt);
        if (angler.Fast && Due(lying, Lies)) Hint.Offer("아직 걸려 있다. 물가를 따라 옆으로 간 뒤 살짝 감아도 빠지지 않으면, 오른쪽 버튼을 누르고 버텨 줄을 끊으세요. " + angler.NextLure);
        if (!learning || angler.Aground || angler.Fast || !Due(lying, Lies)) return;
        Hint.Offer(snagged ? "아직 걸려 있다. 왼쪽 버튼을 더 톡톡 누르거나, 물가를 따라 대여섯 걸음 옆으로 간 뒤 오른쪽 버튼으로 살짝 감아 보세요" : angler.Wooden ? "나무 루어는 감아야 헤엄친다. 오른쪽 버튼을 누르고 감으세요" : "루어는 움직여야 문다. 오른쪽 버튼을 누르고 감으세요");
    }

    /// What to change after the second, the fourth and the sixth empty lure, in the order an angler does it: a little to the side, then how it is wound, then the place.
    string Change() => empty switch
    {
        2 when Learning => "빈 루어로 돌아오는 때가 더 많습니다. 다음에는 고리 안의 왼쪽, 그다음은 오른쪽으로 조금씩 나누어 던지세요",
        2 => "빈 루어로 돌아오는 때가 더 많습니다. 다음에는 한 걸음 옆에서, 부채꼴로 나누어 던지세요",
        4 when atBrook && rods && rods.Slung == 0 => "또 비었다. 여기서는 찌를 훨씬 빨리 문다. Q로 찌낚싯대로 바꾸거나, 감는 내내 왼쪽 버튼으로 톡톡 튕기며 더 던지세요",
        4 when atBrook => "또 비었다. 이번에는 오른쪽 버튼으로 감는 내내 왼쪽 버튼으로 톡톡 튕기세요",
        4 => "또 비었다. 이번에는 " + (angler.Wooden ? "" : "루어를 더 가라앉힌 뒤, ") + "오른쪽 버튼을 끊어 누르며 천천히 감으세요",
        _ => "여기서는 물지 않는다. " + (atBrook ? NextPool(Flat(transform.position)) is var (steps, fall) && steps > 0 ? $"물을 거슬러 {steps}걸음쯤 위, {(fall ? "폭포 밑" : "다음")} 웅덩이로 옮기세요" : $"물을 따라 {-steps}걸음쯤 아래, 다음 웅덩이로 옮기세요"
            : (Wildlife.Kind(transform.position) & (Waters.Lake | Waters.Bay)) != 0 && (Grounds.Where(Grounds.Now) - Flat(transform.position)).magnitude > 60 ? $"오늘은 {Grounds.Name(Grounds.Now)}에 물고기가 모인다. 그쪽으로 옮겨 던지세요"
            : "물가를 따라 서른 걸음쯤 옮겨 다시 던지세요"),
    };

    /// Steps along the brook to the next pool up, and whether it is the one under the fall; below 0 down, from the highest.
    static (int steps, bool fall) NextPool(Vector2 here)
    {
        var run = Brook.Down;
        int at = 0;
        for (int i = 1; i < run.Length; i++) if ((run[i].at - here).sqrMagnitude < (run[at].at - here).sqrMagnitude) at = i;
        for (int way = -1; way < 2; way += 2)
        {
            int i = at;
            while (i >= 0 && i < run.Length && run[i].deep > 0.42f) i += way; // out of this one
            while (i >= 0 && i < run.Length && run[i].deep < 0.7f) i += way;
            if (i >= 0 && i < run.Length) return (Mathf.RoundToInt((run[at].s - run[i].s) / 0.7f / 5) * 5, run[i].s < Brook.PoolLong + 4);
        }
        return (0, false);
    }

    void Flown(FlyLine line, float dt, bool learning)
    {
        var out_ = Flat(line.Fly - transform.position);
        bool wet = line.Fly.y < line.Water[0] + 0.3f; // water under it: danced up a hand's breadth by a riffle, it was said not to have touched the water (FlyLine.Wet)
        // Come down on the ground it still counts as cast for four seconds (FlyLine), in which nothing said why.
        bool air = line.Back || flying && line.Casting && line.Fly.y > Height(line.Fly) + 0.15f, down = flying && !air;
        if (air && !flying) room = Water();
        longest = air && !flying ? line.Length : angler.Reel && line.Out < FlyLine.Least + 0.8f ? 0 : Mathf.Max(longest, line.Length); // wound in by hand to change the fly: it has not drifted home
        flying = air;
        fresh = down && wet ? 0 : fresh + dt;
        // Told before the first throw, while the wheel still changes the fly at once: it came after every fish had turned away from the wrong one.
        if (!air && line.Out < FlyLine.Least + 0.8f && !angler.Nymph && Midges.InSight && Hatches.Now(Save.Clock(), Weather.Now.Rain) is not Insect.None and var on && !Hatches.Matches(angler.Dressed, on) && Hint.Clear && Hint.First("hatch fly"))
            Hint.Explain($"물 위에 {(on == Insect.Midge ? "깔따구" : "하루살이")}가 떼로 춤춘다. 물고기가 그것만 찾으니, 휠로 {Hatches.Flies[(int)on]}를 달고 던지세요");
        beat = kept.stroke.Tick(dt, line.Back, air, line.Ripe, line.Loaded, Vector3.Dot(out_, Flat(transform.forward).normalized), line.Straight, line.Length, wet, atBrook ? Mathf.Min(8, room - Shoots) : 10, out var fell);
        // Nothing else is read while the line is in the air: between two strokes the brook was spoken of for half a second.
        spoilt = !air && (spoilt || fell != Stroke.Why.None);
        if (flying) { Hint.Hold(); if (beat != Stroke.Act.None) Hint.Over(); }
        // At once, and as long as it takes to read.
        if (!air && wet) Hint.Drop("파리가 물에 닿지 않았다"); // off a stone or the shingle the brook has taken it along
        // How much line to take in nobody can see: said until it is enough.
        if (down) over = !wet && out_.magnitude > room - 0.5f && line.Out > Fits;
        if (dragged > 1.5f && line.Out > Fits) over = true; // on the far edge of the water, and thrown again as it lies it would go over
        if (over && (air || wet && !angler.Reel && angler.Dragging < 0.35f)) over = false; // or the brook has taken it off the bank, and it fishes
        if (over && line.Out > Fits) { Hint.Hold(); Hint.Offer((wet ? "줄이 길어 파리가 물살에 끌린다" : "물을 넘어 뭍에 떨어졌다") + ". 오른쪽 버튼을 누른 채 줄을 감아 들이세요"); } // nothing else until it is done: after six seconds a word on feeding fish took its place, and the hand stopped halfway
        else if (over) { over = false; Hint.Explain("줄이 알맞게 짧아졌다. 물을 바라보고 왼쪽 버튼으로 다시 던지세요"); }
        else if (fell != Stroke.Why.None) Hint.Explain(Spoiled(fell));
        else if (down && wet && !angler.TooShallow && Match == null && Hint.First("fly down"))
            Hint.Explain((atBrook ? "이제 그대로 흘려보내세요. " : "이제 가만히 기다리세요. ") + (angler.Nymph ? "물에 뜬 털뭉치가 멈칫하면, 바로 왼쪽 버튼으로 챕니다" : "줄 끝에 뜬 파리를 보다가, 물이 튀며 사라지면 '하나' 하고 왼쪽 버튼으로 챕니다"));
        if (beat == Stroke.Act.Rest && out_.magnitude > room) beat = Stroke.Act.None; // well thrown, but over the water
        if (beat != Stroke.Act.None) Hint.Offer(beat switch
        {
            Stroke.Act.Wait => "줄이 등 뒤로 펴진다. 다 펴질 때까지 왼쪽 버튼을 누르고 있으세요",
            Stroke.Act.Loose => "줄이 뒤로 다 펴졌다! 왼쪽 버튼을 놓아 앞으로 던지세요",
            Stroke.Act.Limp => "줄이 등 뒤에서 처졌다. 왼쪽 버튼을 놓아 앞으로 보낸 뒤, 다시 눌러 처음부터 하세요",
            Stroke.Act.Again => "줄이 앞으로 펴졌다. 왼쪽 버튼을 다시 누르면 줄이 더 나가고, 두면 내려앉습니다",
            _ => "잘 나갔다. 그대로 두면 줄과 파리가 물에 내려앉습니다",
        });
        // In a riffle it is off the water for a moment now and then: that is still one wait.
        bool still = !air && !angler.Hold && !angler.Reel && angler.Pursuit == null, short_ = line.Out < FlyLine.Least + 0.8f;
        dry = angler.LineOut ? 0 : dry + dt;
        lying = !still ? 0 : angler.LineOut || !short_ ? Then(lying, Still, dt) : lying;
        dragged = still && !short_ && angler.Dragging > 0.35f ? Then(dragged, 1.5f, dt) : 0; // from there on no fish comes to it (Angler.Drift)
        home = angler.Hold && !air ? home : still && atBrook && short_ && longest > FlyLine.Least + 2 ? Then(home, 1, dt) : 0;
        if (!learning || over || Match != null) return; // with the wrong fly the corner says to wind in and change it, not to throw again; to wind in was said above: to pick it up and throw it again took its place
        // Before the next throw, not after it: what lies out goes out again (FlyLine.Turn), and more than twelve metres are not lifted in one go.
        if (still && wet && fresh > 5 && line.Out > Mathf.Min(Fits + 0.5f, 12))
            Hint.While("strip", $"줄이 길어 이대로 다시 던지면 {(atBrook ? "물을 넘어갑니다" : "다 들리지 않습니다")}. 던지기 전에 오른쪽 버튼을 누른 채 줄을 조금 감아 들이세요");
        if (Due(home, 1)) Hint.Offer((angler.Nymph ? "님프가" : "파리가") + " 가까이 와서 이제 물지 않는다. 왼쪽 버튼을 눌러 걷어 올려, 같은 길이로 상류 쪽에 다시 던지세요");
        else if (home > 0) return; // not that the line is short: it was long enough, and longer it goes over the water
        else if (dragged > 1.5f) Hint.Offer("줄이 물살에 끌려 " + (angler.Nymph ? "님프가" : "파리가") + " 따라 끌린다. 그러면 물지 않으니, 왼쪽 버튼을 눌러 걷어 올려 다시 던지세요");
        else if ((dry < 2 || !short_) && Due(lying, Still)) Hint.Offer(dry > 2 ? Spoiled(Stroke.Why.Land) : short_ ? "줄이 짧아 물고기가 오지 않는다. 왼쪽 버튼을 눌렀다 놓기를 두세 번 되풀이해 줄을 늘리세요" : "한참 잠잠하다. 왼쪽 버튼을 눌러 걷어 올려, 두세 걸음 옆에 다시 던지세요");
    }

    /// The box's fly like the insects over the water, while one who is learning has another on; null: nothing to change.
    string Match => angler.Way == Tackle.Fly && !angler.Nymph && Own < Learnt && Hatches.Now(Save.Clock(), Weather.Now.Rain) is not Insect.None and var on && !Hatches.Matches(angler.Dressed, on) ? Hatches.Flies[(int)on] : null;

    /// Metres of water ahead, the way one looks: over a pool of nine the second stroke laid the fly on the far bank.
    float Water()
    {
        var way = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        float last = 0;
        for (float d = 1; d <= FlyLine.Furthest; d += 0.5f)
        {
            var p = transform.position + way * d;
            p.y = Height(p);
            if (WaterLevel.Still(p) - p.y > 0.05f) last = d; else if (last > 0) break;
        }
        return last > 0 ? last : FlyLine.Furthest;
    }

    /// The longest line that, picked up and thrown again, still comes down on the water ahead.
    float Fits => Mathf.Max(room - 1.5f, FlyLine.Least + 1);
    /// Metres of line that one more stroke lets out.
    const float Shoots = 3.5f;
    /// Seconds a lure lies untouched since it was thrown, and a fly without a fish, until something is said.
    const float Lies = 9, Still = 18;
    /// The time something has lasted. It stops short of the moment at which something would be said of it as long as other words are being read.
    static float Then(float lasted, float from, float dt) => lasted <= from && lasted + dt > from && Hint.Teaching ? lasted : lasted + dt;
    /// Said for as long as it takes to read, and again half a minute later: who only sits by the water is left in peace.
    static bool Due(float waited, float from) => waited > from && (waited - from) % 30 < 8;

    static string Spoiled(Stroke.Why why) => why switch
    {
        Stroke.Why.Early => "줄이 뒤로 다 펴지기 전에 놓아 뭉쳐 떨어졌다. 다시 왼쪽 버튼을 누르고 하나, 둘 센 뒤 놓으세요",
        Stroke.Why.Late => "너무 오래 들고 있어 줄이 뒤에서 처졌다. 뒤에서 툭 당기는 느낌이 오면 바로 왼쪽 버튼을 놓으세요",
        Stroke.Why.Land => "파리가 물에 닿지 않았다. 물을 바라보고 왼쪽 버튼으로 다시 던지세요",
        Stroke.Why.Front => "앞으로 보낸 줄이 물에 내려앉아, 다시 들 때 무거워 뒤로 펴지지 않았다. 앞에서 툭 당기면 바로 다시 누르거나, 오른쪽 버튼으로 줄을 조금 감아 짧게 던지세요",
        Stroke.Why.Behind => "줄이 등 뒤에서 물에 닿았다. 뒤에서 툭 당기면 조금 더 일찍 왼쪽 버튼을 놓거나, 줄을 조금 감아 짧게 던지세요",
        _ => "앞뒤로 너무 빨리 흔들어 줄이 뭉쳤다. 줄을 내려놓고, 왼쪽 버튼을 누르고 하나, 둘 센 뒤 놓으세요",
    };
}
