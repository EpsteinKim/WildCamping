using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// `peer`: the box with the glass bottom (Peering) from the boat at a clear noon: over weed by the key E, over the lip by the pad, and once more with the second step where it is 8 m deep; ms a frame before and while looking; the page of the water after it.
/// peer-up-<0..>, peer-weed, peer-away-<0..>, peer-lip, peer-deep, peer-page.jpg. `peer2` goes on from its save: the box, the beds and the page are still there.
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator Peer()
        {
            var (day, angler, rower, peering, walker) = (FindAnyObjectByType<Day>(), On<Angler>(), On<Rower>(), On<Peering>(), On<Walker>());
            var (boat, weeds) = (rower.boat, FindAnyObjectByType<Shallows>());
            int clear = Enumerable.Range(1, 60).FirstOrDefault(d => Weather.At(d * 24 + 12) is var w && w.Rain <= 0 && w.Cloud < 0.15f);
            day.Show(clear * 24 + 12);
            Gear.Made(Gear.Thing.Window);

            float Deep(Vector3 p) => -Ground(p);
            var grown = weeds.stands.Where(s => weeds.plants[s.plant].kind >= Shallows.Kind.Pondweed && s.at.y is < -1.5f and > -2.9f).Select(s => s.at).ToArray();
            var weed = grown[grown.Length / 2];
            var lip = weeds.haunts.Where(h => h.kind == Shallows.Holds.Edge).Select(h => (h.from + h.to) / 2).Select(p => new Vector3(p.x, 0, p.y)).First(p => Deep(p) is > 1.5f and < 3 && Vector2.Distance(new(p.x, p.z), new(weed.x, weed.z)) > 12); // nearer is the same place in the book
            // The most level bed of 8 m.
            var deep = Enumerable.Range(0, 60 * 90).Select(i => new Vector3(900 + i % 60 * 3, 0, 20 + i / 60 * 3)).Where(p => Mathf.Abs(Deep(p) - 7.9f) < 0.25f)
                .OrderBy(p => new[] { Vector3.right, Vector3.left, Vector3.forward }.Sum(w => Mathf.Abs(Deep(p + w * 3) - Deep(p)))).First();

            // The boat so that the box comes down over the place, and the eyes on the water there.
            IEnumerator Over(Vector3 place)
            {
                for (int i = 0; i < 2; i++) { boat.Sim.Put(new Vector3(place.x, 0, place.z) - boat.transform.right * 0.97f, boat.Sim.Yaw); yield return Wait(0.5f); }
                Look(boat.transform.TransformPoint(1.6f, 0, 0.1f)); yield return Wait(0.2f);
                Expect(peering.Over(), $"the box can be taken, over {Deep(place):0.0} m: aboard {rower.Aboard}, oars {rower.Busy}, line in {rower.Loose}, hands full {walker.HandsFull}");
            }
            IEnumerator Frames(string what, float seconds)
            {
                var ms = new System.Collections.Generic.List<float>();
                for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) { yield return null; ms.Add(Time.unscaledDeltaTime * 1000); }
                ms.Sort();
                Log($"{what}: {ms.Average():0.0} ms a frame, middle {ms[ms.Count / 2]:0.0}, one in twenty over {ms[ms.Count * 19 / 20]:0.0}");
            }
            IEnumerator Until(bool below)
            {
                for (float t = 0; (Peering.Below != below || !below && peering.Busy) && t < 6; t += Time.deltaTime) yield return null;
                Expect(Peering.Below == below && peering.Busy == below, below ? "the face is in the box" : "it stands in the boat again");
            }

            var murk = boat.water.scatteringColor;
            boat.Crewed = true;
            boat.Lay(new Pose(new Vector3(weed.x, 0, weed.z) - Vector3.right * 0.97f, Quaternion.identity)); yield return Wait(5);
            Expect(rower.Aboard, "sits in the boat");
            if (rower.Busy) { yield return Press(Key.E); yield return Wait(2); }
            angler.bot = true; angler.Reel = true; yield return Wait(3); angler.Reel = angler.bot = false;

            yield return Over(weed);
            yield return Shot("peer-offer");
            yield return Frames("over weed, before", 3);
            yield return Press(Key.E);
            for (int i = 0; i < 8; i++) { yield return Shot($"peer-up-{i}"); yield return Wait(0.25f); }
            yield return Until(true); yield return Wait(3);
            yield return Shot("peer-weed");
            Expect(Beds.All.Count == 1, $"noted: {string.Join("; ", Beds.All.Select(b => $"{b.bed} {b.deep:0.0} m {b.kind} {b.many}"))}");
            yield return Frames("looking, over weed", 4);
            yield return Press(Key.E);
            for (int i = 0; i < 6; i++) { yield return Shot($"peer-away-{i}"); yield return Wait(0.25f); }
            yield return Until(false);
            Expect(!boat.water.underWater && boat.water.absorptionDistanceMultiplier == 1 && boat.water.scatteringColor == murk, "the lake is as it was");

            yield return Over(lip);
            yield return Frames("over the lip, before", 3);
            var pad = InputSystem.AddDevice<Gamepad>();
            IEnumerator South() { InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South)); yield return Wait(0.1f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.2f); }
            yield return South(); yield return Until(true); yield return Wait(3);
            yield return Shot("peer-lip");
            Expect(Beds.All.Count == 2, $"noted by the pad: {Beds.All.Count}, {Beds.All.Last().bed} {Beds.All.Last().deep:0.0} m");
            yield return Frames("looking, over the lip", 3);
            yield return South(); yield return Until(false);
            yield return Press(Key.LeftShift); // back to the keys first: a pad gone while in use makes the game wait (Frame, lost)
            InputSystem.RemoveDevice(pad);

            Gear.Made(Gear.Thing.Window);
            yield return Over(deep);
            yield return Frames("over 8 m, before", 3);
            yield return Press(Key.E); yield return Until(true); walker.Pitch = 82; yield return Wait(3.5f); // straight down: aslant the eye meets a deeper bed
            yield return Shot("peer-deep");
            Expect(Beds.All.Count == 3, $"noted with the second step: {Beds.All.Count}, {Beds.All.Last().bed} {Beds.All.Last().deep:0.0} m");
            yield return Frames("looking, over 8 m", 3);
            yield return Press(Key.E); yield return Until(false);
            yield return SeenPage("peer-page");
            Save.Write();
        }

        IEnumerator PeerAgain()
        {
            Expect(Gear.Level(Gear.Thing.Window) == 2 && On<Rower>().boat.transform.Find("Glass-bottomed box"), $"the box stands in the boat, step {Gear.Level(Gear.Thing.Window)}");
            Expect(Beds.All.Count == 3, $"{Beds.All.Count} beds kept: {string.Join("; ", Beds.All.Select(b => $"{b.bed} {b.deep:0.0} m"))}");
            yield return SeenPage("peer2-page");
        }

        /// The notebook at the page of the lake's shore and the sunken trees.
        IEnumerator SeenPage(string name)
        {
            int at = On<Notebook>().From;
            yield return Press(Key.N); yield return Wait(2);
            for (int i = 0; i < Notebook.Spreads && at != Notebook.PlacesAt; i++) { yield return Press(Key.E); yield return Wait(1); at = (at + 1) % Notebook.Spreads; }
            yield return Wait(1); yield return Shot(name);
            yield return Press(Key.N); yield return Wait(1);
        }
    }
}
