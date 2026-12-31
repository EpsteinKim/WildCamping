using System;
using UnityEngine;
using UnityEngine.Rendering;

/// What wind and rain do to the camp (Showers): the old tarpaulin over the woodpile blows off ahead of a spell and is fetched and laid back; wood left open gets wet; an open pot catches rain.
/// Nothing is lost: the sheet lies some steps off until it is fetched, and wet wood dries by day or on the fire.
public class CampWeather : Chore
{
    const float Wide = 1.5f, Deep = 1.15f, Thick = 0.012f, Flies = 3.2f, Folds = 0.45f;
    const float Reach = 0.7f, Gathered = 1.35f, Lets = 0.5f, Spread = 1.15f, Ends = 1.9f; // s: the hands at the rim, the cloth gathered in; let go of over the wood, spread
    const int Nx = 31, Nz = 25, Aside = 6, Afore = 4; // its net; how many leaves it is folded into, each five and six meshes long

    [Serializable] struct State { public double hours; public float wet; public bool off; public Vector3 at; public float yaw; }
    enum Act { None, Take, Carry, Cover, Drop }

    Act act;
    float t, called, yaw, flown = 1, folding = 1, down, ahead, stride;
    double last;
    bool off, back, tellOff, tellPot; // `back`: turned back off the wood, which is in use
    int laidOver = -1; // logs that lay under it when it was draped
    Pose from, to;
    Transform sheet, bundle;
    Mesh mesh;
    Grip grip;
    readonly Transform[] rims = new Transform[2]; // where each hand has the cloth
    readonly HandHold[] pinch = new HandHold[2], palm = new HandHold[2];
    readonly Vector3[] ends = new Vector3[2];
    Vector3[] shown, start, goal; // of the net: now, and from where to where it goes
    Transform[] stones = Array.Empty<Transform>();
    Chopper chopper;
    Guide guide;
    Pot pot;
    Angler angler;
    readonly RaycastHit[] under = new RaycastHit[16];

    /// For sound: the sheet taken up, laid down or carried off.
    public event Action Moved;

    /// How wet the piled wood is, 0 to 1.
    public float Wet { get; private set; }
    public override bool Busy => act != Act.None;
    public override string Down => act == Act.Carry ? "E로" : null;
    Transform Pile => camper.woodpile;
    float Height(Vector3 p) => camper.ground.SampleHeight(p) + camper.ground.transform.position.y;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (pot, angler, chopper) = (FindAnyObjectByType<Pot>(), GetComponent<Angler>(), GetComponent<Chopper>());
        guide = GetComponent<Guide>();
        if (sheet || !Pile || !StuffBox.Camp().TryGetValue("tarp", out var canvas)) return;
        casters = Array.FindAll(Pile.GetComponentsInChildren<Renderer>(true), r => r.shadowCastingMode == ShadowCastingMode.On);
        sheet = new GameObject("Tarpaulin over the wood", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        sheet.GetComponent<MeshFilter>().sharedMesh = mesh = new Mesh { name = "Tarpaulin" };
        (sheet.GetComponent<MeshRenderer>().sharedMaterial, sheet.GetComponent<MeshRenderer>().shadowCastingMode) = (canvas, ShadowCastingMode.Off); // the low fire's light runs along its top, which came into its own shadow in patches (as ClothShade)
        bundle = new GameObject("Tarpaulin folded").transform;
        Leaves();
        for (int i = 0; i < 2; i++)
        {
            rims[i] = new GameObject("Hand on the tarpaulin").transform;
            pinch[i] = HandHold.Gather(rims[i]);
            palm[i] = new HandHold(rims[i], Vector3.zero, new Vector3(0.45f - 0.9f * i, 0, 1), true);
        }
        // Cobbles hold its corners; a gust takes it from under them.
        stones = Array.ConvertAll(owner.cobbles ?? Array.Empty<Mesh>(), shape =>
        {
            var stone = new GameObject("Stone on the tarpaulin", typeof(MeshFilter), typeof(MeshRenderer));
            stone.GetComponent<MeshFilter>().sharedMesh = shape;
            var r = stone.GetComponent<MeshRenderer>();
            (r.sharedMaterial, r.shadowCastingMode) = (owner.cobbled, ShadowCastingMode.Off);
            return stone.transform;
        });
        Lay();
        Keep();
    }

    /// Once the camp stands, not in Start: ChoreSounds may add this before Camper has begun it, and a journey opened in between was handed to it without a camp.
    void Keep() => Save.Part("camp weather", () => new State { hours = last, wet = Wet, off = off || Busy, at = Busy ? Beside() : flown < 1 ? to.position : sheet ? sheet.position : default, yaw = Busy ? transform.eulerAngles.y : yaw }, s =>
    {
        if (act is not (Act.None or Act.Carry)) Straighten();
        back = false;
        (act, flown, last, Wet) = (Act.None, 1, s.hours, float.IsFinite(s.wet) ? Mathf.Clamp01(s.wet) : 0);
        off = tellOff = s.off && float.IsFinite(s.at.x + s.at.y + s.at.z + s.yaw) && camper.Within(s.at);
        if (off) Lay(s.at, s.yaw); else Lay();
    }, _ => default); // on another land it lies over the wood

    Vector3 Beside() => transform.position + Vector3.up * (Height(transform.position) - transform.position.y);

    void Update()
    {
        if (Time.timeScale == 0 || !sheet) return;
        Pass(Save.Clock());
        if (back)
        {
            // Laid back while nobody looks, or as soon as it rains: whoever takes one log often takes another.
            var to = Pile.position - eye.position;
            if (camper.HandsFree && !(chopper && chopper.Busy) && folding >= 1 && (Weather.Now.Rain > 0.05f || to.sqrMagnitude > 9 && Vector3.Angle(eye.forward, to) > 65)) { back = false; Lay(); if (Weather.Now.Rain > 0.05f) Turn(); }
        }
        else if (!off && !Busy && chopper && chopper.Busy) TurnBack();
        else if (!off && !Busy && folding >= 1 && Logs() != laidOver) Lay();
        if (folding < 1) Fold(Time.deltaTime);
        if (flown < 1) Fly(Time.deltaTime);
        var way = Pile.position - transform.position;
        if (way.sqrMagnitude > 25 * 25) return;
        if ((called -= Time.deltaTime) > 0 && off) Glow.Note("장작 덮개", sheet.position + Vector3.up * 0.1f, 0.7f, 0.5f, 0, Mathf.Clamp01(called));
        if (!Hint.Clear || Busy || angler && angler.Engaged) return;
        if (tellOff && off && (!guide || guide.Settled || Weather.Now.Rain > 0.05f)) // when it rains on the wood it is time
        {
            tellOff = false;
            called = 25;
            Hint.Explain("바람에 장작 덮개가 날아갔습니다. 다가가 E로 집고, 장작더미를 보며 E로 덮으면 비에 장작이 젖지 않습니다");
        }
        else if (tellPot && pot && pot.Sim.water > 0.15f && pot.Sim.Plain && pot.Sim.temperature < 40 && (!guide || guide.Settled))
        {
            tellPot = false;
            Hint.While("rain water", "냄비에 빗물이 고였습니다. E로 들어 모닥불에 걸면 물을 뜨러 가지 않고도 끓일 수 있습니다");
        }
    }

    /// Lets the hours since the last time work on the camp, one frame's or a night's.
    public void Pass(double now)
    {
        if (!(last > 0) || now < last || now - last > 30) { last = now; return; } // nobody sleeps so long: another journey was opened, one saved before there was a cover
        if (now - last < 0.02) return;
        double since = last;
        last = now;
        if (!off && !Busy && Showers.Gust(since, now) is { } gust)
        {
            Wet = Showers.Soak(Wet, since, gust, false);
            BlowOff(now - gust < 0.1);
            Wet = Showers.Soak(Wet, gust, now, true);
        }
        else Wet = Showers.Soak(Wet, since, now, off || Busy);
        if (!pot || !pot.GetComponent<Collider>().enabled) return; // in the hand
        var sim = pot.Sim;
        if (sim.water >= 0.6f || sim.pieces.Count > 0 || !sim.Plain || sim.temperature > 40) return;
        float rain = Showers.Caught(since, now);
        if (rain <= 0 || Rain.Cover(pot.transform.position + Vector3.up * 0.3f) > 0) return;
        bool dry = sim.water < 0.15f;
        sim.Fill(Mathf.Min(0.6f, sim.water + rain));
        tellPot |= dry && sim.water >= 0.15f;
    }

    // --- the sheet

    int Logs() { int n = 0; for (int i = 0; i < Pile.childCount; i++) if (Pile.GetChild(i).gameObject.activeSelf) n++; return n; }

    /// Over the woodpile.
    public void Lay() { off = back = false; Lay(Pile.position, Pile.eulerAngles.y); laidOver = Logs(); Shade(false); Weigh(); }

    /// Off the wood, before a log is taken or put there: the cloth is thrown over to the side where nothing stands, and lies there double.
    public void TurnBack()
    {
        Shade(true);
        if (!sheet || off || back || Busy) return;
        back = true;
        Drape();
        Turn();
    }

    void Turn()
    {
        folding = 0;
        Fold(0);
        Moved?.Invoke();
    }

    void Fold(float dt)
    {
        folding = Mathf.Min(1, folding + dt / Folds);
        float k = Mathf.SmoothStep(0, 1, folding), high = Mathf.Sin(Mathf.PI * k);
        for (int i = 0; i < shown.Length; i++) shown[i] = Vector3.Lerp(start[i], goal[i], k) + Vector3.up * (high * 0.45f * Mathf.Abs(goal[i].z - start[i].z));
        Show();
    }

    /// The stones at the corners: on the cloth, or on the ground where it lay.
    void Weigh()
    {
        for (int i = 0; i < stones.Length; i++)
        {
            var p = goal[(i / 2 == 0 ? 2 : Nz - 3) * Nx + (i % 2 == 0 ? 2 : Nx - 3)];
            stones[i].SetPositionAndRotation(sheet.TransformPoint(p) + Vector3.down * 0.012f, Quaternion.Euler(0, 77 * i + 20, 0));
        }
    }

    /// The wood under the cloth casts no shadow of its own: by the fire it broke out in black blotches on the cloth just above it. `wood`: it lies open, or a log is taken from it.
    public void Shade(bool wood) { foreach (var r in casters) if (r) r.shadowCastingMode = wood ? ShadowCastingMode.On : ShadowCastingMode.Off; }
    Renderer[] casters = Array.Empty<Renderer>();

    public void Lay(Vector3 at, float turn)
    {
        if (!sheet) return;
        yaw = turn;
        if (off) Shade(true);
        at.y = Height(at);
        sheet.SetPositionAndRotation(at, Quaternion.Euler(0, turn, 0));
        sheet.gameObject.SetActive(true);
        Drape();
    }

    /// The cloth as a net of points over ground and logs: it falls no steeper than cloth does, and is drawn in where it falls, so that it stays as long as it is.
    void Drape()
    {
        const float dx = Wide / (Nx - 1), dz = Deep / (Nz - 1), steep = 1.7f;
        var at = goal = new Vector3[Nx * Nz];
        var uv = new Vector2[Nx * Nz];
        for (int i = 0; i < at.Length; i++)
        {
            at[i] = new Vector3((i % Nx) * dx - Wide / 2, 0, (i / Nx) * dz - Deep / 2);
            uv[i] = new Vector2(0.06f + 0.4f * (i % Nx) / (Nx - 1), 0.1f + 0.52f * (i / Nx) / (Nz - 1)); // as the trader's (Tools/make_trader.py)
        }
        float foot = sheet.position.y;
        if (back)
        {
            Double(at, foot);
            (start, shown) = (shown, new Vector3[at.Length]);
            return;
        }
        var (solid, was) = (new float[at.Length], new Vector3[at.Length]);
        for (int round = 0; ; round++)
        {
            for (int i = 0; i < at.Length; i++)
            {
                var p = sheet.TransformPoint(at[i].x, 0, at[i].z);
                float y = Height(p) + 0.03f; // the shingle is drawn a little above the ground's own height
                for (int k = off ? 0 : Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, under, 1.3f, ~0, QueryTriggerInteraction.Ignore); k-- > 0;)
                    if (under[k].transform.IsChildOf(Pile)) y = Mathf.Max(y, under[k].point.y + Thick);
                solid[i] = y - foot;
            }
            // Over the gaps between the logs it lies from one to the next, and none of their edges comes through.
            for (int i = 0; i < at.Length; i++)
            {
                at[i].y = solid[i];
                if (off) continue;
                for (int z = Mathf.Max(0, i / Nx - 1); z <= Mathf.Min(Nz - 1, i / Nx + 1); z++)
                    for (int x = Mathf.Max(0, i % Nx - 1); x <= Mathf.Min(Nx - 1, i % Nx + 1); x++) at[i].y = Mathf.Max(at[i].y, solid[z * Nx + x]);
            }
            for (int pass = 0; pass < 24; pass++)
                for (int i = 0; i < at.Length; i++)
                {
                    int x = i % Nx, z = i / Nx;
                    float y = at[i].y;
                    if (x > 0) y = Mathf.Max(y, at[i - 1].y - steep * dx);
                    if (x < Nx - 1) y = Mathf.Max(y, at[i + 1].y - steep * dx);
                    if (z > 0) y = Mathf.Max(y, at[i - Nx].y - steep * dz);
                    if (z < Nz - 1) y = Mathf.Max(y, at[i + Nx].y - steep * dz);
                    at[i].y = y;
                }
            Even(2);
            for (int i = 0; i < at.Length; i++) at[i].y = Mathf.Max(at[i].y, solid[i]);
            if (round == 2) break;
            float Along(float step, float rise) => Mathf.Sqrt(Mathf.Max(step * step - rise * rise, 0.2f * step * step));
            for (int z = 0; z < Nz; z++)
                for (int x = 1; x <= Nx / 2; x++)
                    foreach (int s in new[] { -1, 1 })
                    {
                        int i = z * Nx + Nx / 2 + s * x;
                        at[i].x = at[i - s].x + s * Along(dx, at[i].y - at[i - s].y);
                    }
            for (int x = 0; x < Nx; x++)
                for (int z = 1; z <= Nz / 2; z++)
                    foreach (int s in new[] { -1, 1 })
                    {
                        int row = Nz / 2 + s * z, i = row * Nx + x;
                        if (row < Nz) at[i].z = at[i - s * Nx].z + s * Along(dz, at[i].y - at[i - s * Nx].y);
                    }
            Even(6); // cloth is one piece: each row for itself had a ragged end
        }
        // Creases: it was folded, and it is old.
        for (int i = 0; i < at.Length; i++)
        {
            float u = (i % Nx) * dx, v = (i / Nx) * dz;
            at[i].y += (off ? 0.045f : 0.016f) * Mathf.Pow(1 - Mathf.Abs(2 * Mathf.PerlinNoise(u * 3.1f + v * 1.3f + 7, v * 3.7f - u + 3) - 1), 3);
        }
        // Each point towards the middle of its neighbours; the rim only along itself, so that the sheet does not shrink.
        void Even(int times)
        {
            while (times-- > 0)
            {
                at.CopyTo(was, 0);
                for (int i = 0; i < at.Length; i++)
                {
                    int x = i % Nx, z = i / Nx;
                    bool wide = x is > 0 and < Nx - 1, deep = z is > 0 and < Nz - 1;
                    if (!wide && !deep) continue;
                    var (sum, n) = (Vector3.zero, 0);
                    if (wide) { sum += was[i - 1] + was[i + 1]; n += 2; }
                    if (deep) { sum += was[i - Nx] + was[i + Nx]; n += 2; }
                    at[i] = Vector3.Lerp(was[i], sum / n, 0.5f);
                }
            }
        }
        if (mesh.vertexCount == 0)
        {
            var sides = new int[(Nx - 1) * (Nz - 1) * 6];
            for (int i = 0, k = 0; i < Nx * (Nz - 1); i++)
                if (i % Nx < Nx - 1) foreach (int c in new[] { 0, Nx, 1, 1, Nx, Nx + 1 }) sides[k++] = i + c;
            (mesh.vertices, mesh.uv, mesh.triangles) = (at, uv, sides);
            mesh.MarkDynamic();
        }
        start = shown ?? at;
        shown = (Vector3[])at.Clone();
        Show();
    }

    void Show()
    {
        mesh.vertices = shown;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
    }

    /// Beside the wood, folded once along the pile.
    void Double(Vector3[] at, float foot)
    {
        const float line = 0.27f; // m from the pile's middle: past the ends of the logs
        int Stand(int way)
        {
            int n = 0;
            foreach (var c in Physics.OverlapBox(Pile.TransformPoint(0, 0.3f, way * 0.7f), new Vector3(0.65f, 0.2f, 0.38f), Pile.rotation, ~0, QueryTriggerInteraction.Ignore)) if (c is not TerrainCollider && !c.transform.IsChildOf(Pile)) n += c.transform == transform ? 3 : 1;
            return n;
        }
        int ahead = Stand(1), behind = Stand(-1), side = ahead < behind || ahead == behind && Pile.InverseTransformPoint(transform.position).z < 0 ? 1 : -1;
        for (int i = 0; i < at.Length; i++)
        {
            float far = at[i].z * side, u = at[i].x, over = Mathf.Clamp01((line - far) / 0.1f);
            float z = side * (line + Mathf.Abs(far - line));
            float y = Height(sheet.TransformPoint(u, 0, z)) + 0.03f + 0.02f * over - foot;
            at[i] = new Vector3(u + 0.03f * over * Mathf.Sin(far * 9), y + 0.02f * Mathf.Pow(1 - Mathf.Abs(2 * Mathf.PerlinNoise(u * 3 + 5, far * 4 + 3) - 1), 3), z);
        }
    }

    /// Down the wind from the lake to open dry ground some steps off. `seen`: it happens now, before the eyes.
    public void BlowOff(bool seen)
    {
        if (!sheet) return;
        Vector3 wind = Quaternion.Euler(0, -Wind.Heading, 0) * Vector3.right, fire = camper.fire.transform.position;
        foreach (float far in new[] { 7f, 5.5f, 8.5f, 4 })
            foreach (int turn in new[] { 0, 20, -20, 40, -40, 65, -65, 90, -90 })
            {
                var at = Pile.position + Quaternion.Euler(0, turn, 0) * wind * far;
                at.y = Height(at);
                if (at.y < WaterLevel.Still(at) + 0.4f || (at - fire).sqrMagnitude < 3 * 3 || Rain.Cover(at) > 0 || Physics.CheckBox(at + Vector3.up * 0.55f, new Vector3(0.8f, 0.4f, 0.8f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                (off, back, tellOff) = (true, false, true);
                if (seen) called = 25; // named at once, explained when there is time
                from = new(sheet.position + Vector3.up * 0.4f, sheet.rotation);
                Lay(at, Pile.eulerAngles.y + 70 + turn);
                to = new(sheet.position, sheet.rotation);
                if (seen) { flown = 0; Fly(0); Moved?.Invoke(); }
                return;
            }
        // shortcut: no open ground within 9 m and it stays on the wood; look farther if the camp is ever moved among trees
    }

    /// Lifted by one edge it sails low over the ground, turning over, and settles.
    void Fly(float dt)
    {
        flown = Mathf.Min(1, flown + dt / Flies);
        float k = Mathf.SmoothStep(0, 1, flown), high = Mathf.Sin(Mathf.PI * flown);
        sheet.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, k) + Vector3.up * (1.1f * high + 0.12f * high * Mathf.Sin(flown * 19)),
            Quaternion.Slerp(from.rotation, to.rotation, k) * Quaternion.Euler(38 * high * Mathf.Sin(flown * 11), 0, 30 * high * Mathf.Sin(flown * 8 + 1)));
        // Cloth, not a board: waves run through it and the corners hang behind.
        for (int i = 0; i < shown.Length; i++)
        {
            var p = goal[i];
            shown[i] = p + Vector3.up * (high * (0.11f * Mathf.Sin(p.x * 6 + p.z * 3 - flown * 40) + 0.05f * Mathf.Sin(p.z * 11 - p.x * 4 - flown * 63) - 0.45f * p.x * p.x));
        }
        Show();
    }

    // --- the hands

    bool Sees(Vector3 at, float wide)
    {
        var way = at - eye.position;
        float along = Vector3.Dot(way, eye.forward);
        return along > 0.2f && way.sqrMagnitude < 2.6f * 2.6f && (way - eye.forward * along).sqrMagnitude < wide * wide;
    }

    public override string Offer(CampSpot spot)
    {
        if (!sheet) return "";
        if (act == Act.Carry) return Sees(Pile.position + Vector3.up * 0.15f, 0.7f) ? "E  장작더미 덮기" : "장작더미를 보면 덮을 수 있습니다   E  덮개 내려놓기";
        if (act != Act.None) return "";
        if (off && Is(spot, CampSpot.Kind.Wood)) called = Mathf.Max(called, 4); // where the cover went
        return off && flown >= 1 && !spot && !camper.Seated && walker.enabled && Sees(sheet.position + Vector3.up * 0.05f, 0.65f) ? "E  장작 덮개 집기" : "";
    }

    public override void Use(CampSpot spot)
    {
        if (act == Act.None) Go(Act.Take);
        else if (act == Act.Carry && Sees(Pile.position + Vector3.up * 0.15f, 0.7f)) Go(Act.Cover);
        else if (act == Act.Carry)
        {
            if (!Floor(out var at, out _)) { Hint.Say("여기에는 덮개를 내려놓을 수 없습니다. 평평한 땅을 보세요"); return; }
            to = new(at, Quaternion.identity);
            Go(Act.Drop);
        }
    }

    void Go(Act next)
    {
        (act, t, folding) = (next, 0, 1);
        if (next != Act.Take)
        {
            // Where it will lie is known at once; it stays in the hands until it leaves them.
            if (next == Act.Cover) Lay(); else { off = true; Lay(to.position, transform.eulerAngles.y); }
            Heap(goal, 0);
        }
        // The rim nearest to the feet, and one hand to each side of it.
        var (feet, mid, least) = (transform.position, sheet.position, float.MaxValue);
        for (int i = 0; i < goal.Length; i++)
        {
            if (i % Nx is > 0 and < Nx - 1 && i / Nx is > 0 and < Nz - 1) continue;
            var p = sheet.TransformPoint(goal[i]);
            if ((p - feet).sqrMagnitude < least) (mid, least) = (p, (p - feet).sqrMagnitude);
        }
        var way = Vector3.ProjectOnPlane(mid - feet, Vector3.up);
        var turn = Quaternion.LookRotation(way.sqrMagnitude > 1e-4f ? way : transform.forward);
        for (int i = 0; i < 2; i++) ends[i] = mid + turn * new Vector3(0.34f * i - 0.17f, 0.03f, 0.03f);
        // Down and forward until the arms reach it; one step more when that is not enough.
        down = Mathf.Clamp(feet.y + Camper.Standing - mid.y - 0.45f, 0.1f, 1.2f);
        stride = Mathf.Max(0, way.magnitude - 1.3f);
        ahead = Mathf.Clamp(way.magnitude - stride - 0.42f, 0.1f, 0.9f);
        walker.Seated = true; // the feet stay while bending down
    }

    void Straighten()
    {
        eye.localPosition = Vector3.up * Camper.Standing;
        walker.Seated = false;
    }

    public override void Tick(float dt, Press press)
    {
        if (act == Act.None) return;
        float before = t;
        t += dt;
        bool taking = act == Act.Take, putting = act is Act.Cover or Act.Drop;
        if (taking || putting)
        {
            float bent = Ease(0, 0.6f, t) * (1 - Ease(taking ? 0.85f : 1.25f, Ends, t));
            eye.localPosition = Vector3.up * Camper.Standing + new Vector3(0, -down, ahead) * bent;
            var mid = (ends[0] + ends[1]) / 2;
            if (t < 0.6f)
            {
                walker.Toward(mid - eye.position, 1 - Mathf.Exp(-6 * dt));
                if (stride > 0) GetComponent<CharacterController>().Move(Vector3.ProjectOnPlane(mid - transform.position, Vector3.up).normalized * (stride * dt / 0.6f));
            }
        }
        if (taking)
        {
            if (t < Reach)
            {
                Hold(0);
                for (int i = 0; i < 2 && t > 0.2f; i++) { pinch[i].Closed = Mathf.InverseLerp(0.2f, Reach, t); camper.Held[i] = pinch[i]; }
                return;
            }
            if (before < Reach)
            {
                bundle.SetPositionAndRotation((ends[0] + ends[1]) / 2, Quaternion.Euler(0, transform.eulerAngles.y, 0));
                grip = new Grip(bundle, eye, Gathered - Reach);
                start = (Vector3[])shown.Clone();
                Shade(true);
                Moved?.Invoke();
            }
            Carry(dt);
            float k = Mathf.InverseLerp(Reach, Gathered, t);
            if (k < 1) { Heap(start, 1 - Mathf.SmoothStep(0, 1, k)); Hold(k); return; }
            if (before < Gathered) { folded.CopyTo(shown, 0); Show(); }
            sheet.SetPositionAndRotation(bundle.position, bundle.rotation);
            Hold(1);
            if (t < Ends) return;
            Straighten();
            act = Act.Carry;
            return;
        }
        if (act == Act.Carry) { Carry(dt); sheet.SetPositionAndRotation(bundle.position, bundle.rotation); Hold(1); return; }
        // Down with it, and spread from the hands: they take it to the near rim, the rest falls over the wood.
        if (t < Lets) { Carry(dt); Heap(goal, 0); Hold(1); return; }
        if (before < Lets) Moved?.Invoke();
        float laid = Mathf.InverseLerp(Lets, Spread, t);
        if (laid < 1) Heap(goal, Mathf.SmoothStep(0, 1, laid));
        else if (before < Spread) { goal.CopyTo(shown, 0); Show(); }
        if (t < Spread + 0.25f) Hold(1 - laid, 1 - Mathf.InverseLerp(Spread, Spread + 0.25f, t));
        if (t < Ends) return;
        Straighten();
        if (act == Act.Cover) Hint.Say(Wet > 0.3f ? "장작을 덮었다. 젖은 장작은 낮 동안 마른다" : "장작을 덮었다. 비가 와도 마른 채로 있다");
        act = Act.None;
    }

    void Carry(float dt) => grip.Hold(dt, new Vector3(0, -0.3f, 0.44f), Quaternion.identity, 0.7f);

    Vector3[] folded; // the net in the hands, in the space of the bundle

    /// To and fro along both sides, leaf upon leaf, as one folds a sheet; no two edges lie quite on each other.
    void Leaves()
    {
        const float leaf = 0.0026f;
        folded = new Vector3[Nx * Nz];
        for (int i = 0; i < folded.Length; i++)
        {
            float u = i % Nx / (float)(Nx - 1) * Aside, v = i / Nx / (float)(Nz - 1) * Afore, turned = Mathf.PingPong(v, 1), low = Rise(u);
            int half = Mathf.Min((int)v, Afore - 1);
            // Every second leaf along lies upside down on the one before.
            float y = Mathf.Lerp(half * Aside + (half % 2 == 0 ? low : Aside - low), v * Aside, Mathf.Clamp01(1 - 7 * Mathf.Min(turned, 1 - turned)));
            float slip = 0.011f * Mathf.Sin(half * 4.1f + (int)u * 2.3f), skew = 0.05f * Mathf.Sin(half * 2.7f + 1);
            var p = new Vector2((Mathf.PingPong(u, 1) - 0.5f) * Wide / Aside + slip, (turned - 0.5f) * Deep / Afore + slip * 0.8f);
            p += new Vector2(p.y, -p.x) * skew;
            // Soft: it hangs down past the hands on every side, more in front, and is never flat.
            float hangs = 1.5f * p.x * p.x + (p.y < 0 ? 2.2f : 0.9f) * p.y * p.y, waves = 0.005f * Mathf.Sin(p.x * 31) * Mathf.Cos(p.y * 23); // the same in every leaf, or they cut through each other
            folded[i] = new Vector3(p.x, y * leaf - hangs + waves, p.y);
        }
        static float Rise(float u) => Mathf.Floor(u) + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1.2f, u % 1)) - (u >= 1 ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.2f, 0.2f, u % 1)) : 0) + 0.5f;
    }

    /// Between folded in the hands (0) and how it `lies` (1): drawn in towards the body first, then from both sides.
    void Heap(Vector3[] lies, float k)
    {
        float deep = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1, k)), wide = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 0.8f, k)), high = Mathf.InverseLerp(0.1f, 1, k);
        for (int i = 0; i < shown.Length; i++)
        {
            var (at, to) = (bundle.InverseTransformPoint(sheet.TransformPoint(lies[i])), folded[i]);
            shown[i] = sheet.InverseTransformPoint(bundle.TransformPoint(Mathf.Lerp(to.x, at.x, wide), Mathf.Lerp(to.y, at.y, high), Mathf.Lerp(to.z, at.z, deep)));
        }
        Show();
    }

    /// The hands on the rim where it lies (0), palm down, or under the bundle (1).
    void Hold(float k, float closed = 1)
    {
        // They keep the rim between thumb and fingers and slip under it when it is folded: open before that, the thumbs stood through the cloth.
        float open = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1, k));
        k = Mathf.SmoothStep(0, 1, k);
        for (int i = 0; i < 2; i++)
        {
            var under = bundle.TransformPoint(0.2f * i - 0.1f, -0.006f, 0);
            rims[i].SetPositionAndRotation(Vector3.Lerp(ends[i], under, k), Quaternion.Slerp(Quaternion.Euler(40, transform.eulerAngles.y, 0), bundle.rotation, k));
            (pinch[i].Closed, pinch[i].Regrip) = (closed, (palm[i], open));
            camper.Held[i] = open >= 1 ? palm[i] : pinch[i];
        }
    }
}
