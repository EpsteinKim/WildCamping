using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// `disgorge`: a small crucian on a worm with the hook deep (Swallowed), let go with bare fingers; the disgorger made at the bench with the keys; the same fish again with it. The seconds of each. Pictures disgorge-bare-<s>, disgorge-row, disgorge-row-pad, disgorge-hands-<s>, disgorge-with-<s>.jpg.
/// `disgorge2` goes on from its save: tool and catches are still there.
public static partial class CampLifePlay
{
    partial class Runner
    {
        static int DeepLetGo => Angler.Catches.Count(c => c.released && Swallowed.Deep(c));

        IEnumerator Disgorge()
        {
            var (day, angler, bench, making) = (FindAnyObjectByType<Day>(), On<Angler>(), On<Workbench>(), On<Making>());
            var (shore, water) = Beach();
            var (stand, round) = AtBench();
            if (shore == Vector3.zero || stand == Vector3.zero) yield break;
            void Set(string field, object value) => typeof(Angler).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, value);
            int clear = Enumerable.Range(2, 40).FirstOrDefault(d => Weather.At(d * 24 + 9) is var w && w.Rain <= 0 && w.Cloud < 0.15f);
            // The rule is left alone: of the minutes after `hours` the first one it says yes to.
            Catch Swallows(Catch c) { while (!Swallowed.Deep(c)) c.hours += 1 / 60.0; return c; }
            // Two were let go the day before; the one of this stage is the third, after which the tool can be made.
            foreach (int hour in new[] { 8, 17 }) Angler.Catches.Add(Swallows(new Catch { kind = "붕어", kg = 0.2f, hours = (clear - 1) * 24 + hour, where = "동쪽 물가", reach = Beats.Shore, by = "bait:" + (int)Food.Worm, released = true }));

            var took = new List<float>();
            IEnumerator Freed(string name)
            {
                yield return Go(shore, water); yield return Wait(4);
                angler.bot = true;
                if (angler.Way != Tackle.Float) { angler.Change(Tackle.Float); yield return Wait(1.6f); }
                angler.PutOn(Food.Worm); yield return Wait(1);
                for (int tries = 0; tries < 4 && angler.Sim.Fish != FishState.Hooked; tries++)
                {
                    if (angler.Sim.LineLength < 1.2f)
                    {
                        angler.Hold = true;
                        for (float t0 = Time.realtimeSinceStartup; Of<float>(angler, "load") < 1.0f && Time.realtimeSinceStartup - t0 < 4; ) yield return null;
                        angler.Hold = false; yield return Wait(4);
                    }
                    Set("wait", 1000f); // no other fish comes
                    var bait = angler.Sim.FloatPosition;
                    if (!angler.Meet(Species.Of("붕어"), 0.25f, 4, bait + new Vector3(1.5f, -0.9f, 0))) { Log($"      no crucian can come: {angler.Sim.Fish}, line {angler.Sim.LineLength:0.0} m"); yield return Wait(2); continue; }
                    for (float t = 0; angler.Sim.Fish != FishState.Taking && t < 40; t += Time.deltaTime) yield return null;
                    yield return Wait(0.4f);
                    angler.Hold = true; yield return null; yield return null; angler.Hold = false; yield return Wait(0.3f);
                }
                for (float t = 0; angler.Sim.Fish == FishState.Hooked && t < 60; t += Time.deltaTime) { angler.Reel = angler.Sim.Tension < 5; yield return null; }
                angler.Reel = false;
                Expect(angler.Sim.Fish == FishState.Landed, $"{name}: landed, {angler.Sim.Fish}");
                if (angler.Sim.Fish != FishState.Landed) yield break;
                var c = Angler.Catches[^1];
                double was = c.hours;
                Angler.Catches[^1] = c = Swallows(c);
                Log($"{name}: {c.kind} {c.kg:0.00} kg by {c.by}, its hour moved on {(c.hours - was) * 60:0} minutes to a deep one");
                yield return Wait(2.4f);
                // A step into the water, as in `catch`.
                var into = shore;
                for (float step = 0; step < 6 && Ground(into) > -0.15f; step += 0.2f) into = shore + (water - shore).normalized * step;
                for (float gone = 1; gone < Vector3.Distance(shore, into); gone++) yield return Go(Vector3.MoveTowards(shore, into, gone), water);
                yield return Go(into, water); yield return Wait(1);
                angler.Reel = true; yield return null; yield return null; angler.Reel = false;
                for (float t = 0; !angler.Kneeling && t < 2; t += Time.deltaTime) yield return null;
                Expect(angler.Kneeling, $"{name}: kneels to let it go");
                float begun = Of<float>(angler, "clock"), off = 0, next = 0.8f;
                bool why = false;
                float Since() => Of<float>(angler, "clock") - begun; // the angler's own clock, which slow frames hold back
                while (angler.Kneeling && Since() < 20)
                {
                    if (off == 0 && Of<bool>(angler, "unhooked")) off = Since();
                    if (off == 0 && Since() > 2.5f) why |= Of<float>(FindAnyObjectByType<Hint>(), "taught") > 0.9f && Of<string>(FindAnyObjectByType<Hint>(), "lesson").StartsWith("바늘이 깊이"); // to be read on the screen, not only told
                    if (Since() >= next && (off == 0 || Since() < off + 0.8f)) { next = Since() + 0.3f; yield return Shot($"disgorge-{name}-{Since():00.0}"); }
                    yield return null;
                }
                took.Add(off);
                Expect(why == (name == "bare"), $"{name}: the words on the deep hook stand there while the fingers feel for it: {why}");
                Expect(off > 0 && !angler.Kneeling, $"{name}: the hook is out after {off:0.0} s, up again after {Since():0.0} s, stick {angler.Stick:0.00} m");
                yield return Wait(1);
                angler.bot = false;
            }

            day.Show(clear * 24 + 9); yield return Wait(4);
            yield return Freed("bare");
            Expect(DeepLetGo == 3, $"{DeepLetGo} let go that had it deep");

            On<Pouch>().Put(Food.Twigs); On<Pouch>().Put(Food.Oil); // twigs are carried, oil stands at the bench
            yield return Row(stand, round, "Disgorger", Recipes.Group.Bait);
            if (!bench.Open) yield break;
            yield return Wait(0.5f); yield return Shot("disgorge-row");
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.DpadLeft)); yield return Wait(0.2f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.3f);
            yield return Shot("disgorge-row-pad");
            yield return Press(Key.LeftShift); // as in BagPlay
            InputSystem.RemoveDevice(pad); yield return Wait(0.3f);
            yield return Press(Key.E); yield return Wait(0.6f);
            Expect(!bench.Open && making.Busy, "the page closes and the hands begin");
            float soon = 0;
            for (float t = 0; making.Busy && t < 20; t += Time.deltaTime) { if (t >= soon) { soon += 1.5f; yield return Shot($"disgorge-hands-{t:00.0}"); } yield return null; }
            Expect(Gear.Level(Gear.Thing.Disgorger) == 1 && !making.Busy, $"made, step {Gear.Level(Gear.Thing.Disgorger)}");
            yield return Wait(2);

            yield return Freed("with");
            if (took.Count == 2) Expect(took[0] - took[1] > Swallowed.Fumbles - 0.5f, $"bare fingers {took[0]:0.0} s, with the disgorger {took[1]:0.0} s");
            Save.Write();
        }

        IEnumerator DisgorgeAgain()
        {
            Expect(Gear.Level(Gear.Thing.Disgorger) == 1, $"the disgorger is kept, step {Gear.Level(Gear.Thing.Disgorger)}");
            Expect(DeepLetGo == 4, $"{DeepLetGo} deep ones of {Angler.Catches.Count} catches");
            yield return Shot("disgorge2");
        }
    }
}
