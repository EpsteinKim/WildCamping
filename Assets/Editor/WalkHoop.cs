using System.Reflection;
using UnityEngine;

/// The willow hoop and the old float: made, on the bank, at its three distances, by day and by night, in the hand and on the page. Tools/unity.sh WalkCheck.Hooped "WALKED"
public static partial class WalkCheck
{
    public static void Hooped()
    {
        Ready(12, 2); (W, H) = (1280, 720);
        var making = Handy();
        var (hoop, old) = (player.AddComponent<HoopAfloat>(), player.AddComponent<Adrift>());
        hoop.Begin(camper); old.Begin(camper);
        typeof(Camper).GetField("chores", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(camper, player.GetComponents<Chore>());
        Begun(making, Gear.Thing.Hoop, out _);
        for (int i = 0; i < 6; i++) { Play(1.6f); Shot($"make-{i}"); }
        for (int i = 0; i < 400 && making.Busy; i++) Play(0.1f);
        if (hoop.Stake is not { } stake || !Bankside.Find(camper, out _, out var over)) { Debug.Log("WALK no place for the hoop"); Close(); return; }
        Debug.Log($"WALK stake {(stake - camper.fire.transform.position).magnitude:0.0} m from the fire, {over}");
        Stand(stake - over * 6 + Vector3.Cross(Vector3.up, over) * 1.5f, stake + Vector3.up * 0.4f); Play(1); Shot("bank-far");
        Stand(stake - over * 1.3f, stake + Vector3.up * 0.4f); Play(1); Shot("bank-near"); Debug.Log($"WALK offer {hoop.Offer(null)}");
        Play(0.1f, true); for (int i = 0; i < 5; i++) { Play(0.8f); Shot($"haul-{i}"); }
        Play(2);
        for (int i = 0; i < 3; i++)
        {
            Hoops.Restore(new() { at = i, best = new[] { i > 0 ? 4 : 2, i > 1 ? 3 : 0, 0 } }); Call(hoop, "Tie"); Call(hoop, "Rest");
            Look(hoop.Middle); Play(0.5f); Shot($"afloat-{Hoops.Far[i]}");
        }
        float wide = cam.fieldOfView; cam.fieldOfView = 7; Look(hoop.Middle); Play(0.1f); Shot("afloat-lens"); cam.fieldOfView = wide;
        Save.Clock = () => 12 * 24 + 12; Call(old, "Show"); old.Tick(0.1f, default); Play(0.2f);
        if (old.At is { } at) { Look(at); Play(0.3f); Shot("float-far"); cam.fieldOfView = 6; Look(at); Play(0.1f); Shot("float-lens"); cam.fieldOfView = wide; Debug.Log($"WALK float {(at - stake).magnitude:0.0} m off"); }
        Page("page-adrift");
        Object.FindAnyObjectByType<Day>().Show(12 * 24 + 22.5); Play(1); Look(hoop.Middle); Play(0.3f); Shot("night-hoop"); if (old.At is { } dim) { Look(dim); Play(0.3f); Shot("night-float"); }
        Object.FindAnyObjectByType<Day>().Show(12 * 24 + 12.5); Save.Clock = () => 12 * 24 + 12.5; Play(1);
        Call(old, "Take"); for (int i = 0; i < 4; i++) { Play(1); Shot($"float-hand-{i}"); }
        Play(2);
        var bench = player.GetComponent<Workbench>().Top;
        if (bench) { var fire = camper.fire.transform.position; var from = bench.position + (bench.position - fire).normalized * -1.5f; Stand(from, bench.position + Vector3.up * 0.36f); Play(1); Shot("float-bench"); }
        Angler.Catches.Clear();
        foreach (var (kind, kg, day) in new[] { ("붕어", 0.82f, 9), ("잉어", 3.1f, 11) }) Angler.Catches.Add(new Catch { kind = kind, kg = kg, hours = day * 24 + 9 });
        Page("page-found");
        Gear.Restore(null); Hoops.Restore(null); OldFloat.Restore(null); Page("page-none");
        Angler.Catches.Clear(); Close();
        void Page(string name) => NotebookCheck.Picture(player.GetComponent<LastPage>(), root => typeof(Notebook).GetMethod("Draw", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player.GetComponent<Notebook>(), new object[] { root, Notebook.CastAt }), $"{folder}/{name}.jpg");
    }
}
