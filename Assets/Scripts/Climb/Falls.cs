using System;
using UnityEngine;

/// What a fall does: nothing, a stumble, or waking up at the last camp with everything found and caught still there.
[DefaultExecutionOrder(40)]
public class Falls : MonoBehaviour
{
    /// Where the player wakes. Camps set this when slept or rested at; until then it is where the game began.
    [NonSerialized] public Vector3 Camp;
    [NonSerialized] public float CampYaw;
    public event Action<float> Landed; // metres fallen, when it was more than a hop
    public event Action Died, Woke;
    public bool Busy => stun > 0 || dark > 0;

    const float FadeOut = 1.1f, Black = 1.4f, FadeIn = 2.5f;

    CharacterController body;
    Walker walker;
    Transform eye;
    float apex, stun, stunFor, hurt, dark;
    bool woken;
    Vector3 eyeRest;

    void Start() => Setup();

    public void Setup()
    {
        body = GetComponent<CharacterController>();
        walker = GetComponent<Walker>();
        eye = GetComponentInChildren<Camera>().transform;
        eyeRest = eye.localPosition;
        Camp = transform.position;
        CampYaw = transform.eulerAngles.y;
        apex = transform.position.y;
    }

    void LateUpdate() => Tick(Time.deltaTime);

    public void Tick(float dt)
    {
        if (walker.enabled)
        {
            float y = transform.position.y, fell = apex - y;
            // Measured as a height, not a speed, so the frame rate cannot change the outcome. Water breaks a fall.
            float water = WaterLevel.Still(transform.position) - 0.3f;
            if (body.isGrounded || y < water) { apex = y; if (y > water) Land(fell); }
            else apex = Mathf.Max(apex, y);
        }
        else if (!Busy) apex = transform.position.y;

        if (stun > 0)
        {
            stun = Mathf.Max(0, stun - dt);
            float t = 1 - stun / stunFor;
            // Knees give, then straighten.
            float dip = t < 0.2f ? Mathf.SmoothStep(0, 1, t / 0.2f) : 1 - Mathf.SmoothStep(0, 1, (t - 0.2f) / 0.8f);
            eye.localPosition = eyeRest + new Vector3(0.05f, -0.75f, 0.12f) * (dip * hurt * Settings.HeadMovement);
            if (stun == 0) { eye.localPosition = eyeRest; walker.enabled = true; }
        }
        if (dark <= 0) return;
        dark += dt;
        if (!woken)
        {
            float t = Mathf.Clamp01(dark / FadeOut);
            eye.localPosition = eyeRest + Vector3.down * (1.35f * t * t);
            if (dark < FadeOut + Black * 0.5f) return;
            woken = true;
            body.enabled = false; // it would undo the move
            transform.SetPositionAndRotation(Camp, Quaternion.Euler(0, CampYaw, 0));
            eye.SetLocalPositionAndRotation(eyeRest, Quaternion.identity);
            apex = Camp.y;
            Woke?.Invoke();
        }
        if (dark < FadeOut + Black) return;
        if (!walker.enabled) { body.enabled = true; walker.enabled = true; apex = transform.position.y; }
        if (dark > FadeOut + Black + FadeIn) { dark = 0; Hint.Explain((why ?? "높은 데서 떨어졌다") + ". 정신을 잃었다가, 마지막으로 쉬던 자리에서 깨어났다"); }
    }

    public void Land(float fell)
    {
        if (dark > 0 || fell < ClimbSim.StumbleDrop) return;
        Landed?.Invoke(fell);
        if (fell >= ClimbSim.DeadlyDrop) { Die(); return; }
        hurt = Mathf.InverseLerp(ClimbSim.StumbleDrop - 1, ClimbSim.DeadlyDrop, fell);
        stun = stunFor = Mathf.Lerp(0.4f, 1.3f, hurt);
        walker.enabled = false;
    }

    string why;
    /// `why`: what went wrong, said on waking.
    public void Die(string why = null)
    {
        if (dark > 0) return;
        this.why = why;
        stun = 0;
        dark = 1e-4f;
        woken = false;
        walker.enabled = false;
        Died?.Invoke();
    }

    /// 0 clear, 1 black.
    public float Darkness => dark <= 0 ? 0 : dark < FadeOut + Black ? Mathf.Clamp01(dark / FadeOut) : 1 - Mathf.SmoothStep(0, 1, (dark - FadeOut - Black) / FadeIn);

    void OnGUI()
    {
        if (dark <= 0) return;
        GUI.depth = -100;
        GUI.color = new Color(0, 0, 0, Darkness);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
    }
}
