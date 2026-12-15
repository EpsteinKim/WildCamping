using UnityEngine;
using UnityEngine.InputSystem;

/// First-person exploring: WASD, mouse, Shift to run, Space to jump. Wading stops at waist depth.
[RequireComponent(typeof(CharacterController))]
public class Walker : MonoBehaviour
{
    const float Walk = 3.2f, Run = 8, Jump = 5, Wade = -0.9f, Edge = Landscape.Size / 2 - 30;

    CharacterController body;
    Transform eye;
    float pitch, fall;
    Vector3 move;

    /// While seated the view stays free but the legs do nothing.
    [System.NonSerialized] public bool Seated;
    public float Pitch { get => pitch; set => pitch = Mathf.Clamp(value, -85, 85); }

    void Awake()
    {
        body = GetComponent<CharacterController>();
        eye = GetComponentInChildren<Camera>().transform;
    }

    /// Climbing and falls switch this off and on; carry on from where they left the view, standing still.
    void OnEnable()
    {
        pitch = Mathf.DeltaAngle(0, eye.localEulerAngles.x);
        fall = 0;
        move = Vector3.zero;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        // Uncapped, frames pile up on the GPU and arrive unevenly (3 to 60 ms); capped they are all 17 ms.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    void Update()
    {
        var keys = Keyboard.current;
        var mouse = Mouse.current;
        if (keys == null || mouse == null) return;

        if (keys.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        if (mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            var look = mouse.delta.ReadValue() * 0.08f;
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -85, 85);
        }
        eye.localRotation = Quaternion.Euler(pitch, 0, 0);
        if (Seated) { move = Vector3.zero; return; }

        float Axis(Key plus, Key minus) => (keys[plus].isPressed ? 1 : 0) - (keys[minus].isPressed ? 1 : 0);
        var want = transform.rotation * Vector3.ClampMagnitude(new Vector3(Axis(Key.D, Key.A), 0, Axis(Key.W, Key.S)), 1);
        want *= keys.leftShiftKey.isPressed ? Run : Walk;
        move = Vector3.Lerp(move, want, 1 - Mathf.Exp(-8 * Time.deltaTime));

        if (body.isGrounded) fall = keys.spaceKey.wasPressedThisFrame ? Jump : -2;
        else fall -= 9.81f * Time.deltaTime;

        var before = transform.position;
        body.Move((move + Vector3.up * fall) * Time.deltaTime);
        var p = transform.position;
        bool tooDeep = p.y < Wade && p.y < before.y;
        bool outside = Mathf.Abs(p.x) > Edge || Mathf.Abs(p.z) > Edge;
        if (!tooDeep && !outside) return;
        body.enabled = false;
        transform.position = before;
        body.enabled = true;
        move = Vector3.zero;
    }
}
