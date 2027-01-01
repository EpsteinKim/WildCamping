using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// What one has before the eye at an hour, always the same six: the lake from the bank with a fish on, the sleeve near, the float on the water near; the shallows at one's feet, the same aslant along the shore; the hand before the log wall.
/// In Logs/hands/<n>. One of these names in Logs/hands/what.txt a run.
public static partial class HandsCheck
{
    static void HourNoon() => HourSix("noon", 12, false);
    static void HourCloud() => HourSix("overcast", 12, true);
    static void HourDusk() => HourSix("dusk", 19.5f, false);
    static void HourLamp() => HourSix("lamp", 23.5f, false);
    static void HourSix(string name, float hour, bool cloud) => Run(() =>
    {
        (Wide, High, Columns) = (960, 540, 3);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        double clock = GlassesHour(hour, cloud);
        if (hour > 20) { Hour(hour); Object.FindAnyObjectByType<Day>().Show(clock); Settle(cam, player); }
        Hooked(0.4f, 5, 0.8f, 5, "붕어"); Step(0.5f);
        cam.transform.localRotation = Quaternion.Euler(16, 0, 0);
        Seen();
        var bobber = Of<Transform>(angler, "bobber");
        var sleeve = Of<Arm[]>(hands, "arms").SelectMany(a => a.GetComponentsInChildren<Renderer>()).Where(r => r.name == "sleeve" && r.enabled).OrderBy(r => (r.bounds.center - cam.transform.position).sqrMagnitude).First();
        Shot(cam.transform.position, sleeve.bounds.center, 32);
        Shot(cam.transform.position, bobber.position, 5);
        var block = new MaterialPropertyBlock(); sleeve.GetPropertyBlock(block);
        float O(string f) => System.Convert.ToSingle(typeof(Bounce).GetField(f, Own | System.Reflection.BindingFlags.Static).GetValue(player.GetComponent<Bounce>()));
        var sky = RenderSettings.ambientProbe; var ways = new[] { Vector3.up, Vector3.back }; var got = new Color[2]; sky.Evaluate(ways, got);
        Debug.Log($"HOUR {name}: sun {Mathf.Asin(Day.ToSun(clock).y) * Mathf.Rad2Deg:0.0} deg, raise {Day.Raise:0.0}, opened {O("opened"):0.000}, share {O("shared"):0.000}, sky up {got[0]} aside {got[1]}, sleeve {sleeve.sharedMaterial.GetColor("_BaseColor")} lit SHAg {block.GetVector("unity_SHAg")} SHAr {block.GetVector("unity_SHAr")} SHAb {block.GetVector("unity_SHAb")}; float {string.Join(", ", bobber.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial && r.sharedMaterial.HasProperty("_EmissiveColor")).Select(r => r.sharedMaterial.name + " " + r.sharedMaterial.GetColor("_BaseColor") + " glow " + r.sharedMaterial.GetColor("_EmissiveColor")))}");
        typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.None); Step(0.2f); Call(angler, "NewRig");
        cam.transform.localRotation = Quaternion.Euler(50, 0, 0); Seen();
        cam.transform.localRotation = Quaternion.Euler(14, 55, 0); Seen();
        bool night = hour > 19;
        if (night) Kindled();
        var wall = player.AddComponent<ReflectorWall>(); Set(wall, "camper", camper); Call(wall, "PutUp");
        var way = Vector3.ProjectOnPlane(Of<GameObject>(wall, "wall").transform.position - camper.fire.transform.position, Vector3.up).normalized;
        var at = camper.fire.transform.position - way * 1.5f; at.y = Ground(at);
        player.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way)); Physics.SyncTransforms();
        Object.FindAnyObjectByType<Day>().Show(clock); Settle(cam, player);
        cam.transform.localRotation = Quaternion.Euler(16, 0, 0);
        Step(0.5f); Seen();
        Sheet("hour-" + name);
        (Wide, High, Columns) = (800, 600, 4);
    });
}
