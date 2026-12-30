using UnityEngine;

/// The sheet in the tin on the island, where whoever rowed over wrote a line. It is read and put back; it belongs to the place and not to the journal.
public class IslandNote : Chore
{
    public Renderer sheet;

    static readonly Quaternion Upright = Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, 180, 0);
    static readonly int Glow = Shader.PropertyToID("_EmissiveColor");

    Pose lies;
    Transform paper;
    HandHold[] holds;
    float lift;
    bool up;

    public override bool Busy => up || lift > 0;
    public override string Down => up ? "E로" : null;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        paper = sheet.transform;
        lies = new Pose(paper.position, paper.rotation);
        var size = sheet.GetComponent<MeshFilter>().sharedMesh.bounds;
        holds = new[] { HandHold.Leaf(paper, -1, size.extents.x, size.max.z), HandHold.Leaf(paper, 1, size.extents.x, size.max.z) };
    }

    public override string Offer(CampSpot spot) => up ? "E  도로 넣어 두기" : lift == 0 && Near ? "E  읽기" : "";

    bool Near
    {
        get
        {
            var to = lies.position - eye.position;
            return to.sqrMagnitude < 2.2f * 2.2f && Vector3.Dot(to.normalized, eye.forward) > 0.9f;
        }
    }

    public override void Use(CampSpot spot)
    {
        if (!up && !Near) return;
        up = !up;
        if (!up) { if (told) Hint.Once("rumour", "쪽지에 적힌 놈도 노릴 수 있습니다. 언제 무엇으로 갈지 N을 눌러 수첩에서 보세요"); return; }
        if (Save.Open && Island.On(lies.position) && TryGetComponent<LastPage>(out var hand)) StartCoroutine(Add(hand, Quarry.Read(Angler.Catches, Save.Clock())));
        // Paper in the hand never falls fully dark, as with the journal.
        var block = new MaterialPropertyBlock();
        block.SetVector(Glow, Color.white * (Day.IsNight ? 0.2f : 0.69f)); // linear: SetColor would darken it
        sheet.SetPropertyBlock(block);
    }

    Texture old;
    RenderTexture whole;
    string written;
    bool told;

    /// The later lines under the old ones. The sheet is changed only once it is drawn: until then the old one is in the hand.
    System.Collections.IEnumerator Add(LastPage hand, System.Collections.Generic.List<string> lines)
    {
        told = lines.Count > 0;
        string now = string.Join("|", lines);
        if (!told || written == now) yield break;
        written = now;
        old ??= sheet.sharedMaterial.GetTexture("_BaseColorMap");
        whole ??= LastPage.Blank(LastPage.Wide);
        yield return hand.Print(whole, root => Draw(hand, root, old, lines));
        sheet.material.SetTexture("_BaseColorMap", whole);
        sheet.material.SetTexture("_EmissiveColorMap", whole);
    }

    /// From the ruled line after the last of the old ones, in the same hand and size.
    public static void Draw(LastPage hand, UnityEngine.UIElements.VisualElement root, Texture old, System.Collections.Generic.List<string> lines)
    {
        var page = LastPage.Box(root, 0, 0, LastPage.Wide, LastPage.High);
        page.style.backgroundImage = UnityEngine.UIElements.Background.FromTexture2D((Texture2D)old);
        page.style.unityBackgroundScaleMode = ScaleMode.StretchToFill;
        page = LastPage.Box(page, 0, 0, LastPage.Wide, LastPage.High);
        page.style.opacity = 0.85f; // pencil, as the old ones
        float y = 1086;
        foreach (var entry in lines)
            foreach (var line in LastPage.Lines(entry, 62, 860)) { hand.Write(page, 112, y, 880, line, 62); y += 76; }
    }

    public override void Tick(float dt, Press press)
    {
        if (!Busy) return;
        if (up && (lies.position - eye.position).sqrMagnitude > 3 * 3) up = false;
        lift = Mathf.MoveTowards(lift, up ? 1 : 0, dt / 0.6f);
        float k = Mathf.SmoothStep(0, 1, lift), t = Time.time;
        var at = eye.TransformPoint(new Vector3(0, -0.012f, 0.27f) + new Vector3(Mathf.Sin(t * 0.9f), Mathf.Sin(t * 1.4f + 1)) * 0.0012f);
        paper.SetPositionAndRotation(Vector3.Lerp(lies.position, at, k), Quaternion.Slerp(lies.rotation, eye.rotation * Quaternion.Euler(4, 0, -1.5f) * Upright, k));
        for (int i = 0; i < 2; i++) { holds[i].Closed = lift; camper.Held[i] = holds[i]; }
        if (lift == 0) sheet.SetPropertyBlock(null);
    }
}
