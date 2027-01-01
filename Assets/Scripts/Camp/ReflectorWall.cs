using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// The wall of logs behind the fire, once it is made at the bench (Gear.Thing.Wall): it throws the fire's warmth back to the seat (Warmth.Glow). It stands across the fire from the log, so that neither the lake nor who comes home along the shore loses sight of the flames.
public class ReflectorWall : MonoBehaviour
{
    const float Half = 0.7f, Off = 1.25f; // metres; the ring of stones ends at 0.55
    Camper camper;
    GameObject wall;
    public Vector3? At => wall && wall.activeSelf ? wall.transform.position : null;

    public void Begin(Camper owner)
    {
        camper = owner;
        Gear.Changed += Show;
        Lay(); // while the world comes up: read at the last stroke of the work, it held that frame for a fifth of a second
        if (wall) { wall.SetActive(false); if (Gear.Level(Gear.Thing.Wall) == 0) Stacking.Cut(wall); }
        Show();
    }
    bool stands;
    /// Where it will stand, for those who build it (Stacking); null where it cannot be.
    public Transform Site()
    {
        if (!wall || !camper.fire || !camper.ground) return null;
        if (!stands) { PutUp(); wall.SetActive(false); }
        return wall.transform;
    }
    void OnDestroy() => Gear.Changed -= Show;

    void Show()
    {
        bool made = Gear.Level(Gear.Thing.Wall) > 0;
        if (made && !stands && camper.fire && camper.ground && Resources.Load<GameObject>("reflector")) PutUp();
        if (wall) wall.SetActive(made);
    }

    void Lay()
    {
        if (wall || !Resources.Load<GameObject>("reflector")) return;
        // Smoke has darkened its bark: with that of the firewood it stood by night as a wall of new boards.
        var looks = StuffBox.Camp();
        if (looks.TryGetValue("log", out var bark)) { looks["log"] = new(bark) { name = "smoked bark" }; looks["log"].SetColor("_BaseColor", bark.GetColor("_BaseColor") * new Color(0.7f, 0.68f, 0.66f, 1)); }
        if (looks.TryGetValue("cord", out var cord)) { looks["cord"] = new(cord) { name = "smoked cord" }; looks["cord"].SetColor("_BaseColor", cord.GetColor("_BaseColor") * new Color(0.5f, 0.42f, 0.34f, 1)); } // the brown hair cord it was tied with in the hands (Lashing)
        wall = StuffBox.Lay("reflector", null, looks, 0.3f, 0.07f, 0.012f);
        wall.name = "Wall behind the fire";
        foreach (var r in wall.GetComponentsInChildren<MeshRenderer>()) if (!r.name.EndsWith("LOD2")) r.shadowCastingMode = ShadowCastingMode.On;
        var solid = wall.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (new(0, 0.34f, -0.045f), new(2 * Half - 0.1f, 0.68f, 0.16f));
    }

    void PutUp()
    {
        Lay();
        wall.SetActive(false); // not in its own way
        var fire = camper.fire.transform.position;
        var spots = FindObjectsByType<CampSpot>(FindObjectsSortMode.None);
        var seat = spots.Where(s => s.kind == CampSpot.Kind.Seat).OrderBy(s => s.name.StartsWith("camp_seat") ? 0 : 1).FirstOrDefault(); // the log, not the folding stool: across from that one lies the lake
        var things = spots.Where(s => s.kind is not (CampSpot.Kind.Fire or CampSpot.Kind.Boat)).Select(s => s.transform.position).ToArray();
        var way = Vector3.ProjectOnPlane(seat ? fire - seat.transform.position : Vector3.forward, Vector3.up).normalized;
        (Vector3 at, Quaternion turn, float good) best = (default, default, float.NegativeInfinity);
        for (int turned = -30; turned <= 30; turned += 5)
            foreach (float off in new[] { Off, Off + 0.15f })
            {
                var to = Quaternion.Euler(0, turned, 0) * way;
                var at = fire + to * off;
                at.y = camper.ground.SampleHeight(at) + camper.ground.transform.position.y;
                var turn = Quaternion.LookRotation(-to); // the model's logs stand along x, their face to the fire
                float good = -Mathf.Abs(turned) / 60f - (off - Off);
                if (Physics.CheckBox(at + Vector3.up * 0.42f, new Vector3(Half + 0.05f, 0.3f, 0.12f), turn, ~0, QueryTriggerInteraction.Ignore)) good -= 5;
                foreach (var p in things) // a hand's breadth of room about what one takes up
                {
                    var q = Quaternion.Inverse(turn) * (p - at);
                    if (Mathf.Abs(q.x) < Half + 0.1f && Mathf.Abs(q.z) < 0.25f) good -= 1;
                }
                if (good > best.good) best = (at, turn, good);
            }
        wall.transform.SetPositionAndRotation(best.at, best.turn);
        wall.SetActive(stands = true);
    }
}
