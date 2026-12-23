// The little of UnityEngine that FishingSim and FishingLine use, so that they run without Unity (run.sh).
using System;
namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = MathF.PI, Rad2Deg = 180 / PI, Deg2Rad = PI / 180;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + MathF.Sign(b - a) * d;
        public static float Abs(float v) => MathF.Abs(v);
        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static float Round(float v) => MathF.Round(v);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) => (t = Clamp01(t)) is var u ? Lerp(a, b, u * u * (3 - 2 * u)) : 0;
        public static float Exp(float v) => MathF.Exp(v);
        public static float Pow(float v, float p) => MathF.Pow(v, p);
        public static float Cos(float v) => MathF.Cos(v);
        public static float Repeat(float v, float l) => Clamp(v - MathF.Floor(v / l) * l, 0, l);
        public static float Sin(float v) => MathF.Sin(v);
        public static float Sqrt(float v) => MathF.Sqrt(v);
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) => (this.x, this.y) = (x, y);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public static Vector2 operator /(Vector2 a, float k) => new(a.x / k, a.y / k);
        public static Vector2 operator *(Vector2 a, float k) => new(a.x * k, a.y * k);
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);
        public static Vector3 zero => default;
        public static Vector3 one => new(1, 1, 1);
        public override string ToString() => $"({x:0.00}, {y:0.00}, {z:0.00})";
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 down => new(0, -1, 0);
        public static Vector3 forward => new(0, 0, 1);
        public static Vector3 right => new(1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized => magnitude is var m && m > 1e-5f ? this / m : zero;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => new(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && v == this;
        public override int GetHashCode() => 0;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 ClampMagnitude(Vector3 a, float m) => a.sqrMagnitude > m * m ? a.normalized * m : a;
        public static Vector3 Project(Vector3 a, Vector3 n) => n * (Dot(a, n) / n.sqrMagnitude);
        public static Vector3 ProjectOnPlane(Vector3 a, Vector3 n) => a - Project(a, n);
        public static Vector3 RotateTowards(Vector3 a, Vector3 b, float most, float _)
        {
            var (from, to) = (a.normalized, b.normalized);
            float angle = MathF.Acos(Mathf.Clamp(Dot(from, to), -1, 1));
            if (angle < 1e-4f) return b;
            var side = angle > 3.14f ? Cross(from, new Vector3(0, 1, 0.01f)).normalized : (to - from * Dot(from, to)).normalized;
            float by = Mathf.Min(most, angle);
            return (from * MathF.Cos(by) + side * MathF.Sin(by)) * a.magnitude;
        }
    }
    public struct Quaternion
    {
        float x, y, z, w;
        /// Only about the upright: all that is asked for.
        public static Quaternion Euler(float _, float yaw, float __) => new() { y = MathF.Sin(yaw * Mathf.Deg2Rad / 2), w = MathF.Cos(yaw * Mathf.Deg2Rad / 2) };
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); return u * (2 * Vector3.Dot(u, v)) + v * (q.w * q.w - u.sqrMagnitude) + Vector3.Cross(u, v) * (2 * q.w); }
    }
}

/// In place of the table of fish, which wants the weather and the moon: every kind fights as a plain one.
public static class Species
{
    public const string Old = "old", Taimen = "taimen";
    public static (Nature nature, float might, float pull) Of(string kind) => (Nature.Plain, 0, 15);
}
