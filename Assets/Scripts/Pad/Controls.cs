using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;

/// Keyboard and mouse, and the pad beside them: every question is asked in keys and mouse buttons, and the pad control that stands for it (PadMap) answers too.
/// It also knows which of the two was used last, for the words on screen.
public static class Controls
{
    static int frame = -1, lookFrame = -1;
    static bool padLast, sprint;
    static float held;
    static Vector2 look;

    public static Gamepad Pad => Gamepad.current;

    /// The pad was touched after the keyboard and the mouse.
    public static bool PadLast { get { Update(); return padLast; } }

    public static PadFamily Family => Pad is DualShockGamepad ? PadFamily.PlayStation : Pad != null && Pad.GetType().Name.StartsWith("SwitchPro") ? PadFamily.Nintendo : PadFamily.Xbox;

    static void Update()
    {
        if (frame == Time.frameCount) return;
        frame = Time.frameCount;
        var pad = Pad;
        if (pad != null)
        {
            bool moved = pad.leftStick.ReadValue().sqrMagnitude > 0.09f || pad.rightStick.ReadValue().sqrMagnitude > 0.09f;
            if (moved || Any()) padLast = true;
            sprint = PadMap.Sprint(sprint, pad.leftStickButton.wasPressedThisFrame, pad.leftStick.ReadValue());
        }
        else padLast = sprint = false;
        if (Keyboard.current is { anyKey: { wasPressedThisFrame: true } } || Mouse.current is { } m && (m.delta.ReadValue().sqrMagnitude > 4 || m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)) padLast = false;
    }

    /// Any pad button pressed this frame.
    public static bool Any()
    {
        if (Pad is not { } pad) return false;
        foreach (var c in pad.allControls) if (c is ButtonControl b && !b.synthetic && b.wasPressedThisFrame) return true;
        return false;
    }

    static ButtonControl Button(PadInput i) => Pad is not { } p ? null : i switch
    {
        PadInput.None => null,
        PadInput.South => p.buttonSouth, PadInput.East => p.buttonEast, PadInput.West => p.buttonWest, PadInput.North => p.buttonNorth,
        PadInput.LeftShoulder => p.leftShoulder, PadInput.RightShoulder => p.rightShoulder, PadInput.LeftTrigger => p.leftTrigger, PadInput.RightTrigger => p.rightTrigger,
        PadInput.LeftStickPress => p.leftStickButton, PadInput.RightStickPress => p.rightStickButton, PadInput.Start => p.startButton, PadInput.Select => p.selectButton,
        PadInput.DpadUp => p.dpad.up, PadInput.DpadDown => p.dpad.down, PadInput.DpadLeft => p.dpad.left, PadInput.DpadRight => p.dpad.right,
        PadInput.StickUp => p.leftStick.up, PadInput.StickDown => p.leftStick.down, PadInput.StickLeft => p.leftStick.left, PadInput.StickRight => p.leftStick.right,
        _ => null,
    };

    // Four buttons of the pad do two things each: the right stick pressed is J and held is V, Select is N and held is M, right on the cross is P and held is G, down on it is T and held is I; Select while the stick is held is H.
    const float Long = 0.3f;
    static readonly float[] since = new float[4];
    static readonly bool[] tapped = new bool[4], lasts = new bool[4], began = new bool[4];
    static bool both;
    static int longFrame = -1;

    static void Longs()
    {
        if (longFrame == Time.frameCount) return;
        longFrame = Time.frameCount;
        var (stick, select, right, down) = (Button(PadInput.RightStickPress), Button(PadInput.Select), Button(PadInput.DpadRight), Button(PadInput.DpadDown));
        for (int i = 0; i < 4; i++)
        {
            var b = i == 0 ? stick : i == 1 ? select : i == 2 ? right : down;
            if (b == null) { tapped[i] = lasts[i] = began[i] = false; continue; }
            if (b.wasPressedThisFrame) since[i] = Time.unscaledTime;
            bool was = lasts[i];
            lasts[i] = b.isPressed && Time.unscaledTime - since[i] > Long;
            began[i] = lasts[i] && !was;
            tapped[i] = b.wasReleasedThisFrame && !was;
        }
        both = select is { wasPressedThisFrame: true } && stick is { isPressed: true };
        if (both) since[1] = float.MaxValue; // neither N nor M comes of it
        if (select is { wasReleasedThisFrame: true } && since[1] == float.MaxValue) tapped[1] = false;
    }

    static bool PadPressed(Key k)
    {
        Longs();
        return k switch { Key.J => tapped[0], Key.N => tapped[1], Key.M => began[1], Key.V => began[0], Key.H => both, Key.P => tapped[2], Key.G => began[2], Key.T => tapped[3], Key.I => began[3], _ => Button(PadMap.For(k)) is { wasPressedThisFrame: true } };
    }

    static bool PadHeld(Key k) { Longs(); return k == Key.V ? lasts[0] : Button(PadMap.For(k)) is { isPressed: true }; }

    public static bool Held(Key k) => Keyboard.current is { } keys && keys[k].isPressed || PadHeld(k);
    public static bool Pressed(Key k) => Keyboard.current is { } keys && keys[k].wasPressedThisFrame || PadPressed(k);

    public static bool LeftHeld => Mouse.current is { leftButton: { isPressed: true } } || Button(PadMap.LeftButton) is { isPressed: true };
    public static bool RightHeld => Mouse.current is { rightButton: { isPressed: true } } || Button(PadMap.RightButton) is { isPressed: true };
    public static bool LeftPressed => Mouse.current is { leftButton: { wasPressedThisFrame: true } } || Button(PadMap.LeftButton) is { wasPressedThisFrame: true };
    public static bool RightPressed => Mouse.current is { rightButton: { wasPressedThisFrame: true } } || Button(PadMap.RightButton) is { wasPressedThisFrame: true };

    static readonly WheelSteps steps = new();
    static int stepFrame = -1, step;
    /// The wheel in whole steps for choosing one thing after another, the same however many read it in a frame: a mouse notch is a step,
    /// a trackpad swipe one to three (WheelSteps); a shoulder press is one.
    public static int Step
    {
        get
        {
            if (stepFrame == Time.frameCount) return step;
            stepFrame = Time.frameCount;
            step = steps.Step(Mouse.current is { } m ? m.scroll.ReadValue().y : 0, Time.unscaledTime);
            step += (Button(PadMap.WheelUp) is { wasPressedThisFrame: true } ? 1 : 0) - (Button(PadMap.WheelDown) is { wasPressedThisFrame: true } ? 1 : 0);
            return step;
        }
    }

    /// The wheel in notches, up is positive; a shoulder press is one notch. For what turns smoothly (the camera's lens); to choose, Step.
    public static float Wheel => (Mouse.current is { } m ? Mathf.Clamp(m.scroll.ReadValue().y, -1, 1) : 0)
        + (Button(PadMap.WheelUp) is { wasPressedThisFrame: true } ? 1 : 0) - (Button(PadMap.WheelDown) is { wasPressedThisFrame: true } ? 1 : 0);

    /// -1 to 1 from two keys, or from the left stick for W S and A D.
    public static float Axis(Key plus, Key minus)
    {
        float keys = (Keyboard.current is { } k ? (k[plus].isPressed ? 1 : 0) - (k[minus].isPressed ? 1 : 0) : 0);
        if (keys != 0 || Pad is not { } pad) return keys;
        var walk = PadMap.Walk(pad.leftStick.ReadValue());
        return (plus, minus) switch
        {
            (Key.W, Key.S) => walk.y, (Key.S, Key.W) => -walk.y, (Key.D, Key.A) => walk.x, (Key.A, Key.D) => -walk.x,
            (Key.UpArrow, Key.DownArrow) => (pad.rightShoulder.isPressed ? 1 : 0) - (pad.leftShoulder.isPressed ? 1 : 0), // held shoulders keep turning the lens
            _ => 0,
        };
    }

    /// Running: Shift, or a click of the left stick that holds while it is pushed. Never a shoulder: those turn the wheel and move the climber's feet.
    public static bool Running { get { Update(); return Keyboard.current is { leftShiftKey: { isPressed: true } } || sprint; } }

    /// Mouse movement and the right stick since the last frame, in degrees before sensitivity: x to the right, y up. The same answer all through one frame.
    public static Vector2 Look(float mouse, float stick) => penFrame >= Time.frameCount - 1 ? Vector2.zero : Turned(mouse, stick);

    static int penFrame = -9;
    /// The same movement for a pencil on the map. The view stands still while somebody asks for it.
    public static Vector2 Pen(float mouse, float stick) { penFrame = Time.frameCount; return Turned(mouse, stick); }

    static Vector2 Turned(float mouse, float stick)
    {
        if (lookFrame == Time.frameCount) return look;
        lookFrame = Time.frameCount;
        look = Mouse.current is { } m ? m.delta.ReadValue() * (0.08f * mouse) : Vector2.zero;
        if (Pad is { } pad) look += PadMap.Look(pad.rightStick.ReadValue(), Mathf.Min(Time.unscaledDeltaTime, 0.1f), ref held, stick);
        return look;
    }

    /// The words with the pad's names, when the pad was used last.
    public static string Words(string text)
    {
        if (!PadLast || string.IsNullOrEmpty(text)) return text;
        var f = Family;
        if (f != said || worded.Count > 300) { worded.Clear(); said = f; }
        if (!worded.TryGetValue(text, out var shown)) worded[text] = shown = PadMap.Words(text, f);
        return shown;
    }

    /// The same with the keys marked, to be drawn as keys by Ink.Line.
    public static string Signs(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        int f = PadLast ? (int)Family : -1;
        if (f != signed || signs.Count > 300) { signs.Clear(); signed = f; }
        if (!signs.TryGetValue(text, out var shown)) signs[text] = shown = PadMap.Signs(text, f < 0 ? null : (PadFamily)f);
        return shown;
    }

    static readonly System.Collections.Generic.Dictionary<string, string> worded = new(), signs = new(); // asked every frame by the hints
    static int signed = -1;
    static PadFamily said;
}
