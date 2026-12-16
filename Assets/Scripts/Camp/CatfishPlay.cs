using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// Stage `catfish` of `-campcheck`: fishes the lake by night until a catfish is on, lets one go, keeps one, roasts and boils it, and reads it back from the save.
public static partial class CampLifePlay
{
    partial class Runner
    {
        string Kind => Of<string>(On<Angler>(), "kind");

        /// Casts and reels until a catfish hangs on the line; other fish are kept.
        IEnumerator CatchCatfish(bool pictures)
        {
            var angler = On<Angler>();
            float begun = Time.time, hooked = 0, took = 0, deepest = 0, told = 0;
            int others = 0;
            var last = FishState.None;
            while (Time.time - begun < 1500)
            {
                var sim = angler.Sim;
                bool cat = Kind == Angler.Catfish;
                if (sim.Fish != last)
                {
                    if (cat && sim.Fish == FishState.Taking) { took = Time.time; deepest = 0; }
                    if (cat && sim.Fish == FishState.Hooked) hooked = Time.time;
                    last = sim.Fish;
                }
                // Slowly only while there is something to see.
                Time.timeScale = cat && sim.Fish is FishState.Taking or FishState.Hooked or FishState.Landed ? 1 : 3;
                if (sim.Fish == FishState.Landed)
                {
                    angler.Reel = false;
                    if (cat) { Log($"catfish {angler.CaughtKg:0.00} kg after {Time.time - begun:0} s and {others} other fish; fight {Time.time - hooked:0} s"); Time.timeScale = 1; yield break; }
                    others++;
                    yield return Wait(2); angler.Hold = true; yield return null; yield return null; angler.Hold = false; yield return Wait(1);
                    continue;
                }
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    angler.Reel = false; angler.Hold = true; yield return Wait(1.1f); angler.Hold = false; yield return Wait(5);
                    if (pictures) { pictures = false; Time.timeScale = 1; yield return Big("cat-0-waiting"); yield return Float("cat-0-float"); }
                    continue;
                }
                if (sim.Fish == FishState.Taking)
                {
                    if (cat && Time.time - told > 0.25f) { told = Time.time; Log($"  take {Time.time - took:0.00} s: float {sim.FloatPosition.y:0.00} m, mouth {sim.FishPosition.y:0.00} m"); }
                    if (!cat || Time.time - took > 1.5f) { if (cat) yield return Float("cat-1-take"); angler.Hold = true; yield return null; yield return null; angler.Hold = false; }
                }
                if (cat && sim.Fish == FishState.Hooked && Time.time - told > 5)
                {
                    told = Time.time;
                    Log($"  fight {Time.time - hooked:0} s: line {sim.LineLength:0.0} m, tension {sim.Tension:0.0} N, stamina {sim.Stamina:0.00}, depth {-sim.FishPosition.y:0.0} of {sim.Bottom:0.0} m");
                    if (Time.time - hooked is > 14 and < 20) yield return Shot("cat-2-fight");
                }
                angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || angler.Note.StartsWith("너무 얕");
                yield return null;
            }
            Time.timeScale = 1;
            Log("WRONG no catfish");
        }

        IEnumerator Round(float degrees)
        {
            for (float gone = 0; gone < 1; gone += Time.deltaTime / 3) { player.transform.Rotate(0, degrees * Time.deltaTime / 3, 0); yield return null; }
            yield return Wait(1);
        }

        /// The float through a long lens.
        IEnumerator Float(string name)
        {
            var cam = Camera.main;
            var (turn, wide) = (cam.transform.localRotation, cam.fieldOfView);
            bool walks = On<Walker>().enabled;
            On<Walker>().enabled = false;
            cam.transform.rotation = Quaternion.LookRotation(On<Angler>().Sim.FloatPosition - cam.transform.position);
            cam.fieldOfView = 9;
            yield return null; yield return null;
            yield return Shot(name);
            (cam.transform.localRotation, cam.fieldOfView) = (turn, wide);
            On<Walker>().enabled = walks;
        }

        IEnumerator Catfish()
        {
            var angler = On<Angler>();
            var camper = On<Camper>();
            var day = FindAnyObjectByType<Day>();
            day.Show(22.5);
            angler.bot = true;
            var edge = player.transform.position;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge, edge + new Vector3(-10, 1, 0));
            yield return CatchCatfish(true);
            yield return Wait(1.4f);
            yield return Big("cat-3-moon", 0.1f);

            // The same by the lantern's light, set down on the shore behind.
            var lantern = On<Lantern>();
            lantern.lantern.position = On(edge + new Vector3(0.75f, 0, 0.7f));
            lantern.GetType().GetMethod("Light", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(lantern, new object[] { true });
            yield return Round(150); // slowly, or the rod is taken for moved and the fish is gone
            yield return Big("cat-4-lantern", 1.5f);
            Camera.main.fieldOfView = 34;
            yield return Big("cat-5-head", 0.5f);
            Camera.main.fieldOfView = 60;
            yield return Round(-150);
            yield return Wait(0.5f);
            angler.Reel = true; yield return null; yield return null; angler.Reel = false;
            yield return Wait(1.9f); yield return Shot("cat-6-let-go-1");
            Expect(angler.Kneeling, "kneeling");
            yield return Wait(2.4f); yield return Shot("cat-6-let-go-2");
            while (angler.Kneeling) yield return null;
            Expect(Angler.Catches[^1] is { kind: Angler.Catfish, released: true }, "let go");

            int had = camper.FishInBag;
            yield return CatchCatfish(false);
            yield return Wait(1.5f);
            angler.Hold = true; yield return null; yield return null; angler.Hold = false; yield return Wait(0.5f);
            Expect(camper.FishInBag > had && !Angler.Catches[^1].released, "kept");

            // Only catfish in the bag from here on.
            while (camper.FishInBag > 0) camper.TakeFish();
            camper.GiveFish(1.1f, Angler.Catfish); camper.GiveFish(0.7f, Angler.Catfish); camper.GiveFish(0.5f, "무지개송어");
            int caught = Angler.Catches.Count;
            Save.Write(); Save.Continue(); yield return null;
            Expect(Angler.Catches.Count == caught && Angler.Catches[^1].kind == Angler.Catfish && camper.FishInBag == 3, "catches and bag read back");
            string slot = Path.Combine(Save.Folder, "save.json");
            Expect(File.ReadAllText(slot).Contains("bagKinds"), "kinds saved");
            string whole = File.ReadAllText(slot);
            File.WriteAllText(slot, whole.Replace("\"bagKinds\"", "\"unknown\"")); // as an older game wrote it
            Save.Continue(); yield return null;
            Expect(camper.FishInBag == 3 && camper.TakeFish().kind == "", "a save from before the catfish still gives the fish");
            File.WriteAllText(slot, whole);
            Save.Continue(); yield return null;

            var fire = FindAnyObjectByType<Campfire>();
            var pot = FindAnyObjectByType<Pot>();
            var hearth = fire.transform.position;
            fire.Light(); fire.Sim.Tick(60);
            yield return Go(hearth + new Vector3(0.9f, 0, 0.9f), hearth + Vector3.up * 0.4f);
            yield return Press(Key.E); yield return Wait(2);
            Expect(camper.Cooking != null, "catfish on the stick");
            yield return Big("cat-7-raw-on-stick", 0.5f);
            camper.Cooking?.Tick(60, 70, 70); yield return Big("cat-7-roasted", 0.5f);
            Look(hearth + new Vector3(-30, 0, -8)); yield return Wait(1);
            yield return Press(Key.E); yield return Wait(7);
            Expect(camper.HandsFree, "eaten");
            pot.Sim.Fill(); pot.Hang(); yield return Wait(1.5f); pot.Pass(200);
            yield return Go(hearth + new Vector3(-0.8f, 0, -0.9f), pot.transform.position + Vector3.up * 0.09f); yield return Wait(1);
            yield return Press(Key.E); yield return Wait(0.5f);
            Expect(pot.Sim.Has(Food.Fish) && pot.White, "catfish in the pot");
            pot.Pass(60);
            day.Show(24 + 11);
            while (fire.Sim.Lit) fire.Sim.Tick(30); // no flames before the lens
            On<Walker>().enabled = false; Camera.main.fieldOfView = 24;
            yield return Big("cat-8-pot", 0.5f);
            On<Walker>().enabled = true; Camera.main.fieldOfView = 60;

            day.Show(24 + 12);
            foreach (var (kind, kg) in new[] { ("피라미", 0.06f), ("무지개송어", 1.4f), ("곤들매기", 0.6f), (Angler.Old, 4.7f), (Angler.Old, 4.8f) }) Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = 29.4, where = "먼 물가", released = kind == Angler.Old || kind == "곤들매기" });
            yield return Go(hearth + new Vector3(-2, 0, -2), hearth + new Vector3(-30, 1, 0));
            yield return Press(Key.N); yield return Wait(2);
            yield return Big("cat-9-notebook", 1);
        }
    }
}
