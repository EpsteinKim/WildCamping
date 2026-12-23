using System.Collections.Generic;
using UnityEngine;

/// Short words on screen for every feature: news goes first for a moment, then what a key would do. A first-time explanation has a line of its own,
/// kept long enough to be read; news that comes meanwhile shows above it instead of wiping it. Draws only while there is something to read, because an idle OnGUI still costs each frame.
public class Hint : MonoBehaviour
{
    static Hint self;
    string note = "", offer = "", lesson = "";
    float noteAge = 99, offerAge = 99, shown, lessonAge = 99, lessonLife;
    GUIStyle style;
    readonly GUIContent measured = new();

    const float Stays = 6, Early = 2.5f, Waits = 15, Apart = 5; // seconds: a note's life, how long it goes before an offer, how long an explanation is still worth giving, how far apart two come that answer nothing the player did
    static float busyUntil, free; // free: a clock that stands still while the hands are full, so that no fight uses up the wait
    /// The hands are full (a bite, a fight, a fish being lifted): call every frame it holds. Explanations that wait (Once) wait for it to end.
    public static void Hold() => busyUntil = Time.unscaledTime + 0.25f;

    static readonly Queue<(string key, string text, float since)> waiting = new();
    static List<string> told = new(); // the first-time words this journey has had, by key

    static Hint Self => self ? self : self = new GameObject("Hint").AddComponent<Hint>();

    /// Every note and explanation as it comes up: the guide marks the places they name.
    public static event System.Action<string> Shown;

    /// Something happened: shown for a few seconds.
    public static void Say(string text) { Shown?.Invoke(text); Self.note = text; Self.noteAge = 0; Self.enabled = true; }

    /// Explains something now, on its own line, for as long as it takes to read: a few seconds and a little more for every word.
    public static void Explain(string text) { Shown?.Invoke(text); Self.lesson = text; Self.lessonAge = 0; Self.lessonLife = Mathf.Clamp(2.5f + text.Length / 14f, Stays, 9); Self.enabled = true; }

    bool Reading => lessonAge < lessonLife;

    /// An explanation on screen that begins with `start` no longer applies: it fades out now. Gone before it could be read, the one told under `key` is kept for the next time.
    public static void Drop(string start, string key = null)
    {
        if (!self || !self.Reading || !self.lesson.StartsWith(start)) return;
        if (key != null && self.lessonAge < Early) told.Remove(key);
        self.lessonAge = Mathf.Max(self.lessonAge, self.lessonLife - 0.5f);
    }

    /// What a key would do right now: call every frame it applies.
    public static void Offer(string text) { Self.offer = text; Self.offerAge = 0; Self.enabled = true; }

    /// True the first time in the life of a save, for words that explain something.
    public static bool First(string key)
    {
        if (told.Contains(key)) return false;
        told.Add(key);
        return true;
    }

    /// Every time the moment of a first-time explanation comes, also when it was given long ago: the notebook writes down what was seen.
    public static event System.Action<string> Met;
    public static bool Told(string key) => told.Contains(key);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Met = Shown = null;

    /// Explains something once in the life of a save, as soon as no other words are on screen. When that takes too long the moment is gone, and it is kept for the next time.
    public static void Once(string key, string text) { Met?.Invoke(key); if (First(key)) { waiting.Enqueue((key, text, free)); Self.enabled = true; } }

    /// What an explanation would teach has been done already: it is not given any more, nor shown late from the queue.
    public static void Done(string key)
    {
        First(key);
        int n = waiting.Count;
        for (int i = 0; i < n; i++) { var w = waiting.Dequeue(); if (w.key != key) waiting.Enqueue(w); }
    }

    public static void Register() => Save.Part("hints", () => told, list => { told = list ?? new(); waiting.Clear(); });

    void Awake() => useGUILayout = false; // nothing here is laid out: half the calls and none of their garbage

    void Update()
    {
        if (Time.timeScale == 0) return;
        noteAge += Time.unscaledDeltaTime;
        offerAge += Time.unscaledDeltaTime;
        lessonAge += Time.unscaledDeltaTime;
        bool busy = Time.unscaledTime < busyUntil;
        if (!busy) free += Time.unscaledDeltaTime;
        while (waiting.TryPeek(out var old) && free - old.since > Waits) { waiting.Dequeue(); told.Remove(old.key); }
        bool offers = offerAge < 0.3f;
        // An offer takes the line over once the news has been read; the rest of the news is not repeated.
        if (offers && noteAge is > Early and < Stays - 1) noteAge = Stays - 1;
        shown = Mathf.MoveTowards(shown, offers && noteAge > Stays - 0.5f ? 1 : 0, Time.unscaledDeltaTime * 4);
        // Explanations have a line of their own: one waits only for the one before it and a moment after news, not for a key's words,
        // which may stand there as long as the angler does (beside the rod laid in its rest).
        // Waiting ones answer nothing just done: they keep apart from the news and from the explanation before, and wait while the hands are full.
        if (noteAge > Apart && lessonAge > lessonLife + Apart && !busy && waiting.TryDequeue(out var next)) Explain(next.text);
        if (noteAge > Stays && !offers && !Reading && shown == 0 && waiting.Count == 0) enabled = false;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.timeScale == 0) return;
        style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = Resources.Load<Font>("GowunBatang") };
        style.fontSize = Screen.height / 38;
        float news = Reading ? 0.77f : 0.84f; // above the explanation while one is read
        Line(Controls.Words(lesson), Mathf.Clamp01((lessonLife - lessonAge) * 2) * Mathf.Clamp01(lessonAge * 4), 0.84f);
        Line(Controls.Words(offer), shown, news);
        Line(Controls.Words(note), Mathf.Clamp01((Stays - noteAge) * 2) * (1 - shown), news);
    }

    void Line(string text, float alpha, float height)
    {
        if (alpha <= 0 || string.IsNullOrEmpty(text)) return;
        measured.text = text;
        Ink.Begin(Screen.width, Screen.height);
        Ink.Back(new Vector2(Screen.width / 2f, Screen.height * (height + 0.03f)), Mathf.Min(style.CalcSize(measured).x, Screen.width * 0.98f), style.fontSize * 1.6f, alpha * 0.55f);
        Ink.End();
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
