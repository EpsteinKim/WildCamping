using UnityEngine;

/// The small film camera: strap as it comes up or goes down, the focus ring, the shutter and the lever that winds on.
public class PhotoSounds : MonoBehaviour
{
    public AudioClip[] shutters, focus, straps;
    public AudioClip advance;

    PhotoCamera cam;
    Transform eye;
    float wind = -1;

    void Start()
    {
        cam = GetComponent<PhotoCamera>();
        if (!cam) { enabled = false; return; }
        eye = GetComponentInChildren<Camera>().transform;
        cam.Raised += () => Near(straps, 0.5f);
        cam.Lowered += () => Near(straps, 0.4f);
        cam.Focused += () => Near(focus, 0.5f);
        cam.Shot += () => { Near(shutters, 0.8f); wind = 0.45f; };
    }

    void Update()
    {
        if (wind < 0 || (wind -= Time.deltaTime) >= 0) return;
        Near(new[] { advance }, 0.45f);
    }

    void Near(AudioClip[] takes, float volume) => Voices.Play(takes, eye.position + eye.forward * 0.15f, volume, 0.5f, 1, 0.04f);
}
