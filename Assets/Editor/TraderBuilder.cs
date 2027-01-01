using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The trader's boat, drawn up on the camp's shore with the bow to the land: the traveller's own hull again, with the cargo of Tools/make_trader.py in it.
/// Call after BoatBuilder, LiesBuilder and BoulderBuilder, whose things it keeps clear of, and before GuideBuilder.
public static class TraderBuilder
{
    const string Art = "Assets/Art/Places/", World = "Assets/World/";

    public static void Add(GameObject player, Terrain ground)
    {
        var fire = GameObject.Find("Campfire").transform.position;
        var own = GameObject.Find("Boat").transform;
        var (edge, sea) = Berth(ground, fire, own.position, GameObject.Find("Stringer") is { } cords ? cords.transform.position : null);
        var middle = edge + sea * 2.3f; // the bow just on the pebbles, as BoatBuilder.Lie has the other

        var boat = new GameObject("Trader's boat");
        boat.transform.SetPositionAndRotation(new Vector3(middle.x, 0, middle.y), Quaternion.LookRotation(new Vector3(-sea.x, 0, -sea.y)));
        // The hull with its levels, its solid and the lid that keeps the lake out, as BoatBuilder has made them.
        var hull = Object.Instantiate(own.Find("boat").gameObject, boat.transform);
        hull.name = "boat";
        hull.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Skin("trader", "trader_n.jpg");
        Skin("trader_man", "trader_man_n.png");
        var cargo = BoatBuilder.Model(Art + "trader_cargo.fbx", boat.transform, n => World + n switch { "tarp" => "camp_tarp.mat", "blanket" => "camp_blanket.mat", _ => "trader.mat" });
        BoatBuilder.Lods(cargo, 0.35f, 0.1f, 0.012f);
        foreach (var r in cargo.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.EndsWith("LOD0"))) r.shadowCastingMode = ShadowCastingMode.Off; // farther off the hull's shadow is all one sees
        // Its oars, shipped along the thwarts with the blades to the bow: the traveller's own once more.
        foreach (int side in new[] { -1, 1 })
        {
            var oar = Object.Instantiate(own.Find("Left oar").gameObject, boat.transform);
            oar.name = "oar";
            oar.transform.SetLocalPositionAndRotation(new Vector3(side * 0.46f, 0.24f, -1), Quaternion.LookRotation(new Vector3(-side * 0.06f, 0.015f, 1)) * Quaternion.Euler(0, 0, 86));
        }
        // By itself, not in the cargo's levels: it swings about the pole.
        var flag = cargo.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "trader_flag");
        flag.transform.SetParent(boat.transform, true);
        flag.shadowCastingMode = ShadowCastingMode.Off;
        // The trader on the stern thwart (Tools/make_trader_person.py): three levels on three bones, which Trader moves; no clips.
        var man = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "trader_man.fbx"), boat.transform);
        man.name = "trader_man";
        if (man.TryGetComponent<LODGroup>(out var auto)) Object.DestroyImmediate(auto);
        if (man.TryGetComponent<Animator>(out var still)) Object.DestroyImmediate(still);
        var levels = man.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).ToArray();
        foreach (var r in levels) (r.sharedMaterials, r.shadowCastingMode) = (new[] { AssetDatabase.LoadAssetAtPath<Material>(World + "trader_man.mat") }, r == levels[2] ? ShadowCastingMode.Off : ShadowCastingMode.On);
        var group = man.AddComponent<LODGroup>();
        group.SetLODs(levels.Zip(new[] { 0.28f, 0.08f, 0.008f }, (r, until) => new LOD(until, new Renderer[] { r })).ToArray());
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        boat.AddComponent<CampSpot>().kind = CampSpot.Kind.Trade;

        if (!player.TryGetComponent(out Trader trader)) trader = player.AddComponent<Trader>();
        Transform Bone(string name) => man.GetComponentsInChildren<Transform>().First(t => t.name == name);
        (trader.chest, trader.head) = (Bone("chest"), Bone("head"));
        (trader.boat, trader.flag, trader.bell) = (boat.transform, flag.transform, SoundBuilder.Takes("Boat/bell"));
        var bounce = Object.FindAnyObjectByType<Bounce>();
        bounce.props = bounce.props.Where(r => r).Concat(boat.GetComponentsInChildren<Renderer>().Where(r => r == flag || r.name.Contains("_LOD"))).ToArray();
        EditorUtility.SetDirty(bounce);
        Debug.Log($"TRADER ADDED at {middle}, {(new Vector2(fire.x, fire.z) - edge).magnitude:0.0} m from the fire, {(new Vector2(own.position.x, own.position.z) - middle).magnitude:0.0} m from the boat");
    }

    /// Where the waterline is nearest to the fire, and the way out into the lake there: not beside the other boat or the stake with the fish, and where no stone lies under the keel.
    static (Vector2 at, Vector2 sea) Berth(Terrain ground, Vector3 fire, Vector3 own, Vector3? stake)
    {
        float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
        var data = ground.terrainData;
        var stones = data.treeInstances.Select(t => Vector3.Scale(t.position, data.size) + ground.transform.position).Select(p => new Vector2(p.x, p.z)).Where(p => (p - new Vector2(fire.x, fire.z)).sqrMagnitude < 60 * 60).ToArray();
        Physics.SyncTransforms();
        (Vector2 at, Vector2 sea) best = default;
        float least = float.MaxValue;
        for (float dz = -16; dz <= 16; dz += 0.5f)
        {
            var p = new Vector2(fire.x - 3, fire.z + dz);
            for (int i = 0; i < 400 && Y(p) > 0; i++) p.x -= 0.1f;
            const float d = 2;
            var sea = new Vector2(Y(p - new Vector2(d, 0)) - Y(p + new Vector2(d, 0)), Y(p - new Vector2(0, d)) - Y(p + new Vector2(0, d))).normalized;
            if (Y(p) > 0 || sea == Vector2.zero || Y(p + sea * 3.5f) > -0.2f) continue; // no water, or too thin for the stern
            Vector2 middle = p + sea * 2.3f, side = new(-sea.y, sea.x);
            if ((middle - new Vector2(own.x, own.z)).magnitude < 5.5f || stake is { } s && (middle - new Vector2(s.x, s.z)).magnitude < 5) continue;
            float cost = (p - new Vector2(fire.x, fire.z)).magnitude + 1.5f * stones.Count(q => Mathf.Abs(Vector2.Dot(q - middle, sea)) < 2.3f && Mathf.Abs(Vector2.Dot(q - middle, side)) < 1.1f);
            cost += 6 * Physics.OverlapBox(new Vector3(middle.x, 0.4f, middle.y), new Vector3(1, 0.5f, 2.2f), Quaternion.LookRotation(new Vector3(sea.x, 0, sea.y)), ~0, QueryTriggerInteraction.Ignore).Count(c => c is not TerrainCollider);
            if (cost < least) (least, best) = (cost, (p, sea));
        }
        if (least == float.MaxValue) throw new System.Exception("no berth for the trader's boat");
        return best;
    }

    static void Skin(string name, string normals)
    {
        T Picture<T>(string file, System.Action<TextureImporter> set) where T : Texture
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + file);
            set(importer);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<T>(Art + file);
        }
        var m = AssetDatabase.LoadAssetAtPath<Material>(World + name + ".mat");
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), World + name + ".mat");
        else m.shader = Shader.Find("HDRP/Lit");
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + "_d.jpg"));
        m.SetTexture("_NormalMap", Picture<Texture2D>(normals, i => i.textureType = TextureImporterType.NormalMap));
        m.SetTexture("_MaskMap", Picture<Texture2D>(name + "_m.png", i => i.sRGBTexture = false));
        m.SetFloat("_Thickness", 0.45f); // the mark by which Wet.hlsl takes back the raised sky after sunset, as from the hull: at dusk his dark trousers were paler than the thwart
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find("WildCamping/Wet"); // made after RainBuilder has given it to all others
        EditorUtility.SetDirty(m);
    }
}
