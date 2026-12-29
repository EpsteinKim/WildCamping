using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// The one save slot. Each feature hands over and takes back its own part, so this file knows none of them:
///   void Start() => Save.Part("places", () => found.ToList(), list => found = new(list));
/// The value handed over must be something JsonUtility can write: a number, text, a list, or a [Serializable] type.
/// What a feature hands over when it registers first is also what it gets back when a new journey begins.
public static class Save
{
    public const int Version = 1;
    /// The land that places in a part belong to: 0 the first one, 1 the one since 2026-12-23, 2 the smallest. It is kept with each part, for a part nobody asks for is written back as it was read.
    public static int Land = 1; // Land.cs sets it
    /// The land of the part that is being taken up just now.
    public static int From { get; private set; }

    /// In-game hours since the first midnight, for noting when something happened. The day clock replaces this.
    public static Func<double> Clock = () => 17.7;

    /// Where the save, its copies, the settings and the photos live. Tests point it elsewhere.
    public static string Folder
    {
        // A test run (-bench, -tacklecheck, ...) never touches the player's own save and settings, even before its script points the folder elsewhere.
        get => folder ??= Environment.GetCommandLineArgs().Any(a => a == "-bench" || a.StartsWith("-") && a.EndsWith("check")) ? Path.Combine(Application.temporaryCachePath, "test-save") : Application.persistentDataPath;
        set => folder = value;
    }

    /// True from the moment a journey was begun or continued. Before that nothing is written, so leaving the title keeps the old save.
    public static bool Open { get; private set; }
    public static bool Exists => Own || File.Exists(Old) || File.Exists(Old + ".bak");
    static bool Own => File.Exists(Slot) || File.Exists(Slot + ".bak");

    /// Something of the journey taken up could not be read: an older copy, or a part of it begun anew, stands in its place.
    public static bool Harmed { get; private set; }

    static string folder;
    /// The file of this land's journey, without its ending. A land with a file of its own reads the journey of `Before` once, while it has none, and never writes there.
    public static string Name = Before;
    const string Before = "save";
    static string Slot => Path.Combine(Folder, Name + ".json");
    static string Old => Path.Combine(Folder, Before + ".json");

    [Serializable] class Box<T> { public T value; }
    [Serializable] class Entry { public string name, data; public int land; }
    [Serializable] class Book { public int version; public List<Entry> parts = new(); }

    static readonly Dictionary<string, (Func<Func<string>> give, Action<string, bool> take)> owners = new();
    static readonly Dictionary<string, string> fresh = new();
    static Dictionary<string, (string data, int land)> kept = new();
    static DateTime known; // when the file was last written, as far as this copy of the game knows
    static Task writing = Task.CompletedTask; // WriteAside's; whoever touches the file next waits for it

    /// copy: what is handed over is changed by nobody afterwards, so WriteAside may leave its JSON to the other thread. For a list that grows with the journey.
    /// `moved`: what becomes of the places in it when it was written on another land.
    public static void Part<T>(string name, Func<T> give, Action<T> take, Func<T, T> moved = null, bool copy = false)
    {
        owners[name] = (() =>
        {
            var box = new Box<T> { value = give() };
            if (copy) return () => JsonUtility.ToJson(box);
            string data = JsonUtility.ToJson(box);
            return () => data;
        }, (data, first) =>
        {
            var value = JsonUtility.FromJson<Box<T>>(data).value;
            take(first && moved != null ? moved(value) : value);
        });
        if (!fresh.ContainsKey(name)) fresh[name] = owners[name].give()();
        if (Open) Hand(name);
    }

    /// Takes up the saved journey. False when there is none that can be read; nothing has changed then.
    public static bool Continue()
    {
        Task.WaitAny(writing);
        Harmed = false;
        string from = Own ? Slot : Old;
        var book = Read(from) ?? Read(from + ".bak");
        if (book == null) return false;
        known = File.GetLastWriteTimeUtc(Slot);
        kept = new();
        foreach (var part in book.parts) if (!string.IsNullOrEmpty(part.name)) kept[part.name] = (part.data, part.land);
        Open = true;
        foreach (var name in owners.Keys.ToArray()) Hand(name);
        return true;
    }

    /// Begins anew. The old save is put aside (save-previous.json), not deleted.
    public static void Restart()
    {
        Task.WaitAny(writing);
        // The one before, when the last cannot be read: that is the journey worth keeping.
        string old = File.Exists(Slot) && (Read(Slot) != null || !File.Exists(Slot + ".bak")) ? Slot : Slot + ".bak", previous = Path.Combine(Folder, Name + "-previous.json");
        try
        {
            if (File.Exists(old))
            {
                File.Delete(previous);
                File.Move(old, previous); // a copy would need room on a full disk
                File.Delete(Slot);
                File.Delete(Slot + ".bak");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogException(e); } // the journey begins all the same
        known = default;
        Harmed = false;
        kept = new();
        Open = true;
        foreach (var name in owners.Keys.ToArray()) Hand(name);
    }

    /// Before the scene is loaded again: nothing is written until the next journey is open.
    public static void Close() => Open = false;

    public static bool Write()
    {
        if (!Open) return false;
        Task.WaitAny(writing); // it never throws, and an older state must not land on top of this one
        var parts = Gather();
        // That journey is put aside, or two writes from here would wipe it out.
        if (Foreign(Slot)) SetAside(Slot, "other");
        return Put(Slot, parts);
    }

    /// The same without holding up the frame: only the gathering is done here, the disk is another thread's. A journey written by another copy of the game is left alone.
    public static void WriteAside()
    {
        if (!Open || !writing.IsCompleted) return;
        var (path, parts) = (Slot, Gather());
        writing = Task.Run(() => { if (!Foreign(path)) Put(path, parts); });
    }

    /// Written by another copy of the game, played while this one stood open.
    static bool Foreign(string path) => File.Exists(path) && File.GetLastWriteTimeUtc(path) != known;

    static List<(string name, Func<string> data)> Gather()
    {
        var parts = new List<(string, Func<string>)>();
        foreach (var (name, owner) in owners)
            try { parts.Add((name, owner.give())); }
            catch (Exception e) { Debug.LogException(e); } // its last known state stays in the file
        return parts;
    }

    static bool Put(string path, List<(string name, Func<string> data)> parts)
    {
        foreach (var (name, data) in parts) kept[name] = (data(), Land);
        // Parts nobody asked for yet are written back as they were read.
        var book = new Book { version = Version, parts = kept.Select(p => new Entry { name = p.Key, data = p.Value.data, land = p.Value.land }).ToList() };
        bool written = WriteSafely(path, JsonUtility.ToJson(book, true));
        if (written) known = File.GetLastWriteTimeUtc(path);
        return written;
    }

    /// The old file stays whole until the new one is completely on disk, and then remains as .bak.
    public static bool WriteSafely(string path, string text)
    {
        string fresh = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var file = new FileStream(fresh, FileMode.Create))
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(text);
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (File.Exists(path)) File.Replace(fresh, path, path + ".bak");
            else File.Move(fresh, path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogException(e);
            return false;
        }
    }

    static void Hand(string name)
    {
        Task.WaitAny(writing); // it fills kept
        if (kept.TryGetValue(name, out var part))
            try { From = part.land; owners[name].take(part.data, part.land != Land); return; }
            catch (Exception e) { Debug.LogException(e); SetAside(Slot); }
        owners[name].take(fresh[name], false);
    }

    static Book Read(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var book = JsonUtility.FromJson<Book>(File.ReadAllText(path));
            if (book?.version is > 0 and <= Version) return book; // one of a newer game is not understood here: written back, it would be lost to that game too
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { Debug.LogWarning($"{path}: {e.Message}"); }
        SetAside(path);
        return null;
    }

    /// A file that could not be understood is kept, so that it can still be rescued after the next write.
    static void SetAside(string path, string why = "damaged")
    {
        Harmed |= why == "damaged";
        try { if (File.Exists(path)) File.Copy(path, Path.Combine(Folder, $"{Name}-{why}-{File.GetLastWriteTimeUtc(path):yyyyMMdd-HHmmss}.json"), true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogException(e); }
    }
}
