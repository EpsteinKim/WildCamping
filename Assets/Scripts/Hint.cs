using System.Collections.Generic;
using UnityEngine;

/// Short words on screen for every feature. Draws only while there is something to read, because an idle OnGUI still costs each frame.
public class Hint : MonoBehaviour
{
    static Hint self;
    string note = "", offer = "";
    float noteAge = 99, offerAge = 99;
    GUIStyle style;

    static readonly Queue<string> waiting = new();
    static List<string> told = new(); // the first-time words this journey has had, by key

    static Hint Self => self ? self : self = new GameObject("Hint").AddComponent<Hint>();

    /// Something happened: shown for a few seconds.
    public static void Say(string text) { Self.note = text; Self.noteAge = 0; Self.enabled = true; }

    /// What a key would do right now: call every frame it applies.
    public static void Offer(string text) { Self.offer = text; Self.offerAge = 0; Self.enabled = true; }

    /// True the first time in the life of a save, for words that explain something.
    public static bool First(string key)
    {
        if (told.Contains(key)) return false;
        told.Add(key);
        return true;
    }

    /// Explains something once in the life of a save, as soon as no other words are on screen.
    public static void Once(string key, string text) { if (First(key)) { waiting.Enqueue(text); Self.enabled = true; } }

    public static void Register() => Save.Part("hints", () => told, list => { told = list ?? new(); waiting.Clear(); });

    void Update()
    {
        if (Time.timeScale == 0) return;
        noteAge += Time.unscaledDeltaTime;
        offerAge += Time.unscaledDeltaTime;
        if (noteAge > 6 && waiting.TryDequeue(out var text)) Say(text);
        if (noteAge > 6 && offerAge > 0.3f) enabled = false;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.timeScale == 0) return;
        style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = Resources.Load<Font>("GowunBatang") };
        style.fontSize = Screen.height / 38;
        Line(offer, Mathf.Clamp01(1 - offerAge * 4), 0.74f);
        Line(note, Mathf.Clamp01(6 - noteAge), 0.82f);
    }

    void Line(string text, float alpha, float height)
    {
        if (alpha <= 0) return;
        var at = new Rect(0, Screen.height * height, Screen.width, Screen.height * 0.06f);
        // Dark on every side, so the thin strokes hold on sunlit pebbles too.
        float edge = Screen.height / 720f;
        GUI.color = new Color(0.03f, 0.025f, 0.02f, alpha * 0.4f);
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                GUI.Label(new Rect(at.x + x * edge, at.y + (y + 0.5f) * edge, at.width, at.height), text, style);
        GUI.color = new Color(1, 0.98f, 0.94f, alpha);
        GUI.Label(at, text, style);
    }
}
