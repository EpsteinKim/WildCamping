using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Checks for the fixes: the walk onto the ledge behind the fall, in the saved scene, without a build.
public static class FixesCheck
{
    /// The whole world anew and saved, then the walk.
    public static void Build()
    {
        WorldBuilder.Build();
        Ledge();
    }

    /// The stream anew in the saved scene, as StreamBuilder.Again does but without building a player, then the walk.
    public static void Again()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Object.DestroyImmediate(GameObject.Find("Stream"));
        var player = GameObject.Find("Player");
        if (player.TryGetComponent<Dipper>(out var dipper)) Object.DestroyImmediate(dipper);
        StreamBuilder.Add(player, GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Ledge();
    }

    public static void Ledge()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Physics.SyncTransforms();
        var player = GameObject.Find("Player");
        var body = player.GetComponent<CharacterController>();
        var log = new StringWriter();
        log.WriteLine($"body r {body.radius} h {body.height} step {body.stepOffset} slope {body.slopeLimit} skin {body.skinWidth}");
        Vector2 At(Vector3 p) => new(p.x, p.z);
        foreach (int side in new[] { 1, -1 })
        {
            // The ground along the way, as the feet find it.
            for (float r = 18; r >= 0; r -= 0.5f)
            {
                float o = r > 14 ? Mathf.Lerp(5.8f, 11, (r - 14) / 3) : r > 11 ? Mathf.Lerp(3.6f, 5.8f, (r - 11) / 3) : r > 8 ? Mathf.Lerp(0.6f, 3.6f, (r - 8) / 3) : r > 4 ? Mathf.Lerp(-1, 0.6f, (r - 4) / 4) : -1.1f;
                var p = Brook.Place(side * r, o);
                var hits = Physics.RaycastAll(new Vector3(p.x, Brook.Floor + 12, p.y), Vector3.down, 16).OrderBy(h => h.distance).Take(3);
                log.WriteLine($"{(side > 0 ? "R" : "L")} r {r:0.0} o {o:0.0}: " + string.Join(" | ", hits.Select(h => $"{h.point.y - Brook.Floor:0.00} {Vector3.Angle(h.normal, Vector3.up):0}deg {h.collider.name}")));
            }
            body.enabled = false;
            var s = Brook.Place(side * 18, 17);
            player.transform.position = new Vector3(s.x, Brook.Floor + 8, s.y);
            body.enabled = true;
            Physics.SyncTransforms();
            body.Move(Vector3.down * 10);
            foreach (var (r, o) in new[] { (17f, 11f), (14f, 5.8f), (11, 3.6f), (8, 0.6f), (4, -1), (0, -1.2f) })
            {
                var to = Brook.Place(side * r, o);
                float left = 0;
                for (int i = 0; i < 900 && (left = (to - At(player.transform.position)).magnitude) > 0.4f; i++)
                {
                    var way = (to - At(player.transform.position)).normalized * 2.4f;
                    body.Move(new Vector3(way.x, -5, way.y) * (1 / 60f));
                }
                var here = player.transform.position;
                var local = Brook.Local(At(here));
                string what = "";
                if (left > 0.4f)
                {
                    var dir = new Vector3(to.x - here.x, 0, to.y - here.y).normalized;
                    var c = here + body.center;
                    if (Physics.CapsuleCast(c + Vector3.up * (body.height / 2 - body.radius), c - Vector3.up * (body.height / 2 - body.radius), body.radius * 0.95f, dir, out var hit, 1, ~0, QueryTriggerInteraction.Ignore))
                        what = $" blocked by {hit.collider.name} at {hit.point.y - Brook.Floor:0.00} above pool, normal {Vector3.Angle(hit.normal, Vector3.up):0}deg, local {Brook.Local(At(hit.point))}";
                }
                log.WriteLine($"{(side > 0 ? "R" : "L")} to ({r},{o}): {left:0.0} short at local {local} y {here.y - Brook.Floor:0.00}{what}");
            }
        }
        File.WriteAllText("Logs/ledge.txt", log.ToString());
        Debug.Log("LEDGE CHECKED\n" + log);
    }

    /// Whether what the angler takes for the ground at the hot spring is the rock one sees, and not the terrain under it.
    public static void Spring()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Physics.SyncTransforms();
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        float worstTerrain = 0;
        var off = new System.Collections.Generic.List<float>();
        for (float x = -11; x <= 11; x += 0.37f)
            for (float z = -11; z <= 11; z += 0.37f)
            {
                var p = Basins.Centre + new Vector2(x, z);
                if (!Physics.Raycast(new Vector3(p.x, 420, p.y), Vector3.down, out var hit, 60, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore) || !hit.collider.name.StartsWith("rock warm")) continue;
                float terrain = ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
                off.Add(Mathf.Abs(Basins.Seen(p, terrain) - hit.point.y));
                worstTerrain = Mathf.Max(worstTerrain, hit.point.y - terrain);
            }
        // The model is a grid of 12.5 cm: on sharp rims it cuts corners, so the tail is looked at, not the worst point.
        off.Sort();
        float mean = off.Average(), most = off[(int)(off.Count * 0.95f)];
        string line = $"spring ground: {off.Count} points on the rock, new ground off by {mean:0.000} m on average, {most:0.000} for 95 %, {off[^1]:0.00} at most; the terrain was up to {worstTerrain:0.00} m below, {(off.Count > 100 && mean < 0.03f && most < 0.1f ? "ok" : "FAILED")}";
        File.WriteAllText("Logs/spring-ground.txt", line);
        Debug.Log("SPRING GROUND CHECKED " + line);
    }

    /// What lies under the pale straight lines in WallCheck's far-low picture (1600 x 900, pixels from the top left).
    public static void Lines()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        foreach (var c in GameObject.Find("North wall").GetComponentsInChildren<MeshCollider>(true)) c.enabled = true;
        Physics.SyncTransforms();
        var cam = Camera.main;
        cam.targetTexture = new RenderTexture(1600, 900, 24);
        Vector3 from = new(75, 520, 1560), to = new(70, 500, 1650);
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        cam.fieldOfView = 70;
        var log = new StringWriter();
        foreach (var (x, y) in new[] { (650, 470), (700, 470), (760, 470), (700, 462), (700, 478), (870, 540), (900, 570), (700, 300), (850, 300), (700, 385), (900, 385), (650, 520), (650, 420) })
        {
            var ray = cam.ScreenPointToRay(new Vector3(x, 900 - y, 0));
            var hits = Physics.RaycastAll(ray, 400).OrderBy(h => h.distance).Take(2);
            log.WriteLine($"({x},{y}): " + string.Join(" | ", hits.Select(h => $"{h.collider.name} at {h.point} {h.distance:0.0} m, up {Vector3.Angle(h.normal, Vector3.up):0}deg")));
        }
        File.WriteAllText("Logs/lines.txt", log.ToString());
        Debug.Log("LINES PROBED\n" + log);
    }
}
