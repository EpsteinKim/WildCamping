/// What a strike at the wrong moment, or a line lost to a fish, is answered with: why the fish is gone, and what to look for next time. After the first two of a kind only why.
public partial class Angler
{
    /// The float lies where nothing will bite: the guide says to throw farther for as long as it does.
    /// What the fish know of the place where the line lies.
    public Spot Under => Here(waterAt - GroundAt(Sim.FloatPosition));
    public bool TooShallow => Way == Tackle.Float && splashed && !deep;

    void Parted()
    {
        if (Sim.Worn >= 1 && (Hint.First("worn") || Hint.First("worn 2"))) Hint.Explain("달아나는데 계속 감아 줄이 끊어졌다. 줄이 울면 손을 떼고, 멈추면 다시 감으세요");
        else Say("줄이 끊어졌다");
    }

    int late, lateOf;
    /// Bites struck at too late since the last fish.
    public int Late => lateOf == Catches.Count ? late : 0;

    string Missed(bool early)
    {
        if (early && Reel) return "감아 들이니 따라오던 물고기가 돌아섰다"; // the bait left the water, nobody struck
        if (!early) (late, lateOf) = (Late + 1, Catches.Count);
        bool away = !early && Laid;
        string why = early ? "너무 일렀다. 물고기가 달아났다" : Bait == None ? "늦었다. 물었다가 뱉고 갔다" : "늦었다. 미끼만 물고 갔다", key = early ? "early" : away ? "late laid" : "late";
        if (!Hint.First(key) && !Hint.First(key + " 2")) return why;
        string bite = Sim.Ledger ? "낚싯대 끝이 끌려가면" : Who.nature.lifts ? "찌가 떠올라 옆으로 누우면" : Who.nature == Nature.Digger ? "찌가 천천히 미끄러져 가면" : "찌가 쑥 잠기면";
        if (away) return why + (Far ? ". 다음에는 멀리 가지 말고, 방울이 톡톡 울릴 때 낚싯대로 돌아와" : ". 다음에는 방울이 톡톡 울릴 때 기다렸다가") + ", 세게 울리면 바로 왼쪽 버튼으로 챕니다";
        return early ? $"너무 일렀다. {(Sim.Ledger ? "낚싯대 끝이 톡톡 떨릴" : "찌가 톡톡 흔들릴")} 때는 기다리고, {bite} 왼쪽 버튼으로 챕니다"
            : why + $". 다음에는 {bite} 바로 왼쪽 버튼으로 챕니다";
    }
}
