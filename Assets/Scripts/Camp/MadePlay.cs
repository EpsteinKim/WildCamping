using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// Stage `made`: the trap woven by the fire at night, taken up, laid in the brook and left there with the pad. Stage `sticks`: by day all that is made of sticks, and where the guide leads to it; the trader's bell rings between. Pictures made-*.jpg.
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator MadeThings()
        {
            var (camper, making, trap) = (On<Camper>(), On<Making>(), On<Trap>());
            var day = FindAnyObjectByType<Day>();
            var fire = camper.fire.transform.position;
            day.Show(5 * 24 + 22);
            camper.fire.Light();
            yield return Go(On(fire + Vector3.forward * 2), fire); yield return Wait(3);
            var pad = InputSystem.AddDevice<Gamepad>();
            IEnumerator Push(GamepadButton button) { InputSystem.QueueStateEvent(pad, new GamepadState(button)); yield return Wait(0.1f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.3f); }
            yield return Push(GamepadButton.DpadLeft); Hint.Over();

            yield return Make(making, Gear.Thing.Trap, "trap", 1.5f, 3, 5.5f, 9, 11.3f);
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
        }

        IEnumerator MadeOfSticks()
        {
            var (making, guide, rests, stool) = (On<Making>(), On<Guide>(), On<Rests>(), On<Stool>());
            var fire = On<Camper>().fire.transform.position;
            var day = FindAnyObjectByType<Day>();
            day.Show(6 * 24 + 7.5); // the trader calls at eight
            yield return Wait(2);
            object Do(object on, string what, params object[] with) => on.GetType().GetMethod(what, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(on, with);
            rests.Plant(On(fire + new Vector3(3, 0, 4)), 30); // one of one's own for the bell, a seat for the crook
            Do(stool, "Build"); Do(stool, "Set", On(fire + new Vector3(-4, 0, 4)), 0f);
            foreach (var (thing, name, place, times) in new[]
            {
                (Gear.Thing.Smoker, "smoker", Goals.Smoker, new[] { 2.5f, 6, 11.2f }), (Gear.Thing.Wall, "wall", Goals.LogWall, new[] { 6, 11f }), (Gear.Thing.Crook, "crook", Goals.Crook, new[] { 5, 11f }), (Gear.Thing.Bell, "bell", Goals.Bell, new[] { 3, 8, 10.5f }),
                (Gear.Thing.Cradle, "cradle", Goals.Cradle, new[] { 11f }), (Gear.Thing.Bowlamp, "pole", Goals.Pole, new[] { 11f }), (Gear.Thing.Bowlamp, "shade", Goals.Pole, new[] { 7.5f }),
            })
            {
                Hint.Over();
                yield return Go(On(fire + Vector3.forward * 2), fire); yield return Wait(0.5f);
                yield return Make(making, thing, name, times);
                yield return Wait(0.5f);
                bool rings = thing == Gear.Thing.Smoker;
                if (rings) { Hint.Over(); day.Show(6 * 24 + 8.05); yield return Wait(3); Expect(Of<string>(guide, "next") == Goals.Trader, $"the trader has to wait: {Of<string>(guide, "next")}"); }
                Expect(Of<string>(guide, "called") == place && guide.Where(place) != null, $"the guide leads to {place}: {Of<string>(guide, "called")}");
                if (guide.Where(place) is not { } there) continue;
                Look(there); yield return Wait(1); yield return Shot($"made-{name}-far");
                yield return Go(On(there + Vector3.ProjectOnPlane(fire - there, Vector3.up).normalized * (place == Goals.LogWall ? -2.2f : 2)), there); yield return Wait(1.2f); yield return Shot($"made-{name}-near");
                if (rings) { Expect(Of<string>(guide, "called") == Goals.Trader, $"and comes after it: {Of<string>(guide, "called")}"); typeof(Guide).GetField("calledAge", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(guide, 99f); }
            }
        }

        IEnumerator Make(Making making, Gear.Thing thing, string name, params float[] at)
        {
            making.Begin(Gear.Next(thing).Value);
            float t = 0, worst = 0; int frames = 0; var slow = new System.Text.StringBuilder();
            foreach (float s in at)
            {
                for (; t < s && making.Busy; t += Time.deltaTime) { yield return null; worst = Mathf.Max(worst, Time.deltaTime); frames++; if (Time.deltaTime > 0.03f) slow.Append($" {t:0.00} s {Time.deltaTime * 1000:0}"); }
                yield return Shot($"made-{name}-{s:00.0}"); yield return null; yield return null;
            }
            for (float w = 0; making.Busy && w < 20; w += Time.deltaTime) yield return null;
            Expect(!making.Busy && Gear.Level(thing) > 0, $"{name} made, {t / Mathf.Max(1, frames) * 1000:0.0} ms a frame, the longest {worst * 1000:0} ms{(slow.Length > 0 ? ", over 30:" + slow : "")}");
        }

        /// Stage `hitches`: everything made with no picture taken, the wall and the shade a second time; of every frame over 28 ms in which part of it the time went.
        IEnumerator Hitches()
        {
            var making = On<Making>();
            var fire = On<Camper>().fire.transform.position;
            FindAnyObjectByType<Day>().Show(6 * 24 + 9);
            gameObject.AddComponent<FrameParts>();
            yield return Wait(4);
            On<Rests>().Plant(On(fire + new Vector3(3, 0, 4)), 30);
            yield return Go(On(fire + Vector3.forward * 2), fire); yield return Wait(4);
            // What each that hears of a thing made takes for it.
            void Timed(System.Type type, object on, string name)
            {
                var field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);
                if (field?.GetValue(on) is not System.Action all) { Log($"      nobody hears {name}"); return; }
                field.SetValue(on, (System.Action)(() => { foreach (System.Action one in all.GetInvocationList()) { double from = Time.realtimeSinceStartupAsDouble; one(); double ms = (Time.realtimeSinceStartupAsDouble - from) * 1000; if (ms > 1) Log($"      {name}: {one.Method.DeclaringType}.{one.Method.Name} {ms:0.0} ms, at {from - FrameParts.Since:0.00} s"); } }));
            }
            Timed(typeof(Gear), null, "Changed"); Timed(typeof(Making), making, "Ended");
            making.Ended += () => Log($"      made, {(Time.realtimeSinceStartupAsDouble - FrameParts.Began) * 1000:0.0} ms into the frame at {FrameParts.Began - FrameParts.Since:0.00} s");
            Gear.Step wall = default, shade = default;
            IEnumerator Once(Gear.Step step, string name)
            {
                FrameParts.Slow.Clear();
                making.Begin(step);
                float t = 0;
                FrameParts.Since = Time.realtimeSinceStartup;
                for (; making.Busy && t < 20; t += Time.deltaTime) yield return null;
                float began = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup < began + 0.5f) yield return null;
                Log($"ok    {name}, {t:0.0} s, frames over 28 ms: {FrameParts.Slow.Count}"); foreach (string s in FrameParts.Slow) Log("      " + s);
                Hint.Over();
            }
            foreach (var (thing, name) in new[] { (Gear.Thing.Trap, "trap"), (Gear.Thing.Smoker, "smoker"), (Gear.Thing.Wall, "wall"), (Gear.Thing.Crook, "crook"), (Gear.Thing.Bell, "bell"), (Gear.Thing.Cradle, "cradle"), (Gear.Thing.Bowlamp, "pole"), (Gear.Thing.Bowlamp, "shade") })
            {
                var step = Gear.Next(thing).Value;
                if (thing == Gear.Thing.Wall) wall = step;
                if (name == "shade") shade = step;
                yield return Once(step, name);
            }
            yield return Once(wall, "wall again"); yield return Once(shade, "shade again");
        }
    }
}
