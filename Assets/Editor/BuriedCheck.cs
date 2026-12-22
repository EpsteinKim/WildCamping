using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Can the player get inside a big boulder on the lake's shore, and out again: on foot, off the boat, or from a save written before the boulder lay there?
public static class BuriedCheck
{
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
