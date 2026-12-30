using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Gives the camp its uses: foraging, the pot and its crane, the flask, the bed, chopping and the carried lantern.
/// Call it after CampBuilder, WildlifeBuilder and SoundBuilder.
public static class CampLifeBuilder
{
    /// Pieces of our own fish for the stew (Tools/make_chunks.py): their skin is the fish's own material, their cut faces the steak picture.
    internal static (GameObject[], GameObject[], GameObject[], GameObject[]) Chunks()
    {
        GameObject One(string name, string fish)
        {
            var prefab = CampBuilder.Model(name, false);
            var skin = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Fish/{fish}.mat");
            if (!skin) return prefab;
            var open = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
            foreach (var r in open.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name.Contains("steak") ? m : skin).ToArray(); // the import may order them either way
            PrefabUtility.SaveAsPrefabAsset(open, AssetDatabase.GetAssetPath(prefab));
            PrefabUtility.UnloadPrefabContents(open);
            return prefab;
        }
        return (new[] { One("chunk_trout_mid", "trout"), One("chunk_trout_tail", "trout") },
            new[] { One("chunk_trout_mid_cooked", "trout"), One("chunk_trout_tail_cooked", "trout") },
            new[] { One("chunk_crucian_mid", "crucian") }, new[] { One("chunk_crucian_mid_cooked", "crucian") });
    }

    /// The box of matches and one match with its flame, out of sight until the fire is lit.
    internal static void Matchbox(GameObject player, Transform camp)
    {
        Transform One(string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(camp, false);
            var model = ((GameObject)PrefabUtility.InstantiatePrefab(CampBuilder.Model(name, false))).transform;
            model.SetParent(root, false);
            model.localRotation = Quaternion.Euler(0, 180, 0); // Blender's +y comes in as -z
            root.gameObject.SetActive(false);
            return root;
        }
        var matches = player.AddComponent<Matches>();
        (matches.box, matches.match) = (One("matchbox"), One("match"));
        foreach (var r in matches.match.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; // 2 mm

        var (sheet, look) = Tongue();
        var flame = new GameObject("Match flame", typeof(MeshFilter), typeof(MeshRenderer));
        flame.transform.SetParent(matches.match, false);
        flame.GetComponent<MeshFilter>().sharedMesh = sheet;
        var shown = flame.GetComponent<MeshRenderer>();
        (shown.sharedMaterial, shown.shadowCastingMode) = (look, ShadowCastingMode.Off);
        matches.flame = flame.transform;
        matches.glow = CampBuilder.CookLight(flame.transform);
        matches.glow.name = "Match light";
        matches.glow.transform.localPosition = new Vector3(0, 0.6f, 0);
        matches.glow.enabled = true;
        flame.SetActive(false);
    }

    /// The small flame of a match and of the lantern: an upright sheet, its lower edge at 0, that its owner turns to the eye.
    internal static (Mesh sheet, Material look) Tongue()
    {
        const string path = "Assets/World/camp_matchflame.mat";
        var look = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!look) AssetDatabase.CreateAsset(look = new Material(Shader.Find("HDRP/Unlit")), path);
        look.SetColor("_UnlitColor", Color.black);
        look.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/matchflame_d.png"));
        look.SetFloat("_UseEmissiveIntensity", 0);
        look.SetColor("_EmissiveColor", new Color(1, 0.92f, 0.85f) * 4);
        look.SetFloat("_EmissiveExposureWeight", 0); // the same to an eye used to the sun and to the night, or it is a white ball in the dark
        look.SetFloat("_SurfaceType", 1);
        look.SetFloat("_BlendMode", 1);
        look.SetFloat("_DoubleSidedEnable", 1);
        look.SetFloat("_EnableFogOnTransparent", 0);
        HDMaterial.ValidateMaterial(look);
        var sheet = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/World/camp_matchflame.asset");
        if (!sheet)
        {
            sheet = new Mesh { vertices = new Vector3[] { new(-0.5f, 0), new(0.5f, 0), new(-0.5f, 1), new(0.5f, 1) }, uv = new Vector2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
            sheet.RecalculateBounds();
            AssetDatabase.CreateAsset(sheet, "Assets/World/camp_matchflame.asset");
        }
        return (sheet, look);
    }

    /// Six rounds as somebody tipped them there: three and two, their ends not flush, and one that rolled away. Stacked three, two, one and all flush they looked like tins in a shop.
    internal static void Lay(Transform rounds)
    {
        (float x, float y, float z, float yaw)[] at = { (-0.228f, 0.1f, 0.035f, 5), (0, 0.1f, -0.05f, -4), (0.226f, 0.1f, 0.02f, 7), (-0.112f, 0.287f, -0.035f, -7), (0.112f, 0.286f, 0.055f, 4), (0.52f, 0.1f, 0.09f, 58) };
        for (int i = 0; i < at.Length; i++) rounds.GetChild(i).SetLocalPositionAndRotation(new Vector3(at[i].x, at[i].y, at[i].z), Quaternion.Euler(0, i % 2 * 180 + at[i].yaw, 47 * i));
    }

    public static void Add(GameObject player, Terrain ground)
    {
        var camp = CampBuilder.camp = GameObject.Find("Camp").transform;
        CampBuilder.land = ground;
        var hearth = CampBuilder.hearth = camp.position;
        var fire = camp.GetComponentInChildren<Campfire>();
        Transform Named(string name) => camp.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
        Transform Of(Transform parent, GameObject model, Vector3 at = default, float scale = 1)
        {
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(model)).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localScale = Vector3.one * scale;
            return t;
        }
        GameObject Bare(string name) => CampBuilder.Model(name, false);
        void Spot(Transform what, CampSpot.Kind kind) => what.gameObject.AddComponent<CampSpot>().kind = kind;
        // Set up before the parts wake, because the Campers of a running scene look for their Chores.
        var pouch = player.AddComponent<Pouch>();
        Forks(player);

        // The pot on its crane.
        var crane = Of(camp, Bare("crane"));
        bool mirrored = crane.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.center.x < 0;
        crane.SetPositionAndRotation(hearth, Quaternion.Euler(0, -125 + (mirrored ? 180 : 0), 0));
        var way = Quaternion.Euler(0, -125, 0) * Vector3.right;
        var post = new GameObject("Post").AddComponent<CapsuleCollider>();
        post.transform.SetParent(crane, false);
        post.transform.position = CampBuilder.OnGround(hearth + way * 0.86f) + Vector3.up * 0.45f;
        (post.radius, post.height) = (0.05f, 1);
        // Stones hold the pole's foot (1.87 m out, 7 cm thick with its slope): a big one behind it, one on either side, and one over it that rests on all of them.
        Weight(4, 2, 0, 0.42f, 40, 0, -0.05f);
        Weight(9, 1.74f, 0.15f, 0.25f, 110, 0, -0.04f);
        Weight(2, 1.71f, -0.145f, 0.22f, 200, 0, -0.03f);
        Weight(4, 1.82f, 0.02f, 0.29f, 155, 14, 0.075f);
        void Weight(int rock, float along, float aside, float wide, float yaw, float lean, float low) // low: its lowest point over the ground
        {
            var stone = Of(camp, AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{rock}_look.prefab"));
            var mesh = stone.GetComponentInChildren<MeshFilter>();
            stone.localScale = Vector3.one * (wide / Mathf.Max(mesh.sharedMesh.bounds.size.x, mesh.sharedMesh.bounds.size.z));
            var foot = CampBuilder.OnGround(hearth + way * along + Vector3.Cross(Vector3.up, way) * aside);
            stone.SetPositionAndRotation(foot, Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, way)) * Quaternion.Euler(0, yaw, 0));
            stone.position += Vector3.up * (foot.y + low - mesh.sharedMesh.vertices.Min(v => mesh.transform.TransformPoint(v).y));
            // None needs the look of a boulder seen from beside it (9,000 triangles); the small ones are gone, with their shadows, from 15 m.
            var group = stone.GetComponentInChildren<LODGroup>();
            var looks = group.GetLODs();
            foreach (var r in looks[0].renderers) r.enabled = false;
            if (wide < 0.3f) looks[^1].screenRelativeTransitionHeight = wide / (2 * 15 * Mathf.Tan(32.5f * Mathf.Deg2Rad));
            group.SetLODs(looks.Skip(1).ToArray());
        }

        var pot = Named("camp_pot").gameObject.AddComponent<Pot>();
        Spot(pot.transform, CampSpot.Kind.Pot);
        pot.fire = fire;
        pot.hanger = Of(crane, Bare("hanger"), new Vector3(0, 0.9f, 0));
        pot.bail = Of(pot.transform, Bare("bail"), new Vector3(0, 0.128f, 0));
        pot.broth = Of(pot.transform, Bare("broth")).GetComponentInChildren<Renderer>();
        pot.broth.transform.localScale = Vector3.one * 0.1015f;
        pot.broth.shadowCastingMode = ShadowCastingMode.Off; // a liquid lets the light through to the floor
        pot.steam = CampBuilder.Particles("Pot steam", pot.transform, 2.4f, 0.55f, 0.09f, 0.42f, 0.06f);
        pot.steam.transform.localPosition = Vector3.up * 0.13f;
        pot.bits = new[] { Bare("slice"), Bare("berries_loose"), Bare("garlic_loose"), null, Bare("steak") };
        pot.steaks = new[] { Bare("steak"), Bare("steak_b"), Bare("steak_c") };
        (pot.chunks, pot.cookedChunks, pot.whiteChunks, pot.cookedWhiteChunks) = Chunks();
        pot.whiteSteak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_white_d.jpg");
        pot.cookedSteak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_cooked_d.jpg");
        pot.cookedWhiteSteak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Camp/steak_white_cooked_d.jpg");
        CampBuilder.Prop("lid", 1.22f, 78, 0);

        var water = CampBuilder.Asset("stream", "HDRP/Lit");
        water.SetColor("_BaseColor", new Color(0.8f, 0.85f, 0.85f, 0.4f));
        water.SetFloat("_Smoothness", 0.95f);
        HDMaterial.SetSurfaceType(water, true);
        HDMaterial.ValidateMaterial(water);
        Transform Stream(string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(camp);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = water;
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        var kettle = player.AddComponent<Kettle>();
        kettle.pot = pot;
        kettle.bowl = Of(camp, Bare("bowl"));
        kettle.spoon = Of(camp, Bare("spoon"));
        kettle.stream = Stream("Poured water");
        kettle.bowlBroth = Of(kettle.bowl, Bare("broth")).GetComponentInChildren<Renderer>();
        kettle.bowl.gameObject.SetActive(false);
        kettle.spoon.gameObject.SetActive(false);

        // The flask.
        var flask = player.AddComponent<Flask>();
        flask.standing = Named("camp_thermos").gameObject;
        Spot(flask.standing.transform, CampSpot.Kind.Flask);
        flask.flask = Of(camp, CampBuilder.Model("thermos")); // the same prefab as the one that stands there, so it keeps its collider
        foreach (var c in flask.flask.GetComponentsInChildren<Collider>()) c.enabled = false;
        flask.cup = Of(camp, Bare("cup"));
        Of(camp, Bare("cup")).SetPositionAndRotation(CampBuilder.OnGround(hearth + new Vector3(0.12f, 0, -1.12f)), Quaternion.Euler(0, 40, 0)); // another, left by the seat
        flask.stream = Stream("Poured tea");
        flask.tea = Of(flask.cup, Bare("broth")).GetComponentInChildren<Renderer>();
        flask.steam = CampBuilder.Particles("Cup steam", camp, 1.5f, 0.3f, 0.025f, 0.13f, 0.015f);
        flask.flask.gameObject.SetActive(false);
        flask.cup.gameObject.SetActive(false);

        Matchbox(player, camp);

        pouch.cloth = Of(camp, Bare("cloth"));
        (pouch.wide, pouch.folded, pouch.strap) = (Of(camp, Bare("cloth_wide")), Of(camp, Bare("cloth_folded")), BoatBuilder.Strap(camp));
        foreach (var t in new[] { pouch.cloth, pouch.wide, pouch.folded }) t.gameObject.SetActive(false);
        pouch.shapes = new[] { Bare("porcini_1"), Bare("berries"), Bare("garlic_bunch"), Bare("bundle") };

        // The bed.
        var sleeper = player.AddComponent<Sleeper>();
        sleeper.bag = Named("camp_bag");
        Spot(sleeper.bag, CampSpot.Kind.Bed);
        Spot(Named("camp_tarp"), CampSpot.Kind.Bed); // its walls hide the bag from most sides
        var look = sleeper.bag.GetComponentInChildren<MeshRenderer>();
        int part = System.Array.FindIndex(look.sharedMaterials, m => m.name.EndsWith("pillow"));
        var head = sleeper.bag.InverseTransformPoint(look.transform.TransformPoint(look.GetComponent<MeshFilter>().sharedMesh.GetSubMesh(part).bounds.center));
        sleeper.pillow = head + Vector3.up * 0.2f;

        // Chopping: a stack of rounds by the block, and room on the pile.
        var chopper = player.AddComponent<Chopper>();
        chopper.hatchet = Named("camp_hatchet");
        // The lowest point of the standing hatchet is its edge; the rest of it leans towards the handle.
        var axe = chopper.hatchet.GetComponentInChildren<MeshFilter>();
        var low = axe.sharedMesh.vertices.Select(axe.transform.TransformPoint).OrderBy(v => v.y).First();
        chopper.edge = chopper.hatchet.InverseTransformPoint(low);
        var lean = axe.GetComponent<Renderer>().bounds.center - low;
        chopper.handle = Mathf.Atan2(lean.x, lean.z) * Mathf.Rad2Deg;
        chopper.block = Named("Chopping block");
        chopper.woodpile = Named("Woodpile");
        chopper.round = CampBuilder.Model("round");
        chopper.half = CampBuilder.Model("half");
        chopper.pouch = pouch;
        chopper.rounds = new GameObject("Rounds").transform;
        chopper.rounds.SetParent(camp);
        var by = CampBuilder.OnGround(chopper.block.position + Quaternion.Euler(0, 40, 0) * new Vector3(0.75f, 0, 0.35f));
        chopper.rounds.SetPositionAndRotation(by, CampBuilder.Tilt(by, 70, 1));
        Spot(chopper.rounds, CampSpot.Kind.Block);
        for (int i = 0; i < 6; i++) Of(chopper.rounds, chopper.round, Vector3.zero);
        Lay(chopper.rounds);
        for (int i = 10; i < chopper.woodpile.childCount; i++) chopper.woodpile.GetChild(i).gameObject.SetActive(false);

        var lantern = player.AddComponent<Lantern>();
        lantern.lantern = Named("camp_lantern");
        lantern.flame = lantern.lantern.GetComponentInChildren<Light>(true);

        var beam = new GameObject("Lantern beam");
        beam.transform.SetParent(lantern.flame.transform, false);
        var more = beam.AddHDLight(LightType.Point);
        more.affectsVolumetric = false; // it is not where the flame is seen
        more.SetRange(16);
        more.shapeRadius = 0.03f;
        lantern.beam = beam.GetComponent<Light>();
        lantern.beam.lightUnit = LightUnit.Candela;
        lantern.beam.useColorTemperature = true;
        lantern.beam.colorTemperature = Lantern.Kelvin;
        lantern.beam.enabled = false;

        var forage = player.AddComponent<Forage>();
        (forage.log, forage.logTurn, forage.slab) = (PlacesBuilder.Log, PlacesBuilder.LogTurn, PlacesBuilder.Slab);
        forage.ground = ground;
        forage.pouch = pouch;
        forage.mushrooms = new[] { Bare("porcini_0"), Bare("porcini_1") };
        forage.garlics = new[] { Bare("garlic_0"), Bare("garlic_1") };
        forage.twigs = new[] { Twig("branch_0"), Twig("branch_1") };
        forage.bush = Bare("bilberry");
        forage.berries = Bare("bilberries");

        var warmth = player.AddComponent<Warmth>();
        warmth.vapour = CampBuilder.Particles("Breath", player.transform, 1.5f, 0.12f, 0.05f, 0.34f, 0.015f);

        var sounds = new GameObject("Chore sounds").AddComponent<ChoreSounds>();
        sounds.player = player;
        sounds.bubbling = SoundBuilder.Clip("Camp/sizzle");
        sounds.hiss = SoundBuilder.Clip("Camp/lantern");
        sounds.thread = SoundBuilder.Clip("Camp/thread");
        sounds.leaves = sounds.rustles = SoundBuilder.Takes("Steps/grass");
        sounds.needles = SoundBuilder.Takes("Steps/forest");
        sounds.snaps = SoundBuilder.Takes("Fishing/snap");
        sounds.picks = SoundBuilder.Takes("Camp/pick");
        sounds.knocks = SoundBuilder.Takes("Camp/log");
        sounds.plops = SoundBuilder.Takes("Fishing/plop");
        sounds.pours = SoundBuilder.Takes("Steps/water");
        sounds.sips = SoundBuilder.Takes("Fishing/nibble");
        sounds.cloths = SoundBuilder.Takes("Camp/sit");
        sounds.clicks = SoundBuilder.Takes("Camp/turn");
        Debug.Log($"CAMP LIFE ADDED pillow {sleeper.pillow} crane mirrored {mirrored}, its foot on ground {CampBuilder.OnGround(hearth + way * 1.87f).y - hearth.y:0.000} over the hearth");
        RackBuilder.Add(player, ground); // last, where nothing else stands
    }

    /// Models that lie in a hand, a pot or on another thing and stop nobody.
    internal static bool Loose(string name) => name is "crane" or "hanger" or "bail" or "broth" or "bowl" or "spoon" or "cup" or "cloth";

    /// Fallen twigs: the fire's kindling has a collider that the forest floor does not need.
    static GameObject Twig(string name)
    {
        var copy = (GameObject)PrefabUtility.InstantiatePrefab(CampBuilder.Model(name));
        PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Object.DestroyImmediate(copy.GetComponent<Collider>());
        var made = PrefabUtility.SaveAsPrefabAsset(copy, "Assets/World/camp_twig_" + name[^1] + ".prefab");
        Object.DestroyImmediate(copy);
        return made;
    }

    /// The rests for a waiting rod: what one is peeled from at the fire, and what stands in the bank.
    internal static void Forks(GameObject player)
    {
        var bark = (ModelImporter)AssetImporter.GetAtPath("Assets/Art/Camp/rodfork_bark.fbx");
        if (!bark.isReadable) { bark.isReadable = true; bark.SaveAndReimport(); } // Making takes it off a strip at a time
        var rests = player.AddComponent<Rests>();
        (rests.fork, rests.bark, rests.strip) = (CampBuilder.Model("rodfork", false), CampBuilder.Model("rodfork_bark", false), CampBuilder.Model("barkstrip", false));
        rests.grey = PlacesBuilder.Twig();
    }
}
