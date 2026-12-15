using System.Collections.Generic;
using UnityEngine;

/// Plays single sounds at places in the world, never the same take twice in a row, and makes the sources for running ones.
public static class Voices
{
    const int Most = 20;

    static readonly List<AudioSource> pool = new();
    static readonly Dictionary<AudioClip[], int> last = new();

    /// `near` is the distance in metres up to which it is at full volume.
    public static void Play(AudioClip[] takes, Vector3 at, float volume, float near = 2, float pitch = 1, float spread = 0.05f, bool ambience = false)
    {
        if (takes.Length == 0 || volume < 0.001f) return;
        int take = last.TryGetValue(takes, out int before) && takes.Length > 1 ? (before + Random.Range(1, takes.Length)) % takes.Length : Random.Range(0, takes.Length);
        last[takes] = take;
        var s = Free();
        s.transform.position = at;
        s.clip = takes[take];
        s.minDistance = near;
        s.pitch = pitch * Random.Range(1 - spread, 1 + spread);
        s.volume = volume * (ambience ? SoundLevels.Ambience : SoundLevels.Effects);
        s.Play();
    }

    /// The voice that is free, or else the one nearest its end.
    static AudioSource Free()
    {
        pool.RemoveAll(s => !s);
        AudioSource best = null;
        float least = float.MaxValue;
        foreach (var s in pool)
        {
            if (!s.isPlaying) return s;
            float left = s.clip.length - s.time;
            if (left < least) (best, least) = (s, left);
        }
        if (pool.Count >= Most) return best;
        pool.Add(Source("Voice " + pool.Count, null, null, 2));
        return pool[^1];
    }

    /// A source that stands in the world, or with near = 0 one that is heard the same everywhere.
    public static AudioSource Source(string name, Transform parent, AudioClip loop, float near)
    {
        var s = new GameObject(name).AddComponent<AudioSource>();
        s.transform.SetParent(parent, false);
        s.playOnAwake = false;
        s.dopplerLevel = 0;
        s.spatialBlend = near > 0 ? 1 : 0;
        s.minDistance = Mathf.Max(near, 0.01f);
        s.maxDistance = 500;
        s.volume = 0;
        s.clip = loop;
        s.loop = loop;
        // Copies of one recording must not run in step.
        if (loop) s.timeSamples = Random.Range(0, loop.samples);
        return s;
    }

    /// Sets a loop's volume; a silent loop rests and costs nothing.
    public static void Run(AudioSource s, float volume)
    {
        s.volume = volume;
        if (volume > 0.001f) { if (!s.isPlaying) s.Play(); }
        else if (s.isPlaying) s.Pause();
    }
}
