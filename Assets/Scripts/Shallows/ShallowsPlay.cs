using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// `-shallowscheck <folder>`: stands in the reeds, lays the boat among the lilies and draws the float through them in a built game, writes pictures and a report, then quits.
public static class ShallowsPlay
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-shallowscheck");
        if (at < 0) return;
        Save.Folder = Path.Combine(args[at + 1], "save");
        var runner = new GameObject("Shallows check").AddComponent<Runner>();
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
            yield return new WaitForSeconds(2);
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
            var s = FindAnyObjectByType<Shallows>();
            var player = GameObject.Find("Player");
            var walker = player.GetComponent<Walker>();
            var body = player.GetComponent<CharacterController>();
            var boat = FindAnyObjectByType<Boat>();
            float Floor(Vector3 p) => boat.Sim.Ground(p);

            IEnumerator Go(Vector3 to, float yaw, float pitch)
            {
                to.y = Floor(to) + 0.05f;
                walker.enabled = body.enabled = false;
                player.transform.SetPositionAndRotation(to, Quaternion.Euler(0, yaw, 0));
                yield return new WaitForSeconds(0.1f);
                walker.enabled = body.enabled = true;
                walker.Pitch = pitch;
            }

            var reed = Array.Find(s.stands, t => s.plants[t.plant].kind == Shallows.Kind.Reed && t.at.y < -0.3f);
            yield return Go(reed.at - Vector3.forward * 2.5f, 0, 8);
            yield return Shot("1-before-reeds");
            yield return Go(reed.at, 0, 25);
            yield return Shot("2-in-the-reeds");
            Expect(Shallows.At(player.transform.position).weeds > 0.2f, $"cover in the reeds {Shallows.At(player.transform.position).weeds:0.00}");
            Expect(player.transform.position.y > -1.2f, $"feet on the floor {player.transform.position.y:0.00}");

            var lily = Array.Find(s.stands, t => s.plants[t.plant].kind == Shallows.Kind.Lily);
            var beside = lily.at;
            for (int a = 0; a < 360 && Floor(beside) < -0.7f; a += 15) for (float d = 2; d < 12 && Floor(beside) < -0.7f; d += 0.5f) beside = lily.at + Quaternion.Euler(0, a, 0) * Vector3.forward * d;
            var way = lily.at - beside;
            yield return Go(beside, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 18);
            yield return Shot("3-lilies");
            boat.Lay(new Pose(new Vector3(lily.at.x, 0, lily.at.z), Quaternion.identity));
            yield return Shot("4-boat-among-lilies");
            boat.Lay(boat.home);
            Expect(Shallows.At(new Vector3(0, 0, 0)).Any == 0, "no cover in the middle of the lake");
            Log("done");
            Application.Quit();
        }
    }
}
