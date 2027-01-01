using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// Fills the empty page at the end of the journal with the player's own photos and catch, in the hand of the other pages.
public class LastPage : MonoBehaviour
{
    public PanelSettings panel;
    public Font hand;
    public Texture2D paper;

    public const int Wide = 1024, High = 1453; // of the sheet; the paper picture itself is stored square

    const string Left = "Left page";
    /// Down the left page of the notebook in the hand, from where to where the thumb lies on its outer edge.
    public const float ThumbFrom = 1180, ThumbTo = 1420;

    RenderTexture sheet;

    public void Fill(Renderer page)
    {
        StopAllCoroutines();
        StartCoroutine(Draw(page));
    }

    IEnumerator Draw(Renderer page)
    {
        if (!sheet) sheet = Blank(Wide);
        page.material.SetTexture("_BaseColorMap", sheet);
        page.material.SetTexture("_EmissiveColorMap", sheet);

        // The first, the last and one from between: the journey rather than its latest minutes.
        var all = Photos.All;
        var picks = all.Count <= 3 ? all.ToArray() : new[] { all[0], all[all.Count / 2], all[^1] };
        var pictures = picks.Select(p => (p.hours, look: Photos.Load(p))).Where(p => p.look).ToArray();
        yield return Print(sheet, root =>
        {
            Sheet(root, 0, false);
            (float x, float y, float turn)[] places = { (96, 120, -3), (500, 190, 2.5f), (120, 535, 1.5f) };
            for (int i = 0; i < pictures.Length; i++)
            {
                var print = Box(root, places[i].x, places[i].y, 430, 316);
                print.style.backgroundColor = new Color(0.93f, 0.92f, 0.88f);
                print.style.rotate = new Rotate(places[i].turn);
                var look = Box(print, 14, 14, 402, 252);
                look.style.backgroundImage = pictures[i].look;
                look.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
                Write(print, 14, 264, 402, Photos.When(pictures[i].hours), 40);
            }

            float y = pictures.Length == 0 ? 170 : pictures.Length < 3 ? 600 : 910;
            foreach (var line in Words(pictures.Length)) y += Write(root, 118, y, 800, line, 64);
        });
        foreach (var p in pictures) Destroy(p.look);
    }

    public static RenderTexture Blank(int wide) => new(wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = true, anisoLevel = 8, mipMapBias = -0.6f };

    /// Draws once into `onto`, which is one or more sheets wide.
    public IEnumerator Print(RenderTexture onto, Action<VisualElement> draw)
    {
        var own = Instantiate(panel);
        own.targetTexture = onto;
        own.scaleMode = PanelScaleMode.ConstantPixelSize;
        own.scale = 1;
        own.clearColor = true;
        var document = new GameObject("Handwriting").AddComponent<UIDocument>();
        document.panelSettings = own;
        var root = document.rootVisualElement;
        root.style.width = onto.width;
        root.style.height = High;
        draw(root);
        yield return null;
        yield return null;
        yield return null;
        // The picture stays in the texture; nothing has to run for it any more.
        Destroy(document.gameObject);
        Destroy(own);
    }

    /// The empty paper, `turned` round for the other side of a spread, so that its stains do not repeat.
    public VisualElement Sheet(VisualElement parent, float x, bool turned)
    {
        var page = Box(parent, x, 0, Wide, High);
        if (turned) page.name = Left;
        var back = Box(page, 0, 0, Wide, High);
        back.style.backgroundImage = paper;
        back.style.unityBackgroundScaleMode = ScaleMode.StretchToFill;
        if (turned) back.style.rotate = new Rotate(180);
        return page;
    }

    static string[] Words(int photos)
    {
        var fish = Angler.Catches;
        int days = (int)(Save.Clock() / 24) + 1;
        string caught = "물고기는 낚지 않았다. 물만 보았다.";
        if (fish.Count > 0)
        {
            var best = fish.OrderByDescending(f => f.kg).First();
            caught = fish.Count == 1 ? $"한 마리를 낚았다. {best.kind}, {Angler.Weight(best.kg)}." : $"모두 {fish.Count}마리를 낚았다. 가장 큰 것은 {(int)(best.hours / 24) + 1}일째의 {best.kind}, {Angler.Weight(best.kg)}.";
        }
        return new[]
        {
            days == 1 ? "여기서 하루를 보냈다." : $"여기서 {days}일을 보냈다.",
            caught,
            photos == 0 ? "사진은 남기지 않았다. 눈에 담아 간다." : "이 장은 비워 두었길래 내가 채운다.",
        };
    }

    public static VisualElement Box(VisualElement parent, float x, float y, float wide, float high)
    {
        var e = new VisualElement();
        e.style.position = Position.Absolute;
        (e.style.left, e.style.top, e.style.width, e.style.height) = (x, y, wide, high);
        parent.Add(e);
        return e;
    }

    /// How high Write will make it.
    public static float Height(string text, int size, float wide) => Lines(text, size, wide).Count * size * 1.2f + size * 0.3f;

    /// A Korean letter of this hand is about 0.72 of its size wide, a space a third.
    public static float Long(string s, int size) => s.Sum(c => c == ' ' ? 0.3f : c < 128 ? 0.42f : 0.72f) * size;

    /// The text broken into lines at spaces only, as a hand writes Korean: never inside a word.
    public static System.Collections.Generic.List<string> Lines(string text, int size, float wide)
    {
        var lines = new System.Collections.Generic.List<string>();
        string line = "";
        foreach (var word in text.Split(' '))
        {
            string longer = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Long(longer, size) > wide * 0.94f) { lines.Add(line); line = word; }
            else line = longer;
        }
        lines.Add(line);
        return lines;
    }

    /// Returns the height the lines take.
    public float Write(VisualElement parent, float x, float y, float wide, string text, int size)
    {
        float high = Height(text, size, wide);
        // On a left page the thumb that holds the book lies over the first letters of the lowest rows: those stand further in.
        var (lines, on, left, down) = (Lines(text, size, wide), parent, x, y);
        for (; on != null && on.name != Left; on = on.parent) (left, down) = (left + on.style.left.value.value, down + on.style.top.value.value);
        if (on != null && left < 170)
            for (int i = 0; i < lines.Count; i++)
                if (down + (i + 1) * size * 1.2f > ThumbFrom && down + i * size * 1.2f < ThumbTo) lines[i] = new string('\u00a0', Mathf.RoundToInt(65 / (0.3f * size))) + lines[i];
        var box = Box(parent, x, y, wide, high);
        // A label for each line, 1.2 apart as Height reckons: how far a font's own lines stand apart depends on the text generator (1.0 or 1.25).
        for (int i = 0; i < lines.Count; i++)
        {
            var label = new Label(lines[i]);
            box.Add(label);
            label.style.position = Position.Absolute;
            label.style.left = 0;
            label.style.top = i * size * 1.2f;
            label.style.unityFontDefinition = FontDefinition.FromFont(hand);
            label.style.fontSize = size;
            label.style.color = label.style.unityTextOutlineColor = new Color(0.04f, 0.04f, 0.08f);
            label.style.unityTextOutlineWidth = 1.1f; // the pen of the font is a hair's breadth at arm's length
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.width = wide;
            label.style.marginLeft = label.style.marginTop = label.style.paddingLeft = label.style.paddingTop = 0;
        }
        return high;
    }
}
