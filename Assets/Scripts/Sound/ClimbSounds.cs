using UnityEngine;

/// What Climber leaves silent: the karabiner clipping into a piton, a piton torn out of its crack, the rope catching a fall, the body knocking on rock.
public class ClimbSounds : MonoBehaviour
{
    public AudioClip[] clips, rips, ropes, bumps;

    Climber climber;
    Falls falls;
    AudioLowPassFilter muffle;
    ClimbSim heard;
    float bumped;

    public void Set(AudioClip[] clip, AudioClip[] rip, AudioClip[] rope, AudioClip[] bump) => (clips, rips, ropes, bumps) = (clip, rip, rope, bump);

    void Start()
    {
        climber = GetComponent<Climber>();
        falls = GetComponent<Falls>();
        // As the eyes go dark the world sounds as through water, and comes back with the light.
        var ear = FindAnyObjectByType<AudioListener>();
        if (falls && ear) { muffle = ear.gameObject.AddComponent<AudioLowPassFilter>(); muffle.enabled = false; }
        if (falls) falls.Died += () => Voices.Play(bumps, transform.position, 0.5f, 1, 0.6f, 0.05f);
    }

    // The sim is made anew for each wall.
    void Update()
    {
        if (muffle)
        {
            float dark = falls.Darkness;
            muffle.enabled = dark > 0;
            muffle.cutoffFrequency = Mathf.Lerp(22000, 300, Mathf.Pow(dark, 0.5f));
        }
        if (!climber || climber.Sim == heard) return;
        if (heard != null) heard.Happened -= On;
        if ((heard = climber.Sim) != null) heard.Happened += On;
    }

    void OnDestroy() { if (heard != null) heard.Happened -= On; }

    void On(ClimbEvent e, Vector3 at, float strength)
    {
        switch (e)
        {
            case ClimbEvent.PitonSet: Voices.Play(clips, at, 0.5f, 1, 1, 0.06f); break;
            case ClimbEvent.PitonRipped: Voices.Play(rips, at, 0.8f, 4, 1, 0.08f); break;
            case ClimbEvent.RopeCaught: Voices.Play(ropes, at, 0.8f, 3, 1, 0.06f); break;
            case ClimbEvent.Bump when Time.time > bumped + 0.3f: bumped = Time.time; Voices.Play(bumps, at, Mathf.Clamp(strength / 4, 0.2f, 0.9f), 1.5f, 1, 0.1f); break;
        }
    }
}
