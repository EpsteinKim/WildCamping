using System;
using UnityEngine;

/// The thermos: filled from the pot, carried along, poured and drunk anywhere with T.
public class Flask : Chore
{
    public Transform flask, cup, stream;
    public Renderer tea;
    public ParticleSystem steam;
    /// The one that stands in camp until it is taken.
    public GameObject standing;

    /// For sound.
    public event Action Took, Filled, Opened, Poured, Sipped, PutAway;
    public event Action<string> Drank;

    public const int Cups = 3;
    /// Cups in the one that is carried.
    public int Left => own.mine ? own.cups : 0;
    /// It is soup, not tea.
    public bool Soup => own.soup;
    Angler angler;

    [Serializable] struct State { public bool mine, soup; public int cups; public Color colour; public string taste; public double since; }

    enum Act { None, Fill, Pour, Drink, Sip, Away }

    const int Sips = 3;
    static readonly int BrothId = Shader.PropertyToID("_Broth"), BoilId = Shader.PropertyToID("_Boil");

    State own;
    Act act;
    Grip flaskHeld, cupHeld;
    float t;
    int left;
    bool done, was;
    MaterialPropertyBlock block;
    HandHold onFlask, onCup;

    public override bool Busy => act != Act.None;
    public override string Down => act == Act.Drink && !(angler && angler.Rung) ? "T로" : null; // the strike itself puts the cup away

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        block = new MaterialPropertyBlock();
        angler = GetComponent<Angler>();
        onFlask = new HandHold(flask, new Vector3(0, 0.13f, 0), Vector3.up, Vector3.right, 0.05f);
        onCup = new HandHold(cup, new Vector3(0, -0.012f, 0), new Vector3(0, 0.98f, -0.17f), new Vector3(-0.87f, 0, 0.5f), 0.037f, 0.03f); // the forefinger just under the rim, the little one under the bottom; from the side where the elbow is, so that the thumb lies across the near face and the knuckles look at the fire
        foreach (var t in new[] { flask, cup, stream, tea.transform }) t.gameObject.SetActive(false);
    }

    void Start() => Save.Part("flask", () => own, s =>
    {
        own = s;
        own.cups = Mathf.Clamp(s.cups, 0, Cups);
        standing.SetActive(!own.mine);
    });

    /// 1 just filled to 0 as cold as the air, about sixteen hours later.
    float Heat => Mathf.Clamp01(1.1f - (float)(Save.Clock() - own.since) / 16);

    bool CanFill(CampSpot spot) => own.mine && Is(spot, CampSpot.Kind.Pot) && camper.kettle.pot.Sim.Pours && own.cups < Cups;

    public override string Offer(CampSpot spot)
    {
        if (act == Act.Drink) return angler && angler.Rung ? "왼쪽 버튼  잔을 놓고 채기" : "왼쪽 버튼  마시기   T  넣기";
        if (act != Act.None) return "";
        return Is(spot, CampSpot.Kind.Flask) ? "E  보온병 챙기기" : "";
    }

    /// Said along with what the pot offers.
    public string Aside(CampSpot spot) => act == Act.None && CanFill(spot) ? "   T  보온병에 담기" : "";

    public override void Use(CampSpot spot)
    {
        if (act != Act.None || !Is(spot, CampSpot.Kind.Flask)) return;
        own.mine = true;
        standing.SetActive(false);
        Took?.Invoke();
        Hint.Say("냄비에 끓인 물을 T로 담고, 어디서든 T로 꺼내 마십니다");
    }

    public override void Tick(float dt, Press press)
    {
        t += dt;
        if (act != Act.None) Hint.Hold();
        bool click = press.hold && !was;
        was = press.hold;
        if (act == Act.None)
        {
            if (press.flask && camper.HandsFree) Open(press.spot);
            return;
        }
        if (flask.gameObject.activeSelf) camper.Held[1] = onFlask;
        if (act == Act.Fill) { Fill(dt); return; }
        camper.Held[0] = onCup;

        bool away = act == Act.Away;
        float pour = act == Act.Pour ? Ease(0.7f, 1.15f, t) * (1 - Ease(1.9f, 2.3f, t)) : 0, drink = act == Act.Sip ? Ease(0, 0.55f, t) * (1 - Ease(1.1f, 1.6f, t)) : 0;
        // Poured into, the cup is held low and to the left, clear of both hands, so that the stream is seen to fall into it.
        // Between sips it is held where one still sees it: out before a level look, down before the chest as one looks into the fire; kept out, it hung over the flames on a stretched arm.
        var chest = Vector3.Lerp(new Vector3(-0.1f, -0.21f, 0.38f), new Vector3(-0.12f, -0.35f, 0.3f), Mathf.InverseLerp(5, 40, Mathf.DeltaAngle(0, eye.eulerAngles.x)));
        var rest = Vector3.Lerp(chest, new Vector3(-0.14f, -0.27f, 0.4f), act == Act.Pour ? 1 - Ease(2.1f, 2.9f, t) : 0);
        // It gives under what runs into it, and comes up again as the flask goes away.
        float fills = act == Act.Pour ? Mathf.InverseLerp(1.12f, 1.9f, t) : 0;
        rest.y -= 0.012f * Ease(1.15f, 1.5f, t) * fills * (1 - Ease(2.1f, 2.6f, t));
        cupHeld.Hold(dt, away ? new Vector3(-0.2f, -0.7f, 0.3f) : Vector3.Lerp(rest, new Vector3(0, -0.115f, 0.21f), drink), Quaternion.Euler(-48 * drink * (1.3f - 0.3f * left), 0, 0), 1 - drink * 0.9f);
        if (act == Act.Pour)
        {
            onFlask.Turns = 60 * pour; // tipped over, the arm would come straight from the eyes and its sleeve hide the cup
            bool leaves = t > 2.3f;
            if (leaves && t - dt <= 2.3f) flaskHeld.Again(); // before it is held: after, it had jumped down in one frame
            flaskHeld.Hold(dt, leaves ? new Vector3(0.3f, -0.8f, 0.3f) : Vector3.Lerp(new Vector3(0.13f, -0.32f, 0.42f), new Vector3(0.155f, -0.085f, 0.4f), pour), Quaternion.Euler(0, 0, (94 + 11 * fills) * pour), 1); // tipped further as it runs
            bool runs = t is > 1.12f and < 1.9f;
            if (stream.gameObject.activeSelf != runs) stream.gameObject.SetActive(runs);
            if (runs)
            {
                if (!done) { done = true; Poured?.Invoke(); }
                Level(Mathf.InverseLerp(1.12f, 1.9f, t) * Sips);
                Kettle.Stream(stream, new Vector3(cup.position.x, Mathf.Max(cup.position.y + 0.065f, flask.TransformPoint(0, 0.29f, 0).y), cup.position.z), tea.transform.position.y, 0.0065f, own.colour);
            }
            if (t > 2.9f) { flask.gameObject.SetActive(false); left = Sips; Level(left); own.cups--; Go(Act.Drink); }
        }
        if (act is Act.Drink or Act.Sip)
        {
            steam.transform.position = tea.transform.position;
            bool strikes = click && angler && angler.Rung; // the bell rings hard: nobody drinks up first
            if (strikes) angler.Answers = true;
            if (press.flask || strikes) { Leave(); return; }
        }
        if (act == Act.Drink && click) Go(Act.Sip);
        if (act == Act.Sip && !done && t > 0.85f) { done = true; Sipped?.Invoke(); Level(--left); }
        if (act == Act.Sip && t > 1.65f)
        {
            if (left > 0) { act = Act.Drink; return; }
            Warmth.Add(0.1f + 0.4f * Heat);
            if (own.soup) Warmth.Feed(0.4f);
            if (Nibbling.Waits(angler, this)) Diary.Saw(own.soup ? "supper soup" : "supper tea", Save.Clock());
            string taste = Heat > 0.25f ? own.taste : "미지근하게 식었다. 그래도 목은 축인다";
            Hint.Say(taste);
            Drank?.Invoke(taste);
            Leave();
        }
        if (away && t > 0.5f) { cup.gameObject.SetActive(false); act = Act.None; }
    }

    void Go(Act next) => (act, t, done) = (next, 0, false);

    void Open(CampSpot spot)
    {
        if (CanFill(spot)) { Go(Act.Fill); flaskHeld = Raise(flask, new Vector3(0.3f, -0.8f, 0.3f)); return; }
        if (!own.mine) { Hint.Say("보온병은 야영지에 있습니다. 보온병을 보고 E로 챙기세요"); return; }
        if (own.cups == 0) { Hint.Say(Is(spot, CampSpot.Kind.Pot) ? Unfit(camper.kettle.pot.Sim) : "보온병이 비었습니다. 모닥불에서 물을 끓여, 냄비를 보고 T로 담으세요"); return; }
        Go(Act.Pour);
        flaskHeld = Raise(flask, new Vector3(0.3f, -0.8f, 0.3f));
        cupHeld = Raise(cup, new Vector3(-0.25f, -0.7f, 0.3f));
        Level(0);
        Opened?.Invoke();
    }

    /// Why nothing can be drawn from the pot one stands before, by the same measure as CanFill.
    static string Unfit(StewSim sim) => sim.water <= 0.35f ? "담을 물이 모자랍니다. 냄비를 들고 호숫가에서 물을 뜨세요" : !sim.Tea && !sim.Edible ? "아직 국이 익지 않았습니다. 알맞게 익으면 T로 담으세요" : "아직 미지근합니다. 물이 뜨거워지면 T로 담으세요";

    Grip Raise(Transform what, Vector3 from)
    {
        what.gameObject.SetActive(true);
        what.position = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * from;
        return new Grip(what, eye);
    }

    void Leave()
    {
        Steam(0);
        cupHeld.Again();
        Go(Act.Away);
        PutAway?.Invoke();
    }

    /// Dipped under the rim of the pot and drawn out full.
    void Fill(float dt)
    {
        var sim = camper.kettle.pot.Sim;
        var over = camper.kettle.pot.transform.TransformPoint(0, camper.kettle.pot.Level + 0.02f, 0);
        float down = Ease(0.35f, 0.9f, t) * (1 - Ease(1.6f, 2.1f, t));
        camper.kettle.Lean(Ease(0.1f, 0.8f, t) * (1 - Ease(1.8f, 2.6f, t)));
        var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        if (t < 2.1f)
        {
            flaskHeld.Hold(dt, new Vector3(0.12f, -0.3f, 0.45f), Quaternion.identity, 1);
            // The neck goes in first.
            flask.position = Vector3.Lerp(flask.position, over + level * new Vector3(0.2f, 0.16f, -0.02f), down);
            flask.rotation = Quaternion.Slerp(flask.rotation, level * Quaternion.Euler(0, 0, 128), down);
        }
        else
        {
            if (t - dt < 2.1f) flaskHeld.Again();
            flaskHeld.Hold(dt, new Vector3(0.3f, -0.8f, 0.3f), Quaternion.identity, 1);
        }
        if (!done && t > 1.2f)
        {
            done = true;
            string taste = sim.Plain ? "뜨거운 물 한 모금이 목을 타고 내려간다" : sim.Taste();
            var colour = sim.Colour;
            own.soup = !sim.Tea;
            if (sim.Plain && Trade.Spend(Ware.Tea)) (taste, colour) = ("구수한 찻물이 속을 데운다. 마른 풀 냄새가 난다", new Color(0.3f, 0.13f, 0.03f, 0.75f)); // the trader's leaves
            while (own.cups < Cups && sim.Draw(0.15f)) own.cups++;
            (own.colour, own.taste, own.since) = (colour, taste, Save.Clock());
            Filled?.Invoke();
        }
        if (t < 2.7f) return;
        flask.gameObject.SetActive(false);
        act = Act.None;
        Hint.Say($"보온병에 {(own.soup ? "국 " : own.colour.a == 0.75f ? "찻잎을 우려 " : "")}{(own.cups == 1 ? "한" : own.cups == 2 ? "두" : "세")} 잔을 담았습니다" + (own.soup ? ". 밤 물가에서 기다리며 T로 마십니다" : ""));
    }

    void Level(float sips)
    {
        float full = sips / Sips;
        if (tea.gameObject.activeSelf != full > 0) tea.gameObject.SetActive(full > 0);
        tea.transform.localPosition = Vector3.up * Mathf.Lerp(0.006f, 0.046f, full);
        tea.transform.localScale = Vector3.one * Mathf.Lerp(0.0275f, 0.0325f, full);
        block.SetVector(BrothId, own.colour);
        block.SetVector(BoilId, Vector4.zero);
        tea.SetPropertyBlock(block);
        Steam(full > 0 ? Heat : 0);
    }

    void Steam(float amount)
    {
        steam.transform.position = tea.transform.position;
        var rate = steam.emission;
        rate.rateOverTime = amount * 9;
        var main = steam.main;
        main.startColor = new Color(0.92f, 0.93f, 0.95f, 0.26f * amount);
    }
}
