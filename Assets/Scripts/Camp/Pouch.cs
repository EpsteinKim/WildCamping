using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What was found, carried in a linen cloth. Tab opens it in the hand and everything lies there to be seen; the wheel picks one out.
public class Pouch : Chore
{
    public const int Most = 12;

    public Transform cloth;
    /// How each Food lies on the cloth.
    public GameObject[] shapes;

    /// For sound.
    public event Action<bool> Opened;
    public event Action<Food> Ate;

    static readonly string[] Names = { "그물버섯", "빌베리 한 줌", "산마늘 잎", "마른 잔가지", "생선살", "날도래 애벌레", "지렁이", "메뚜기", "생선 조각", "새 깃털", "사슴 털" };

    readonly List<Food> things = new();
    readonly List<Transform> lying = new();
    Grip held;
    bool open;
    /// Open, the wheel chooses in it and nothing else.
    public bool Open => open;
    float closing;
    int chosen;
    HandHold onCloth;
    Baiting baiting;
    Tying tying;
    Angler angler;
    /// The flies tied at camp lie on the cloth too, after the rest; they stay in the pouch when one is tied on.
    int Flies => angler ? angler.Tied.Count : 0;
    int All => things.Count + Flies;
    bool OnFly => chosen >= things.Count;
    Dressing FlyAt(int i) => new(angler.Tied[i].x, angler.Tied[i].y);
    bool Tyes(Food food) => food is Food.Feather or Food.Hair;
    bool CanTie => tying && tying.Here && Has(Food.Feather) && Has(Food.Hair);

    public override bool Busy => open || closing > 0;
    public bool Full => things.Count >= Most;
    public bool Has(Food food) => things.Contains(food);
    public int Count(Food food) => things.FindAll(f => f == food).Count;
    public static string Name(Food food) => Names[(int)food];

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        baiting = GetComponent<Baiting>();
        tying = GetComponent<Tying>();
        angler = GetComponent<Angler>();
        cloth.gameObject.SetActive(false);
        onCloth = new HandHold(cloth, new Vector3(-0.02f, -0.034f, -0.01f), new Vector3(0.85f, 0.32f, 0.35f).normalized);
    }

    void Start() => Save.Part("pouch", () => things.Concat(tying ? tying.Holds : new Food[0]).Concat(baiting ? baiting.Holds : new Food[0]).Select(f => (int)f).ToList(), list =>
    {
        things.Clear();
        foreach (int f in list) if (f >= 0 && f < shapes.Length && shapes[f] && things.Count < Most) things.Add((Food)f);
    });

    public void Put(Food food) { if (!Full) things.Add(food); }

    /// Takes one of these out. False when there is none.
    public bool Spend(Food food)
    {
        int i = things.LastIndexOf(food);
        if (i < 0) return false;
        things.RemoveAt(i);
        if (open) Lay();
        return true;
    }

    bool CanBoil(CampSpot spot) => Is(spot, CampSpot.Kind.Pot) && things[chosen] < Food.Twigs;
    bool CanFry(CampSpot spot) => camper.stone && !Is(spot, CampSpot.Kind.Pot) && camper.stone.Takes(things[chosen]);
    bool CanBurn(CampSpot spot) => Is(spot, CampSpot.Kind.Fire) && things[chosen] == Food.Twigs;

    public override string Offer(CampSpot spot)
    {
        if (!open) return "";
        if (All == 0) return "비어 있습니다   Tab  접기";
        if (OnFly) return Hatches.Name(FlyAt(chosen - things.Count)) + "   E  플라이 낚싯대에 달기" + (All > 1 ? "   휠  고르기" : "") + "   Tab  접기";
        string name = Name(things[chosen]);
        if (CanBoil(spot)) return camper.kettle.pot.Sim.water < 0.1f ? "냄비에 물이 없습니다" : $"{name}   E  냄비에 넣기";
        if (CanFry(spot)) return $"{name}   E  돌판에 올리기";
        if (CanBurn(spot)) return $"{name}   E  장작 밑에 넣기";
        if (Tyes(things[chosen])) return name + (CanTie ? "   E  플라이 매기" : "   모닥불 곁에서 깃털과 사슴 털로 플라이를 맵니다") + (things.Count > 1 ? "   휠  고르기" : "") + "   Tab  접기";
        if (Baiting.Is(things[chosen])) return name + (baiting.Ready ? "   E  바늘에 꿰기" : baiting.Why is { } why ? "   " + why : "") + (ChumAt() != null ? "   F  한 줌 던지기" : "") + (things.Count > 1 ? "   휠  고르기" : "") + "   Tab  접기";
        return name + (things[chosen] == Food.Berries ? "   E  먹기" : "") + (things.Count > 1 ? "   휠  고르기" : "") + "   Tab  접기";
    }

    public override void Use(CampSpot spot)
    {
        if (!open || All == 0 || !held.There) return;
        if (OnFly)
        {
            angler.Tie(3 + chosen - things.Count);
            Hint.Say(angler.FlyName + "를 플라이 낚싯대에 달았다");
            return;
        }
        var food = things[chosen];
        if (Tyes(food))
        {
            if (!CanTie) return;
            things.Remove(Food.Feather);
            things.Remove(Food.Hair);
            Lay();
            Fold();
            tying.Begin();
            return;
        }
        if (Baiting.Is(food))
        {
            if (!baiting.Ready) return;
            things.RemoveAt(chosen);
            Lay();
            Fold();
            baiting.Begin(food);
            return;
        }
        if (CanBoil(spot)) { if (!camper.kettle.Drop(food)) { if (camper.kettle.pot.Sim.water >= 0.1f) Hint.Say("냄비가 가득 찼습니다"); return; } }
        else if (CanFry(spot)) { if (!camper.stone.Drop(food)) return; }
        else if (CanBurn(spot)) camper.fire.Sim.Lay();
        else if (food == Food.Berries) { Hint.Say("새콤하고 떫다. 손끝이 보랏빛으로 물들었다"); Ate?.Invoke(food); }
        else return;
        things.RemoveAt(chosen);
        Lay();
    }

    public override void Tick(float dt, Press press)
    {
        if (press.pouch && closing <= 0 && (open || camper.HandsFree))
        {
            if (open) Fold();
            else
            {
                open = true;
                Opened?.Invoke(true);
                cloth.gameObject.SetActive(true);
                cloth.position = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.35f, -0.75f, 0.25f);
                held = new Grip(cloth, eye, 0.6f);
                Lay();
            }
        }
        if (Busy) camper.Held[0] = onCloth;
        if (closing > 0)
        {
            held.Hold(dt, new Vector3(-0.35f, -0.75f, 0.2f), Quaternion.identity, 1);
            if ((closing -= dt) <= 0) cloth.gameObject.SetActive(false);
        }
        Drift(dt);
        if (!open) return;
        // A bait thrown by the handful (밑밥) where one looks on the water: F, a face button on a pad (it lays a rod down only with the cloth shut).
        if (!OnFly && All > 0 && Baiting.Is(things[chosen]) && Controls.Pressed(UnityEngine.InputSystem.Key.F) && ChumAt() is { } to) Throw(to);
        // Tilted a little towards the eyes, so that nothing hides behind the first row.
        held.Hold(dt, new Vector3(0, -0.2f, 0.44f), Quaternion.Euler(-28, 0, 0), 0.6f);
        if (All > 1 && Mathf.Abs(press.push) > 0.5f) chosen = (chosen + (press.push > 0 ? 1 : All - 1)) % All;
        for (int i = 0; i < lying.Count; i++)
        {
            var at = Place(i) + (i == chosen ? new Vector3(0, 0.032f, -0.006f) : Vector3.zero);
            if ((lying[i].localPosition - at).sqrMagnitude > 1e-9f) lying[i].localPosition = Vector3.Lerp(lying[i].localPosition, at, 1 - Mathf.Exp(-12 * dt));
        }
    }

    Rings rings;
    float dimple;

    /// Where a handful would land: on the water where one looks, 4 to 14 m out, water at least 0.3 m deep there; null when that is no water.
    Vector3? ChumAt()
    {
        var level = Flat(eye.forward);
        if (level.sqrMagnitude < 1e-4f) return null;
        float down = Mathf.Max(0.05f, -eye.forward.y), reach = Mathf.Clamp(eye.position.y / down * level.magnitude, 4, 14);
        var at = eye.position + level.normalized * reach;
        float water = Water(at);
        if (float.IsNaN(water) || camper.ground.SampleHeight(at) + camper.ground.transform.position.y > water - 0.3f) return null;
        at.y = water;
        return at;
    }

    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    static float Water(Vector3 p) => Brook.Level(p) is var b && !float.IsNaN(b) ? b : Wildlife.Kind(p) != 0 ? Wildlife.Still(p) : float.NaN;

    void Throw(Vector3 at)
    {
        things.RemoveAt(chosen);
        Lay();
        Chum.Throw(at, Save.Clock());
        rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>();
        if (rings != null)
        {
            // A scatter of little rings where the handful comes down, two paces across; apart, as rings over one another are drawn flatter (Rings.Shape).
            for (int i = 0; i < 3; i++) rings.Drop(at + Quaternion.Euler(0, i * 120 + UnityEngine.Random.Range(-25f, 25f), 0) * Vector3.forward * UnityEngine.Random.Range(0.9f, 1.4f), 0.5f, 0.6f);
            rings.Spray(at, 3, 0.3f);
        }
        Wildlife.Say(WildSound.FishDimple, at, 0.6f);
        Hint.Once("chum", "물에 뿌린 미끼는 한동안 그 자리로 물고기를 부른다. 조금씩 자주, 너무 많이 뿌리면 배가 불러 오히려 오지 않는다");
    }

    /// The clouds go with the wind or the stream; where one is strong the small fish dimple at the top over it.
    void Drift(float dt)
    {
        if (Chum.Count == 0) return;
        double clock = Save.Clock();
        var wind = Shader.GetGlobalVector("_Wind");
        Chum.Drift(dt, clock, p =>
        {
            var at = new Vector3(p.x, 0, p.y);
            if (!float.IsNaN(Brook.Level(at))) { var d = Brook.Drift(new Vector3(p.x, Brook.Level(at), p.y)); return new Vector2(d.x, d.z); }
            var w = new Vector2(wind.x, wind.y);
            return w.sqrMagnitude > 1e-6f ? w.normalized * (0.01f * wind.z) : Vector2.zero; // the cloud under the top goes slower than the top (some 3 % of the wind): 1 %
        });
        if ((dimple -= dt) > 0) return;
        dimple = UnityEngine.Random.Range(0.6f, 1.6f);
        rings ??= FindAnyObjectByType<Wildlife>()?.Get<Rings>();
        var near = eye.position + Flat(eye.forward).normalized * UnityEngine.Random.Range(3f, 15f);
        float cloud = Chum.Cloud(near, clock);
        if (rings == null || UnityEngine.Random.value > cloud) return;
        var spot = near + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0, UnityEngine.Random.Range(-2f, 2f));
        float water = Water(spot);
        if (float.IsNaN(water)) return;
        spot.y = water;
        rings.Drop(spot, 0.4f, 0.35f);
        Wildlife.Say(WildSound.FishDimple, spot, 0.35f);
    }

    void Fold()
    {
        open = false;
        closing = 0.4f;
        held.Again();
        Opened?.Invoke(false);
    }

    /// Laid out from the middle; a full cloth piles up a little.
    Vector3 Place(int i)
    {
        float a = i * 2.4f + 0.6f, r = 0.036f * Mathf.Sqrt(i + 0.35f * Mathf.Min(1, All - 1));
        return new Vector3(Mathf.Cos(a) * r, (i < things.Count && things[i] == Food.Mushroom ? 0.024f : 0.003f) + 0.0022f * i, Mathf.Sin(a) * r);
    }

    void Lay()
    {
        foreach (var t in lying) Pot.Discard(t.gameObject);
        lying.Clear();
        chosen = Mathf.Clamp(chosen, 0, Mathf.Max(0, All - 1));
        for (int i = 0; i < things.Count; i++)
        {
            var t = Instantiate(shapes[(int)things[i]], cloth).transform;
            float turn = i * 137 + 20;
            // Mushrooms lie on their side.
            t.localRotation = things[i] == Food.Mushroom ? Quaternion.Euler(0, turn, 0) * Quaternion.Euler(84, 0, 0) : Quaternion.Euler(0, turn, 0);
            t.localScale = Vector3.one * (things[i] == Food.Mushroom ? 0.72f : 0.85f);
            t.localPosition = Place(i);
            lying.Add(t);
        }
        for (int i = 0; i < Flies; i++)
        {
            var t = angler.FlyCopy(FlyAt(i), cloth);
            t.localScale *= 1.6f; // the cloth is seen from arm's length
            t.SetLocalPositionAndRotation(Place(things.Count + i), Quaternion.Euler(0, i * 137 + 20, 0));
            lying.Add(t);
        }
    }
}
