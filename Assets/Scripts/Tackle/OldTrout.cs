using UnityEngine;

/// The old trout at the crown of the fallen fir north of the camp. It shows itself with a slow roll at dawn and dusk; a fly laid gently within reach of its lie it takes.
/// Angler.Come asks Takes, and Strike tells Hooked; a fly landing on its head (TackleSound.FlyDown) or somebody wading near puts it down. See Wise for the rule.
public class OldTrout : MonoBehaviour
{
    public const string Kind = "무지개송어";
    public const float Kg = 2.6f;
    public static OldTrout Here { get; private set; }

    double away;
    float wait = 15;
    Angler angler;
    Wildlife life;
    Transform eye;

    void OnEnable() => Here = this;
    void OnDisable() { if (Here == this) Here = null; }

    void Start()
    {
        angler = FindAnyObjectByType<Angler>();
        life = FindAnyObjectByType<Wildlife>();
        eye = Camera.main.transform;
        if (angler) angler.Did += Heard;
        Save.Part("old trout", () => away, a => away = a);
    }

    Vector3 Lie => transform.position;
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    bool About => Wise.About(Save.Clock(), away);

    public bool Takes(Vector3 bait, Tackle way) => way != Tackle.Float && About && Flat(bait, Lie) < Wise.Reach;

    /// It took: whether it is landed or not, it keeps away from here for two days.
    public void Hooked()
    {
        away = Save.Clock() + Wise.Learnt;
        Hint.Once("old trout on", "쓰러진 나무 끝의 큰 송어다. 나무 쪽으로 파고들지 않게 버티세요");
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
        if (Wise.Frightened(float.MaxValue, far)) { Fright(); return; }
        if (far > 45 || (wait -= Time.deltaTime) > 0) return;
        wait = Random.Range(35f, 80f);
        life?.Get<Risers>()?.Show(Lie, Species.Of(Kind), Kg);
        Appetite.Rose(Lie, Time.time);
        if (far < 35) Hint.Once("old trout", "쓰러진 나무 끝에서 큰 송어가 천천히 솟았다. 놀라게 하지 말고 그 앞에 가만히 내려놓아 보세요");
    }
}
