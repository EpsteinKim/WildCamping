using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// Stage `made`: the trap woven by the fire at night, taken up, laid in the brook and left there with the pad; then by day the smoker, the rod cradle, the lantern pole and its shade made, and where the guide leads to them. Pictures made-*.jpg.
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator MadeThings()
        {
            var (camper, making, trap, guide) = (On<Camper>(), On<Making>(), On<Trap>(), On<Guide>());
            var day = FindAnyObjectByType<Day>();
            var fire = camper.fire.transform.position;
            day.Show(5 * 24 + 22);
            camper.fire.Light();
            yield return Go(On(fire + Vector3.forward * 2), fire); yield return Wait(3);
            var pad = InputSystem.AddDevice<Gamepad>();
            IEnumerator Push(GamepadButton button) { InputSystem.QueueStateEvent(pad, new GamepadState(button)); yield return Wait(0.1f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.3f); }
            yield return Push(GamepadButton.DpadLeft); Hint.Over();

            IEnumerator Make(Gear.Thing thing, string name, params float[] at)
            {
                making.Begin(Gear.Next(thing).Value);
                float t = 0, worst = 0; int frames = 0;
                foreach (float s in at)
                {
                    for (; t < s && making.Busy; t += Time.deltaTime) { yield return null; worst = Mathf.Max(worst, Time.deltaTime); frames++; }
                    yield return Shot($"made-{name}-{s:00.0}"); yield return null; yield return null;
                }
                for (float w = 0; making.Busy && w < 20; w += Time.deltaTime) yield return null;
                Expect(!making.Busy && Gear.Level(thing) > 0, $"{name} made, {t / Mathf.Max(1, frames) * 1000:0.0} ms a frame, the longest {worst * 1000:0} ms");
            }
            yield return Make(Gear.Thing.Trap, "trap", 1.5f, 3, 5.5f, 9, 11.3f);
            yield return Wait(0.5f); yield return Shot("made-trap-lies");
            yield return Go(On(trap.At + (fire - trap.At).normalized * -1.3f), trap.At); yield return Wait(1); yield return Shot("made-trap-near");
            yield return Push(GamepadButton.West); yield return Wait(1.5f);
            Expect(trap.State.where == 1, $"X takes it up: {trap.State.where}");
            yield return Shot("made-trap-arms");
            var k = Brook.Down[Brook.Bend];
            var side = new Vector2(-k.along.y, k.along.x) * Mathf.Sign(Vector2.Dot(new Vector2(-k.along.y, k.along.x), new Vector2(fire.x, fire.z) - k.at));
            Vector3 stand = new(k.at.x + side.x * (k.half + 0.9f), 0, k.at.y + side.y * (k.half + 0.9f)), water = default;
            for (float out_ = 0.6f; out_ < 3.2f && trap.State.where == 1; out_ += 0.3f)
            {
                var at = On(stand + new Vector3(-side.x, 0, -side.y) * (0.9f + out_));
                yield return Go(On(stand), at); yield return Wait(0.5f);
                if (trap.Offer(null).StartsWith("E  통발")) { water = at; break; }
                Log($"      {out_:0.0} m out: {trap.Why}");
            }
            Expect(water != default, "there is water for it in reach"); yield return Shot("made-trap-water");
            yield return Push(GamepadButton.South); yield return Wait(0.9f); yield return Shot("made-trap-laying"); yield return Wait(3.5f);
            Expect(trap.Set, $"A lays it: {trap.State.where}"); yield return Shot("made-trap-laid");
            yield return Press(Key.LeftShift); // as in BagPlay
            InputSystem.RemoveDevice(pad); yield return Wait(0.5f);

            day.Show(6 * 24 + 7.5); // before the trader calls, or the guide leads to the trader
            foreach (var (thing, name, times) in new[] { (Gear.Thing.Smoker, "smoker", new[] { 2.5f, 6, 11.2f }), (Gear.Thing.Cradle, "cradle", new[] { 5, 11f }), (Gear.Thing.Bowlamp, "pole", new[] { 5, 11f }), (Gear.Thing.Bowlamp, "shade", new[] { 3, 7.5f }) })
            {
                Hint.Over();
                yield return Go(On(fire + Vector3.forward * 2), fire); yield return Wait(1);
                yield return Make(thing, name, times);
                yield return Wait(0.5f);
                string place = Of<string>(guide, "called");
                var at = guide.Where(place);
                Expect(place is Goals.Smoker or Goals.Cradle or Goals.Pole && at != null, $"the guide leads to {place}");
                if (at is not { } there) continue;
                Look(there); yield return Wait(1); yield return Shot($"made-{name}-far");
                yield return Go(On(there + (place == Goals.Smoker ? (fire - there).normalized * 2.2f : Vector3.ProjectOnPlane(fire - there, Vector3.up).normalized * 2)), there); yield return Wait(1.2f); yield return Shot($"made-{name}-near");
            }
        }
    }
}
