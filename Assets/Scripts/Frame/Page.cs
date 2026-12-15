using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

/// One sheet of words over the world: a heading and lines to choose from, by keyboard or mouse.
/// It reads the devices itself, so it needs no event system and nothing runs while it is closed.
public class Page
{
    public class Line
    {
        public string name;
        public Action choose;          // Enter or click
        public Action<int> turn;       // left and right
        public Func<string> value;     // what is shown beside the name
        public Func<float> level;      // 0 to 1: shown as a line with a dot
        public Action<float> slide;
        public bool off, gap;

        internal VisualElement row, track, dot;
        internal Label shown;
    }

    readonly VisualElement root;
    readonly List<Line> lines;
    readonly Action back;
    int at = -1;
    Line dragged;
    Vector2 pointer;
    float repeat;
    KeyControl held; // pressed while this page was open; a key still down from walking does not count

    public Page(VisualElement root, string heading, List<Line> lines, Action back, string style = "", string note = null, string body = null)
    {
        (this.root, this.lines, this.back) = (root, lines, back);
        root.Clear();
        var sheet = Add(root, "sheet " + style);
        double hour = Save.Clock() % 24;
        Add(sheet, hour is < 5.5 or > 19.5 ? "paper night" : "paper");
        var column = Add(sheet, "column");
        Write(column, "heading", heading);
        if (note != null) Write(column, "note", note);
        if (body != null)
        {
            // Plain text to read; a line that starts with # is a heading in it.
            var text = Add(column, "body");
            foreach (var part in body.Trim().Split('\n')) Write(text, part.StartsWith("# ") ? "part" : part == "" ? "space" : "text", part.TrimStart('#', ' '));
        }
        foreach (var line in lines)
        {
            line.row = Add(column, line.gap ? "line gap" : "line");
            if (line.off) line.row.AddToClassList("off");
            Add(line.row, "stroke");
            Write(line.row, "name", line.name);
            if (line.level != null)
            {
                line.track = Add(line.row, "track");
                Add(line.track, "rule");
                line.dot = Add(line.track, "dot");
            }
            if (line.value != null) line.shown = Write(line.row, "value", "");
            if (line.level != null) line.shown?.AddToClassList("beside");
        }
        if (Mouse.current != null) pointer = Mouse.current.position.ReadValue();
        Pick(lines.FindIndex(l => !l.off));
        Refresh();
    }

    public static VisualElement Add(VisualElement parent, string classes)
    {
        var e = new VisualElement();
        foreach (var c in classes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) e.AddToClassList(c);
        parent.Add(e);
        return e;
    }

    public static Label Write(VisualElement parent, string classes, string text)
    {
        var e = new Label(text);
        e.AddToClassList(classes);
        parent.Add(e);
        return e;
    }

    void Pick(int index)
    {
        if (index < 0 || index == at) return;
        if (at >= 0) lines[at].row.RemoveFromClassList("chosen");
        lines[at = index].row.AddToClassList("chosen");
    }

    void Refresh()
    {
        foreach (var l in lines)
        {
            if (l.shown != null) l.shown.text = l.value();
            if (l.dot != null) l.dot.style.left = Length.Percent(l.level() * 100);
        }
    }

    /// Reads keys and mouse once. Call it every frame the page is open.
    public void Tick()
    {
        var keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.escapeKey.wasPressedThisFrame && back != null) { back(); return; }
            int step = Held(keys.downArrowKey, keys.sKey) - Held(keys.upArrowKey, keys.wKey);
            if (step != 0)
                for (int i = 1; i <= lines.Count; i++)
                {
                    int next = (at + step * i + lines.Count * 2) % lines.Count;
                    if (lines[next].off) continue;
                    Pick(next);
                    break;
                }
            int side = Held(keys.rightArrowKey, keys.dKey) - Held(keys.leftArrowKey, keys.aKey);
            if (side != 0) Turn(lines[at], side);
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) { Choose(lines[at]); return; }
        }
        Point();
    }

    /// 1 on the press, then again and again while it is held down.
    int Held(KeyControl a, KeyControl b)
    {
        if (a.wasPressedThisFrame || b.wasPressedThisFrame) { (held, repeat) = (a.wasPressedThisFrame ? a : b, -0.4f); return 1; }
        if (held != a && held != b || !held.isPressed || (repeat += Time.unscaledDeltaTime) < 0.07f) return 0;
        repeat = 0;
        return 1;
    }

    void Turn(Line line, int side)
    {
        if (line.slide != null) line.slide(Mathf.Clamp01(Mathf.Round(line.level() * 20 + side) / 20));
        else if (line.turn != null) line.turn(side);
        else return;
        Refresh();
    }

    void Choose(Line line)
    {
        if (line.choose != null) line.choose();
        else if (line.slide == null) Turn(line, 1);
    }

    void Point()
    {
        var mouse = Mouse.current;
        if (mouse == null || root.panel == null) return;
        var now = mouse.position.ReadValue();
        var spot = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(now.x, Screen.height - now.y));
        if (!mouse.leftButton.isPressed) dragged = null;
        if (dragged != null)
        {
            var box = dragged.track.worldBound;
            dragged.slide(Mathf.Clamp01((spot.x - box.x) / box.width));
            Refresh();
            return;
        }
        int under = lines.FindIndex(l => !l.off && l.row.worldBound.Contains(spot));
        // A mouse lying still must not take the choice away from the keys.
        if ((now - pointer).sqrMagnitude > 1) { pointer = now; Pick(under); }
        if (under < 0 || !mouse.leftButton.wasPressedThisFrame) return;
        Pick(under);
        var line = lines[under];
        if (line.slide != null) { if (spot.x > line.track.worldBound.x - 12) dragged = line; }
        else Choose(line);
    }
}
