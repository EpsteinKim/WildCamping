using System;
using System.Collections.Generic;
using System.Linq;

/// What is made only to make other things of it (Food.Cord and on): it lies at the bench by the fire, not in the pouch, and there is always room for it.
public static class Stuff
{
    [Serializable] public class Box { public List<int> have = new(), made = new(); public bool ash; public int feather, hair; }
    static Box box = new();
    /// There is more or less of something: the box by the bench shows it (StuffBox).
    public static event Action Changed;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => (box, Changed) = (new(), null);

    public static bool Is(Food food) => food >= Food.Cord;
    /// Light things found on the way that may be laid into the box too, out of a full pouch.
    public static bool Takes(Food food) => food is Food.Feather or Food.Hair;
    public static string Name(Food food) => food switch { Food.Cord => "노끈", Food.Oil => "생선 기름", Food.Coal => "숯", Food.Resin => "송진", Food.Leather => "생선 가죽",
        Food.Tar => "타르", Food.Brass => "놋쇠 붙이", Food.Nails => "쇠고리와 못", Food.Thread => "밀랍 먹인 끈", Food.Sheet => "돛천", Food.Wick => "등불 심지", Food.Glass => "등불 유리", Food.Pane => "판유리", Food.Lead => "납 덩이", _ => null };
    /// Not made by the traveller: only the trader has it.
    public static bool Bought(Food food) => food >= Food.Tar;
    /// The trader's parts lie in the same box as what one has made.
    public static Food? Of(Ware ware) => ware switch { Ware.Tar => Food.Tar, Ware.Brass => Food.Brass, Ware.Nails => Food.Nails, Ware.Cord => Food.Thread, Ware.Sheet => Food.Sheet, Ware.Wick => Food.Wick, Ware.Glass => Food.Glass, Ware.Pane => Food.Pane, Ware.Lead => Food.Lead, _ => null };
    static int At(List<int> of, Food food) => (int)(food - Food.Cord) is var i && i < of.Count ? of[i] : 0;
    static void Add(List<int> of, Food food, int many) { int i = food - Food.Cord; while (of.Count <= i) of.Add(0); of[i] += many; }

    public static int Have(Food food) => food == Food.Feather ? box.feather : food == Food.Hair ? box.hair : Is(food) ? At(box.have, food) : 0;
    public static void Put(Food food, int many = 1)
    {
        if (food == Food.Feather) box.feather += many; else if (food == Food.Hair) box.hair += many; else Add(box.have, food, many);
        Changed?.Invoke();
    }
    public static bool Spend(Food food) { if (Have(food) == 0) return false; Put(food, -1); return true; }
    /// How often it has been made: the hands know it better each time.
    public static int Times(Food food) => At(box.made, food);
    public static void Made(Food food, int many) { Put(food, many); Add(box.made, food, 1); if (food == Food.Coal) Ash = false; }

    /// A fire has burnt since the ashes were last searched: once it is out there is charcoal in them.
    public static bool Ash { get => box.ash; set => box.ash = value; }

    /// `held`: what is in the hands just now goes back into the box.
    public static Box Kept(IEnumerable<Food> held)
    {
        var kept = new Box { have = new(box.have), made = new(box.made), ash = box.ash, feather = box.feather, hair = box.hair };
        foreach (var f in held.Where(Is)) Add(kept.have, f, 1);
        return kept;
    }
    /// Also a save from before the box (null).
    public static void Restore(Box kept)
    {
        static List<int> Sound(List<int> of) => (of ?? new()).Take(20).Select(n => Math.Clamp(n, 0, 99)).ToList();
        box = new() { have = Sound(kept?.have), made = Sound(kept?.made), ash = kept != null && kept.ash, feather = Math.Clamp(kept?.feather ?? 0, 0, 99), hair = Math.Clamp(kept?.hair ?? 0, 0, 99) };
        Changed?.Invoke();
    }
}
