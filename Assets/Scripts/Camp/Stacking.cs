using System.Linq;
using UnityEngine;

/// The last of the wall of logs put up by hand, of its own mesh (ReflectorWall): the eyes shut for a moment while the stakes are driven in and the lower logs laid; then two logs go in between the stakes from above, and the stakes are tied together over them.
public class Stacking : Handwork
{
    const float Log = 0.33f, Shuts = 0.45f, Opens = 1; // a log's share of the work; s
    const float Half = 0.47f, Apart = 0.27f; // m: the stakes, and the hands on a log, from its middle
    static readonly Vector3 Stands = new(0, 0, -0.78f), Stoops = new(0, 1.3f, -0.62f); // the feet and the eyes before its outer side, in its own space

    /// The wall in pieces: what stands first, the two upper logs, the cords left and right.
    class Pieces { public Mesh low; public readonly Mesh[] logs = new Mesh[2], cords = new Mesh[2]; public readonly Vector3[] middle = new Vector3[2]; public readonly float[] thick = new float[2]; public Material[] skins; }
    static Pieces known;

    public static void Cut(GameObject wall)
    {
        if (known != null && known.low) return;
        var near = wall.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.EndsWith("LOD0"));
        if (!near || !near.sharedMesh.isReadable) return;
        var from = near.sharedMesh;
        var upright = wall.transform.worldToLocalMatrix * near.transform.localToWorldMatrix;
        var at = System.Array.ConvertAll(from.vertices, v => upright.MultiplyPoint3x4(v));
        var (root, size) = Weaving.Parts(at, from.triangles);
        var p = new Pieces { skins = near.GetComponent<MeshRenderer>().sharedMaterials };
        var logs = size.Where(s => s.Value.size.x > 1).OrderByDescending(s => s.Value.center.y).Take(2).Reverse().ToArray();
        if (logs.Length < 2) return;
        bool Cord(int part) => p.skins[part].name.Contains("cord");
        Mesh Of(System.Func<int, int, bool> mine) // of a part and a corner
        {
            var mesh = new Mesh { name = "Piece of the wall", vertices = at, normals = System.Array.ConvertAll(from.normals, n => upright.MultiplyVector(n).normalized), uv = from.uv, subMeshCount = from.subMeshCount };
            for (int s = 0; s < from.subMeshCount; s++)
            {
                var faces = from.GetTriangles(s);
                mesh.SetTriangles(Enumerable.Range(0, faces.Length / 3).Where(f => mine(s, faces[f * 3])).SelectMany(f => new[] { faces[f * 3], faces[f * 3 + 1], faces[f * 3 + 2] }).ToArray(), s);
            }
            mesh.RecalculateTangents();
            return mesh;
        }
        p.low = Of((s, v) => !Cord(s) && root(v) != root(logs[0].Key) && root(v) != root(logs[1].Key));
        for (int i = 0; i < 2; i++)
        {
            int own = root(logs[i].Key), side = i * 2 - 1;
            (p.logs[i], p.middle[i], p.thick[i]) = (Of((s, v) => !Cord(s) && root(v) == own), logs[i].Value.center, logs[i].Value.extents.y);
            p.cords[i] = Of((s, v) => Cord(s) && at[v].x * side > 0);
        }
        known = p;
    }

    public static bool Can(Making making, Camper camper) => known != null && known.low && !camper.Seated && making.TryGetComponent<ReflectorWall>(out var wall) && wall.Site() is { } site && Free(site, making.transform);

    /// Room for who stands there.
    static bool Free(Transform site, Transform self)
    {
        var feet = site.TransformPoint(Stands);
        foreach (var hit in Physics.OverlapCapsule(feet + Vector3.up * 0.5f, feet + Vector3.up * 1.4f, 0.2f, ~0, QueryTriggerInteraction.Ignore)) if (hit is not TerrainCollider && hit.transform != self && !hit.transform.IsChildOf(self)) return false;
        return true;
    }

    readonly Walker walker;
    readonly CharacterController body;
    readonly Transform self, site, fingers, low;
    readonly Transform[] logs = new Transform[2], cords = new Transform[2];
    readonly HandHold[,] onLog = new HandHold[2, 2];
    readonly HandHold onCord, onEnd;
    readonly Transform end;
    readonly Lids lids;
    readonly Vector3 feet;
    readonly Making making;
    float gone, up, aside;
    int laid;

    public Stacking(Making making, Camper camper) : base(making, camper)
    {
        this.making = making;
        (self, walker, body, site) = (making.transform, making.GetComponent<Walker>(), making.GetComponent<CharacterController>(), making.GetComponent<ReflectorWall>().Site());
        feet = site.TransformPoint(Stands);
        feet.y = camper.ground.SampleHeight(feet) + camper.ground.transform.position.y;
        root.SetPositionAndRotation(site.position, site.rotation);
        Transform Piece(string name, Mesh mesh)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            part.SetParent(root, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = known.skins;
            part.gameObject.SetActive(false);
            return part;
        }
        low = Piece("Lower logs", known.low);
        for (int i = 0; i < 2; i++)
        {
            (logs[i], cords[i]) = (Piece("Log", known.logs[i]), Piece("Cord", known.cords[i]));
            // Each fist from above and from the body's side: below it there is the next log.
            for (int side = 0; side < 2; side++) onLog[i, side] = new HandHold(logs[i], known.middle[i] + Vector3.right * (Apart * (side * 2 - 1)), side == 0 ? Vector3.right : Vector3.left, new Vector3(0, 0.8f, -0.6f), known.thick[i]) { Tucked = true };
        }
        fingers = new GameObject("Cord in the fingers").transform; fingers.SetParent(root, false);
        end = new GameObject("End of the cord").transform; end.SetParent(root, false);
        var cord = Skin(new Color(0.34f, 0.25f, 0.165f), 0.05f);
        var hangs = new Vector3[12];
        for (int i = 0; i < hangs.Length; i++) { float k = i / 11f; hangs[i] = new Vector3(0.02f * Mathf.Sin(k * 2.2f), 0.012f * Mathf.Sin(k * 5) - 0.16f * k * k, -0.01f * k); }
        Part("Loose cord", Tube.Along(hangs, _ => 0.003f, 5), cord).SetParent(fingers, false);
        fingers.gameObject.SetActive(false);
        (onCord, onEnd) = (HandHold.Pinch(fingers, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1)), HandHold.Pinch(end, Vector3.zero, HandHold.Ahead(-1), HandHold.ThumbSide(-1)));
        lids = new GameObject("Lids").AddComponent<Lids>();
        lids.transform.SetParent(root, false);
        walker.Seated = true;
        body.enabled = false;
    }

    /// The eyes shut, and open before the half-built wall.
    public override bool Comes(float dt)
    {
        gone += dt;
        lids.Shut = gone < Shuts ? Ease(0, Shuts * 0.8f, gone) : 1 - Ease(Shuts + 0.1f, Opens, gone);
        if (gone < Shuts) return false;
        if (!low.gameObject.activeSelf)
        {
            low.gameObject.SetActive(true);
            self.position = feet;
            up = 1;
        }
        Eyes(dt, 1);
        return gone > Opens;
    }

    void Eyes(float dt, float quick)
    {
        eye.localPosition = Vector3.Lerp(Vector3.up * Camper.Standing, self.InverseTransformPoint(site.TransformPoint(Stoops + Vector3.right * aside)), Mathf.SmoothStep(0, 1, up));
        walker.Toward(site.TransformPoint(aside * 1.4f, 0.66f, 0) - eye.position, quick);
    }

    public override void Show(float dt, float t, float length)
    {
        lids.Shut = 0;
        float u = t / length;
        aside = Mathf.Lerp(aside, u < 2 * Log ? 0 : u < 1 - (0.5f - Log) ? -0.2f : 0.2f, 1 - Mathf.Exp(-6 * dt));
        Eyes(dt, 1 - Mathf.Exp(-6 * dt));
        if (u < 2 * Log)
        {
            int i = u < Log ? 0 : 1;
            float f = u / Log - i;
            var log = logs[i];
            if (!log.gameObject.activeSelf) { log.gameObject.SetActive(true); if (i == 1) logs[0].localPosition = Vector3.zero; }
            // Up before the body, over the tips of the stakes, and down between them; it sinks a little into its bed at the end.
            float lift = Ease(0, 0.34f, f), over = Ease(0.3f, 0.52f, f), down = Ease(0.52f, 0.72f, f);
            var off = Vector3.Lerp(Vector3.Lerp(new Vector3(0.14f, -0.28f, -0.5f), new Vector3(0.05f, 0.27f + 0.09f * (1 - i), -0.22f), lift), new Vector3(0, 0.25f + 0.09f * (1 - i), 0), over);
            off = Vector3.Lerp(off, Vector3.zero, down);
            var turn = Quaternion.Euler(25 * (1 - lift), 5 * (1 - over) * (1 - 2 * i), 4 * (1 - down) * (1 - 2 * i));
            log.SetLocalPositionAndRotation(off + known.middle[i] - turn * known.middle[i], turn); // about its own middle
            if (f > 0.7f && laid == i) { laid++; making.Lay(); }
            float let = Ease(0.76f, 0.95f, f);
            for (int side = 0; side < 2; side++) onLog[i, side].Closed = 1 - let;
            if (let < 1) (camper.Held[0], camper.Held[1]) = (onLog[i, 0], onLog[i, 1]);
            return;
        }
        logs[1].SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        // Left, then right: one hand keeps the cord's end on the log, the other goes round the two tips with the rest.
        float n = (u - 2 * Log) / (0.5f - Log);
        int which = n < 1 ? 0 : 1;
        float g = Mathf.Min(n - which, 1), a = g * 2.5f * 2 * Mathf.PI;
        if (!fingers.gameObject.activeSelf) fingers.gameObject.SetActive(true);
        if (g > 0.35f && !cords[which].gameObject.activeSelf) cords[which].gameObject.SetActive(true);
        var tip = new Vector3((which * 2 - 1) * Half, known.middle[1].y + known.thick[1] + 0.012f, known.middle[1].z);
        fingers.SetPositionAndRotation(site.TransformPoint(tip + new Vector3(0.055f * Mathf.Cos(a), 0.035f, 0.115f * Mathf.Sin(a))), site.rotation);
        end.SetPositionAndRotation(site.TransformPoint(tip + new Vector3(-0.05f, 0.012f, -0.05f)), site.rotation);
        (camper.Held[0], camper.Held[1]) = (onEnd, onCord);
    }

    /// The whole of it stands now (Gear.Made): a look at it from there.
    public override bool After(float dt, float t)
    {
        if (low.gameObject.activeSelf) foreach (Transform part in root) if (part != lids.transform) part.gameObject.SetActive(false);
        aside = Mathf.Lerp(aside, 0, 1 - Mathf.Exp(-5 * dt));
        Eyes(dt, 1 - Mathf.Exp(-6 * dt));
        return t < 1.1f;
    }

    public override bool Leaves(float dt)
    {
        up = Mathf.MoveTowards(up, 0, dt / 0.7f);
        eye.localPosition = Vector3.Lerp(Vector3.up * Camper.Standing, self.InverseTransformPoint(site.TransformPoint(Stoops)), Mathf.SmoothStep(0, 1, up));
        if (up > 0) return true;
        walker.Seated = false;
        body.enabled = true;
        return false;
    }
}
