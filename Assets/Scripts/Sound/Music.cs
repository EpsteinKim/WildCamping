using System.Collections.Generic;
using UnityEngine;

public enum Mood { Dawn, Dusk, Fire, View }

/// A piece of music now and then, at moments that deserve one, with long silences between. A piece always plays to its end.
public class Music : MonoBehaviour
{
    public AudioClip[] dawn, dusk, fire, view;
    public Terrain ground;
    public Campfire hearth; // may be missing
    public Transform player;

    public static Music Now { get; private set; }

    // Seconds. A day lasts 40 minutes.
    const float FadeIn = 8, SameAgain = 45 * 60, Hold = 10, Volume = 0.5f;
    static readonly Vector2 Silence = new(6 * 60, 13 * 60), First = new(70, 160);

    readonly Dictionary<AudioClip, float> played = new();
    AudioSource source;
    Angler angler;
    Falls falls;
    Mood moment;
    Vector3 was;
    float quiet, age, held, check, duck = 1;

    public bool Playing => source.isPlaying || source.clip && AudioListener.pause;

    void Awake()
    {
        Now = this;
        source = Voices.Source("Music", transform, null, 0);
        source.priority = 0;
        quiet = Random.Range(First.x, First.y);
        was = player.position;
        angler = player.GetComponent<Angler>();
        falls = player.GetComponent<Falls>();
    }

    /// A fish on the line, hard rain or the dark after a fall: no piece begins then.
    bool Hushed => Weather.Now.Rain > 0.4f || falls && falls.Busy || Fighting;
    /// A fish at the bait counts: the plucks, the ledger's bell and the take must come through.
    bool Fighting => angler && angler.isActiveAndEnabled && angler.Sim != null && angler.Sim.Fish is FishState.Hooked or FishState.Taking or FishState.Nibbling;

    /// Another feature wants a mood now, such as Music.Now.Ask(Mood.View) on a summit. It does not wait for the silence to
    /// end, but it never interrupts a piece or repeats one soon; then the answer is false and nothing changes.
    public bool Ask(Mood mood)
    {
        if (Playing || Hushed) return false;
        var fresh = new List<AudioClip>();
        foreach (var piece in mood switch { Mood.Dawn => dawn, Mood.Dusk => dusk, Mood.Fire => fire, _ => view })
            if (!played.TryGetValue(piece, out float at) || Time.time - at > SameAgain) fresh.Add(piece);
        if (fresh.Count == 0) return false;
        source.clip = fresh[Random.Range(0, fresh.Count)];
        source.volume = age = held = 0;
        source.Play();
        played[source.clip] = Time.time;
        quiet = Random.Range(Silence.x, Silence.y);
        return true;
    }

    void Update()
    {
        if (Playing)
        {
            // The slow endings are in the files.
            age += Time.deltaTime;
            // A fish hooked during a piece: the piece steps back so that line, reel and water are heard.
            duck = Mathf.MoveTowards(duck, Fighting ? 0.35f : 1, Time.deltaTime / (Fighting ? 0.5f : 3)); // down at once for the first pluck, back slowly
            source.volume = Mathf.SmoothStep(0, 1, age / FadeIn) * duck * Volume * SoundLevels.Music;
            return;
        }
        quiet -= Time.deltaTime;
        if (quiet > 0 || (check += Time.deltaTime) < 1) return;
        var found = Moment(Vector3.Distance(player.position, was) / check);
        was = player.position;
        // It has to last a little: running past the fire is not a moment.
        if (found == null || found != moment) held = 0;
        if (found != null) moment = found.Value;
        if (found != null && (held += check) >= Hold) { held = 0; Ask(moment); }
        check = 0;
    }

    Mood? Moment(float speed)
    {
        var here = player.position;
        if (speed < 1 && High(here)) return Mood.View;
        if (hearth && hearth.Sim.Flame > 0.3f && (hearth.transform.position - here).sqrMagnitude < 6 * 6) return Mood.Fire;
        if (Ambience.Between(4.8f, 8, 0.01f) > 0) return Mood.Dawn;
        if (Ambience.Between(17.5f, 20.5f, 0.01f) > 0 && Ambience.Shore(here, out _) < 60) return Mood.Dusk;
        // Late in the evening, standing still at the water.
        // Not over a ledger set out in the dark, whose bell is all one listens for.
        if (speed < 0.3f && Ambience.Between(20.5f, 23.5f, 0.01f) > 0 && Ambience.Shore(here, out _) < 25 && !(angler && angler.Sim != null && angler.Sim.Ledger && angler.Sim.LineLength > 3)) return Mood.Dusk; // out, not only tied on
        return null;
    }

    /// The land falls away on most sides.
    bool High(Vector3 here)
    {
        if (here.y < 60) return false;
        int lower = 0;
        for (int i = 0; i < 8; i++)
            if (ground.SampleHeight(here + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 160) + ground.transform.position.y < here.y - 35) lower++;
        return lower >= 5;
    }
}
