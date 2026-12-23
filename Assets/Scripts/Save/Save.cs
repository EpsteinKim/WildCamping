using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// The one save slot. Each feature hands over and takes back its own part, so this file knows none of them:
///   void Start() => Save.Part("places", () => found.ToList(), list => found = new(list));
/// The value handed over must be something JsonUtility can write: a number, text, a list, or a [Serializable] type.
/// What a feature hands over when it registers first is also what it gets back when a new journey begins.
public static class Save
{
    public const int Version = 1;
    /// The land that places in a part belong to: 0 the first one, 1 the small one since 2026-12-23. It is kept with each part, for a part nobody asks for is written back as it was read.
    public const int Land = 1;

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
    public static bool Exists => File.Exists(Slot) || File.Exists(Slot + ".bak");

    static string folder;
    static string Slot => Path.Combine(Folder, "save.json");

    [Serializable] class Box<T> { public T value; }
    [Serializable] class Entry { public string name, data; public int land; }
    [Serializable] class Book { public int version; public List<Entry> parts = new(); }

    static readonly Dictionary<string, (Func<string> give, Action<string, bool> take)> owners = new();
    static readonly Dictionary<string, string> fresh = new();
    static Dictionary<string, (string data, int land)> kept = new();

    /// `moved`: what becomes of the places in it when it was written on the first land.
    public static void Part<T>(string name, Func<T> give, Action<T> take, Func<T, T> moved = null)
    {
        owners[name] = (() => JsonUtility.ToJson(new Box<T> { value = give() }), (data, first) =>
        {
            var value = JsonUtility.FromJson<Box<T>>(data).value;
            take(first && moved != null ? moved(value) : value);
        });
        if (!fresh.ContainsKey(name)) fresh[name] = owners[name].give();
        if (Open) Hand(name);
    }

    /// Takes up the saved journey. False when there is none that can be read; nothing has changed then.
    public static bool Continue()
    {
        var book = Read(Slot) ?? Read(Slot + ".bak");
        if (book == null) return false;
        kept = new();
        foreach (var part in book.parts) if (!string.IsNullOrEmpty(part.name)) kept[part.name] = (part.data, part.land);
        Open = true;
        foreach (var name in owners.Keys.ToArray()) Hand(name);
        return true;
    }

    /// Begins anew. The old save is put aside as save-previous.json, not deleted.
    public static void Restart()
    {
        string old = File.Exists(Slot) ? Slot : Slot + ".bak";
        if (File.Exists(old))
        {
            File.Copy(old, Path.Combine(Folder, "save-previous.json"), true);
            File.Delete(Slot);
            File.Delete(Slot + ".bak");
        }
        kept = new();
        Open = true;
        foreach (var name in owners.Keys.ToArray()) Hand(name);
    }

    /// Before the scene is loaded again: nothing is written until the next journey is open.
    public static void Close() => Open = false;

    public static bool Write()
    {
        if (!Open) return false;
        foreach (var (name, owner) in owners)
            try { kept[name] = (owner.give(), Land); }
            catch (Exception e) { Debug.LogException(e); } // its last known state stays in the file
        // Parts nobody asked for yet are written back as they were read.
        var book = new Book { version = Version, parts = kept.Select(p => new Entry { name = p.Key, data = p.Value.data, land = p.Value.land }).ToList() };
        return WriteSafely(Slot, JsonUtility.ToJson(book, true));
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
        if (kept.TryGetValue(name, out var part))
            try { owners[name].take(part.data, part.land < Land); return; }
            catch (Exception e) { Debug.LogException(e); SetAside(Slot); }
        owners[name].take(fresh[name], false);
    }

    static Book Read(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var book = JsonUtility.FromJson<Book>(File.ReadAllText(path));
            if (book?.version > 0) return book;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { Debug.LogWarning($"{path}: {e.Message}"); }
        SetAside(path);
        return null;
    }

    /// A file that could not be understood is kept, so that it can still be rescued after the next write.
    static void SetAside(string path)
    {
        try { if (File.Exists(path)) File.Copy(path, Path.Combine(Folder, $"save-damaged-{File.GetLastWriteTimeUtc(path):yyyyMMdd-HHmmss}.json"), true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogException(e); }
    }
}
