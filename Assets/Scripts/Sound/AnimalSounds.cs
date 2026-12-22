using UnityEngine;

/// Gives the animals their sounds.
public class AnimalSounds : MonoBehaviour
{
    public AudioClip[] loons, crows, raptors, wings, splashes, hooves, paws, deer, moths, swallows, chips, alarms;

    void OnEnable() => Wildlife.Heard += Play;
    void OnDisable() => Wildlife.Heard -= Play;

    void Play(WildSound what, Vector3 at, float loud)
    {
        switch (what)
        {
            // Far birds: soft even when they pass overhead.
            // Crows and buzzards roost at night; Birds still flies them, but they keep quiet.
            case WildSound.CrowCall or WildSound.RaptorCall when Day.IsNight: break;
            // Calls from the birds and the swallows are rare sounds too: one at a time, and never over a fish at the bait.
            case WildSound.LoonCall or WildSound.CrowCall or WildSound.RaptorCall or WildSound.SwallowCall when !Lull.Take(): break;
            case WildSound.SongbirdCall when loud < 1 && !Lull.Take(): break; // a sitting bird's call is a rare sound; a startled one always
            case WildSound.LoonCall: Voices.Play(loons, at, loud * 0.8f, 25, ambience: true); break;
            case WildSound.CrowCall: Voices.Play(crows, at, loud * 0.5f, 20, 1, 0.04f, true); break;
            case WildSound.CrowWings: Voices.Play(wings, at, loud * 0.4f, 6, 0.9f, 0.1f, true); break;
            case WildSound.RaptorCall: Voices.Play(raptors, at, loud * 0.45f, 24, 1, 0.03f, true); break;
            // A small bird sitting near gives a thin call now and then; put up by a step it scolds as it goes.
            case WildSound.SongbirdCall: Voices.Play(loud >= 1 ? alarms : chips, at, loud * 0.45f, 8, 1, 0.08f, true); break;
            case WildSound.SongbirdWings: Voices.Play(wings, at, loud * 0.25f, 2, 2.2f, 0.2f, true); break;
            case WildSound.LoonWings: Voices.Play(wings, at, loud * 0.5f, 8, 1.1f, 0.1f, true); break;
            // A loon's feet patter along; whatever falls in with its whole body crashes.
            case WildSound.Splash when loud < 0.5f: Voices.Play(splashes, at, loud, 8, 0.85f, 0.1f, true); break;
            case WildSound.Splash or WildSound.FishRise or WildSound.FishScatter or WildSound.FishBolt or WildSound.FishDimple: FishWater.Heard(what, at, loud); break;
            case WildSound.Hoof: Voices.Play(hooves, at, loud * 0.8f, 5, 0.75f, 0.1f, true); break;
            // Hoarse and far-carrying; it is the deer that is afraid, not a thing to startle the player.
            case WildSound.DeerAlarm: Voices.Play(deer, at, loud * 0.55f, 15, 1, 0.06f, true); break;
            case WildSound.SwallowCall: Voices.Play(swallows, at, loud * 0.4f, 6, 1, 0.06f, true); break;
            case WildSound.MothTap: Voices.Play(moths, at, loud * 0.5f, 0.6f, 1, 0.15f, true); break;
            case WildSound.HareRun: Voices.Play(paws, at, loud * 0.3f, 2, 1.5f, 0.15f, true); break;
        }
    }
}
