using UnityEngine;

/// Fat or resin melted in the flask's cup at the edge of the coals (Tools/handoff/making-hands.md 2 and 3): kneeling, the left hand steadies the cup with a stick at its rim, the right drops the pieces in and stirs with a twig;
/// clear at last, it is taken off with a fold of cloth and tilted to the eye.
public class Melting : Handwork
{
    const float Out = 0.33f, Rim = 0.0585f, Feet = 0.98f, High = 0.4f, Back = 0.3f; // m: the cup from the fire's middle; its rim; the feet from there; the eyes over the cup and behind it
    // The coals of the hearth's own heap reach to 0.32 m on some sides, and with the raked bed at 0.16 its too: nearer to them they stand up through the bottom of the cup. So red ones come to it, on both sides.
    const float Rakes = 0.12f, Piece = 0.8f, Red = 0.155f, Small = 0.6f;
    static readonly int BrothId = Shader.PropertyToID("_Broth"), BoilId = Shader.PropertyToID("_Boil");
    static readonly float[] turns = { 0, 25, -25, 50, -50, 75, -75, 100, -100 };

    readonly bool resin;
    readonly Walker walker;
    readonly CharacterController body;
    readonly Transform self, cup, stick, twig, carry, cloth;
    readonly Transform[] bits = new Transform[3];
    readonly Renderer[] embers;
    readonly Renderer liquid;
    readonly HandHold onStick, onTwig, onBit, onCloth;
    readonly MaterialPropertyBlock block = new();
    readonly Vector3 from, to, at, inward; // the feet, where the cup stands, and level towards the fire
    readonly Vector3 stands;
    readonly float walks;
    float gone, down, shown = -1;

    public static bool Can(Making making, Camper camper) => camper.fire.Sim.Lit && !camper.Seated && making.GetComponent<Flask>() is { cup: not null };

    public Melting(Making making, Camper camper, bool resin) : base(making, camper)
    {
        (this.resin, self, walker, body) = (resin, making.transform, making.GetComponent<Walker>(), making.GetComponent<CharacterController>());
        Vector3 fire = camper.fire.transform.position;
        from = self.position;
        var side = Vector3.ProjectOnPlane(from - fire, Vector3.up).normalized;
        float Ground(Vector3 p) => camper.ground.SampleHeight(p) + camper.ground.transform.position.y;
        // The nearest side of the fire where one can kneel and nothing stands in the way there.
        var best = side;
        bool Free(Vector3 way)
        {
            var feet = fire + way * Feet; feet.y = Ground(feet);
            var go = feet - from; go.y = 0;
            foreach (var hit in Physics.OverlapCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.3f, 0.2f, ~0, QueryTriggerInteraction.Ignore)) if (hit is not TerrainCollider && hit.transform != self && !hit.transform.IsChildOf(camper.fire.transform)) return false;
            foreach (var hit in Physics.SphereCastAll(from + Vector3.up * 0.45f, 0.2f, go.normalized, go.magnitude, ~0, QueryTriggerInteraction.Ignore)) if (hit.collider is not TerrainCollider && hit.transform != self && !hit.transform.IsChildOf(camper.fire.transform)) return false;
            var near = from + go * Mathf.Clamp01(Vector3.Dot(fire - from, go) / Mathf.Max(go.sqrMagnitude, 1e-4f)) - fire; near.y = 0;
            return near.magnitude > Feet * 0.9f;
        }
        foreach (float turn in turns) if (Free(Quaternion.Euler(0, turn, 0) * side)) { best = Quaternion.Euler(0, turn, 0) * side; break; }
        inward = -best;
        (to, at) = (fire + best * Feet, fire + best * Out + Vector3.up * 0.021f); // on the ash of the hearth (Campfire.Clear)
        to.y = Ground(to);
        walks = Mathf.Clamp(Vector3.ProjectOnPlane(to - from, Vector3.up).magnitude / 1.3f, 0.4f, 2.4f);
        stands = Vector3.up * Camper.Standing;
        walker.Seated = true;
        body.enabled = false;

        var flask = making.GetComponent<Flask>();
        cup = Object.Instantiate(flask.cup, root);
        cup.gameObject.SetActive(true);
        cup.SetPositionAndRotation(at, Quaternion.LookRotation(inward));
        foreach (var r in cup.GetComponentsInChildren<Renderer>(true)) if (r.name == flask.tea.name && r.sharedMaterial == flask.tea.sharedMaterial) liquid = r;
        Bounce.By(cup);
        for (int which = -1; which < 2; which += 2)
        {
            var red = Object.Instantiate(camper.fire.rakedShape, root).transform;
            red.name = "Embers beside the cup";
            red.localScale = Vector3.one * Small;
            red.SetPositionAndRotation(By(which * Red * 0.8f, 0.004f, Red * 0.6f), Quaternion.Euler(0, 100 * which, 0));
        }
        embers = System.Array.FindAll(root.GetComponentsInChildren<Renderer>(), r => r.sharedMaterial == camper.fire.rakedShape.GetComponentInChildren<Renderer>().sharedMaterial);
        var bark = Skin(new Color(0.27f, 0.2f, 0.14f), 0.1f);
        stick = Part("Stick at the cup", Rod(0.2f, 0.0042f, 3), bark);
        twig = Part("Stirring twig", Rod(0.19f, 0.0036f, 8), bark);
        carry = new GameObject("Piece in the fingers").transform; carry.SetParent(root, false);
        var stuff = resin ? Skin(new Color(0.72f, 0.5f, 0.2f), 0.55f) : Skin(new Color(0.82f, 0.62f, 0.52f), 0.4f);
        for (int i = 0; i < 3; i++) bits[i] = Part(resin ? "Lump of resin" : "Piece of fat", Lump(0.0095f + 0.0012f * i, i), stuff);
        cloth = Part("Fold of cloth", Fold(), Skin(new Color(0.36f, 0.33f, 0.29f), 0.05f));
        // Twig and stick lean over towards the fire and the thumb lies on the near side: so the wrists hardly bend (Tools/hands/twig_hold.py).
        onStick = HandHold.Pinch(stick, Vector3.zero, Vector3.forward, new Vector3(-0.5f, -0.87f, 0));
        onTwig = HandHold.Pinch(twig, Vector3.zero, Vector3.forward, new Vector3(0.5f, -0.87f, 0));
        onBit = HandHold.Pinch(carry, Vector3.zero, Vector3.forward, new Vector3(0.5f, -0.87f, 0));
        onCloth = new HandHold(cloth, Vector3.zero, new Vector3(0, 0.98f, -0.17f), new Vector3(0.87f, 0, -0.5f), 0.045f, 0.03f);
        (onStick.Elbow, onTwig.Elbow, onBit.Elbow, onCloth.Elbow) = (Beside(-1), Beside(1), Beside(1), Beside(1));
        Pour(0, 0, 0);
        Sticks(0, 0, default);
        foreach (var bit in bits) bit.gameObject.SetActive(false);
        cloth.gameObject.SetActive(false);
    }

    Vector3 Right => Vector3.Cross(Vector3.up, inward);
    /// From the wrist: the elbow out to its side, towards the kneeling body, over the stones of the hearth.
    Vector3 Beside(int side) => Right * (side * 0.5f) - inward * 0.8f;
    Vector3 By(float right, float up, float ahead) => at + Right * right + Vector3.up * up + inward * ahead;
    Vector3 Home(int side) => eye.position + Right * (side * 0.27f) + Vector3.down * 0.42f - inward * 0.05f; // below the view

    /// The feet go there, then the knees bend; the eyes are on the cup from the first step.
    public override bool Comes(float dt)
    {
        gone += dt;
        self.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, gone / walks));
        Kneel(Ease(walks - 0.4f, walks + 0.5f, gone));
        walker.Toward(By(0, 0.03f, 0.03f) - eye.position, 1 - Mathf.Exp(-4.5f * dt));
        Coals(dt);
        return gone > walks + 0.5f;
    }

    void Kneel(float how)
    {
        down = how;
        eye.localPosition = Vector3.Lerp(stands, self.InverseTransformPoint(By(0, High, -Back)), how);
    }

    void Coals(float dt)
    {
        camper.fire.Rake(camper.fire.transform.position - inward * Rakes, 0, dt);
        camper.fire.Ember(embers);
        var middle = By(0, 0.03f, 0);
        camper.fire.Show(middle, embers[^1].transform.position, false, 1900); // from the side of the red ones
    }

    public override void Show(float dt, float t, float length)
    {
        Kneel(1);
        Coals(dt);
        float drops = Mathf.Min(3 * Piece, 0.35f * length), one = drops / 3, k = Mathf.Clamp01((t - drops * 0.6f) / (length - drops * 0.6f));
        float melted = Ease(0.05f, 0.85f, k);
        int i = Mathf.Min(2, (int)(t / one));
        for (int b = 0; b < 3; b++)
        {
            float q = t / one - b; // 0 to 1 while the hand is at this piece
            if (q < 0) continue;
            var bit = bits[b];
            if (!bit.gameObject.activeSelf) bit.gameObject.SetActive(true);
            float fall = Mathf.InverseLerp(0.58f, 0.7f, q), a = b * 2.1f + 0.5f;
            var above = By(0.006f, Rim + 0.045f, 0);
            float level = Mathf.Max(0.012f + 0.006f * b, Level(melted) - 0.002f);
            var lies = cup.TransformPoint(Mathf.Cos(a + 2.2f * k) * 0.013f, level, Mathf.Sin(a + 2.2f * k) * 0.013f);
            bit.position = q < 0.58f ? Vector3.Lerp(Home(1), above, Ease(0, 0.5f, q)) : Vector3.Lerp(above, lies, fall * fall);
            bit.rotation = Quaternion.Euler(40 * b, 110 * b + 60 * k, 25 * b);
            bit.localScale = Vector3.one * Mathf.Lerp(1, resin ? 0.15f : 0.35f, melted); // what is left of fat are small bits
        }
        float hand = t / one - i;
        bool feeding = t < drops;
        if (feeding)
        {
            carry.SetPositionAndRotation(Vector3.Lerp(Home(1), By(0.006f, Rim + 0.045f, 0), Ease(0, 0.5f, hand) * (1 - Ease(0.68f, 1, hand))) + Vector3.up * 0.006f, Quaternion.LookRotation(Vector3.down * 0.87f - inward * 0.43f - Right * 0.25f, inward));
            camper.Held[1] = onBit;
        }
        // Fat is scraped along the wall and turned over, 1.3 s a round, and circled slowly once it runs. In resin the twig goes from the middle to the rim and back, some 2.3 s.
        float s = t - drops, round = s * 2 * Mathf.PI / (resin ? 2.3f : Mathf.Lerp(1.3f, 1.9f, k)), wide = resin ? 0.004f + 0.015f * Mathf.SmoothStep(0, 1, 0.5f - 0.5f * Mathf.Cos(round)) : 0.017f;
        float turn = resin ? 0.6f + 0.5f * Mathf.Floor(round / (2 * Mathf.PI)) : -round;
        var tip = new Vector3(Mathf.Cos(turn) * wide, 0.009f + (resin ? 0 : 0.016f * (1 - k) * Mathf.Max(0, Mathf.Sin(round))), Mathf.Sin(turn) * wide);
        tip += Vector3.up * (0.075f * Ease(length - 0.9f, length - 0.45f, t)); // lifted out, to see what runs off it
        Sticks(Ease(0, 0.6f, t), Ease(drops - 0.05f, drops + 0.5f, t), tip);
        camper.Held[0] = onStick;
        if (!feeding) camper.Held[1] = onTwig;
        camper.Wisp(By(0, Rim, 0), Ease(0.25f, 0.8f, k));
        Pour(melted, resin ? Mathf.Lerp(0.15f, 0.75f, k) : 0.35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k * 1.1f)), k);
    }

    static float Level(float melted) => Mathf.Lerp(0.005f, 0.031f, melted);

    /// The stick at the rim and the twig in the cup, each `there` far on its way up from below the view.
    void Sticks(float left, float right, Vector3 tip)
    {
        void Set(Transform rod, Vector3 end, Vector3 up, float held, int side, float there)
        {
            up.Normalize();
            var hand = Vector3.Lerp(Home(side), end + up * held, there);
            rod.SetPositionAndRotation(hand, Quaternion.LookRotation(-up, inward));
        }
        Set(stick, By(-0.041f, 0.047f, 0.008f), -Right * 0.34f + inward * 0.5f + Vector3.up * 0.8f, StickHeld, -1, left);
        Set(twig, By(tip.x, tip.y, tip.z), Right * 0.29f + inward * 0.45f + Vector3.up * 0.84f - Right * (tip.x * 6) - inward * (tip.z * 6), TwigHeld, 1, right);
    }
    const float StickHeld = 0.13f, TwigHeld = 0.135f; // m from the tip to the fingers: 5 to 8 cm from the cup

    /// Cloudy, then clear and yellow; resin brown and foaming.
    void Pour(float melted, float boil, float k)
    {
        bool any = melted > 0.02f;
        if (liquid.gameObject.activeSelf != any) liquid.gameObject.SetActive(any);
        if (!any) return;
        liquid.transform.localPosition = Vector3.up * Level(melted);
        liquid.transform.localScale = Vector3.one * Mathf.Lerp(0.0265f, 0.0305f, melted);
        if (Mathf.Abs(k - shown) < 0.02f && k < 1) return;
        shown = k;
        block.SetVector(BrothId, resin ? Color.Lerp(new Color(0.5f, 0.33f, 0.14f, 0.7f), new Color(0.3f, 0.14f, 0.045f, 0.95f), k) : Color.Lerp(new Color(0.68f, 0.6f, 0.48f, 0.9f), new Color(0.8f, 0.58f, 0.2f, 0.6f), k));
        block.SetVector(BoilId, new Vector4(boil, resin ? 0 : 0.8f, 0));
        liquid.SetPropertyBlock(block);
    }

    /// Twig and stick go away; the cup is taken with the cloth, brought nearer and tilted to the eye, and carried off.
    public override bool After(float dt, float t)
    {
        Kneel(1);
        Coals(dt);
        float take = 1.05f, up = 1.7f, off = 2.7f, end = 3.15f;
        Sticks(1 - Ease(0.35f, 0.9f, t), 1 - Ease(0, 0.42f, t), new Vector3(0.004f, 0.085f, 0));
        if (t < 0.9f) camper.Held[0] = onStick;
        if (t < 0.42f) { camper.Held[1] = onTwig; return true; }
        if (!cloth.gameObject.activeSelf) cloth.gameObject.SetActive(true);
        var level = Quaternion.LookRotation(inward);
        float raised = Ease(take + 0.1f, up, t), away = Ease(off, end, t);
        if (t > take)
        {
            var near = Vector3.Lerp(at, eye.position + inward * 0.21f - Vector3.up * 0.25f, raised);
            cup.SetPositionAndRotation(Vector3.Lerp(near, Home(1), away), level * Quaternion.Euler(-26 * raised * (1 - away), 0, 0));
            foreach (var bit in bits) bit.gameObject.SetActive(false);
        }
        camper.Wisp(cup.TransformPoint(0, Rim, 0), 1 - away);
        var grip = cup.TransformPoint(0, 0.03f, 0);
        // Level in from the right, round the cup.
        var way = Vector3.Lerp(Vector3.Lerp(Home(1), grip + Right * 0.09f - inward * 0.03f, Ease(0.42f, 0.85f, t)), grip, Ease(0.8f, take, t));
        cloth.SetPositionAndRotation(way, cup.rotation);
        camper.Held[1] = onCloth;
        return t < end;
    }

    public override bool Leaves(float dt)
    {
        down = Mathf.MoveTowards(down, 0, dt / 0.7f);
        eye.localPosition = Vector3.Lerp(stands, self.InverseTransformPoint(By(0, High, -Back)), Mathf.SmoothStep(0, 1, down));
        if (down > 0) return true;
        walker.Seated = false;
        body.enabled = true;
        return false;
    }

    public override void Clear()
    {
        camper.fire.Rake(null, 0, 0);
        camper.Wisp(at, 0);
        base.Clear();
    }

    // --- shapes

    /// A twig along z, a little crooked, its tip at the length that Sticks reckons with and the other end behind the fingers.
    static Mesh Rod(float length, float thick, int seed)
    {
        float tip = seed == 3 ? StickHeld : TwigHeld;
        var path = new Vector3[15];
        for (int i = 0; i < path.Length; i++) { float k = i / 14f, off = Mathf.Sin(Mathf.PI * k); path[i] = new Vector3(0.0035f * off * Mathf.Sin(k * 7 + seed), 0.003f * off * Mathf.Sin(k * 5 + seed * 2), tip - length * (1 - k)); }
        return Tube.Along(path, k => thick * (1.12f - 0.25f * k + 0.09f * Mathf.Sin(k * 31 + seed)), 7);
    }

    /// A lump with flats, no two alike.
    internal static Mesh Lump(float size, int seed)
    {
        var path = new Vector3[7];
        for (int i = 0; i < 7; i++) { float k = i / 6f; path[i] = new Vector3(0.18f * size * Mathf.Sin(k * 6 + seed), 0.15f * size * Mathf.Sin(k * 9 + seed * 2), (k * 2 - 1) * size); }
        return Tube.Along(path, k => size * (0.28f + 0.75f * Mathf.Sqrt(Mathf.Max(0, 1 - (2 * k - 1) * (2 * k - 1)))) * (1 + 0.14f * Mathf.Sin(k * 17 + seed * 3)), 8, 0.78f);
    }

    /// A cloth folded to a band as high as three fingers, open to the left: so it goes round the cup from the right.
    static Mesh Fold()
    {
        const int n = 26, high = 6;
        var (verts, tris) = (new System.Collections.Generic.List<Vector3>(), new System.Collections.Generic.List<int>());
        for (int side = 0; side < 2; side++) for (int i = 0; i <= n; i++) for (int j = 0; j <= high; j++)
        {
            float a = Mathf.Lerp(-118, 118, i / (float)n) * Mathf.Deg2Rad, h = j / (float)high - 0.5f, r = 0.0355f + h * 0.004f + side * (0.0045f + 0.0012f * Mathf.Sin(a * 9 + h * 4)) + 0.0006f * Mathf.Sin(a * 14);
            if (i == 0 || i == n || j == 0 || j == high) r = 0.0375f + h * 0.004f; // the two faces meet at the edge
            verts.Add(new Vector3(Mathf.Cos(a) * r, h * 0.034f + 0.0015f * Mathf.Sin(a * 5), Mathf.Sin(a) * r));
            if (i == n || j == high) continue;
            int p = side * (n + 1) * (high + 1) + i * (high + 1) + j, q = p + high + 1;
            tris.AddRange(side == 1 ? new[] { p, p + 1, q, q, p + 1, q + 1 } : new[] { p, q, p + 1, q, q + 1, p + 1 });
        }
        var mesh = new Mesh { name = "Fold", vertices = verts.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
