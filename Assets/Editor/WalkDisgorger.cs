using System.Linq;
using UnityEngine;

public static partial class WalkCheck
{
    /// The disgorger whittled by the fire, every 0.45 s. Tools/unity.sh WalkCheck.Slimmed "WALKED"
    public static void Slimmed()
    {
        Ready(12, 0); (W, H) = (960, 540);
        var making = Handy();
        making.Begin(Gear.Next(Gear.Thing.Disgorger).Value);
        for (int i = 0; i < 60 && making.Busy; i++) { Play(i < 15 ? 0.45f : 0.15f); Shot($"whittled-{i:00}"); }
        Debug.Log($"WALK ok whittled, step {Gear.Level(Gear.Thing.Disgorger)}");
        Gear.Restore(null); Close();
    }

    static Making Handy()
    {
        Trade.Restore(null); // the game does it at its start
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper);
        Call(player.GetComponent<Baiting>(), "Awake"); player.GetComponent<Baiting>().Begin(camper); Call(player.GetComponent<Whittling>(), "Awake"); player.GetComponent<Whittling>().Begin(camper); player.GetComponent<Shavings>().Begin(camper);
        typeof(Camper).GetField("chores", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Vector3 fire = camper.fire.transform.position;
        Stand(fire + Vector3.forward * 2, fire); Play(1);
        return making;
    }

    /// What is picked out on a full cloth: a worm, a feather, hair, two flies; at noon and by night. Tools/unity.sh WalkCheck.PickedOut "WALKED"
    public static void PickedOut() { Picked(12, "noon"); }
    public static void PickedOutAtNight() { Picked(23, "night"); }
    static void Picked(float hour, string name)
    {
        Ready(hour, 0); (W, H) = (960, 540);
        Handy();
        var pouch = player.GetComponent<Pouch>();
        foreach (var f in new[] { Food.Mushroom, Food.Mushroom, Food.Berries, Food.Garlic, Food.Twigs, Food.Twigs, Food.Worm, Food.Hopper, Food.Feather, Food.Hair, Food.Dried }) pouch.Put(f);
        angler.Tied.Clear(); angler.Tied.Add(new Vector2(0.5f, 1)); angler.Tied.Add(new Vector2(0.1f, 0.7f));
        foreach (var f in new[] { Food.Worm, Food.Feather, Food.Hair, Food.Twigs })
        {
            pouch.Show(f); Play(1.2f); Shot($"{name}-{f}");
            Call(pouch, "Fold"); Play(1);
        }
        for (int i = 0; i < 2; i++) { pouch.ShowFly(i); Play(1.2f); Shot($"{name}-fly{i}"); Call(pouch, "Fold"); Play(1); }
        angler.Tied.Clear();
        Close();
    }
}
