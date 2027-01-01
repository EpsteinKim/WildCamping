using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// The second half of stage `bag`: what E does on the sheet of what one has (Belongings), the sheet on a seat and in the boat, and with a pad. Pictures bag-rod, bag-glasses, bag-fly, bag-seat, bag-boat, bag-pad.jpg.
public static partial class CampLifePlay
{
    partial class Runner
    {
        IEnumerator TakenOut()
        {
            var (all, pouch, angler, rods, camper, walker) = (On<Belongings>(), On<Pouch>(), On<Angler>(), On<Rods>(), On<Camper>(), On<Walker>());
            bool sane = typeof(Belongings).GetMethod("For", BindingFlags.NonPublic | BindingFlags.Instance) is { } says && ((Food[])System.Enum.GetValues(typeof(Food))).Where(Stuff.Is).All(f => !((string)says.Invoke(all, new object[] { f })).StartsWith("만들 때"));
            Expect(sane, "every stuff says what it is for");

            // Opens the sheet at a part of it, picks the row out and presses E.
            IEnumerator Take(Belongings.Group group, string name, string shot)
            {
                yield return Press(Key.I); yield return Wait(1.2f);
                Expect(all.Open, $"open for {name}");
                for (int i = 0; i < 4 && all.Open && all.At != group; i++) { yield return Hold(0.08f); yield return Wait(0.3f); }
                for (int i = 0; i < 20 && all.Open && !(all.Picked?.does != null && all.Picked.name.Contains(name)); i++) { yield return Wheel(-1); yield return Wait(0.2f); }
                Expect(all.Picked?.does != null && all.Picked.name.Contains(name), $"the row {all.Picked?.name} {all.Picked?.many}: E {all.Picked?.does}");
                yield return Wait(0.5f); yield return Shot(shot);
                yield return Press(Key.E); yield return Wait(0.3f);
                Expect(!all.Open, $"E on {name} puts the sheet away");
            }

            // The rod on the back.
            var was = angler.Way;
            typeof(Rods).GetField("spare", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(rods, (int)Tackle.Fly);
            yield return Take(Belongings.Group.Tackle, "플라이 낚싯대", "bag-rod");
            for (float t = 0; (angler.Way == was || !angler.Idle) && t < 6; t += Time.deltaTime) yield return null;
            Expect(angler.Way == Tackle.Fly && rods.Slung == (int)was, $"the rods changed: {angler.Way} in the hand, {(Tackle)rods.Slung} on the back");
            yield return Wait(0.5f); yield return Shot("bag-rod-taken");

            // A tied fly: the cloth opens at it, and E there puts it on the line.
            yield return Take(Belongings.Group.Tackle, angler.TiedName(0), "bag-fly"); yield return Wait(1.2f);
            Expect(pouch.Open && pouch.Offer(null).Contains("플라이 낚싯대에 달기"), $"the cloth is open at the fly: {pouch.Offer(null)}");
            yield return Shot("bag-fly-cloth");
            yield return Press(Key.E); yield return Wait(1);
            if (pouch.Open) yield return Press(Key.Tab);
            yield return Wait(2);
            Expect(angler.Pattern == 3 && camper.HandsFree, $"the tied fly is on the line: pattern {angler.Pattern}, hands free {camper.HandsFree}");

            var book = Trade.Kept(); book.have[(int)Ware.Glasses] = 1; Trade.Restore(book);
            bool worn = Trade.Worn;
            yield return Take(Belongings.Group.Tackle, "편광", "bag-glasses"); yield return Wait(1);
            Expect(Trade.Worn != worn && Glasses.Worn == Trade.Worn, $"glasses: {worn}, now {Trade.Worn}");
            yield return Take(Belongings.Group.Tackle, "편광", "bag-glasses-worn"); yield return Wait(1);
            Expect(Trade.Worn == worn && Glasses.Worn == Trade.Worn, $"glasses: back to {Trade.Worn}");

            // On the log by the fire.
            var hearth = camper.fire.transform.position;
            var seat = FindObjectsByType<CampSpot>(FindObjectsSortMode.None).Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => (s.transform.position - hearth).sqrMagnitude).First();
            var top = seat.transform.TransformPoint(seat.top);
            yield return Go(On(top + (hearth - top).normalized * 0.9f), top); yield return Wait(0.5f);
            yield return Press(Key.E); yield return Wait(2.5f);
            Expect(walker.Seated, "sits");
            yield return Press(Key.I); yield return Wait(1.2f);
            Expect(all.Open && walker.Seated, "I opens it on the seat");
            yield return Shot("bag-seat");
            yield return Press(Key.I); yield return Wait(0.5f);
            Expect(!all.Open && walker.Seated && !walker.HandsFull, "away, still on the seat");

            // The cross of the pad: held it is the sheet, pressed the flask.
            var flask = On<Flask>();
            var state = typeof(Flask).GetField("own", BindingFlags.NonPublic | BindingFlags.Instance);
            var own = state.GetValue(flask);
            own.GetType().GetField("mine").SetValue(own, true); own.GetType().GetField("cups").SetValue(own, 2); own.GetType().GetField("since").SetValue(own, Save.Clock());
            state.SetValue(flask, own); // a struct
            var pad = InputSystem.AddDevice<Gamepad>();
            IEnumerator Cross(GamepadButton button, float seconds) { InputSystem.QueueStateEvent(pad, new GamepadState(button)); yield return Wait(seconds); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(0.3f); }
            yield return Cross(GamepadButton.DpadDown, 0.6f); yield return Wait(0.9f);
            Expect(all.Open && !flask.Busy, $"down on the cross held opens it: {all.Open}, flask {flask.Busy}");
            yield return Shot("bag-pad");
            yield return Cross(GamepadButton.DpadDown, 0.1f);
            Expect(all.Open && !flask.Busy, "a tap over the sheet does nothing");
            yield return Cross(GamepadButton.DpadDown, 0.6f);
            Expect(!all.Open && !flask.Busy, "held again puts it away");
            yield return Cross(GamepadButton.DpadDown, 0.6f); yield return Wait(0.5f);
            yield return Cross(GamepadButton.North, 0.1f);
            Expect(!all.Open && walker.Seated, $"so does the button of Tab: open {all.Open}, seated {walker.Seated}");
            yield return Cross(GamepadButton.DpadDown, 0.1f); yield return Wait(1);
            Expect(flask.Busy && !all.Open, $"a tap is the flask: {flask.Busy}, sheet {all.Open}");
            yield return Shot("bag-pad-flask");
            yield return Wait(4); // the pouring takes 2.9 s, and a tap during it does nothing
            yield return Cross(GamepadButton.DpadDown, 0.1f); yield return Wait(1.5f);
            Expect(!flask.Busy, "and a tap puts the cup away");
            yield return Press(Key.LeftShift); // back to the keys first: a pad gone while in use makes the game wait (Frame, lost)
            InputSystem.RemoveDevice(pad);
            down.Add(Key.W); Send(); yield return Wait(0.3f); down.Remove(Key.W); Send(); yield return Wait(2.5f);

            // In the boat, the oars in the hands and then inboard.
            var rower = On<Rower>();
            rower.boat.Crewed = true;
            rower.boat.Lay(new Pose(new Vector3(963, 0, 107), Quaternion.Euler(0, 180, 0))); yield return Wait(5);
            Expect(rower.Aboard, "sits in the boat");
            if (rower.Busy) { yield return Press(Key.E); yield return Wait(2); }
            yield return Press(Key.I); yield return Wait(1.2f);
            Expect(all.Open, $"I opens it in the boat, oars {rower.Busy}");
            yield return Shot("bag-boat");
            yield return Press(Key.I); yield return Wait(0.5f);
            Expect(!all.Open && !walker.HandsFull && rower.Aboard, "away, still aboard");
        }

        /// Stage `bagaway`: what is picked out on the cloth by day and by night, I on the stool and with the oars in the hands. Pictures bagaway-*.jpg.
        IEnumerator CarriedAfloat()
        {
            var (all, walker, camper, rower, stool) = (On<Belongings>(), On<Walker>(), On<Camper>(), On<Rower>(), On<Stool>());
            FindAnyObjectByType<Day>().Show(5 * 24 + 11);
            var fire = camper.fire.transform.position;
            var hidden = BindingFlags.NonPublic | BindingFlags.Instance;
            var (pouch, angler) = (On<Pouch>(), On<Angler>());
            foreach (var f in new[] { Food.Mushroom, Food.Mushroom, Food.Berries, Food.Garlic, Food.Twigs, Food.Twigs, Food.Worm, Food.Hopper, Food.Feather, Food.Hair, Food.Dried }) pouch.Put(f);
            angler.Tied.Add(new Vector2(0.5f, 1));
            yield return Go(On(fire + new Vector3(3, 0, 3)), fire);
            foreach (var (hour, name) in new[] { (11, "noon"), (23, "night") })
            {
                FindAnyObjectByType<Day>().Show(5 * 24 + hour); yield return Wait(2);
                pouch.Show(Food.Feather); yield return Wait(1.5f); yield return Shot($"bagaway-feather-{name}"); yield return Press(Key.Tab); yield return Wait(1);
                pouch.ShowFly(0); yield return Wait(1.5f); yield return Shot($"bagaway-fly-{name}"); yield return Press(Key.Tab); yield return Wait(1);
            }
            FindAnyObjectByType<Day>().Show(6 * 24 + 11); yield return Wait(1);
            var at = On(fire + new Vector3(-7, 0, -7));
            typeof(Stool).GetMethod("Build", hidden).Invoke(stool, null);
            typeof(Stool).GetMethod("Set", hidden).Invoke(stool, new object[] { at, 0f });
            yield return Go(On(at + new Vector3(0.7f, 0, 0.7f)), at + Vector3.up * Stool.Tall); yield return Wait(0.5f);
            yield return Press(Key.E); yield return Wait(2.5f);
            Expect(stool.Sat, $"sits on the stool, {camper.On} at {at - fire}");
            yield return Press(Key.I); yield return Wait(1.2f);
            Expect(all.Open && stool.Sat, "I opens it on the stool");
            yield return Shot("bagaway-stool");
            yield return Press(Key.I); yield return Wait(1);
            Expect(!all.Open && stool.Sat && !walker.HandsFull, "away, still on the stool");
            down.Add(Key.W); Send(); yield return Wait(0.3f); down.Remove(Key.W); Send(); yield return Wait(2.5f);

            rower.boat.Crewed = true;
            rower.boat.Lay(new Pose(new Vector3(963, 0, 107), Quaternion.Euler(0, 180, 0))); yield return Wait(5);
            if (!rower.Busy) { yield return Press(Key.W); yield return Wait(2); }
            down.Add(Key.W); Send(); yield return Wait(2.5f);
            Expect(rower.Busy, "rows");
            yield return Press(Key.I); yield return Wait(0.6f);
            Expect(!all.Open && rower.Busy && !walker.HandsFull, $"I while rowing says what to do first: open {all.Open}");
            yield return Shot("bagaway-rowing");
            down.Remove(Key.W); Send(); yield return Wait(0.5f);
            yield return Press(Key.E); yield return Wait(2);
            yield return Press(Key.I); yield return Wait(1.2f);
            Expect(all.Open && rower.Aboard, $"the oars in, I opens it: oars {rower.Busy}");
            yield return Shot("bagaway-oars-in");
            yield return Press(Key.I); yield return Wait(0.5f);
        }
    }
}
