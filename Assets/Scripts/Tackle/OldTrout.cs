using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// An old fish that keeps a lie of its own: the trout at the crown of the fallen fir north of the camp, the masu under the ledge of the fall.
/// It shows itself with a slow roll at dawn and dusk; a fly or lure laid gently within reach of its lie it takes.
/// Angler.Come asks Takes, and Strike tells Hooked; a fly landing on its head (TackleSound.FlyDown) or somebody wading near puts it down. See Wise for the rule.
public class OldTrout : MonoBehaviour
{
    public string kind = "무지개송어", place = "쓰러진 전나무 끝";
    public float kg = 2.6f;
    public static readonly List<OldTrout> All = new();
    /// Kinds whose old one has been seen rolling near by: the notebook then remembers it on that kind's page.
    public static readonly HashSet<string> Seen = new();

    [System.Serializable] struct State { public double away, released, hooked; public bool seen, kept; public float kg; public int clues, catches; }
    double away, released = -1, hooked = -1; // hours since the first midnight; -1 never
    bool kept;
    int clues, catches;
    float first;
    float wait = 15;
    Angler angler;
    Wildlife life;
    Transform eye;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        angler = FindAnyObjectByType<Angler>();
        life = FindAnyObjectByType<Wildlife>();
        eye = Camera.main.transform;
        if (angler) angler.Did += Heard;
        first = kg;
        catches = Angler.Catches.Count;
        Save.Part("old " + kind, () => new State { away = away, seen = Seen.Contains(kind), released = released, hooked = hooked, kept = kept, kg = kg, clues = clues, catches = catches },
            a => { away = a.away; if (a.seen) Seen.Add(kind); else Seen.Remove(kind); (released, hooked, kept, clues, catches) = (a.released == 0 && a.kg == 0 ? -1 : a.released, a.kg == 0 ? -1 : a.hooked, a.kept, a.clues, System.Math.Max(0, a.catches)); kg = a.kg > 0 ? a.kg : first; });
    }

    /// Running water: a spate is its time too.
    bool Brook => kind == "산천어";
    void Learn(Wise.Clue c)
    {
        clues |= (int)c;
        if (Save.Open && c is Wise.Clue.Spooked or Wise.Clue.WrongHour) Elders.Tried(kind, c == Wise.Clue.Spooked ? Elders.Near : Elders.Hour, Save.Clock());
    }

    /// What was learnt about this kind's old one, as it was earned: at most two lines, the later in this order (hour before loss before return), so the page stays short.
    public static IEnumerable<string> Clues(string kind)
    {
        var old = All.Find(o => o.kind == kind);
        if (!old || old.kept) yield break;
        var lines = new List<string>();
        if ((old.clues & (int)Wise.Clue.Spooked) != 0) lines.Add("가까이 가거나 바로 위에 떨구면 한동안 자취를 감춘다. 멀리서 살며시 내려놓아야 한다.");
        if ((old.clues & (int)Wise.Clue.WrongHour) != 0) lines.Add(old.Brook ? "한낮의 맑은 물에서는 거들떠보지 않았다. 해 뜰 녘과 해 질 녘, 아니면 비에 물이 불어 흐려졌을 때다." : "한낮에 그 자리에 던져도 아무 일 없었다. 해 뜰 녘과 해 질 녘에만 먹는 듯하다.");
        if (Elders.After(kind, Angler.Catches, Save.Clock()) is { } after) lines.Add(after);
        else if ((old.clues & (int)Wise.Clue.Lost) != 0) lines.Add("한 번 혼난 놈은 이틀은 나오지 않는다."); // from before the diary
        if ((old.clues & (int)Wise.Clue.Returned) != 0) lines.Add($"놓아준 {old.place}의 큰 놈이 돌아왔다. 전보다 굵어졌다.");
        for (int i = System.Math.Max(0, lines.Count - 2); i < lines.Count; i++) yield return lines[i];
    }

    /// A cast within its reach when it does not feed: it learns nothing, the angler a little.
    public void Tried(Vector3 bait)
    {
        if (!Home || Flat(bait, Lie) > Wise.Reach * 2 || Mathf.Abs(bait.y - Lie.y) > 4) return;
        double now = Save.Clock();
        if (now >= away && !About) Learn(Wise.Clue.WrongHour);
    }

    /// What became of it after it was hooked: kept, let go, or lost. Read off the catches the angler writes down.
    void Outcome()
    {
        var all = Angler.Catches;
        // The last one is written when it is landed and marked let go only at the water: wait till it is out of the hands.
        bool settled = !angler || angler.Sim == null || angler.Sim.Fish != FishState.Landed && !angler.Kneeling;
        for (; catches < all.Count - (settled ? 0 : 1); catches++)
        {
            var c = all[catches];
            if (c.kind != kind || Mathf.Abs(c.kg - kg) > 0.001f || hooked < 0) continue;
            hooked = -1;
            if (!c.released) { kept = true; continue; }
            released = c.hours;
            kg *= Wise.Grows; // a year older when it is met again
        }
        if (catches > all.Count) catches = all.Count; // a new game
        // Hooked and neither landed nor on the line any more: it got away.
        if (settled && hooked >= 0 && Save.Clock() - hooked > 0.05 && angler && angler.Sim.Fish == FishState.None) { hooked = -1; Learn(Wise.Clue.Lost); }
    }

    /// The line the notebook writes under this kind once its old one was seen and not yet landed.
    public static string Note(string kind, IEnumerable<Catch> met)
    {
        var old = All.Find(o => o.kind == kind);
        if (!old || !Seen.Contains(kind) || old.kept) return null;
        foreach (var c in met) if (c.kg >= old.kg - 0.01f) return null;
        return $"{old.place}에서 저녁마다 크게 구르는 놈이 있다.";
    }

    /// For the first leaf of the notebook: when each old fish that is still there was seen, and what was learnt about it.
    public static IEnumerable<string> Trails(List<Catch> all, string only = null)
    {
        foreach (var o in All)
        {
            if (o.kept || only != null && o.kind != only) continue;
            var clues = Clues(o.kind).ToList();
            // A journey from before the diary has the clues but not the days.
            if ((Diary.Trail(o.kind, o.place, all) ?? (clues.Count > 0 ? $"{o.place}의 큰 {o.kind}." : null)) is { } line) yield return line;
            foreach (var clue in clues) yield return clue;
        }
    }

    /// The place name of the old fish whose lie this is near, or null.
    public static string Near(Vector3 at) => All.Find(o => o && !o.kept && Flat(at, o.Lie) < 6 && Mathf.Abs(at.y - o.Lie.y) < 4)?.place; // 6 m: the spot round the lie, wider than the fish's own reach

    public static OldTrout Taking(Vector3 bait, Tackle way) => All.Find(o => o.Takes(bait, way));

    Vector3 Lie => transform.position;
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    /// At its lie at all: not kept, and back if it was let go.
    bool Home => !kept && Wise.Home(Save.Clock(), released);
    bool About => Home && Wise.About(Save.Clock(), away, Brook ? Spate.At(Save.Clock()) : 0);

    public bool Takes(Vector3 bait, Tackle way) => way != Tackle.Float && About && Flat(bait, Lie) < Wise.Reach && Mathf.Abs(bait.y - Lie.y) < 4;

    /// It took: whether it is landed or not, it keeps away from here for two days.
    public void Hooked()
    {
        away = Save.Clock() + Wise.Learnt;
        hooked = Save.Clock();
        if (Save.Open) Diary.Saw("old " + kind + " on", hooked); // every time: Hint.First, unlike Once, tells the notebook nothing
        if (Hint.First("old " + kind + " on")) Hint.Say($"{place}의 큰 {kind}다! 달아나면 손을 떼고, 멈추면 감으세요"); // now: from the queue it came when the fight was over
    }

    void Heard(TackleSound what, Vector3 at)
    {
        if (what == TackleSound.FlyDown && About && Wise.Frightened(Flat(at, Lie), float.MaxValue)) Fright();
    }

    void Fright()
    {
        away = Save.Clock() + Wise.Down;
        Learn(Wise.Clue.Spooked);
        if (Seen.Contains(kind)) Hint.Once("frightened", $"큰 {kind}가 놀라 가라앉았습니다. 두어 시간 뒤에 더 멀리서 던져 보세요");
        life?.Get<Rings>()?.Drop(Lie, 3.2f, 0.9f); // the bow wave of a big fish going down
        Wildlife.Say(WildSound.FishScatter, Lie, 0.6f);
    }

    void Update()
    {
        Outcome();
        if (!About || !eye) return;
        float far = Flat(eye.position, Lie);
        if (Mathf.Abs(eye.position.y - Lie.y) < 6 && Wise.Frightened(float.MaxValue, far)) { Fright(); return; }
        if (far > 45 || (wait -= Time.deltaTime) > 0) return;
        wait = Random.Range(35f, 80f);
        life?.Get<Risers>()?.Show(Lie, Species.Of(kind), kg);
        Glow.Note("큰 " + kind, Lie, 0.8f, 10); // the guide (V) names it where it rose
        Wildlife.Say(WildSound.Splash, Lie, 0.4f); // under the roll, the heavier water of a big body: heard from the camp at dusk
        Appetite.Rose(Lie, Time.time);
        if (far >= 35) return;
        Seen.Add(kind);
        if (released >= 0) Learn(Wise.Clue.Returned); // the one let go, rolling at its lie again
        Hint.Once("old " + kind, $"{place}에서 큰 {kind}가 천천히 솟았다. 놀라게 하지 말고 그 앞에 가만히 내려놓아 보세요");
    }
}
