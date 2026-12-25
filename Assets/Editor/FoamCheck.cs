using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class HandsCheck
{
    /// `Scum`: a trout on the hook 5 cm down, led in over the foam lane, then the arms as a masu is let go: the lane as it lies, and as it parts (FoamLane).
    static void Scum() => Run(() =>
    {
        Object.DestroyImmediate(GameObject.Find("Foam lane"));
        LiesBuilder.FoamAgain(ground, new Vector2(player.transform.position.x, player.transform.position.z)); // however old the saved scene is
        var lane = Object.FindAnyObjectByType<FoamLane>();
        // The lane creeps along the shore: seen here when it is thickest before the hands and over the fish.
        var filter = lane.GetComponent<MeshFilter>();
        var whole = filter.sharedMesh;
        var picture = (Texture2D)lane.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseColorMap");
        var before = player.transform.position + player.transform.forward * 0.5f;
        var near = Enumerable.Range(0, whole.vertexCount).Where(i => (whole.vertices[i] - before).magnitude < 1.2f).Select(i => whole.uv[i].x + Time.time * 0.004f).ToArray();
        float Thick(float u) => near.Average(at => Enumerable.Range(0, 200).Average(i => picture.GetPixelBilinear(at + u + (i % 20 - 10) * 0.004f, 0.2f + i / 20 * 0.06f).a));
        float shift = Enumerable.Range(0, 48).Select(i => i / 48f).OrderBy(u => -Thick(u)).First();
        whole.uv = whole.uv.Select(u => u + Vector2.right * shift).ToArray();
        Call(lane, "OnEnable");
        void Parts(float seconds) { Set(lane, "shown", 1f); lane.Tick(0); for (float t = 0; t < seconds; t += Dt) lane.Tick(Dt); }

        var led = player.transform.position + player.transform.forward * 2.2f; led.y = -0.05f;
        cam.transform.localRotation = Quaternion.Euler(38, 0, 0);
        var fish = Object.Instantiate(Of<Fish[]>(angler, "shoal")[Array.IndexOf(Species.Models, Species.Of("무지개송어").model)], led, player.transform.rotation * Quaternion.Euler(0, 110, 0));
        fish.gameObject.SetActive(true);
        Parts(0); Seen(Eyes);
        typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.Hooked);
        typeof(FishingSim).GetProperty("FishPosition").SetValue(angler.Sim, led);
        Parts(1); Seen(Eyes);
        Object.DestroyImmediate(fish.gameObject);

        Step(1); Land("산천어", 0.2f); Step(3.3f);
        angler.Reel = true; Step(Dt); angler.Reel = false;
        Step(1.5f);
        var parted = filter.sharedMesh;
        filter.sharedMesh = whole; Seen(Eyes);
        filter.sharedMesh = parted; Parts(1); Seen(Eyes);
        Debug.Log($"SCUM {near.Length} rows near, {Thick(shift):0.00} thick; kneeling {angler.Kneeling}, wind {Wind.Force:0.0} m/s, player {player.transform.position}, fish {led}");
        Sheet("scum");
    });

    /// `Clear`: a masu held in the lake before it is let go, large, with the rings its moving makes: half a second apart, in the afternoon, and under a closed sky.
    static void Clear() => Holding(false);
    /// The same hand in a pool of the brook.
    static void Pool() => Holding(true);
    static void Holding(bool brook)
    {
        (Wide, High, Columns) = (1280, 800, 2);
        Run(() =>
        {
            Call(lane = Object.FindAnyObjectByType<FoamLane>(), "OnEnable");
            var life = Of<Wildlife>(angler, "life");
            life.water.decalRegionAnchor = cam.transform; // only play mode follows the camera by itself
            void Hold(float seconds) { for (float t = 0; t < seconds; t += Dt) { Step(Dt); life.Get<Rings>().Tick(Dt); } }
            if (brook)
            {
                Call(Object.FindAnyObjectByType<Stream>(), "Start");
                var (stand, ahead) = CampLifePlay.BrookBank(1, angler.SeenBed);
                player.transform.SetPositionAndRotation(stand, Quaternion.LookRotation(ahead));
                Physics.SyncTransforms();
                Settle(cam, player);
            }
            Step(1); Land("산천어", 0.2f); Step(3.3f);
            angler.Reel = true; Step(Dt); angler.Reel = false;
            Hold(3.2f); Seen(Eyes);
            // And with the head bent to where the sleeve goes in, which lies just below the first picture.
            void Down(float lens) => Shot(cam.transform.position, cam.transform.position + cam.transform.rotation * Quaternion.Euler(lens > 40 ? 14 : 22, lens > 40 ? 0 : -14, 0) * Vector3.forward, lens);
            Hold(0.5f); Down(Eyes); Down(24);
            Debug.Log($"CLEAR rings {Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.WaterDecal>().Length}, hand {angler.Cradle}");
            foreach (double hour in new[] { 898.0 })
            {
                Object.FindAnyObjectByType<Day>().Show(hour);
                if (brook) Call(Object.FindAnyObjectByType<Stream>(), "Light", true); // or the brook keeps the sun of before
                Settle(cam, player); if (hour > 24) Down(Eyes); else Seen(Eyes);
            }
            Sheet(brook ? "pool" : "clear");
        });
        (Wide, High, Columns) = (800, 600, 4);
    }
}
