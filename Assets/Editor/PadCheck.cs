using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Pictures of the hints as a pad shows them: Tools/unity.sh PadCheck.Hints "PAD HINTS DRAWN" (Logs/pad/hints-xbox.png, hints-playstation.png).
/// A player for Tools/check_pad.sh: Tools/unity.sh PadCheck.Build "PAD PLAYER BUILT".
public static class PadCheck
{
    static readonly string[] Shown =
    {
        "W A S D로 걷고 마우스로 둘러봅니다. Esc에 조작 안내가 있습니다",
        "왼쪽 버튼을 눌렀다 놓으면 낚싯줄을 던집니다",
        "찌를 지켜보세요. 쑥 잠기거나 솟아 누우면 왼쪽 버튼으로 챕니다",
        "걸렸다! 오른쪽 버튼으로 감되, 세게 당기면 놓아 주세요",
        "왼쪽 버튼  챙기기        오른쪽 버튼  놓아주기",
        "E  등불 내려놓기   왼쪽 버튼  끄기",
        "그물버섯   E  바늘에 꿰기   휠  고르기   Tab  접기",
        "W 줄을 타고 오르기  /  S 내려가기  /  E 바위 잡기",
        "Q  손에 든 낚싯대와 등에 멘 낚싯대를 바꿉니다",
        "N  낚은 물고기를 적는 수첩",
        "루어가 배 밑 바닥에 닿았다. 오른쪽 버튼으로 늘어진 줄을 감고, 왼쪽 버튼으로 툭 들었다 떨어뜨리세요",
        "E  닻 내리기        C를 누르면 손에 든 물고기를 사진으로 남깁니다",
        "줄이 물살에 휘어 파리를 끈다. 휠을 굴려 줄을 물살 위쪽으로 고쳐 놓으세요",
        "오른쪽 버튼을 꾹 또는 끊어 누르며 감고, 감으며 왼쪽 버튼으로 톡톡 채 보세요",
    };

    public static void Hints()
    {
        Directory.CreateDirectory("Logs/pad");
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Frame/Resources/GowunBatang.ttf");
        var ink = new Material(font.material);
        foreach (var family in new[] { PadFamily.Xbox, PadFamily.PlayStation, PadFamily.Nintendo })
        {
            const int w = 1600, h = 900, size = 30;
            var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var lines = System.Array.ConvertAll(Shown, s => PadMap.Words(s, family));
            foreach (var l in lines) font.RequestCharactersInTexture(l, size);
            RenderTexture.active = rt;
            GL.Clear(true, true, new Color(0.30f, 0.36f, 0.33f));
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, w, 0, h);
            for (int i = 0; i < lines.Length; i++)
            {
                float y = h - 50 - i * 58;
                // Dark on every side, as Hint draws it.
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        Write(font, ink, lines[i], w / 2f + dx * 1.5f, y + dy * 1.5f, size, new Color(0.03f, 0.025f, 0.02f, 0.4f));
                Write(font, ink, lines[i], w / 2f, y, size, new Color(1, 0.98f, 0.94f));
            }
            GL.PopMatrix();
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"Logs/pad/hints-{family.ToString().ToLower()}.png", image.EncodeToPNG());
            Object.DestroyImmediate(image);
            rt.Release();
        }
        Debug.Log("PAD HINTS DRAWN");
    }

    /// One line, centred on x.
    static void Write(Font font, Material ink, string text, float x, float y, int size, Color colour)
    {
        float width = 0;
        foreach (var c in text) if (font.GetCharacterInfo(c, out var ci, size)) width += ci.advance;
        x -= width / 2;
        ink.color = colour;
        ink.SetPass(0);
        GL.Begin(GL.QUADS);
        foreach (var c in text)
        {
            if (!font.GetCharacterInfo(c, out var ci, size)) continue;
            GL.TexCoord(ci.uvBottomLeft); GL.Vertex3(x + ci.minX, y + ci.minY, 0);
            GL.TexCoord(ci.uvTopLeft); GL.Vertex3(x + ci.minX, y + ci.maxY, 0);
            GL.TexCoord(ci.uvTopRight); GL.Vertex3(x + ci.maxX, y + ci.maxY, 0);
            GL.TexCoord(ci.uvBottomRight); GL.Vertex3(x + ci.maxX, y + ci.minY, 0);
            x += ci.advance;
        }
        GL.End();
    }

    public static void Build()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Lake.unity" }, "Builds/PadCheck.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        Debug.Log(result.result == BuildResult.Succeeded ? "PAD PLAYER BUILT" : "PLAYER FAILED");
    }
}
