using System.Linq;
using UnityEngine;

/// Sitting in the warm basin: boots and rod are laid down at the edge, the body sinks in, the hands move the water, time may pass, and out again, dripping.
public class Bather : Chore
{
    /// Boots and legs, out of sight until they are needed. The boots stand where they will be left.
    public Transform boots, legs;
    /// Where the rod is laid.
    public Pose rest;
    public AudioClip[] plops, drips, knocks, cloths;

    enum Act { None, Go, Shed, In, Soak, Nap, Out, Dress }

    const float ShedSeconds = 2.9f, InSeconds = 4.6f, OutSeconds = 4.2f, DressSeconds = 2.5f, Crouch = 0.95f, EyeOver = 0.32f, Turns = 46;

    public bool Soaking => act is Act.Soak or Act.Nap;

    readonly Nap nap = new();
    readonly HandHold[] palms = new HandHold[2];
    readonly Transform[] hands = new Transform[2];
    readonly Vector3[] were = new Vector3[2];
    HandHold onBoots, onRod;
    Transform rod;
    Pose stands; // the boots' place
    Act act;
    Vector3 from, seat, step;
    float t, told, soaked, breath, yaw, stir, stirred, ring, drip, high, low, dried = -1, look;
    Wildlife life;
    Renderer[] sleeves;
    MaterialPropertyBlock block;
    ParticleSystem vapour;

    public override bool Busy => act != Act.None;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        block = new MaterialPropertyBlock();
        stands = new Pose(boots.position, boots.rotation);
        boots.gameObject.SetActive(false);
        legs.gameObject.SetActive(false);
        for (int i = 0; i < 2; i++)
        {
            hands[i] = new GameObject("Hand in the water").transform;
            palms[i] = new HandHold(hands[i], Vector3.zero, Vector3.forward) { Closed = 0.62f, Full = 0.62f }; // loosely open
        }
        onBoots = new HandHold(boots, new Vector3(0, 0.355f, 0), Vector3.forward, Vector3.up, 0.014f);
        seat = new Vector3(Basins.Seat.x, Basins.Main.Level, Basins.Seat.y);
        step = Ground(new Vector3(Basins.Step.x, Basins.Main.Level + 0.5f, Basins.Step.y));
        life = FindAnyObjectByType<Wildlife>();
        vapour = TryGetComponent<Warmth>(out var warmth) ? warmth.vapour : null;
    }

    public override string Offer(CampSpot spot) => act switch
    {
        Act.Soak when told > 0 => $"W  나오기   E  {nap.Until}까지 눈 감기   휠  다른 때   왼쪽 버튼  물 젓기",
        Act.None when Is(spot, CampSpot.Kind.Bath) && !camper.Seated => "E  몸 담그기",
        _ => "",
    };

    public override void Use(CampSpot spot)
    {
        if (act == Act.Soak) { nap.Begin(); Next(Act.Nap); return; }
        if (act != Act.None || !Is(spot, CampSpot.Kind.Bath) || camper.Seated) return;
        walker.Seated = true;
        GetComponent<CharacterController>().enabled = false;
        from = transform.position;
        soaked = 0;
        Next(Act.Go);
    }

    void Next(Act next) => (act, t) = (next, 0);

    static Vector3 Ground(Vector3 p) => Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var hit, 6, ~(1 << Water), QueryTriggerInteraction.Ignore) ? hit.point : p;
    /// The layer of the basin's surface, which can be looked at but not stood on.
    public const int Water = 4;

    /// Turns the eyes towards something, slower than the mouse can turn them away.
    void Face(float to, float pitch, float how, float dt)
    {
        float k = 1 - Mathf.Exp(-how * dt);
        transform.Rotate(0, Mathf.DeltaAngle(transform.eulerAngles.y, to) * k, 0);
        walker.Pitch += (pitch - walker.Pitch) * k;
    }

    void Face(Vector3 at, float how, float dt)
    {
        var d = at - eye.position;
        Face(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, how, dt);
    }

    /// Feet at a place, the eyes at a height in the world.
    void Stand(Vector3 feet, float eyes)
    {
        transform.position = feet;
        eye.localPosition = Vector3.up * (eyes - feet.y);
    }

    public override void Tick(float dt, Press press)
    {
        Dry(dt);
        Spring.Sunk = Mathf.MoveTowards(Spring.Sunk, Soaking ? Mathf.Lerp(0.3f, 1, low) : 0, dt * 0.7f);
        if (act == Act.None) return;
        float was = t;
        t += dt;
        bool Now(float at) => was < at && t >= at;
        switch (act)
        {
            case Act.Go:
                float far = Mathf.Max(0.5f, (step - from).magnitude / 1.7f), k = Mathf.SmoothStep(0, 1, t / far);
                var p = Ground(Vector3.Lerp(from, step, k));
                p.y = Mathf.Lerp(transform.position.y, p.y, 1 - Mathf.Exp(-9 * dt));
                Stand(p, p.y + Camper.Standing);
                Face(stands.position, 3, dt);
                if (t < far) return;
                Take();
                Next(Act.Shed);
                break;
            case Act.Shed:
                Lay(t, was, dt);
                Stand(step, step.y + Mathf.Lerp(Camper.Standing, Crouch, Ease(0, 0.8f, t) * (1 - 0.4f * Ease(2.3f, ShedSeconds, t))));
                Face(t < 1.45f ? rest.position + rest.rotation * Vector3.forward * 0.5f : stands.position + Vector3.up * 0.15f, t < 2.4f ? 5 : 0, dt);
                if (t < ShedSeconds) return;
                legs.gameObject.SetActive(true);
                yaw = Basins.Facing;
                Next(Act.In);
                break;
            case Act.In:
                Sink(t / InSeconds, dt);
                if (Now(0.55f)) Splash(0.8f);
                if (Now(1.5f)) Splash(1);
                if (Now(InSeconds - 1.1f)) Breathe(14);
                if (t < InSeconds) return;
                nap.Next();
                told = 10;
                if (Hint.First("bath")) { Hint.Say("뜨거운 물이 어깨까지 감싼다. 숨이 길게 빠져나간다"); if (Music.Now) Music.Now.Ask(Mood.View); }
                Next(Act.Soak);
                break;
            case Act.Soak:
                nap.Turn(press.push);
                told = press.push != 0 || press.hold || UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true || Controls.Any() ? Mathf.Max(told, 5) : told - dt;
                Rest(dt, press.hold);
                if (!press.leave || press.roll != 0) break;
                Next(Act.Out);
                break;
            case Act.Nap:
                Rest(dt, false);
                if (!nap.Tick(dt, camper)) break;
                told = 9;
                Next(Act.Soak);
                break;
            case Act.Out:
                Sink(1 - t / OutSeconds, dt);
                if (Now(0.35f)) Splash(1.3f);
                if (t > 0.5f && (drip -= dt) < 0) { drip = 0.07f; Run(2); }
                if (t < OutSeconds) return;
                legs.gameObject.SetActive(false);
                Next(Act.Dress);
                break;
            case Act.Dress:
                // The same the other way round, and quicker.
                Lay(DressSeconds - t, DressSeconds - was, dt);
                Stand(step, step.y + Mathf.Lerp(Crouch, Camper.Standing, Ease(DressSeconds - 0.9f, DressSeconds, t)));
                Face(t < 1.1f ? stands.position + Vector3.up * 0.2f : rest.position + rest.rotation * Vector3.forward * 0.4f, t < 1.8f ? 5 : 0, dt);
                if (t < DressSeconds) return;
                boots.gameObject.SetActive(false);
                if (rod) Destroy(rod.gameObject);
                transform.position = step + Vector3.up * 0.03f;
                eye.localPosition = Vector3.up * Camper.Standing;
                GetComponent<CharacterController>().enabled = true;
                walker.Seated = false;
                act = Act.None;
                if (soaked > 20) Hint.Say("몸속까지 따뜻하다. 이 온기는 오래 간다");
                break;
        }
    }

    /// The rod that was in the hand, to be laid down; Angler keeps its own out of sight meanwhile.
    void Take()
    {
        boots.gameObject.SetActive(true);
        if (!TryGetComponent<Angler>(out var angler) || !angler.Rod || angler.Laid) return; // the one on its rest by the water stays there
        rod = Instantiate(angler.Rod.gameObject).transform;
        rod.gameObject.SetActive(true);
        Bounce.On(rod);
        onRod = new HandHold(rod, new Vector3(0, 0, 0.152f), Vector3.forward, new Vector3(0.9f, 0.42f, 0), 0.0125f);
    }

    /// First the rod, then the boots, from before the body to their places. At `at` 0 both are still held.
    void Lay(float at, float was, float dt)
    {
        var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        void Move(Transform thing, HandHold hand, AudioClip[] sound, Pose to, Vector3 held, Quaternion turned, float start, float down)
        {
            if (!thing) return;
            float k = Ease(start, down, at);
            var begin = eye.position + level * held;
            thing.SetPositionAndRotation(Vector3.Lerp(begin, to.position, k) + Vector3.up * (0.12f * Mathf.Sin(k * Mathf.PI)), Quaternion.Slerp(level * turned, to.rotation, k));
            if (at < down + 0.12f) camper.Held[1] = hand;
            if (was < down != at < down) Voices.Play(sound, to.position, 0.35f, 1.2f, sound == knocks ? 1.5f : 0.8f);
        }
        Move(rod, onRod, knocks, rest, new Vector3(0.18f, -0.3f, 0.36f), Quaternion.Euler(-28, -8, 0), 0.25f, 1.15f);
        // Pulled off low before the knees first, so they come from below.
        Move(boots, onBoots, cloths, stands, new Vector3(0.16f, -0.95f, 0.3f), Quaternion.identity, 1.35f, 2.3f);
    }

    /// Between the edge and the ledge under water. The body goes down a little too far and the water lifts it back.
    void Sink(float way, float dt)
    {
        way = Mathf.Clamp01(way);
        float along = Ease(0.05f, 0.82f, way), down = Ease(0.3f, 0.88f, way), over = Mathf.Sin(Mathf.InverseLerp(0.7f, 1, way) * Mathf.PI) * 0.06f;
        var feet = Ground(Vector3.Lerp(step, seat, along));
        float crouched = Mathf.Lerp(step.y + Crouch, seat.y + 0.85f, Ease(0, 0.35f, way));
        Stand(feet, Mathf.Lerp(crouched, seat.y + EyeOver, down) - over);
        if (act == Act.In) Face(Basins.Facing, 7, Mathf.Lerp(0.5f, 2.4f, way), dt);
        else if (way < 0.6f) Face(stands.position + Vector3.up * 0.2f, 2.2f, dt);
        Legs(Mathf.Lerp(0.5f, 0, down), dt);
    }

    /// The legs stay where the body sits; it follows the eyes only as far as hips turn.
    void Legs(float above, float dt)
    {
        float turned = Mathf.DeltaAngle(Basins.Facing, transform.eulerAngles.y);
        yaw = Mathf.LerpAngle(yaw, Basins.Facing + Mathf.Clamp(turned, -Turns, Turns) * 0.6f, 1 - Mathf.Exp(-2.5f * dt));
        float time = Time.time;
        var way = Quaternion.Euler(Mathf.Sin(time * 0.7f) * 1.2f, yaw, Mathf.Sin(time * 0.53f) * 1.5f);
        var hip = new Vector3(eye.position.x, seat.y - 0.335f + above + 0.006f * Mathf.Sin(time * 1.1f), eye.position.z);
        legs.SetPositionAndRotation(hip + way * new Vector3(0, 0, 0.02f), way);
    }

    void Rest(float dt, bool stirs)
    {
        soaked += dt;
        Warmth.Steep(dt);
        // Looking up the head lies back, and the ears go under.
        low = Mathf.MoveTowards(low, Mathf.InverseLerp(-18, -42, walker.Pitch), dt * 0.5f);
        float air = Mathf.Sin(soaked * 1.35f);
        transform.position = Ground(seat);
        eye.localPosition = Vector3.up * (seat.y + EyeOver - 0.1f * low + 0.008f * air * Settings.HeadMovement - transform.position.y);
        Legs(0, dt);

        float turned = Mathf.DeltaAngle(yaw, eye.eulerAngles.y);
        stirred = Mathf.MoveTowards(stirred, stirs ? 1 : 0, dt * 1.6f);
        stir += dt * Mathf.Lerp(0.55f, 3.3f, stirred);
        ring -= dt;
        var body = Quaternion.Euler(0, yaw + Mathf.Clamp(turned, -60, 60) * 0.7f, 0);
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            float phase = stir + (i == 0 ? 0 : 0.6f), wide = Mathf.Lerp(0.035f, 0.13f, stirred);
            // Figures of eight just under the surface; when they are only let float, they hang a little deeper.
            var at = new Vector3(side * (0.235f + wide * Mathf.Sin(phase)), Mathf.Lerp(-0.14f, -0.06f, stirred) + 0.014f * Mathf.Sin(phase * 2), 0.43f + 0.6f * wide * Mathf.Cos(phase));
            var spot = new Vector3(eye.position.x, seat.y, eye.position.z) + body * at;
            hands[i].SetPositionAndRotation(spot, body * Quaternion.Euler(-4 + 8 * stirred * Mathf.Cos(phase), side * (-12 + 16 * Mathf.Sin(phase) * stirred), 180 + side * (10 + 24 * stirred * Mathf.Cos(phase))));
            if (Mathf.Abs(turned) < 105) camper.Held[i] = palms[i];
            float quick = dt > 0 ? (spot - were[i]).magnitude / dt : 0;
            were[i] = spot;
            if (ring > 0 || i != (Mathf.FloorToInt(soaked * 5) & 1)) continue;
            ring = Mathf.Lerp(1.3f, 0.2f, stirred) * Random.Range(0.8f, 1.2f);
            Spring.Ring(spot + body * Vector3.forward * 0.07f, Mathf.Clamp(0.22f + quick * 1.5f, 0.2f, 0.9f));
            if (stirred > 0.4f && Random.value < 0.45f) Voices.Play(drips, spot, 0.12f, 0.8f, 1.2f, 0.15f);
        }
        if ((breath += dt) > 4.6f) { breath = 0; Breathe(4); }
    }

    /// A long breath out, seen in the cold.
    void Breathe(int puffs)
    {
        if (!vapour) return;
        float seen = Mathf.Clamp01(Warmth.ColdAt(eye.position.y) * 1.2f);
        vapour.transform.SetPositionAndRotation(eye.TransformPoint(0, -0.12f, 0.3f), eye.rotation);
        for (int i = 0; i < puffs; i++)
            vapour.Emit(new ParticleSystem.EmitParams { startColor = new Color(0.9f, 0.92f, 0.95f, 0.16f * seen), velocity = eye.forward * Random.Range(0.2f, 0.55f), applyShapeToPosition = true }, 1);
    }

    void Splash(float force)
    {
        var at = new Vector3(eye.position.x, seat.y, eye.position.z) + Quaternion.Euler(0, Basins.Facing, 0) * new Vector3(Random.Range(-0.2f, 0.2f), 0, 0.3f);
        Voices.Play(plops, at, 0.4f * force, 1.5f, 0.75f, 0.1f);
        for (int i = 0; i < 5; i++) Spring.Ring(at + new Vector3(Random.Range(-0.35f, 0.35f), 0, Random.Range(-0.35f, 0.35f)), force);
        if (life) life.Get<Rings>().Spray(at + Vector3.up * 0.03f, (int)(4 * force));
    }

    /// Water runs off the clothes.
    void Run(int drops)
    {
        if (!life) return;
        var p = eye.position + transform.rotation * new Vector3(Random.Range(-0.3f, 0.3f), -0.45f, Random.Range(0.2f, 0.45f));
        for (int i = 0; i < drops; i++) life.Get<Rings>().Spray(p, 1);
        if (Random.value < 0.6f) Voices.Play(drips, p + Vector3.down, 0.3f, 1.2f, 1.25f, 0.15f);
        if (!float.IsNaN(Basins.Level(new Vector3(p.x, seat.y, p.z)))) Spring.Ring(p, 0.35f);
    }

    /// Dark, shining sleeves that drip and steam until they are dry.
    void Dry(float dt)
    {
        float wet = Warmth.Wet;
        if (wet == 0 && dried == 0) return;
        if (act == Act.None && wet > 0)
        {
            if ((drip -= dt) < 0) { drip = Mathf.Lerp(2.5f, 0.12f, wet * wet); if (wet > 0.3f) Run(1); }
            if (vapour && (high -= dt) < 0)
            {
                high = 0.3f;
                vapour.transform.position = eye.position + transform.rotation * new Vector3(Random.Range(-0.35f, 0.35f), -0.5f, 0.45f);
                vapour.Emit(new ParticleSystem.EmitParams { startColor = new Color(0.9f, 0.92f, 0.95f, 0.1f * wet * Warmth.ColdAt(eye.position.y)), velocity = Vector3.up * 0.35f, applyShapeToPosition = true }, 1);
            }
        }
        if ((look -= dt) > 0) return;
        look = 0.25f;
        dried = wet;
        sleeves ??= FindObjectsByType<Arm>(FindObjectsInactive.Include).SelectMany(a => a.GetComponentsInChildren<SkinnedMeshRenderer>(true)).ToArray();
        foreach (var r in sleeves)
        {
            if (!r) continue;
            r.GetPropertyBlock(block);
            bool skin = r.name == "skin";
            float k = Mathf.Sqrt(wet);
            if (skin) block.SetFloat("_SmoothnessRemapMin", 0.55f * k);
            else
            {
                block.SetColor("_BaseColor", r.sharedMaterial.GetColor("_BaseColor") * Mathf.Lerp(1, 0.4f, k));
                block.SetFloat("_Smoothness", Mathf.Lerp(r.sharedMaterial.GetFloat("_Smoothness"), 0.72f, k));
            }
            r.SetPropertyBlock(block);
        }
    }
}
