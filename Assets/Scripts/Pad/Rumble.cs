using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// The pad's two motors. Anything may Kick once or Hold for a frame; the strongest wins, times the player's setting.
/// Silent while paused, without focus, and on quitting. It also puts the Feel on the player of every scene.
[DefaultExecutionOrder(200)]
public class Rumble : MonoBehaviour
{
    struct Shot { public Kick kick; public float strength, age; }

    static Rumble self;
    static readonly List<Shot> shots = new();
    static Vector2 steady, sent;
    static Gamepad shaking;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded += (_, _) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (FindAnyObjectByType<Walker>() is { } w && !w.GetComponent<Feel>()) w.gameObject.AddComponent<Feel>();
        if (self) return;
        self = new GameObject("Rumble") { hideFlags = HideFlags.HideInHierarchy }.AddComponent<Rumble>();
        DontDestroyOnLoad(self.gameObject);
    }

    /// What the motors were last told, before any pad-side limits.
    public static Vector2 Sent => sent;

    public static bool On => Gamepad.current != null && Settings.Now.rumble > 0;

    public static void Kick(Kick k, float strength = 1) { if (On && strength > 0) shots.Add(new Shot { kick = k, strength = Mathf.Clamp01(strength) }); }

    /// A feeling that lasts as long as it is held, frame by frame.
    public static void Hold(Vector2 lowHigh) { if (On) steady = Buzz.Mix(steady, lowHigh); }

    void LateUpdate()
    {
        var pad = Gamepad.current;
        if (pad != shaking) { Send(Vector2.zero); shaking = pad; }
        if (pad == null) { shots.Clear(); steady = Vector2.zero; return; }
        var total = steady;
        steady = Vector2.zero;
        float dt = Time.unscaledDeltaTime;
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i];
            var (low, high, seconds, hard) = Buzz.Of(s.kick);
            float f = Buzz.Fade(s.age, seconds, hard) * s.strength;
            total = Buzz.Mix(total, new Vector2(low, high) * f);
            s.age += dt;
            if (s.age >= seconds) shots.RemoveAt(i); else shots[i] = s;
        }
        if (Time.timeScale == 0 || !Application.isFocused) { shots.Clear(); total = Vector2.zero; }
        Send(total * Settings.Now.rumble);
    }

    static void Send(Vector2 to)
    {
        if (shaking == null || (to - sent).sqrMagnitude < 0.0004f && (to != Vector2.zero || sent == Vector2.zero)) return;
        sent = to;
        shaking.SetMotorSpeeds(to.x, to.y);
    }

    void OnApplicationFocus(bool on) { if (!on) Stop(); }
    void OnApplicationQuit() => Stop();
    void OnDisable() => Stop();

    static void Stop()
    {
        shots.Clear();
        sent = Vector2.zero;
        foreach (var p in Gamepad.all) p.ResetHaptics();
    }
}
