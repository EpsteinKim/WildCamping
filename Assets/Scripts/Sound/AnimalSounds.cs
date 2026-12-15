using UnityEngine;

/// Gives the animals their sounds. Crows and the raptor stay silent until there are recordings of them.
public class AnimalSounds : MonoBehaviour
{
    public AudioClip[] loons, wings, splashes, rises, hooves, paws;

    void OnEnable() => Wildlife.Heard += Play;
    void OnDisable() => Wildlife.Heard -= Play;

    void Play(WildSound what, Vector3 at, float loud)
    {
        switch (what)
        {
            case WildSound.LoonCall: Voices.Play(loons, at, loud * 0.8f, 25, ambience: true); break;
            case WildSound.SongbirdWings: Voices.Play(wings, at, loud * 0.25f, 2, 2.2f, 0.2f, true); break;
            case WildSound.LoonWings: Voices.Play(wings, at, loud * 0.5f, 8, 1.1f, 0.1f, true); break;
            case WildSound.Splash: Voices.Play(splashes, at, loud, 8, 0.85f, 0.1f, true); break;
            case WildSound.FishRise: Voices.Play(rises, at, loud * 0.6f, 5, 1, 0.15f, true); break;
            case WildSound.FishScatter: Voices.Play(rises, at, loud * 0.4f, 2, 1.5f, 0.2f, true); break;
            case WildSound.Hoof: Voices.Play(hooves, at, loud * 0.8f, 5, 0.75f, 0.1f, true); break;
            case WildSound.HareRun: Voices.Play(paws, at, loud * 0.3f, 2, 1.5f, 0.15f, true); break;
        }
    }
}
