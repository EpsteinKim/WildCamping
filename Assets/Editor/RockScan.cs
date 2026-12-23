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
        for (int from = 0; from < eyes.Count; from += batch)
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

        // --- kneeling to give a fish back (Angler.Bank and Knees), the eyes go forward and down
        int knelt = 0;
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
                if (Physics.SphereCast(eye, 0.12f, knees - eye, out var met, (knees - eye).magnitude, 1 << Seen)) Note("knelt into", met.collider.name, met.point, eye, (knees - eye).magnitude - met.distance);
            }
        }
        Debug.Log($"ROCKS knelt {knelt} times");

        // --- the rower's head where the hull still goes: Boat.Stones asks for a box round the water, a stone that leans out is over it
        var boat = Object.FindAnyObjectByType<Boat>();
        bool Hull(Collider c, Vector3 at, Quaternion turn, out Vector3 way, out float deep) => Physics.ComputePenetration(boat.hull, at, turn, c, c.transform.position, c.transform.rotation, out way, out deep) && deep >= 0.001f;
        foreach (var (name, pose) in new[] { ("home", boat.home), ("isle", boat.isle) })
            foreach (var c in Physics.OverlapBox(pose.position + Vector3.up * 0.47f, new Vector3(0.72f, 0.65f, 2), pose.rotation, Body, QueryTriggerInteraction.Ignore))
                if (c is not TerrainCollider and not CharacterController && !c.transform.IsChildOf(boat.transform) && boat.Strikes(c, pose.position, pose.rotation, out _, out float d)) Debug.Log($"ROCKS the boat lies against {c.name} at {name}, {d:0.00} m");
        int before = 0, after = 0, rowed = 0;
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
                bool into = false;
                if (kind == 0) rowed++;
                for (int i = 0; i < 700 && !into && Ground(at) < -0.3f; i++)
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
                    into = Physics.CheckSphere(at + Vector3.up * 0.94f, 0.12f, 1 << Seen);
                }
                if (!into) continue;
                if (kind == 0) before++; else { after++; Note("over the boat", Name(look), at + Vector3.up * 0.94f, at + Vector3.up * 0.94f, 1); }
            }
        }
        Debug.Log($"ROCKS a rower's head goes into a stone {before} times of {rowed} asking the hull alone, {after} as the boat does it");

        // --- what hangs in the air
        foreach (var (look, solid) in things)
        {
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

    /// Pictures from the places in Logs/rocks/views.txt: name, eye x y z, looked at x y z, fifty at most.
    public static void Look()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        ground = GameObject.Find("Ground").GetComponent<Terrain>();
        var cam = Camera.main;
        var target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
        var shot = new Texture2D(960, 540, TextureFormat.RGB24, false);
        string folder = "Logs/rocks/views"; Directory.CreateDirectory(folder);
        foreach (var line in File.ReadAllLines("Logs/rocks/views.txt"))
        {
            var w = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (w.Length < 7) continue;
            // "g1.65" is that far above the ground there.
            float F(int i) => w[i][0] == 'g' ? Ground(new Vector3(F(i - 1), 0, F(i + 1))) + float.Parse(w[i][1..]) : float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture);
            var eye = new Vector3(F(1), F(2), F(3));
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(F(4), F(5), F(6)) - eye));
            Object.FindAnyObjectByType<Trees>().Spawn();
            cam.targetTexture = target;
            BodyCheck.Render(cam, 4);
            RenderTexture.active = target;
            shot.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); shot.Apply();
            File.WriteAllBytes($"{folder}/{w[0]}.jpg", shot.EncodeToJPG(88));
            RenderTexture.active = null; cam.targetTexture = null;
            Debug.Log("LOOKED " + w[0]);
        }
        Debug.Log("LOOKED ALL");
    }

    static string Name(Component c)
    {
        string own = c.name, up = c.transform.parent ? c.transform.parent.name : "", mesh = c.GetComponent<MeshFilter>() is { } f && f && f.sharedMesh ? f.sharedMesh.name : "";
        return $"{up}/{own}/{mesh}".Replace("(Clone)", "").Replace("(UnityEngine.GameObject)", "");
    }
}
