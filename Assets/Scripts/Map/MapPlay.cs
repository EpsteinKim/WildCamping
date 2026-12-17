using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

/// The map in the built game: `Tools/check_polish.sh <name> map map2`. The first stage fills it and saves, the second takes the map out of that save, as if it came from before there was one.
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator Book(string name)
        {
            Hint.Say("");
            yield return Press(Key.N); yield return Wait(1.4f);
            for (int i = 0; i < Notebook.Spreads; i++) { yield return Press(Key.E); yield return Wait(0.7f); }
            yield return Wait(0.7f);
            if (!On<Notebook>().Body.gameObject.activeInHierarchy) Log("WRONG the book is not open");
            yield return Shot(name);
            yield return Press(Key.N); yield return Wait(0.3f);
            Expect(!On<Walker>().HandsFull, name + ": put away");
        }

        IEnumerator Map()
        {
            var map = On<SketchMap>();
            var home = player.transform.position;
            while (On<Walker>().HandsFull) yield return null; // the first sight of the lake, with nothing in the hands
            yield return Wait(0.5f);
            Expect(map.Chart.Visited("야영지") && map.Chart.Places.Count == 1, "at first only the camp");
            yield return Press(Key.N); yield return Wait(1.4f); yield return Shot("fish-spread");
            for (int i = 1; i < Notebook.Spreads; i++) { yield return Press(Key.E); yield return Wait(0.7f); }
            yield return Press(Key.E); yield return Wait(0.25f); yield return Shot("turning"); yield return Wait(1.2f); yield return Shot("map-1-empty");
            yield return Press(Key.N); yield return Wait(0.3f);
            Expect(!On<Walker>().HandsFull, "put away");

            // Glancing is not looking; the fall is seen over the lake from a little way south of the camp.
            var fall = new Vector3(Brook.Foot.x, Brook.Lip - 4, Brook.Foot.y);
            Vector3? spot = null;
            for (int i = 0; i < 900 && spot == null; i++)
            {
                var p = new Vector3(Mathf.Lerp(560, 1000, Pencil.Roll(i, 1)), 0, Mathf.Lerp(-420, 120, Pencil.Roll(i, 2)));
                if (Ground(p) is < 0.2f or > 12) continue;
                p.y = Ground(p) + 1.7f;
                var to = fall - p;
                if (!Physics.Raycast(p, to, to.magnitude - 25)) spot = p;
            }
            Expect(spot != null, $"the fall shows over the lake from {spot}");
            if (spot is { } there)
            {
                yield return Go(there, fall);
                Look(fall); yield return Wait(1.5f);
                Expect(!map.Chart.Seen("폭포"), "a glance is not enough");
                for (int i = 0; i < 8; i++) { Look(fall); yield return Wait(0.5f); }
                yield return Shot("looking-at-the-fall");
                Expect(map.Chart.Seen("폭포") && !map.Chart.Visited("폭포"), "seen from afar");
            }
            IEnumerator Along(params Vector2[] way)
            {
                On<Walker>().enabled = On<CharacterController>().enabled = false;
                for (int i = 1; i < way.Length; i++)
                    for (float t = 0, far = (way[i] - way[i - 1]).magnitude; t < far; t += 20)
                    {
                        var p = Vector2.Lerp(way[i - 1], way[i], t / far);
                        player.transform.position = new Vector3(p.x, Mathf.Max(0, Ground(new Vector3(p.x, 0, p.y))) + 0.05f, p.y);
                        map.Glance();
                        if ((int)(t / 20) % 4 == 0) yield return null;
                    }
                yield return Go(new Vector3(way[^1].x, 0, way[^1].y), Vector3.up * 2);
            }
            var camp = new Vector2(home.x, home.z);
            yield return Along(camp, camp + new Vector2(60, 150), Sites.Bay);
            yield return Book("map-2-first-day");
            FindAnyObjectByType<Day>().Show(38);
            yield return Along(Sites.Bay, new Vector2(1010, 800), Sites.Pass, Sites.Pond, Sites.Hut, Sites.Foot, Sites.Summit);
            FindAnyObjectByType<Day>().Show(57);
            yield return Along(Sites.Summit, Sites.Hut, camp, Brook.Mouth, new Vector2(Brook.Pool.x + Brook.Face.x * 12, Brook.Pool.z + Brook.Face.y * 12), Brook.Mouth, Island.Centre, new Vector2(-900, 0), new Vector2(-300, -500), camp);
            yield return Book("map-3-everywhere");
            foreach (var name in new[] { "야영지", "잠긴 나무", "바람 고개", "거울 못", "대피소", "북벽", "정상", "폭포", "섬" }) Expect(map.Chart.Visited(name), "been to " + name);
            yield return Wait(1.5f); // it is saved where one last stood on firm ground
            Save.Write();
            int land = map.Chart.Land.Count();
            Save.Continue(); yield return null;
            Expect(map.Chart.Land.Count() == land && map.Chart.Places.Count == 9, "the same after loading");
            string file = Path.Combine(Save.Folder, "save.json"), text = File.ReadAllText(file);
            Save.Close(); // or leaving would write it again
            var old = Regex.Replace(text, ",?\\s*\\{\\s*\"name\": \"map\",\\s*\"data\": \"(\\\\.|[^\"\\\\])*\"\\s*\\}", "");
            Expect(old.Length < text.Length - 1000, "the map taken out of the save");
            File.WriteAllText(file, old);
        }

        IEnumerator OldSave()
        {
            var map = On<SketchMap>();
            yield return Wait(5);
            Expect(map.Chart.Places.Count(p => p.visited) >= 7 && map.Chart.Places.Count(p => p.words == "") >= 6, $"an old save knows {string.Join(", ", map.Chart.Places.Select(p => p.name + " " + p.words))}");
            yield return Press(Key.N); yield return Wait(1);
            for (int i = 0; i < Notebook.Spreads; i++) { yield return Press(Key.E); yield return Wait(0.7f); }
            yield return Wait(0.7f);
            yield return Shot("map-4-old-save");
        }
    }
}
