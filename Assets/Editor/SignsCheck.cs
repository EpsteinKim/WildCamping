using System.IO;
using System.Linq;
using UnityEngine;

public static partial class HandsCheck
{
    /// `Signs`: what the surface shows of a hooked 0.4 kg crucian being reeled in, from the player's eye held still on where it was hooked: strips every 0.1 s over 2 s
    /// at 3.5, 6 and 10 m. One light a run, named in Logs/hands/signs.txt (noon, overcast, dusk, lamp; a second word tags the pictures). -> Logs/hands/<n>/signs-*.jpg
    static void Signs() => Run(() =>
    {
        var was = (Wide, High, Columns);
        (Wide, High, Columns) = (640, 360, 5);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var words = File.Exists("Logs/hands/signs.txt") ? File.ReadAllText("Logs/hands/signs.txt").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries) : new[] { "noon" };
        string light = words[0], tag = words.Length > 1 ? words[1] : "now";
        var (hour, cloud, lamp) = light switch { "overcast" => (12.0, 1f, false), "dusk" => (20.2, 0f, false), "lamp" => (23.5, 0f, true), _ => (12.0, 0f, false) };
        void Sky() { Object.FindAnyObjectByType<Day>().Show(hour); Weather.Now = new Weather.Sky { Cloud = cloud, Wind = 1 }; }
        var lantern = player.GetComponent<Lantern>();
        var life = Object.FindAnyObjectByType<Wildlife>();
        var drops = life.GetComponentsInChildren<ParticleSystem>(true).Where(p => p.transform.parent == null || !p.transform.parent.GetComponent<ParticleSystem>()).ToArray();
        void Go(float dt) { Sky(); Step(dt); life.Tick(dt); foreach (var d in drops) d.Simulate(dt, true, false, false); } // the rings and spray age as in play
        foreach (float far in new[] { 3.5f, 6f, 10f })
        {
            Sky();
            if (lamp) { lantern.lantern.position = player.transform.position + player.transform.forward * 1.2f + Vector3.up * 0.1f; Call(lantern, "Light", true); }
            Hooked(0.4f, far, 0.8f, 5, "붕어");
            Set(angler.Sim, "running", true); Set(angler.Sim, "timer", 0f); // let it run and turn as it will
            angler.Reel = true;
            for (float t = 0; t < 0.5f; t += Dt) Go(Dt);
            var spot = angler.Sim.FishPosition; spot.y = Of<float>(angler, "waterAt");
            var settled = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; panels.Add(settled);
            string row = "";
            for (int i = 0; i < 20; i++)
            {
                cam.transform.rotation = Quaternion.LookRotation(spot - cam.transform.position);
                Sky(); Shot(null, null, 60);
                row += $" [{i * 0.1f:0.0}s under {Of<float>(angler, "waterAt") - angler.Sim.FishPosition.y:0.00} N {angler.Sim.Tension:0.0} cut {angler.Cutting:0.0} flash {Of<Fish>(angler, "fish").Flash:0.00} off {Vector3.Distance(angler.Sim.FishPosition, player.transform.position):0.0} rings {Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterDecal>(FindObjectsSortMode.None).Count(d => d.isActiveAndEnabled)}]";
                for (float t = 0; t < 0.1f - 1e-4f; t += Dt) Go(Dt);
            }
            panels.Remove(settled); Object.DestroyImmediate(settled);
            var lake = Object.FindAnyObjectByType<UnityEngine.Rendering.HighDefinition.WaterSurface>();
            Debug.Log($"SIGNS {light} {far} m {tag}: sun {Weather.Now.Sun:0.00}, lake deformation {(lake ? lake.deformation : false)}, time {(lake ? lake.timeMultiplier : 0)}{row}");
            Sheet($"signs-{light}-{far:0.0}m-{tag}");
            angler.Reel = false;
            if (lamp) Call(lantern, "Light", false);
            typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.None);
            Step(0.3f);
        }
        (Wide, High, Columns) = was;
    });
}
