using System.Collections.Generic;
using UnityEngine;

/// Which of the tied flies was tied after a fish (FlyBook), and how it looks.
public partial class Angler
{
    readonly List<int> notes = new(); // beside Tied: the place in FlyBook, -1 for one of no day; shorter when later ones came from the trader or an older save
    FlyBook.Note NoteOf(int tied) => tied >= 0 && tied < notes.Count ? FlyBook.At(notes[tied]) : null;

    void KeepNotes()
    {
        Save.Part("fly book", () => new List<FlyBook.Note>(FlyBook.All), FlyBook.Restore);
        Save.Part("tied notes", () => notes, list => { notes.Clear(); if (list != null) notes.AddRange(list); });
    }

    /// Tied after a fish: it takes the place of the last one like it that was, which is known by the notebook from now on; or the wheel would go through every evening's.
    public void Keep(Dressing d, FlyBook.Note after)
    {
        if (after == null) { Keep(d); return; }
        for (int i = Tied.Count - 1; i >= 0; i--) if (NoteOf(i)?.key == after.key) Part(i);
        while (notes.Count < Tied.Count) notes.Add(-1);
        notes.Add(FlyBook.All.Count);
        FlyBook.All.Add(after);
        Keep(d);
    }

    /// One goes: those behind it move up, with their notes. The fly on the line stays the one it was; if it is this one, the box's brown takes its place.
    public void Part(int tied)
    {
        int on = Pattern - 3;
        Tied.RemoveAt(tied);
        if (tied < notes.Count) notes.RemoveAt(tied);
        if (on == tied) Tie(0); else if (on > tied) Tie(Pattern - 1);
    }

    public string TiedName(int tied) => NoteOf(tied) is { } n ? FlyBook.Name(n) : Hatches.Name(new Dressing(Tied[tied].x, Tied[tied].y));
    public Color? TiedTint(int tied) => NoteOf(tied) is { } n ? FlyBook.Paint(n) : null;
    /// Of Catch.by.
    string TiedBy(int tied) => tied >= 0 && tied < notes.Count ? FlyBook.By(notes[tied]) : "";
}
