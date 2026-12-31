using System;
using UnityEngine;
using UnityEngine.Rendering;

/// What wind and rain do to the camp (Showers): the old tarpaulin over the woodpile blows off ahead of a spell and is fetched and laid back; wood left open gets wet; an open pot catches rain.
/// Nothing is lost: the sheet lies some steps off until it is fetched, and wet wood dries by day or on the fire.
public class CampWeather : Chore
{
    const float Wide = 1.5f, Deep = 1.15f, Thick = 0.012f, Flies = 3.2f, Folds = 0.45f;
    const float Seizes = 0.9f, Ends = 2.8f, Sets = 0.95f; // s: the hands at the far rim; the bundle where it is carried; how long they take over the stones once it lies
    const int Nx = 31, Nz = 25; // its net
    const float Leaf = 0.0045f; // m from one layer of the folded cloth to the next: nearer, they showed through each other

    [Serializable] struct State { public double hours; public float wet; public bool off; public Vector3 at; public float yaw; }
    enum Act { None, Take, Carry, Cover, Drop }

    Act act;
    float t, called, yaw, flown = 1, folding = 1, down;
    double last;
    bool off, back, tellOff, tellPot; // `back`: turned back off the wood, which is in use
    int laidOver = -1; // logs that lay under it when it was draped
    Pose from, to;
    Transform sheet, bundle;
    Mesh mesh;
    Grip grip;
    readonly Transform[] rims = new Transform[2]; // where each hand has the cloth
    readonly HandHold[] pinch = new HandHold[2], palm = new HandHold[2];
    Vector3 inward = Vector3.forward, stride; // from the side of the cloth nearest to the body to the one across, in the space of the sheet; the way to where one kneels
    Vector3 kneel; // and that place
    float broad = Wide, deep = Deep; // m: that side, and how far the other is from it
    Pose bed, stack; // the sheet, and on it the folded cloth
    Vector3[] bedding, flat; // the lying net without its creases, and what of them is left at the moment
    Vector3[] shown, start, goal; // of the net: now, and from where to where it goes
    Transform[] stones = Array.Empty<Transform>();
    Chopper chopper;
    Guide guide;
    Pot pot;
    Angler angler;
    GroundCover grass;
    readonly System.Collections.Generic.List<Vector4> tufts = new();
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
        grass = FindAnyObjectByType<GroundCover>();
        if (sheet || !Pile || !StuffBox.Camp().TryGetValue("tarp", out var canvas)) return;
        casters = Array.FindAll(Pile.GetComponentsInChildren<Renderer>(true), r => r.shadowCastingMode == ShadowCastingMode.On);
        sheet = new GameObject("Tarpaulin over the wood", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        sheet.GetComponent<MeshFilter>().sharedMesh = mesh = new Mesh { name = "Tarpaulin" };
        (sheet.GetComponent<MeshRenderer>().sharedMaterial, sheet.GetComponent<MeshRenderer>().shadowCastingMode) = (canvas, ShadowCastingMode.Off); // the low fire's light runs along its top, which came into its own shadow in patches (as ClothShade)
        bundle = new GameObject("Tarpaulin folded").transform;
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
        if (off) { Lay(s.at, s.yaw); Press(); } else { Lay(); if (grass) grass.Free(); }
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

    /// The stones on its rims, two before the one who lays it and two across. `s`: since the cloth lay, while the hands draw them onto it from where they wait on the ground beside it.
    void Weigh(float s = 9)
    {
        for (int i = 0; i < stones.Length; i++)
        {
            bool across = i > 1;
            float u = across ? Ease(0.15f, 0.4f, s) : Ease(0.7f, Sets, s), a = 0.8f * (i % 2) - 0.4f, b = Mathf.Lerp(across ? deep + 0.16f : -0.14f, across ? deep - 0.07f : 0.07f, u);
            var ahead = Quaternion.Euler(0, Pile.eulerAngles.y, 0) * inward;
            var at = Pile.position + Vector3.Cross(Vector3.up, ahead) * a + ahead * (b - deep / 2);
            at.y = Height(at);
            if (u > 0) at = Vector3.Lerp(at, On(goal, a, b), u) + Vector3.up * (0.04f * Mathf.Sin(Mathf.PI * u));
            stones[i].SetPositionAndRotation(at + Vector3.down * 0.012f, Quaternion.Euler(0, 77 * i + 20, 0));
        }
    }

    /// The side that is nearest to one who stands `here`, in the cloth's own space: before that one kneels.
    void Face(Vector3 here)
    {
        bool end = Mathf.Abs(here.x) - Wide / 2 > Mathf.Abs(here.z) - Deep / 2;
        inward = end ? new Vector3(-Mathf.Sign(here.x), 0, 0) : new Vector3(0, 0, -Mathf.Sign(here.z));
        (broad, deep) = end ? (Deep, Wide) : (Wide, Deep);
    }

    /// The wood under the cloth casts no shadow of its own: by the fire it broke out in black blotches on the cloth just above it. `wood`: it lies open, or a log is taken from it.
    public void Shade(bool wood) { if (sheet) Glow.Cover(Pile, !wood, Busy ? null : sheet.GetComponent<Renderer>()); foreach (var r in casters) if (r) r.shadowCastingMode = wood ? ShadowCastingMode.On : ShadowCastingMode.Off; }
    Renderer[] casters = Array.Empty<Renderer>();

    public void Lay(Vector3 at, float turn)
    {
        if (!sheet) return;
        yaw = turn;
        if (off) Shade(true);
        at.y = Height(at);
        sheet.SetPositionAndRotation(at, Quaternion.Euler(0, turn, 0));
        sheet.gameObject.SetActive(true);
        tufts.Clear();
        if (off && grass) grass.Under(at, sheet.right, Patch, Downwind, tufts);
        Drape();
    }

    static readonly Vector2 Patch = new(Wide / 2, Deep / 2); // the grass it presses down

    /// Its weight comes to rest on the grass.
    void Press() { if (off && grass) grass.Press(sheet.position, sheet.right, Patch, Downwind); }
    static Vector3 Downwind => Quaternion.Euler(0, -Wind.Heading, 0) * Vector3.right;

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
                bool rim = i % Nx is 0 or Nx - 1 || i / Nx is 0 or Nz - 1;
                float y = Height(p) + (off && !rim ? 0.055f : 0.03f); // the shingle is drawn a little above the ground's own height, and about the camp pebbles lie on it that nothing can feel
                for (int k = off ? 0 : Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, under, 1.3f, ~0, QueryTriggerInteraction.Ignore); k-- > 0;)
                    if (under[k].transform.IsChildOf(Pile)) y = Mathf.Max(y, under[k].point.y + Thick);
                // On grass it lies on the tufts bent under it and sags between them.
                foreach (var tuft in tufts) y = Mathf.Max(y, tuft.y + 0.03f + tuft.w - 0.7f * Mathf.Max(0, new Vector2(p.x - tuft.x, p.z - tuft.z).magnitude - 0.12f));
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

    /// Down the wind from the lake to open dry ground some steps off, with room to kneel beside it. `seen`: it happens now, before the eyes.
    public void BlowOff(bool seen)
    {
        if (!sheet) return;
        Vector3 wind = Downwind, fire = camper.fire.transform.position, best = default;
        float least = float.MaxValue, aside = 0;
        foreach (float far in new[] { 7f, 5.5f, 8.5f, 4 })
            foreach (int turn in new[] { 0, 20, -20, 40, -40, 65, -65, 90, -90 })
            {
                var at = Pile.position + Quaternion.Euler(0, turn, 0) * wind * far;
                at.y = Height(at);
                if (at.y < WaterLevel.Still(at) + 0.4f || (at - fire).sqrMagnitude < 3 * 3 || Rain.Cover(at) > 0 || Physics.CheckBox(at + Vector3.up * 0.55f, new Vector3(1.4f, 0.4f, 1.4f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                // Where the least grass stands, and rather straight down the wind.
                float high = Mathf.Abs(turn) * 0.005f + (far < 5 ? 9 : 0); // near by it came down behind the logs, half hidden from the fire
                if (grass) { grass.Under(at, Quaternion.Euler(0, Pile.eulerAngles.y + 70 + turn, 0) * Vector3.right, Patch, wind, tufts); foreach (var tuft in tufts) high += tuft.w; }
                if (high < least) (least, best, aside) = (high, at, turn);
            }
        if (least == float.MaxValue) return;
        (off, back, tellOff) = (true, false, true);
        if (seen) called = 25; // named at once, explained when there is time
        from = new(sheet.position + Vector3.up * 0.4f, sheet.rotation);
        Lay(best, Pile.eulerAngles.y + 70 + aside);
        to = new(sheet.position, sheet.rotation);
        if (seen) { flown = 0; Fly(0); Moved?.Invoke(); } else Press();
        // shortcut: no open ground within 9 m and it stays on the wood; look farther if the camp is ever moved among trees
    }

    /// Lifted by one edge it sails low over the ground, turning over, and settles.
    void Fly(float dt)
    {
        bool above = flown < 0.93f;
        flown = Mathf.Min(1, flown + dt / Flies);
        if (above && flown >= 0.93f) Press();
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
        if (next == Act.Take)
        {
            // Whoever has it in hand need not be told where it went.
            (tellOff, called) = (false, 0);
            Hint.Drop("바람에 장작 덮개가");
            if (grass) grass.Free();
        }
        if (next != Act.Take)
        {
            // Where it will lie is known at once; it stays in the hands until it leaves them.
            if (next == Act.Cover) Lay(); else { off = true; Lay(to.position, transform.eulerAngles.y); }
        }
        // One kneels before the side that is nearest.
        Face(sheet.InverseTransformPoint(transform.position));
        if (next == Act.Cover) Weigh(0);
        bed = new(sheet.position, sheet.rotation);
        var rim = On(goal, 0, 0);
        var way = sheet.rotation * inward;
        stride = Vector3.ProjectOnPlane(rim - way * Kneels - transform.position, Vector3.up);
        kneel = transform.position + stride;
        down = Mathf.Clamp(transform.position.y + Camper.Standing - rim.y - 0.6f, 0.1f, 1.3f);
        stack = new(On(goal, 0, deep / 8), Quaternion.LookRotation(way));
        Bundle();
        // Under the folds the creases go: layers that each followed them cut through one another. Never below the logs' edges.
        bedding = (Vector3[])goal.Clone();
        for (int round = 0; round < 12; round++)
        {
            var was = (Vector3[])bedding.Clone();
            for (int i = 0; i < was.Length; i++)
                if (i % Nx is > 0 and < Nx - 1 && i / Nx is > 0 and < Nz - 1) bedding[i] = (was[i] * 2 + was[i - 1] + was[i + 1] + was[i - Nx] + was[i + Nx]) / 6;
            // Never below the logs' edges; the last rounds round off what that left.
            if (round < 10) for (int i = 0; i < goal.Length; i++) bedding[i].y = Mathf.Max(bedding[i].y, goal[i].y);
        }
        if (next != Act.Take) Draw(goal, Ends);
        else { grip = new Grip(bundle, eye, 0.01f); start = (Vector3[])shown.Clone(); }
        flat = (Vector3[])bedding.Clone();
        walker.Seated = true; // no steps of one's own while bending down
    }

    const float Kneels = 0.35f, Steps = 0.6f; // m before the rim, s until one is there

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
        Carry(dt);
        if (act == Act.Carry)
        {
            // Off from the pile it is not seen that the stones change sides, to lie ready where one comes from.
            var to = Pile.position - transform.position;
            if (to.sqrMagnitude > 9) { Face(Quaternion.Inverse(Quaternion.Euler(0, Pile.eulerAngles.y, 0)) * -to); Weigh(0); }
        }
        if (act == Act.Carry) { sheet.SetPositionAndRotation(bundle.position, bundle.rotation); Hands(Ends); return; }
        // Spreading is folding the other way round.
        bool taking = act == Act.Take;
        float now = Mathf.Clamp(taking ? t : Ends - t, 0, Ends);
        setting = 0;
        if (act == Act.Cover && now < Seizes)
        {
            setting = Seizes - Ends + t;
            now = Mathf.Min(Seizes, Seizes - (setting - Sets) * 1.8f); // it lies; then up again
            Weigh(setting);
        }
        float near = Ease(0.38f, 0.62f, setting), far = Ease(0.1f, Seizes, now) * (1 - Ease(Seizes, 1.22f, now)) * (1 - near), bent = Ease(0, 0.75f, now) * (1 - Ease(2.4f, Ends, now)), sway = 0.2f * (Ease(1.25f, 1.45f, now) - 2 * Ease(1.62f, 1.76f, now) + Ease(1.95f, 2.15f, now));
        if (before < Steps) GetComponent<CharacterController>().Move(stride * ((Mathf.Min(t, Steps) - before) / Steps));
        eye.localPosition = Vector3.up * (Camper.Standing - down * bent);
        // The body bends over the middle of the cloth, also where wood or a stone kept the feet from it; the eyes follow the cloth's own line, or straight below them the view swung to and fro.
        var way = bed.rotation * inward;
        var over = Vector3.ProjectOnPlane(kneel - transform.position, Vector3.up) - stride * (1 - Mathf.Min(t, Steps) / Steps) + way * (Mathf.Lerp(Kneels - 0.09f, Kneels + deep - 0.4f, far) - 0.2f * near + 0.1f * Ease(0, 0.12f, setting) * (1 - Ease(0.12f, 0.4f, setting))) + stack.rotation * Vector3.right * sway;
        eye.position += bent * over;
        var lies = taking ? start : goal;
        var sees = On(lies, 0, Mathf.Lerp(0.42f, deep * 0.95f, far)) - eye.position;
        sees = Vector3.Lerp(sees, way * Mathf.Max(-0.52f * sees.y, Vector3.Dot(sees, way)) + Vector3.up * sees.y, bent);
        var look = Vector3.Slerp(sees.normalized, stack.rotation * new Vector3(0, -0.51f, 0.86f), Ease(2.45f, Ends, now));
        walker.Toward(look, 1 - Mathf.Exp(-9 * dt));
        Carry(0); // the eyes have moved
        if (before < Seizes && t >= Seizes) { Shade(off); Moved?.Invoke(); if (act == Act.Drop) Press(); }
        if (taking ? t < Ends : now > 0) { Draw(lies, now); Hands(now); return; }
        Straighten();
        if (taking) { Draw(lies, Ends); act = Act.Carry; return; }
        goal.CopyTo(shown, 0);
        Show();
        bool covers = act == Act.Cover;
        act = Act.None;
        if (!covers) return;
        Shade(false);
        Hint.Say(Wet > 0.3f ? "장작을 덮었다. 젖은 장작은 낮 동안 마른다" : "장작을 덮었다. 비가 와도 마른 채로 있다");
    }

    void Carry(float dt) => grip.Hold(dt, new Vector3(0, -0.3f, 0.44f), Quaternion.identity, 0.7f);

    // The folds, as one does them alone (films of it, 2026-12-31): the hand takes an edge and brings it back low over the cloth, which rolls after it and comes to lie on what is there.
    // First the far side to the near one with both hands, then the right third, the left one over it, and once more towards the body. Only the rolling part is ever above the rest: no leaf goes through another.
    static float First(float now) => Ease(Seizes, 1.28f, now);
    static float Right(float now) => Ease(1.45f, 1.76f, now);
    static float Left(float now) => Ease(1.74f, 2.04f, now);
    static float Last(float now) => Ease(2.18f, 2.42f, now);
    static float Lift(float now) => Ease(2.42f, 2.7f, now); // to the body while one still kneels, and up with it

    Vector3[] folded; // the net in the hands, in the space of the bundle

    /// The cloth's point `a` to the right of the middle and `b` from the near side: where it lies in the plane of the cloth, z how high over it.
    Vector3 Folded(float a, float b, float now)
    {
        float p1 = First(now), p2 = Right(now), p3 = Left(now), p4 = Last(now), a0 = a, h = Leaf / 2;
        // What is farther from the hand comes a little later, and no two edges end quite on each other.
        Roll(ref b, ref h, deep, 0.012f + 0.02f * a0, p1, Leaf, Leaf, 0.3f * Mathf.Max(0, Mathf.Abs(a0) - 0.3f) * Mathf.Abs(a0));
        float b1 = b;
        Roll(ref a, ref h, broad / 2, 0.01f - broad / 6 + 0.03f * b1, p2, 2 * Leaf, 2 * Leaf, 0.25f * Mathf.Abs(b1 - 0.25f));
        Roll(ref a, ref h, -broad / 2, broad / 6 - 0.014f + 0.02f * b1, p3, 2 * Leaf, 4 * Leaf + 2 * Loop(p2), 0.25f * Mathf.Abs(b1 - 0.25f));
        Roll(ref b, ref h, deep / 2, -0.03f, p4, 6 * Leaf, 6 * Leaf, 0.5f * a * a);
        return new Vector3(a, b, h);
    }

    /// Half the height of the loop that runs behind the hand: gone when the edge is laid down.
    static float Loop(float p) => p <= 0 ? 0 : 0.045f * (1 - p * p * p);

    /// The side `from` of what lies along `x`, `thick` high, goes over to `to`, onto what is `under` high there.
    static void Roll(ref float x, ref float h, float from, float to, float p, float thick, float under, float late)
    {
        if (p <= 0) return;
        float side = Mathf.Sign(from - to), centre = (under + thick) / 2 + Loop(p), round = centre - thick / 2;
        float turn = Mathf.Lerp(from, (from + to - side * Mathf.PI * round) / 2, p) * side + late * 4 * p * (1 - p), over = x * side - turn;
        if (over <= 0) return;
        float angle = over / round, radius = centre - h;
        (x, h) = angle < Mathf.PI ? (side * (turn + radius * Mathf.Sin(angle)), centre - radius * Mathf.Cos(angle)) : (side * (turn - (over - Mathf.PI * round)), centre + radius);
    }

    /// That place of the cloth as it `lies`, in the world; what goes beyond its rim goes on level.
    Vector3 On(Vector3[] lies, float a, float b, float high = 0)
    {
        var p = inward * (b - deep / 2) + new Vector3(inward.z, 0, -inward.x) * a;
        float u = (p.x / Wide + 0.5f) * (Nx - 1), v = (p.z / Deep + 0.5f) * (Nz - 1), cu = Mathf.Clamp(u, 0, Nx - 1.001f), cv = Mathf.Clamp(v, 0, Nz - 1.001f);
        int i = (int)cv * Nx + (int)cu;
        var at = Vector3.Lerp(Vector3.Lerp(lies[i], lies[i + 1], cu % 1), Vector3.Lerp(lies[i + Nx], lies[i + Nx + 1], cu % 1), cv % 1);
        return sheet.TransformPoint(at + new Vector3((u - cu) * Wide / (Nx - 1), high, (v - cv) * Deep / (Nz - 1)));
    }

    /// The place of a point of the net seen from the near side.
    (float a, float b) Seen(int i)
    {
        var p = new Vector3(((float)(i % Nx) / (Nx - 1) - 0.5f) * Wide, 0, ((float)(i / Nx) / (Nz - 1) - 0.5f) * Deep);
        return (Vector3.Dot(p, new Vector3(inward.z, 0, -inward.x)), Vector3.Dot(p, inward) + deep / 2);
    }

    /// How it hangs over the hands: soft, down past them on every side, more in front. As large whichever side it was folded from.
    void Bundle()
    {
        folded = new Vector3[Nx * Nz];
        for (int i = 0; i < folded.Length; i++)
        {
            var (a, b) = Seen(i);
            var p = Folded(a, b, Ends);
            (p.x, p.y) = (p.x * 0.43f / (broad / 3), (p.y - deep / 8) * 0.32f / (deep / 4));
            folded[i] = new Vector3(p.x, p.z - 0.8f * p.x * p.x - (p.y < 0 ? 2 : 0.9f) * p.y * p.y + 0.004f * Mathf.Sin(p.x * 27) * Mathf.Cos(p.y * 23), p.y);
        }
    }

    /// The cloth at that moment of being folded from how it `lies`.
    void Draw(Vector3[] lies, float now)
    {
        float up = Lift(now);
        if (now >= Ends)
        {
            sheet.SetPositionAndRotation(bundle.position, bundle.rotation);
            folded.CopyTo(shown, 0);
            Show();
            return;
        }
        // Where it lies is told from the sheet: that stays there until the cloth is up.
        sheet.SetPositionAndRotation(bed.position, bed.rotation);
        bundle.SetPositionAndRotation(Vector3.Lerp(stack.position, bundle.position, up), Quaternion.Slerp(stack.rotation, bundle.rotation, up));
        var back = Quaternion.Inverse(stack.rotation);
        float even = Ease(Seizes, Seizes + 0.2f, now);
        for (int i = 0; i < flat.Length; i++) flat[i] = Vector3.Lerp(lies[i], bedding[i] + Vector3.up * (off ? 0.008f : 0.035f), even);
        for (int i = 0; i < shown.Length; i++)
        {
            var (a, b) = Seen(i);
            var p = Folded(a, b, now);
            var at = On(flat, p.x, p.y, p.z);
            if (up > 0) at = bundle.TransformPoint(Vector3.Lerp(back * (at - stack.position), folded[i], up));
            shown[i] = sheet.InverseTransformPoint(at);
        }
        Show();
    }

    /// Each hand on the edge it moves, at last palm up under the bundle.
    float setting; // s: since the cloth lies over the wood and the hands see to its stones

    void Hands(float now)
    {
        float under = Ease(2.45f, 2.68f, now);
        for (int i = 0; i < 2; i++)
        {
            int side = 2 * i - 1;
            float from = i == 1 ? 1.45f : 1.74f, till = i == 1 ? 1.76f : 2.04f;
            Vector3 At(float a, float b) { var p = Folded(a, b, now); return On(flat, p.x, p.y, p.z + 0.02f); }
            Vector3 at = default;
            float hop = 0;
            if (under < 1)
            {
                float second = Ease(from - 0.2f, from, now), third = Ease(till, till + 0.14f, now);
                at = third > 0 ? Vector3.Lerp(At(side * broad / 2, 0.25f), At(side * 0.14f, deep / 2), third) : Vector3.Lerp(At(side * 0.4f, deep), At(side * broad / 2, 0.25f), second);
                hop = Mathf.Sin(Mathf.PI * (third > 0 ? third : second));
            }
            if (setting > 0 && stones.Length > 3)
            {
                Vector3 Top(int n) => stones[n].position + Vector3.up * (stones[n].GetComponent<MeshFilter>().sharedMesh.bounds.max.y + 0.01f);
                float first = Ease(0, 0.13f, setting), then = Ease(0.42f, 0.68f, setting);
                at = Vector3.Lerp(Vector3.Lerp(at, Top(2 + i), first), Top(i), then);
                hop = Mathf.Sin(Mathf.PI * (then > 0 ? then : first));
            }
            // To the cloth from before the chest and back there, never farther than the arm goes: the body takes them the rest of the way.
            var body = global::Hands.Shoulder(eye, side);
            at = Vector3.Lerp(body + stack.rotation * new Vector3(-0.05f * side, -0.25f, 0.3f), at, Ease(0.15f, 0.75f, now));
            at = body + Vector3.ClampMagnitude(at - body, global::Hands.Grasp - 0.02f);
            // The hand goes on along the forearm: square to the cloth, the wrist was broken inwards.
            var level = Quaternion.Euler(0, stack.rotation.eulerAngles.y, 0);
            var arm = Quaternion.Inverse(level) * (at - HandShape.Middle(body, at, HandShape.UpperArm, HandShape.Forearm, level * HandShape.Pole(Quaternion.Inverse(level) * (at - body), side)));
            var turn = level * Quaternion.Euler(40, Mathf.Clamp(Mathf.Atan2(arm.x, arm.z) * Mathf.Rad2Deg, -55, 55), 0);
            rims[i].SetPositionAndRotation(Vector3.Lerp(at + Vector3.up * (0.05f * hop), bundle.TransformPoint(0.18f * side, -0.006f, 0), under), Quaternion.Slerp(turn, bundle.rotation, under));
            (pinch[i].Closed, pinch[i].Regrip) = (Mathf.InverseLerp(0.1f, Seizes, now) * (1 - 0.35f * hop), (palm[i], under));
            if (now > 0.1f) camper.Held[i] = under >= 1 ? palm[i] : pinch[i];
        }
    }
}
