using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// The low shelf tied together between fire and tent once three things have been made at the bench (Gear). On it lies what was made and is not in use just now: the rod rests not standing at a water, and the pad and the lantern's stick while there is no seat to put them to.
public class Shelf : MonoBehaviour
{
    const int From = 3;
    const float Low = 0.21f, High = 0.54f; // the tops of its two rows of poles, Tools/make_firewood.py
    Camper camper;
    Stool stool;
    Rests rests;
    GameObject shelf, pad, crook, fish;
    readonly List<GameObject> forks = new();
    int shown = -1;
    bool placed;

    public Vector3? Crook => Stands && crook && crook.activeSelf ? crook.transform.position : null;
    public bool Stands => shelf && shelf.activeSelf;

    Vector3 stood; // where it was first put up: x and z, and as y the degrees it is turned; zero before that. Else a stool or the player in the way moved it at the next start

    public void Begin(Camper owner)
    {
        (camper, stool, rests) = (owner, GetComponent<Stool>(), GetComponent<Rests>());
        PutUp(); // while the world comes up, not in the frame in which the third thing is made
        if (shelf) shelf.SetActive(false);
        Save.Part("shelf", () => stood, at => { stood = at; if (shelf && at != default) Place(); }, _ => default);
    }

    /// Rests are planted and pulled up, and the seat taken along, in many places: whether anything has changed is a comparison of numbers.
    void Update()
    {
        if (!rests || !stool || !camper.fire || !camper.ground) return;
        int made = 0;
        for (int i = 0; i < Things; i++) made += Gear.Level((Gear.Thing)i);
        int now = made < From ? 0 : 1 + (Mathf.Min(rests.Carried, 3) + (stool.There ? 0 : 4)) * 2 + 16 * (Gear.Level(Gear.Thing.Seat) * 2 + Gear.Level(Gear.Thing.Crook) + 8 * Gear.Level(Gear.Thing.Woodfish));
        if (now == shown) return;
        shown = now;
        if (!shelf) return;
        if (now > 0 && !placed) { placed = true; Place(); }
        shelf.SetActive(now > 0);
        for (int i = 0; i < forks.Count; i++) forks[i].SetActive(i < rests.Carried);
        int soft = Gear.Level(Gear.Thing.Seat);
        pad.SetActive(soft > 0 && !stool.There);
        pad.transform.localScale = new(1, soft > 1 ? 1.6f : 1, 1);
        // From the bench one saw only its back: up here its flank.
        if (Gear.Level(Gear.Thing.Woodfish) > 0 && !fish && TryGetComponent<Workbench>(out var bench)) fish = Add(Instantiate(bench.Woodfish.gameObject), new(0.2f, High - 0.003f, 0.04f), Quaternion.Euler(0, -84, 0));
        if (fish && Gear.Level(Gear.Thing.Woodfish) > 0) foreach (var r in fish.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains("LOD0")) r.shadowCastingMode = ShadowCastingMode.On;
        if (fish) fish.SetActive(Gear.Level(Gear.Thing.Woodfish) > 0);
        if (TryGetComponent<Workbench>(out var by)) by.Carved();
        if (crook) crook.SetActive(Gear.Level(Gear.Thing.Crook) > 0 && !stool.There);
    }
    static readonly int Things = System.Enum.GetValues(typeof(Gear.Thing)).Length;

    void PutUp()
    {
        if (!Resources.Load<GameObject>("shelf")) return;
        shelf = StuffBox.Lay("shelf", null, StuffBox.Camp(), 0.2f, 0.05f, 0.012f);
        shelf.name = "Shelf";
        foreach (var r in shelf.GetComponentsInChildren<MeshRenderer>()) if (!r.name.EndsWith("LOD2")) r.shadowCastingMode = ShadowCastingMode.On;
        // The rests on the lower row, crotch and point by turns; a fork's origin is its crotch, its point some 45 cm below that.
        for (int i = 0; rests.fork && i < 3; i++)
            forks.Add(Add(Instantiate(rests.fork), new(i % 2 == 0 ? 0.2f : -0.2f, Low + 0.016f, 0.075f - 0.075f * i), Quaternion.Euler(0, 6 - 5 * i, i % 2 == 0 ? -90 : 90)));
        pad = Add(new GameObject("Hair pad", typeof(MeshFilter), typeof(MeshRenderer)), new(-0.12f, High - 0.004f, 0.01f), Quaternion.Euler(0, 12, 0));
        pad.GetComponent<MeshFilter>().sharedMesh = stool.Stuffed();
        pad.GetComponent<MeshRenderer>().sharedMaterial = GetComponent<Pouch>().cloth.GetComponentInChildren<Renderer>(true).sharedMaterial;
        if (rests.fork)
        {
            crook = Add(Instantiate(rests.fork), new(0.335f, 0.78f, 0.1f), Quaternion.Euler(0, 0, 20)); // leans on the end of the upper row
            crook.transform.localScale = Vector3.Scale(crook.transform.localScale, new(1.1f, Stool.Long, 1.1f));
        }
        var solid = shelf.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (new(0, 0.28f, 0), new(0.72f, 0.56f, 0.34f));
    }

    GameObject Add(GameObject thing, Vector3 at, Quaternion turn)
    {
        thing.transform.SetParent(shelf.transform, false);
        thing.transform.SetLocalPositionAndRotation(at, turn);
        foreach (var c in thing.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var r in thing.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        return thing;
    }

    /// Beside the way from the fire to the bed, two steps off it, its front to the fire and in its light.
    void Place()
    {
        float Height(Vector3 p) => camper.ground.SampleHeight(p) + camper.ground.transform.position.y;
        if (stood != default) { shelf.transform.SetPositionAndRotation(new(stood.x, Height(stood), stood.z), Quaternion.Euler(0, stood.y, 0)); return; }
        var fire = camper.fire.transform.position;
        var spots = FindObjectsByType<CampSpot>(FindObjectsSortMode.None);
        var things = spots.Where(s => s.kind is not (CampSpot.Kind.Fire or CampSpot.Kind.Boat)).Select(s => s.transform.position).ToArray();
        var bed = spots.Where(s => s.kind == CampSpot.Kind.Bed).OrderBy(s => (s.transform.position - fire).sqrMagnitude).FirstOrDefault(); // the camp's own: there are beds by the boat and on the wall too, and Unity names them in no order
        var way = Vector3.ProjectOnPlane(bed ? bed.transform.position - fire : Vector3.forward, Vector3.up).normalized;
        (Vector3 at, Quaternion turn, float good) best = (default, default, float.NegativeInfinity);
        for (int turned = -110; turned <= 110; turned += 5)
            foreach (float off in new[] { 2.7f, 3f, 3.3f, 3.6f })
            {
                var to = Quaternion.Euler(0, turned, 0) * way;
                var at = fire + to * off;
                at.y = Height(at);
                var turn = Quaternion.LookRotation(-to);
                float aside = Mathf.Abs(Mathf.Sin(turned * Mathf.Deg2Rad)) * off, good = -Mathf.Max(3 * (2 - aside), aside - 2) - 0.005f * Mathf.Abs(turned); // so many metres off the way: at 1.5 the tent's guy line went through it
                if (Physics.CheckBox(at + Vector3.up * 0.45f, new Vector3(0.7f, 0.3f, 0.4f), turn, ~0, QueryTriggerInteraction.Ignore)) good -= 5;
                if (Physics.Linecast(fire + Vector3.up * 0.6f, at + to * -0.4f + Vector3.up * 0.15f, ~0, QueryTriggerInteraction.Ignore)) good -= 2; // behind the wall of logs its ground was black by night
                foreach (var p in things) good -= Mathf.Max(0, 1 - Vector3.ProjectOnPlane(p - at, Vector3.up).magnitude) * 2;
                if (good > best.good) best = (at, turn, good);
            }
        shelf.transform.SetPositionAndRotation(best.at, best.turn);
        stood = new(best.at.x, best.turn.eulerAngles.y, best.at.z);
    }
}
