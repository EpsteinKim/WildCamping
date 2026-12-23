using UnityEngine;

/// The line from the rod tip to the float: reel, drag, stretch and breaking load, plus the rope that gives it its shape.
/// Nylon weighs next to nothing, so the load is worked out between the two ends and the rope only follows them.
class FishingLine
{
    public const float Stiffness = 130, Shortest = 0.5f, Spool = 120; // N per unit of strain, m, m
    const int Passes = 12;

    public readonly Vector3[] Points = new Vector3[32], Before = new Vector3[32];
    public float Length = Shortest, Drag = 8, BreakingLoad = 20, Tension;
    public bool Broken;

    public float Strain => Tension / Stiffness;

    public FishingLine(Vector3 tip, Vector3 end) => Lay(tip, end);

    public void Lay(Vector3 tip, Vector3 end)
    {
        for (int i = 0; i < Points.Length; i++) Points[i] = Before[i] = Vector3.Lerp(tip, end, i / (Points.Length - 1f));
    }

    /// Pulls a body towards the rod tip. `leader` is the extra line between the float and the body.
    public void Pull(Vector3 tip, Vector3 position, ref Vector3 velocity, float mass, float leader, float h)
    {
        var toTip = tip - position;
        float distance = toTip.magnitude, length = Length + leader, k = Stiffness / length;
        if (Broken || distance < 1e-4f) return;
        toTip /= distance;
        // Solved for the end of the step, so a 12 g float on a stiff line cannot overshoot and blow up.
        float force = k * (distance - h * Vector3.Dot(velocity, toTip) - length) / (1 + k * h * h / mass);
        if (Length < Spool) force = Mathf.Min(force, Drag);
        if (force > 0) velocity += toTip * (force * h / mass);
    }

    /// Reads the load from how far the line is really stretched, lets the drag slip, and breaks it on overload.
    public void Load(float distance, float leader)
    {
        Tension = Broken ? 0 : Stiffness * Mathf.Max(0, distance / (Length + leader) - 1);
        if (Tension > Drag)
        {
            Length = Mathf.Clamp(distance / (1 + Drag / Stiffness) - leader, Length, Spool);
            Tension = Stiffness * Mathf.Max(0, distance / (Length + leader) - 1);
        }
        if (Tension <= BreakingLoad) return;
        Break();
    }

    /// It keeps the length it was stretched to and falls limp: drawn together in one step the rope was flung back through the angler's eye.
    public void Break() { Length *= 1 + Strain; Broken = true; Tension = 0; }

    public void Settle(Vector3 tip, Vector3 end, float water, float h)
    {
        int last = Points.Length - 1;
        float stretched = Length * (1 + Strain), piece = stretched / last;
        for (int i = 1; i <= last; i++)
        {
            float wet = Mathf.Clamp01((water - Points[i].y) / 0.02f + 0.5f); // gradual, or it shivers on the surface
            var v = (Points[i] - Before[i]) / h;
            v = (v + Vector3.up * (Mathf.Lerp(-9.81f, 2, wet) * h)) / (1 + Mathf.Lerp(1.5f, 20, wet) * h);
            Before[i] = Points[i];
            Points[i] += Vector3.ClampMagnitude(v, FishingSim.TopSpeed) * h;
        }
        Before[0] = Points[0];
        Points[0] = tip;
        if (!Broken) Points[last] = end;

        for (int pass = 0; pass < Passes; pass++)
            for (int i = 0; i < last; i++)
            {
                var gap = Points[i + 1] - Points[i];
                float size = gap.magnitude;
                if (size <= piece) continue;
                gap *= 1 - piece / size;
                bool fixedA = i == 0, fixedB = i + 1 == last && !Broken;
                if (fixedA && fixedB) continue;
                if (!fixedA) Points[i] += gap * (fixedB ? 1 : 0.5f);
                if (!fixedB) Points[i + 1] -= gap * (fixedA ? 1 : 0.5f);
            }

        // The passes leave a little too much length. Moving towards the straight chord always shortens the rope,
        // so this much of it guarantees the limit.
        if (Broken) Points[last] = tip + Vector3.ClampMagnitude(Points[last] - tip, stretched);
        float total = 0, chord = Vector3.Distance(tip, Points[last]);
        for (int i = 0; i < last; i++) total += Vector3.Distance(Points[i], Points[i + 1]);
        if (total <= stretched) return;
        float straighten = Mathf.Clamp01((total - stretched) / Mathf.Max(total - chord, 1e-6f));
        for (int i = 1; i < last; i++) Points[i] = Vector3.Lerp(Points[i], Vector3.Lerp(tip, Points[last], (float)i / last), straighten);
    }
}
