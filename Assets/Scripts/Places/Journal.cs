using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// Sheets of someone's journal. E lifts one to the eyes and then keeps it; J looks through the kept ones. N opens the player's own notebook the same way; there E turns a leaf on, Q one back, and the wheel or F goes from tab to tab.
public class Journal : MonoBehaviour
{
    /// One per Place, in the same order, then the empty last page.
    public Renderer[] pages;
    /// Paper, whenever a sheet is raised or put away.
    public AudioClip[] rustles = Array.Empty<AudioClip>();

    /// Raised when a page is picked up.
    public static event Action<Place> Taken;
    public static bool Has(Place page) => kept.Contains((int)page);
    /// All seven found: the empty last page can be shown and filled.
    public static bool Complete => kept.Count(p => p < Laid) == Laid;

    const int Last = 7, Book = 8, Laid = Land.Small ? 2 : Last; // so many of them lie about; the others belong to places that are not built
    const float Reach = 2.2f, Lift = 0.55f;
    static readonly SortedSet<int> kept = new();
    static readonly int Glow = Shader.PropertyToID("_EmissiveColor");
    static readonly Vector3 Held = new(0, -0.012f, 0.27f);

    readonly Queue<int> next = new();
    Transform eye, sheet;
    Renderer leaf;
    Walker walker;
    Notebook notebook;
    Angler angler;
    Camper camper;
    MaterialPropertyBlock block;
    Vector3 from;
    Quaternion fromTurn;
    float lift;
    int near = -1, open, turned; // turned: the frame a leaf was last turned in
    bool fetched; // from where it lay: the hands reach for it

    /// The map is before the eyes.
    public bool Map => sheet && open == Book + Notebook.MapAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { kept.Clear(); Taken = null; }

    void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        walker = GetComponent<Walker>();
        notebook = GetComponent<Notebook>();
        angler = GetComponent<Angler>();
        camper = GetComponent<Camper>();
        block = new MaterialPropertyBlock();
        Save.Part("journal", () => kept.ToList(), list =>
        {
            kept.Clear();
            foreach (int page in list) if (page is >= 0 and < Last) { kept.Add(page); pages[page].gameObject.SetActive(false); }
        });
    }

    void Update()
    {
        if (Time.timeScale == 0 || Cursor.lockState != CursorLockMode.Locked) return;
        near = sheet || Fighting || walker.HandsFull || walker.Seated ? -1 : Nearest();
        bool book = sheet && notebook && sheet == notebook.Body;
        if (book) Hint.Offer(Foot(Map));
        else if (sheet) Hint.Offer(next.Count > 0 ? "E  다음 장" : "E  접어 넣기");
        else if (near >= 0) Hint.Offer("E  읽기");
        if (book && Leaves.Asked(open - Book, Notebook.Spreads, Notebook.Begins, Controls.Pressed(Key.E), Controls.Pressed(Key.Q), Controls.Pressed(Key.F), Controls.Step) is var to and >= 0)
        {
            if (Time.frameCount - turned > 3) Leaf(to); // a page takes three frames to be written (LastPage.Print)
        }
        else if (Controls.Pressed(Key.E))
        {
            if (sheet) Turn();
            else if (near >= 0) Take(near);
        }
        else if (Controls.Pressed(Key.J))
        {
            if (sheet) { next.Clear(); Turn(); }
            else if (!kept.Any(p => p < Laid)) Hint.Say("모은 일지가 없습니다. 곳곳에 남은 종이를 보고 E로 읽으면 모입니다");
            else if (Free())
            {
                foreach (int page in kept.Where(p => p < Laid)) next.Enqueue(page);
                if (Complete) next.Enqueue(Last);
                Turn();
            }
        }
        else if (Controls.Pressed(Key.N))
        {
            if (sheet) { next.Clear(); Turn(); }
            else if (Free()) Leaf(notebook.From);
        }
        else if (Controls.Pressed(Key.M))
        {
            if (sheet) { next.Clear(); Turn(); }
            else if (Free()) Leaf(Notebook.MapAt);
        }
    }

    /// The line at the foot while the notebook is open.
    public static string Foot(bool map) => (map ? "왼쪽 버튼  표시하기     " : "") + "E  다음 장     Q  앞 장     휠, F  갈래     N  덮기";

    void Leaf(int spread)
    {
        next.Clear();
        next.Enqueue(Book + spread);
        Turn();
        turned = Time.frameCount;
    }

    bool Fighting => angler && angler.Engaged;

    /// Hands and fish leave time to read; says why when not. What is carried (Belongings) asks it too.
    public bool Free()
    {
        bool free = !walker.HandsFull && !Fighting && (!TryGetComponent<PhotoCamera>(out var photos) || photos.Free());
        if (!free && !walker.Gazing) Hint.Say(Fighting ? "걸린 물고기를 먼저 챙기거나 놓아주세요" : TryGetComponent<Rower>(out var rower) && rower.Down != null ? "먼저 E로 노를 거두세요" : Crafts.First(camper ? camper.Down : null));
        return free;
    }

    int Nearest()
    {
        if (camper && !camper.HandsFree) return -1; // a lantern or a pot would hang in the air where it was; E puts it down first
        for (int i = 0; i < Last; i++)
        {
            if (kept.Contains(i)) continue;
            var to = pages[i].bounds.center - eye.position;
            if (to.magnitude < Reach && Vector3.Dot(to.normalized, eye.forward) > 0.88f) return i;
        }
        return -1;
    }

    public void Take(int page)
    {
        kept.Add(page);
        next.Enqueue(page);
        if (Complete) next.Enqueue(Last);
        Turn();
        Taken?.Invoke((Place)page);
    }

    /// For the play test: what E does with a sheet in hand, unless it is the last one.
    public void Next() { if (next.Count > 0) Turn(); }

    /// Puts the sheet in hand away and raises the next, if any.
    void Turn()
    {
        if (sheet) sheet.gameObject.SetActive(false);
        bool was = sheet;
        Voices.Play(rustles, eye.position + eye.forward * 0.3f, 0.5f, 1, 1, 0.08f);
        sheet = null;
        if (!next.TryDequeue(out int page))
        {
            walker.HandsFull = false;
            if (camper) camper.Reading[0] = camper.Reading[1] = null;
            if (was && kept.Count > 0) Hint.Once("journal", "J  모은 일지 보기");
            return;
        }
        walker.HandsFull = true;
        open = page;
        var shown = page >= Book ? notebook.Open(page - Book) : pages[page];
        sheet = shown.transform;
        if (page == Last) GetComponent<LastPage>().Fill(shown);
        // A page taken from the world rises from where it lay; a kept one comes up from the chest.
        bool lay = page >= Book ? was : sheet.gameObject.activeSelf && !sheet.IsChildOf(eye); // a leaf of the notebook is turned where it is held
        sheet.SetParent(eye, true);
        sheet.gameObject.SetActive(true);
        if (!lay) sheet.SetLocalPositionAndRotation(Held + new Vector3(0.03f, -0.26f, -0.02f), Quaternion.Euler(50, 0, 6) * Upright);
        from = sheet.localPosition;
        fromTurn = sheet.localRotation;
        lift = 0;
        fetched = lay && page < Book;
        if (camper)
            for (int i = 0; i < 2; i++)
            {
                var size = shown.GetComponent<MeshFilter>().sharedMesh.bounds;
                camper.Reading[i] = HandHold.Leaf(sheet, i * 2 - 1, size.extents.x, size.max.z);
            }
        Lit(leaf = shown, block, camper ? camper.fire : null);
    }

    /// Paper in the hand never falls fully dark, so it can be read at dusk. By day the sun does nearly all of it: with a strong glow on top the page went white at noon and its ink pale.
    /// By night it takes the light of the fire or lamp near by, as a share of what the eye takes for white. The eye stands still meanwhile (Day): left to itself it closed for the page, on and on, and the camp was gone.
    /// (Not in nits: the eye is set sixteen times apart looking into the fire and away from it, and the page was black or burnt by where one looked on opening it.)
    /// Called every frame it is held; the sheet is only touched when that light has changed.
    public static void Lit(Renderer sheet, MaterialPropertyBlock block, Campfire fire)
    {
        float night = Mathf.InverseLerp(0.02f, -0.07f, Day.ToSun(Day.Clock).y); // half an hour from the light of day to that of night: in one step the page was seen to switch as the sun went
        read = Time.frameCount;
        var glow = Color.Lerp(Color.white * Glows + Filled(sheet.transform), night > 0 ? Shine(fire, sheet.transform.position) * Night : default, night);
        if (sheet == lit && Mathf.Abs(night - dark) < 0.01f && Mathf.Abs(glow.r - shone.r) < 0.01f) return;
        (lit, dark, shone) = (sheet, night, glow);
        block.SetVector(Glow, glow); // as it is: SetColor takes it for a colour of the screen, and 0.27 became 0.06
        block.SetFloat(Weight, 0);
        block.SetColor(Paper, Color.white * Mathf.Lerp(Shade, Dim, night));
        block.SetFloat(Gloss, 0); // no sky mirrored over the ink
        sheet.SetPropertyBlock(block);
        if (sheet.transform.Find(Notebook.Tabs) is { } tabs) tabs.GetComponent<Renderer>().SetPropertyBlock(block);
    }
    static Renderer lit;
    static float dark;
    static Color shone;
    static int read = -9;
    /// A page is in the hands.
    public static bool Reading => Time.frameCount - read < 3;

    /// What the bright ground throws up at a page turned from the sun, and what comes through the sheet from behind: by the sky alone it was as dark as cement among sunlit gravel. None on a page in the sun, or it burnt out, and none from evening on, when the sky's light is raised (Day).
    /// shortcut: a page turned to the sun counts as sunlit though a crown or the mountain shades it; ask the sun's shadow when that looks too dark
    static Color Filled(Transform sheet)
    {
        var toSun = Day.ToSun(Day.Clock);
        float sunlit = Mathf.InverseLerp(0, 0.5f, Vector3.Dot(sheet.up, toSun)) * Weather.Now.Shine; // its front looks along its own up
        return Shaded * (Mathf.Lerp(0.6f, 0.4f, Weather.Now.Cloud) * (1 - sunlit) * Mathf.InverseLerp(0.05f, 0.25f, toSun.y));
    }
    static readonly Color Shaded = new(1, 0.91f, 0.78f);

    static Color Shine(Campfire fire, Vector3 at)
    {
        float lux = fire ? fire.Lit / Mathf.Max(1, (fire.transform.position - at).sqrMagnitude) : 0;
        if (Lamplight.Lit is { } lamp) lux = Mathf.Max(lux, lamp.Busy ? InHand : lamp.Lux(at) * 5);
        float k = lux / (lux + 15); // nearly all beside the fire, two thirds of it 6 m off
        // By the sky alone the paper is the palest thing about, as paper is, and more so while the dusk lasts; by a flame it needs less.
        var sky = Color.Lerp(Moon * Mathf.Lerp(1, 1.35f, Mathf.InverseLerp(-0.27f, -0.16f, Day.ToSun(Day.Clock).y)), Beside, k);
        return Color.Lerp(sky, Warm, k);
    }
    const float Glows = 0.01f, Shade = 0.7f, Dim = 0.05f, InHand = 40; // by day: the ink a third of the paper at noon (WalkCheck.Papers); by night white paper took so much of the sky's light that it burnt under the moon
    // Shares of white before the film curve (ACES): about 120 and 100 of 255 on the paper. Reckoned to fit the pictures of WalkCheck.NightPaper (508) and of a build.
    static readonly Color Moon = new(0.34f, 0.355f, 0.38f), Beside = Color.white * 0.17f, Warm = new(0.5f, 0.31f, 0.16f);
    /// Times that light, for finding the right one in a build (Bench, -paper).
    public static float Night = 1;
    static readonly int Weight = Shader.PropertyToID("_EmissiveExposureWeight");
    static readonly int Gloss = Shader.PropertyToID("_Smoothness");
    static readonly int Paper = Shader.PropertyToID("_BaseColor");

    static readonly Quaternion Upright = Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, 180, 0);

    void LateUpdate()
    {
        if (!sheet) return;
        Lit(leaf, block, camper ? camper.fire : null);
        lift = Mathf.Min(1, lift + Time.deltaTime / Lift);
        if (camper) foreach (var hold in camper.Reading) hold.Closed = fetched ? lift : 1;
        float k = Mathf.SmoothStep(0, 1, lift), t = Time.time;
        var sway = new Vector3(Mathf.Sin(t * 0.9f), Mathf.Sin(t * 1.4f + 1)) * 0.0012f;
        sheet.SetLocalPositionAndRotation(Vector3.Lerp(from, Held + sway, k),
            Quaternion.Slerp(fromTurn, Quaternion.Euler(4 + Mathf.Sin(t * 1.1f) * 0.6f, 0, -1.5f + Mathf.Sin(t * 0.7f) * 0.5f) * Upright, k));
    }
}
