using UnityEngine;

/// Chest, collar bones and shoulders: the one thing both arms hang on. The body moves it (breath, step, the wind-up of a cast, a pull on the line, a head that turns first),
/// and then it goes with the hands: a collar bone gives before an elbow stretches, the chest turns and leans for what is left.
/// Everything here is seen from the eye and turned with it about the vertical: x right, y up, z ahead.
/// How far the chest turns in a cast and a walk is from motion capture (CMU 79_35, 07_01, 35_01; Tools/hands/trunk.py). There it goes 40 degrees round, the head half of it with it;
/// the player's eyes stay on the water, so ours has the other half. The collar bones are fixed in those clips: theirs are the textbook's, some 5 cm of give at the shoulder.
public class Trunk
{
    /// So near to its shoulder a hand is at ease, the elbow well bent; further out the shoulder comes along.
    public const float Ease = 0.47f;
    const float Collar = 0.05f, Wound = 28, MostTurn = 26, MostLean = 0.09f, Behind = 13;
    static readonly Vector3 pivot = new(0, 0, -0.1f); // the spine, behind the middle between the shoulders

    float turn, turnSpeed, lean, leanSpeed, tilt, tiltSpeed, faced = float.NaN, late, clock;
    readonly Vector3[] collar = new Vector3[2], collarSpeed = new Vector3[2];

    /// Degrees the chest is turned to the right of the eyes, and metres the shoulders lean ahead.
    public float Turn => turn;
    public float Lean => lean;

    /// `rest`: a shoulder with nobody pulling at it. Only the chest: the collar bone is added by Shoulder.
    Vector3 OnChest(Vector3 rest, int side)
    {
        var from = Quaternion.Euler(0, turn, 0) * (new Vector3(side * 0.21f, 0, 0) - pivot) + pivot - new Vector3(side * 0.21f, 0, 0);
        return rest + from + new Vector3(0, -side * 0.21f * Mathf.Sin(tilt * Mathf.Deg2Rad) - 0.5f * Mathf.Abs(lean) * Mathf.Abs(lean) / 0.45f, lean);
    }

    public Vector3 Shoulder(Vector3 rest, int side) => OnChest(rest, side) + collar[side < 0 ? 0 : 1];

    /// `yaw`: where the eyes look. `drawn`: the arm drawn back for a cast, 0 to 1. `pull`: a fish on the line, 0 to 1. `walking` and `stride` as in Angler. `wrists`: where the hands were last, or null for one that hangs.
    public void Step(float dt, float yaw, float drawn, float pull, float walking, float stride, Vector3 restLeft, Vector3 restRight, Vector3? leftWrist, Vector3? rightWrist)
    {
        if (dt <= 0) return;
        clock += dt;
        // The head turns first and the chest comes after it.
        if (float.IsNaN(faced)) faced = yaw;
        late = Mathf.Clamp((late - Mathf.DeltaAngle(faced, yaw)) * Mathf.Exp(-6 * dt), -Behind, Behind);
        faced = yaw;

        float Drift(float seed) => Mathf.PerlinNoise(clock * 0.23f, seed) - 0.5f;
        // Round to the rod's side as it is drawn back; let go, the chest is off at once and the arm after it. Against a fish the shoulder over the rod comes ahead, and its elbow has room to bend: with the arm all but straight the forearm stood under the hand like a post.
        float round = Wound * drawn - 16 * pull + 3 * Drift(61) + 4.5f * Mathf.Min(1, walking) * Mathf.Sin((stride - 0.5f) * Mathf.PI);
        // Back from a pull, forward with the hands.
        float ahead = -0.045f * pull - 0.02f * drawn + 0.012f * Drift(62) + 0.01f * Mathf.Min(1, walking);
        float dips = 4 * drawn + 1.6f * Drift(63) + 1.7f * Mathf.Min(1, walking) * Mathf.Cos(stride * Mathf.PI) + 0.12f * turn;

        // What each hand lacks: the collar bone gives first.
        float turns = 0, leans = 0;
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            var give = Vector3.zero;
            if ((i == 0 ? leftWrist : rightWrist) is { } wrist)
            {
                var way = wrist - OnChest(i == 0 ? restLeft : restRight, side);
                float far = way.magnitude, lacks = far - Ease;
                way /= Mathf.Max(far, 0.01f);
                give = way * (lacks > 0 ? Collar * (1 - Mathf.Exp(-lacks / Collar)) : Mathf.Max(-0.03f, 0.3f * lacks)); // a hand at the chest pushes the shoulder back
                give.y += 0.03f * Mathf.InverseLerp(-0.1f, 0.35f, way.y * far); // a raised arm lifts it
                float more = Mathf.Max(0, lacks - Collar * 0.6f);
                turns -= side * more * way.z;
                leans += more * way.z / 2;
            }
            Spring(ref collar[i], ref collarSpeed[i], give + Vector3.up * (0.003f * Mathf.Sin(clock * 1.5f)), 16, dt);
        }
        round = Mathf.Clamp(round + turns / 0.42f * Mathf.Rad2Deg, -MostTurn, MostTurn);
        ahead = Mathf.Clamp(ahead + leans, -MostLean, MostLean);
        float quick = Mathf.Lerp(9, 28, Mathf.Clamp01(Mathf.Abs(round - turn) / 16)); // a small shift is slow, the unwinding of a cast is not
        Spring(ref turn, ref turnSpeed, round + late, quick, dt);
        Spring(ref lean, ref leanSpeed, ahead, 10, dt);
        Spring(ref tilt, ref tiltSpeed, dips, 9, dt);
    }

    static void Spring(ref float at, ref float speed, float to, float quick, float dt)
    {
        // Exact for a critically damped spring, whatever the frame.
        float off = at - to, move = (speed + quick * off) * dt, fades = Mathf.Exp(-quick * dt);
        (at, speed) = (to + (off + move) * fades, (speed - quick * move) * fades);
    }

    public static void Spring(ref Vector3 at, ref Vector3 speed, Vector3 to, float quick, float dt)
    {
        Vector3 off = at - to, move = (speed + quick * off) * dt;
        float fades = Mathf.Exp(-quick * dt);
        (at, speed) = (to + (off + move) * fades, (speed - quick * move) * fades);
    }
}
