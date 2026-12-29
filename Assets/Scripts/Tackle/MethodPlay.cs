using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// Stages of `-tacklecheck` for the newer ways of fishing, played as a newcomer would with only the words on screen: first (the first float
/// fishing from a fresh journey), nymph, ledger, tying, retrieves, mend, soft, glow. With "-pad" after the name the keys are pressed on a pad
/// instead, so the words on screen are the pad's. Every hint that shows is written to the report as it was drawn.
public static partial class TacklePlay
{
    partial class Runner
    {
        Gamepad pad;
        Mouse mouse;
        bool onPad;

        IEnumerator Method(string name)
        {
            onPad = name.EndsWith("-pad");
            name = onPad ? name[..^4] : name;
            mouse = InputSystem.AddDevice<Mouse>();
            if (onPad)
            {
                pad = InputSystem.AddDevice<Gamepad>();
                yield return Button(GamepadButton.LeftStick); // a press that does nothing standing still: the words become the pad's
            }
            StartCoroutine(Words());
            yield return name switch
            {
                "first" => First(), "nymph" => NymphStage(), "ledger" => LedgerStage(), "tying" => TyingStage(), "retrieves" => Retrieves(),
                "mend" => MendStage(), "soft" => SoftStage(), "glow" => GlowStage(), _ => throw new System.ArgumentException(name),
            };
            yield return Wait(1);
        }

        // ---- input as a player gives it

        IEnumerator Button(GamepadButton b)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(b)); yield return null; yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null;
        }

        /// A key, or the pad's button for it.
        IEnumerator Press(Key k)
        {
            if (onPad)
            {
                var b = PadMap.For(k) switch { PadInput.South => GamepadButton.South, PadInput.East => GamepadButton.East, PadInput.West => GamepadButton.West, PadInput.North => GamepadButton.North, _ => GamepadButton.Select };
                yield return Button(b);
                yield break;
            }
            InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null;
        }

        /// One notch of the wheel, or a shoulder button.
        IEnumerator Notch(int way)
        {
            if (onPad) { yield return Button(way > 0 ? GamepadButton.RightShoulder : GamepadButton.LeftShoulder); yield break; }
            mouse ??= InputSystem.AddDevice<Mouse>(); // the pool stage has none until it changes the fly
            InputSystem.QueueStateEvent(mouse, new MouseState { scroll = new Vector2(0, 120 * way) }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null; yield return null;
        }

        /// The left button held for a moment, as the camp's chores read it (the rod itself is driven by Hold in a check).
        IEnumerator LeftClick()
        {
            if (onPad) { InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1 }); yield return null; yield return null; InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null; yield break; }
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left)); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null;
        }

        // ---- what is said

        static T Field<T>(object on, string name) => (T)on.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(on);

        string said = "";

        /// No fish comes for now.
        void Quiet() => typeof(Angler).GetField("patience", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, 99f);

        /// Every change of the two hint lines, as drawn: the explanation's line and above it the news or the offer.
        IEnumerator Words()
        {
            string was = null;
            while (true)
            {
                var hint = FindAnyObjectByType<Hint>();
                if (hint && hint.enabled)
                {
                    string lesson = Field<float>(hint, "lessonAge") < Field<float>(hint, "lessonLife") ? Controls.Words(Field<string>(hint, "lesson")) : "";
                    string note = Field<float>(hint, "noteAge") < 6 ? Controls.Words(Field<string>(hint, "note")) : "";
                    string offer = Field<float>(hint, "offerAge") < 0.3f ? Controls.Words(Field<string>(hint, "offer")) : "";
                    int queued = ((System.Collections.ICollection)typeof(Hint).GetField("waiting", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Count;
                    string now = $"lesson [{lesson}]  news [{note}]  offer [{offer}]  waiting {queued}{(Field<float>(hint, "noteAge") < 6 ? " news-fresh" : "")}{(Field<float>(hint, "offerAge") < 0.3f ? " offering" : "")}";
                    if (now != was) { Log("SAID " + (was = now)); said += lesson + note; }
                }
                yield return null;
            }
        }

        // ---- the stages

        /// The first float fishing of a new journey, as the hints lead it: at the water's edge in the morning, standing still, then cast, bite, strike, fight, land, keep.
        IEnumerator First()
        {
            FindAnyObjectByType<Day>().Show(8);
            var edge = player.transform.position;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge + Vector3.right * 0.6f, edge + new Vector3(-10, 0.5f, 0));
            yield return Shot("first-00-standing");
            yield return Wait(4.5f); // stood still with the rod: what to do
            Expect(said.Contains("던집니다"), "told how to cast");
            yield return Shot("first-01-told");
            angler.Hold = true; yield return Wait(0.8f); angler.Hold = false;
            yield return Wait(3); yield return Shot("first-02-float");
            Expect(angler.Sim.LineLength > 5 && Mathf.Abs(angler.Sim.FloatPosition.y) < 0.3f, $"the float lies on the water, {angler.Sim.LineLength:0.0} m of line out");
            Expect(said.Contains("챕니다"), "told when to strike");
            typeof(Angler).GetField("wait", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, 1f);
            float begun = Time.time;
            while (angler.Sim.Fish is not (FishState.Taking) && Time.time - begun < 40) yield return null;
            Expect(angler.Sim.Fish == FishState.Taking, "a bite");
            yield return Shot("first-03-bite");
            yield return Click();
            yield return Wait(1); yield return Shot("first-04-hooked");
            Expect(angler.Sim.Fish == FishState.Hooked, "struck with one click");
            yield return Fight("first-05"); // lands and keeps it
        }

        /// The stream at noon: the nymph found on the wheel, drifted under its indicator, a take read from the indicator, struck.
        IEnumerator NymphStage()
        {
            FindAnyObjectByType<Day>().Show(13);
            var run = Brook.Down.Where(n => n.half > 1.2f && n.speed < 1.4f).OrderByDescending(n => n.deep).First();
            var stand = run.at + run.along * 11 + new Vector2(-run.along.y, run.along.x) * (run.half * 0.9f);
            yield return Go(new Vector3(stand.x, 0, stand.y), new Vector3(run.at.x, run.level + 0.5f, run.at.y));
            yield return TakeUp(Tackle.Fly);
            for (int i = 0; i < 6 && !angler.Nymph; i++) { yield return Notch(1); yield return Wait(0.6f); }
            Expect(angler.Nymph, "the nymph found on the wheel: " + angler.FlyName);
            yield return Shot("nymph-00-tied");
            yield return Cast(true); // four strokes: the whole line down along the run
            var cast = (FlyLine)Of("cast");
            Look(cast.Points[Mathf.Max(0, cast.Indicator)] + Vector3.up * 0.4f);
            yield return Wait(1.5f);
            Log($"nymph {cast.Fly.y - cast.Water[0]:0.00} under, indicator piece {cast.Indicator}, {Vector3.Distance(cast.Fly, player.transform.position):0.0} m out");
            yield return Shot("nymph-01-drift");
            Soon();
            float begun = Time.time;
            float told = 0;
            while (Time.time - begun < 25 && Of("chase") is not Chase { State: ChaseState.Taken })
            {
                if (Time.time - told > 1) { told = Time.time; Log($"  drag {Of("drag"):0.00}, wet {cast.Wet}, deep {cast.Water[0] - Ground(cast.Fly):0.00}, nymph {cast.Fly.y - cast.Water[0]:0.00}, patience {Of("patience"):0.0}, chase {(Of("chase") as Chase)?.State.ToString() ?? "none"}"); }
                if (Of("chase") == null && Time.time - begun > 8) Soon();
                yield return null;
            }
            Expect(Of("chase") is Chase { State: ChaseState.Taken }, "a fish took the nymph");
            for (int i = 0; i < 3; i++) { yield return Shot("nymph-02-take-" + i); yield return Wait(0.15f); }
            yield return Click();
            yield return Wait(0.5f);
            Expect(angler.Sim.Fish == FishState.Hooked, "struck on the indicator");
            yield return Shot("nymph-03-on");
        }

        /// Night at the camp shore: the ledger put on with the wheel, cast, the rod laid in its rest with the key, a bite on the tip and the bell, the strike taking it up.
        IEnumerator LedgerStage()
        {
            FindAnyObjectByType<Day>().Show(22);
            var edge = player.transform.position;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge + Vector3.right * 0.6f, edge + new Vector3(-10, -0.3f, 0));
            yield return TakeUp(Tackle.Float);
            yield return Wait(1.5f); yield return Shot("ledger-00-told");
            yield return Notch(1); yield return Wait(1);
            Expect(angler.Sim.Ledger, "the lead on with the wheel");
            angler.Hold = true; yield return Wait(0.8f); angler.Hold = false;
            yield return Wait(4); yield return Shot("ledger-01-down");
            yield return Press(Key.F); yield return Wait(1.2f);
            Expect(angler.Laid, "the rod laid in its rest");
            yield return Shot("ledger-02-laid");
            var at = player.transform.position;
            yield return Go(at - player.transform.forward * 1.2f, angler.Rod.TransformPoint(0, 0, 2.4f));
            yield return Shot("ledger-03-watched");
            typeof(Angler).GetField("wait", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, 0.5f);
            float begun = Time.time;
            while (angler.Sim.Fish is not FishState.Nibbling && Time.time - begun < 30) yield return null;
            Expect(angler.Sim.Fish == FishState.Nibbling, "a fish knocks at the bait");
            for (int i = 0; i < 3; i++) { yield return Shot("ledger-04-knock-" + i); yield return Wait(0.2f); }
            while (angler.Sim.Fish is not FishState.Taking && Time.time - begun < 50) yield return null;
            yield return Shot("ledger-05-take");
            yield return Click(); yield return Wait(0.6f);
            Expect(!angler.Laid && angler.Sim.Fish == FishState.Hooked, "the strike took it up and hooked the fish");
            yield return Shot("ledger-06-on");
        }

        /// By the fire with a feather and deer hair in the pouch: the pouch opened, the tying begun, the moth chosen, finished, then the fly found in the pouch.
        IEnumerator TyingStage()
        {
            FindAnyObjectByType<Day>().Show(15);
            var camper = player.GetComponent<Camper>();
            var fire = camper.fire.transform.position;
            yield return Go(fire + new Vector3(1.6f, 0, 0.4f), fire + Vector3.up * 0.3f);
            var pouch = player.GetComponent<Pouch>();
            pouch.Put(Food.Feather); pouch.Put(Food.Hair);
            Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.4f, hours = 22, by = "fly:0" }); // which shows the moth
            yield return Press(Key.Tab); yield return Wait(1);
            yield return Shot("tying-00-pouch");
            yield return Press(Key.E); yield return Wait(1);
            var tying = player.GetComponent<Tying>();
            Expect(tying.Busy, "tying begun from the pouch");
            yield return Shot("tying-01-begun");
            yield return Notch(1); yield return Wait(0.5f);
            yield return Wait(3);
            yield return Shot("tying-02-chosen");
            yield return Press(Key.E); yield return Wait(1.5f);
            Expect(angler.Tied.Count == 1 && angler.Dressed.shade == Hatches.Moth, "tied as chosen, the moth: " + angler.FlyName);
            yield return Shot("tying-03-done");
            yield return Press(Key.Tab); yield return Wait(1);
            for (int i = 0; i < 3; i++) yield return Notch(1);
            yield return Wait(0.5f);
            yield return Shot("tying-04-in-the-pouch");
            Expect(pouch.Offer(null).Contains(angler.FlyName), "it lies in the pouch: " + pouch.Offer(null));
            yield return Press(Key.Tab);
        }

        /// The spoon worked four ways from the camp shore, each cast once: steadily, stop and go, twitched, slow along the bottom.
        IEnumerator Retrieves()
        {
            FindAnyObjectByType<Day>().Show(10);
            var edge = player.transform.position;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge, edge + new Vector3(-10, 1, 0));
            yield return TakeUp(Tackle.Lure);
            for (int way = 0; way < 4; way++)
            {
                angler.Hold = true; yield return Wait(1.0f); angler.Hold = false;
                for (float t = 0; t < 5 && !(bool)Of("splashed"); t += Time.deltaTime) yield return null;
                yield return Wait(way == 3 ? 8 : way == 1 ? 0 : 2); // stop and go only reads as that off the bed
                if (way == 0) yield return Shot("retrieves-00-second-cast");
                float begun = Time.time;
                var read = new float[Retrieve.Names.Length];
                while (angler.Sim.LineLength > 1.1f && Time.time - begun < 25)
                {
                    float t = Time.time - begun;
                    Quiet(); // one on the line would end the reading
                    read[(int)(Style)Of("style")] += Time.deltaTime;
                    angler.Reel = way switch { 1 => t % 2 < 1.1f, 3 => t % 1 < 0.35f, _ => true };
                    if (way == 2 && Mathf.Repeat(t, 0.8f) < Time.deltaTime) yield return Click();
                    if (Mathf.Abs(t - 3) < Time.deltaTime) { Log($"way {way} at 3 s: style {Of("style")}"); yield return Shot($"retrieves-0{way + 1}-working"); }
                    yield return null;
                }
                angler.Reel = false;
                var meant = new[] { Style.Steady, Style.StopGo, Style.Twitch, Style.SlowRoll }[way];
                Expect(read[(int)meant] > 1.5f && read[(int)meant] >= read.Skip(1).Max(), $"read as {meant}: {string.Join(", ", read.Select((s, i) => $"{(Style)i} {s:0.0} s"))}");
                yield return Wait(1);
            }
        }

        /// A dry fly across the brook's current: the drag told, the wheel mending the line upstream.
        IEnumerator MendStage()
        {
            FindAnyObjectByType<Day>().Show(11);
            var (stand, aim, level, _) = Bank();
            Expect(stand != default, "a bank of the brook with room for the back cast");
            yield return Go(new Vector3(stand.x, 0, stand.y), new Vector3(aim.x, level + 0.6f, aim.y));
            yield return TakeUp(Tackle.Fly);
            yield return Cast(true);
            var cast = (FlyLine)Of("cast");
            // How far the line lies downstream of the straight way from the fly to the rod.
            float Belly()
            {
                Vector3 flow = default, mid = default;
                for (int i = 0; i < cast.Count; i++) { flow += cast.Flow[i]; mid += cast.Points[i]; }
                flow.y = 0;
                return Vector3.Dot(mid / cast.Count - (cast.Points[0] + cast.Points[cast.Count - 1]) / 2, flow.normalized);
            }
            for (float t = 0; t < 8 && !(!cast.Casting && Belly() > 0.4f); t += Time.deltaTime) { Quiet(); yield return null; }
            yield return Shot("mend-00-drag");
            float before = Belly(), least = before;
            Expect(before > 0.4f && cast.Length > FlyLine.Least + 0.8f, $"the current draws a belly into the line, {before:0.00} m, line {cast.Length:0.0} m, drag {Of("drag"):0.00}");
            int mends = 0;
            angler.Did += (what, _) => { if (what == TackleSound.Mend) mends++; };
            string tied = angler.FlyName;
            yield return Notch(1);
            // The drag is no proof: it falls by itself as the cast settles (tried in the editor without a mend, 2026-12-22).
            for (float t = 0; t < 1; t += Time.deltaTime) { Quiet(); least = Mathf.Min(least, Belly()); yield return null; }
            yield return Shot("mend-01-mended");
            Expect(mends == 1 && angler.FlyName == tied, $"the wheel mends the line and leaves the fly: {mends}, {angler.FlyName}");
            Expect(least < before - 0.3f, $"the belly lies upstream again, {least:0.00} m, drag {Of("drag"):0.00}");
        }

        /// A soft take on the float rod, without its hint: only the line and the rod tell it.
        IEnumerator SoftStage()
        {
            FindAnyObjectByType<Day>().Show(16);
            var edge = player.transform.position;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge, edge + new Vector3(-10, 1, 0));
            Hint.First("soft"); // already told: what is seen must say it
            yield return TakeUp(Tackle.Lure);
            angler.Hold = true; yield return Wait(1.0f); angler.Hold = false;
            yield return Wait(5);
            Soon();
            float begun = Time.time;
            angler.Reel = true;
            while (Time.time - begun < 30 && !(Of("chase") is Chase c && c.State == ChaseState.Near)) { angler.Reel = (Time.time - begun) % 2 < 1.4f; yield return null; }
            typeof(Angler).GetField("soft", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(angler, true);
            while (Time.time - begun < 40 && !(Of("chase") is Chase { State: ChaseState.Taken })) { angler.Reel = (Time.time - begun) % 2 < 1.4f; yield return null; }
            angler.Reel = false;
            Expect(angler.SoftTake, "a soft take");
            for (int i = 0; i < 4; i++) { yield return Shot("soft-0" + i); yield return Wait(0.12f); }
        }

        /// The float at night, out at 8, 15 and 25 m from the camp shore, the lantern lit beside it.
        IEnumerator GlowStage()
        {
            FindAnyObjectByType<Day>().Show(22);
            var edge = player.transform.position;
            while (Ground(edge) > -0.16f) edge.x -= 0.1f;
            yield return Go(edge + Vector3.right * 0.6f, edge + new Vector3(-10, 0, 0));
            yield return TakeUp(Tackle.Float);
            float last = 0;
            foreach (float hold in new[] { 0.25f, 0.55f, 1.0f })
            {
                angler.Reel = true; float begun = Time.time; while (angler.Sim.LineLength > 1.1f && Time.time - begun < 20) yield return null; angler.Reel = false;
                yield return Wait(1);
                angler.Hold = true; yield return Wait(hold); angler.Hold = false;
                yield return Wait(4);
                Look(angler.Sim.FloatPosition + Vector3.up * 0.4f); yield return Wait(0.5f);
                float far = Vector3.Distance(angler.Sim.FloatPosition, player.transform.position);
                var seen = Camera.main.WorldToViewportPoint(angler.Sim.FloatPosition);
                Expect(far > last + 2 && Mathf.Abs(angler.Sim.FloatPosition.y) < 0.3f && seen.z > 0 && seen.x is > 0 and < 1 && seen.y is > 0 and < 1, $"float {far:0} m out on the water, in view at {seen}");
                last = far;
                yield return Shot($"glow-{far:00}m");
            }
        }
    }
}
