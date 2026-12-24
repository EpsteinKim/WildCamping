using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor.SceneManagement;
using UnityEngine;

/// How the hint line lays out: every literal Korean hint in Assets/Scripts measured in the hint's font and size at four screen shapes, with the
/// PlayStation button names (the longest), and the longest few drawn over the lake as the player would see them. Logs/hints/NN/.
/// Tools/unity.sh HintCheck.Lines "HINTS LAID OUT"
public static class HintCheck
{
    static readonly (int w, int h)[] Screens = { (1920, 1080), (2560, 1080), (1680, 1050), (1024, 768) };

    /// An explanation dropped before it could be read is given again the next time; one that was read is not. Tools/unity.sh HintCheck.Dropped "HINT DROPPED"
    public static void Dropped()
    {
        const System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        bool Again(float read)
        {
            string key = "check " + read;
            Hint.First(key);
            Hint.Explain("걸렸다! 시험");
            typeof(Hint).GetField("lessonAge", Inside).SetValue(typeof(Hint).GetField("self", Inside).GetValue(null), read);
            Hint.Drop("걸렸다!", key);
            return !Hint.Told(key);
        }
        bool early = Again(0.5f), late = Again(4);
        // One from the queue is on screen: gone once a cast is made, once a fish is at the bait, and any other once it is hooked.
        bool Gone(string key, float read, System.Action then)
        {
            Hint.Once(key, "시험");
            var self = (Hint)typeof(Hint).GetField("self", Inside).GetValue(null);
            bool On() => (float)typeof(Hint).GetField("lessonAge", Inside).GetValue(self) < (float)typeof(Hint).GetField("lessonLife", Inside).GetValue(self);
            foreach (var age in new[] { "noteAge", "lessonAge", "offerAge" }) typeof(Hint).GetField(age, Inside).SetValue(self, 99f);
            for (float t = 0; t < read + 1; t += 0.1f) self.Tick(0.1f);
            bool came = On();
            then();
            return came && !On();
        }
        bool cast = Gone("check cast", 3, () => Hint.Done("check cast")), bite = Gone("check bite", 0, Hint.Hold), hooked = Gone("check hooked", 3, Hint.Over);
        bool kept = !Hint.Told("check bite") && Hint.Told("check cast") && Hint.Told("check hooked");
        Debug.Log($"HINT DROPPED {(early && !late && cast && bite && hooked && kept ? "OK" : "WRONG")}: after 0.5 s told again {early}, after 4 s {late}; gone by a cast {cast}, a bite {bite}, a hooked fish {hooked}; only the unread one comes again {kept}");
    }

    /// Every sentence of the first evening and of the lure and the fly that names a key, as drawn for the keyboard and, right of it, for an Xbox pad. No scene. Tools/unity.sh HintCheck.Pads "PADS DRAWN"
    public static void Pads()
    {
        var literal = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
        string[] files = { "Guide/Goals/Goals.cs", "Guide/FirstCasts.cs", "Guide/LineSign.cs", "Guide/Guide.cs", "Guide/Missed.cs", "Camp/Cooking/CookingSim.cs", "Camp/Sleeper.cs", "Camp/Camper.cs", "Camp/Lantern.cs" };
        var rows = files.SelectMany(f => File.ReadAllLines("Assets/Scripts/" + f)).Where(l => !l.TrimStart().StartsWith("//")).SelectMany(l => literal.Matches(l).Cast<Match>().Select(m => m.Groups[1].Value))
            .Where(t => Regex.IsMatch(t, "[가-힣]") && PadMap.Signs(t, PadFamily.Xbox) != t).Distinct().ToArray();
        Ink.Paint = Shader.Find("Hidden/WildCamping/Ink") ?? Ink.Paint;
        Directory.CreateDirectory("Logs/hints/pads");
        const int each = 26, w = 3200, h = 1500;
        for (int page = 0; page * each < rows.Length; page++)
        {
            var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture.active = rt;
            GL.Clear(true, true, new Color(0.05f, 0.06f, 0.08f));
            Ink.Begin(w, h);
            for (int i = 0; i < each && page * each + i < rows.Length; i++)
            {
                float y = (i + 0.7f) * h / (each + 0.4f);
                for (int pad = 0; pad < 2; pad++)
                {
                    string text = PadMap.Signs(rows[page * each + i], pad == 1 ? PadFamily.Xbox : null);
                    Ink.Line(text, new Vector2(w * (0.25f + 0.5f * pad), y), Mathf.Min(26, 26 * w * 0.48f / Mathf.Max(1, Ink.LineWide(text, 26))), Ink.White, 0.5f);
                }
            }
            Ink.End();
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            File.WriteAllBytes($"Logs/hints/pads/{page + 1}.jpg", image.EncodeToJPG(90));
            RenderTexture.active = null;
            rt.Release();
        }
        Debug.Log($"PADS DRAWN {rows.Length}");
    }

    public static void Lines()
    {
        var font = Resources.Load<Font>("GowunBatang");
        var call = new Regex(@"(Hint\.(Once|While|Lore|Say|Explain|Offer)|Teach|\bSay)\s*\(");
        var literal = new Regex("\\$?\"((?:[^\"\\\\]|\\\\.)*)\"");
        var hints = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories).SelectMany(f => File.ReadAllLines(f).Select((line, n) => (f, n, line)))
            .SelectMany(l => call.Matches(l.line).Cast<Match>().SelectMany(m => literal.Matches(l.line[(m.Index + m.Length)..]).Cast<Match>()
                .Select(s => (where: $"{Path.GetFileName(l.f)}:{l.n + 1}", text: Regex.Replace(s.Groups[1].Value, @"\{[^}]*\}", "산천어")))))
            .Where(h => Regex.IsMatch(h.text, "[가-힣]")).Distinct().ToList();
        int worst = 0;
        foreach (var (w, h) in Screens)
            foreach (var (where, text) in hints)
            {
                int lines = Lines(font, PadMap.Words(text, PadFamily.PlayStation), w, h).lineCount;
                worst = Mathf.Max(worst, lines);
                if (lines > 1) Debug.Log($"HINT {w}x{h} {lines} lines {where}: {text}");
            }
        Debug.Log($"HINTS {hints.Count}, most lines {worst}");

        // The longest drawn over the lake, at the widest and the narrowest screens.
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Object.FindAnyObjectByType<Day>()?.Show(11);
        var cam = Camera.main;
        int k = 1; string folder;
        while (Directory.Exists(folder = $"Logs/hints/{k:00}")) k++;
        Directory.CreateDirectory(folder);
        var longest = hints.OrderByDescending(h => font ? Lines(font, PadMap.Words(h.text, PadFamily.PlayStation), 1024, 768).lineCount * 1000 + h.text.Length : h.text.Length).Take(2).ToList();
        foreach (var (w, h) in new[] { Screens[0], Screens[3] })
            foreach (var (where, text) in longest)
            {
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam.targetTexture = rt;
                for (int i = 0; i < 6; i++) cam.Render();
                // The explanation's line, and a piece of news above it, as Hint draws them both at once.
                Draw(font, rt, PadMap.Words(text, PadFamily.PlayStation), 0.84f);
                Draw(font, rt, "줄이 끊어졌다", 0.77f);
                RenderTexture.active = rt;
                var image = new Texture2D(w, h, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                File.WriteAllBytes($"{folder}/{w}x{h}-{where.Replace(':', '-')}.jpg", image.EncodeToJPG(90));
                RenderTexture.active = null;
                cam.targetTexture = null;
                rt.Release();
            }
        Debug.Log("HINTS LAID OUT " + Path.GetFullPath(folder));
    }

    /// As Hint.Line lays it out: centred in a strip the width of the screen and 6 % of its height, the font at a 38th of the height, wrapping.
    static TextGenerator Lines(Font font, string text, int w, int h)
    {
        var gen = new TextGenerator();
        gen.Populate(text, new TextGenerationSettings
        {
            font = font, fontSize = h / 38, lineSpacing = 1, richText = false, scaleFactor = 1, color = Color.white, textAnchor = TextAnchor.MiddleCenter,
            generationExtents = new Vector2(w, h * 0.06f), pivot = new Vector2(0.5f, 0.5f), horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow,
            updateBounds = true,
        });
        return gen;
    }

    static void Draw(Font font, RenderTexture rt, string text, float height)
    {
        var gen = Lines(font, text, rt.width, rt.height);
        var verts = gen.verts;
        RenderTexture.active = rt;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, rt.width, rt.height, 0);
        font.material.SetPass(0);
        float edge = rt.height / 720f, cx = rt.width / 2f, cy = rt.height * (height + 0.03f);
        foreach (var (dx, dy, colour) in new[] { (-edge, -edge, new Color(0.03f, 0.025f, 0.02f, 0.4f)), (edge, edge, new Color(0.03f, 0.025f, 0.02f, 0.4f)), (0f, 0f, new Color(1, 0.98f, 0.94f, 1)) })
        {
            GL.Begin(GL.QUADS);
            GL.Color(colour);
            for (int i = 0; i + 3 < verts.Count; i += 4)
                for (int j = 0; j < 4; j++)
                {
                    var v = verts[i + j];
                    GL.TexCoord2(v.uv0.x, v.uv0.y);
                    GL.Vertex3(cx + v.position.x + dx, cy - v.position.y + dy, 0);
                }
            GL.End();
        }
        GL.PopMatrix();
        RenderTexture.active = null;
    }
}
