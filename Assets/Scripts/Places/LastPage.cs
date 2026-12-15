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

    const int Wide = 1024, High = 1453; // of the sheet; the paper picture itself is stored square

    RenderTexture sheet;

    public void Fill(Renderer page)
    {
        StopAllCoroutines();
        StartCoroutine(Draw(page));
    }

    IEnumerator Draw(Renderer page)
    {
        if (!sheet) sheet = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = true, anisoLevel = 8 };
        page.material.SetTexture("_BaseColorMap", sheet);
        page.material.SetTexture("_EmissiveColorMap", sheet);

        var own = Instantiate(panel);
        own.targetTexture = sheet;
        own.scaleMode = PanelScaleMode.ConstantPixelSize;
        own.scale = 1;
        own.clearColor = true;
        var document = new GameObject("Last page").AddComponent<UIDocument>();
        document.panelSettings = own;
        var root = document.rootVisualElement;
        root.style.width = Wide;
        root.style.height = High;
        root.style.backgroundImage = paper;
        root.style.unityBackgroundScaleMode = ScaleMode.StretchToFill;

        // The first, the last and one from between: the journey rather than its latest minutes.
        var all = Photos.All;
        var picks = all.Count <= 3 ? all.ToArray() : new[] { all[0], all[all.Count / 2], all[^1] };
        var pictures = picks.Select(p => (p.hours, look: Photos.Load(p))).Where(p => p.look).ToArray();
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

        yield return null;
        yield return null;
        yield return null;
        // The picture stays in the texture; nothing has to run for it any more.
        Destroy(document.gameObject);
        Destroy(own);
        foreach (var p in pictures) Destroy(p.look);
    }

    static string[] Words(int photos)
    {
        var fish = Angler.Catches;
        int days = (int)(Save.Clock() / 24) + 1;
        string caught = "물고기는 낚지 않았다. 물만 보았다.";
        if (fish.Count > 0)
        {
            var best = fish.OrderByDescending(f => f.kg).First();
            caught = fish.Count == 1 ? $"한 마리를 낚았다. {best.kind}, {best.kg:0.0}kg." : $"모두 {fish.Count}마리를 낚았다. 가장 큰 것은 {(int)(best.hours / 24) + 1}일째의 {best.kind}, {best.kg:0.0}kg.";
        }
        return new[]
        {
            days == 1 ? "여기서 하루를 보냈다." : $"여기서 {days}일을 보냈다.",
            caught,
            photos == 0 ? "사진은 남기지 않았다. 눈에 담아 간다." : "이 장은 비워 두었길래 내가 채운다.",
        };
    }

    static VisualElement Box(VisualElement parent, float x, float y, float wide, float high)
    {
        var e = new VisualElement();
        e.style.position = Position.Absolute;
        (e.style.left, e.style.top, e.style.width, e.style.height) = (x, y, wide, high);
        parent.Add(e);
        return e;
    }

    /// Returns the height the lines take.
    float Write(VisualElement parent, float x, float y, float wide, string text, int size)
    {
        // A Korean letter of this hand is about 0.72 of its size wide, a space a third.
        float length = text.Sum(c => c == ' ' ? 0.3f : c < 128 ? 0.42f : 0.72f) * size;
        int rows = Mathf.CeilToInt(length / (wide * 0.94f));
        float high = rows * size * 1.2f + size * 0.3f;
        var label = new Label(text);
        Box(parent, x, y, wide, high).Add(label);
        label.style.unityFontDefinition = FontDefinition.FromFont(hand);
        label.style.fontSize = size;
        label.style.color = new Color(0.1f, 0.1f, 0.14f);
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.width = wide;
        label.style.marginLeft = label.style.marginTop = label.style.paddingLeft = label.style.paddingTop = 0;
        return high;
    }
}
