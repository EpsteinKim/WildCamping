using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// The hot stone in the built game: `Tools/check_polish.sh <name> stone stone2 stoneeat`.
public static partial class CampLifePlay
{
    partial class Runner
    {
        string Stones(HotStone s) => $"laid {s.Laid}, {FindAnyObjectByType<Campfire>().Sim.SlabHeat:0} C, wet {FindAnyObjectByType<Campfire>().Sim.SlabWet:0.00}; " + string.Join(", ", s.On.pieces.Select(p => p.Herb ? $"{p.food} {p.cooked:0.0}" : $"{p.food} slot {p.slot} turned {p.turned} L {p.left.Cooked:0.0}/{p.left.Brown:0.0} R {p.right.Cooked:0.0}/{p.right.Brown:0.0}"));

        /// Lets the fire and the stone run ahead.
        void Ahead(HotStone s, float seconds) { for (float t = 0; t < seconds; t += 0.5f) { s.Pass(0.5f); FindAnyObjectByType<Campfire>().Sim.Tick(0.5f); } }

        /// The lowest fingertip, measured from the top of the stone.
        float Tips(HotStone s)
        {
            float low = 9;
            foreach (var arm in FindObjectsByType<Arm>())
                foreach (var t in arm.GetComponentsInChildren<Transform>()) if (t.name.EndsWith("_tip") && s.slab.InverseTransformPoint(t.position) is var p && Mathf.Abs(p.x) < HotStone.Wide / 2 && Mathf.Abs(p.z) < HotStone.Deep / 2) low = Mathf.Min(low, p.y);
            return low * 1000;
        }

        IEnumerator Film(string name, float seconds, float every, HotStone s)
        {
            float begun = Time.time;
            for (int i = 0; Time.time - begun < seconds; i++)
            {
                yield return Shot($"{name}-{i:00}");
                if (Tips(s) < 8999) Log($"{name}-{i:00} at {Time.time - begun:0.00} s: fingertips {Tips(s):0} mm over the stone");
                while (Time.time - begun < (i + 1) * every) yield return null;
            }
        }

        IEnumerator Stone()
        {
            var fire = FindAnyObjectByType<Campfire>();
            var s = On<HotStone>();
            var hearth = fire.transform.position;
            yield return Wait(4);
            var by = s.slab.position;
            yield return Go(by + (by - hearth).normalized * 0.75f + new Vector3(-0.25f, 0, 0.1f), by);
            yield return Wait(1); yield return Shot("cold-waiting");
            yield return Press(Key.E); yield return Film("lay", 4.3f, 0.45f, s);
            yield return Wait(0.6f);
            Expect(s.Laid && !s.Busy, "laid over the fire");
            var top = s.laid.position;
            var stand = top - s.laid.forward * 0.8f;
            yield return Go(stand, top); yield return Wait(0.5f); yield return Shot("cold");
            fire.Light();
            fire.Sim.Tick(38); yield return Wait(2); yield return Shot("damp-steaming"); Log(Stones(s));
            Ahead(s, 100); yield return Wait(2); yield return Shot("hot"); Log(Stones(s));
            Expect(fire.Sim.SlabHeat > 150, "hot");

            On<Camper>().GiveFish(0.18f, "무지개송어"); On<Camper>().GiveFish(0.8f, "무지개송어");
            Look(top); yield return Wait(0.2f);
            yield return Press(Key.E); yield return Film("put", 1.5f, 0.3f, s);
            yield return Wait(0.5f); yield return Press(Key.E); yield return Wait(3.4f);
            Expect(s.On.pieces.Count == 3 && On<Camper>().FishInBag == 0, "a whole fish and two fillets: " + Stones(s));
            var pouch = On<Pouch>();
            pouch.Put(Food.Mushroom); pouch.Put(Food.Garlic);
            yield return Press(Key.Tab); yield return Wait(1); Look(top); yield return Wait(0.3f); yield return Shot("pouch-open");
            yield return Press(Key.E); yield return Wait(3.2f); yield return Press(Key.E); yield return Wait(1.8f); yield return Press(Key.Tab); yield return Wait(0.8f);
            Expect(s.On.pieces.Count == 5 && !pouch.Has(Food.Mushroom) && !pouch.Has(Food.Garlic), "mushroom and garlic beside them: " + Stones(s));
            yield return Shot("raw");
            Ahead(s, 38); yield return Wait(1); yield return Shot("first-side"); Log(Stones(s));
            foreach (var p in s.On.pieces.Where(p => !p.Herb).ToArray())
            {
                bool was = p.turned;
                Look(s.slab.TransformPoint(Of<Vector3[]>(Shown(s, p), "places")[0])); yield return Wait(0.3f);
                StartCoroutine(Hold(0.1f));
                yield return Film("turn-" + p.slot, p.food == Food.Mushroom ? 3.6f : 1.8f, 0.22f, s);
                yield return Wait(0.3f);
                Expect(p.turned != was && !s.Busy, $"turned {p.food} in {p.slot}");
            }
            Look(top); yield return Wait(0.5f); yield return Shot("half-done"); Log(Stones(s));
            Save.Write();
            Log("left: " + Stones(s));
        }

        object Shown(HotStone s, Platter.Piece p) => Of<IDictionary>(s, "shown")[p];

        IEnumerator StoneAgain()
        {
            var s = On<HotStone>();
            yield return Wait(4);
            Log("continued: " + Stones(s));
            Expect(s.Laid && s.On.pieces.Count == 5, "the stone and what lies on it are back");
            var top = s.laid.position;
            yield return Go(top - s.laid.forward * 0.8f, top);
            Ahead(s, 42); yield return Wait(1.5f); yield return Shot("done"); Log(Stones(s));
            foreach (var p in s.On.pieces.Where(p => !p.Herb).ToArray())
            {
                Look(s.slab.TransformPoint(Of<Vector3[]>(Shown(s, p), "places")[0])); yield return Wait(0.3f);
                float warm = Warmth.Level;
                yield return Press(Key.E);
                yield return Film("eat-" + p.slot, 7.4f, 0.4f, s);
                Expect(!s.On.pieces.Contains(p) && !s.Busy && Warmth.Level > warm, $"eaten {p.food}, warmth {Warmth.Level:0.00}, left {s.On.pieces.Count}");
                yield return Shot("taste-" + p.slot);
            }
            Expect(s.On.pieces.Count == 0, "the garlic went with the last of it");
            down.Add(Key.S); Send(); yield return Wait(1.6f); down.Clear(); Send(); yield return Wait(0.3f);
            Expect(!On<Walker>().Seated && Mathf.Abs(Eye.localPosition.y - Camper.Standing) < 0.02f, "up and away");
            yield return Shot("empty-after");
        }

        /// Burnt, rain, and the stick and the pot beside it.
        IEnumerator StoneMeals()
        {
            var fire = FindAnyObjectByType<Campfire>();
            var s = On<HotStone>();
            yield return Wait(4);
            fire.Sim.Slab = true; fire.Light(); fire.Sim.Tick(150); yield return Wait(0.5f);
            var top = s.laid.position;
            yield return Go(top - s.laid.forward * 0.8f, top);
            On<Camper>().GiveFish(0.6f, Angler.Catfish);
            Look(top); yield return Wait(0.2f); yield return Press(Key.E); yield return Wait(3.4f);
            Ahead(s, 130); yield return Wait(2); yield return Shot("burning"); Log(Stones(s));
            FindAnyObjectByType<Day>().Show(24 + 15); fire.Sim.Tick(20); yield return Wait(8); yield return Shot("rain"); Log(Stones(s) + $" rain {fire.Sim.Rain:0.00}");
            Expect(fire.Sim.SlabWet > 0.05f, "rain wets it");
            // The stick goes over the stone and not through it.
            foreach (var p in s.On.pieces.ToArray()) s.On.Eat(p);
            down.Add(Key.S); Send(); yield return Wait(0.9f); down.Clear(); Send(); yield return Wait(0.5f);
            On<Camper>().GiveFish(0.6f, "무지개송어");
            yield return Go(fire.transform.position - (top - fire.transform.position).normalized * -1.15f, fire.transform.position + Vector3.up * 0.5f);
            yield return Press(Key.E); yield return Wait(2);
            Expect(On<Camper>().Cooking != null, "a fish on the stick as before");
            yield return Shot("stick-over-the-stone");
        }
    }
}
