using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// `-padcheck <folder>`: plays with a made-up pad only (InputSystem.AddDevice), writes pictures and report.txt there, then quits. Nothing touches the player's own save.
/// Tools/check_pad.sh runs it. The pad is a plain Gamepad, so the words are the Xbox ones.
public static class PadPlay
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-padcheck");
        if (at < 0) return;
        Save.Folder = Path.Combine(args[at + 1], "save");
        var runner = new GameObject("Pad check").AddComponent<Runner>();
        UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
        runner.folder = args[at + 1];
    }

    class Runner : MonoBehaviour
    {
        public string folder;
        readonly StringWriter report = new();
        Gamepad pad;
        GamepadState state;
        GameObject player;

        static WaitForSecondsRealtime Wait(float s) => new(s);
        void Log(string text) { report.WriteLine(text); File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString()); }
        void Expect(bool good, string what) => Log((good ? "ok    " : "WRONG ") + what);

        void Update()
        {
            if (Time.realtimeSinceStartup < 150) return;
            Log("WRONG not finished after two and a half minutes");
            Application.Quit();
            enabled = false;
        }

        void Send() => InputSystem.QueueStateEvent(pad, state);
        IEnumerator Press(GamepadButton b) { state = state.WithButton(b); Send(); yield return Wait(0.1f); state = state.WithButton(b, false); Send(); yield return Wait(0.25f); }
        IEnumerator Stick(bool left, Vector2 to, float seconds)
        {
            if (left) state.leftStick = to; else state.rightStick = to;
            Send(); yield return Wait(seconds);
            if (left) state.leftStick = default; else state.rightStick = default;
            Send(); yield return Wait(0.2f);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(88));
            Destroy(image);
        }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type is not (LogType.Exception or LogType.Error)) return;
                Log("WRONG " + text + " " + string.Join(" / ", stack.Split('\n').Take(6)));
                if (type == LogType.Exception) Application.Quit();
            };
            pad = InputSystem.AddDevice<Gamepad>();
            player = GameObject.Find("Player");
            Send();
            yield return Wait(8);
            yield return Shot("title");
            yield return Press(GamepadButton.South); // 이어하기 is off without a save: the choice is on 새로 시작

            yield return Wait(9);
            Expect(Cursor.lockState == CursorLockMode.Locked, "the journey began with the pad");

            var from = player.transform.position;
            yield return Stick(true, Vector2.up, 2);
            float walked = Vector3.Distance(from, player.transform.position);
            Expect(walked > 2, $"left stick walks: {walked:0.0} m in 2 s");
            Expect(Controls.PadLast && Controls.Words("E  바위 잡기") == "A  바위 잡기", "the words name the pad");

            float yaw = player.transform.eulerAngles.y;
            int frames = Time.frameCount;
            yield return Stick(false, Vector2.right, 0.5f);
            float turned = Mathf.DeltaAngle(yaw, player.transform.eulerAngles.y);
            Expect(turned > 60, $"right stick turns: {turned:0} degrees in half a second, {Time.frameCount - frames} frames");

            from = player.transform.position;
            state.leftStick = Vector2.up; Send(); yield return Wait(0.3f);
            yield return Press(GamepadButton.LeftStick);
            float start = Time.time;
            from = player.transform.position;
            yield return Wait(1.5f);
            float speed = Vector3.Distance(from, player.transform.position) / (Time.time - start);
            state.leftStick = default; Send(); yield return Wait(0.3f);
            Expect(speed > 4, $"a click of the left stick runs: {speed:0.0} m/s");

            Rumble.Kick(Kick.Strike);
            yield return null; yield return null;
            if (Application.isFocused) Expect(Rumble.Sent.x > 0.3f, $"a kick reaches the motors: {Rumble.Sent}");
            else Log("skip  the motors are still without focus, as they should be");
            Rumble.Hold(new Vector2(0.5f, 0.5f));
            yield return Press(GamepadButton.Start);
            Expect(Time.timeScale == 0, "the menu button pauses");
            Expect(Rumble.Sent == Vector2.zero, "and the motors stop");
            yield return Shot("pause");
            for (int i = 0; i < 2; i++) yield return Press(GamepadButton.DpadDown);
            yield return Press(GamepadButton.South);
            yield return Wait(0.5f);
            yield return Shot("settings");
            yield return Press(GamepadButton.DpadDown); // from the mouse's sensitivity
            yield return Press(GamepadButton.DpadLeft); // the stick's sensitivity, one step down
            float sensitivity = Settings.Now.padSensitivity;
            Expect(sensitivity < 1, $"the pad turns a slider: pad sensitivity {sensitivity:0.00}");
            for (int i = 0; i < 12; i++) yield return Press(GamepadButton.DpadDown);
            yield return Press(GamepadButton.South); // 조작 안내
            yield return Wait(0.5f);
            yield return Shot("keys");
            yield return Press(GamepadButton.East);
            yield return Press(GamepadButton.East);
            yield return Press(GamepadButton.East);
            yield return Wait(0.5f);
            Expect(Time.timeScale == 1, "B goes back out of every page");

            // At the water: the right trigger casts the float as the left mouse button does.
            var here = player.transform.position;
            var near = Enumerable.Range(0, 72 * 100).Select(i => here + Quaternion.Euler(0, i % 72 * 5, 0) * Vector3.forward * (2 + i / 72 * 2))
                .FirstOrDefault(p => Landscape.ShoreDistance(p.x, p.z) is > 0.5f and < 2.5f && InputPlay.Open(p));
            var water = Enumerable.Range(0, 36).Select(i => near + Quaternion.Euler(0, i * 10, 0) * Vector3.forward * 6).OrderBy(p => Landscape.ShoreDistance(p.x, p.z)).First();
            var ground = GameObject.Find("Ground").GetComponent<Terrain>();
            near.y = ground.SampleHeight(near) + ground.transform.position.y + 0.05f;
            var walker = player.GetComponent<Walker>();
            walker.enabled = player.GetComponent<CharacterController>().enabled = false;
            player.transform.SetPositionAndRotation(near, Quaternion.LookRotation(new Vector3(water.x - near.x, 0, water.z - near.z)));
            yield return Wait(0.2f);
            walker.enabled = player.GetComponent<CharacterController>().enabled = true;
            walker.Pitch = 10;
            yield return Wait(1);
            state.rightTrigger = 1; Send(); yield return Wait(0.8f);
            state.rightTrigger = 0; Send(); yield return Wait(2.5f);
            var angler = player.GetComponent<Angler>();
            Expect(angler.Sim != null && angler.Sim.LineLength > 3, $"the right trigger casts: line {angler.Sim?.LineLength:0.0} m");
            yield return Shot("cast");
            float cast = angler.Sim.LineLength;
            state.leftTrigger = 1; Send(); yield return Wait(3);
            state.leftTrigger = 0; Send(); yield return Wait(0.3f);
            Expect(cast - angler.Sim.LineLength > 2 * Angler.Winding, $"the left trigger reels: line {cast:0.0} to {angler.Sim.LineLength:0.0} m");
            Log("done");
            Application.Quit();
        }
    }
}
