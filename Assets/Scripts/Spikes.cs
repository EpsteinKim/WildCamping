using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine.LowLevel;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

/// What a long frame was spent on, in a release build where profiler markers are absent: a time stamp before every step of the player loop.
/// Bench installs it; Worst() names the slowest steps of the last frame.
public static class Spikes
{
    static readonly Stopwatch clock = Stopwatch.StartNew();
    static string[] names;
    /// Ticks each step took, in the frame running now and in the last whole one; a step lasts until the next one starts, the last until the next frame's first.
    static long[] now, done;
    static long stamp;
    static int steps;

    struct Mark { }

    public static void Install()
    {
        var loop = PlayerLoop.GetCurrentPlayerLoop();
        var all = new List<string>();
        var top = loop.subSystemList;
        for (int i = 0; i < top.Length; i++)
        {
            var inner = new List<PlayerLoopSystem>();
            foreach (var sub in top[i].subSystemList ?? new PlayerLoopSystem[0])
            {
                int n = all.Count;
                all.Add(top[i].type.Name + "." + sub.type.Name);
                inner.Add(new PlayerLoopSystem { type = typeof(Mark), updateDelegate = () => Tick(n) });
                inner.Add(sub);
            }
            top[i].subSystemList = inner.ToArray();
        }
        names = all.ToArray();
        steps = names.Length;
        now = new long[steps];
        done = new long[steps];
        PlayerLoop.SetPlayerLoop(loop);
        // In a development build the profiler's own markers say more; not every one, or recording them would cost more than the frame.
        if (UnityEngine.Debug.isDebugBuild)
        {
            var all_ = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(all_);
            foreach (var h in all_)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds || !System.Array.Exists(Watched, w => d.Name.Contains(w))) continue;
                markers.Add((d.Name, ProfilerRecorder.StartNew(d.Category, d.Name)));
                if (markers.Count == 400) break;
            }
        }
    }

    static readonly List<(string name, ProfilerRecorder r)> markers = new();
    static readonly string[] Watched = { "Shader", "GPUProgram", "PipelineState", "GC.", "Loading", "Upload", "GPUResident", "Cull", "Shadow", "Terrain", "ObjectDispatcher", "HDRenderPipeline", "RenderCamera", "Render Camera", "RenderLoop", "Instantiate", "Activate", "Awake", "Mesh", "Texture", "Physics", "Animator", "Audio", "Present", "Gfx.Wait", "Volume", "Water", "Reflection", "Probe" };

    static void Tick(int n)
    {
        long t = clock.ElapsedTicks;
        if (n == 0)
        {
            now[steps - 1] = t - stamp;
            (now, done) = (done, now);
            System.Array.Clear(now, 0, steps);
        }
        else now[n - 1] = t - stamp;
        stamp = t;
    }

    /// How long one step took in the last whole frame, in ms, by the end of its name.
    public static double Step(string name)
    {
        int i = System.Array.FindIndex(names ?? new string[0], n => n.EndsWith(name));
        return i < 0 ? -1 : done[i] * 1000.0 / Stopwatch.Frequency;
    }

    /// The slowest steps of the last whole frame, in ms.
    public static string Worst(int count = 5)
    {
        if (names == null) return "";
        var spans = new List<(double ms, string name)>();
        for (int i = 0; i < steps; i++) spans.Add((done[i] * 1000.0 / Stopwatch.Frequency, names[i]));
        spans.Sort((a, b) => b.ms.CompareTo(a.ms));
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < count && i < spans.Count; i++) text.Append($"{spans[i].name} {spans[i].ms:0.0}, ");
        if (markers.Count > 0)
        {
            var heavy = new List<(double ms, string name)>();
            foreach (var (name, r) in markers) if (r.Valid && r.LastValue > 1_000_000) heavy.Add((r.LastValue / 1e6, name));
            heavy.Sort((a, b) => b.ms.CompareTo(a.ms));
            text.Append("markers: ");
            for (int i = 0; i < 14 && i < heavy.Count; i++) text.Append($"{heavy[i].name} {heavy[i].ms:0.0}, ");
        }
        return text.ToString();
    }
}
