using System;
using System.Linq;
using UnityEngine;

/// Baiting and the cup from the thermos as the player sees them at noon, a picture every 0.1 s, and for each what the wrists do: bend against the forearm in degrees and the wrist's speed (DAILY lines). Casting, winding and striking: `DeedsFloat`.
public static partial class HandsCheck
{
    static void DailyBait() => Run(() =>
    {
        (Wide, High, Columns) = (640, 360, 7);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Away();
        var baiting = player.GetComponent<Baiting>();
        baiting.Begin(Food.Worm);
        Daily("bait", 35, () => Chore(baiting, 0.1f));
        (Wide, High, Columns) = (800, 600, 4);
    });

    static void DailyTea()
    {
        BareStart(12);
        (Wide, High, Columns) = (640, 360, 7);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        CampLifeCheck.Burn();
        var pot = player.GetComponent<Kettle>().pot;
        pot.Sim.Fill(); pot.Hang(); pot.Sim.Add(Food.Berries); pot.Sim.temperature = 95;
        Stand(Hearth + new Vector3(-0.62f, 0, -0.66f), pot.transform.position + Vector3.up * 0.1f); Play(0.5f);
        player.GetComponent<Flask>().Use(Spot(CampSpot.Kind.Flask)); Play(1); Play(3.2f, thermos: true);
        Stand(Hearth + new Vector3(-3, 0, -2), Hearth + new Vector3(-40, -4, -20)); Play(0.1f);
        int frame = 0;
        Daily("tea", 56, () => { frame++; BarePlayed(0.1f, frame == 36); }, () => Play(1 / 60f, thermos: true));
        (Wide, High, Columns) = (800, 600, 4);
    }

    static void Daily(string name, int frames, Action step, Action first = null)
    {
        first?.Invoke();
        var was = new Vector3[2];
        for (int i = 0; i < frames; i++)
        {
            step();
            Seen(Eyes);
            string line = $"DAILY {name} {(i + 1) * 0.1f:0.0}";
            var arms = UnityEngine.Object.FindObjectsByType<Arm>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(a => a.name).ToArray();
            for (int a = 0; a < arms.Length && a < 2; a++)
            {
                if (!arms[a].gameObject.activeInHierarchy) continue;
                Transform Bone(string n) => arms[a].GetComponentsInChildren<Transform>(true).First(t => t.name == n);
                var (fore, hand) = (Bone("fore"), Bone("hand"));
                var at = cam.transform.InverseTransformPoint(hand.position);
                line += $"  {arms[a].name} bent {Vector3.Angle(hand.position - fore.position, Bone("middle_1").position - hand.position):0} at {at.x:0.00} {at.y:0.00} {at.z:0.00} {(at - was[a]).magnitude * 10:0.00} m/s";
                was[a] = at;
            }
            Debug.Log(line);
        }
        Sheet("daily-" + name);
    }
}
