using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// The open box of old boards beside the bench, and in it whatever there is of the stuffs made at the bench (Stuff): a thing lies there while there is one of it. In no built world: it is put down when the camp wakes, after the bench.
public class StuffBox : MonoBehaviour
{
    // Tools/make_stuffbox.py: each with the box's own origin.
    static readonly (Food food, string model)[] Things = { (Food.Cord, "stuff_cord"), (Food.Resin, "stuff_resin"), (Food.Coal, "stuff_coal"), (Food.Oil, "stuff_oil"), (Food.Leather, "stuff_leather") };

    Camper camper;
    Transform box;
    readonly GameObject[] lies = new GameObject[Things.Length];

    public void Begin(Camper owner)
    {
        camper = owner;
        var spots = FindObjectsByType<CampSpot>(FindObjectsSortMode.None);
        if (box || System.Array.Find(spots, s => s.kind == CampSpot.Kind.Bench) is not { } bench || !Resources.Load<GameObject>("stuffbox")) return;
        var looks = Looks();
        box = Lay("stuffbox", null, looks, 0.12f, 0.04f, 0.008f).transform;
        box.name = "Box of stuffs";
        box.GetComponentsInChildren<MeshRenderer>().First(r => r.name.EndsWith("LOD0")).shadowCastingMode = ShadowCastingMode.On;
        for (int i = 0; i < Things.Length; i++) lies[i] = Lay(Things[i].model, box, looks, 0.035f, 0.006f);
        Place(bench.transform, spots);
        var solid = box.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (new(0, 0.08f, 0), new(0.36f, 0.16f, 0.24f));
        Stuff.Changed += Show;
        Show();
    }
    void OnDestroy() => Stuff.Changed -= Show;

    void Show() { for (int i = 0; i < lies.Length; i++) lies[i].SetActive(Stuff.Have(Things[i].food) > 0); }

    /// A model of the game's own Resources in the camp's materials; its LODs are shown down to these heights on the screen, none with a shadow.
    public static GameObject Lay(string model, Transform parent, Dictionary<string, Material> looks, params float[] until)
    {
        var thing = Instantiate(Resources.Load<GameObject>(model), parent, false);
        var parts = thing.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray();
        foreach (var r in parts)
        {
            r.sharedMaterials = r.sharedMaterials.Select(m => looks.TryGetValue(m.name.Split(' ', '.')[0], out var own) ? own : m).ToArray();
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        var lods = thing.TryGetComponent<LODGroup>(out var had) ? had : thing.AddComponent<LODGroup>();
        lods.SetLODs(parts.Select((r, i) => new LOD(until[i], new Renderer[] { r })).ToArray());
        return thing;
    }

    /// At arm's length from the bench on the side with more room, turned to whoever stands before it: out of the way from the fire to the tent, and off the spot where a trap is laid down (Trap).
    void Place(Transform bench, CampSpot[] spots)
    {
        Vector3 fire = camper.fire.transform.position, stands = bench.position - bench.forward * 1.2f;
        var others = spots.Where(s => s.kind is not (CampSpot.Kind.Bench or CampSpot.Kind.Fire or CampSpot.Kind.Boat)).Select(s => s.transform.position).Append(fire + new Vector3(0.9f, 0, -0.6f)).ToArray();
        var bed = System.Array.Find(spots, s => s.kind == CampSpot.Kind.Bed);
        static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;
        (Vector3 at, Quaternion turn, float good) best = (bench.position + bench.right * 0.55f, bench.rotation * Quaternion.Euler(0, 180, 0), float.NegativeInfinity);
        foreach (int side in new[] { -1, 1 })
            foreach (float away in new[] { 0.5f, 0.6f, 0.7f })
                foreach (float back in new[] { 0, 0.15f, 0.3f })
                {
                    var at = bench.position + bench.right * (side * away) - bench.forward * back;
                    at.y = camper.ground.SampleHeight(at) + camper.ground.transform.position.y;
                    var turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(stands - at, Vector3.up));
                    if (Physics.CheckBox(at + Vector3.up * 0.25f, new Vector3(0.2f, 0.14f, 0.14f), turn, ~0, QueryTriggerInteraction.Ignore)) continue;
                    float room = others.Min(o => Flat(o - at));
                    if (bed) { var way = bed.transform.position - fire; float k = Mathf.Clamp01(Vector3.Dot(at - fire, way) / way.sqrMagnitude); room = Mathf.Min(room, Flat(at - fire - way * k)); }
                    if (Mathf.Min(room, 1) - 0.4f * away is var good && good > best.good) best = (at, turn, good);
                }
        var land = camper.ground;
        var q = land.transform.InverseTransformPoint(best.at);
        var up = land.terrainData.GetInterpolatedNormal(q.x / land.terrainData.size.x, q.z / land.terrainData.size.z);
        box.SetPositionAndRotation(best.at, Quaternion.FromToRotation(Vector3.up, up) * best.turn);
    }

    /// The materials that stand in the camp, by the names the makers in Tools give their slots.
    public static Dictionary<string, Material> Camp() => FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).SelectMany(r => r.sharedMaterials).Where(m => m && (m.name.StartsWith("camp_") || m.name.StartsWith("boat_")))
        .GroupBy(m => m.name.Split(' ')[0]).ToDictionary(g => g.Key.StartsWith("camp_") ? g.Key[5..] : g.Key, g => g.First());

    /// Those of the box: the camp's own, and copies of the stool's wood with another picture and colour, or none.
    static Dictionary<string, Material> Looks()
    {
        var looks = Camp();
        if (!looks.TryGetValue("stool", out var stool)) return looks;
        void Copy(string name, string picture, Color tint, float smooth = 0)
        {
            var m = new Material(stool) { name = "stuff " + name };
            looks.TryGetValue(picture ?? "", out var from);
            foreach (var map in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" }) m.SetTexture(map, from ? from.GetTexture(map) : null);
            m.SetColor("_BaseColor", tint.gamma); // told as light, as Tools/make_stuffbox.py has them; SetColor takes them for a screen's colours: the resin was as red as meat
            if (!from) foreach (var (key, value) in new[] { ("_MetallicRemapMin", 0), ("_MetallicRemapMax", 0), ("_SmoothnessRemapMin", smooth), ("_SmoothnessRemapMax", smooth), ("_Thickness", 0.3f) }) m.SetFloat(key, value); // 0.3: Wet.hlsl leaves it dry
            looks[name] = m;
        }
        Copy("charcoal", "pole", new(0.075f, 0.075f, 0.08f)); // the grain of the wood is still in it
        Copy("rind", "log", new(2.1f, 1.95f, 1.8f)); // a chip of dry bark, off the wet trunk
        Copy("iron", null, new(0.045f, 0.032f, 0.026f), 0.35f);
        Copy("resin", null, new(0.34f, 0.092f, 0.008f), 0.92f);
        Copy("resin_dry", null, new(0.42f, 0.27f, 0.13f), 0.2f);
        Copy("suede", null, new(0.15f, 0.082f, 0.045f), 0.12f); // the flesh side of the hide, the inside of the bark
        Copy("bottle", null, new(0.04f, 0.05f, 0.009f), 0.92f); // full of oil: nothing shows through
        if (looks.TryGetValue("boat_oar", out var oar)) looks["oar"] = oar; // its leather
        return looks;
    }
}
