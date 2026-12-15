using UnityEngine;

/// Short words on screen for every feature. Draws only while there is something to read, because an idle OnGUI still costs each frame.
public class Hint : MonoBehaviour
{
    static Hint self;
    string note = "", offer = "";
    float noteAge = 99, offerAge = 99;

    static Hint Self => self ? self : self = new GameObject("Hint").AddComponent<Hint>();

    /// Something happened: shown for a few seconds.
    public static void Say(string text) { Self.note = text; Self.noteAge = 0; Self.enabled = true; }

    /// What a key would do right now: call every frame it applies.
    public static void Offer(string text) { Self.offer = text; Self.offerAge = 0; Self.enabled = true; }

    void Update()
    {
        noteAge += Time.unscaledDeltaTime;
        offerAge += Time.unscaledDeltaTime;
        if (noteAge > 6 && offerAge > 0.3f) enabled = false;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        Line(offer, Mathf.Clamp01(1 - offerAge * 4), 0.74f);
        Line(note, Mathf.Clamp01(6 - noteAge), 0.82f);
    }

    static void Line(string text, float alpha, float height)
    {
        if (alpha <= 0) return;
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Screen.height / 42 };
        var at = new Rect(0, Screen.height * height, Screen.width, Screen.height * 0.06f);
        GUI.color = new Color(0, 0, 0, alpha * 0.6f);
        GUI.Label(new Rect(at.x + 1, at.y + 2, at.width, at.height), text, style);
        GUI.color = new Color(1, 1, 1, alpha * 0.9f);
        GUI.Label(at, text, style);
    }
}
