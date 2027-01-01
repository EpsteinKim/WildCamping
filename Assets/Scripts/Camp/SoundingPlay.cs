using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// `plumb`: the sounding lead (Sounding) from the boat at a clear noon: three soundings off the camp, by the key E, by the pad and by the key, a fourth stopped with E on its way down; then with the second step by night where it is over 10 m deep; ms a frame before and meanwhile; the page with the depth lines.
/// plumb-offer, plumb-<0..>, plumb-foot, plumb-pad, plumb-night-<0..>, plumb-page.jpg. `plumb2` goes on from its save: the lead, the soundings and the page are still there.
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator Plumb()
        {
            var (day, angler, rower, sounding) = (FindAnyObjectByType<Day>(), On<Angler>(), On<Rower>(), On<Sounding>());
            var boat = rower.boat;
            int clear = Enumerable.Range(1, 60).FirstOrDefault(d => Weather.At(d * 24 + 12) is var w && w.Rain <= 0 && w.Cloud < 0.15f);
            day.Show(clear * 24 + 12);
            Gear.Made(Gear.Thing.Plumb);
            float Deep(Vector3 p) => -Ground(p);
            Vector3 first = new(963, 0, 107), second = new(975, 0, 92), third = new(966, 0, 78);
            var deep = Enumerable.Range(0, 60 * 90).Select(i => new Vector3(840 + i % 60 * 3, 0, 20 + i / 60 * 3)).Where(p => Deep(p) is > 11 and < 18).OrderBy(p => (p - first).sqrMagnitude).First();

            IEnumerator Over(Vector3 place)
            {
                for (int i = 0; i < 2; i++) { boat.Sim.Put(place + boat.transform.right * 0.9f, boat.Sim.Yaw); yield return Wait(0.5f); }
                angler.bot = angler.Reel = true;
                for (float t = 0; !rower.Loose && t < 40; t += Time.deltaTime) { angler.Reel = t % 6 < 4; yield return null; } // wound in, and time for the last of it to come to rest
                angler.bot = angler.Reel = false;
                Look(boat.transform.TransformPoint(0.05f, 0.02f, 0.34f)); yield return Wait(0.3f);
                Expect(sounding.Over(), $"the lead can be taken, over {Deep(place):0.0} m: aboard {rower.Aboard}, oars {rower.Busy}, line in {rower.Loose} ({angler.Sim.LineLength:0.00} m, {angler.Sim.Fish}, kneeling {angler.Kneeling}, fighting {angler.Fighting}), hands full {On<Walker>().HandsFull}");
            }
            IEnumerator Frames(string what, float seconds)
            {
                var ms = new System.Collections.Generic.List<float>();
                for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) { yield return null; ms.Add(Time.unscaledDeltaTime * 1000); }
                Log($"{what}: {ms.Average():0.0} ms a frame, the longest {ms.Max():0.0}");
            }
            IEnumerator Done(int many, string how, string shot, float every = 0)
            {
                float begun = Time.time; int n = 0;
                while (sounding.Busy && Time.time - begun < 40) { if (every > 0) { yield return Shot($"{shot}-{n++:00}"); yield return Wait(every); } else yield return null; }
                Expect(!sounding.Busy && Beds.Sounded == many, $"{how}: {Beds.Sounded} noted in {Time.time - begun:0.0} s, the last {Beds.All.LastOrDefault()?.foot} {Beds.All.LastOrDefault()?.deep:0.0} m");
                yield return Wait(1);
            }

            boat.Crewed = true;
            boat.Lay(new Pose(first, Quaternion.Euler(0, 180, 0))); yield return Wait(5);
            Expect(rower.Aboard, "sits in the boat");
            if (rower.Busy) { yield return Press(Key.E); yield return Wait(2); }

            // One only looked at through the box: it must not come back from the save as a sounding. Well away from the others, or it is the same place as one of them (Beds.Apart).
            var seen = Enumerable.Range(0, 60 * 90).Select(i => new Vector3(840 + i % 60 * 3, 0, 20 + i / 60 * 3)).Where(p => Deep(p) is > 2 and < 6 && new[] { first, second, third, deep }.All(o => (p - o).sqrMagnitude > 400)).OrderBy(p => (p - first).sqrMagnitude).First();
            Beds.Note(seen.x, seen.z, Deep(seen), "자갈 바닥", null, 0, Save.Clock());

            yield return Over(first);
            yield return Shot("plumb-offer");
            yield return Frames("before", 3);
            yield return Press(Key.E);
            yield return Done(1, "by the key", "plumb", 0.6f);

            yield return Over(second);
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South)); yield return Wait(0.1f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.2f);
            yield return Frames("with the line in the hands", 6);
            yield return Done(2, "by the pad", "plumb-pad");
            yield return Press(Key.LeftShift); // back to the keys first: a pad gone while in use makes the game wait (Frame, lost)
            InputSystem.RemoveDevice(pad);

            yield return Over(third); yield return Press(Key.E); yield return Done(3, "the third", "");
            yield return Over(deep); yield return Press(Key.E);
            for (float t = 0; !sounding.Offer(null).Contains("그만") && t < 10; t += Time.deltaTime) yield return null; // offered from the first second the line runs
            yield return Wait(1); yield return Press(Key.E); yield return Done(3, "stopped after 2 s of running line", "");
            Expect(Beds.All.Count == 4, $"{Beds.All.Count} places so far, one of them through the box only");

            Gear.Made(Gear.Thing.Plumb);
            day.Show(clear * 24 + 23.5f); yield return Wait(4);
            yield return Over(deep); yield return Press(Key.E); yield return Done(4, "by night with the long line", "plumb-night", 2.5f);
            day.Show(clear * 24 + 36); yield return Wait(2);
            yield return SeenPage("plumb-page");
            Save.Write();
        }

        IEnumerator PlumbAgain()
        {
            Expect(Gear.Level(Gear.Thing.Plumb) == 2 && On<Rower>().boat.transform.Find("Sounding lead"), $"the lead stands in the boat, step {Gear.Level(Gear.Thing.Plumb)}");
            Expect(Beds.Sounded == 4 && Beds.All.Count == 5, $"{Beds.Sounded} soundings kept of {Beds.All.Count} places: {string.Join("; ", Beds.All.Select(b => $"{b.foot} {b.deep:0.0} m"))}");
            yield return SeenPage("plumb2-page");
        }
    }
}
