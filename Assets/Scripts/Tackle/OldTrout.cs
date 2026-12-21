using System.Collections.Generic;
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

    [System.Serializable] struct State { public double away; public bool seen; }
    double away;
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
        Save.Part("old " + kind, () => new State { away = away, seen = Seen.Contains(kind) }, a => { away = a.away; if (a.seen) Seen.Add(kind); else Seen.Remove(kind); });
    }

    /// The line the notebook writes under this kind once its old one was seen and not yet landed.
    public static string Note(string kind, IEnumerable<Catch> met)
    {
        var old = All.Find(o => o.kind == kind);
        if (!old || !Seen.Contains(kind)) return null;
        foreach (var c in met) if (c.kg >= old.kg - 0.01f) return null;
        return $"{old.place}에서 저녁마다 크게 구르는 놈이 있다.";
    }

    /// The place name of the old fish whose lie this is near, or null.
    public static string Near(Vector3 at) => All.Find(o => o && Flat(at, o.Lie) < 6 && Mathf.Abs(at.y - o.Lie.y) < 4)?.place; // 6 m: the spot round the lie, wider than the fish's own reach

    public static OldTrout Taking(Vector3 bait, Tackle way) => All.Find(o => o.Takes(bait, way));

    Vector3 Lie => transform.position;
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    bool About => Wise.About(Save.Clock(), away);

    public bool Takes(Vector3 bait, Tackle way) => way != Tackle.Float && About && Flat(bait, Lie) < Wise.Reach && Mathf.Abs(bait.y - Lie.y) < 4;

    /// It took: whether it is landed or not, it keeps away from here for two days.
    public void Hooked()
    {
        away = Save.Clock() + Wise.Learnt;
        Hint.Once("old " + kind + " on", $"{place}의 큰 {kind}다. 버티세요");
    }

    void Heard(TackleSound what, Vector3 at)
    {
        if (what == TackleSound.FlyDown && About && Wise.Frightened(Flat(at, Lie), float.MaxValue)) Fright();
    }

    void Fright()
    {
        away = Save.Clock() + Wise.Down;
        life?.Get<Rings>()?.Drop(Lie, 3.2f, 0.9f); // the bow wave of a big fish going down
        Wildlife.Say(WildSound.FishScatter, Lie, 0.6f);
    }

    void Update()
    {
        if (!About || !eye) return;
        float far = Flat(eye.position, Lie);
        if (Mathf.Abs(eye.position.y - Lie.y) < 6 && Wise.Frightened(float.MaxValue, far)) { Fright(); return; }
        if (far > 45 || (wait -= Time.deltaTime) > 0) return;
        wait = Random.Range(35f, 80f);
        life?.Get<Risers>()?.Show(Lie, Species.Of(kind), kg);
        Wildlife.Say(WildSound.Splash, Lie, 0.4f); // under the roll, the heavier water of a big body: heard from the camp at dusk
        Appetite.Rose(Lie, Time.time);
        if (far >= 35) return;
        Seen.Add(kind);
        Hint.Once("old " + kind, $"{place}에서 큰 {kind}가 천천히 솟았다. 놀라게 하지 말고 그 앞에 가만히 내려놓아 보세요");
    }
}
