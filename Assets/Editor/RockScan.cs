using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Holes in the solid world, found by rays instead of eyes: from everywhere one can stand near a rock, does a ray meet the back of a face that is not drawn, does the body pass through what is seen,
/// does a stone hang over the ground? Logs/rocks/NN/list.txt, worst first by the distance from the camp, and pictures from the eye that saw it.
/// Tools/unity.sh RockScan.Run "ROCKS SCANNED"; RockScan.Build builds the world first.
public static class RockScan
{
    const int Seen = 30; // a layer of its own for colliders made from what is drawn
    const float Step = 2.5f, Close = 7;

    class Find { public string kind, name; public Vector3 at, eye; public int rays; public HashSet<Vector2Int> from = new(); public float worst; }

    static Terrain ground;
    static Vector2 Flat(Vector3 p) => new(p.x, p.z);
    static float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;

    static bool eyesOnly;
    /// Only what ClearEye is for: kneeling at the bank and the rower's head. "EYES CLEAR" when no eye ends in what is drawn.
    public static void Eyes() { eyesOnly = true; Run(); }

    public static void Build() { WorldBuilder.Build(); Run(); }

    static bool OneSided(Material m) => m && !(m.HasProperty("_DoubleSidedEnable") && m.GetFloat("_DoubleSidedEnable") > 0) && !(m.HasProperty("_CullMode") && m.GetFloat("_CullMode") == 0) && m.renderQueue < 2900;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var player = GameObject.Find("Player");
        var camp = player.transform.position;
        int n = 1; string folder;
        while (Directory.Exists(folder = $"Logs/rocks/{n:00}")) n++;
        Directory.CreateDirectory(folder);

        // The terrain's own stones and dead wood, which the game sets up round the walker.
        var trees = Object.FindAnyObjectByType<Trees>();
        var data = ground.terrainData;
        var strewn = new GameObject("Strewn").transform;
        int laid = 0;
        foreach (var t in data.treeInstances)
        {
            if (t.prototypeIndex < 3) continue;
            var stand = Trees.Stand(data, ground.transform.position, t);
            var go = Object.Instantiate(trees.looks[t.prototypeIndex], stand.position, stand.rotation, strewn);
            go.transform.localScale = new Vector3(t.widthScale, t.heightScale, t.widthScale);
            laid++;
        }
        Object.DestroyImmediate(player.GetComponent<CharacterController>());

        // What is drawn close by, as colliders of its own: the finest level of each thing.
        var hidden = new HashSet<Renderer>();
        foreach (var g in Object.FindObjectsByType<LODGroup>()) { var l = g.GetLODs(); for (int i = 1; i < l.Length; i++) foreach (var r in l[i].renderers) if (r && !l[0].renderers.Contains(r)) hidden.Add(r); }
        var things = new List<(MeshRenderer look, MeshCollider solid)>();
        var names = new Dictionary<string, int>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            if (hidden.Contains(r) || !r.enabled || r.transform.IsChildOf(player.transform) || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || !f.sharedMesh.isReadable && f.sharedMesh.vertexCount == 0) continue;
            if (!r.sharedMaterials.Any(OneSided) || r.sharedMaterials.Any(m => m && !OneSided(m)) || r.bounds.size.magnitude < 0.35f || f.sharedMesh.GetTopology(0) != MeshTopology.Triangles) continue;
            var copy = new GameObject(Name(r)) { layer = Seen };
            copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            copy.transform.localScale = r.transform.lossyScale;
            var c = copy.AddComponent<MeshCollider>();
            c.cookingOptions = MeshColliderCookingOptions.UseFastMidphase;
            c.sharedMesh = f.sharedMesh;
            things.Add((r, c));
            names[Name(r)] = names.GetValueOrDefault(Name(r)) + 1;
        }
        Physics.SyncTransforms();
        Debug.Log($"ROCKS {laid} strewn, {things.Count} things: " + string.Join(", ", names.OrderByDescending(k => k.Value).Take(120).Select(k => $"{k.Key} {k.Value}")));

        var finds = new Dictionary<(string, string, Vector3Int), Find>();
        void Note(string kind, string name, Vector3 at, Vector3 eye, float size)
        {
            var key = (kind, name, Vector3Int.RoundToInt(at / 3));
            if (!finds.TryGetValue(key, out var f)) finds[key] = f = new Find { kind = kind, name = name, at = at, eye = eye };
            f.rays++; f.from.Add(new Vector2Int(Mathf.RoundToInt(eye.x), Mathf.RoundToInt(eye.z)));
            if (size > f.worst) (f.worst, f.at, f.eye) = (size, at, eye);
        }

        File.WriteAllLines(folder + "/things.txt", things.Where(t => (t.look.bounds.center - camp).magnitude < 400).OrderBy(t => (t.look.bounds.center - camp).magnitude)
            .Select(t => $"{(t.look.bounds.center - camp).magnitude:0}\t{Name(t.look)}\t{t.look.bounds.center:F2}\t{t.look.bounds.size:F2}\tground {Ground(t.look.bounds.center):0.00}"));

        // Where one can stand: on the topmost firm thing, near something that is drawn.
        var cells = new HashSet<Vector2Int>();
        foreach (var (look, _) in things)
        {
            var b = look.bounds;
            if (b.size.magnitude > 200) continue;
            float far = (new Vector2(b.center.x, b.center.z) - new Vector2(camp.x, camp.z)).magnitude;
            if (b.size.magnitude < 0.8f && far > 60) continue;
            // Strewn stones are the same thirteen over and over: all of them near the camp, one in six elsewhere.
            if (look.transform.IsChildOf(strewn) && far > 350 && (Mathf.RoundToInt(b.center.x * 7) & 7) > 0) continue;
            for (float x = b.min.x - Close; x <= b.max.x + Close; x += Step) for (float z = b.min.z - Close; z <= b.max.z + Close; z += Step) cells.Add(new Vector2Int(Mathf.RoundToInt(x / Step), Mathf.RoundToInt(z / Step)));
        }
        const int Body = ~(1 << Seen);
        var eyes = new List<(Vector3 feet, Vector3 eye)>();
        var floors = new Dictionary<Vector2Int, List<Vector3>>();
        var under = new HashSet<Vector3>();
        float edge = Landscape.Size / 2 - 30;
        foreach (var cell in cells)
        {
            var p = new Vector3(cell.x * Step, 1500, cell.y * Step);
            if (Mathf.Abs(p.x) > edge || Mathf.Abs(p.z) > edge) continue;
            // Every floor there is, not only the top one: under an overhang one walks too.
            for (int i = 0; i < 4 && Physics.Raycast(p, Vector3.down, out var hit, 2000, Body, QueryTriggerInteraction.Ignore); i++)
            {
                p.y = hit.point.y - 0.05f;
                var feet = hit.point;
                float still = WaterLevel.Still(feet);
                if (hit.normal.y > 0.64f && !(feet.y < still - 0.9f) && !Physics.CheckCapsule(feet + Vector3.up * 0.62f, feet + Vector3.up * 1.35f, 0.42f, Body, QueryTriggerInteraction.Ignore))
                { if (!floors.TryGetValue(cell, out var here)) floors[cell] = here = new(); here.Add(feet); if (i > 0) under.Add(feet); eyes.Add((feet, feet + Vector3.up * 1.65f)); eyes.Add((feet, feet + Vector3.up * 0.8f)); }
                // From the boat.
                else if (i == 0 && feet.y < -0.9f && still == 0) eyes.Add((new Vector3(p.x, 99, p.z), new Vector3(p.x, 1.1f, p.z)));
                if (hit.collider is TerrainCollider) break;
            }
        }
        // Under a roof only what can be walked to from the open counts: behind a sheet of rock there is a floor too, but no way in.
        Physics.queriesHitBackfaces = true;
        var ways_ = new Dictionary<Vector3, (Vector3 from, Vector3 to)>();
        var behind = new Dictionary<(Vector3 from, Vector3 to), int>();
        var known = new Queue<(Vector2Int, Vector3)>(floors.SelectMany(f => f.Value.Where(v => !under.Contains(v)).Select(v => (f.Key, v))));
        while (known.Count > 0)
        {
            var (cell, a) = known.Dequeue();
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
                if (floors.TryGetValue(cell + new Vector2Int(x, z), out var next))
                    foreach (var b in next)
                        if (under.Contains(b) && Mathf.Abs(b.y - a.y) < 2.2f && !Physics.SphereCast(a + Vector3.up * 1.1f, 0.3f, b - a, out _, (b - a).magnitude, Body, QueryTriggerInteraction.Ignore)
                            && !Physics.SphereCast(b + Vector3.up * 1.1f, 0.3f, a - b, out _, (b - a).magnitude, Body, QueryTriggerInteraction.Ignore)) {
                            under.Remove(b); known.Enqueue((cell + new Vector2Int(x, z), b));
                            var way = ways_[b] = ways_.TryGetValue(a, out var w) ? w : (from: a, to: b);
                            behind[way] = behind.GetValueOrDefault(way) + 1;
                        }
        }
        foreach (var (way, many) in behind.OrderByDescending(b => b.Value).Take(25)) Debug.Log($"ROCKS a way in under a roof from {way.from:F2} to {way.to:F2}, {many} places, at the fall {Brook.Local(Flat(way.from)):F1} to {Brook.Local(Flat(way.to)):F1}");
        eyes.RemoveAll(e => under.Contains(e.feet));

        // A closed stone's inside has a floor as well, and nobody stands there: the first thing overhead is then a back.
        int all_ = eyes.Count;
        Physics.queriesHitBackfaces = true;
        eyes.RemoveAll(e => e.eye.y < WaterLevel.Still(e.eye) + 0.12f || new[] { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back }.Count(w => Physics.Raycast(e.eye, w, out var h, 30, Body, QueryTriggerInteraction.Ignore) && Vector3.Dot(h.normal, w) > 0) >= 3);
        Physics.queriesHitBackfaces = false;
        Debug.Log($"ROCKS {eyes.Count} eyes of {all_} in {cells.Count} cells");

        // On the walls the eyes hang half a metre off the rock, wherever there are holds: a place on every couple of square metres.
        int hung = 0;
        foreach (var (look, solid) in things.Where(t => t.look.bounds.size.magnitude is > 8 and < 200 && !Name(t.look).Contains("rock_") && !Name(t.look).Contains("fir") && !Name(t.look).Contains("bed")))
        {
            var mesh = solid.sharedMesh; var points = mesh.vertices; var normals = mesh.normals; var full = new HashSet<Vector3Int>(); int own = 0;
            for (int i = 0; i < points.Length; i++)
            {
                var way = look.transform.TransformDirection(normals[i]).normalized;
                var at = look.transform.TransformPoint(points[i]) + way * 0.5f;
                if (Mathf.Abs(way.y) > 0.7f || Ground(at) > at.y - 0.3f || !full.Add(Vector3Int.RoundToInt(at / 1.5f)) || Physics.CheckSphere(at, 0.3f, 1 << Seen | 1)) continue;
                eyes.Add((new Vector3(at.x, 99, at.z), at)); own++;
            }
            hung += own;
            Debug.Log($"ROCKS WALL {Name(look)} {look.bounds.center:F0} {own} eyes");
        }
        Debug.Log($"ROCKS {hung} eyes on walls");

        // --- what the eye meets
        var ways = new List<Vector3>();
        for (float up = -75; up <= 35; up += 5) for (float a = 0; a < 360; a += 5) ways.Add(Quaternion.Euler(-up, a, 0) * Vector3.forward);
        int batch = 200_000 / ways.Count;
        long shot = 0;
        var asks = new QueryParameters(1 << Seen | 1, false, QueryTriggerInteraction.Ignore, true);
        for (int from = eyesOnly ? eyes.Count : 0; from < eyes.Count; from += batch)
        {
            int many = Mathf.Min(batch, eyes.Count - from);
            using var rays = new NativeArray<RaycastCommand>(many * ways.Count, Allocator.TempJob);
            using var hits = new NativeArray<RaycastHit>(many * ways.Count, Allocator.TempJob);
            var w = rays;
            for (int i = 0; i < many; i++) for (int k = 0; k < ways.Count; k++) w[i * ways.Count + k] = new RaycastCommand(eyes[from + i].eye, ways[k], asks, 45);
            RaycastCommand.ScheduleBatch(rays, hits, 256).Complete();
            shot += rays.Length;
            for (int i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                var way = ways[i % ways.Count];
                if (!hit.collider || Vector3.Dot(hit.normal, way) <= 0.02f || hit.collider.gameObject.layer != Seen) continue;
                // What shows through: something drawn close behind is no hole.
                var eye = eyes[from + i / ways.Count].eye;
                float past = 60; var at = hit.point + way * 0.004f;
                for (int j = 0; j < 6 && Physics.Raycast(at, way, out var next, 60, 1 << Seen | 1, QueryTriggerInteraction.Ignore); j++)
                {
                    if (next.collider.gameObject.layer == Seen || next.collider is TerrainCollider) { past = (next.point - hit.point).magnitude; break; }
                    at = next.point + way * 0.004f;
                }
                if (past < 0.12f) continue;
                Note("hole", hit.collider.name, hit.point, eye, 1 / Mathf.Max(0.3f, hit.distance));
            }
        }
        Debug.Log($"ROCKS {shot} rays");

        // --- where the body goes and the eye follows
        foreach (var (feet, eye) in eyes)
        {
            if (eyesOnly) break;
            if (feet.y == 99 || eye.y - feet.y < 1) continue;
            if (Physics.CheckSphere(eye, 0.15f, 1 << Seen)) { var c = Physics.OverlapSphere(eye, 0.15f, 1 << Seen)[0]; Note("eye in it", c.name, eye, eye, 1); }
            for (int a = 0; a < 16; a++)
            {
                var way = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward;
                float far = Physics.CapsuleCast(feet + Vector3.up * 0.9f, feet + Vector3.up * 1.3f, 0.4f, way, out var stop, Step, Body, QueryTriggerInteraction.Ignore) ? stop.distance : Step;
                // Along the way the middle of the body meets something drawn that is not solid.
                if (Physics.SphereCast(eye, 0.12f, way, out var met, far, 1 << Seen)) Note("walked through", met.collider.name, met.point, eye, far - met.distance);
                else if (Physics.SphereCast(feet + Vector3.up * 0.75f, 0.12f, way, out met, far, 1 << Seen)) Note("walked through low", met.collider.name, met.point, eye, far - met.distance);
                // Something firm that is not seen.
                else if (far < Step - 0.6f && stop.collider is not TerrainCollider && !Physics.CheckSphere(stop.point, 0.35f, 1 << Seen) && stop.collider.GetComponentInParent<LODGroup>() == null) Note("firm and unseen", stop.collider.name, stop.point, eye, 1);
            }
        }

        // --- the eye as the game draws it (ClearEye)
        float reach = ClearEye.Reach(Camera.main);
        const int Firm = Body & ~(1 << Bather.Water);
        Vector3 Drawn(Vector3 at, Vector3 off, float dt) => ClearEye.Off(at, off, reach, dt, Firm, player.transform);
        bool In(Vector3 at) => Physics.CheckSphere(at, 0.12f, 1 << Seen);
        int stood = 0, pushed = 0; float most = 0;
        foreach (var (feet, eye) in eyes)
        {
            if (feet.y == 99 || eye.y - feet.y < 1) continue;
            stood++;
            float d = Drawn(eye, Vector3.zero, 0).magnitude;
            if (d > 0) { pushed++; most = Mathf.Max(most, d); }
        }
        Debug.Log($"ROCKS EYES standing: {pushed} of {stood} drawn back, {most:0.00} m at most");
        float Moved(Vector3 at) => Drawn(at, Vector3.zero, 0).magnitude;
        foreach (var spot in Object.FindObjectsByType<CampSpot>())
            if (spot.kind == CampSpot.Kind.Seat) Debug.Log($"ROCKS EYES seated on {spot.name}: {Moved(spot.transform.TransformPoint(spot.top) + Vector3.up * 0.74f):0.00} m");
        var bed = player.GetComponent<Sleeper>();
        Debug.Log($"ROCKS EYES lying down: {Moved(bed.bag.TransformPoint(bed.pillow)):0.00} m");

        // --- the eye pushed straight through stones from eight sides at a walk
        bool Within(Vector3 p)
        {
            Physics.queriesHitBackfaces = true;
            int backs = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }.Count(w => Physics.Raycast(p, w, out var h, 30, Firm, QueryTriggerInteraction.Ignore) && h.collider is not TerrainCollider && Vector3.Dot(h.normal, w) > 0);
            Physics.queriesHitBackfaces = false;
            return backs >= 5;
        }
        int through = 0, entered = 0, lost = 0, cuts = 0;
        foreach (var (look, _) in things.Where(t => Name(t.look).Contains("rock_") && t.look.bounds.size.magnitude is > 1.5f and < 15).OrderBy(t => (t.look.bounds.center - camp).sqrMagnitude).Take(300))
            for (int a = 0; a < 8; a++)
            {
                var b = look.bounds;
                var way = Quaternion.Euler(0, a * 45, 0) * Vector3.forward;
                var at = b.center + Vector3.up * (b.extents.y * 0.3f) - way * (b.extents.magnitude + 0.5f);
                if (Within(at)) continue;
                through++;
                bool inside = false, sees = false; var off = Vector3.zero;
                for (float far = b.extents.magnitude * 2 + 1; far > 0; far -= 1.4f / 60)
                {
                    at += way * (1.4f / 60);
                    var next = Drawn(at, off, 1 / 60f);
                    if ((next - off).magnitude > 0.1f) cuts++;
                    off = next;
                    inside |= Within(at);
                    if (!sees && Within(at + off)) { sees = true; Note("seen from inside", Name(look), at + off, at, off.magnitude); }
                }
                if (inside) entered++;
                if (sees) lost++;
            }
        Debug.Log($"ROCKS EYES pushed through stones {through} times: inside one {entered} times bare and {lost} drawn, {cuts} cuts");

        // --- kneeling to give a fish back (Angler.Bank and Knees), the eyes go forward and down, stay, and come up again
        int knelt = 0, close = 0, bare = 0, bareWood = 0, wood = 0, stone = 0; float farthest = 0, leap = 0;
        foreach (var (feet, eye) in eyes)
        {
            if (feet.y == 99 || eye.y - feet.y < 1) continue;
            for (int a = 0; a < 16; a++)
            {
                var way = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward;
                float level = WaterLevel.Still(feet + way), far = 0.6f;
                if (feet.y - level > 0.45f) continue;
                while (far < 1.55f && level - Ground(feet + way * far) < 0.15f) far += 0.1f;
                if (far >= 1.55f) continue;
                knelt++;
                var knees = feet + way * Mathf.Clamp(far - 0.36f, 0.2f, 1.1f) + Vector3.up * Mathf.Max(0.5f, level + 0.43f - feet.y);
                if (!Physics.CheckCapsule(eye, knees, 0.3f, 1 << Seen)) continue;
                close++;
                var off = Vector3.zero; bool raw = false, drawn = false; var worst = eye;
                for (int i = 0; i < 230; i++)
                {
                    float t = i / 60f;
                    var at = Vector3.Lerp(eye, knees, t < 2.4f ? Mathf.SmoothStep(0, 1, t / 1.4f) : Mathf.SmoothStep(1, 0, (t - 2.4f) / 1.3f));
                    var next = Drawn(at, off, 1 / 60f);
                    leap = Mathf.Max(leap, (next - off).magnitude);
                    off = next;
                    farthest = Mathf.Max(farthest, off.magnitude);
                    raw |= In(at);
                    if (!drawn && In(at + off)) (drawn, worst) = (true, at + off);
                }
                string into = raw || drawn ? Physics.OverlapSphere(drawn ? worst : knees, drawn ? 0.12f : 0.6f, 1 << Seen).Select(c => c.name).FirstOrDefault() ?? "" : "";
                bool tree = into.Contains("fir");
                if (raw) { if (tree) bareWood++; else bare++; }
                if (drawn) { if (tree) wood++; else stone++; Note("knelt into", into, worst, eye, 1); }
            }
        }
        Debug.Log($"ROCKS EYES knelt {knelt} times, {close} near something: in a stone {bare} times bare and {stone} drawn, in wood {bareWood} and {wood}; {farthest:0.00} m back at most, {leap:0.000} m in one frame");
        Debug.Log($"ROCKS knelt {knelt} times");

        // --- the rower's head where the hull still goes: Boat.Stones asks for a box round the water, a stone that leans out is over it
        var boat = Object.FindAnyObjectByType<Boat>();
        bool Hull(Collider c, Vector3 at, Quaternion turn, out Vector3 way, out float deep) => Physics.ComputePenetration(boat.hull, at, turn, c, c.transform.position, c.transform.rotation, out way, out deep) && deep >= 0.001f;
        foreach (var (name, pose) in new[] { ("home", boat.home), ("isle", boat.isle) })
            foreach (var c in Physics.OverlapBox(pose.position + Vector3.up * 0.47f, new Vector3(0.72f, 0.65f, 2), pose.rotation, Body, QueryTriggerInteraction.Ignore))
                if (c is not TerrainCollider and not CharacterController && !c.transform.IsChildOf(boat.transform) && boat.Strikes(c, pose.position, pose.rotation, out _, out float d)) Debug.Log($"ROCKS the boat lies against {c.name} at {name}, {d:0.00} m");
        // The run-up may begin within the next stone, or the hull across its face, where no boat can be.
        bool Amiss(Vector3 at, Quaternion turn)
        {
            foreach (var c in Physics.OverlapBox(at + Vector3.up * 0.47f, new Vector3(0.72f, 0.65f, 2), turn, Firm, QueryTriggerInteraction.Ignore))
                if (c is not TerrainCollider and not CharacterController && !c.transform.IsChildOf(boat.transform) && boat.Strikes(c, at, turn, out _, out _)) return true;
            return Within(at + Vector3.up * 0.94f);
        }
        int before = 0, after = 0, rowed = 0, seen = 0, amiss = 0; float farBack = 0, jump = 0;
        foreach (var (look, solid) in things)
        {
            var b = look.bounds;
            if (b.max.y < 0.6f || b.min.y > 1.3f || !Name(look).Contains("rock") || b.size.magnitude > 60 || WaterLevel.Still(b.center) != 0) continue;
            // Rowed at from all round, bow first and side on, shoved off as Boat.Stones does.
            for (int a = 0; a < 48; a++) for (int kind = 0; kind < 2; kind++)
            {
                var way = Quaternion.Euler(0, a / 2 * 15, 0) * Vector3.forward;
                var turn = Quaternion.Euler(0, a / 2 * 15 + (a & 1) * 90, 0);
                var at = new Vector3(b.center.x, 0, b.center.z) - way * (b.extents.magnitude + 2.5f);
                if (Amiss(at, turn)) { if (kind == 0) amiss++; continue; }
                bool into = false, looked = false;
                var off_ = Vector3.zero;
                if (kind == 0) rowed++;
                for (int i = 0; i < 700 && Ground(at) < -0.3f; i++)
                {
                    at += way * 0.02f;
                    foreach (var c in Physics.OverlapBox(at + Vector3.up * 0.47f, new Vector3(0.72f, 0.65f, 2), turn, Body, QueryTriggerInteraction.Ignore))
                    {
                        if (c is TerrainCollider or CharacterController || c.transform.IsChildOf(boat.transform)) continue;
                        if (!(kind == 0 ? Hull(c, at, turn, out var off, out float deep) : boat.Strikes(c, at, turn, out off, out deep))) continue;
                        off.y = 0;
                        if (off.sqrMagnitude < 0.05f) off = Vector3.ProjectOnPlane(at - c.bounds.center, Vector3.up);
                        at += off.normalized * Mathf.Min(deep, 0.05f);
                    }
                    var head = at + Vector3.up * 0.94f;
                    into |= In(head);
                    if (kind == 0) { if (into) break; continue; }
                    var next = Drawn(head, off_, 1 / 40f); // at 0.8 m/s
                    jump = Mathf.Max(jump, (next - off_).magnitude);
                    off_ = next;
                    farBack = Mathf.Max(farBack, off_.magnitude);
                    if (!looked && In(head + off_)) { looked = true; Debug.Log($"ROCKS EYES still in {string.Join(", ", Physics.OverlapSphere(head + off_, 0.12f, 1 << Seen).Select(c => c.name))} at {head:F2}, {off_:F3} back, firm there: {string.Join(", ", Physics.OverlapSphere(head + off_, reach, Firm).Select(c => c.name))}"); Note("over the boat", Name(look), head + off_, head, 1); }
                }
                if (into) { if (kind == 0) before++; else after++; }
                if (looked) seen++;
            }
        }
        Debug.Log($"ROCKS a rower's head goes into a stone {before} times of {rowed} asking the hull alone, {after} as the boat does it, {seen} as the eye is drawn; {farBack:0.00} m back at most, {jump:0.000} m in one frame; {amiss} more would begin in a stone");
        // In heaps of stones one may still hand the eye to the next: 40 of 2292 on 2026-12-23, most of them under water.
        if (eyesOnly) Debug.Log(stone + seen == 0 && lost < entered * 0.03f ? "EYES CLEAR" : $"EYES IN STONE {stone + seen + lost}");

        // --- what hangs in the air
        foreach (var (look, solid) in things)
        {
            if (eyesOnly) break;
            var b = solid.bounds;
            if (b.size.magnitude > 30 || !(Name(look).Contains("rock") || Name(look).Contains("tone") || Name(look).Contains("cairn"))) continue;
            float least = 99; int over = 0, all = 0; Vector3 widest = b.center; float gap = 0;
            for (int i = 0; i < 12; i++) for (int j = 0; j < 12; j++)
            {
                var p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (i + 0.5f) / 12), 0, Mathf.Lerp(b.min.z, b.max.z, (j + 0.5f) / 12));
                float y = Ground(p);
                var back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
                bool there = solid.Raycast(new Ray(new Vector3(p.x, b.min.y - 1, p.z), Vector3.up), out var low, b.size.y + 2);
                Physics.queriesHitBackfaces = back;
                if (!there) continue;
                float h = low.point.y - y;
                // Another stone below holds it.
                if (h > 0.02f && Physics.Raycast(low.point + Vector3.down * 0.01f, Vector3.down, out var rest, h, 1 << Seen) ) h = rest.distance;
                all++; least = Mathf.Min(least, h);
                if (h > 0.12f) over++;
                if (h > gap) (gap, widest) = (h, low.point);
            }
            if (all == 0) continue;
            if (least > 0.02f) Note("in the air", Name(look), b.center, b.center + Vector3.up, least);
            else if (over > all * 0.45f && gap > 0.25f) Note("mostly over air", Name(look), widest, widest, gap);
        }

        var list = finds.Values.Where(f => f.kind != "hole" || f.rays > 2 || f.worst > 0.4f).OrderBy(f => (f.at - camp).magnitude).ToList();
        foreach (var k in list.GroupBy(f => (f.kind, f.name)).OrderByDescending(g => g.Count())) Debug.Log($"ROCKS SUM {k.Key.kind} | {k.Key.name} | {k.Count()} places, nearest {k.Min(f => (f.at - camp).magnitude):0} m from the camp, seen from {k.Sum(f => f.from.Count)}");
        File.WriteAllLines(folder + "/list.txt", list.Select(f => $"{(f.at - camp).magnitude:0}\t{f.kind}\t{f.name}\t{f.at.x:0.00} {f.at.y:0.00} {f.at.z:0.00}\teye {f.eye.x:0.00} {f.eye.y:0.00} {f.eye.z:0.00}\trays {f.rays} from {f.from.Count}\tworst {f.worst:0.00}"));
        Debug.Log($"ROCKS SCANNED {list.Count} finds in {Path.GetFullPath(folder)}");
    }

    /// Pictures from the places in Logs/rocks/views.txt: name, eye x y z, looked at x y z, twenty at most. "g1.65" is that far above the ground there. A line "hour 17.5" sets the clock for those after it (38: the first rain), "fire" lights the camp's. A name that ends in "strip" gives eight pictures, 0.1 s apart. How far the first eye stands from the fall decides for all whether its near or far water is drawn.
    public static void Look()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        WaterLevel.Tell();
        if (File.ReadLines("Logs/rocks/views.txt").First() == "stream") { StreamBuilder.Again(ground); Physics.SyncTransforms(); } // its rock and stones anew, unsaved
        if (File.ReadLines("Logs/rocks/views.txt").First() == "cliff") { ClimbBuilder.Again(ground); Physics.SyncTransforms(); } // the practice cliff
        var at = ground.transform.position;
        Shader.SetGlobalTexture("_GroundHeights", ground.terrainData.heightmapTexture); // as Rain.Tell
        Shader.SetGlobalTexture("_GroundPaint", ground.terrainData.alphamapTextures[0]);
        Shader.SetGlobalVector("_GroundPlace", new Vector4(at.x, at.z, ground.terrainData.size.x, at.y));
        var cover = Object.FindAnyObjectByType<GroundCover>();
        const System.Reflection.BindingFlags hidden = (System.Reflection.BindingFlags)36;
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        var grow = typeof(GroundCover).GetMethod("LateUpdate", hidden);
        var cam = Camera.main;
        foreach (var r in cam.transform.root.GetComponentsInChildren<Renderer>()) r.enabled = false;
        int across = File.ReadLines("Logs/rocks/views.txt").Contains("1440p") ? 2560 : 1280, down = across * 9 / 16; // a line of its own: as large as the game is played; at half that, torn water ran together into combed stripes
        var target = new RenderTexture(across, down, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var shot = new Texture2D(across, down, TextureFormat.RGB24, false);
        string folder = "Logs/rocks/views"; Directory.CreateDirectory(folder);
        cam.targetTexture = target;
        int frames = 24;
        // The falling water, which the running game draws by itself.
        var stream = Object.FindAnyObjectByType<Stream>();
        void Tell(string what, params object[] with) => typeof(Stream).GetMethod(what, hidden).Invoke(stream, with);
        Tell("Start");
        Shader.SetGlobalVector("_FallWind", new Vector4(1, 0.4f));
        float time = 40, run = 34, flow = 0.85f, muddy = 0;
        bool drawn = false;
        // Fish standing in the brook, put there by the game's own Holding: `fish` lines below, before the first `hour`.
        Wildlife life = null;
        double clock = 36;
        var places = new List<(Species who, float kg, Vector3 at, Brook.Node node)>();
        void Draw(int many)
        {
            for (int i = 0; i < many; i++, time += 1 / 60f)
            {
                if (life) { life.Tick(1 / 60f); life.transform.Find("Spray").GetComponent<ParticleSystem>().Simulate(1 / 60f, true, false); } // outside play mode they hang still
                Shader.SetGlobalVector("_Brook", new Vector4(flow, time, run += flow / 60, muddy));
                Shader.SetGlobalVector("_RainMove", Shader.GetGlobalVector("_RainMove") + new Vector4(0, 0, 0, 1 / 60f)); // the rings of the drops
                MirrorBuilder.Fresh();
                cam.Render();
            }
        }
        var fire = Object.FindAnyObjectByType<Campfire>();
        fire.Begin();
        foreach (var line in File.ReadAllLines("Logs/rocks/views.txt").Where(l => l != "1440p"))
        {
            var w = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            float N(string n) => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture);
            if (w.Length == 2 && w[0] == "hour")
            {
                Object.FindAnyObjectByType<Day>().Show(clock = N(w[1]));
                frames = 24;
                // What the running game tells the shaders of the sun (Campfire, Stream).
                typeof(Campfire).GetField("sun", hidden).SetValue(fire, Object.FindAnyObjectByType<Day>().sun); // RenderSettings.sun is the moon at night: drops then shone like cream
                typeof(Campfire).GetMethod("LightSmoke", hidden).Invoke(fire, new object[] { 0f });
                Tell("Light", true);
                Shader.SetGlobalFloat("_Wetness", Weather.Now.Rain > 0.05f ? 1 : 0); // as Rain, once it has rained a while
                // As Rain and Stream: without these the brook lay in the rain without a ring, clear and low as on a dry day.
                var sky = Weather.Now;
                Shader.SetGlobalVector("_Rain", new Vector4(sky.Rain, sky.Puddles, sky.Drip, sky.Steam));
                muddy = Spate.At(clock);
                flow = 0.85f + Mathf.Max(0.7f * sky.Puddles, 0.6f * muddy) + 0.25f * sky.Rain;
                Debug.Log($"SKY {clock}: rain {sky.Rain:0.00}, puddles {sky.Puddles:0.00}, muddy {muddy:0.00}, flow {flow:0.00}");
                continue;
            }
            if (w[0] == "wade") { WadeCheck.All(ground); continue; }
            if (w[0] == "set") { Shader.SetGlobalFloat(w[1], N(w[2])); continue; }
            if (w[0] == "float") // metres right of the brook's middle, along it: the game's float where the game knows the water
            {
                Vector3 rides = Along(new Vector3(N(w[1]), 0, N(w[2])));
                Brook.Pools = Object.FindAnyObjectByType<Stream>().pools; // as its Awake does in the game
                rides.y = Brook.Level(rides);
                foreach (var (up, size, paint) in new[] { (-0.012f, new Vector3(0.05f, 0.075f, 0.05f), Color.white), (0.012f, new Vector3(0.049f, 0.06f, 0.049f), new Color(1, 0.25f, 0.02f)), (0.08f, new Vector3(0.012f, 0.09f, 0.012f), new Color(1, 0.25f, 0.02f)) })
                {
                    var piece = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
                    (piece.position, piece.localScale) = (rides + Vector3.up * up, size);
                    piece.GetComponent<Renderer>().material = new Material(Shader.Find("HDRP/Lit")) { color = paint };
                }
                Debug.Log($"FLOAT at {rides}, ground {Ground(rides):0.00}");
                continue;
            }
            if (w[0] == "hide") // "Ground" or what a renderer is called: which of the surfaces is it that looks wrong
            {
                if (w[1] == "Ground") ground.drawHeightmap = false;
                else foreach (var r in Object.FindObjectsByType<MeshRenderer>().Where(r => r.name.Replace(' ', '_') == w[1])) r.enabled = false;
                continue;
            }
            if (w[0] == "fire") { for (int i = 0; i < 3; i++) fire.Feed(Object.Instantiate(fire.logShapes[i], fire.transform.position + Vector3.up * 0.5f, Quaternion.identity).transform); fire.Light(); for (int i = 0; i < 1800; i++) fire.Tick(1 / 30f); frames = 24; continue; }
            if (w[0] == "fish") // name, kg, metres right of the brook's middle, along it
            {
                if (!life)
                {
                    // As HoldingCheck.Open.
                    Save.Clock = () => clock;
                    Wildlife.Hour = () => (float)(clock % 24);
                    var angler = Object.FindAnyObjectByType<Angler>();
                    angler.bot = true;
                    typeof(Angler).GetMethod("Start", hidden).Invoke(angler, null);
                    life = Object.FindAnyObjectByType<Wildlife>();
                    life.Begin();
                    typeof(Angler).GetField("life", hidden).SetValue(angler, life);
                    foreach (var r in cam.transform.root.GetComponentsInChildren<Renderer>()) r.enabled = false;
                }
                var node = Brook.Down[Mathf.RoundToInt(N(w[4]) * 2)];
                places.Add((Species.Of(w[1]), N(w[2]), Along(new Vector3(N(w[3]), -node.deep * 0.35f, N(w[4]))), node));
                continue;
            }
            if (w[0] == "count")
            {
                // From either bank, up and down the brook: where it costs most.
                var all = new List<(int many, string where)>();
                for (int s = 8; s < Brook.Down[^1].s - 8; s += 4)
                    foreach (int side in new[] { -1, 1 })
                        foreach (int ahead in new[] { -7, 7 })
                        {
                            Vector3 bank = Along(new Vector3(side * (Brook.Down[s * 2].half + 1.5f), 1.65f, s));
                            cam.transform.SetPositionAndRotation(bank, Quaternion.LookRotation(Along(new Vector3(0, 0, s + ahead)) - bank));
                            all.Add((Drawn(cam), $"at {s} m, side {side}, looking {(ahead < 0 ? "up" : "down")}"));
                        }
                foreach (var (many, where) in all.OrderByDescending(a => a.many).Take(3)) Debug.Log($"DRAWS {many} {where}");
                Debug.Log($"DRAWS {all.Average(a => a.many):0} on average over {all.Count} views");
                continue;
            }
            if (w[0] == "ask") // what stands at a pixel of the last picture at 1440p, counted from its upper left
            {
                var ray = cam.ViewportPointToRay(new Vector3(N(w[1]) / 2560, 1 - N(w[2]) / 1440));
                static string Name(Component c) => string.Join("/", c.GetComponentsInParent<Transform>().Reverse().TakeLast(3).Select(t => t.name));
                string struck = Physics.Raycast(ray, out var met, 3000) ? $"{Name(met.collider)} at {met.point}, {met.distance:0.0} m off" : "nothing";
                var may = Object.FindObjectsByType<MeshRenderer>().Where(r => r.enabled && r.bounds.size.magnitude < 120 && r.bounds.IntersectRay(ray)).Select(r => (r, far: r.bounds.IntersectRay(ray, out float d) ? d : 0)).Where(r => r.far < met.distance + 5).OrderBy(r => r.far).Take(12);
                Debug.Log($"ASKED {w[1]} {w[2]}: {struck}; in the way: {string.Join(", ", may.Select(r => $"{Name(r.r)} ({r.r.sharedMaterial?.name}) {r.far:0}"))}");
                continue;
            }
            if (w.Length < 7) continue;
            float F(int i) => w[i][0] == 'g' ? Ground(new Vector3(F(i - 1), 0, F(i + 1))) + N(w[i][1..]) : N(w[i]);
            Vector3 eye = new(F(1), F(2), F(3)), to = new(F(4), F(5), F(6));
            if (w[0].StartsWith("fall")) (eye, to) = (Fall(eye), Fall(to));
            if (w[0].StartsWith("brook")) (eye, to) = (Along(eye), Along(to));
            if (w[0].StartsWith("slit")) // places on the practice cliff as Blender has them (Tools/make_cliff_plate.py)
            {
                var cliff = GameObject.Find("Practice cliff").transform;
                (eye, to) = (cliff.TransformPoint(-eye.x, eye.z, -eye.y), cliff.TransformPoint(-to.x, to.z, -to.y));
            }
            var fish = new List<Holding.One>();
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye));
            Object.FindAnyObjectByType<Trees>().Spawn();
            if (life)
            {
                // The walker stands there and has not just come: no step for the fish to feel.
                cam.transform.root.position = eye - Vector3.up * 1.65f;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye));
                typeof(Wildlife).GetField("last", hidden).SetValue(life, life.Feet);
                life.pace = 0;
                var holding = life.Get<Holding>();
                foreach (var g in holding.groups) foreach (var f in g.fish) Object.DestroyImmediate(f.body.gameObject);
                holding.groups.Clear();
                foreach (var (who, kg, lies, node) in places) if (Vector3.Distance(lies, eye) < 25) fish.Add(holding.Join(holding.Put(who, Waters.Stream, lies, node.level, -new Vector3(node.along.x, 0, node.along.y)), kg, 3));
                for (int i = 0; i < 90; i++) life.Tick(1 / 60f);
            }
            for (int i = 0; i < 4; i++) grow.Invoke(cover, null);
            // Once a run: outside play mode what is handed to Graphics stays for all pictures after it, and a call for each frame laid the fall over itself dozens of times, a white wall in smoke.
            if (!drawn) Tell("Draw", Vector3.Distance(eye, Brook.Pool));
            drawn = true;
            Draw(frames);
            frames = 7;
            foreach (var f in fish)
            {
                Debug.Log($"FISH {f.body.name} {Vector3.Distance(eye, f.at):0.0} m off, {f.doing}, seen {f.sight.seen:0.00}, in the sun {f.lit:0.00}");
                if (w[0].Contains("take")) f.feed = 0; // it takes food now
            }
            for (int i = 0; i < (w[0].EndsWith("strip") ? 11 : 1); i++)
            {
                if (i > 0) Draw(6);
                RenderTexture.active = target;
                shot.ReadPixels(new Rect(0, 0, across, down), 0, 0); shot.Apply();
                File.WriteAllBytes($"{folder}/{w[0]}{(i > 0 ? i : "")}.jpg", shot.EncodeToJPG(90));
                RenderTexture.active = null;
            }
            Debug.Log($"LOOKED {w[0]}, brook and fall draw {Drawn(cam)} triangles");
        }
        cam.targetTexture = null;
        Debug.Log("LOOKED ALL");
    }

    /// The way up to the ledge behind the water, through under it and down on the other side, from both ends: at a walk, and running with a jump whenever the feet are down.
    public static void Ledge()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var body = Object.FindAnyObjectByType<Walker>().GetComponent<CharacterController>();
        var player = body.transform;
        int wrong = 0;
        foreach (float dt in new[] { 1 / 120f, 1 / 30f })
            foreach (var (speed, jumps) in new[] { (2.4f, false), (2.4f, true), (6.2f, true) })
                foreach (int side in new[] { 1, -1 })
                {
                    var from = Brook.Place(side * 18, 17);
                    body.enabled = false; player.position = new Vector3(from.x, Ground(new Vector3(from.x, 0, from.y)) + 0.15f, from.y); body.enabled = true;
                    Physics.SyncTransforms();
                    float worst = 0, fall = 0, lowest = 99;
                    string where = "";
                    foreach (var (r, o) in new[] { (17f, 11f), (14f, 5.8f), (11, 3.6f), (8, 0.6f), (4, -1), (0, -1.2f), (-4, -1), (-8, 0.6f), (-11, 3.6f), (-14, 5.8f), (-17, 11) })
                    {
                        var to = Brook.Place(side * r, o);
                        float left = 0;
                        for (float t = 0; t < 12 && (left = (to - Flat(player.position)).magnitude) > 0.5f; t += dt)
                        {
                            var way = (to - Flat(player.position)).normalized * Mathf.Min(speed, left / dt);
                            fall = body.isGrounded ? jumps ? 3.1f : -2 - speed : fall - 9.81f * dt; // as Walker
                            body.Move(new Vector3(way.x, fall, way.y) * dt);
                            // Under the ground, or lower than the pool's floor at the wall.
                            lowest = Mathf.Min(lowest, player.position.y - Mathf.Min(Ground(player.position), Brook.Floor));
                        }
                        if (left > worst) (worst, where) = (left, $" at {side * r}, {o}, stands at {Brook.Local(Flat(player.position)):F1}, {player.position.y - Brook.Floor:0.0} m up");
                    }
                    bool bad = worst > 1 || lowest < -0.5f;
                    if (bad) wrong++;
                    Debug.Log($"LEDGE {(bad ? "WRONG" : "ok")} from {side}, {speed} m/s{(jumps ? " jumping" : "")}, {1 / dt:0} fps: worst {worst:0.0} m short{(bad ? where : "")}, lowest {lowest:0.0} m");
                }
        Debug.Log($"LEDGE DONE, wrong {wrong}");
    }

    /// Triangles of brook and fall that a view draws: each piece it touches, whole, at the level its height on the screen asks for. Shadows are not in it.
    static int Drawn(Camera cam)
    {
        var planes = GeometryUtility.CalculateFrustumPlanes(cam);
        long sum = 0;
        var parts = new Dictionary<string, long>();
        foreach (var group in Object.FindAnyObjectByType<Stream>().GetComponentsInChildren<LODGroup>())
        {
            float tall = group.size * group.transform.lossyScale.y * QualitySettings.lodBias / (2 * Vector3.Distance(cam.transform.position, group.transform.TransformPoint(group.localReferencePoint)) * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2));
            var level = group.GetLODs().FirstOrDefault(l => tall >= l.screenRelativeTransitionHeight);
            foreach (var r in level.renderers ?? new Renderer[0])
                if (r && GeometryUtility.TestPlanesAABB(planes, r.bounds) && r.TryGetComponent(out MeshFilter f)) for (int i = 0; i < f.sharedMesh.subMeshCount; i++) { long n = f.sharedMesh.GetIndexCount(i) / 3; sum += n; parts[group.name.Split(' ')[0]] = parts.GetValueOrDefault(group.name.Split(' ')[0]) + n; }
        }
        Debug.Log("DRAWN " + string.Join(", ", parts.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value}")));
        return (int)sum;
    }

    /// Metres right of the fall's middle, over its pool, out from its wall.
    static Vector3 Fall(Vector3 p) { var at = Brook.Place(p.x, p.z); return new Vector3(at.x, Brook.Floor + p.y, at.y); }

    /// Metres right of the brook's middle, over its water, along it from the pool.
    static Vector3 Along(Vector3 p)
    {
        int i = Mathf.Clamp(Mathf.RoundToInt(p.z / 0.5f), 0, Brook.Down.Length - 2);
        Brook.Node k = Brook.Down[i], next = Brook.Down[i + 1];
        var way = (next.at - k.at).normalized;
        var at = k.at + new Vector2(way.y, -way.x) * p.x;
        return new Vector3(at.x, Mathf.Max(k.level, Ground(new Vector3(at.x, 0, at.y))) + p.y, at.y);
    }

    static string Name(Component c)
    {
        string own = c.name, up = c.transform.parent ? c.transform.parent.name : "", mesh = c.GetComponent<MeshFilter>() is { } f && f && f.sharedMesh ? f.sharedMesh.name : "";
        return $"{up}/{own}/{mesh}".Replace("(Clone)", "").Replace("(UnityEngine.GameObject)", "");
    }
}
