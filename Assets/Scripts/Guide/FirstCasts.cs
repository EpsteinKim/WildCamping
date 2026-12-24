using UnityEngine;

/// The first casts with the fly and the lure rod: what the float shows by itself has to be told here. When to let the fly line go forward, why it fell in a heap, that a dragged fly is not taken, that a lure lying still
/// is none, and the take. Until two fish have been landed with that rod; what spoiled a cast always. It reads the rod and changes nothing.
public partial class Guide
{
    Stroke.Act beat; // what the hand on the fly rod should do now
    int own, ownOf = -1; // fish landed with the rod in the hand, counted for so many catches of all
    object ownList;
    Tackle ownWay;
    float lying, dragged, dry, almost, aground, bare; // bare: seconds the line has ended in nothing; almost: seconds the rig has hung just short of the tip; aground: it has lain on a stone or the bank
    bool taking, explained, wound, snagged;

    /// Fish landed with the rod in the hand.
    int Own
    {
        get
        {
            var all = Angler.Catches;
            if (ownList == all && ownOf == all.Count && ownWay == angler.Way) return own;
            (own, ownOf, ownWay, ownList) = (0, all.Count, angler.Way, all);
            foreach (var c in all) if (c.by != null && (ownWay == Tackle.Lure ? c.by == "lure" : ownWay == Tackle.Fly && (c.by == "nymph" || c.by.StartsWith("fly") || c.by.StartsWith("tied")))) own++;
            return own;
        }
    }

    void Casts(float dt)
    {
        beat = Stroke.Act.None;
        // Out of the water, it looks wound in, but a press throws only from the tip: nothing happened, and nothing said why.
        almost = angler && angler.isActiveAndEnabled && angler.Sim is { Fish: FishState.None, Stuck: false } && angler.Almost && !angler.Reel ? almost + dt : 0;
        if (Due(almost, 1)) Hint.Offer("거의 다 감았다. 오른쪽 버튼을 눌러 끝까지 감아야 다시 던질 수 있습니다");
        aground = angler && angler.isActiveAndEnabled && angler.Way != Tackle.Fly && angler.Aground && !angler.Reel ? aground + dt : 0;
        string rig = angler && angler.Way == Tackle.Lure ? "루어가" : "찌가";
        if (Due(aground, 2)) Hint.Offer(atBrook && angler.Sim.LineLength > 6 // over the water onto the other bank: a brook is a few steps wide
            ? $"{rig} 물을 넘어갔다. 오른쪽 버튼을 누르고 감은 뒤, 왼쪽 버튼을 짧게 눌렀다 놓으면 가까이 떨어집니다"
            : $"{rig} 물에 닿지 않았다. 오른쪽 버튼을 누르고 감은 뒤{(away ? ", 물가까지 걸어가" : "")} 다시 던지세요");
        bool on = angler && angler.isActiveAndEnabled && angler.Way != Tackle.Float && angler.Sim is { Fish: FishState.None };
        bool taken = on && angler.Pursuit?.State == ChaseState.Taken;
        if (taken && !taking) explained = Hint.Explaining; // the first of its kind has words of its own
        // Missed or struck, what the take said is over; it came back after the news and spoke of a fish long gone.
        if (!taken && taking) { Hint.Drop("덜컥!"); Hint.Drop("파리를 삼켰다"); Hint.Drop("털뭉치가 멈칫"); Hint.Drop("약한 입질"); }
        taking = taken;
        bool stuck = on && angler.Sim is { Stuck: true, LineBroken: false };
        if (!stuck && snagged) { Hint.Drop("무언가에 걸렸다"); Hint.Drop("물풀에 걸렸다"); }
        snagged = stuck;
        if (!on) { lying = dragged = 0; wound = false; return; }
        bool lure = angler.Way == Tackle.Lure, learning = Own < Learnt;
        if (taken)
        {
            if (learning && !explained) Hint.Offer(angler.SoftTake ? "약한 입질! 바로 왼쪽 버튼으로 챕니다" : lure ? "덜컥! 왼쪽 버튼으로 채세요" : angler.Nymph ? "털뭉치가 멈칫했다! 바로 왼쪽 버튼으로 챕니다" : "파리를 삼켰다! 한 박자 쉬고 왼쪽 버튼으로 챕니다");
            return;
        }
        if (lure) Lured(dt, learning); else if (angler.Loop is { } line) Flown(line, dt, learning);
    }

    void Lured(float dt, bool learning)
    {
        float far = angler.Sim.LineLength;
        // The first one wound in with nothing on it: that is how it goes, and what one does then.
        if (angler.Bare) wound = false;
        bare = angler.Bare && angler.Idle ? bare + dt : 0;
        if (angler.Spares > 0 && Due(bare, 1)) Hint.Offer($"휠  주머니에서 새 루어 꺼내 달기   여벌 {angler.Spares}개");
        if (wound && far < 1.5f) { wound = false; Hint.Once("fan", "빈 루어로 돌아오는 때가 더 많습니다. 조금씩 옆으로 옮겨 부채꼴로 던지세요   왼쪽 버튼  눌렀다 놓기"); }
        wound |= angler.InWater && far > 6;
        lying = far < 2 || angler.Reel || angler.Jigging || Rower.Under || angler.Hold ? 0 : lying + dt;
        if (angler.Fast && Due(lying, Lies)) Hint.Offer("아직 걸려 있다. 옆으로 걸어가 당겨도 빠지지 않으면, 오른쪽 버튼을 누르고 버텨 줄을 끊으세요. " + angler.NextLure);
        if (!learning || angler.Aground || angler.Fast || !Due(lying, Lies)) return;
        Hint.Offer(snagged ? "아직 걸려 있다. 왼쪽 버튼으로 톡톡 털거나, 옆으로 걸어가 반대쪽에서 당겨 보세요" : angler.Wooden ? "나무 루어는 감아야 헤엄친다. 오른쪽 버튼을 누르고 감으세요" : "루어는 움직여야 문다. 오른쪽 버튼을 누르고 감으세요");
    }

    void Flown(FlyLine line, float dt, bool learning)
    {
        var out_ = Flat(line.Fly - transform.position);
        beat = kept.stroke.Tick(dt, line.Back, line.Casting, line.Ripe, line.Loaded, Vector3.Dot(out_, Flat(transform.forward).normalized), line.Straight, line.Length, line.Wet, atBrook ? 8 : 10, out var fell);
        if (fell != Stroke.Why.None) Hint.Say(fell == Stroke.Why.Land && line.Length > 10 ? "물을 넘어 뭍에 떨어졌다. 오른쪽 버튼으로 줄을 조금 감아 들인 뒤, 물을 바라보고 다시 던지세요" : Spoiled(fell));
        if (beat != Stroke.Act.None) Hint.Offer(beat switch
        {
            Stroke.Act.Wait => "줄이 등 뒤로 펴진다. 왼쪽 버튼을 누른 채 기다리세요",
            Stroke.Act.Loose => "줄이 뒤로 다 펴졌다! 왼쪽 버튼을 놓아 앞으로 던지세요",
            Stroke.Act.Again => "줄이 앞으로 펴졌다. 왼쪽 버튼을 다시 누르면 줄이 더 나가고, 두면 내려앉습니다",
            _ => "잘 나갔다. 그대로 두면 내려앉습니다",
        });
        if (angler.Hold) Hint.Drop("줄이 짧아", "fly short");
        // In a riffle it is off the water for a moment now and then: that is still one wait.
        bool still = !line.Casting && !angler.Hold && !angler.Reel && angler.Pursuit == null, short_ = line.Length < FlyLine.Least + 0.8f;
        dry = angler.LineOut ? 0 : dry + dt;
        lying = !still ? 0 : angler.LineOut || !short_ ? lying + dt : lying;
        dragged = still && !short_ && angler.Dragging > 0.35f ? dragged + dt : 0; // from there on no fish comes to it (Angler.Drift)
        if (!learning) return;
        if (dragged > 1.5f) Hint.Offer("줄이 물살에 끌려 " + (angler.Nymph ? "님프가" : "파리가") + " 따라 끌린다. 그러면 물지 않으니, 왼쪽 버튼을 눌러 걷어 올려 다시 던지세요");
        else if ((dry < 2 || !short_) && Due(lying, Still)) Hint.Offer(dry > 2 ? Spoiled(Stroke.Why.Land) : short_ ? "줄이 짧아 물고기가 오지 않는다. 왼쪽 버튼을 눌렀다 놓기를 두세 번 되풀이해 줄을 늘리세요" : "한참 잠잠하다. 왼쪽 버튼을 눌러 걷어 올려, 두세 걸음 옆에 다시 던지세요");
    }

    /// Seconds a lure lies untouched since it was thrown, and a fly without a fish, until something is said.
    const float Lies = 9, Still = 18;
    /// Said for as long as it takes to read, and again half a minute later: who only sits by the water is left in peace.
    static bool Due(float waited, float from) => waited > from && (waited - from) % 30 < 8;

    static string Spoiled(Stroke.Why why) => why switch
    {
        Stroke.Why.Early => "줄이 뒤로 다 펴지기 전에 놓아 뭉쳐 떨어졌다. 왼쪽 버튼을 누르고 하나, 둘 센 뒤 놓으세요",
        Stroke.Why.Late => "너무 오래 들고 있어 줄이 뒤에서 처졌다. 뒤에서 툭 당기는 느낌이 오면 바로 왼쪽 버튼을 놓으세요",
        Stroke.Why.Land => "파리가 물에 닿지 않았다. 물을 바라보고 왼쪽 버튼으로 다시 던지세요",
        _ => "앞뒤로 너무 빨리 흔들어 줄이 뭉쳤다. 줄을 내려놓고, 왼쪽 버튼을 누르고 하나, 둘 센 뒤 놓으세요",
    };
}
