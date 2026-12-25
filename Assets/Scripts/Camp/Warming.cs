using UnityEngine;

/// Sitting by the fire when it is cold, the free hands are held out to it, rubbed, and sink to the lap again for a while.
public class Warming
{
    const float First = 1.2f, Up = 1.1f, Rubs = 8, Rubbed = 11, Sinks = 17, Down = 18.2f, Again = 34;

    readonly Transform[] on = new Transform[2];
    readonly HandHold[] holds = new HandHold[2];
    float t;

    /// `may`: one sits, the hands are free and it is cold.
    public void Tick(float dt, bool may, Transform eye, Campfire fire, HandHold[] held)
    {
        Out = false;
        if (!may) { t = 0; return; }
        t += dt;
        if (t > Again) t = First;
        float up = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(First, First + Up, t)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Sinks, Down, t)));
        if (up <= 0) return;
        Out = true;
        float close = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Rubs, Rubs + 0.8f, t)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Rubbed, Rubbed + 0.8f, t)));
        var to = fire.transform.position - eye.position;
        var ahead = Quaternion.LookRotation(Vector3.ProjectOnPlane(to, Vector3.up));
        for (int i = 0; i < 2; i++)
        {
            int side = i * 2 - 1;
            if (!on[i])
            {
                on[i] = new GameObject("Warm hand").transform;
                holds[i] = new HandHold(on[i], Vector3.zero, Vector3.forward) { Empty = true };
            }
            float slow = t * 0.55f + i * 1.7f;
            // Palms to the glow, the fingers up; then flat on each other, one sliding up as the other goes down.
            Vector3 open = new(side * 0.125f + 0.008f * Mathf.Sin(slow), -0.3f + 0.01f * Mathf.Sin(slow * 1.3f), 0.45f + 0.014f * Mathf.Sin(slow * 0.8f + 1));
            Vector3 fingers = new(-side * 0.1f, 0.8f, 0.6f + 0.06f * Mathf.Sin(slow)), palm = new(-side * 0.12f, -0.6f, 0.8f);
            Vector3 along = new(0, 0.62f, 0.78f), shut = new Vector3(0, -0.29f, 0.4f) + along * (side * 0.022f * Mathf.Sin(t * 13) * close);
            on[i].SetPositionAndRotation(eye.position + ahead * Vector3.Lerp(open, shut, close), ahead * Quaternion.Slerp(Quaternion.LookRotation(fingers, palm), Quaternion.LookRotation(along, new Vector3(-side, 0, 0)), close));
            var pose = holds[i].Pose(side);
            pose.Thumb = Vector3.Slerp(new Vector3(0.62f, -0.34f, 0.71f), new Vector3(0.42f, -0.1f, 0.9f), close);
            for (int f = 1; f < 5; f++)
            {
                float stirs = Mathf.PerlinNoise(t * 0.45f, f * 3.1f + i * 7) - 0.3f;
                pose.Splay[f] = Mathf.Lerp(3.5f * (f - 2), 0, close);
                (pose.Bend[f, 0], pose.Bend[f, 1], pose.Bend[f, 2]) = (Mathf.Lerp(5 + 2 * f + 10 * stirs, 1, close), Mathf.Lerp(9 + 2 * f + 12 * stirs, 3, close), Mathf.Lerp(6 + 6 * stirs, 2, close));
            }
            holds[i].Closed = up;
            held[i] ??= holds[i];
        }
    }

    /// The hands are at the glow (Warmth.Glow).
    public bool Out { get; private set; }

    /// From when on the rod is away: before the hands come up, and as long as they are here.
    public bool Here => t > 0.3f;
}
