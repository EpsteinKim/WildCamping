using System.Linq;
using UnityEditor;
using UnityEngine;

/// The pole for drying fish by the fire, and the fish without bones that hang on it. CampLifeBuilder.Add calls it.
public static class RackBuilder
{
    const string World = "Assets/World/";

    internal static void Add(GameObject player, Terrain ground)
    {
        var camp = CampBuilder.camp;
        if (camp.Find("Fish rack") is { } old) Object.DestroyImmediate(old.gameObject);
        float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
        Physics.SyncTransforms();
        // Where the smoke goes (Wind.Heading), across the fire from the lake, so that the way to the water stays free; its broad side to the fire.
        Quaternion Faces(Vector3 p) => Quaternion.LookRotation(Vector3.ProjectOnPlane(camp.position - p, Vector3.up));
        var at = (from off in new[] { -17, -12, -22, -7, -2, 3, 70, 80, -75, -90, 95 } from away in new[] { 3f, 2.8f, 3.2f, 3.5f, 2.5f } let turn = Wind.Heading + off select camp.position + Quaternion.Euler(0, -turn, 0) * Vector3.right * away)
            .First(p => !Physics.CheckBox(new Vector3(p.x, Ground(p) + 1.05f, p.z), new Vector3(1, 0.75f, 0.45f), Faces(p)));
        at.y = Ground(at);
        var rack = ((GameObject)PrefabUtility.InstantiatePrefab(CampBuilder.Model("fishrack", false))).transform;
        rack.name = "Fish rack";
        rack.SetParent(camp);
        rack.SetPositionAndRotation(at, Faces(at));
        rack.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Dry;
        void Stands(Vector3 middle, float long_, int along) { var c = rack.gameObject.AddComponent<CapsuleCollider>(); (c.center, c.radius, c.height, c.direction) = (middle, 0.03f, long_, along); }
        Stands(new Vector3(0, Drying.Bar, 0), 1.74f, 0);
        // Looked at anywhere where fish would hang, it is meant.
        var room = rack.gameObject.AddComponent<BoxCollider>();
        (room.center, room.size) = (new Vector3(0, 1.12f, 0), new Vector3(1.1f, 0.5f, 0.03f));
        foreach (float x in new[] { -0.61f, 0.61f }) Stands(new Vector3(x, 0.7f, 0), 1.6f, 1);

        var drying = player.GetComponent<Drying>() ?? player.AddComponent<Drying>();
        (drying.rack, drying.cord) = (rack, Twine());
        var fish = player.GetComponent<Angler>().fishes;
        (drying.near, drying.far) = (fish.Select(f => Boneless(f, 1)).ToArray(), fish.Select(f => Boneless(f, 2)).ToArray());
        drying.dried = fish.SelectMany(Pictures).ToArray();
        Debug.Log($"FISH RACK {at - camp.position} from the fire; bodies of {string.Join(", ", drying.near.Select(m => m.triangles.Length / 3))} and {string.Join(", ", drying.far.Select(m => m.triangles.Length / 3))} triangles");
    }

    /// The fish's pictures a day later (make_dryfish.py).
    static Texture2D[] Pictures(Fish of) => new[] { "d.jpg", "f.png", "n.jpg" }.Select(end => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Fish/dry_{of.name}_{end}")).ToArray();

    /// The camp's cord, but new and pale: dark, it was lost against tail and bark.
    static Material Twine()
    {
        var from = AssetDatabase.LoadAssetAtPath<Material>(World + "camp_cord.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(World + "twine.mat");
        if (m) m.CopyPropertiesFromMaterial(from); else AssetDatabase.CreateAsset(m = new Material(from), World + "twine.mat");
        m.SetColor("_BaseColor", from.GetColor("_BaseColor") * new Color(1.15f, 1.07f, 0.92f));
        EditorUtility.SetDirty(m);
        return m;
    }

    /// One of the fish's lighter models as it was made, one long with the snout at the origin, its materials kept apart.
    static Mesh Boneless(Fish prefab, int level)
    {
        var copy = Object.Instantiate(prefab);
        copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        copy.transform.localScale = Vector3.one;
        var skin = Drying.Looks(copy)[level];
        var mesh = new Mesh();
        skin.BakeMesh(mesh, true);
        var to = copy.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        mesh.vertices = mesh.vertices.Select(to.MultiplyPoint3x4).ToArray();
        mesh.normals = mesh.normals.Select(n => to.MultiplyVector(n).normalized).ToArray();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        Object.DestroyImmediate(copy.gameObject);
        return Keep(mesh, $"dry_{prefab.name}_{level}");
    }

    static Mesh Keep(Mesh mesh, string name)
    {
        string path = World + name + ".asset";
        mesh.name = name;
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    /// The dried fish that lies in the pouch: a small trout, 16 cm, lying on its flank.
    internal static GameObject Dried(Angler angler)
    {
        var of = angler.fishes[System.Array.IndexOf(Species.Models, Species.All[0].model)];
        var mesh = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Mesh>($"{World}dry_{of.name}_1.asset") ?? Boneless(of, 1)); // the checks put the tackle into a world older than the rack
        DryFish.Shape(mesh, mesh.vertices, mesh.normals, mesh.uv, of.round, 1);
        var turn = Matrix4x4.TRS(new Vector3(0, 0.006f, 0.08f), Quaternion.Euler(0, 0, 90), Vector3.one * 0.16f);
        mesh.vertices = mesh.vertices.Select(turn.MultiplyPoint3x4).ToArray();
        mesh.normals = mesh.normals.Select(n => turn.MultiplyVector(n).normalized).ToArray();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        Keep(mesh, "dried_fish");
        var skins = Drying.Looks(of)[1].sharedMaterials.Select((fresh, i) =>
        {
            string path = $"{World}dried_fish_{i}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) m.CopyPropertiesFromMaterial(fresh); else AssetDatabase.CreateAsset(m = new Material(fresh), path);
            m.shader = fresh.shader;
            m.renderQueue = fresh.renderQueue;
            DryFish.Skin(m, fresh, Color.white, 1, Pictures(of));
            EditorUtility.SetDirty(m);
            return m;
        }).ToArray();
        var go = new GameObject("dried_fish", typeof(MeshFilter), typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = skins;
        // What a bite lays bare, in the hand only (Nibbling, TornFish): the cut of the cooked white steak, dried to amber, with the folds of the skin as its fibres.
        var flesh = new GameObject("flesh", typeof(MeshFilter), typeof(MeshRenderer));
        flesh.transform.SetParent(go.transform, false);
        var raw = CampBuilder.Skin("dryflesh", "steak_white_cooked", new Color(0.84f, 0.71f, 0.55f), 0.2f);
        raw.SetTexture("_NormalMap", Pictures(of)[2]);
        raw.SetFloat("_DoubleSidedEnable", 1); raw.SetFloat("_DoubleSidedNormalMode", 1); // the shreds are flat
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(raw);
        flesh.GetComponent<MeshRenderer>().sharedMaterial = raw;
        flesh.SetActive(false);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, World + "dried_fish.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }
}
