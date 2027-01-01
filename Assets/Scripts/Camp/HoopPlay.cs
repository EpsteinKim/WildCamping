using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// Stage `hoop`: the willow hoop floated with the pad and cast into, and the old float fetched with the line. `hoop2`: both as they were left.
public static partial class CampLifePlay
{
    partial class Runner
    {
        string heard = "";

        IEnumerator Hooping()
        {
            var (hoop, adrift, angler, guide) = (On<HoopAfloat>(), On<Adrift>(), On<Angler>(), On<Guide>());
            var day = FindAnyObjectByType<Day>();
            Hint.Shown += s => { if (s.Length > 0) { heard = s; Log("      said: " + s); } };
            day.Show(10 * 24 + 10.5); yield return Wait(1);
            Gear.Made(Gear.Thing.Hoop); guide.Hear(Goals.Hoop);
            Expect(hoop.Stake != null && guide.Where(Goals.Hoop) == hoop.Stake, "the stake stands and the guide knows it");
            if (hoop.Stake is not { } stake || !Bankside.Find(On<Camper>(), out _, out var over)) yield break;
            yield return Go(On(stake - over * 9 + Vector3.Cross(Vector3.up, over) * 3), stake + Vector3.up * 0.5f); yield return Wait(1.5f); yield return Shot("hoop-bank");
            yield return Go(On(stake - over * 1.1f), stake + Vector3.up * 0.45f); yield return Wait(1);
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.DpadLeft)); yield return Wait(0.1f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(1);
            Expect(hoop.Offer(null).Contains("9 m"), $"offered: {hoop.Offer(null)}"); yield return Shot("hoop-offer");
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South)); yield return Wait(0.1f); InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return Wait(1.2f); yield return Shot("hoop-haul"); yield return Wait(4);
            Expect(Hoops.At == 0 && !hoop.Busy, $"A sends it out: {Hoops.At}");
            yield return Press(Key.LeftShift); InputSystem.RemoveDevice(pad); yield return Wait(0.5f); // in this order, or the game stops for a pad that is lost
            float worst = 0;
            for (int i = 0; i < 4; i++)
            {
                if (i == 3) { Hoops.Restore(new() { at = 2, best = new[] { 4, 3, 0 } }); hoop.SendMessage("Stand"); yield return Wait(0.5f); }
                int before = Hoops.Thrown;
                yield return Cast(hoop.Middle, i == 1 ? "hoop-aim" : null);
                Expect(Hoops.Thrown == before + 1, $"cast {i + 1} counts: {(angler.Sim.FloatPosition - hoop.Middle).magnitude:0.0} m from the middle; {heard}");
                yield return Shot($"hoop-cast{i}");
                yield return WindIn();
            }
            Hint.Over();
            for (float s = 0; s < 3; s += Time.deltaTime) { worst = Mathf.Max(worst, Time.deltaTime); yield return null; }
            Log($"      longest frame beside it {worst * 1000:0} ms");

            int guided = Settings.Now.guide;
            foreach (var (hour, name) in new[] { (18.8, "dusk"), (19.4, "late") })
            {
                day.Show(10 * 24 + hour); Look(hoop.Middle); yield return Wait(3); yield return Shot($"hoop-{name}");
                Settings.Now.guide = 0; yield return Wait(0.5f); yield return Shot($"hoop-{name}-bare"); Settings.Now.guide = guided;
            }
            day.Show(12 * 24 + 11); yield return Wait(2.5f);
            Expect(adrift.At != null, "the old float drifts");
            if (adrift.At is not { } at) yield break;
            Look(at);
            for (int i = 0; i < 4 && !Hint.Told("old float"); i++) { Hint.Pass(200); yield return Wait(8); } // as after two quiet minutes, and the lessons of a first day before it
            Expect(Hint.Told("old float"), "and is told of"); yield return Shot("hoop-old-far");
            var beyond = at + Vector3.ProjectOnPlane(at - player.transform.position, Vector3.up).normalized * 2.5f;
            for (int i = 0; i < 3 && !OldFloat.Found; i++)
            {
                yield return Cast(beyond, null); yield return Wait(0.5f);
                angler.bot = angler.Reel = true; yield return Wait(3); yield return Shot("hoop-old-line"); angler.Reel = angler.bot = false;
                yield return WindIn();
                yield return Wait(0.6f);
            }
            Expect(OldFloat.Found, "and comes in on the line"); yield return Wait(1); yield return Shot("hoop-old-hand"); yield return Wait(4);
            Expect(!adrift.Busy && On<Camper>().HandsFree, "the hands are free again");
            var bench = On<Workbench>().Top;
            yield return Go(On(bench.position - bench.forward * 1.6f + bench.right * 0.5f), bench.position + Vector3.up * 0.2f); yield return Wait(1); yield return Shot("hoop-old-bench");

            Save.Write();

            IEnumerator Cast(Vector3 to, string name)
            {
                while (!On<Camper>().HandsFree || angler.Thrown) yield return null;
                Look(to); yield return Wait(0.6f);
                left = true; Send();
                bool seen = name == null;
                float last = float.NaN;
                for (float s = 0; s < 3; s += Time.deltaTime)
                {
                    yield return null;
                    if (angler.Lands is not { } lands) continue;
                    float short_ = Vector3.ProjectOnPlane(to - player.transform.position, Vector3.up).magnitude - Vector3.ProjectOnPlane(lands - player.transform.position, Vector3.up).magnitude;
                    if (!seen && short_ < 2.5f) { seen = true; yield return Shot(name); }
                    // The button is heard a frame or two after it is let go: as a hand learns to, so much earlier.
                    float runs = float.IsNaN(last) ? 0 : Mathf.Max(0, last - short_);
                    last = short_;
                    // As the words say now: when the ring lies over the hoop. When it touched it, 1.2 m short, the rig came down short: the ring shows
                    // where it lands (Angler.Lands, RodCastCurve), so touching was outside the hoop (its 0.7 m and the ring's 0.5 m and more).
                    if (short_ < 0.15f + 1.5f * runs) break;
                }
                left = false; Send();
                var ring = angler.Lands; yield return null; ring = angler.Lands ?? ring; yield return null; ring = angler.Lands ?? ring;
                for (float s = 0; s < 5 && !angler.InWater; s += Time.deltaTime) yield return null;
                yield return null; yield return null;
                if (ring is { } r) Log($"      the ring last stood {(r - player.transform.position).magnitude:0.0} m off, the rig came down at {(angler.Sim.FloatPosition - player.transform.position).magnitude:0.0} m");
            }
            IEnumerator WindIn()
            {
                angler.bot = angler.Reel = true;
                for (float s = 0; s < 25 && (angler.Thrown || angler.InWater); s += Time.deltaTime) yield return null;
                angler.Reel = angler.bot = false; yield return Wait(0.3f);
            }
        }

        IEnumerator HoopingAgain()
        {
            Expect(Hoops.Learnt == 2 && Hoops.At == 2 && OldFloat.Found, $"as they were left: {Hoops.Learnt}, {Hoops.At}, {OldFloat.Found}");
            yield return Wait(1);
            for (int i = 0; i < 20 && On<Notebook>().From != 0; i++) yield return null;
            yield return Press(Key.N); yield return Wait(1);
            for (int i = 0; i < Notebook.Spreads && On<Notebook>().At != Notebook.CastAt; i++) { yield return Press(Key.E); yield return Wait(0.8f); }
            yield return Shot("hoop2-page");
        }

        /// `hoop3`: a save from before either of them, taken up on the twentieth day.
        IEnumerator HoopingLate()
        {
            FindAnyObjectByType<Day>().Show(19 * 24 + 10); yield return Wait(3);
            Expect(On<Adrift>().At != null, "the old float is there on the twentieth day");
            Expect(Gear.Level(Gear.Thing.Hoop) == 0 && Hoops.At == -1, "no hoop yet");
            Angler.Catches.Add(new Catch { kind = "붕어", kg = 0.3f, hours = 19 * 24 + 9, where = "호수" });
            Expect(Gear.Next(Gear.Thing.Hoop) is { } step && step.Learnt(Angler.Catches), "and it can be learnt");
            Gear.Made(Gear.Thing.Hoop); yield return Wait(1.5f); Expect(On<HoopAfloat>().Stake != null, "and stands by the water once made");
            Save.Write();
        }
    }
}
