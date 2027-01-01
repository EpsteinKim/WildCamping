using System.Collections.Generic;
using UnityEngine;

/// Short words on screen for every feature, never two at once: news goes first for a moment, then what a key would do. A first-time explanation is kept long enough to be read;
/// what comes meanwhile covers it and does not wipe it. Draws only while there is something to read, because an idle OnGUI still costs each frame.
public class Hint : MonoBehaviour
{
    static Hint self;
    string note = "", offer = "", lesson = "", offered = "", waited; // waited: the key of the explanation on screen, when it came from the queue
    float noteAge = 99, offerAge = 99, offerFor, lessonAge = 99, lessonLife, covered, news, key, taught; // the last three: how much is seen of each

    const float Stays = 6, Early = 2.5f, Waits = 15, Apart = 5, Known = 6; // seconds: a note's life, how long it goes before an offer, how long an explanation is still worth giving, how far apart two come that answer nothing the player did, how long an offer goes before an explanation
    static float now, busyUntil, free; // free: a clock that stands still while the hands are full or another explanation is read, so that neither uses up the wait
    /// The hands are full (a bite, a fight, a fish being lifted): call every frame it holds. Explanations that wait (Once) wait for it to end, and one of them on screen goes: it speaks of something else.
    public static void Hold()
    {
        if (now >= busyUntil && self && self.waited != null) Over();
        busyUntil = now + 0.25f;
    }

    /// What is being explained belongs to a moment that has passed: it fades out now. From the queue and gone before it could be read, it is kept for the next time.
    public static void Over()
    {
        if (!self || !self.Reading) return;
        if (self.waited != null && self.lessonAge < Early) told.Remove(self.waited);
        self.lessonAge = self.lessonLife;
    }

    /// A throw begins: news and explanations of what was before it go, or the word to press stood under the word to let go.
    public static void Past() { Over(); if (self) self.noteAge = Mathf.Max(self.noteAge, Stays); }

    static readonly Queue<(string key, string text, float since)> waiting = new();
    static List<string> told = new(); // the first-time words this journey has had, by key

    static Hint Self => self ? self : self = new GameObject("Hint").AddComponent<Hint>();

    /// Every note and explanation as it comes up: the guide marks the places they name.
    public static event System.Action<string> Shown;

    /// Something happened: shown for a few seconds.
    public static void Say(string text) { Shown?.Invoke(text); Self.note = text; (Self.noteAge, Self.low) = (0, false); Self.enabled = true; }
    /// At the foot of the screen: what is held up before the eye stays free.
    public static void Under(string text) { Say(text); Self.low = true; }
    bool low;

    /// The news just given comes up only after so many seconds, and nothing else stands there till then: something passes behind the line that is to be seen.
    public static void Later(float seconds) { if (self) self.noteAge = -seconds; }

    /// Explains something now, for as long as it takes to read: a few seconds and a little more for every word. One from the queue that it covers before it could be read is kept for the next time.
    public static void Explain(string text) { quiet = 0; if (Self.waited != null && Self.Reading && Self.lessonAge < Early) told.Remove(Self.waited); Shown?.Invoke(text); Self.lesson = text; Self.waited = null; Self.lessonAge = 0; Self.lessonLife = Mathf.Clamp(2.5f + text.Length / 14f, Stays, 9); Self.enabled = true; }

    bool Reading => lessonAge < lessonLife;
    /// Nothing stands there and the hands are free: what the moment asks for can be explained before those that wait.
    public static bool Clear => !self || !self.enabled || self.news + self.key + self.taught == 0 && !self.Reading && now >= busyUntil;
    /// An explanation is on screen, or covered for a moment: news that can wait should.
    public static bool Teaching => self && self.Reading;
    /// An explanation has just come up.
    public static bool Explaining => self && self.Reading && self.lessonAge < 0.5f;

    /// An explanation on screen that begins with `start` no longer applies: it fades out now. Gone before it could be read, the one told under `key` is kept for the next time.
    public static void Drop(string start, string key = null)
    {
        if (!self || !self.Reading || !self.lesson.StartsWith(start)) return;
        if (key != null && self.lessonAge < Early) told.Remove(key);
        self.lessonAge = self.lessonLife;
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
    static void Forget() { Met = Shown = null; Page = false; }

    /// A sheet that is read is open and says itself what the keys do: no line lies over it, and the time of those waiting stands still.
    public static bool Page;

    /// Explains something once in the life of a save, as soon as no other words are on screen. When that takes too long the moment is gone, and it is kept for the next time.
    /// One that can as well be learned later (Pace) is left for its next moment when something else has just been explained.
    public static void Once(string key, string text) { Met?.Invoke(key); if (Pace.May(key, quiet, waiting.Count > 0) && First(key)) { waiting.Enqueue((key, text, free)); Self.enabled = true; } }

    /// What water, sky and animals show by themselves. The notebook writes it down, but nothing is said of it before the first fish: words on the rings of the rise came before the ones on how to cast, which then were never given.
    public static void Lore(string key, string text) { if (Told("notebook") && Rested) Once(key, text); else Met?.Invoke(key); }

    /// The same for what holds every frame: once told it costs nothing, where Once tells the notebook each time.
    public static void While(string key, string text) { if (!Told(key) && Pace.May(key, quiet, waiting.Count > 0)) Once(key, text); }

    static float quiet = Pace.Pause; // seconds of play since something was explained
    public static void Pass(float dt) => quiet += dt;
    /// Time for something new.
    public static bool Rested => quiet >= Pace.Pause && waiting.Count == 0;

    /// What an explanation would teach has been done already: it is not given any more, nor shown late from the queue, and goes from the screen.
    public static void Done(string key)
    {
        if (self && self.waited == key) { Over(); self.waited = null; }
        First(key);
        Unqueue(key);
    }

    /// Word of something just done that still waits its turn is stale by now: it goes unsaid, and counts as not told.
    public static void Stale(string key) { if (Unqueue(key)) told.Remove(key); }

    static bool Unqueue(string key)
    {
        int n = waiting.Count;
        for (int i = 0; i < n; i++) { var w = waiting.Dequeue(); if (w.key != key) waiting.Enqueue(w); }
        return waiting.Count < n;
    }

    /// What the evening left waiting, or the hours slept through, is not told in the morning: it is kept for the next time. After waking "내일 새벽엔" stood over the dawn itself.
    public static void Forgo() { Over(); while (waiting.TryDequeue(out var old)) told.Remove(old.key); }

    public static void Register() => Save.Part("hints", () => told, list => { told = list ?? new(); waiting.Clear(); });

    void Awake() => useGUILayout = false; // nothing here is laid out: half the calls and none of their garbage

    void Update() { if (Time.timeScale != 0) Tick(Time.unscaledDeltaTime); }

    /// One line at a time: news for a moment, then what a key does, once it has come up or changed; then the explanation, whose time stands still while it is covered.
    bool Offers => offerAge < 0.3f;
    bool News => noteAge < (Offers || Reading ? Brief : Stays);
    /// How long a piece of news keeps the others waiting: until it is read, but while the hands are full what they should do comes sooner.
    float Brief => now < busyUntil ? Early : Mathf.Clamp(1.5f + note.Length / 14f, Early, Stays);
    bool Key => Offers && (offerFor < Known || !Reading);
    bool Lesson => Reading && !News && !Key;

    /// Also called by the checks, which have no frames.
    public void Tick(float dt)
    {
        if (Page) return;
        now += dt;
        bool busy = now < busyUntil;
        noteAge += dt;
        offerAge += dt;
        offerFor = !Offers || offer != offered ? 0 : offerFor + dt;
        offered = offer;
        // The first moment always counts: words covered from the start would seem to begin again and again.
        if (Lesson || lessonAge < 0.1f || !Reading) (lessonAge, covered) = (lessonAge + dt, 0);
        // Read when it was covered, it does not come back for its last second.
        else if ((covered += dt) > Waits || lessonAge > Early && lessonLife - lessonAge < Early + 0.5f) lessonAge = lessonLife;
        if (!busy && !Reading) free += dt;
        while (waiting.TryPeek(out var old) && free - old.since > Waits) { waiting.Dequeue(); told.Remove(old.key); }
        // Read already, it is not repeated when the offer or the explanation goes.
        if ((Offers || Reading) && noteAge > Brief && noteAge < Stays) noteAge = Stays;
        Ease(ref news, News && noteAge >= 0 && noteAge < Stays - 0.5f);
        Ease(ref key, Key && !News); // also one that stood there already: by the fire "E" hid what the work had come to
        Ease(ref taught, Lesson && lessonAge < lessonLife - 0.5f);
        void Ease(ref float shown, bool on) => shown = Mathf.MoveTowards(shown, on && Mathf.Max(news, key, taught) is var most && (most == 0 || most == shown) ? 1 : 0, dt * 5);
        // Waiting ones answer nothing just done: they keep apart from the news and from the explanation before, and wait while the hands are full.
        if (noteAge > Apart && lessonAge > lessonLife + Apart && !busy && waiting.TryDequeue(out var next)) { Explain(next.text); waited = next.key; }
        if (noteAge > Stays && !Offers && !Reading && news + key + taught == 0 && waiting.Count == 0) enabled = false;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.timeScale == 0) return;
        Ink.Begin(Screen.width, Screen.height);
        Draw(Screen.width, Screen.height);
        Ink.End();
    }

    /// The middle of the line, as a share of the height. With a page before the eye it stands under it: it lay over the last rows.
    public static float Line => Journal.Reading ? Foot : 0.87f;
    const float Foot = 0.965f;

    /// Between Ink.Begin and Ink.End.
    public void Draw(float wide, float high)
    {
        if (Page) return;
        Say_(note, news, Broad, low);
        Say_(offer, key, 0.94f);
        Say_(lesson, taught, Broad);
        void Say_(string text, float alpha, float most, bool foot = false)
        {
            if (alpha <= 0 || string.IsNullOrEmpty(text)) return;
            text = Controls.Signs(text);
            float size = high / 38;
            int cut = Ink.LineWide(text, size) > wide * most ? PadMap.Middle(text) : 0;
            foot |= Journal.Reading;
            float last = foot ? 0 : 0.75f; // at the foot there is room above only
            if (cut > 0) { Row(text[..cut], last - 1.5f); Row(text[(cut + 1)..], last); } else Row(text, 0);
            void Row(string words, float down)
            {
                var at = new Vector2(wide / 2, high * (foot ? Foot : Line) + down * size);
                Ink.Back(at, Ink.LineWide(words, size), size * 1.6f, alpha * Ink.Behind);
                Ink.Line(words, at, size, new Color(1, 0.98f, 0.94f, alpha), 0.5f);
            }
        }
    }

    const float Broad = 0.56f; // of the screen: a sentence wider than that is read in two rows
}
