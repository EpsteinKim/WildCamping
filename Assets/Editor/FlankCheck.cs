using System.Collections.Generic;
using UnityEngine;

public static partial class HandsCheck
{
    /// `Flank`: a hooked fish under the water turning, from the player's eye: each frame drawn with the flank's glint (Angler.Flashes) and without it, as a strip
    /// of 0.1 s round one turn. Clear noon at 3 m and at 6 m, overcast noon, dusk; a 0.4 kg crucian and a 2 kg trout. HANDS Flank -> Logs/hands/<n>/flank-*.jpg.
    static void Flank() => Run(() =>
    {
        var was = (Wide, High, Columns);
        (Wide, High, Columns) = (480, 300, 6);
        var fishes = new[] { ("붕어", 0.4f, 5f), ("무지개송어", 2f, 14f) };
        var skies = new[] { ("noon-3m", 12.0, 0f, 3f), ("noon-6m", 12.0, 0f, 6f), ("overcast-6m", 12.0, 1f, 6f), ("dusk-6m", 20.2, 0f, 6f) };
        foreach (var (kind, kg, strength) in fishes)
            foreach (var (tag, hour, cloud, far) in skies)
            {
                Weather.Now = new Weather.Sky { Cloud = cloud, Wind = 1 };
                Object.FindAnyObjectByType<Day>().Show(hour);
                Hooked(kg, far, 0.8f, strength, kind);
                var fish = Of<Fish>(angler, "fish");
                void Aim() { var d = fish.transform.position - cam.transform.position; cam.transform.rotation = Quaternion.LookRotation(d); }
                // Until it begins to turn: its flash rising past 0.3, within six seconds.
                float waited = 0, most = 0;
                for (; waited < 6 && fish.Flash < 0.3f; waited += Dt) Step(Dt);
                var before = new List<Texture2D>();
                string row = "";
                for (int i = 0; i < 6; i++)
                {
                    Aim();
                    var v = angler.Veiled;
                    Angler.Flashes = true; fish.Veil(v.hidden, v.murk, v.bottom, Mathf.Max(v.top, v.flank)); Shot(null, null, 60);
                    fish.Veil(v.hidden, v.murk, v.bottom, v.top); Shot(null, null, 60);
                    before.Add(panels[^1]); panels.RemoveAt(panels.Count - 1);
                    row += $" [{i * 0.1f:0.0}s flash {fish.Flash:0.00} hidden {v.hidden:0.00} top {v.top:0.00} glint {v.flank:0.00} under {Of<float>(angler, "waterAt") - fish.transform.position.y:0.00} m]";
                    most = Mathf.Max(most, v.flank);
                    for (float t = 0; t < 0.1f - 1e-4f; t += Dt) Step(Dt);
                }
                panels.AddRange(before); // the upper row with the glint, the lower without
                Debug.Log($"FLANK {kind} {kg} kg {tag}: waited {waited:0.0} s for a turn, largest glint {most:0.00}:{row}");
                Sheet($"flank-{(kg < 1 ? "small" : "big")}-{tag}");
                typeof(FishingSim).GetProperty("Fish").SetValue(angler.Sim, FishState.None); // off the hook, for the next
                Step(0.2f);
            }
        Angler.Flashes = true;
        (Wide, High, Columns) = was;
    });
}
