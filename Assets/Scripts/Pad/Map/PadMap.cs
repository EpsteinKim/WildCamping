using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

/// A pad control, named apart from any device so that the mapping can be tested without one.
public enum PadInput
{
    None, South, East, West, North, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger, LeftStickPress, RightStickPress,
    Start, Select, DpadUp, DpadDown, DpadLeft, DpadRight, StickUp, StickDown, StickLeft, StickRight,
}

/// Named by the pad's own labels. Buttons are placed by position, so on a Nintendo pad the bottom button (B) is the one that interacts.
public enum PadFamily { Xbox, PlayStation, Nintendo }

/// Which pad control stands for which key or mouse button, what it is called on each pad, and how the right stick turns the view. No devices here.
public static class PadMap
{
    /// The pad control that does what this key does. LeftShift is the climber's feet only; on the pad walking runs on a click of the left stick (Sprint).
    public static PadInput For(Key key) => key switch
    {
        Key.E or Key.Enter => PadInput.South,
        Key.Space => PadInput.East,
        Key.F => PadInput.West,
        Key.Tab => PadInput.North,
        Key.Escape => PadInput.Start,
        Key.N => PadInput.Select,
        Key.J => PadInput.RightStickPress,
        Key.C => PadInput.DpadUp,
        Key.T => PadInput.DpadDown,
        Key.Q => PadInput.DpadLeft,
        Key.P => PadInput.DpadRight,
        Key.LeftShift => PadInput.LeftShoulder,
        Key.W => PadInput.StickUp,
        Key.S => PadInput.StickDown,
        Key.A => PadInput.StickLeft,
        Key.D => PadInput.StickRight,
        _ => PadInput.None,
    };

    /// The mouse: the left button is the right trigger (cast, strike, take), the right button the left trigger (reel, release, focus). The wheel is the shoulders.
    public const PadInput LeftButton = PadInput.RightTrigger, RightButton = PadInput.LeftTrigger, WheelUp = PadInput.RightShoulder, WheelDown = PadInput.LeftShoulder;

    public static string Name(PadInput i, PadFamily f)
    {
        bool ps = f == PadFamily.PlayStation;
        if (f == PadFamily.Nintendo && i switch
            {
                PadInput.South => "B", PadInput.East => "A", PadInput.West => "Y", PadInput.North => "X",
                PadInput.LeftShoulder => "L", PadInput.RightShoulder => "R", PadInput.LeftTrigger => "ZL", PadInput.RightTrigger => "ZR",
                PadInput.LeftStickPress => "L스틱 누르기", PadInput.RightStickPress => "R스틱 누르기", PadInput.Start => "+ 단추", PadInput.Select => "- 단추",
                _ => null,
            } is { } nintendo) return nintendo;
        return i switch
        {
            PadInput.South => ps ? "×" : "A",
            PadInput.East => ps ? "○" : "B",
            PadInput.West => ps ? "□" : "X",
            PadInput.North => ps ? "△" : "Y",
            PadInput.LeftShoulder => ps ? "L1" : "LB",
            PadInput.RightShoulder => ps ? "R1" : "RB",
            PadInput.LeftTrigger => ps ? "L2" : "LT",
            PadInput.RightTrigger => ps ? "R2" : "RT",
            PadInput.LeftStickPress => ps ? "L3" : "LS",
            PadInput.RightStickPress => ps ? "R3" : "RS",
            PadInput.Start => ps ? "OPTIONS" : "메뉴 단추",
            PadInput.Select => ps ? "CREATE" : "보기 단추",
            PadInput.DpadUp => "십자↑",
            PadInput.DpadDown => "십자↓",
            PadInput.DpadLeft => "십자←",
            PadInput.DpadRight => "십자→",
            PadInput.StickUp => "스틱↑",
            PadInput.StickDown => "스틱↓",
            PadInput.StickLeft => "스틱←",
            PadInput.StickRight => "스틱→",
            _ => "",
        };
    }

    // Longest first: the first that matches at a place wins. Single keys only stand alone, so that "°C" or a word in Latin letters is left as it is.
    // A particle stuck to the words is chosen again for the name that takes their place (Particle).
    static readonly (string from, string to)[] Rules =
    {
        ("W A S D", "왼쪽 스틱"), ("마우스", "오른쪽 스틱"),
        ("W S", "스틱↑↓"), ("A D", "스틱←→"),
        ("Shift 와 버튼", "{LeftShoulder} 와 트리거"), ("Shift", "{LeftStickPress}"),
        ("왼쪽 / 오른쪽 버튼", "{RightTrigger} / {LeftTrigger}"), ("왼쪽, 오른쪽 버튼", "{RightTrigger}, {LeftTrigger}"),
        ("왼쪽 버튼", "{RightTrigger}"), ("오른쪽 버튼", "{LeftTrigger}"),
        ("왼쪽 찍기", "{RightTrigger} 찍기"), ("오른쪽 초점", "{LeftTrigger} 초점"),
        ("휠을 굴려", "{LeftShoulder}, {RightShoulder} 단추로"), ("휠", "{LeftShoulder} {RightShoulder}"),
        ("Space", "{East}"), ("Enter", "{South}"), ("Esc", "{Start}"), ("Tab", "{North}"),
        ("E", "{South}"), ("F", "{West}"), ("Q", "{DpadLeft}"), ("C", "{DpadUp}"), ("T", "{DpadDown}"), ("P", "{DpadRight}"), ("N", "{Select}"), ("J", "{RightStickPress}"),
        ("H", "{RightStickPress} 꾹 + {Select}"), ("V 누르고 있기", "{RightStickPress} 꾹"), ("V", "{RightStickPress} 꾹"), ("M", "{Select} 꾹"), ("G", "{DpadRight} 꾹"), ("I", "{DpadDown} 꾹"),
        ("W", "{StickUp}"), ("S", "{StickDown}"),
    };

    static readonly Regex Pattern = new("(?:" + string.Join("|", System.Array.ConvertAll(Rules, r => r.from.Length == 1 || r.from is "Space" or "Enter" or "Esc" or "Tab" or "Shift"
        ? $"(?<![A-Za-z0-9°]){Regex.Escape(r.from)}(?![A-Za-z0-9])" : Regex.Escape(r.from))) + ")(?:(?<p>으로|로|을|를|이|가|은|는)(?![가-힣]))?"); // a particle ends a word: 이나, 로프 are left alone
    static readonly Dictionary<string, string> Lookup = new();
    static readonly Regex Slot = new(@"\{(\w+)\}");

    static PadMap() { foreach (var (from, to) in Rules) Lookup[from] = to; }

    /// Words that name keys and mouse buttons, with the pad's names in their place.
    public static string Words(string text, PadFamily f) => string.IsNullOrEmpty(text) ? text : Pattern.Replace(text, m =>
    {
        var p = m.Groups["p"];
        string name = Slot.Replace(Lookup[p.Success ? m.Value[..^p.Length] : m.Value], s => Name(System.Enum.Parse<PadInput>(s.Groups[1].Value), f));
        return p.Success ? name + Particle(name, p.Value) : name;
    });

    /// Round the name of a key or a pad's button that is to be drawn as one; and before the words for a part of the mouse, with L, R, W (wheel), B (both buttons) or M after it.
    public const char Cap = '\u0001', Uncap = '\u0002', Mouse = '\u0003';

    /// The same words with those marks in them, for Ink.Line. Without a family the keyboard's and the mouse's.
    public static string Signs(string text, PadFamily? f) => string.IsNullOrEmpty(text) ? text : Colon.Replace(Pattern.Replace(text, m =>
    {
        var p = m.Groups["p"];
        string from = p.Success ? m.Value[..^p.Length] : m.Value, name = "";
        if (f is { } pad)
        {
            string signs = Slot.Replace(Lookup[from], s => Cap + (name = Name(System.Enum.Parse<PadInput>(s.Groups[1].Value), pad)) + Uncap);
            if (name == "") signs = Cap + (name = Lookup[from]) + Uncap; // a whole stick
            return signs + (p.Success ? Particle(name, p.Value) : "");
        }
        if (Latin.IsMatch(from)) return Latin.Replace(from, k => Cap + k.Value + Uncap) + p.Value;
        bool left = from.Contains("왼쪽"), right = from.Contains("오른쪽");
        return $"{Mouse}{(left && right ? 'B' : left ? 'L' : right ? 'R' : from[0] == '휠' ? 'W' : 'M')}{from}{p.Value}";
    }), " ");
    static readonly Regex Latin = new("[A-Za-z]+"), Colon = new("(?<=\u0002|\u0003.[^\u0001-\u0003:]*버튼):"); // a drawn key needs none after it: the room of two spaces parts it from what it does

    /// How a name read aloud ends: 0 on a vowel, 1 on ㄹ, 2 on another consonant. Latin letters and digits as Koreans spell them (R 알, M 엠, 1 일, 3 삼), the PlayStation shapes by their names (× 엑스, ○ 동그라미).
    public static int Ending(string name)
    {
        char c = name.TrimEnd()[^1];
        if (c is >= '가' and <= '힣') { int tail = (c - '가') % 28; return tail == 0 ? 0 : tail == 8 ? 1 : 2; }
        return char.ToUpperInvariant(c) switch
        {
            'L' or 'R' or '1' or '7' or '8' => 1,
            'M' or 'N' or '0' or '3' or '6' or '←' or '→' => 2, // 엠, 엔, 영, 삼, 육, 왼쪽, 오른쪽
            _ => 0,
        };
    }

    /// The particle that goes after `name`, given either of its two forms.
    public static string Particle(string name, string particle)
    {
        int end = Ending(name);
        return particle switch
        {
            "을" or "를" => end == 0 ? "를" : "을",
            "이" or "가" => end == 0 ? "가" : "이",
            "은" or "는" => end == 0 ? "는" : "은",
            _ => end == 2 ? "으로" : "로", // 으로, 로: ㄹ takes 로 as a vowel does
        };
    }

    // The right stick. Degrees per second at full tilt; the view turns faster after the stick has been held over for a while.
    public const float DeadZone = 0.15f, Across = 160, Upward = 110, Boost = 1.8f, BoostAfter = 0.3f, BoostTakes = 0.5f;

    /// Degrees to turn this frame, x to the right and y up. `held` is how long the stick has been all the way over; keep it between frames.
    public static Vector2 Look(Vector2 stick, float dt, ref float held, float sensitivity)
    {
        float m = Mathf.Min(stick.magnitude, 1);
        if (m <= DeadZone) { held = 0; return Vector2.zero; }
        float tilt = (m - DeadZone) / (1 - DeadZone);
        held = tilt > 0.9f ? held + dt : 0;
        float boost = 1 + (Boost - 1) * Mathf.SmoothStep(0, 1, (held - BoostAfter) / BoostTakes);
        var way = stick / m * (tilt * tilt * boost * sensitivity * dt); // squared: fine aim near the middle
        return new Vector2(way.x * Across, way.y * Upward);
    }

    /// The left stick as walking: zero inside the dead zone, then from 0 to 1 again so that a slow walk is possible.
    public static Vector2 Walk(Vector2 stick)
    {
        float m = Mathf.Min(stick.magnitude, 1);
        return m <= DeadZone ? Vector2.zero : stick / m * ((m - DeadZone) / (1 - DeadZone));
    }

    /// Running after a click of the left stick, until the stick comes back to rest.
    public static bool Sprint(bool was, bool clicked, Vector2 stick) => (was || clicked) && stick.magnitude > 0.25f;

    /// Where words too wide for one row are parted: the space nearest to the middle, rather after a sentence, or else a comma, not far from there.
    public static int Middle(string text)
    {
        int best = 0;
        float least = text.Length;
        bool key = false; // never within the name of one
        for (int i = 1; i < text.Length - 1; i++) if ((key = text[i] == Cap || key && text[i] != Uncap) is false && text[i] == ' ' && System.Math.Abs(i - text.Length / 2) - text.Length * (text[i - 1] == '.' ? 0.22f : text[i - 1] == ',' ? 0.1f : 0) is var far && far < least) (best, least) = (i, far);
        return best;
    }
}
