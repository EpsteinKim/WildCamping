using System;
using System.Collections.Generic;
using UnityEngine;

/// Skeleton driven from code. Everything is in the animal's own space (metres, +z ahead, +y up):
/// a joint's turn is how far it has rotated from the rest pose, so no bone's own axes matter.
public class Rig : MonoBehaviour
{
    [Serializable] public class Pose { public string name; public Quaternion[] turn; public Vector3 move; }

    public Transform[] bones;      // parents come before their children
    public int[] parents;
    public Vector3[] at;           // rest position of each joint
    public Quaternion[] rest;      // rest rotation of each bone
    public Pose[] poses;

    /// Where the joints are in the pose being built.
    [NonSerialized] public Vector3[] now;
    [NonSerialized] public Quaternion[] turn;
    /// How much further from its parent than at rest a joint stands. Apply does not write it: whoever sets it moves the bone to `now` afterwards.
    [NonSerialized] public float[] longer;
    /// Moves the joints that have no parent, and with them the whole body.
    [NonSerialized] public Vector3 shift;

    readonly Dictionary<string, int> index = new();
    Quaternion hold;
    Quaternion[] back;

    public int this[string name] => index[name];
    public bool Has(string name) => index.ContainsKey(name);

    public void Begin()
    {
        now = new Vector3[bones.Length];
        turn = new Quaternion[bones.Length];
        back = new Quaternion[bones.Length];
        longer = new float[bones.Length]; Array.Fill(longer, 1);
        for (int i = 0; i < bones.Length; i++) { index[bones[i].name] = i; back[i] = Quaternion.Inverse(rest[i]); }
        hold = Quaternion.Inverse(transform.rotation) * bones[0].parent.rotation;
        Clear();
    }

    public Pose Find(string name) => Array.Find(poses, p => p.name == name);

    public void Clear()
    {
        shift = Vector3.zero;
        for (int i = 0; i < turn.Length; i++) { turn[i] = Quaternion.identity; now[i] = at[i]; }
    }

    /// Turns joint i by `by` about its own place, on top of what its parent does.
    public void Set(int i, Quaternion by)
    {
        int p = parents[i];
        turn[i] = p < 0 ? by : turn[p] * by;
        Place(i);
    }

    /// Turns joint i to a rotation counted from the rest pose, whatever its parent does.
    public void SetAll(int i, Quaternion to) { turn[i] = to; Place(i); }

    void Place(int i)
    {
        int p = parents[i];
        now[i] = p < 0 ? at[i] + shift : now[p] + turn[p] * (at[i] - at[p]) * longer[i];
    }

    public Vector3 World(int i, Vector3 restPoint) => transform.TransformPoint(now[i] + turn[i] * (restPoint - at[i]));

    public void Apply()
    {
        for (int i = 0; i < bones.Length; i++)
        {
            int p = parents[i];
            var full = turn[i] * rest[i];
            if (p >= 0) bones[i].localRotation = back[p] * Quaternion.Inverse(turn[p]) * full;
            else bones[i].SetLocalPositionAndRotation(bones[i].parent.InverseTransformPoint(transform.TransformPoint(now[i])), Quaternion.Inverse(hold) * full);
        }
    }

    readonly Vector3[] chain = new Vector3[4];

    /// Bends a three-part leg (joints a, b, c) so that the far end of c, at `end` in the rest pose, reaches `goal`.
    /// The rest bend is kept; returns how far the goal was out of reach.
    public float Reach(int a, int b, int c, Vector3 end, Vector3 goal, Quaternion body)
    {
        float la = (at[b] - at[a]).magnitude, lb = (at[c] - at[b]).magnitude, lc = (end - at[c]).magnitude, all = (la + lb + lc) * 0.995f;
        var hip = now[a];
        var way = goal - hip;
        float over = way.magnitude - all;
        if (over > 0) goal = hip + way.normalized * all;
        var swing = Quaternion.FromToRotation(body * (end - at[a]), goal - hip) * body;
        chain[0] = hip; chain[1] = hip + swing * (at[b] - at[a]); chain[2] = hip + swing * (at[c] - at[a]); chain[3] = goal;
        for (int pass = 0; pass < 8; pass++)
        {
            chain[3] = goal;
            chain[2] = goal + (chain[2] - goal).normalized * lc;
            chain[1] = chain[2] + (chain[1] - chain[2]).normalized * lb;
            chain[1] = hip + (chain[1] - hip).normalized * la;
            chain[2] = chain[1] + (chain[2] - chain[1]).normalized * lb;
            chain[3] = chain[2] + (goal - chain[2]).normalized * lc;
        }
        // The lower joint folds only the way it is bent at rest: found on the wrong side of the straight line, it goes to the mirrored place, as far from both its ends. A fore knee bent backwards and she ran on her elbows.
        static Vector3 Off(Vector3 from, Vector3 joint, Vector3 to) => Vector3.ProjectOnPlane(joint - from, (to - from).normalized);
        var bent = Off(chain[1], chain[2], chain[3]);
        if (Vector3.Dot(bent, Quaternion.FromToRotation(end - at[b], chain[3] - chain[1]) * Off(at[b], at[c], end)) < 0) chain[2] -= 2 * bent;
        SetAll(a, Quaternion.FromToRotation(swing * (at[b] - at[a]), chain[1] - chain[0]) * swing);
        SetAll(b, Quaternion.FromToRotation(swing * (at[c] - at[b]), chain[2] - chain[1]) * swing);
        SetAll(c, Quaternion.FromToRotation(swing * (end - at[c]), chain[3] - chain[2]) * swing);
        return Mathf.Max(0, over);
    }
}
