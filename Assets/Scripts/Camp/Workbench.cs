using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// The bench by the fire: a round of wood stood on end with the cloth, the knife and the thread on it. E there opens a sheet with all that can be made (Recipes); what is chosen on it the hands then do as they always did
/// (Making, Tying, Whittling), or the guide shows where the stuff lies. In no built world: it is put up when the camp wakes.
public class Workbench : HeldPage
{
    const float Tall = 0.34f, Away = 1.75f; // of the round (Chopper); m from the fire

    Transform bench;
    public Transform Top => bench;
    Pouch pouch;
    Angler angler;
    Guide guide;
    Recipes.Board board;
    Recipes.Recipe begun; // done when the sheet is away

    public Recipes.Board Board => board;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (pouch, angler, guide) = (GetComponent<Pouch>(), GetComponent<Angler>(), GetComponent<Guide>());
        if (!bench && pouch && TryGetComponent<Chopper>(out var chopper) && chopper.round && Free() is { } at) Build(chopper.round, at);
        Gear.Changed -= Whittled; Gear.Changed += Whittled;
        Whittled();
    }

    /// The spoon of the camp, once it is a new one: the same form in pale oiled wood.
    void Whittled()
    {
        if (!this) { Gear.Changed -= Whittled; return; } // of a world left behind
        Carved();
        if (Gear.Level(Gear.Thing.Spoon) == 0 || newSpoon || !TryGetComponent<Kettle>(out var kettle) || !kettle.spoon) return;
        var old = kettle.spoon.GetComponentInChildren<Renderer>(true);
        newSpoon = new Material(old.sharedMaterial) { name = "New wood" };
        newSpoon.SetColor("_BaseColor", new Color(1.75f, 1.6f, 1.4f));
        old.sharedMaterial = newSpoon;
    }
    Material newSpoon;

    /// The fish whittled for the bench, for the hands (Making) and to stand there. Its wood is the spoon's shader with its own pictures (Tools/make_woodfish.py).
    public Transform Woodfish
    {
        get
        {
            if (woodfish) return woodfish;
            woodfish = Instantiate(Resources.Load<GameObject>("woodfish"), bench ? bench : transform).transform;
            var skin = new Material(GetComponent<Kettle>().spoon.GetComponentInChildren<Renderer>(true).sharedMaterial) { name = "Whittled fish" };
            skin.SetColor("_BaseColor", Color.white);
            foreach (var (map, end) in new[] { ("_BaseColorMap", "d"), ("_NormalMap", "n"), ("_MaskMap", "m") }) skin.SetTexture(map, Resources.Load<Texture2D>("woodfish_" + end));
            foreach (var r in woodfish.GetComponentsInChildren<Renderer>(true)) (r.sharedMaterial, r.shadowCastingMode) = (skin, r.name.Contains("LOD0") ? ShadowCastingMode.On : ShadowCastingMode.Off); // on its peg it hung in the air without
            woodfish.gameObject.SetActive(false);
            return woodfish;
        }
    }
    Transform woodfish;

    /// Behind the cloth until the shelf stands (Shelf shows a copy of it from then on).
    public void Carved()
    {
        if (!bench || Gear.Level(Gear.Thing.Woodfish) == 0) return;
        if (TryGetComponent<Shelf>(out var shelf) && shelf.Stands) { Woodfish.gameObject.SetActive(false); return; }
        Woodfish.SetLocalPositionAndRotation(new Vector3(0, Tall - 0.02f, 0.078f), Quaternion.Euler(0, 82, 0));
        Woodfish.gameObject.SetActive(true);
    }

    /// Round the fire where nothing stands, and there as far as can be from the block with the hatchet and the rest of the camp: two rounds of wood side by side were taken one for the other.
    Vector3? Free()
    {
        var fire = camper.fire.transform.position;
        var others = FindObjectsByType<CampSpot>(FindObjectsSortMode.None).Where(s => s.kind is CampSpot.Kind.Block or CampSpot.Kind.Bed or CampSpot.Kind.Pot or CampSpot.Kind.Dry or CampSpot.Kind.Lantern or CampSpot.Kind.Flask).ToArray();
        (Vector3 at, float room)? best = null;
        for (int i = 0; i < 48; i++)
        {
            var p = fire + Quaternion.Euler(0, i * 7.5f, 0) * Vector3.right * Away;
            p.y = camper.ground.SampleHeight(p) + camper.ground.transform.position.y;
            if (Physics.CheckSphere(p + Vector3.up * 0.42f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
            float room = others.Length == 0 ? 0 : others.Min(o => Vector3.ProjectOnPlane(o.transform.position - p, Vector3.up).magnitude * (o.kind == CampSpot.Kind.Block ? 0.6f : 1));
            if (best is not { } b || room > b.room) best = (p, room);
        }
        return best?.at;
    }

    void Build(GameObject round, Vector3 at)
    {
        bench = new GameObject("Bench").transform;
        var log = Instantiate(round, bench).transform;
        log.SetLocalPositionAndRotation(Vector3.up * (Tall / 2 - 0.02f), Quaternion.Euler(90, 40, 0)); // two centimetres in the gravel
        var way = Vector3.ProjectOnPlane(camper.fire.transform.position - at, Vector3.up);
        bench.SetPositionAndRotation(at, Quaternion.LookRotation(way));
        float top = Tall - 0.02f;
        if (pouch.folded) top = Lay(Instantiate(pouch.folded.gameObject, bench).transform, new Vector3(-0.02f, top, -0.018f), Quaternion.Euler(90, 20, 0));
        // Plain Lit took the evening's raised sky whole, and the knife shone white on the dark bench: the shader of the trap and the poles takes it back.
        var blade = angler.carvedSkin ? new Material(angler.carvedSkin) : null;
        if (blade && Shader.Find("WildCamping/Wet") is { } wet) { blade.shader = wet; blade.SetFloat("_Thickness", 5); }
        if (angler.carvedModels) Lay(knife = angler.CarvedPart("knife", bench, blade), new Vector3(0.015f, top, -0.04f), Quaternion.Euler(0, 65, 90));
        bench.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Bench;
    }

    /// Lays a thing down there by its underside, and gives how high its top is over the bench's foot.
    static float Lay(Transform thing, Vector3 at, Quaternion turn)
    {
        thing.gameObject.SetActive(true);
        thing.SetLocalPositionAndRotation(at, turn);
        Bounds box = default;
        foreach (var r in thing.GetComponentsInChildren<Renderer>()) { r.enabled = true; r.shadowCastingMode = ShadowCastingMode.Off; if (box.size == Vector3.zero) box = r.bounds; else box.Encapsulate(r.bounds); }
        var foot = thing.parent.TransformPoint(at);
        thing.position += foot - new Vector3(box.center.x, box.min.y, box.center.z);
        return at.y + box.size.y;
    }

    public override string Offer(CampSpot spot) => Is(spot, CampSpot.Kind.Bench) ? "E  작업대에서 만들기" : "";
    public override void Tick(float dt, Press press)
    {
        if (camper.fire.Sim.Lit) Stuff.Ash = true;
        // There is one knife: in the hand it is not on the bench too.
        bool lies = !(TryGetComponent<Making>(out var making) && making.Cuts) && !(TryGetComponent<Whittling>(out var whittling) && whittling.Busy);
        if (knife && knife.gameObject.activeSelf != lies) knife.gameObject.SetActive(lies);
    }
    Transform knife;

    Recipes.Now Now => new() { have = pouch.Count, fire = camper.fire.Sim.Lit, all = Angler.Catches, whittles = angler.carvedModels && Carving.Enough(angler.Spares), lures = Carving.All.FindAll(c => !c.Has(Carving.Cut.Lost)).Count, flies = pouch.Flies, eaten = FlyBook.Fresh(Angler.Catches, Save.Clock()) is { } fresh ? FlyBook.Eaten(fresh) : null, band = FloatBook.Fresh(Angler.Catches, Save.Clock()), line = angler.Carved >= 0 ? Carving.All[angler.Carved] : null, ash = Stuff.Ash && !camper.fire.Sim.Lit };

    public override void Use(CampSpot spot)
    {
        if (!Is(spot, CampSpot.Kind.Bench) || Open || !notebook) return;
        // Whoever opens it the first time can make something at once: a rest for the rod.
        string note = null;
        if (Hint.First("bench") && Gear.Level(Gear.Thing.Rest) == 0 && pouch.Count(Food.Twigs) < 2)
        {
            for (int i = pouch.Count(Food.Twigs); i < 2; i++) pouch.Put(Food.Twigs);
            note = "작업대 곁에 마른 잔가지 둘이 놓여 있었다.";
        }
        board = new(Now) { note = note };
        begun = null;
        Raise();
    }

    protected override void Write(LastPage paper, UnityEngine.UIElements.VisualElement root) => WorkbenchPage.Draw(paper, root, board, pouch.Count);

    protected override void Keys() => Read(Controls.Step, Controls.LeftPressed || Controls.Pressed(Key.F), Controls.Pressed(Key.E), Controls.Pressed(Key.Tab) || Controls.Pressed(Key.N)); // F and N as in the notebook

    /// What E does with what is picked out, null for nothing.
    public static string Does(Recipes.Recipe r) => r == null || r.Finished || !r.learnt ? null : r.can ? "만들기" : r.lacks is { } food && Stuff.Is(food) && !Stuff.Bought(food) ? "재료부터 만들기" : r.way == Recipes.Way.Elsewhere || r.lacks != null ? "어디인지 보기" : null;

    /// One frame of the keys.
    public void Read(int wheel, bool next, bool use, bool tab)
    {
        if (tab) { shut = true; return; }
        if (wheel != 0 || next)
        {
            if (next) board.Turn(Now); else board.Step(-wheel); // rolled towards one, down the list
            Rustle();
            Print();
        }
        if (use && !next && board.Picked is { can: false, lacks: { } food } && Does(board.Picked) != null && Stuff.Is(food) && !Stuff.Bought(food)) // what it is made of is made here too: leafed on to that
        {
            board.Show(food, Now);
            Rustle();
            Print();
        }
        else if (use && Does(board.Picked) != null) (begun, shut) = (board.Picked, true);
    }

    protected override void Closed()
    {
        board = null;
        if (begun is not { } r) return;
        begun = null;
        if (r.can) pouch.Craft(r);
        else if (r.way == Recipes.Way.Elsewhere) { guide.Hear(r.where); Hint.Say(r.hint); }
        else if (r.lacks is { } food) { if (!Stuff.Bought(food)) guide.Hear(Pouch.Name(food)); Hint.Say(Gear.Lies(food)); }
    }
}
