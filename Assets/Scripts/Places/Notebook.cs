using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The player's own notebook. Three spreads for the fish: a drawing for each kind that was landed, with what was noted about it; a kind not met yet is an empty outline.
/// The last spread is the map (SketchMap).
/// Journal lifts it to the eyes.
[RequireComponent(typeof(LastPage))]
public class Notebook : MonoBehaviour
{
    public static readonly string[] Kinds = { "피라미", "무지개송어", "곤들매기", Angler.Catfish, "붕어", "잉어", "빙어", "쏘가리", "산천어", "열목어", Angler.Old, Species.Taimen };
    static readonly float[] Long = { 560, 800, 600, 740, 520, 800, 480, 660, 600, 740, 800, 860 }; // of the drawings; small fish are drawn small
    /// How many stand on each page. The two that are the only ones of their kind have a page each.
    static readonly int[] Share = { 2, 3, 3, 2, 1, 1 };
    public const int Spreads = 4;

    /// In the order of Kinds.
    public Texture2D[] drawings, outlines;
    public Material leaf, cover;

    const float Tall = 0.262f, Page = Tall * LastPage.Wide / LastPage.High, Edge = 0.006f;

    Renderer book;
    RenderTexture spread;
    int at;

    public Transform Body => book ? book.transform : null;

    /// Over to the next spread, and round; the book opens there until it is turned again.
    public void Leaf() => at = (at + 1) % Spreads;

    /// The open book, filled in.
    public Renderer Open()
    {
        if (!book)
        {
            spread = LastPage.Blank(LastPage.Wide * 2);
            book = Part("Notebook", Bent(Page, Tall, 0), leaf, null);
            book.material.SetTexture("_BaseColorMap", spread);
            book.material.SetTexture("_EmissiveColorMap", spread);
            Bounce.On(Part("Cover", Bent(Page + Edge, Tall + Edge * 2, 0.004f), cover, book.transform));
            book.gameObject.SetActive(false);
        }
        StopAllCoroutines();
        StartCoroutine(GetComponent<LastPage>().Print(spread, at == Spreads - 1 && TryGetComponent<SketchMap>(out var sketch) ? root => sketch.Fill(root, GetComponent<LastPage>()) : Draw));
        return book;
    }

    static Renderer Part(string name, Mesh mesh, Material skin, Transform parent)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = skin;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    /// Two pages that rise from the fold and fall to the outer edge, lying like the sheets of the journal: face up, the top towards -z, the left towards +x.
    static Mesh Bent(float page, float tall, float below)
    {
        const int n = 40;
        var points = new Vector3[(n + 1) * 2];
        var uvs = new Vector2[points.Length];
        var tris = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, side = Mathf.Abs(u * 2 - 1), rise = 0.011f * Mathf.Sin(Mathf.PI * Mathf.Pow(side, 0.45f)) - below;
            for (int j = 0; j < 2; j++)
            {
                points[i * 2 + j] = new Vector3((0.5f - u) * 2 * page, rise, (0.5f - j) * tall);
                uvs[i * 2 + j] = new Vector2(u, j);
            }
            if (i < n) tris.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 2, i * 2 + 1, i * 2 + 3 });
        }
        var mesh = new Mesh { vertices = points, uv = uvs, triangles = tris.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }

    void Draw(UnityEngine.UIElements.VisualElement root)
    {
        var paper = GetComponent<LastPage>();
        var sheets = new[] { paper.Sheet(root, 0, true), paper.Sheet(root, LastPage.Wide, false) };
        for (int n = 0; n < 6; n++)
        {
            int side = n / 3, i = n % 3, k = Share.Take(at * 2 + side).Sum() + i;
            if (i >= Share[at * 2 + side]) continue;
            var met = Angler.Catches.Where(c => c.kind == Kinds[k]).ToList();
            // Three on a page stand closer together and in a smaller hand.
            bool close = Share[at * 2 + side] == 3;
            var page = sheets[side];
            float top = close ? 35 + i * 468 : Share[at * 2 + side] == 1 ? 330 : 55 + i * 695, high = Long[k] / 2, left = i % 2 == 0 ? 90 : 954 - Long[k];
            var picture = LastPage.Box(page, left, top + (close ? 105 : 150) - high / 2, Long[k], high);
            picture.style.backgroundImage = met.Count > 0 ? drawings[k] : outlines[k];
            if (met.Count == 0) continue;
            float y = top + (close ? 195 : 285);
            y += paper.Write(page, 100, y, 850, Kinds[k], close ? 78 : 92) - 30;
            var lines = Notes(met).ToList();
            foreach (var line in lines) y += paper.Write(page, 100, y, 850, line, !close ? 58 : lines.Count > 3 ? 43 : 50) - 18;
        }
    }

    public static IEnumerable<string> Notes(List<Catch> met)
    {
        int free = met.Count(c => c.released);
        yield return met.Count == 1 ? $"한 마리, {Angler.Weight(met[0].kg)}." : $"모두 {Many(met.Count)}. 가장 큰 것은 {Angler.Weight(met.Max(c => c.kg))}.";
        // Where it was met most; more would not fit under the drawing.
        var places = met.Select(c => c.where).Where(w => !string.IsNullOrEmpty(w)).GroupBy(w => w).OrderByDescending(g => g.Count()).Select(g => g.Key).Take(2).ToArray();
        yield return (places.Length > 0 ? string.Join(", ", places) + "에서. " : "") + Hours(met) + ".";
        var kind = Species.Of(met[0].kind);
        if (free > 0 && kind is not { spared: true }) yield return met[0].kind == Angler.Old && free == met.Count ? "놓아주었다. 또 만날지도 모른다." : met.Count == 1 ? "놓아주었다." : free == met.Count ? "모두 놓아주었다." : $"{Many(free)}는 놓아주었다.";
        if (kind?.remark != null) yield return kind.remark;
    }

    static string Many(int n) => n < 5 ? new[] { "", "한", "두", "세", "네" }[n] + " 마리" : $"{n}마리";

    static readonly (string name, int from, int to)[] Parts = { ("새벽", 4, 8), ("아침", 8, 11), ("낮", 11, 17), ("저녁", 17, 21), ("밤", 21, 24), ("한밤", 0, 4) };

    public static string PartOf(double hours) => Parts.First(p => hours % 24 >= p.from && hours % 24 < p.to).name;

    static string Hours(List<Catch> met) => string.Join(", ", Parts.OrderByDescending(p => met.Count(c => c.hours % 24 >= p.from && c.hours % 24 < p.to)).Take(2).Select(p =>
    {
        var hours = met.Select(c => (int)(c.hours % 24)).Where(h => h >= p.from && h < p.to).ToArray();
        static int Clock(int h) => (h + 11) % 12 + 1;
        return hours.Length == 0 ? null : hours.Min() == hours.Max() ? $"{p.name} {Clock(hours[0])}시" : $"{p.name} {Clock(hours.Min())}시부터 {Clock(hours.Max())}시";
    }).Where(t => t != null)) + " 무렵";
}
