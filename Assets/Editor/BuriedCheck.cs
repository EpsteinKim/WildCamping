using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Can the player get inside a big boulder on the lake's shore, and out again: on foot, off the boat, or from a save written before the boulder lay there?
public static class BuriedCheck
{
    /// Continuing a journey (Frame.Take): out of boulders, and to the millimetre where it was anywhere else.
    public static void Saves()
    {
        const BindingFlags hidden = (BindingFlags)36;
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Object.FindAnyObjectByType<Trees>().Spawn();
        var land = GameObject.Find("Ground").GetComponent<Terrain>();
        float Ground(Vector3 p) => land.SampleHeight(p) + land.transform.position.y;
        var frame = Object.FindAnyObjectByType<Frame>();
        var player = frame.player;
        var body = player.GetComponent<CharacterController>();
        void Set(string field, object to) => typeof(Frame).GetField(field, hidden).SetValue(frame, to);
        var falls = player.GetComponent<Falls>();
        var eye = player.GetComponentInChildren<Camera>().transform;
        Set("walker", player.GetComponent<Walker>()); Set("falls", falls); Set("body", body); Set("eye", eye); Set("eyeRest", eye.localPosition);
        Physics.SyncTransforms();
        var take = typeof(Frame).GetMethod("Take", hidden);
        var kind = take.GetParameters()[0].ParameterType;
        // Where one stands, and where one wakes, after a save at `p`.
        Vector3 Continue(Vector3 p)
        {
            object s = System.Activator.CreateInstance(kind);
            kind.GetField("at").SetValue(s, p); kind.GetField("camp").SetValue(s, p);
            take.Invoke(frame, new[] { s });
            Physics.SyncTransforms();
            return falls.Camp;
        }
        int wrong = 0;
        void Must(bool good, string what) { if (!good) wrong++; Debug.Log((good ? "BURIED ok " : "BURIED WRONG ") + what); }
        // Two seconds of standing: is it firm, and can one walk off?
        string Stand(out bool well)
        {
            var from = player.transform.position; float fall = 0;
            void Step(Vector3 way) { fall = body.isGrounded ? way == Vector3.zero ? -2 : 3.1f : fall - 9.81f / 30; body.Move((way + Vector3.up * fall) / 30); }
            for (int i = 0; i < 60; i++) Step(Vector3.zero);
            var rest = player.transform.position; float went = 0;
            for (int a = 0; a < 8; a++)
            {
                body.enabled = false; player.transform.position = rest; body.enabled = true; fall = 0;
                for (int i = 0; i < 90; i++) Step(Quaternion.Euler(0, a * 45, 0) * Vector3.forward * 2.4f);
                var d = player.transform.position - rest; d.y = 0; went = Mathf.Max(went, d.magnitude);
            }
            well = (rest - from).magnitude < 0.6f && went > 2;
            return $"slid {(rest - from).magnitude:0.00} m, can walk and jump {went:0.0} m";
        }
        void Same(string what, Vector3 p) { var to = Continue(p); Must(to == p, $"{what} {p}: stays, moved {(to - p).magnitude:0.000} m"); }

        // The nearest boulder to the camp that is large enough to be inside of.
        var home = player.transform.position;
        Vector3 Feet(Collider c) { var p = c.bounds.center; p.y = Ground(p) + 0.05f; return p; }
        var inside = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => !c.convex && c.name.StartsWith("rock")).Select(Feet).OrderBy(p => (p - home).sqrMagnitude).First(Walker.Buried);
        var out_ = Continue(inside); string how = Stand(out bool well);
        Must(!Walker.Buried(out_) && out_ != inside && well, $"inside a rock at {inside}: to {out_}, {how}");
        // Every hollow solid that can be entered at all, a few places in each.
        int asked = 0, still = 0, bad = 0, onTop = 0;
        foreach (var c in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => !c.convex && c.bounds.size.x < 30 && (c.name.StartsWith("rock") || c.name is "snag" or "cairn")))
        {
            int here = 0;
            for (int i = 0; i < 100 && here < 3; i++)
            {
                var b = c.bounds;
                var p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (i * 37 % 100 + 0.5f) / 100), 0, Mathf.Lerp(b.min.z, b.max.z, (i + 0.5f) / 100)); p.y = Ground(p);
                if (p.y < WaterLevel.Still(p) - 0.8f || !Walker.Buried(p)) continue;
                here++; asked++;
                var to = Continue(p);
                if (Walker.Buried(to)) { still++; continue; }
                Physics.Raycast(to + Vector3.up * 0.5f, Vector3.down, out var under, 2);
                if (under.collider && under.collider is not TerrainCollider) onTop++;
                string stands = Stand(out bool fine);
                if (!fine && bad++ < 12) Debug.Log($"BURIED poor {c.transform.root.name}/{c.name} {p} to {to}: {stands}");
            }
        }
        Debug.Log($"BURIED of {asked} places inside {still} stay inside, {onTop} go on top, {bad} stand poorly");

        // Solid ones: does the body get out of these by itself?
        int solid = 0, held = 0;
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c is not (TerrainCollider or CharacterController) && !c.isTrigger && (c is not MeshCollider m || m.convex) && c.bounds.size.magnitude > 1))
        {
            var p = c.bounds.center; p.y = Ground(p);
            if (c.bounds.min.y > p.y + 1.5f || p.y < WaterLevel.Still(p) - 0.8f || Walker.Buried(p)) continue;
            solid++; Continue(p); string stands = Stand(out _);
            bool over = Physics.ComputePenetration(body, player.transform.position, Quaternion.identity, c, c.transform.position, c.transform.rotation, out _, out float deep) && deep > 0.1f;
            if (over || stands.EndsWith("jump 0.0 m")) { if (held++ < 12) Debug.Log($"BURIED held by {c.transform.root.name}/{c.name} {c.GetType().Name} at {p}: {stands}"); }
        }
        Debug.Log($"BURIED of {solid} solid things {held} hold the player");

        foreach (var c in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => c.transform.parent?.name == "Shallows" && c.name.StartsWith("rock")))
            if (Physics.Raycast(c.bounds.center + Vector3.up * 20, Vector3.down, out var top, 40) && top.collider == c) Same("top of " + c.name, top.point);
        // Under a tree: beside a trunk, below its branches.
        foreach (var t in Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None).Where(t => t.bounds.size.y > 4 && !t.isTrigger && Ground(t.bounds.center) > 0.3f).OrderBy(t => (t.bounds.center - inside).sqrMagnitude).Take(12))
        { var p = t.bounds.center + Vector3.right * 1.1f; p.y = Ground(p); Same("under a tree", p); }
        var boat = Object.FindAnyObjectByType<Boat>().transform;
        Same("in the boat", boat.position + Vector3.up * 0.1f); Same("beside the boat", new Vector3(boat.position.x + 1.4f, Mathf.Max(Ground(boat.position + Vector3.right * 1.4f), boat.position.y), boat.position.z));
        foreach (var bag in Object.FindAnyObjectByType<Bivouacs>().bags) Same("in a bag", bag.position);
        // On the wall: where the hips hang before it, and every ledge with room to stand.
        int hidden_ = 0, hung = 0, ledges = 0, moved = 0;
        for (float x = Land.North.x - 130; x <= Land.North.x + 130; x += 5)
            for (float y = 320; y < 1200; y += 5)
            {
                if (!Physics.Raycast(new Vector3(x, y, 1300 + Land.North.y), Vector3.forward, out var face, 700) || face.normal.y > 0.7f) continue;
                hung++;
                var p = face.point + face.normal * 0.45f - Vector3.up;
                bool legs = Physics.Linecast(p + Vector3.up + face.normal * 2, p + Vector3.up * 0.35f, out var stone); // behind the face of a stone further down: nobody hangs like that
                if (legs) hidden_++;
                if (!legs && p.y >= Ground(p) && Continue(p) != p) { moved++; Debug.Log($"BURIED moved from the wall at {p}, before {face.collider.name}, to {falls.Camp}"); }
                if (Physics.Raycast(face.point - Vector3.forward * 0.5f, Vector3.down, out var ledge, 5) && ledge.normal.y > 0.7f && !Physics.CheckCapsule(ledge.point + Vector3.up * 0.7f, ledge.point + Vector3.up * 1.5f, 0.3f))
                {
                    ledges++;
                    if (ledge.point.y >= Ground(ledge.point) && Continue(ledge.point) != ledge.point) { moved++; Debug.Log($"BURIED moved from the ledge {ledge.point} on {ledge.collider.name}"); }
                }
            }
        Must(moved == 0 && hung > 1000, $"on the wall: {hung} places before it ({hidden_} with the legs in a stone left out) and {ledges} ledges, {moved} moved");
        Must(still == 0, "nobody stays inside");
        Debug.Log($"BURIED SAVES DONE, {wrong} wrong");
    }

    public static void Shore()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var land = GameObject.Find("Ground").GetComponent<Terrain>();
        float Ground(Vector3 p) => land.SampleHeight(p) + land.transform.position.y;
        var player = GameObject.Find("Player").transform;
        var body = player.GetComponent<CharacterController>();
        void Put(Vector3 p) { body.enabled = false; player.position = p; body.enabled = true; }
        // Steps of `dt` towards `way` for `time` seconds, jumping whenever the feet are down.
        void Go(System.Func<Vector3> way, float pace, float time, float dt)
        {
            float fall = 0;
            for (float t = 0; t < time; t += dt)
            {
                fall = body.isGrounded ? 3.1f : fall - 9.81f * dt;
                body.Move((way() * pace + Vector3.up * fall) * dt);
            }
        }
        Physics.SyncTransforms();
        // Nowhere one can really stand may count as inside: caves, tents, under overhangs and logs.
        foreach (var kind in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).GroupBy(c => $"{c.transform.root.name}/{c.name}"))
        {
            int asked = 0, inside = 0; var one = Vector3.zero;
            foreach (var c in kind.Take(40))
                for (int i = 0; i < 400; i++)
                {
                    var b = c.bounds;
                    var p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (i % 20 + 0.5f) / 20), 0, Mathf.Lerp(b.min.z, b.max.z, (i / 20 + 0.5f) / 20)); p.y = Ground(p) + 0.05f;
                    asked++;
                    if (Walker.Buried(p)) { inside++; one = p; }
                }
            if (inside > 0) Debug.Log($"BURIED kind {kind.Key}: {inside} of {asked}, such as {one}");
        }
        Debug.Log($"BURIED at the camp {Walker.Buried(player.position)}, in the tent {Walker.Buried(Object.FindAnyObjectByType<Sleeper>().bag.position)}");
        var rocks = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => !c.convex && c.bounds.size.y > 1 && c.bounds.size.x < 25 && c.bounds.max.y > 0.8f && c.bounds.min.y < 1 && Mathf.Abs(Landscape.ShoreDistance(c.bounds.center.x, c.bounds.center.z)) < 25).ToArray();
        // Off the boat: it is drawn up to 1.4 m further up the shore, and through stones, with the feet behind it (Rower.Draw).
        int drawn = 0, drawnIn = 0, dots = 0, solid = 0;
        foreach (var c in rocks)
        {
            var b = c.bounds;
            for (float x = b.min.x - 3; x <= b.max.x + 3; x += 0.25f)
                for (float z = b.min.z - 3; z <= b.max.z + 3; z += 0.25f)
                {
                    var p = new Vector3(x, 0, z); p.y = Ground(p);
                    if (Walker.Buried(p)) { dots++; if (Physics.CheckSphere(p + Vector3.up, 0.05f)) solid++; continue; }
                    if (p.y < -0.55f || p.y > 0.3f || Physics.CheckCapsule(p + Vector3.up * 0.7f, p + Vector3.up * 1.5f, 0.3f)) continue;
                    var fall_ = new Vector3(Ground(p + Vector3.right) - Ground(p - Vector3.right), 0, Ground(p + Vector3.forward) - Ground(p - Vector3.forward)).normalized;
                    // The boat lies on the water's side of the feet.
                    if (Physics.CheckSphere(p - fall_ * 2 + Vector3.up * 0.3f - Vector3.up * p.y, 0.8f)) continue;
                    drawn++;
                    for (float on = 0.2f; on < 1.5f; on += 0.2f) { var q = p + fall_ * on; q.y = Ground(q); if (Walker.Buried(q)) { drawnIn++; break; } }
                }
        }
        Debug.Log($"BURIED boat: {drawn} places to step off beside a boulder, from {drawnIn} the feet are drawn into it; a small ball inside meets something at {solid} of {dots}");
        int big = 0, places = 0, tried = 0, kept = 0, landing = 0, walks = 0, walkedIn = 0, unfreed = 0;
        float far = 0;
        foreach (var c in rocks)
        {
            var b = c.bounds;
            int here = 0, held = 0, afoot = 0;
            for (float x = b.min.x; x <= b.max.x; x += 0.3f)
                for (float z = b.min.z; z <= b.max.z; z += 0.3f)
                {
                    var p = new Vector3(x, 0, z); p.y = Ground(p) + 0.05f;
                    if (p.y < -0.8f || !Walker.Buried(p)) continue;
                    here++;
                    // As Rower.Clear asks for the place one steps off the boat onto.
                    if (!Physics.CheckCapsule(p + Vector3.up * 0.7f, p + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) landing++;
                    var free = Walker.Free(p);
                    if (Walker.Buried(free)) { unfreed++; Debug.Log($"BURIED no way out for {p} in {c.name}"); }
                    far = Mathf.Max(far, Vector3.Distance(p, free));
                    if (here % 12 != 1) continue;
                    tried++;
                    bool out_ = false;
                    for (int i = 0; i < 8 && !out_; i++) { Put(p); var way = Quaternion.Euler(0, i * 45, 0) * Vector3.forward; Go(() => way, 2.4f, 4, 1 / 30f); out_ = !Walker.Buried(player.position); }
                    if (!out_) { held++; kept++; }
                }
            if (here == 0) continue;
            big++; places += here;
            for (int i = 0; i < 16; i++)
                foreach (float dt in new[] { 1 / 30f, 0.1f }) // 0.1: a slow picture
                {
                    var p = b.center + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * (Mathf.Max(b.extents.x, b.extents.z) + 1.5f); p.y = Ground(p) + 0.1f;
                    if (p.y < -0.9f || Walker.Buried(p)) continue;
                    walks++;
                    Put(p);
                    Go(() => { var to = b.center - player.position; to.y = 0; return to.normalized; }, 6.2f, 5, dt);
                    if (Walker.Buried(player.position)) { afoot++; walkedIn++; }
                }
            Debug.Log($"BURIED {c.transform.parent?.name}/{c.name} at {b.center}, {b.size.y:0.0} m high: {here} places inside, held {held}, walked in {afoot}");
        }
        Debug.Log($"BURIED DONE: {big} boulders of {rocks.Length}; {places} places inside; of {tried} tried {kept} hold the player; the boat's landing would take {landing}; {walks} runs with jumps from outside, {walkedIn} ended inside; Free moved at most {far:0.0} m, failed {unfreed}");
    }
}
