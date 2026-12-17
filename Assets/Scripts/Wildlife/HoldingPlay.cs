using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// `-holdingcheck <folder>`: looks at crucians in the weed from the bank, frightens them, waits for them, and catches one of them, in a built game; writes pictures and a report, then quits.
public static class HoldingPlay
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-holdingcheck");
        if (at < 0) return;
        Save.Folder = Path.Combine(args[at + 1], "save");
        var runner = new GameObject("Holding check").AddComponent<Runner>();
        UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
        runner.folder = args[at + 1];
    }

    class Runner : MonoBehaviour
    {
        public string folder;
        readonly StringWriter report = new();

        void Log(string text) { report.WriteLine($"{Time.time,6:0.0}  {text}"); File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString()); }
        void Expect(bool good, string what) => Log((good ? "ok    " : "WRONG ") + what);
        void Update() { if (Time.realtimeSinceStartup > 170) { Log("WRONG three minutes are over"); Application.Quit(); } }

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
            Application.runInBackground = true;
            Application.logMessageReceived += (text, stack, type) => { if (type is LogType.Exception or LogType.Error) { Log("WRONG " + text + " " + stack.Split('\n')[0]); if (type == LogType.Exception) Application.Quit(); } };
            yield return new WaitForSeconds(6);
            FindAnyObjectByType<Day>().Show(24 + 6.5f);
            var life = FindAnyObjectByType<Wildlife>();
            var holding = life.Get<Holding>();
            var player = GameObject.Find("Player");
            var walker = player.GetComponent<Walker>();
            var body = player.GetComponent<CharacterController>();
            var angler = player.GetComponent<Angler>();
            angler.bot = true;

            // Weed under about a metre of water with a dry place a short cast away.
            Vector3 home = default, bank = default;
            foreach (var s in FindAnyObjectByType<Shallows>().stands)
            {
                if (life.Depth(s.at) is < 0.88f or > 1.4f || (s.at - player.transform.position).magnitude > 450) continue;
                for (int a = 0; a < 36 && home == default; a++)
                {
                    var p = s.at + Quaternion.Euler(0, a * 10, 0) * Vector3.forward * 8;
                    if (life.GroundAt(p) is > 0.05f and < 0.5f && Shallows.At(p).weeds < 0.3f) (home, bank) = (new Vector3(s.at.x, 0, s.at.z), p);
                }
                if (home != default) break;
            }
            Expect(home != default, $"weed at {home}, bank at {bank}");
            bank.y = life.GroundAt(bank) + 0.05f;
            walker.enabled = body.enabled = false;
            var way = home - bank;
            player.transform.SetPositionAndRotation(bank, Quaternion.Euler(0, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0));
            yield return new WaitForSeconds(0.2f);
            walker.enabled = body.enabled = true;
            walker.Pitch = 14;
            yield return new WaitForSeconds(2);
            var who = Species.Of("붕어");
            var g = holding.Put(who, Waters.Lake, home, 0, way);
            for (int i = 0; i < 3; i++) holding.Join(g, 0.5f - 0.1f * i, who.pull * 0.5f);
            for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(1.5f); yield return Shot($"1-nosing-{i}"); }
            Expect(g.fish.All(f => f.Seen), "they bear a still watcher");
            float frame = 0; for (int i = 0; i < 60; i++) { yield return null; frame += Time.unscaledDeltaTime / 60; }
            Log($"frame {frame * 1000:0.0} ms");

            float begun = Time.time;
            while (Time.time - begun < 5 && !g.fish.Exists(f => f.doing == Holding.Doing.Bolt)) { body.Move(way.normalized * (2.4f * Time.deltaTime)); yield return null; }
            yield return new WaitForSeconds(0.25f);
            yield return Shot("2-bolting");
            Expect(g.fish.Exists(f => f.doing is Holding.Doing.Bolt or Holding.Doing.Away), $"walking up frightens them at {(home - player.transform.position).magnitude:0.0} m");
            walker.enabled = body.enabled = false; player.transform.position = bank; yield return null; walker.enabled = body.enabled = true;
            g.back = life.Now + 8;
            yield return new WaitForSeconds(16);
            Expect(g.fish.All(f => f.Seen), "they come back");
            yield return Shot("3-back");

            int had = Angler.Catches.Count;
            float hold = 0.2f, lies = 0;
            while (Angler.Catches.Count == had && Time.realtimeSinceStartup < 160)
            {
                var sim = angler.Sim;
                if (sim.Fish == FishState.None && sim.LineLength < 1.2f)
                {
                    yield return null; yield return null; angler.Reel = false; yield return new WaitForSeconds(0.5f); // it has to see the line wound in first
                    angler.Hold = true; yield return new WaitForSeconds(hold); angler.Hold = false; yield return new WaitForSeconds(3);
                    var f = angler.Sim.FloatPosition; float off = new Vector2(f.x - bank.x, f.z - bank.z).magnitude;
                    Log($"float {off:0.0} m out, fish at {way.magnitude:0.0}");
                    hold = Mathf.Clamp(hold + (way.magnitude + 3 - off) * 0.03f, 0.05f, 1); lies = 0;
                    continue;
                }
                lies += Time.deltaTime;
                if (g.fish.Exists(f => f.doing == Holding.Doing.Look) && lies < 900) { yield return Shot("4-looking"); lies = 900; }
                if (sim.Fish == FishState.Taking) { yield return new WaitForSeconds(0.8f); yield return Shot("5-take"); angler.Hold = true; yield return null; yield return null; angler.Hold = false; }
                angler.Reel = sim.Fish == FishState.Hooked && sim.Tension < 7 || sim.Fish == FishState.None && lies is > 45 and < 900;
                yield return null;
            }
            angler.Reel = false;
            Expect(Angler.Catches.Count > had && Angler.Catches[^1].kind == "붕어", $"one landed, {g.fish.Count} left in the weed");
            yield return new WaitForSeconds(2);
            yield return Shot("6-landed");
            Application.Quit();
        }
    }
}
