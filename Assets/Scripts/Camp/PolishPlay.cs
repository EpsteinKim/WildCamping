using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// The named stages of `-campcheck`, for Tools/check_polish.sh: one for each thing that is judged by eye or measured.
public static partial class CampLifePlay
{
    partial class Runner
    {
        Terrain Land => GameObject.Find("Ground").GetComponent<Terrain>();
        float Ground(Vector3 p) => Land.SampleHeight(p) + Land.transform.position.y;
        Vector3 On(Vector3 p) => new(p.x, Ground(p), p.z);
        T Of<T>(object what, string field) => (T)what.GetType().GetField(field, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(what);

        IEnumerator Polish() => stage switch
        {
            "steam" => Steam(), "hoop" => Hooping(), "hoop2" => HoopingAgain(), "hoop3" => HoopingLate(), "hitches" => Hitches(), "trade" => Barter(), "print" => FishPrints(), "day" => DayOfWater(), "day2" => DayAgain(), "day3" => DayBefore(), "old" => OldFish(), "rings" => Rings(), "rings2" => RingsAgain(), "flybook" => TiedAfter(), "flybook2" => TiedAgain(), "waters" => WatersOnPaper(), "waters2" => WatersAgain(), "tabs" => LeafThrough(), "bag" => Carried(), "bag2" => CarriedAgain(), "bagaway" => CarriedAfloat(), "made" => MadeThings(), "sticks" => MadeOfSticks(), "favour" => Asked(), "favour2" => AskedAgain(), "glasses" => Polarised(), "peer" => Peer(), "peer2" => PeerAgain(), "plumb" => Plumb(), "plumb2" => PlumbAgain(), "disgorge" => Disgorge(), "disgorge2" => DisgorgeAgain(), "catch" => Catch(), "signs" => Signs("noon", 12, false, false), "signs2" => Signs("overcast", 12, true, false), "signs3" => Signs("dusk", 20.2f, false, false), "signs4" => Signs("lamp", 22.5f, false, true), "splash" => Splashes("noon", false), "splash2" => Splashes("overcast", true), "splash3" => Splashes("dusk", false, 20.2f), "splash4" => Splashes("lamp", false, 22.5f, true), "landsmall" => LandSmall(), "rises" => Rises("noon", 12, false), "rises2" => Rises("overcast", 12, true), "rises3" => Rises("dusk", 20.2f, false), "slack" => Slack(), "afloat" => Afloat(), "aboard" => FromTheBoat(Tackle.Fly, 1), "aboardfloat" => FromTheBoat(Tackle.Float, 1.6f), "floatbook" => Bands(), "floatbook2" => BandsAgain(), "log" => SeatLog(), "weather" => Blown(), "weather2" => AfterRain(), "weather3" => OldCamp(), "stones" => Stones(), "lie" => Lie(), "eat" => Eat(), "fireturn" => FireTurn(), "pick" => Pick(), "fire" => Burn(), "fire2" => Burnt(), "minutes" => Minutes(), "move" => Move(), "catfish" => Catfish(), "map" => Map(), "map2" => OldSave(), "stone" => Stone(), "stone2" => StoneAgain(), "stoneeat" => StoneMeals(), "spring" => SpringLook(), "springwalk" => SpringWalk(), "springbath" => SpringBath(), "springsaved" => SpringSaved(), "springgpu" => SpringCost(), "shallows" => InTheShallows(), "holding" => InSight(), _ when stage.StartsWith("fish-") => Species_(stage[5..]), _ => throw new System.ArgumentException(stage),
        };

        /// A picture of what the camera sees at 1440p, without words on it.
        IEnumerator Big(string name, float settle = 3)
        {
            var cam = Camera.main;
            var rt = cam.targetTexture = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            yield return Wait(settle);
            yield return new WaitForEndOfFrame();
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(92));
            cam.targetTexture = null;
            Destroy(image);
            Destroy(rt);
        }

        void Turn(float yaw, float pitch) { player.transform.rotation = Quaternion.Euler(0, yaw, 0); On<Walker>().Pitch = pitch; }

        /// The sheet of what one has: empty, then full, leafed through with the keys, a worm taken from it to the cloth.
        IEnumerator Carried()
        {
            var (all, pouch, angler) = (On<Belongings>(), On<Pouch>(), On<Angler>());
            var hearth = FindAnyObjectByType<Campfire>().transform.position;
            FindAnyObjectByType<Day>().Show(4 * 24 + 11);
            yield return Go(On(hearth + new Vector3(3, 0, 3)), hearth);
            yield return Press(Key.I); yield return Wait(1.2f);
            Expect(all.Open && all.Rows.Count == 0, $"I opens it, the pouch empty: {all.Rows.Count} rows");
            yield return Shot("bag-empty");
            yield return Press(Key.I); yield return Wait(0.3f);
            Expect(!all.Open && !On<Walker>().HandsFull, "I puts it away");
            foreach (var f in new[] { Food.Mushroom, Food.Mushroom, Food.Berries, Food.Garlic, Food.Twigs, Food.Twigs, Food.Worm, Food.Worm, Food.Hopper, Food.Feather, Food.Hair, Food.Dried }) pouch.Put(f);
            for (var f = Food.Cord; f <= Food.Lead; f++) Stuff.Put(f, 2);
            foreach (var t in new[] { Gear.Thing.Line, Gear.Thing.Reel, Gear.Thing.Reel, Gear.Thing.Trap, Gear.Thing.Lantern }) Gear.Made(t);
            On<Camper>().GiveFish(0.3f, "산천어"); On<Camper>().GiveFish(0.5f, "산천어");
            Carving.All.Add(Carving.Cut.Stout | Carving.Cut.Dark);
            angler.Tied.Add(new Vector2(0.5f, 1));
            yield return Leaf("bag");
            Save.Write();
            while (all.At != Belongings.Group.Pouch) yield return Hold(0.08f);
            for (int i = 0; i < 12 && all.Picked.key != "Worm"; i++) { yield return Wheel(-1); yield return Wait(0.2f); }
            yield return Press(Key.E); yield return Wait(1.5f);
            Expect(!all.Open && pouch.Open && pouch.Offer(null).StartsWith("지렁이"), $"E opens the cloth at it: {pouch.Offer(null)}");
            yield return Shot("bag-worm");
            yield return Press(Key.Tab); yield return Wait(1);
            Expect(On<Camper>().HandsFree, "and Tab folds it");
            yield return TakenOut();
        }

        IEnumerator Leaf(string name)
        {
            var all = On<Belongings>();
            yield return Press(Key.I); yield return Wait(1.2f);
            Expect(all.Open, "open");
            for (int g = 0; g < 4 && all.Open; g++)
            {
                yield return Wheel(-1); yield return Wait(0.6f);
                Log($"{all.At}: {string.Join(" | ", all.Rows.Select(r => $"{r.name} {r.many}{(WorkbenchPage.Drawn(r.key) ? "" : " NO DRAWING " + r.key)}"))}; {all.Note}");
                yield return Shot($"{name}-{all.At}");
                if (g < 3) { yield return Hold(0.08f); yield return Wait(0.4f); }
            }
        }

        IEnumerator CarriedAgain()
        {
            FindAnyObjectByType<Day>().Show(4 * 24 + 22.5); yield return Wait(2);
            yield return Leaf("bag2");
            Expect(On<Belongings>().Rows.Count > 0, "what one has is there after a new start");
        }

        /// The trader comes, one fish is handed over and tea taken with the keys, the trader nods and is gone at four.
        IEnumerator Barter()
        {
            // The world stands still while the list lies open, so by the real clock.
            IEnumerator Tap(Key key) { down.Add(key); Send(); yield return new WaitForSecondsRealtime(0.1f); down.Remove(key); Send(); yield return new WaitForSecondsRealtime(0.3f); }
            var (day, trader, camper) = (FindAnyObjectByType<Day>(), On<Trader>(), On<Camper>());
            Vector3 lies = trader.boat.position, land = trader.boat.forward;
            Look(player.transform.position * 2 - lies); // nobody sees the boat come
            day.Show(33); yield return Wait(1);
            Expect(trader.boat.gameObject.activeSelf, "the boat is there at nine on the second day");
            for (int i = 0; i < 2; i++) camper.GiveFish(1.2f, "산천어");
            yield return Go(lies + land * 2.9f, lies + Vector3.up * 0.4f); yield return Wait(1.5f);
            yield return Shot("trade-come");
            yield return Press(Key.E); yield return new WaitForSecondsRealtime(1.2f);
            Expect(Frame.Laid, "E opens the list");
            var (tally, fish) = (Trade.Tally, camper.FishInBag);
            yield return Shot("trade-before");
            yield return Tap(Key.Enter);
            Expect(Trade.Tally > tally && camper.FishInBag == fish - 1, $"a fish for {Trade.Tally - tally}, {camper.FishInBag} of {fish} left in the bag");
            for (int i = 0; i < 6; i++) { yield return Shot($"trade-nod{i}"); yield return new WaitForSecondsRealtime(0.15f); }
            yield return Tap(Key.Enter);
            yield return Tap(Key.Escape); yield return Wait(0.3f);
            Expect(!Frame.Laid && Time.timeScale == 1, "Esc folds it and the world goes on");
            trader.Open(false); yield return new WaitForSecondsRealtime(0.4f);
            (tally, fish) = (Trade.Tally, Trade.Have(Ware.Tea));
            yield return Tap(Key.Enter); // the first line: tea
            Expect(Trade.Have(Ware.Tea) > fish && Trade.Tally < tally, $"tea {Trade.Have(Ware.Tea)}, tally {tally} to {Trade.Tally}");
            yield return Shot("trade-after");
            yield return Tap(Key.Escape);
            Look(player.transform.position * 2 - lies);
            day.Show(40); yield return Wait(1);
            Expect(!trader.boat.gameObject.activeSelf, "the boat is gone at four");
        }

        /// Where one can stand beside the bench, away from the fire first, and the bench.
        (Vector3 stand, Vector3 round) AtBench()
        {
            var hearth = FindAnyObjectByType<Campfire>().transform.position;
            var round = FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(s => s.kind == CampSpot.Kind.Bench).transform.position;
            var out_ = Vector3.ProjectOnPlane(round - hearth, Vector3.up).normalized;
            var stand = new[] { 0, 45, -45, 90, -90, 135, -135 }.Select(a => On(round + Quaternion.Euler(0, a, 0) * out_ * 1.1f)).FirstOrDefault(p => !Physics.CheckSphere(p + Vector3.up * 0.9f, 0.3f, ~0, QueryTriggerInteraction.Ignore));
            Expect(stand != Vector3.zero, "there is room to stand at the bench");
            return (stand, round);
        }

        /// The page opened with E, the row of the camp's things found with the left button and the wheel.
        IEnumerator Row(Vector3 stand, Vector3 round, string key, Recipes.Group group = Recipes.Group.Camp)
        {
            var bench = On<Workbench>();
            yield return Go(stand, round + Vector3.up * 0.3f);
            yield return Press(Key.E); yield return Wait(0.6f);
            Expect(bench.Open, "E opens the page at the bench");
            if (!bench.Open) yield break;
            for (int i = 0; i < 6 && bench.Board.group != group; i++) yield return Hold(0.08f);
            for (int i = 0; i < 40 && bench.Board.Picked?.key != key; i++) { yield return Wheel(-1); yield return Wait(0.15f); } // under 0.2 s of quiet it is one swipe
            Expect(bench.Board.Picked is { can: true } it && it.key == key, $"the row chosen: {bench.Board.Picked?.name}, can {bench.Board.Picked?.can}");
        }

        const string Cloths = "day-left.txt";
        static string Hangs() => string.Join(" | ", DayCloth.All.Select(c => $"{c.reach}: {string.Join(", ", c.fish.Select(f => $"{f.kind} {f.kg:0.00} {f.hours:0.0}"))}; empty {DayCloth.Words(DayCloth.Empty(c))}"));

        /// The day of a water (DayCloth): on the third day the dawn's fish begins the cloth, on the fourth the corner names the water at its evening, and the evening's fish is printed beside the first.
        IEnumerator DayOfWater()
        {
            var (day, bench, making, camper, guide) = (FindAnyObjectByType<Day>(), On<Workbench>(), On<Making>(), On<Camper>(), On<Guide>());
            var kept = Of<object>(guide, "kept"); // the first two days' goals are behind
            foreach (var what in new[] { "slept", "boat", "bait", "rod", "ate", "cast" }) kept.GetType().GetField(what).SetValue(kept, true);
            var (stand, round) = AtBench();
            if (stand == Vector3.zero) yield break;
            string met = "";
            void Caught(float kg)
            {
                met = Returns.Met("산천어", Beats.Bend, kg, Angler.Catches, Save.Clock()); // as Angler says it with a fish landed
                Angler.Catches.Add(new Catch { kind = "산천어", kg = kg, hours = Save.Clock(), where = "개울", reach = Beats.Bend });
                camper.GiveFish(kg, "산천어"); Stuff.Put(Food.Coal);
            }
            IEnumerator Print(string name)
            {
                int had = DayCloth.All.Sum(c => c.fish.Count);
                yield return Row(stand, round, "DayCloth");
                if (!bench.Open) yield break;
                yield return Wait(0.5f); yield return Shot($"day-{name}-page");
                yield return Press(Key.E); yield return Wait(0.6f);
                Expect(!bench.Open && making.Busy, $"{name}: the page closes and the hands begin");
                float next = 0;
                for (float t = 0; (making.Busy || On<Walker>().Seated) && t < 15; t += Time.deltaTime) { if (t >= next) { next += 0.8f; yield return Shot($"day-{name}-{t:00.0}"); } yield return null; }
                Expect(DayCloth.All.Sum(c => c.fish.Count) == had + 1 && !making.Busy, $"{name}: {Hangs()}");
            }

            day.Show(48 + 5.5f); yield return Wait(1);
            Stuff.Put(Food.Cord); Caught(0.3f);
            yield return Print("dawn");
            day.Show(72 + 6.5f); yield return Wait(1.5f);
            Expect(Wishes.Of(3, Angler.Catches).Exists(w => w.wish.Words.Contains(Beats.Bend) && w.wish.Words.Contains("저녁") && w.wish.Words.Contains(DayCloth.Plan)), "the next morning it is a wish: " + string.Join(" / ", Wishes.Of(3, Angler.Catches).Select(w => w.wish.Words)));
            day.Show(72 + 17.7f); yield return Wait(1.5f);
            var corner = Of<string>(guide, "wish");
            Expect(corner?.Contains(Beats.Bend) == true && corner.Contains(DayCloth.Plan), "in its hour the corner has it: " + corner);
            yield return Shot("day-corner");
            Caught(0.6f);
            Expect(met.Contains("저녁 칸에 찍을 수 있다"), "said with the evening's fish" + met);
            yield return Print("evening");
            var line = GameObject.Find("Fish prints");
            Expect(line, "the line is up");
            if (line) { yield return Go(line.transform.position + line.transform.forward * 1.5f, line.transform.position + Vector3.up * 1.15f); yield return Wait(1); yield return Shot("day-line"); }
            Save.Write();
            File.WriteAllText(Path.Combine(folder, Cloths), Hangs());
        }

        IEnumerator DayAgain()
        {
            string left = File.ReadAllText(Path.Combine(folder, Cloths));
            Expect(DayCloth.Open != null && Hangs() == left, $"as it was left: {left}, now {Hangs()}");
            var line = GameObject.Find("Fish prints");
            Expect(line, "the line is up");
            if (line) { yield return Go(line.transform.position + line.transform.forward * 1.5f, line.transform.position + Vector3.up * 1.15f); yield return Wait(1); yield return Shot("day2-line"); }
            // The next one opens a save that knows nothing of it.
            foreach (string field in new[] { "owners", "kept" }) ((IDictionary)typeof(Save).GetField(field, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Remove("day cloths");
            Save.Write();
        }

        /// The rings of thread on the rods (Deeds): on the eighth day the full day of a water and an old fish, each wound at the bench with the keys, then seen on every rod.
        IEnumerator Rings()
        {
            var (bench, making, angler) = (On<Workbench>(), On<Making>(), On<Angler>());
            var (stand, round) = AtBench();
            if (stand == Vector3.zero) yield break;
            FindAnyObjectByType<Day>().Show(7 * 24 + 9); yield return Wait(1);
            foreach (int hour in new[] { 5, 18, 22 }) { Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.3f, hours = 5 * 24 + hour, where = "개울", reach = Beats.Bend }); DayCloth.Print(DayCloth.Next(Angler.Catches).Value); }
            Diary.Saw("old 무지개송어 on", 6 * 24 + 18);
            Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 2.6f, hours = 6 * 24 + 18.2, where = "동쪽 물가", reach = Beats.Shore });
            Expect(Stuff.Have(Food.Thread) == 0 && Gear.Wants(Food.Thread), "the trader's thread is asked for");
            for (int i = 0; i < 2; i++) { Stuff.Put(Food.Thread); Stuff.Put(Food.Resin); }
            for (int n = 1; n <= 2; n++)
            {
                yield return Row(stand, round, "Rings", Recipes.Group.Tackle);
                if (!bench.Open) yield break;
                Log($"row: {bench.Board.Picked?.gain}");
                yield return Wait(0.5f); yield return Shot($"rings-{n}-page");
                yield return Press(Key.E); yield return Wait(4);
                Expect(!bench.Open && making.Busy, "the page closes and the hands begin");
                yield return Shot($"rings-{n}-hands");
                for (float t = 0; making.Busy && t < 20; t += Time.deltaTime) yield return null;
                Expect(Gear.Level(Gear.Thing.Rings) == n && Deeds.Wound.Count == n, $"{n}: {string.Join(", ", Deeds.Wound.Select(Deeds.Words))}");
            }
            yield return OnTheRods("rings");
            Save.Write();
        }

        IEnumerator OnTheRods(string name)
        {
            var (angler, hearth) = (On<Angler>(), FindAnyObjectByType<Campfire>().transform.position);
            yield return Go(hearth + new Vector3(4, 0, 0), hearth + new Vector3(12, 0, 0));
            foreach (var way in new[] { Tackle.Float, Tackle.Lure, Tackle.Fly }) { angler.TakeUp(way, true); yield return Wait(2); yield return Shot($"{name}-{way}"); }
        }

        IEnumerator RingsAgain()
        {
            Expect(Gear.Level(Gear.Thing.Rings) == 2 && string.Join("|", Deeds.Wound) == "spate|water 개울 굽이", "as they were left: " + string.Join("|", Deeds.Wound));
            yield return OnTheRods("rings2");
        }

        /// The nearest beach with nothing between it and the water where the float is to fall, and that water; zero when there is none.
        (Vector3 stand, Vector3 water) Beach()
        {
            var from = player.transform.position;
            var (stand, water) = (Vector3.zero, Vector3.zero);
            for (int i = 0; i < 12000 && stand == Vector3.zero; i++)
            {
                var way = Quaternion.Euler(0, i % 40 * 9, 0) * Vector3.forward;
                var p = from + way * (5 + i / 40 * 0.5f);
                if (Ground(p) is < 0.1f or > 0.35f || Ground(p + way * 8) > -0.8f || Ground(p + way * 16) > -1.2f) continue;
                bool Clear(float yaw) => !Physics.SphereCast(On(p) + Vector3.up * 1.6f, 0.4f, Quaternion.Euler(0, yaw, 0) * way * 18 + Vector3.down * 1.5f, out _, 18, ~0, QueryTriggerInteraction.Ignore);
                if (Clear(0) && Clear(-12) && Clear(12)) (stand, water) = (On(p), new Vector3(p.x, 0, p.z) + way * 14);
            }
            Expect(stand != Vector3.zero, "there is a beach before deep water");
            return (stand, water);
        }

        /// The polarised glasses (Glasses) with the real key and the pad's button: on and off at a clear noon, the photographs on the same button left as they were; then worn by the lantern at night and in the boat by day.
        IEnumerator Polarised()
        {
            var (day, lamp, boat, photos) = (FindAnyObjectByType<Day>(), On<Lantern>(), FindAnyObjectByType<Boat>(), Of<Prints>(On<PhotoCamera>(), "prints"));
            var (stand, water) = Beach();
            if (stand == Vector3.zero) yield break;
            var way = Vector3.ProjectOnPlane(water - stand, Vector3.up).normalized;
            int clear = Enumerable.Range(1, 60).FirstOrDefault(d => Weather.At(d * 24 + 12) is var w && w.Rain <= 0 && w.Cloud < 0.15f);
            Expect(clear > 0, $"a clear noon on day {clear}");
            void Worn(bool on, string how) => Expect(Glasses.Worn == on && Trade.Worn == on && Glasses.On == (on ? 1 : 0), $"{how}: worn {Glasses.Worn}, kept {Trade.Worn}, seen {Glasses.On:0.00}");

            var book = Trade.Kept(); book.have[(int)Ware.Glasses] = 1; Trade.Restore(book);
            day.Show(clear * 24 + 12); yield return Go(stand, stand + way * 5);
            for (float t = 0; On<Walker>().HandsFull && t < 15; t += Time.deltaTime) yield return null;
            yield return Wait(4);
            Worn(false, "before");
            yield return Shot("glasses-off");
            down.Add(Key.G); Send();
            float begun = Time.time;
            for (int i = 0; i < 7; i++)
            {
                while (Time.time - begun < i * 0.1f) yield return null;
                yield return Shot($"glasses-{i}");
                Log($"      picture {i}: {Time.time - begun:0.00} s, seen {Glasses.On:0.00}");
            }
            down.Remove(Key.G); Send(); yield return Wait(0.3f);
            Worn(true, "G");
            yield return Press(Key.G); yield return Wait(0.8f);
            Worn(false, "G again");

            Photos.Keep(Enumerable.Repeat(new Color32(90, 110, 120, 255), 300 * 200).ToArray(), 300, 200); yield return Wait(0.5f); // without one the button only says that there is none
            var pad = InputSystem.AddDevice<Gamepad>();
            void Right(bool on) => InputSystem.QueueStateEvent(pad, on ? new GamepadState(GamepadButton.DpadRight) : new GamepadState());
            Right(true); yield return Wait(0.6f); Right(false); yield return Wait(0.8f);
            Worn(true, "right on the cross held");
            Expect(!photos.InHand && !On<Walker>().HandsFull, "held: no photographs");
            Right(true); yield return Wait(0.1f); Right(false); yield return Wait(1);
            Expect(photos.InHand, "a short press: the photographs");
            Worn(true, "a short press leaves them on");
            yield return Shot("glasses-photographs");
            Right(true); yield return Wait(0.1f); Right(false); yield return Wait(1);
            Expect(!photos.InHand && !On<Walker>().HandsFull, "and again: put away");
            Worn(true, "still on");
            yield return Press(Key.LeftShift); // back to the keys first: a pad gone while in use makes the game wait (Frame, lost)
            InputSystem.RemoveDevice(pad);

            lamp.Use(lamp.lantern.GetComponentInChildren<CampSpot>()); yield return Wait(0.3f);
            typeof(Lantern).GetMethod("Drop", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(lamp, new object[] { new Pose(On(stand + Vector3.Cross(way, Vector3.up) * 1.4f), Quaternion.identity) });
            day.Show(clear * 24 + 22.5f); yield return Go(stand, stand + way * 5); yield return Wait(6); // the eye gets used to the leap
            Expect(lamp.flame.enabled, "the lantern burns"); Worn(true, "by night");
            yield return Shot("glasses-night");

            float out_ = Enumerable.Range(8, 30).Select(i => i * 5f).FirstOrDefault(d => Ground(stand + way * d) < -2);
            Expect(out_ > 0, $"open water {out_:0} m out");
            day.Show((clear + 1) * 24 + 12);
            for (int d = clear + 1; d < clear + 60; d++) if (Weather.At(d * 24 + 12) is var w && w.Rain <= 0 && w.Cloud < 0.15f) { day.Show(d * 24 + 12); break; }
            boat.Crewed = true; boat.Lay(new Pose(new Vector3(stand.x, 0, stand.z) + way * out_, Quaternion.LookRotation(way))); yield return Wait(5);
            Expect(On<Rower>().Aboard, "sits in the boat"); Worn(true, "in the boat");
            Look(boat.transform.position + way * 8); yield return Wait(0.5f);
            yield return Shot("glasses-boat");
        }

        /// A fly after the day's fish (FlyBook), on two evenings, tied at the bench with the keys: the second of the same insect takes the first one's place on the wheel, and the notebook keeps both.
        /// The float on the water as one sees it, at noon, at dusk and by night, the eye on it: cast from the beach with the button.
        IEnumerator Afloat()
        {
            var (day, angler) = (FindAnyObjectByType<Day>(), On<Angler>());
            var (stand, water) = Beach();
            if (stand == Vector3.zero) yield break;
            angler.bot = true;
            foreach (float hour in new[] { 12.5f, 19.6f, 22.5f })
            {
                day.Show(24 + hour); yield return Go(stand, water); yield return Wait(6); // the eye gets used to the leap
                // What the cast is made of, frame by frame: how long it loaded while ready, the frame times, the rig at the tip, and what it was thrown with.
                var canThrow = typeof(Angler).GetProperty("CanThrow", BindingFlags.NonPublic | BindingFlags.Instance);
                float held = 0, readyFor = 0, longest = 0; int frames = 0;
                var rigAt = angler.Sim.FloatPosition - angler.Tip;
                angler.Hold = true;
                // Until the angler's own load is 0.8 s, not for 0.8 s of the clock: Angler counts at most 0.1 s a frame, and in slow frames a
                // held second loaded less (catch m0101f, qa, qb).
                for (float t0 = Time.realtimeSinceStartup; Of<float>(angler, "load") < 0.8f && Time.realtimeSinceStartup - t0 < 3; )
                {
                    yield return null;
                    float dt = Mathf.Min(Time.deltaTime, 0.1f);
                    (held, frames, longest) = (held + dt, frames + 1, Mathf.Max(longest, Time.deltaTime));
                    if ((bool)canThrow.GetValue(angler)) readyFor += dt;
                }
                float load = Of<float>(angler, "load");
                angler.Hold = false;
                for (int i = 0; i < 60 && !Of<bool>(angler, "thrown"); i++) yield return null;
                var at = Of<Vector3>(angler, "throwAt");
                Log($"      {hour}: held {held:0.00} s of game time in {frames} frames (longest {longest * 1000:0} ms), ready for {readyFor:0.00} s, load {load:0.00} s; thrown {Of<bool>(angler, "thrown")} at {at.magnitude:0.0} m/s; rig {rigAt.magnitude:0.00} m from the tip before ({rigAt.x:+0.00;-0.00}, {rigAt.y:+0.00;-0.00}, {rigAt.z:+0.00;-0.00}); line {angler.Sim.LineLength:0.0} m; eye pitch {Eye.eulerAngles.x:0.0}");
                yield return Wait(6);
                var bobber = Of<Transform>(angler, "bobber");
                Expect(angler.Sim.Fish != FishState.Landed && Mathf.Abs(bobber.position.y) < 0.4f && Vector3.Distance(bobber.position, stand) > 7, $"{hour}: the float lies {Vector3.Distance(bobber.position, stand):0.0} m off");
                yield return Shot($"afloat-{hour}");
                Look(bobber.position); yield return Big($"afloat-{hour}-big", 1);
                for (float t = 0; angler.Sim.LineLength > 1.2f && t < 40; t += Time.deltaTime) { angler.Reel = true; yield return null; } // wound in
                yield return Wait(2); // to the end
                angler.Reel = false; yield return Wait(2);
            }
        }

        /// One whole catch on the float rod as the player sees it, a clear 08:00 from the beach Afloat finds: a worm, a picture every 0.25 s
        /// from the cast to the fish let go (catch-000.jpg on, 1280x720, and catch.txt with what each shows), struck as the float goes,
        /// drawn in while the line is under 7 N, let go from the hand. Unity's random seeded first, so the same fish comes every run; the
        /// wait for it is cut to half a second (as TacklePlay's bait does), its bite, strength and the strike window are the sim's own.
        /// As Catch, but the fish once on is left 2.5 s on slack line without winding: does the line's sign go to red pieces (LineSign)?
        IEnumerator Slack() { slacking = true; return Catch(); }
        bool slacking;
        IEnumerator Catch()
        {
            var (day, angler) = (FindAnyObjectByType<Day>(), On<Angler>());
            var (stand, water) = Beach();
            if (stand == Vector3.zero) yield break;
            angler.bot = true;
            // The first day whose 08:00 is clear: no rain, little low cloud.
            int clear = Enumerable.Range(1, 40).FirstOrDefault(d => Weather.At(d * 24 + 8) is var w && w.Rain <= 0 && w.Cloud < 0.15f);
            Expect(clear > 0, $"a clear 08:00 on day {clear}");
            day.Show(clear * 24 + 8);
            yield return Go(stand, water); yield return Wait(4);
            if (angler.Way != Tackle.Float) { angler.Change(Tackle.Float); yield return Wait(1.6f); }
            angler.PutOn(Food.Worm);
            yield return Wait(1);
            Random.InitState(1231);
            var notes = new System.Text.StringBuilder();
            int shot = 0; bool filming = true;
            IEnumerator Film()
            {
                while (filming)
                {
                    yield return Shot($"catch-{shot:000}");
                    notes.AppendLine($"{shot:000} {Time.time:0.00} s {angler.Sim.Fish} tension {angler.Sim.Tension:0.0} N line {angler.Sim.LineLength:0.0} m kneeling {angler.Kneeling} lifted {angler.Lifted:0.00}");
                    shot++;
                    yield return Wait(0.25f);
                }
            }
            StartCoroutine(Film());
            angler.Hold = true; // until the angler's own load is 1.35, some 13 m: at 1.0 it came down where it is too shallow for any bite (a0103)
            for (float t0 = Time.realtimeSinceStartup; Of<float>(angler, "load") < 1.35f && Time.realtimeSinceStartup - t0 < 4; ) yield return null;
            angler.Hold = false;
            yield return Wait(5);
            typeof(Angler).GetField("wait", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(angler, 0.5f);
            for (int tries = 0; tries < 3 && angler.Sim.Fish != FishState.Hooked; tries++)
            {
                float begun = Time.time;
                while (angler.Sim.Fish != FishState.Taking && Time.time - begun < 40) yield return null;
                yield return Wait(0.4f);
                angler.Hold = true; yield return null; yield return null; angler.Hold = false; yield return null;
                yield return Wait(0.3f);
            }
            Expect(angler.Sim.Fish == FishState.Hooked, $"hooked: {Of<string>(angler, "kind")} {angler.Kilograms:0.00} kg");
            if (slacking) { Log("      left on slack line, not wound, for 2.5 s"); angler.Reel = false; yield return Wait(2.5f); }
            float fought = Time.time;
            while (angler.Sim.Fish == FishState.Hooked && Time.time - fought < 70) { angler.Reel = angler.Sim.Tension < 7; yield return null; }
            angler.Reel = false;
            Expect(angler.Sim.Fish == FishState.Landed, $"landed after {Time.time - fought:0} s");
            yield return Wait(2.4f);
            // One lets a fish go standing in the water: a step in, as the words say, then the right button.
            var into = stand;
            for (float step = 0; step < 6 && Ground(into) > -0.15f; step += 0.2f) into = stand + (water - stand).normalized * step;
            for (float gone = 1; gone < Vector3.Distance(stand, into); gone++) yield return Go(Vector3.MoveTowards(stand, into, gone), water); // in steps: 3 m at once is a fall, which drops the fish (Angler.fell)
            yield return Go(into, water); yield return Wait(1);
            angler.Reel = true; yield return null; yield return null; angler.Reel = false; // let go
            // 12 s by the angler's own clock, which slow frames hold back as they do the letting go.
            for (float since = Of<float>(angler, "clock"); (angler.Kneeling || Of<float>(angler, "clock") - since < 1) && Of<float>(angler, "clock") - since < 12; ) yield return null;
            yield return Wait(1.5f);
            filming = false;
            yield return Wait(0.3f);
            File.WriteAllText(Path.Combine(folder, "catch.txt"), notes.ToString());
            Expect(!angler.Kneeling, $"let go, {shot} pictures");
        }

        /// Bands on the quill float (FloatBook): a crucian's in resin and the next day a carp's in charcoal, each at the bench with the keys, one a day, then the notebook's page of the float.
        IEnumerator Bands()
        {
            var (bench, making) = (On<Workbench>(), On<Making>());
            var (stand, round) = AtBench();
            if (stand == Vector3.zero) yield break;
            Gear.Made(Gear.Thing.Float);
            Stuff.Put(Food.Resin); Stuff.Put(Food.Coal);
            int n = 0;
            foreach (var (kind, kg) in new[] { ("붕어", 0.4f), ("잉어", 3f) })
            {
                double day = (2 + n) * 24;
                FindAnyObjectByType<Day>().Show(day + 19.6f); yield return Wait(8); // the eye gets used to the leap from noon
                Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = day + 17, where = "동쪽 물가", reach = Beats.Shore, by = "bait:" + (int)Food.Worm });
                yield return Row(stand, round, "Band", Recipes.Group.Tackle);
                if (!bench.Open) yield break;
                Log($"row: {bench.Board.Picked?.gain}");
                yield return Wait(0.5f); yield return Shot($"floatbook-{n}-page");
                yield return Press(Key.E); yield return Wait(3);
                Expect(!bench.Open && making.Busy, "the page closes and the hands begin");
                yield return Shot($"floatbook-{n}-hands");
                for (float t = 0; making.Busy && FloatBook.All.Count == n && t < 20; t += Time.deltaTime) yield return null;
                yield return Wait(0.5f); yield return Shot($"floatbook-{n}-done");
                for (float t = 0; making.Busy && t < 20; t += Time.deltaTime) yield return null;
                n++;
                Expect(FloatBook.All.Count == n && FloatBook.All[^1].kind == kind && FloatBook.Fresh(Angler.Catches, Save.Clock()) == null, $"{n} bands, no more today: {FloatBook.Line(FloatBook.All[^1])}");
            }
            Expect(Stuff.Have(Food.Resin) == 0 && Stuff.Have(Food.Coal) == 0, "resin and charcoal are used");
            _ = On<Notebook>().From; // asked once more it says where it will open: by the fire that is the gear
            int turns = (Notebook.FloatAt - On<Notebook>().From + Notebook.Spreads) % Notebook.Spreads;
            yield return Press(Key.N); yield return Wait(2);
            for (int i = 0; i < turns; i++) { yield return Press(Key.E); yield return Wait(1); }
            yield return Shot("floatbook-notebook"); yield return Press(Key.N); yield return Wait(1);
            Save.Write();
        }

        /// The pages of the places (WaterPage) in the hand: by day with nothing, then three and twenty fish, at noon, at dusk and by night at the fire.
        IEnumerator WatersOnPaper()
        {
            var day = FindAnyObjectByType<Day>();
            Angler.Catches.Clear();
            // Out of the fire's reach the book opens at its first page; by the fire where something can be made.
            IEnumerator Leaf(string name, float hour, params int[] spreads)
            {
                day.Show(hour); yield return Wait(8);
                _ = On<Notebook>().From;
                int at = On<Notebook>().From;
                yield return Press(Key.N); yield return Wait(2);
                foreach (int to in spreads)
                {
                    while (at != Notebook.PlacesAt + to) { yield return Press(Key.E); yield return Wait(1); at = (at + 1) % Notebook.Spreads; }
                    yield return Wait(1); yield return Shot($"waters-{name}-{to}");
                }
                yield return Press(Key.N); yield return Wait(1);
            }
            yield return Leaf("none", 60, 0, 1, 2, 3);
            Vector2 shore = new(995, 30);
            void Fish(int n, float x, float z, float hour, global::Lie lie, string kind, string reach) =>
                Angler.Catches.Add(new Catch { kind = kind, kg = 0.2f + 0.1f * (n % 9), hours = n % 6 * 24 + hour, where = "동쪽 물가", reach = reach, by = "bait:6", x = x, z = z, lie = (int)lie });
            for (int i = 0; i < 3; i++) Fish(i, shore.x + i * 3, shore.y - i * 4, 18.5f, global::Lie.Drop, "붕어", Beats.Shore);
            yield return Leaf("three", 84, 0);
            for (int i = 3; i < 20; i++) Fish(i, shore.x - 25 + i * 37 % 40, shore.y - 40 + i * 23 % 75, i % 3 == 0 ? 6 : 18.5f, i % 2 == 0 ? global::Lie.Drop : global::Lie.None, i % 3 == 0 ? "잉어" : "피라미", Beats.Shore);
            var bend = Brook.Down[Brook.Bend];
            for (int i = 0; i < 6; i++) { var p = bend.at + bend.along * (i * 1.3f - 3); Fish(i, p.x, p.y, 6, global::Lie.Stone, "산천어", Beats.Bend); }
            yield return Leaf("twenty", 132, 0, 2);
            yield return Leaf("dusk", 139.9f, 0);
            var (stand, _) = AtBench();
            if (stand != Vector3.zero) yield return Go(stand, FindAnyObjectByType<Campfire>().transform.position);
            yield return Leaf("fire", 142.5f, 0);
            Save.Write();
        }

        /// The notebook leafed on, back and from tab to tab, by the keys and the wheel, and the hands still hold the same rod after it.
        IEnumerator Tapped(Key key) { down.Add(key); Send(); yield return new WaitForSecondsRealtime(0.1f); down.Remove(key); Send(); yield return new WaitForSecondsRealtime(0.4f); }

        /// Down the trader's list to the row of the request, and Enter.
        IEnumerator Favoured()
        {
            for (int i = 0; i < 30; i++)
            {
                var page = Of<Page>(FindAnyObjectByType<Frame>(), "page");
                if (page == null || Of<System.Collections.Generic.List<Page.Line>>(page, "lines")[page.At].name.StartsWith("부탁")) break;
                yield return Tapped(Key.S);
            }
            yield return Tapped(Key.Enter);
        }

        /// What the trader asks for (Favours): asked on the second visit, in the notebook and the corner, given on the third and thanked for, a story on the page of its water.
        IEnumerator Asked()
        {
            var (day, trader, camper) = (FindAnyObjectByType<Day>(), On<Trader>(), On<Camper>());
            Vector3 lies = trader.boat.position, land = trader.boat.forward;
            IEnumerator Visit(int n)
            {
                Look(player.transform.position * 2 - lies); // nobody sees the boat come
                day.Show(n * 24 + 9); yield return Wait(1);
                yield return Go(lies + land * 2.9f, lies + Vector3.up * 0.4f); yield return Wait(1.5f);
                yield return Press(Key.E); yield return new WaitForSecondsRealtime(1.2f);
                Expect(Frame.Laid, "E opens the list");
            }
            void Caught(string kind, float kg, string reach) { Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = Save.Clock(), where = reach, reach = reach, by = "bait:6" }); camper.GiveFish(kg, kind); }
            day.Show(60); Caught("산천어", 0.3f, Beats.Bend);
            yield return Visit(3);
            yield return Shot("favour-list");
            yield return Favoured();
            Expect(Favours.Open?.key == "wood", $"asked for: {Favours.Open?.want}");
            yield return Shot("favour-asked");
            yield return Tapped(Key.Escape); yield return Wait(1);
            Expect(!Frame.Laid && Wishes.Of(3, Angler.Catches).Exists(w => w.wish.Asked), "a wish of this very day: " + string.Join(" / ", Wishes.Of(3, Angler.Catches).Select(w => w.wish.Words)));
            Look(player.transform.position * 2 - lies); yield return Wait(8);
            _ = On<Notebook>().From;
            yield return Press(Key.N); yield return Wait(2);
            for (int i = 0; i < Notebook.Spreads && On<Notebook>().At != 0; i++) { yield return Press(Key.E); yield return Wait(1); }
            yield return Wait(1); yield return Shot("favour-days");
            yield return Press(Key.N); yield return Wait(1);
            day.Show(3 * 24 + 18.4f); Caught("붕어", 0.35f, Beats.Wood); yield return Wait(1);
            int bag = camper.FishInBag;
            yield return Visit(6);
            yield return Favoured();
            Expect(Favours.Open == null && Favours.Thanked.Count == 1 && camper.FishInBag == bag - 1 && camper.Bag.All(f => f.kind != "붕어"), $"given: {Favours.Thanked.Count}, {camper.FishInBag} of {bag} left");
            yield return Shot("favour-thanks");
            Expect(!Favours.Due(Save.Clock(), true) && Favours.Story(Beats.Wood) != null, "no second one on this visit; the story is there");
            yield return Tapped(Key.Escape); yield return Wait(1);
            yield return Visit(8); yield return Favoured();
            Expect(Favours.Open is { } next && next.key != "wood", $"then: {Favours.Open?.want}");
            yield return Shot("favour-next");
            yield return Tapped(Key.Escape); yield return Wait(0.5f);
            Save.Write();
            File.WriteAllText(Path.Combine(folder, "favour-left.txt"), $"{Favours.Open?.key} {Favours.Thanked.Count}");
        }

        IEnumerator AskedAgain()
        {
            string left = File.ReadAllText(Path.Combine(folder, "favour-left.txt"));
            Expect($"{Favours.Open?.key} {Favours.Thanked.Count}" == left, $"as it was left: {left}");
            yield break;
        }

        IEnumerator LeafThrough()
        {
            var book = On<Notebook>();
            var way = On<Angler>().Way;
            while (On<Walker>().HandsFull) yield return null;
            yield return Wait(1);
            _ = book.From;
            int at = book.From;
            yield return Press(Key.N); yield return Wait(1);
            IEnumerator Then(string how, IEnumerator press, int to)
            {
                yield return press; yield return Wait(1);
                Expect(book.At == to, $"{how}: spread {book.At}, should be {to}");
                yield return Shot($"tabs-{how}");
                at = to;
            }
            int n = Notebook.Spreads;
            yield return Then("on", Press(Key.E), (at + 1) % n);
            yield return Then("back", Press(Key.Q), (at + n - 1) % n);
            yield return Then("wheel", Wheel(-1), Leaves.Asked(at, n, Notebook.Begins, false, false, true, 0));
            yield return Then("key", Press(Key.F), Leaves.Asked(at, n, Notebook.Begins, false, false, true, 0));
            yield return Then("wheel-up", Wheel(1), Leaves.Asked(at, n, Notebook.Begins, false, false, false, 1));
            yield return Press(Key.N); yield return Wait(1);
            Expect(!On<Walker>().HandsFull && On<Angler>().Way == way, "closed, and the same rod in the hands");
        }

        IEnumerator WatersAgain()
        {
            Expect(Angler.Catches.Count == 26 && Angler.Catches.TrueForAll(Spots.Noted) && Angler.Catches.Exists(c => c.lie == (int)global::Lie.Stone), $"{Angler.Catches.Count} fish with their spots");
            yield break;
        }

        IEnumerator BandsAgain()
        {
            Expect(string.Join("|", FloatBook.Now.Select(b => b.kind)) == "붕어|잉어" && FloatBook.Told(Angler.Catches).Count == 2, "as they were left: " + string.Join("|", FloatBook.All.Select(b => b.kind)));
            var bands = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(r => r.name == Angler.BandsName);
            Expect(bands && bands.enabled && bands.sharedMaterials.Length == 2, "and are on the float");
            yield return Shot("floatbook2-hand");
        }

        IEnumerator TiedAfter()
        {
            var (bench, tying, angler, pouch) = (On<Workbench>(), On<Tying>(), On<Angler>(), On<Pouch>());
            var (stand, round) = AtBench();
            if (stand == Vector3.zero) yield break;
            var days = Enumerable.Range(10, 80).Where(d => Hatches.Now(d * 24 + 18.5, Weather.At(d * 24 + 18.5).Rain) == Insect.Midge).Take(2).ToArray();
            for (int n = 0; n < 2; n++)
            {
                FindAnyObjectByType<Day>().Show(days[n] * 24 + 19.6f); yield return Wait(1);
                if (n > 0) Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.5f, hours = days[n] * 24 + 5.8, where = "개울", reach = Beats.Bend, by = "tied:0:0.7:0" });
                Angler.Catches.Add(new Catch { kind = "산천어", kg = 0.3f, hours = days[n] * 24 + 18.4, where = "개울", reach = Beats.Bend, by = "fly:1" });
                pouch.Put(Food.Feather); pouch.Put(Food.Hair);
                yield return Row(stand, round, "Fly", Recipes.Group.Bait);
                if (!bench.Open) yield break;
                Log($"row: {bench.Board.Picked?.gain}");
                yield return Press(Key.E); yield return Wait(2);
                Expect(tying.Busy, "the hands begin: " + tying.Offer(null));
                yield return Shot($"flybook-{n}-vice"); yield return Wait(2);
                yield return Press(Key.E); yield return Wait(1);
                Expect(FlyBook.All.Count == n + 1 && angler.Tied.Count == 1 && angler.FlyName == FlyBook.Name(FlyBook.All[n]), $"{FlyBook.All.Count} in the book, {angler.Tied.Count} on the wheel, on the line {angler.FlyName}");
            }
            Log(FlyBook.Story(Openings.Midge, Angler.Catches));
            yield return Press(Key.N); yield return Wait(2); yield return Shot("flybook-days"); yield return Press(Key.N); yield return Wait(1);
            Save.Write();
        }

        IEnumerator TiedAgain()
        {
            var angler = On<Angler>();
            Expect(FlyBook.All.Count == 2 && angler.Tied.Count == 1 && angler.FlyName == FlyBook.Name(FlyBook.All[1]) && FlyBook.Of(0, Angler.Catches).Count == 1, $"as they were left: {FlyBook.All.Count}, {angler.FlyName}");
            yield return Shot("flybook2-hand");
        }

        /// One of the two old fish as a wish (Elders): seen on the third evening, looked for on the fourth, frightened, lost on the seventh, tried again on the ninth. The corner and the notebook each time.
        IEnumerator OldFish()
        {
            var (day, guide) = (FindAnyObjectByType<Day>(), On<Guide>());
            var kept = Of<object>(guide, "kept"); // the first two days' goals are behind
            foreach (var what in new[] { "slept", "boat", "bait", "rod", "ate", "cast" }) kept.GetType().GetField(what).SetValue(kept, true);
            foreach (var o in OldTrout.All) Expect(Elders.Place(o.kind) == o.place, $"{o.kind} at {o.place}, spoken of at {Elders.Place(o.kind)}");
            var old = OldTrout.All.Find(o => o.kind == "무지개송어");
            Expect(old, "the old trout is there");
            if (!old) yield break;
            var (lie, book) = (old.transform.position, On<Notebook>());
            // The nearest dry ground, a careful cast from it.
            var bank = Enumerable.Range(0, 4000).Select(i => lie + Quaternion.Euler(0, i % 50 * 7.2f, 0) * Vector3.forward * (9 + i / 50 * 0.5f)).FirstOrDefault(p => Ground(p) > 0.15f);
            IEnumerator Page(string name)
            {
                yield return Press(Key.N); yield return Wait(2);
                Expect(book.Body && book.Body.gameObject.activeInHierarchy, name + ": N opens the notebook");
                yield return Big("old-" + name + "-page", 1);
                Log($"{name}: {string.Join(" / ", OldTrout.Trails(Angler.Catches))}");
                Expect(!Diary.Seen.Exists(s => s.what.StartsWith("old ") && !OldTrout.All.Exists(o => s.what == "old " + o.kind || s.what == "old " + o.kind + " on")), name + ": the diary knows no other old fish");
                yield return Press(Key.N); yield return Wait(1);
            }
            IEnumerator Corner(string name, int n, string step)
            {
                day.Show(n * 24 + 5); yield return Wait(1); // the day's wishes are chosen in the morning
                day.Show(n * 24 + 17.5); yield return Wait(1.5f);
                var (wish, rig) = (Of<string>(guide, "wish"), Wishes.Of(n, Angler.Catches).Find(w => w.wish.Old).wish.Step);
                Expect(wish?.Contains("큰 무지개송어") == true && rig?.Contains(step) == true, $"{name}: {wish} | {rig} | {string.Join(" / ", Wishes.Of(n, Angler.Catches).Select(w => w.wish.Words))}");
                yield return Shot("old-" + name + "-corner");
            }
            Angler.Catches.Add(new Catch { kind = "무지개송어", kg = 0.4f, hours = 40, where = "동쪽 물가", reach = Beats.Shore, by = "bait:6" });
            var hearth = FindAnyObjectByType<Campfire>().transform.position;
            yield return Go(hearth + new Vector3(4, 0, 0), lie);
            day.Show(2 * 24 + 18); yield return Wait(1);
            OldTrout.Seen.Add(old.kind); Diary.Saw("old " + old.kind, Save.Clock()); // as it rolls
            yield return Corner("seen", 3, "살며시");
            yield return Go(bank, lie); yield return Wait(1.5f);
            yield return Shot("old-seen-there");
            Log($"at the lie: {Of<Goals.Goal>(guide, "goal").words} | {Of<Goals.Goal>(guide, "goal").keys}, {(bank - lie).magnitude:0.0} m from it");
            yield return Page("seen");
            yield return Go(hearth + new Vector3(4, 0, 0), lie);
            typeof(OldTrout).GetMethod("Fright", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(old, null);
            yield return Corner("shy", 6, "열 걸음");
            old.Hooked();
            Notebook.Fished(FishingEvent.Hooked, old.kg, 20, old.kind, Beats.Shore, "lure", "");
            Notebook.Fished(FishingEvent.LineBroke, old.kg, 20, old.kind, Beats.Shore, "lure", "");
            yield return Wait(1.5f);
            Expect(Of<string>(guide, "wish")?.Contains("큰 무지개송어") != true, "lost, nobody is sent there again that day: " + Of<string>(guide, "wish"));
            yield return Page("lost");
            day.Show(7 * 24 + 17.5); yield return Wait(1.5f);
            Expect(Of<string>(guide, "wish")?.Contains("큰 무지개송어") != true, "the day after it is let be: " + Of<string>(guide, "wish"));
            yield return Corner("again", 8, "손을 뗀다");
            On<Angler>().TakeUp(Tackle.Lure, true); // with the float rod the corner sends one back for this
            yield return Go(bank, lie); yield return Wait(1.5f);
            Expect(Of<Goals.Goal>(guide, "goal").keys.Contains("손을 뗀다"), "the step stands beside how to cast: " + Of<Goals.Goal>(guide, "goal").keys);
            yield return Shot("old-again-there");
            yield return Page("again");
        }

        IEnumerator DayBefore()
        {
            Expect(DayCloth.All.Count == 0 && Angler.Catches.Count == 2, $"an older save: {DayCloth.All.Count} cloths, {Angler.Catches.Count} catches");
            Expect(DayCloth.Next(Angler.Catches) != null, "one can be begun");
            yield return Shot("day3-old-save");
        }

        /// A fish printed at the bench with the keys: broken off half way, then once there and once where a peg of the tent stood in the way. What the search costs, how far one walks and what lies under the cloth.
        IEnumerator FishPrints()
        {
            var (bench, making, walker, camper) = (On<Workbench>(), On<Making>(), On<Walker>(), On<Camper>());
            FindAnyObjectByType<Day>().Show(12);
            var hearth = FindAnyObjectByType<Campfire>().transform.position;
            var (stand, round) = AtBench();
            if (stand == Vector3.zero) yield break;
            IEnumerator Choose(Vector3 spot)
            {
                yield return Row(stand, round, "Print");
                if (!bench.Open) yield break;
                if (spot != stand) yield return Go(spot, hearth);
                yield return Wait(0.5f);
            }
            float Kneeling() => Of<float>(making, "t"); // over 0: the work itself has begun

            IEnumerator Print(string name, Vector3 spot, bool broken)
            {
                int coal = Stuff.Have(Food.Coal), hung = FishPrint.Hung.Count;
                yield return Choose(spot);
                if (!bench.Open) yield break;
                down.Add(Key.E); Send();
                for (float w = 0; bench.Open && w < 1; w += Time.unscaledDeltaTime) yield return null;
                down.Remove(Key.E); Send();
                Expect(!bench.Open && making.Busy, $"{name}: the page closes and the hands begin");
                if (!making.Busy) yield break;
                // A frame in which a picture was written tells nothing of the game: left out, and none is taken in the first tenths.
                Vector3 from = player.transform.position;
                float begun = Time.time, next = 0.5f, longest = 0, at = 0, sum = 0, walked = 0; int frames = 0, shots = 0; bool shot = false, knelt = false;
                while ((making.Busy || walker.Seated) && Time.time - begun < 15)
                {
                    yield return null;
                    float t = Time.time - begun, ms = Time.unscaledDeltaTime * 1000;
                    if (!knelt && !shot) { sum += ms; frames++; if (ms > longest) (longest, at) = (ms, t); }
                    shot = false;
                    if (!knelt && Kneeling() > 0)
                    {
                        knelt = true;
                        walked = Vector3.ProjectOnPlane(player.transform.position - from, Vector3.up).magnitude;
                        Log($"{name}: {walked:0.00} m walked, kneeling after {t:0.0} s; longest frame {longest:0.0} ms at {at:0.00} s, mean {sum / frames:0.0} ms over {frames}");
                        Under(name);
                    }
                    if (broken && Kneeling() > 1.6f)
                    {
                        Expect(Stuff.Have(Food.Coal) == coal - 1, $"{name}: the coal is in use, {coal} to {Stuff.Have(Food.Coal)}");
                        yield return Press(Key.Tab);
                        broken = false;
                        Expect(!making.Busy && Stuff.Have(Food.Coal) == coal && FishPrint.Hung.Count == hung, $"{name}: Tab half way gives it back, coal {Stuff.Have(Food.Coal)}, hung {FishPrint.Hung.Count}");
                        next = float.MaxValue; hung--; coal++; // nothing is to come of it
                    }
                    else if (t >= next && shots < 14) { next += 0.5f; yield return Shot($"print-{name}{shots++:00}"); shot = true; }
                }
                Expect(knelt && !making.Busy && !walker.Seated && On<CharacterController>().enabled, $"{name}: standing again after {Time.time - begun:0.0} s");
                Expect(FishPrint.Hung.Count == hung + 1 && Stuff.Have(Food.Coal) == coal - 1, $"{name}: coal now {Stuff.Have(Food.Coal)}, hung {FishPrint.Hung.Count} ({string.Join(", ", FishPrint.Hung.Select(c => c.kind))})");
                yield return Wait(0.5f);
            }

            // What stands higher than 2 cm over the ground within the cloth's edges. A model the built game cannot read is named by its box only: "perhaps".
            void Under(string name)
            {
                var cloth = GameObject.Find("Cloth on the ground");
                if (!cloth) { Expect(false, $"{name}: there is no cloth"); return; }
                var (frame, box) = (cloth.transform, cloth.transform.Find("Cloth").GetComponent<MeshFilter>().sharedMesh.bounds);
                float half = box.extents.x, deep = cloth.transform.Find("Canvas under it") is { } canvas ? canvas.GetComponent<MeshFilter>().sharedMesh.bounds.extents.z - 0.07f : 0.2f;
                bool In(Vector3 p) { var q = frame.InverseTransformPoint(p); return Mathf.Abs(q.x) < half && Mathf.Abs(q.z) < deep && p.y - Ground(p) > 0.02f && q.y < 0.5f; }
                var (sure, perhaps) = (new System.Collections.Generic.SortedSet<string>(), new System.Collections.Generic.SortedSet<string>());
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || r.transform.IsChildOf(player.transform) || r.transform.IsChildOf(frame.parent) || (r.bounds.center - frame.position).magnitude > r.bounds.extents.magnitude + 1 || !r.TryGetComponent<MeshFilter>(out var form) || !form.sharedMesh) continue;
                    if (form.sharedMesh.isReadable) { var m = r.localToWorldMatrix; if (form.sharedMesh.vertices.Any(v => In(m.MultiplyPoint3x4(v)))) sure.Add(r.name); }
                    else for (int i = 0; i < 121; i++) if (In(new Vector3(Mathf.Lerp(r.bounds.min.x, r.bounds.max.x, i % 11 / 10f), r.bounds.center.y, Mathf.Lerp(r.bounds.min.z, r.bounds.max.z, i / 11 / 10f)))) { perhaps.Add(r.name); break; }
                }
                Log($"{name}: within the cloth's edges: {(sure.Count == 0 ? "nothing" : string.Join(", ", sure))}; perhaps: {(perhaps.Count == 0 ? "nothing" : string.Join(", ", perhaps))}");
            }

            // Large ones, the second of another kind and longer; from the second on a sheet of cloth goes with it.
            void Keep(string kind, float kg) { camper.GiveFish(kg, kind); Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = 12 }); }
            Keep("산천어", 1.2f); Stuff.Put(Food.Coal, 2); Stuff.Put(Food.Sheet);
            yield return Print("broken", stand, true);
            yield return Print("bench", stand, false);
            Keep("무지개송어", 2.5f);
            yield return Print("peg", On(hearth + new Vector3(2.4f, 0, 0.6f)), false);
        }

        /// A round lifted off the pile with F, carried some steps and set down with E: the hands on the wood, the arms clear of the pile, once looking steeply down.
        IEnumerator SeatLog()
        {
            var (stool, walker) = (On<Stool>(), On<Walker>());
            FindAnyObjectByType<Day>().Show(12);
            var block = FindObjectsByType<CampSpot>(FindObjectsSortMode.None).First(s => s.kind == CampSpot.Kind.Block).transform.position;
            var (heap, hearth) = (On<Chopper>().rounds.position, FindAnyObjectByType<Campfire>().transform.position);
            string Doing() => Of<object>(stool, "act").ToString();
            IEnumerator Until(string act, float most) { for (float w = 0; Doing() != act && w < most; w += Time.deltaTime) yield return null; }
            IEnumerator Strip(string name, params float[] at)
            {
                foreach (float t in at) { while (stool.Busy && Of<float>(stool, "t") < t) yield return null; yield return Shot($"log-{name}-{t:0.00}"); }
            }

            // At the block where one can stand and is offered it, the nearest to the pile first.
            var round = Enumerable.Range(0, 12).Select(i => On(block + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 1.1f)).OrderBy(p => (p - heap).sqrMagnitude)
                .Where(p => !Physics.CheckSphere(p + Vector3.up * 0.9f, 0.3f, ~0, QueryTriggerInteraction.Ignore));
            foreach (var p in round)
            {
                yield return Go(p, block + Vector3.up * 0.2f);
                yield return Press(Key.F);
                if (stool.Busy) break;
            }
            Expect(stool.Busy, "F at the block takes a round");
            if (!stool.Busy) yield break;
            Log($"{Vector3.ProjectOnPlane(player.transform.position - heap, Vector3.up).magnitude:0.00} m from the pile, the hand that waits: {Of<int>(stool, "waits")}");
            yield return Strip("lift", 0.6f, 0.85f, 1.2f, 1.3f, 1.45f, 1.9f);
            yield return Until("Carry", 3);
            Expect(Doing() == "Carry" && !walker.Seated, "it is in the arms");

            Look(player.transform.position + (player.transform.position - hearth)); walker.Pitch = 15;
            var from = player.transform.position;
            down.Add(Key.W); Send(); yield return Wait(1.6f); down.Remove(Key.W); Send();
            Log($"carried {Vector3.ProjectOnPlane(player.transform.position - from, Vector3.up).magnitude:0.00} m");
            walker.Pitch = 78; yield return Wait(0.6f); yield return Shot("log-steep");

            for (int i = 0; i < 6 && Doing() == "Carry"; i++) { Turn(player.transform.eulerAngles.y + (i > 0 ? 60 : 0), 45); yield return Wait(0.3f); yield return Press(Key.E); }
            Expect(Doing() == "Lower", "E sets it down");
            yield return Strip("down", 1);
            yield return Until("None", 4);
            Expect(stool.There && !stool.Busy && !walker.Seated, $"it stands, {stool.There}, and so does the player");
            if (stool.There) { Look(stool.At + Vector3.up * 0.2f); yield return Wait(0.5f); yield return Shot("log-stands"); }
        }

        IEnumerator Steam()
        {
            var day = FindAnyObjectByType<Day>();
            On<Angler>().enabled = On<Camper>().enabled = false;
            day.Show(41.8);
            Turn(-90, 0); yield return Big("steam-west", 8);
            Turn(-52, -4); yield return Big("steam-north-west");
            Turn(30, -5); yield return Big("steam-wood");
            yield return Wait(12);
            Turn(-52, -4); yield return Big("steam-north-west-later");
            day.Show(42.9);
            Turn(-52, -4); yield return Big("steam-thin");
            day.Show(41.8);
            var p = player.transform.position + new Vector3(130, 0, 75);
            yield return Go(p, p + new Vector3(-10, 2, 6)); yield return Big("steam-inside");
        }

        /// The pond from its rim, and the stony slopes nearest to each place; counts stones that lie on ground too steep for them.
        IEnumerator Stones()
        {
            On<Angler>().enabled = On<Camper>().enabled = On<Walker>().enabled = On<CharacterController>().enabled = false;
            FindAnyObjectByType<Day>().Show(12);
            var data = Land.terrainData;
            float Lean(Vector3 p) { var q = p - Land.transform.position; return data.GetSteepness(q.x / data.size.x, q.z / data.size.z); }
            var wild = data.treeInstances.Where(t => t.prototypeIndex >= 3).Select(t => Land.transform.position + Vector3.Scale(t.position, data.size)).ToArray();
            var laid = GameObject.Find("Places").GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("rock_") && t.parent.name == "Places" && t.localScale.x > 0.1f).Select(t => t.position).ToArray();
            Log($"stones of the land {wild.Length}, over 36 degrees {wild.Count(p => Lean(p) > 36)}; laid at places {laid.Length}, over 36 degrees {string.Join(" ", laid.Where(p => Lean(p) > 36).Select(p => $"({p.x:0},{p.z:0}) {Lean(p):0}"))}");
            var pond = new Vector3(Sites.Pond.x, 0, Sites.Pond.y);
            IEnumerator From(string name, Vector3 at, float yaw, float pitch)
            {
                player.transform.position = On(at); player.transform.rotation = Quaternion.Euler(0, yaw, 0);
                Eye.localRotation = Quaternion.Euler(pitch, 0, 0);
                yield return Big(name, 7);
            }
            yield return From("stones-pond", pond + new Vector3(-25, 0, -5), 76, 2);
            yield return From("stones-pond-back", pond + new Vector3(24, 0, 3), 262, 2);
            yield return From("stones-pond-left", pond + new Vector3(-8, 0, -13), 10, 0);
            yield return From("stones-pass", new Vector3(Sites.Pass.x + 12, 0, Sites.Pass.y + 6), 240, 6);
            var slopes = wild.Where(p => Lean(p) is > 28 and < 36 && p.y > 3).OrderBy(p => (p - player.transform.position).sqrMagnitude).ToArray();
            var near = slopes.OrderByDescending(p => slopes.Count(o => (o - p).sqrMagnitude < 15 * 15)).First();
            var down = data.GetInterpolatedNormal((near.x - Land.transform.position.x) / data.size.x, (near.z - Land.transform.position.z) / data.size.z); down.y = 0;
            yield return From("stones-slope", near + down.normalized * 9, Mathf.Atan2(-down.x, -down.z) * Mathf.Rad2Deg, -8);
        }

        IEnumerator Lie()
        {
            var fire = FindAnyObjectByType<Campfire>();
            var day = FindAnyObjectByType<Day>();
            var bag = On<Sleeper>().bag.position;
            var way = (fire.transform.position - bag).normalized;
            fire.Light();
            fire.Sim.Tick(50);
            foreach (var (name, hour) in new[] { ("evening", 18.2), ("night", 22.2) })
            {
                day.Show(hour);
                yield return Go(bag + way * 1.5f, bag + way * 0.4f + Vector3.up * 0.1f);
                yield return Press(Key.E); yield return Wait(4);
                Log($"{name}: eyes {Eye.position - bag}, yaw {player.transform.eulerAngles.y:0}, pitch {On<Walker>().Pitch:0}, under the cloth {Rain.Cover(Eye.position)}");
                yield return Shot("lie-" + name);
                for (int i = 0; i < 3; i++) { down.Add(i == 1 ? Key.A : Key.D); Send(); yield return Wait(i == 1 ? 1.6f : 0.8f); down.Clear(); Send(); yield return Wait(i == 2 ? 10 : 1); yield return Shot($"lie-{name}-turn{i}"); if (!On<Walker>().Seated) break; }
                if (On<Walker>().Seated) { down.Add(Key.W); Send(); yield return Wait(0.3f); down.Clear(); Send(); yield return Wait(3.5f); }
                Expect(!On<Walker>().Seated, "up again");
            }
        }

        IEnumerator Eat()
        {
            var fire = FindAnyObjectByType<Campfire>();
            var pot = FindAnyObjectByType<Pot>();
            var hearth = fire.transform.position;
            fire.Light();
            fire.Sim.Tick(60);
            yield return Go(hearth + new Vector3(0.9f, 0, 0.9f), hearth + Vector3.up * 0.4f);
            On<Camper>().GiveFish(0.6f);
            yield return Press(Key.E); yield return Wait(2);
            Expect(On<Camper>().Cooking != null, "fish on the stick");
            On<Camper>().Cooking?.Tick(60, 70, 70);
            Look(hearth + new Vector3(-30, 0, -8)); yield return Wait(1);
            yield return Shot("stick-before");
            yield return Press(Key.E);
            for (int i = 0; i < 20; i++) { yield return Shot($"stick-{i:00}"); yield return Wait(0.27f); }
            yield return Wait(1);
            Expect(On<Camper>().HandsFree, "stick away");

            // Both kinds once more with the sun behind.
            foreach (var kind in new[] { "무지개송어", Angler.Catfish })
            {
                yield return Go(hearth + new Vector3(-0.9f, 0, -0.9f), hearth + Vector3.up * 0.4f);
                On<Camper>().GiveFish(0.8f, kind);
                yield return Press(Key.E); yield return Wait(2);
                On<Camper>().Cooking.Tick(60, 70, 70);
                Look(hearth + new Vector3(30, 0, 8)); yield return Wait(1);
                yield return Press(Key.E);
                string name = kind == Angler.Catfish ? "catfish" : "trout";
                for (int i = 0; i < 18; i++) { yield return Shot($"{name}-{i:00}"); yield return Wait(0.27f); }
                yield return Wait(1.5f);
                Expect(On<Camper>().HandsFree, name + " eaten");
            }

            pot.Sim.Fill(); pot.Sim.Add(Food.Mushroom); pot.Sim.Add(Food.Garlic); pot.Hang(); yield return Wait(1.5f); pot.Pass(300); Log($"soup {pot.Sim.temperature:0} C, edible {pot.Sim.Edible}, fire {State(fire.Sim)}");
            yield return Go(hearth + new Vector3(-0.8f, 0, -0.9f), pot.transform.position + Vector3.up * 0.09f);
            yield return Wait(1);
            yield return Press(Key.E); yield return Wait(3.2f);
            Look(hearth + new Vector3(-30, 0, -8)); yield return Wait(1);
            yield return Shot("bowl-rest");
            yield return Hold(0.1f);
            for (int i = 0; i < 10; i++) { yield return Shot($"bowl-{i:00}"); yield return Wait(0.13f); }
            for (int i = 0; i < 3; i++) { yield return Wait(2); yield return Hold(0.1f); }
            yield return Wait(3);
            Expect(On<Camper>().HandsFree && Warmth.Level > 0.3f, $"soup eaten, warmth {Warmth.Level:0.00}");
        }

        /// By night from the burning fire to the dark, the roast in the hand, then eaten; and the same with the lantern in the hand: do hand, sleeve and fish burn white, and for how long?
        IEnumerator FireTurn()
        {
            var fire = FindAnyObjectByType<Campfire>();
            var hearth = fire.transform.position;
            FindAnyObjectByType<Day>().Show(24 + 21.5);
            fire.Light();
            for (int i = 0; i < 3; i++) fire.Feed(Instantiate(fire.logShapes[i % fire.logShapes.Length], hearth + Vector3.up * 0.55f, Quaternion.identity).transform);
            fire.Sim.Tick(40);
            var opened = typeof(Bounce).GetField("opened", BindingFlags.NonPublic | BindingFlags.Static);
            IEnumerator Turned(string name, int shots)
            {
                float from = Time.time;
                for (int i = 0; i < shots; i++)
                {
                    while (Time.time - from < i * 0.1f) yield return null;
                    yield return new WaitForEndOfFrame();
                    var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    // Of the lower half, where the hands are: how much is white in green too, which skin and olive cloth never are.
                    var all = image.GetPixels32(); int white = 0, pale = 0;
                    for (int k = 0; k < all.Length / 2; k++) { if (all[k].g > 235) white++; if (all[k].g > 200) pale++; }
                    Log($"{name} {Time.time - from:0.00} s: held {Bounce.Held:0.00}, at hearth {Bounce.AtHearth:0.00}, beside {Bounce.FireBeside:0.00}, opened {(float)opened.GetValue(null):0.000}, of the lower half {white * 200f / all.Length:0.00} % white, {pale * 200f / all.Length:0.00} % pale");
                    File.WriteAllBytes(Path.Combine(folder, $"{name}-{i:00}.jpg"), image.EncodeToJPG(90));
                    Destroy(image);
                }
            }
            yield return Go(hearth + new Vector3(0.9f, 0, 0.9f), hearth + Vector3.up * 0.4f);
            On<Camper>().GiveFish(0.6f);
            yield return Wait(0.3f); yield return Press(Key.E); yield return Wait(2);
            Expect(On<Camper>().Cooking != null, "fish on the stick");
            for (int i = 0; i < 40 && On<Camper>().Cooking.Is != Doneness.Right; i++) On<Camper>().Cooking.Tick(5, 70, 70);
            Look(hearth + Vector3.up * 0.2f); yield return Wait(5); // the eye used to the fire
            yield return Turned("fire", 1);
            Look(hearth + new Vector3(30, 0, 30)); yield return Turned("turned", 25);
            yield return Press(Key.E); yield return Turned("eating", 15); yield return Wait(2); yield return Turned("later", 1);
            yield return Press(Key.E); yield return Wait(3);
            Expect(On<Camper>().HandsFree, "eaten");
            var lantern = On<Lantern>(); var lamp = lantern.lantern.position;
            yield return Go(lamp + new Vector3(0.8f, 0, 0.9f), lamp + Vector3.up * 0.15f);
            yield return Press(Key.E); yield return Wait(1);
            Expect(lantern.Busy && lantern.flame.enabled, "lantern in hand and lit");
            yield return Go(hearth + new Vector3(0.9f, 0, 0.9f), hearth + Vector3.up * 0.2f); yield return Wait(5);
            Look(hearth + new Vector3(30, 0, 30)); yield return Turned("lantern", 20);
        }

        IEnumerator Pick()
        {
            var forage = On<Forage>();
            var hearth = FindAnyObjectByType<Campfire>().transform.position;
            foreach (var food in new[] { Food.Mushroom, Food.Garlic, Food.Twigs })
            {
                Forage.Find find = null;
                for (int i = 0; i < 60 && find == null; i++)
                {
                    var p = hearth + Quaternion.Euler(0, 20 + i * 24, 0) * Vector3.right * (60 + i * 8);
                    if (Landscape.ShoreDistance(p.x, p.z) < 15) continue;
                    yield return Go(p, p + Vector3.forward);
                    yield return Wait(0.5f);
                    find = forage.Around.FirstOrDefault(f => f.food == food);
                }
                if (find == null) { Log("WRONG no " + food); continue; }
                yield return Go(find.at + new Vector3(-0.8f, 0, -0.7f), find.at);
                yield return Wait(1);
                var mesh = find.body.GetComponentInChildren<MeshFilter>();
                var low = mesh.sharedMesh.isReadable ? mesh.sharedMesh.vertices.Select(v => find.body.InverseTransformPoint(mesh.transform.TransformPoint(v))).Where(v => v.y is > 0.02f and < 0.04f).ToArray() : new Vector3[0];
                if (low.Length > 0) Log($"{food} stem at 3 cm: x {low.Min(v => v.x):0.000}..{low.Max(v => v.x):0.000} z {low.Min(v => v.z):0.000}..{low.Max(v => v.z):0.000}, size {find.body.lossyScale.x:0.00}");
                down.Add(Key.E); Send(); yield return null; yield return null; down.Clear(); Send();
                float begun = Time.time;
                foreach (float at in new[] { 0.35f, 0.5f, 0.65f, 0.85f, 1.1f, 1.5f, 2 }) { while (Time.time - begun < at) yield return null; yield return Shot($"pick-{food}-{at:0.00}"); }
                yield return Wait(1.6f);
                Expect(On<Walker>().enabled && !On<Walker>().Seated && On<Pouch>().Has(food), "picked " + food);
            }
        }

        // --- the weather at the camp: `weather` ends with a save that `weather2` goes on from, and that one with a save from before there was any of it for `weather3`

        (string offer, string lesson) Said()
        {
            var hint = FindAnyObjectByType<Hint>();
            return hint ? (Of<float>(hint, "offerAge") < 0.25f ? Of<string>(hint, "offer") : "", Of<float>(hint, "lessonAge") < Of<float>(hint, "lessonLife") ? Of<string>(hint, "lesson") : "") : ("", "");
        }

        /// So many pictures, so many seconds apart, as the clock of the game goes.
        IEnumerator Film(string name, int shots, float each)
        {
            float begun = Time.time;
            for (int i = 0; i < shots; i++) { while (Time.time - begun < i * each) yield return null; Log($"{name}{i}: {Time.time - begun:0.00} s"); yield return Shot(name + i); }
        }

        /// Before the pile, on the side where nothing stands, near enough to take a log.
        IEnumerator ToPile(Vector3 pile)
        {
            var at = Enumerable.Range(0, 24).Select(i => On(pile + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * 1.25f))
                .FirstOrDefault(p => !Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.6f, 0.32f, ~0, QueryTriggerInteraction.Ignore));
            yield return Go(at, pile + Vector3.up * 0.1f);
        }

        IEnumerator Blown()
        {
            var (day, w, camper, fire) = (FindAnyObjectByType<Day>(), On<CampWeather>(), On<Camper>(), FindAnyObjectByType<Campfire>());
            var sheet = GameObject.Find("Tarpaulin over the wood").transform;
            Vector3 pile = camper.woodpile.position, hearth = fire.transform.position, wind = Quaternion.Euler(0, -Wind.Heading, 0) * Vector3.right;
            string Doing() => Of<object>(w, "act").ToString();
            Expect(!Of<bool>(w, "off") && w.Wet == 0, "a new journey: the cover lies on the wood, which is dry");
            yield return Go(pile - wind * 2.6f, pile + wind * 2 + Vector3.up * 0.4f);
            day.Show(36.285); yield return Wait(1);
            yield return Shot("weather-covered");
            for (float s = 0; !Of<bool>(w, "off") && s < 20; s += Time.deltaTime) yield return null;
            Expect(Of<bool>(w, "off"), $"the gust takes it at {Day.Clock:0.00}");
            yield return Film("weather-fly", 10, 0.4f);
            Expect(!Said().lesson.Contains("장작 덮개"), "not explained while a goal is new");
            yield return Rest("장작 덮개");
            Expect(Said().lesson.Contains("장작 덮개"), "the notice: " + Said().lesson);
            yield return Shot("weather-notice");
            Log($"it lies {(sheet.position - pile).magnitude:0.0} m off");
            yield return Go(sheet.position - wind * 1.3f, sheet.position); yield return Wait(0.4f); // not walked: the drying rack stands between
            Expect(Said().offer.Contains("덮개 집기"), $"offered {Vector3.ProjectOnPlane(sheet.position - player.transform.position, Vector3.up).magnitude:0.0} m from it: " + Said().offer);
            down.Add(Key.E); Send(); StartCoroutine(Release(Key.E));
            yield return Film("weather-take", 10, 0.3f);
            for (float s = 0; Doing() == "Take" && s < 5; s += Time.deltaTime) yield return null;
            Expect(Doing() == "Carry", "E takes it up: " + Doing());
            yield return Shot("weather-carry");
            yield return ToPile(pile); yield return Wait(0.2f);
            Expect(Said().offer.Contains("덮기"), "offered at the pile: " + Said().offer);
            down.Add(Key.E); Send(); StartCoroutine(Release(Key.E));
            yield return Film("weather-lay", 12, 0.3f);
            for (float s = 0; Doing() == "Cover" && s < 5; s += Time.deltaTime) yield return null;
            Expect(Doing() == "None" && !Of<bool>(w, "off") && !On<Walker>().Seated, "E lays it over the wood");
            yield return Shot("weather-laid");

            // Off again, and it rains on the wood.
            w.BlowOff(false);
            var at = sheet.position;
            day.Show(39); yield return Wait(3);
            yield return Shot("weather-rain");
            Expect(w.Wet > 0.5f, $"rain has wetted the open wood: {w.Wet:0.00}");
            yield return ToPile(pile);
            Expect(Said().offer.Contains("젖은 장작"), "offered: " + Said().offer);
            yield return Press(Key.E); yield return Wait(2.2f);
            day.Show(41.3); // it is over
            yield return Go(hearth + new Vector3(-0.9f, 0, -0.9f), hearth + Vector3.up * 0.2f);
            int logs = fire.Sim.Logs.Count;
            yield return Press(Key.E); yield return Wait(1.2f);
            Expect(fire.Sim.Logs.Count == logs + 1 && fire.Sim.Logs[^1].Wet > 0.5f, $"the wet log lies on the fire, {fire.Sim.Logs.Count} logs, wet {fire.Sim.Logs[^1].Wet:0.00}");
            if (!fire.Sim.Lit) { yield return Press(Key.E); yield return Wait(4.6f); }
            Expect(fire.Sim.Lit, "it is lit");
            yield return Go(hearth + new Vector3(-2, 0, -2), hearth + Vector3.up * 0.6f); yield return Wait(6);
            yield return Shot("weather-smoke");
            Log(State(fire.Sim));
            fire.Sim.Tick(100); yield return Wait(0.5f);
            Expect(fire.Sim.Lit && fire.Sim.Logs[^1].Caught > 0.9f && fire.Sim.Logs[^1].Wet == 0, "a hundred seconds on the wet one burns: " + State(fire.Sim));
            Expect(sheet.position == at, "nobody has moved the cover");
            // A seat set down as well: a journey taken up from the title once lost it.
            Call(On<Stool>(), "Build"); Call(On<Stool>(), "Set", On(hearth + new Vector3(-3, 0, -3)), 30f);
            Save.Write();
            Log($"left: off {Of<bool>(w, "off")} wet {w.Wet:0.000} at {sheet.position}");
            File.WriteAllText(Path.Combine(folder, "weather-left.txt"), $"{w.Wet:0.00} {sheet.position}");
        }

        /// As if nothing new had come for some minutes, until `words` are explained.
        IEnumerator Rest(string words)
        {
            for (float s = 0; !Said().lesson.Contains(words) && s < 20; s += Time.deltaTime)
            {
                Hint.Pass(Pace.Pause);
                typeof(Guide).GetField("stood", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(On<Guide>(), Pace.Pause);
                yield return null;
            }
        }

        IEnumerator Release(Key key) { yield return Wait(0.08f); down.Remove(key); Send(); }

        IEnumerator AfterRain()
        {
            var (day, w, camper, forage, pouch) = (FindAnyObjectByType<Day>(), On<CampWeather>(), On<Camper>(), On<Forage>(), On<Pouch>());
            var sheet = GameObject.Find("Tarpaulin over the wood").transform;
            var pile = camper.woodpile.position;
            string left = File.ReadAllText(Path.Combine(folder, "weather-left.txt")), now = $"{w.Wet:0.00} {sheet.position}";
            Expect(Of<bool>(w, "off") && left == now, $"as it was left: {left}, now {now}");
            Expect(On<Stool>().There && !Save.Harmed, $"the seat still stands {On<Stool>().There}, the save was read whole {!Save.Harmed}");
            w.Lay();
            yield return ToPile(pile);
            yield return Shot("weather-before-log");
            down.Add(Key.E); Send(); StartCoroutine(Release(Key.E));
            yield return Film("weather-log", 8, 0.2f);
            Expect(Of<bool>(w, "back") && !camper.HandsFree, "the cover is turned back and a log is in the hands");
            yield return Wait(1); yield return Press(Key.E); yield return Wait(0.5f);
            Look(player.transform.position * 2 - pile); yield return Go(pile + (player.transform.position - pile).normalized * 4, player.transform.position * 2 - pile); yield return Wait(0.5f);
            Expect(!Of<bool>(w, "back") && camper.HandsFree, "with the back to it, it lies on the wood again");

            day.Show(48 + 6.5); yield return Wait(2);
            var worms = forage.Around.Where(f => f.food == Food.Worm && !f.lid).OrderBy(f => (f.at - pile).sqrMagnitude).ToList();
            Expect(worms.Count > 0, $"the morning after: {worms.Count} worms");
            yield return Rest("지렁이가 맨땅");
            Expect(Said().lesson.Contains("지렁이가 맨땅"), "told once there is time: " + Said().lesson);
            for (int i = 0; i < worms.Count; i++) { yield return Go(worms[i].at + Vector3.back * 1.2f, worms[i].at); yield return Shot("weather-worm" + i); }
            if (worms.Count > 0)
            {
                yield return Go(worms[0].at + Vector3.back * 1.2f, worms[0].at);
                Expect(Said().offer.Contains("지렁이 줍기"), "offered: " + Said().offer);
                int had = pouch.Count(Food.Worm);
                yield return Press(Key.E); yield return Wait(1.9f); yield return Shot("weather-worm-hand"); yield return Wait(2);
                Expect(pouch.Count(Food.Worm) == had + 1, $"worms in the pouch: {had}, then {pouch.Count(Food.Worm)}");
            }
            // The next one opens a save that knows nothing of it.
            foreach (string field in new[] { "owners", "kept" }) ((IDictionary)typeof(Save).GetField(field, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Remove("camp weather");
            w.BlowOff(false);
            Save.Write();
        }

        IEnumerator OldCamp()
        {
            var w = On<CampWeather>();
            Expect(!Of<bool>(w, "off") && w.Wet == 0, $"an older save: the cover on the wood {!Of<bool>(w, "off")}, wet {w.Wet:0.00}, at {Day.Clock:0.0}");
            yield return ToPile(On<Camper>().woodpile.position);
            yield return Shot("weather-old-save");
        }

        string State(FireSim s) => $"lit {s.Lit} flame {s.Flame:0.00} coals {s.Coals:0.00} kindling {s.Kindling:0.00} logs {string.Join(" ", s.Logs.Select(l => $"{l.Caught:0.00}/{l.Burnt:0.00}"))}";

        IEnumerator Burn()
        {
            var fire = FindAnyObjectByType<Campfire>();
            fire.Light();
            fire.Sim.Tick(110);
            yield return Go(fire.transform.position + new Vector3(-1.2f, 0, -1.2f), fire.transform.position + Vector3.up * 0.3f);
            yield return Wait(2);
            yield return Shot("fire-left");
            Save.Write();
            Log("left: " + State(fire.Sim));
        }

        IEnumerator Burnt()
        {
            var fire = FindAnyObjectByType<Campfire>();
            Log("continued: " + State(fire.Sim));
            yield return Go(fire.transform.position + new Vector3(-1.2f, 0, -1.2f), fire.transform.position + Vector3.up * 0.3f);
            yield return Wait(1);
            yield return Shot("fire-continued");
            Expect(fire.Sim.Lit, "still burning");
        }

        // --- the first ten minutes

        string told = "";

        /// Notes every change of the words on screen, with the time since the view opened.
        IEnumerator Listen()
        {
            float begun = Time.time;
            while (true)
            {
                var hint = FindAnyObjectByType<Hint>();
                string note = "", offer = "", lesson = "";
                if (hint && hint.enabled) { if (Of<float>(hint, "noteAge") < 6) note = Of<string>(hint, "note"); if (Of<float>(hint, "offerAge") < 0.25f) offer = Of<string>(hint, "offer"); if (Of<float>(hint, "lessonAge") < Of<float>(hint, "lessonLife")) lesson = Of<string>(hint, "lesson"); }
                string now = $"lesson [{lesson}] note [{note}] offer [{offer}]";
                if (now != told) Log($"{Time.time - begun,6:0.0}s {told = now}");
                yield return null;
            }
        }

        IEnumerator Walk(Vector3 to, float near)
        {
            for (float t = 0; t < 60; t += Time.deltaTime)
            {
                var d = to - player.transform.position; d.y = 0;
                if (d.magnitude < near) break;
                player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, Quaternion.LookRotation(d), 120 * Time.deltaTime);
                if (!down.Contains(Key.W)) { down.Add(Key.W); Send(); }
                yield return null;
            }
            down.Clear(); Send();
            yield return Wait(0.5f);
        }

        IEnumerator Minutes()
        {
            StartCoroutine(Listen());
            float begun = Time.time;
            IEnumerator Until(float s) { while (Time.time - begun < s) yield return null; }
            var fire = FindAnyObjectByType<Campfire>().transform.position;
            yield return Shot("min-00-first-sight");
            yield return Until(5); yield return Shot("min-01-5s");
            yield return Until(12); yield return Shot("min-02-12s");
            // Looks around on the spot.
            for (float t = 0; t < 12; t += Time.deltaTime) { player.transform.Rotate(0, 30 * Time.deltaTime, 0); yield return null; if ((int)t % 3 == 0 && (int)t != (int)(t - Time.deltaTime)) yield return Shot($"min-03-around-{(int)t:00}"); }
            yield return Until(40); yield return Shot("min-04-idle");
            // Down to the water, as anyone would.
            var shore = player.transform.position;
            while (Ground(shore) > 0.15f) shore.x -= 0.25f;
            yield return Walk(shore, 0.4f); Turn(-90, 4);
            yield return Wait(3); yield return Shot("min-05-water");
            yield return Wait(8); yield return Shot("min-06-water-later");
            left = true; Send(); yield return Wait(1); left = false; Send(); yield return Wait(4);
            yield return Shot("min-07-cast");
            var angler = On<Angler>();
            for (float t = 0; t < 120 && angler.Sim.Fish != FishState.Landed; t += Time.deltaTime)
            {
                if (angler.Sim.Fish == FishState.Taking) { yield return Wait(0.4f); yield return Hold(0.1f); }
                angler.bot = angler.Sim.Fish == FishState.Hooked; angler.Reel = angler.Sim.Tension < 7;
                yield return null;
            }
            angler.bot = false; angler.Reel = false;
            yield return Wait(2); yield return Shot("min-08-landed");
            yield return Hold(0.1f); yield return Wait(9);
            // Back to the camp.
            yield return Walk(fire, 1.5f); Look(fire + Vector3.up * 0.3f); yield return Wait(1.5f); yield return Shot("min-09-fire");
            yield return Press(Key.E); yield return Wait(8); yield return Shot("min-10-fire-lit");
            var page = On<Journal>().pages[0].bounds.center;
            Log($"first sheet {(page - fire).magnitude:0.0} m from the fire, {(page - shore).magnitude:0.0} m from the water's edge");
            Look(page); yield return Wait(1); yield return Shot("min-11-page-from-fire");
            yield return Walk(page, 1.2f); Look(page); yield return Wait(1); yield return Shot("min-12-page");
            yield return Press(Key.E); yield return Wait(3); yield return Shot("min-13-reading");
            yield return Press(Key.E); yield return Wait(10);
            yield return Walk(fire + (page - fire).normalized * 3, 0.5f); Look(fire + Vector3.up * 0.3f);
            yield return Wait(4); yield return Shot("min-14-camp");
            yield return Until(600); yield return Shot("min-15-ten-minutes");
        }

        // --- how walking feels, in numbers

        void Nudge(Vector2 by) => InputSystem.QueueStateEvent(mouse, new MouseState { delta = by });

        IEnumerator March(string name, float seconds, params Key[] keys)
        {
            var steps = On<Footsteps>();
            var body = On<CharacterController>();
            Vector3 from = player.transform.position, last = from;
            float lastEye = Eye.position.y, jolt = 0, slowest = 99, fastest = 0, air = 0, t = 0;
            int foot = Of<int>(steps, "foot"), count = 0, stuck = 0, frames = 0;
            down.AddRange(keys); Send();
            while (t < seconds)
            {
                yield return null;
                t += Time.deltaTime; frames++;
                var p = player.transform.position;
                float speed = new Vector2(p.x - last.x, p.z - last.z).magnitude / Time.deltaTime;
                if (t > 1) { slowest = Mathf.Min(slowest, speed); fastest = Mathf.Max(fastest, speed); if (speed < 0.5f * fastest) stuck++; if (!body.isGrounded) air++; jolt = Mathf.Max(jolt, Mathf.Abs(Eye.position.y - lastEye) / Time.deltaTime); }
                last = p; lastEye = Eye.position.y;
                int now = Of<int>(steps, "foot"); if (now != foot) { foot = now; count++; }
            }
            var end = player.transform.position;
            down.Clear(); Send();
            yield return Wait(1);
            var rest = player.transform.position;
            Log($"{name}: {(end - from).magnitude / t:0.00} m/s, {slowest:0.00} to {fastest:0.00}, steps {count / t:0.00}/s, stop in {(rest - end).magnitude:0.00} m, off the ground {air / frames * 100:0}% of frames, held up {stuck} frames, view moves up or down at most {jolt:0.0} m/s");
        }

        IEnumerator Move()
        {
            On<Angler>().enabled = false;
            var start = player.transform.position;
            yield return Go(start, start + Vector3.forward * 5);
            foreach (float d in new[] { 1f, 10f, 100f })
            {
                float yaw = player.transform.eulerAngles.y;
                Nudge(new Vector2(d, 0));
                yield return null; // the event is taken in and used in this very frame, before the coroutine goes on
                float now = Mathf.DeltaAngle(yaw, player.transform.eulerAngles.y), seen = Mathf.DeltaAngle(yaw, Eye.eulerAngles.y);
                yield return null; yield return null;
                Log($"mouse {d}: {now:0.000} degrees in the same frame, camera {seen:0.000}, after two more {Mathf.DeltaAngle(yaw, player.transform.eulerAngles.y):0.000}");
            }
            // The flattest and the steepest 12 m around the camp.
            Vector3 flat = start, steep30 = start, steep42 = start; float best = 99, best30 = 99, best42 = 99; Vector3 down30 = default, down42 = default, along = Vector3.forward;
            for (int i = 0; i < 4000; i++)
            {
                var p = start + Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * (4 + i * 0.13f);
                if (Ground(p) < 1) continue;
                var q = p - Land.transform.position; var size = Land.terrainData.size;
                float Lean(Vector3 at) { var r = at - Land.transform.position; return Land.terrainData.GetSteepness(r.x / size.x, r.z / size.z); }
                var n = Land.terrainData.GetInterpolatedNormal(q.x / size.x, q.z / size.z);
                var fall = new Vector3(n.x, 0, n.z).normalized;
                float Off(float want) => Mathf.Max(Mathf.Abs(Lean(p) - want), Mathf.Abs(Lean(p + fall * 5) - want), Mathf.Abs(Lean(p - fall * 5) - want));
                if (Physics.CheckSphere(p + Vector3.up * 1.2f, 0.9f)) continue;
                if (Off(0) < best) (best, flat) = (Off(0), p);
                if (Off(30) < best30) (best30, steep30, down30) = (Off(30), p, fall);
                if (Off(42) < best42) (best42, steep42, down42) = (Off(42), p, fall);
            }
            Log($"flat within {best:0.0}, 30 within {best30:0.0}, 42 within {best42:0.0} degrees");
            yield return Go(flat, flat + along * 5); yield return March("walk", 5, Key.W);
            yield return Go(flat, flat + along * 5); yield return March("run", 4, Key.W, Key.LeftShift);
            yield return Go(flat, flat + along * 5);
            float ground = player.transform.position.y, top = ground, air = 0;
            down.Add(Key.Space); Send();
            for (float t = 0; t < 2; t += Time.deltaTime) { yield return null; top = Mathf.Max(top, player.transform.position.y); if (!On<CharacterController>().isGrounded) air += Time.deltaTime; if (t > 0.1f && down.Count > 0) { down.Clear(); Send(); } }
            Log($"jump {top - ground:0.00} m high, {air:0.00} s");
            foreach (var (name, at, fall) in new[] { ("30 degrees", steep30, down30), ("42 degrees", steep42, down42) })
            {
                yield return Go(at, at + fall * 5); yield return Wait(1);
                var stood = player.transform.position; yield return Wait(4);
                Log($"standing on {name}: slid {(player.transform.position - stood).magnitude:0.000} m in 4 s");
                yield return March("down " + name, 2.5f, Key.W);
                yield return Go(at, at - fall * 5); yield return March("up " + name, 2.5f, Key.W);
            }
            // Straight over the small stones on the shore.
            var stones = Physics.OverlapSphere(start, 400).Where(c => c.name.StartsWith("rock") && (c.transform.position - FindAnyObjectByType<Campfire>().transform.position).magnitude > 4 && c.bounds.size.y < 0.6f && c.bounds.min.y > 0.1f).OrderBy(c => (c.transform.position - start).sqrMagnitude).Take(8);
            foreach (var c in stones)
            {
                var to = On(c.bounds.center);
                float high = c.bounds.max.y - to.y;
                var from = to + new Vector3(1, 0, 0.3f).normalized * 3;
                yield return Go(from, to + Vector3.up * 1.6f);
                yield return March($"over a stone {high:0.00} m high, {Mathf.Max(c.bounds.size.x, c.bounds.size.z):0.0} m wide", 3, Key.W);
            }
        }
    }
}
