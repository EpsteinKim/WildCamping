using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

[System.Serializable]
public struct Catch
{
    public string kind;
    public float kg;
    public double hours; // in-game, since the first midnight
}

/// Rod in hand. Hold left to load a cast and let go to throw; left again strikes; right reels.
[DefaultExecutionOrder(50)]
public class Angler : MonoBehaviour
{
    public Material rodSkin, corkSkin, lineSkin, redSkin, whiteSkin, fishSkin;
    public Mesh fishShape;
    public Terrain ground;
    public WaterSurface water, pond;

    /// Set by the automatic play test, which then works Hold and Reel itself.
    [System.NonSerialized] public bool bot, Hold, Reel;
    public FishingSim Sim { get; private set; }
    public string Note { get; private set; } = "왼쪽 버튼을 눌렀다 놓으면 던집니다";
    public float CaughtKg { get; private set; }
    /// Every fish of this journey, oldest first.
    public static List<Catch> Catches { get; private set; } = new();

    /// For sound: a cast left the rod, with 0..1 of full power.
    public event System.Action<float> Threw;
    /// Line speed of the turning reel in m/s.
    public const float Winding = 0.95f;

    const float RodLength = 2.6f, FullLoad = 1.1f;
    const int Rings = 30, Sides = 8;

    Transform eye, rod, bobber, fish;
    Mesh blank;
    readonly Vector3[] verts = new Vector3[Rings * Sides];
    LineRenderer line;
    WaterSearchParameters search;
    WaterSearchResult found;
    WaterSurface last;
    bool held, deep, thrown, splashed;
    float load, swing, swingSpeed, wait, over, kg, waterAt;
    Vector3 bend, bendSpeed, tip, lastTip;

    void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        rod = new GameObject("Rod").transform;
        rod.SetParent(eye, false);
        blank = new Mesh { name = "Rod blank" };
        blank.MarkDynamic();
        var tris = new int[(Rings - 1) * Sides * 6];
        for (int r = 0, n = 0; r < Rings - 1; r++)
            for (int s = 0; s < Sides; s++)
            {
                int a = r * Sides + s, b = r * Sides + (s + 1) % Sides;
                tris[n++] = a; tris[n++] = a + Sides; tris[n++] = b; tris[n++] = b; tris[n++] = a + Sides; tris[n++] = b + Sides;
            }
        blank.vertices = verts;
        blank.triangles = tris;
        Part("Blank", blank, rodSkin, rod);
        Shape(PrimitiveType.Cylinder, corkSkin, rod, new Vector3(0, 0, 0.12f), new Vector3(0.03f, 0.19f, 0.03f), 90);
        Shape(PrimitiveType.Cylinder, rodSkin, rod, new Vector3(0, -0.055f, 0.2f), new Vector3(0.055f, 0.018f, 0.055f), 0).Rotate(0, 0, 90);
        Shape(PrimitiveType.Cylinder, rodSkin, rod, new Vector3(0, -0.02f, 0.2f), new Vector3(0.012f, 0.03f, 0.012f), 0);

        bobber = new GameObject("Float").transform;
        Shape(PrimitiveType.Sphere, whiteSkin, bobber, new Vector3(0, -0.012f, 0), new Vector3(0.05f, 0.075f, 0.05f), 0);
        Shape(PrimitiveType.Sphere, redSkin, bobber, new Vector3(0, 0.012f, 0), new Vector3(0.049f, 0.06f, 0.049f), 0);
        Shape(PrimitiveType.Cylinder, redSkin, bobber, new Vector3(0, 0.055f, 0), new Vector3(0.007f, 0.025f, 0.007f), 0);

        fish = Part("Fish", fishShape, fishSkin, null);
        line = new GameObject("Line").AddComponent<LineRenderer>();
        line.sharedMaterial = lineSkin;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.numCapVertices = 0;
        lastTip = tip = PoseRod(0);
        NewRig();
        Say(Note);
        Save.Part("catches", () => Catches, list => Catches = list ?? new());
    }

    // Disabled while the hands hold something else: the rod goes out of sight.
    void OnEnable() => Stow(true);
    void OnDisable() => Stow(false);

    void Stow(bool inHand)
    {
        if (!rod || !fish || !line) return;
        if (!inHand) fish.gameObject.SetActive(false);
        foreach (var part in new[] { rod, bobber, line.transform }) if (part) part.gameObject.SetActive(inHand);
        held = true; load = -1; // the button that is down now belongs to the other thing
    }

    static Transform Part(string name, Mesh mesh, Material skin, Transform parent)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = skin;
        return go.transform;
    }

    static Transform Shape(PrimitiveType type, Material skin, Transform parent, Vector3 at, Vector3 size, float pitch)
    {
        var go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = skin;
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(pitch, 0, 0));
        go.transform.localScale = size;
        return go.transform;
    }

    void NewRig()
    {
        Sim = new FishingSim(tip, waterAt, Random.Range(1, int.MaxValue));
        Sim.Happened += On;
        wait = 0; over = 0; deep = thrown = splashed = false;
    }

    void Say(string text) => Hint.Say(Note = text);

    void On(FishingEvent e)
    {
        switch (e)
        {
            case FishingEvent.Splash:
                var f = Sim.FloatPosition;
                splashed = true;
                deep = waterAt - GroundAt(f) > 1.6f;
                wait = Random.Range(5f, 16f);
                Say(deep ? "찌를 지켜보세요. 쑥 잠기면 왼쪽 버튼으로 챕니다" : "너무 얕습니다. 오른쪽 버튼으로 감아 더 멀리 던지세요");
                break;
            case FishingEvent.Hooked: Say("걸렸다! 오른쪽 버튼으로 감되, 세게 당기면 놓아 주세요"); break;
            case FishingEvent.Landed: CaughtKg = kg; Catches.Add(new Catch { kind = "무지개송어", kg = kg, hours = Save.Clock() }); over = 1e9f; Say($"무지개송어 {kg:0.0}kg. 왼쪽 버튼으로 넣기"); break;
            case FishingEvent.Spooked: Say("너무 일렀다. 물고기가 달아났다"); wait = Random.Range(8f, 20f); break;
            case FishingEvent.SpatHook: Say("늦었다. 미끼만 물고 갔다"); wait = Random.Range(6f, 16f); break;
            case FishingEvent.ThrewHook: Say("바늘이 빠졌다"); wait = Random.Range(8f, 20f); break;
            case FishingEvent.LineBroke: Say("줄이 끊어졌다"); over = 2.5f; break;
        }
    }

    float GroundAt(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;

    void LateUpdate()
    {
        if (Time.timeScale == 0) { load = Mathf.Min(load, 0); return; } // a cast being loaded is given up, not thrown on the way back
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (!bot && Mouse.current != null)
        {
            Hold = Mouse.current.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked;
            Reel = Mouse.current.rightButton.isPressed && Cursor.lockState == CursorLockMode.Locked;
        }
        bool pressed = Hold && !held, released = !Hold && held;
        held = Hold;

        if (thrown && Reel && Sim.LineLength < 1.2f && (splashed || GroundAt(Sim.FloatPosition) > Sim.FloatPosition.y - 0.1f) && Sim.Fish == FishState.None) thrown = splashed = deep = false;
        bool ready = !thrown && Sim.LineLength < 1.2f && Sim.Fish == FishState.None && over == 0;
        if (pressed && Sim.Fish == FishState.Landed) { if (TryGetComponent<Camper>(out var camper)) camper.GiveFish(kg); NewRig(); ready = false; held = true; load = -1; }
        else if (pressed && !ready && over == 0) { Sim.Strike(); swingSpeed += 420; }
        if (ready && Hold && load >= 0) load = Mathf.Min(load + dt, FullLoad);
        if (over > 0 && over < 1e8f && (over -= dt) <= 0) { over = 0; NewRig(); }

        // The arm: draws the rod back while loading, whips it forward on release, and settles.
        float rest = load > 0 ? -70 * Mathf.SmoothStep(0, 1, load / FullLoad) : Sim.Fish == FishState.Hooked ? -6 : 0;
        for (float left = dt; left > 0; left -= 0.004f)
        {
            float h = Mathf.Min(left, 0.004f);
            swingSpeed += ((rest - swing) * 160 - swingSpeed * 18) * h;
            swing += swingSpeed * h;
        }

        if (released && load > 0.12f && ready)
        {
            float power = load / FullLoad;
            var aim = Quaternion.AngleAxis(Mathf.Clamp(eye.eulerAngles.x > 180 ? eye.eulerAngles.x - 360 : eye.eulerAngles.x, -30, 20), eye.right)
                * Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            thrown = Sim.Cast((aim + Vector3.up * 0.65f).normalized * Mathf.Lerp(7, 19, power));
            swingSpeed += 900 * power;
            if (thrown) Threw?.Invoke(power);
        }
        if (released) load = 0;

        // Bend follows the pull of the line and the whip of the tip, smoothed so rod and line cannot feed each other.
        var straight = PoseRod(swing);
        var pull = Sim.Line.Length > 1 ? (Sim.Line[1] - Sim.Line[0]).normalized * Mathf.Min(Sim.Tension, 18) * 0.1f : Vector3.zero;
        var whip = Vector3.ClampMagnitude((lastTip - straight) * 0.8f, 0.5f);
        if ((lastTip - straight).sqrMagnitude > 9) { lastTip = tip = straight; NewRig(); } // moved far at once, by waking at camp: line and float come along
        lastTip = straight;
        bendSpeed += ((pull + whip - bend) * 190 - bendSpeed * 16) * Mathf.Min(dt, 0.033f);
        bend = Vector3.ClampMagnitude(bend + bendSpeed * Mathf.Min(dt, 0.033f), 1.3f);
        tip = BuildRod();

        waterAt = WaterAt(Sim.FloatPosition);
        // Until it is thrown the float hangs at the tip; walking must not drag line off the reel.
        Sim.Tick(dt, tip, waterAt, !thrown && over == 0 ? 4 : Reel && (splashed || Sim.Fish != FishState.None || GroundAt(Sim.FloatPosition) > Sim.FloatPosition.y - 0.1f) ? Winding : 0);
        if (deep && Sim.Fish == FishState.None && over == 0 && (wait -= dt * (1 + Mathf.Min(1, Weather.Now.Rain * 2))) < 0) Send(); // rain brings the fish up
        Show();
    }

    void Send()
    {
        var f = Sim.FloatPosition;
        for (int i = 0; i < 12; i++)
        {
            var from = f + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * 6;
            from.y = waterAt - 1.2f;
            if (GroundAt(from) > from.y - 0.3f) continue;
            kg = Mathf.Lerp(0.3f, 1.8f, Mathf.Pow(Random.value, 1.7f));
            if (Sim.SendFish(from, kg, kg * 10)) return;
        }
        wait = 3;
    }

    float WaterAt(Vector3 p)
    {
        var here = pond && pond.enabled && Vector3.Distance(p, pond.transform.position) < 45 ? pond : water;
        search.startPositionWS = here == last ? found.candidateLocationWS : p;
        last = here;
        search.targetPositionWS = p;
        search.error = 0.01f;
        search.maxIterations = 8;
        return here.ProjectPointOnWaterSurface(search, out found) ? found.projectedPositionWS.y : here.transform.position.y;
    }

    /// Puts the grip in the hand and returns where an unbent tip would be.
    Vector3 PoseRod(float angle)
    {
        rod.SetLocalPositionAndRotation(new Vector3(0.26f, -0.3f + angle * 0.001f, 0.42f), Quaternion.Euler(-32 + angle, -5, 0));
        return rod.TransformPoint(0, 0, RodLength);
    }

    Vector3 BuildRod()
    {
        var local = rod.InverseTransformDirection(bend);
        local.z = 0;
        float drop = local.sqrMagnitude / (RodLength * 1.6f);
        Vector3 end = default;
        for (int r = 0; r < Rings; r++)
        {
            float t = r / (Rings - 1f), curve = t * t * (0.35f + 0.65f * t), radius = Mathf.Lerp(0.0075f, 0.0012f, Mathf.Sqrt(t));
            end = new Vector3(local.x * curve, local.y * curve, RodLength * t - drop * curve);
            for (int s = 0; s < Sides; s++)
            {
                float a = s * Mathf.PI * 2 / Sides;
                verts[r * Sides + s] = end + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
        }
        blank.vertices = verts;
        blank.RecalculateNormals();
        blank.RecalculateBounds();
        return rod.TransformPoint(end);
    }

    void Show()
    {
        var f = Sim.FloatPosition;
        f.y = Mathf.Max(f.y, GroundAt(f) + 0.03f);
        bobber.gameObject.SetActive(!Sim.LineBroken);
        // Upright when floating, hanging along the line otherwise.
        var along = (Sim.Line[^1] - Sim.Line[^2]).normalized;
        bool floating = Mathf.Abs(f.y - waterAt) < 0.3f;
        bobber.SetPositionAndRotation(f, Quaternion.Slerp(bobber.rotation, Quaternion.FromToRotation(Vector3.up, floating ? Vector3.up - along * 0.25f : -along), 12 * Time.deltaTime));

        int n = Sim.Line.Length;
        line.positionCount = n + 1;
        for (int i = 0; i < n; i++)
        {
            var p = Sim.Line[i];
            p.y = Mathf.Max(p.y, GroundAt(p) + 0.005f);
            line.SetPosition(i, p);
        }
        line.SetPosition(n, Sim.HookPosition);
        // Real line is thinner than a pixel; widen it with distance so it stays a hair on screen.
        line.startWidth = 0.0012f;
        line.endWidth = Mathf.Max(0.0012f, Vector3.Distance(eye.position, f) * 0.0005f);

        bool landed = Sim.Fish == FishState.Landed;
        fish.gameObject.SetActive(landed || Sim.Fish is FishState.Hooked or FishState.Taking);
        if (!fish.gameObject.activeSelf) return;
        float size = Mathf.Pow(kg, 1 / 3f) * 0.44f / fishShape.bounds.size.z; // a 1 kg trout is about 44 cm
        fish.localScale = Vector3.one * size;
        if (landed)
        {
            float sway = Mathf.Sin(Time.time * 2.3f) * 7;
            fish.SetPositionAndRotation(eye.TransformPoint(-0.12f, -0.1f, 0.75f), eye.rotation * Quaternion.Euler(-62 + sway * 0.4f, 90 + sway, 0));
        }
        else
        {
            var way = Sim.FishPosition - fish.position;
            if (way.sqrMagnitude > 1e-5f) fish.rotation = Quaternion.Slerp(fish.rotation, Quaternion.LookRotation(way), 6 * Time.deltaTime);
            fish.position = Sim.FishPosition;
        }
    }
}
