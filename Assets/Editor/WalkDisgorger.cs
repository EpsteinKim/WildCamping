using UnityEngine;

public static partial class WalkCheck
{
    /// The disgorger whittled by the fire, every second. Tools/unity.sh WalkCheck.Slimmed "WALKED"
    public static void Slimmed()
    {
        Ready(12, 0); (W, H) = (960, 540);
        var pouch = player.GetComponent<Pouch>(); Call(pouch, "Awake");
        var making = player.GetComponent<Making>(); Call(making, "Awake"); making.Begin(camper); pouch.Begin(camper);
        typeof(Camper).GetField("chores", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Vector3 fire = camper.fire.transform.position;
        Stand(fire + Vector3.forward * 2, fire); Play(1);
        making.Begin(Gear.Next(Gear.Thing.Disgorger).Value);
        for (int i = 0; i < 12 && (bool)making.Busy; i++) { Play(i == 0 ? 1.3f : 0.95f); Shot($"whittled-{i:00}"); }
        Debug.Log($"WALK ok whittled, step {Gear.Level(Gear.Thing.Disgorger)}");
        Gear.Restore(null); Close();
    }
}
