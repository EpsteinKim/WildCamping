using System;
using UnityEngine;

/// The lantern carried by its handle, swinging with the steps.
public class Lantern : Chore
{
    public Transform lantern;
    public Light flame;
    /// In the hand this lights the way, forwards and down; the flame's own light would burn out the arm right above it.
    public Light beam;

    /// For sound: taken up, put down, and the flame lit or put out.
    public event Action Took, SetDown;
    public event Action<bool> Lit;

    const float Standing = 14, Carried = 0.25f; // candela

    [Serializable] struct State { public Vector3 at; public Quaternion turn; public bool lit; }

    bool carried, was;
    Grip grip;
    HandHold onHandle;
    float held, top, swing, swingSpeed, roll, rollSpeed;
    Vector3 before, pace;

    public override bool Busy => carried;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        top = lantern.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.max.y;
        onHandle = new HandHold(lantern, new Vector3(0, top - 0.004f, 0), Vector3.right, new Vector3(0, 1, -0.3f), 0.004f);
    }

    void Start()
    {
        var first = new Pose(lantern.position, lantern.rotation);
        Save.Part("lantern", Keep, s =>
        {
            // Set down on the gravel in the plunge pool, which is gone since 2026-12-22, it would hang over deep water out of reach: back to the first camp.
            if (!camper.Within(s.at) || Brook.InPool(s.at) && !Physics.Raycast(s.at + Vector3.up * 0.1f, Vector3.down, 0.5f, ~0, QueryTriggerInteraction.Ignore)) (s.at, s.turn) = (first.position, first.rotation);
            if (carried) Drop(new Pose(s.at, s.turn)); else lantern.SetPositionAndRotation(s.at, s.turn);
            Light(s.lit);
        }, s => { s.at = Land.At(s.at, camper.ground); return s; });
    }

    State Keep()
    {
        // Saved while carried, it stands where the player stood.
        var at = carried ? new Vector3(transform.position.x, camper.ground.SampleHeight(transform.position) + camper.ground.transform.position.y, transform.position.z) : lantern.position;
        return new State { at = at, turn = carried ? Quaternion.Euler(0, transform.eulerAngles.y, 0) : lantern.rotation, lit = flame.enabled };
    }

    void Light(bool on)
    {
        flame.enabled = on;
        flame.transform.GetChild(0).gameObject.SetActive(on);
        flame.intensity = carried ? Carried : Standing;
        flame.range = carried ? 1.5f : 7;
        beam.enabled = on && carried;
    }

    void Drop(Pose at)
    {
        carried = false;
        lantern.SetPositionAndRotation(at.position, at.rotation);
        foreach (var c in lantern.GetComponentsInChildren<Collider>()) c.enabled = true;
        Light(flame.enabled);
    }

    public override string Offer(CampSpot spot)
    {
        if (!carried) return Is(spot, CampSpot.Kind.Lantern) ? "E  등불 들기" : "";
        // Said for the first moments only; after that it would be in the way of the night.
        return held > 5 ? "" : "E  등불 내려놓기   왼쪽 버튼  " + (flame.enabled ? "끄기" : "켜기");
    }

    public override void Use(CampSpot spot)
    {
        if (carried)
        {
            if (!Floor(out var at, out _)) { Hint.Say("여기에는 등불을 내려놓을 자리가 없습니다"); return; }
            Drop(new Pose(at, Quaternion.Euler(0, transform.eulerAngles.y, 0)));
            SetDown?.Invoke();
            return;
        }
        if (!Is(spot, CampSpot.Kind.Lantern)) return;
        carried = true;
        held = 0;
        foreach (var c in lantern.GetComponentsInChildren<Collider>()) c.enabled = false;
        grip = new Grip(lantern, eye);
        (before, swing, roll, swingSpeed, rollSpeed) = (transform.position, 0, 0, 0, 0);
        if (!flame.enabled) Lit?.Invoke(true);
        Light(true);
        Took?.Invoke();
    }

    public override void Tick(float dt, Press press)
    {
        bool click = press.hold && !was;
        was = press.hold;
        if (!carried) return;
        held += dt;
        camper.Held[0] = onHandle;
        if (click && grip.There) { Light(!flame.enabled); Lit?.Invoke(flame.enabled); held = 0; }

        // A pendulum pushed by every change of pace and by each step.
        var speed = dt > 0 ? (transform.position - before) / dt : Vector3.zero;
        before = transform.position;
        if (speed.sqrMagnitude > 400) speed = Vector3.zero; // moved at once, not walked
        var push = Quaternion.Inverse(transform.rotation) * Vector3.ClampMagnitude(speed - pace, 1.5f);
        pace = speed;
        float walk = Mathf.Min(1, new Vector2(speed.x, speed.z).magnitude / 4);
        swingSpeed += push.z * 70;
        rollSpeed += push.x * 70;
        for (float left = dt; left > 0; left -= 0.005f)
        {
            float h = Mathf.Min(left, 0.005f);
            swingSpeed += (-38 * swing - 1.8f * swingSpeed + walk * 110 * Mathf.Sin(Time.time * 11)) * h;
            rollSpeed += (-38 * roll - 1.8f * rollSpeed + walk * 90 * Mathf.Sin(Time.time * 5.5f)) * h;
            swing = Mathf.Clamp(swing + swingSpeed * h, -35, 35);
            roll = Mathf.Clamp(roll + rollSpeed * h, -35, 35);
        }
        var hang = Quaternion.Euler(swing, 20, roll);
        grip.Hold(dt, new Vector3(-0.3f, -0.06f, 0.62f) + hang * Vector3.down * top, hang, 0.8f);
    }
}
