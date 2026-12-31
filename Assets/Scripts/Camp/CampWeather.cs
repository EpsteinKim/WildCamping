using System;
using UnityEngine;
using UnityEngine.Rendering;

/// What wind and rain do to the camp (Showers): the old tarpaulin over the woodpile blows off ahead of a spell and is fetched and laid back; wood left open gets wet; an open pot catches rain.
/// Nothing is lost: the sheet lies some steps off until it is fetched, and wet wood dries by day or on the fire.
public class CampWeather : Chore
{
    const float Wide = 1.5f, Deep = 1.15f, Thick = 0.012f, Stoops = 1.1f, Flies = 3.2f;
    const int Nx = 31, Nz = 24;

    [Serializable] struct State { public double hours; public float wet; public bool off; public Vector3 at; public float yaw; }
    enum Act { None, Take, Carry, Cover, Drop }

    Act act;
    float t, called, yaw, flown = 1, turned;
    double last;
    bool off, tellOff, tellPot;
    int laidOver = -1; // logs that lay under it when it was draped
    Pose from, to;
    Transform sheet, bundle;
    Mesh mesh;
    Grip grip;
    HandHold[] hold;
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
        (pot, angler) = (FindAnyObjectByType<Pot>(), GetComponent<Angler>());
        if (sheet || !Pile || !StuffBox.Camp().TryGetValue("tarp", out var canvas)) return;
        casters = Array.FindAll(Pile.GetComponentsInChildren<Renderer>(true), r => r.shadowCastingMode == ShadowCastingMode.On);
        sheet = new GameObject("Tarpaulin over the wood", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        sheet.GetComponent<MeshFilter>().sharedMesh = mesh = new Mesh { name = "Tarpaulin" };
        (sheet.GetComponent<MeshRenderer>().sharedMaterial, sheet.GetComponent<MeshRenderer>().shadowCastingMode) = (canvas, ShadowCastingMode.Off); // the low fire's light runs along its top, which came into its own shadow in patches (as ClothShade)
        if (GetComponent<Pouch>() is { folded: { } cloth })
        {
            bundle = new GameObject("Tarpaulin folded").transform;
            var lies = Instantiate(cloth.gameObject, bundle).transform;
            lies.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(90, 0, 0)); // the cloth's own up is z
            lies.localScale *= 2.1f;
            lies.gameObject.SetActive(true);
            foreach (var r in bundle.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, _ => canvas);
            foreach (var c in bundle.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            bundle.gameObject.SetActive(false);
            hold = new[] { new HandHold(bundle, new Vector3(-0.09f, -0.012f, 0), new Vector3(0.45f, 0, 1), true), new HandHold(bundle, new Vector3(0.09f, -0.012f, 0), new Vector3(-0.45f, 0, 1), true) };
        }
        Lay();
    }

    void Start() => Save.Part("camp weather", () => new State { hours = last, wet = Wet, off = off || Busy, at = Busy ? Beside() : sheet ? sheet.position : default, yaw = Busy ? transform.eulerAngles.y : yaw }, s =>
    {
        if (act is not (Act.None or Act.Carry)) Straighten();
        if (bundle) bundle.gameObject.SetActive(false);
        (act, flown, last, Wet) = (Act.None, 1, s.hours, float.IsFinite(s.wet) ? Mathf.Clamp01(s.wet) : 0);
        off = tellOff = s.off && float.IsFinite(s.at.x + s.at.y + s.at.z + s.yaw) && camper.Within(s.at);
        if (off) Lay(s.at, s.yaw); else Lay();
    }, _ => default); // on another land it lies over the wood

    Vector3 Beside() => transform.position + Vector3.up * (Height(transform.position) - transform.position.y);

    void Update()
    {
        if (Time.timeScale == 0 || !sheet) return;
        Pass(Save.Clock());
        if (!off && !Busy && Logs() != laidOver) Lay();
        if (flown < 1) Fly(Time.deltaTime);
        var way = Pile.position - transform.position;
        if (way.sqrMagnitude > 25 * 25) return;
        if ((called -= Time.deltaTime) > 0 && off) Glow.Note("장작 덮개", sheet.position + Vector3.up * 0.1f, 0.7f, 0.5f, 0, Mathf.Clamp01(called));
        if (!Hint.Clear || Busy || angler && angler.Engaged) return;
        if (tellOff && off)
        {
            tellOff = false;
            called = 25;
            Hint.Explain("바람에 장작 덮개가 날아갔습니다. 다가가 E로 집고, 장작더미를 보며 E로 덮으면 비에 장작이 젖지 않습니다");
        }
        else if (tellPot && pot && pot.Sim.water > 0.15f)
        {
            tellPot = false;
            Hint.Explain("냄비에 빗물이 고였습니다. E로 들어 모닥불에 걸면 물을 뜨러 가지 않고도 끓일 수 있습니다");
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
    public void Lay() { off = false; Lay(Pile.position, Pile.eulerAngles.y); laidOver = Logs(); Shade(false); }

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
        var at = new Vector3[Nx * Nz];
        var uv = new Vector2[Nx * Nz];
        for (int i = 0; i < at.Length; i++)
        {
            at[i] = new Vector3((i % Nx) * dx - Wide / 2, 0, (i / Nx) * dz - Deep / 2);
            uv[i] = new Vector2(0.06f + 0.4f * (i % Nx) / (Nx - 1), 0.1f + 0.52f * (i / Nx) / (Nz - 1)); // as the trader's (Tools/make_trader.py)
        }
        float foot = sheet.position.y;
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
        }
        else mesh.vertices = at;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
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
                (off, tellOff) = (true, true);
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

    void Go(Act next) { (act, t, turned) = (next, 0, 0); walker.Seated = true; }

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
        if (act != Act.Carry)
        {
            float down = Ease(0, Stoops / 2, t) * (1 - Ease(Stoops / 2, Stoops, t));
            eye.localPosition = Vector3.up * Camper.Standing + new Vector3(0, -0.75f, 0.3f) * down;
            walker.Pitch += 12 * (down - turned) * Settings.HeadMovement;
            turned = down;
            if (before < Stoops / 2 && t >= Stoops / 2)
            {
                bool taken = act == Act.Take;
                if (taken)
                {
                    sheet.gameObject.SetActive(false);
                    if (bundle)
                    {
                        bundle.gameObject.SetActive(true);
                        bundle.SetPositionAndRotation(sheet.position + Vector3.up * 0.1f, sheet.rotation);
                        Bounce.On(bundle);
                        grip = new Grip(bundle, eye, 0.55f);
                    }
                }
                else
                {
                    if (bundle) bundle.gameObject.SetActive(false);
                    if (act == Act.Cover) Lay(); else { off = true; Lay(to.position, transform.eulerAngles.y); }
                }
                Moved?.Invoke();
            }
            if (t >= Stoops)
            {
                Straighten();
                if (act == Act.Cover) Hint.Say(Wet > 0.3f ? "장작을 덮었다. 젖은 장작은 낮 동안 마른다" : "장작을 덮었다. 비가 와도 마른 채로 있다");
                act = act == Act.Take ? Act.Carry : Act.None;
            }
        }
        if (!bundle || !bundle.gameObject.activeSelf) return;
        grip.Hold(dt, new Vector3(0, -0.3f, 0.44f), Quaternion.identity, 0.7f);
        (camper.Held[0], camper.Held[1]) = (hold[0], hold[1]);
    }
}
