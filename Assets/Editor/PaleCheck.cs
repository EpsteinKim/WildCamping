using System.Linq;
using UnityEngine;

/// What is pale at the camp and by the paths, each from the same place at every hour so that the same spot can be measured: thermos, lantern, cairn, signpost, blanket, pot, tent; the cairn and the sign as the walker meets them; the trader's boat and his back.
public static partial class HandsCheck
{
    static void PaleNoon() => Pale("noon", NightCheck.When(12, _ => true, true));
    static void PaleDusk() => Pale("dusk", NightCheck.When(19.5f, _ => true, false));
    static void PaleLate() => Pale("late", NightCheck.When(20.5f, _ => true, false));
    static void PaleMoonless() => Pale("moonless", NightCheck.When(23, m => m < 0.05f, false));
    static void PaleMoon() => Pale("moon", NightCheck.When(23, m => m > 0.9f, false));
    static void PaleRain() => Pale("rain", Enumerable.Range(2, 400).Select(d => d * 24 + 22.0).First(c => Weather.At(c).Rain > 0.5f));
    static void Pale(string name, double clock) => Run(() =>
    {
        (Wide, High, Columns) = (960, 720, 4);
        rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        if (!player.TryGetComponent(out Trader trader)) { TraderBuilder.Add(player, ground); trader = player.GetComponent<Trader>(); }
        var paper = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Page 1");
        var rest = GameObject.Find("Rod rest");
        if (paper) PlacesBuilder.Outdoors(paper.sharedMaterial);
        if (rest) TackleBuilder.Corks(rest.transform);
        RainBuilder.Soakable(); // as in the built world: a material made anew here is dry, and its poles shone
        camper.Begin(); trader.Begin(camper); trader.boat.gameObject.SetActive(true);
        player.GetComponent<Hands>().enabled = false;
        foreach (Transform t in cam.transform) t.gameObject.SetActive(false);
        var fire = camper.fire.transform.position;
        cam.transform.position = fire + Vector3.up * 1.6f;
        Object.FindAnyObjectByType<Day>().Show(clock); Settle(cam, player); TreeCheck.TellRain(cam);
        var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && !r.transform.IsChildOf(trader.boat)).ToArray();
        Renderer Near(System.Func<MeshRenderer, bool> which) => all.Where(which).OrderBy(r => (r.bounds.center - fire).sqrMagnitude).First();
        bool Of(MeshRenderer r, string material) => r.sharedMaterial && r.sharedMaterial.name == material;
        Renderer cairn = Near(r => Of(r, "waymark")), sign = Near(r => Of(r, "sign"));
        foreach (var r in new[] { Near(r => Of(r, "camp_thermos")), Near(r => Of(r, "camp_lantern")), cairn, sign, Near(r => Of(r, "camp_blanket")), Near(r => Of(r, "camp_pot")), Near(r => Of(r, "camp_tarp")) })
        {
            var at = r.bounds.center; var way = Vector3.ProjectOnPlane(fire - at, Vector3.up).normalized;
            var from = at + way * Mathf.Max(0.7f, r.bounds.size.magnitude * 1.6f); from.y = Mathf.Max(Ground(from) + 0.5f, at.y + 0.3f);
            Debug.Log($"PALE {name} {r.name} {r.sharedMaterial.name} {(at - fire).magnitude:0.0} m from the fire");
            Shot(from, at, 50);
        }
        foreach (var r in new[] { cairn, sign })
        {
            var at = r.bounds.center; var from = at + Vector3.ProjectOnPlane(fire - at, Vector3.up).normalized * 18; from.y = Ground(from) + 1.65f;
            Shot(from, at, 60);
        }
        for (int i = 0; i < 90; i++) Call(trader, "Look", i / 30f, 1 / 30f);
        Vector3 In(float x, float y, float z) => trader.boat.TransformPoint(new Vector3(x, y, z));
        Shot(In(0.3f, 1.6f, 2.4f), In(0, 0.5f, -1), 50);
        Shot(In(0.9f, 1.3f, -3), In(0, 0.7f, -1.5f), 35);
        Shot(In(-1.5f, 1.3f, -2.4f), In(0, 0.7f, -1.5f), 35);
        if (paper) Shot(paper.bounds.center + Vector3.ProjectOnPlane(fire - paper.bounds.center, Vector3.up).normalized * 2.5f + Vector3.up * 1.1f, paper.bounds.center, 50);
        if (rest) Shot(rest.transform.position + Vector3.ProjectOnPlane(fire - rest.transform.position, Vector3.up).normalized * 2 + Vector3.up * 1.5f, rest.transform.position + Vector3.up * 0.3f, 50);
        Sheet("pale-" + name);
        (Wide, High, Columns) = (800, 600, 4);
    });
}
