using UnityEngine;

/// What others have hung in the spill of the hot spring: a spoon and a float, turned to stone by the years. One may hang a float of one's own beside them
/// and find it whiter each time one comes back.
public class Keepsake : Chore
{
    public Transform spoon, old, mine, mineStone;
    public AudioClip[] knocks;

    const float Seconds = 2.6f, Days = 72; // game hours until it is stone

    double since = -1; // hours since the first midnight when it was hung up
    float t = -1, touched;
    bool hangs;
    HandHold hold;
    Transform finger;
    HandHold point;
    Vector3 leant;
    MaterialPropertyBlock block;
    readonly float[] swing = new float[3], speed = new float[3];
    Quaternion[] hung;

    Transform[] All => new[] { spoon, old, mine };
    float Grown => since < 0 ? 0 : Mathf.Clamp01((float)(Save.Clock() - since) / Days);

    public override bool Busy => t >= 0;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        block = new MaterialPropertyBlock();
        hung = System.Array.ConvertAll(All, a => a.rotation);
        hold = new HandHold(mine, new Vector3(0, -0.3f, 0), Vector3.up, new Vector3(0.3f, 0, -0.9f), 0.026f, 0.02f);
        finger = new GameObject("Touching hand").transform;
        point = new HandHold(finger, Vector3.zero, Vector3.forward) { Closed = 0.7f, Full = 0.7f };
        Show();
    }

    // Camper has begun every chore by the time a journey is taken up.
    void Start() => Save.Part("keepsake", () => since, hours => { since = double.IsFinite(hours) ? hours : -1; if (block != null) Show(); });

    void Show()
    {
        float k = Grown;
        mine.gameObject.SetActive(since >= 0 && k < 1);
        mineStone.gameObject.SetActive(since >= 0 && k >= 1);
        foreach (var r in mine.GetComponentsInChildren<Renderer>(true))
            for (int i = 0; i < r.sharedMaterials.Length; i++)
            {
                // It pales first, then the colour goes under.
                r.GetPropertyBlock(block, i);
                block.SetColor("_BaseColor", Color.Lerp(r.sharedMaterials[i].GetColor("_BaseColor"), new Color(0.62f, 0.57f, 0.48f), Mathf.Pow(k, 0.6f)));
                block.SetFloat("_Smoothness", Mathf.Lerp(r.sharedMaterials[i].GetFloat("_Smoothness"), 0.2f, Mathf.Sqrt(k)));
                r.SetPropertyBlock(block, i);
            }
    }

    public override string Offer(CampSpot spot) => Busy || !Is(spot, CampSpot.Kind.Hung) || camper.Seated ? "" : since < 0 && Known ? "E  내 찌도 하나 걸어 두기" : "E  들여다보기";

    bool Known;

    public override void Use(CampSpot spot)
    {
        if (Busy || !Is(spot, CampSpot.Kind.Hung)) return;
        hangs = since < 0 && Known;
        t = 0;
        walker.Seated = true;
        leant = eye.localPosition;
        if (hangs) { since = Save.Clock(); Show(); }
    }

    public override void Tick(float dt, Press press)
    {
        Sway(dt);
        if (!Busy) return;
        float was = t;
        t += dt;
        bool Now(float at) => was < at && t >= at;
        var to = hangs ? mine : since >= 0 ? (Grown < 1 ? mine : mineStone) : spoon;
        var at = to.position + Vector3.down * 0.3f;
        // The head comes close, the hand goes out and comes back.
        float near = Ease(0, 0.7f, t) * (1 - Ease(Seconds - 0.7f, Seconds, t));
        var d = at - (transform.position + leant);
        eye.localPosition = leant + transform.InverseTransformDirection(d.normalized * Mathf.Max(0, d.magnitude - 0.62f)) * near;
        float k = 1 - Mathf.Exp(-4 * dt * near);
        transform.Rotate(0, Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * k, 0);
        walker.Pitch += (-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg - walker.Pitch) * k;
        float reach = Ease(0.25f, 1.2f, t), back = Ease(Seconds - 0.9f, Seconds - 0.1f, t);
        var below = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.2f, -0.5f, 0.3f);
        if (hangs)
        {
            var place = spots[2];
            mine.position = Vector3.Lerp(below + Vector3.up * 0.2f, place, reach) + Vector3.up * (0.03f * Mathf.Sin(reach * Mathf.PI));
            hold.Closed = 1 - Ease(1.35f, 1.6f, t);
            if (hold.Closed > 0.02f) camper.Held[1] = hold;
            if (Now(1.4f)) { speed[2] = 40; Voices.Play(knocks, at, 0.12f, 1, 1.9f); }
        }
        else
        {
            var aim = at + (eye.position - at).normalized * 0.11f + eye.right * 0.045f + Vector3.down * 0.02f;
            finger.SetPositionAndRotation(Vector3.Lerp(below, aim, reach * (1 - back)), Quaternion.LookRotation((at - eye.position).normalized + Vector3.up * 0.15f) * Quaternion.Euler(0, 0, 160));
            camper.Held[1] = point;
            if (Now(1.2f)) { speed[to == spoon ? 0 : 2] = 55; speed[1] = 25; Voices.Play(knocks, at, 0.22f, 1, 1.7f); }
        }
        if (Now(1.5f)) Hint.Say(Words());
        if (t < Seconds) return;
        eye.localPosition = leant;
        walker.Seated = false;
        Known = true;
        t = -1;
    }

    string Words()
    {
        if (hangs) return "내 찌를 걸어 두었다. 며칠 지나면 이것도 흰 옷을 입을 것이다";
        if (since < 0) return "실에 매달린 숟가락과 찌가 돌이 되었다. 따뜻한 물이 한 겹씩 입힌 것이다";
        float hours = (float)(Save.Clock() - since);
        return hours < 10 ? "내 찌 끝에 아직 물방울만 맺힌다" : hours < 36 ? "내 찌에 흰 껍질이 얇게 앉았다" : hours < Days ? "내 찌의 붉은색이 거의 보이지 않는다" : "내 찌도 돌이 되었다. 옆에 걸린 것과 구별되지 않는다";
    }

    Vector3[] spots;

    /// Little pendulums in the wind and the spray.
    void Sway(float dt)
    {
        var all = All;
        spots ??= System.Array.ConvertAll(all, a => a.position);
        if ((eye.position - spots[0]).sqrMagnitude > 900) return;
        if ((touched -= dt) < 0) { touched = 5; Show(); }
        for (int i = 0; i < 3; i++)
        {
            float push = (Mathf.PerlinNoise(Time.time * 0.8f, i * 9) - 0.5f) * Wind.Force * 8;
            for (float left = dt; left > 0; left -= 0.01f)
            {
                float h = Mathf.Min(left, 0.01f);
                speed[i] += (push - 30 * swing[i] - 0.9f * speed[i]) * h;
                swing[i] += speed[i] * h;
            }
            all[i].rotation = hung[i] * Quaternion.Euler(swing[i], 0, swing[i] * 0.4f);
        }
        mineStone.rotation = mine.rotation;
    }
}
