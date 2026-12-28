using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/// The rock around the tarn: peaks that water has cut, and above the water cliffs in tiers with ledges between them, clad with the scanned faces of the north wall.
public static class TarnRock
{
    const float L = Tarn.Level;

    static float Soft(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
    static float Noise(float x, float y, float seed) => Mathf.PerlinNoise(x + seed + 100, y + seed + 100);

    // ---------------------------------------------------------------- the peaks

    const int FX = -768, FZ = 1536, N = 513; // metres; a metre a sample. On the first land, which the noise goes by
    static readonly int PX = FX + (int)Land.North.x, PZ = FZ + (int)Land.North.y;

    /// Wears the old blunt teeth west and north of the tarn down to ridges and gullies, as Landscape.Valleys does with the mountains further off, which it runs into.
    public static void Peaks(TerrainData data, Vector3[] path)
    {
        int x0 = PX + (int)(Landscape.Size / 2), z0 = PZ + (int)(Landscape.Size / 2);
        var h = data.GetHeights(x0, z0, N, N);
        var free = new float[N, N];
        Parallel.For(0, N, j =>
        {
            for (int i = 0; i < N; i++)
            {
                var p = new Vector2(PX + i, PZ + j);
                float apart = 99;
                foreach (var s in path) if (Mathf.Abs(s.x - p.x) < 60 && Mathf.Abs(s.z - p.y) < 60) apart = Mathf.Min(apart, (new Vector2(s.x, s.z) - p).magnitude);
                // The climb has cut its own ground in the east, and in the west and south the mountain is worn already or leads to the hut.
                free[j, i] = Soft(28, 62, Tarn.Out(p)) * Soft(22, 50, apart) * Soft(FX + 472 + Land.North.x, FX + 433 + Land.North.x, p.x) * Soft(PX + 2, PX + 120, p.x) * Soft(PZ + 2, PZ + 90, p.y);
            }
        });
        Worn(h, free);
        // The rock behind the water was fitted to mountains that wear down together with the first land around them. On its piece the ground is theirs.
        if (Land.First != null)
        {
            var old = data.GetHeights(x0, z0, N, N);
            float Share(int j, int i) => Land.Northern(new Vector2(PX + i, PZ + j));
            Parallel.For(0, N, j =>
            {
                for (int i = 0; i < N; i++)
                {
                    int half = (int)Landscape.Size / 2, x = FX + i + half, z = FZ + j + half, last = Land.First.GetLength(0) - 1;
                    float There(int a, int b) => Land.First[Mathf.Min(b, last), Mathf.Min(a, last)];
                    float first = (There(x / 2, z / 2) + There((x + 1) / 2, z / 2) + There(x / 2, (z + 1) / 2) + There((x + 1) / 2, (z + 1) / 2)) / 4;
                    old[j, i] = Mathf.Lerp(first, old[j, i], Share(j, i));
                }
            });
            Worn(old, free);
            Parallel.For(0, N, j => { for (int i = 0; i < N; i++) h[j, i] = Mathf.Lerp(h[j, i], old[j, i], Share(j, i)); });
        }
        data.SetHeights(x0, z0, h);
        Snow(data, free);
    }

    static void Worn(float[,] h, float[,] free)
    {
        var wide = Landscape.Blur(h, 50);
        float[,] made = null;
        for (int cell = 8; cell >= 2; cell /= 2)
        {
            int m = (N - 1) / cell + 1;
            float[] y = new float[m * m], goal = new float[m * m], hold = new float[m * m], dip = new float[m * m], share = new float[m * m];
            for (int z = 0; z < m; z++)
                for (int x = 0; x < m; x++)
                {
                    int i = z * m + x;
                    float px = FX + x * cell, pz = FZ + z * cell, was = Up(h[z * cell, x * cell]), mass = Up(wide[z * cell, x * cell]);
                    share[i] = free[z * cell, x * cell];
                    goal[i] = mass + 70 + (Noise(px / 170, pz / 170, 3) - 0.5f) * 230 + (Noise(px / 60, pz / 60, 13) - 0.5f) * 70;
                    if (goal[i] > 1080) goal[i] = 1080 + (goal[i] - 1080) * 0.25f; // the summit stays the highest
                    hold[i] = Mathf.Lerp(0.9f, 1.75f, Noise(px / 140, pz / 140, 23)) * (0.7f + 0.6f * Noise(px / 37, pz / 37, 33));
                    dip[i] = px * 0.13f + pz * 0.06f + (Noise(px / 210, pz / 210, 43) - 0.5f) * 80;
                    if (made == null) y[i] = Mathf.Lerp(was, mass, share[i]);
                    else
                    {
                        int a = x / 2, b = z / 2, c = Mathf.Min(a + x % 2, made.GetLength(0) - 1), d = Mathf.Min(b + z % 2, made.GetLength(0) - 1);
                        y[i] = Mathf.Lerp(was, (made[b, a] + made[b, c] + made[d, a] + made[d, c]) / 4, share[i]);
                    }
                }
            Landscape.Drain(y, goal, hold, dip, share, m, cell, cell == 8 ? 90 : cell == 4 ? 24 : 10, 77 + cell);
            made = new float[m, m];
            for (int i = 0; i < y.Length; i++) made[i / m, i % m] = y[i];
        }
        int k = made.GetLength(0);
        Parallel.For(0, N, j =>
        {
            for (int i = 0; i < N; i++)
            {
                if (free[j, i] == 0) continue;
                int a = Mathf.Min(i / 2, k - 2), b = Mathf.Min(j / 2, k - 2);
                float u = i / 2f - a, v = j / 2f - b, y = Mathf.Lerp(Mathf.Lerp(made[b, a], made[b, a + 1], u), Mathf.Lerp(made[b + 1, a], made[b + 1, a + 1], u), v);
                y += Beds(new Vector2(PX + i, PZ + j), y) * 0.5f * free[j, i];
                h[j, i] = Mathf.Lerp(h[j, i], Down(y), free[j, i]);
            }
        });
    }

    public static float Up(float h) => h * Landscape.Height + Landscape.Bottom;
    public static float Down(float y) => (y - Landscape.Bottom) / Landscape.Height;

    /// What hard and soft beds and joints add to an even slope of rock, in metres: steps that stand out, ribs and notches.
    public static float Beds(Vector2 p, float y)
    {
        p -= Land.North;
        float bed = (y + p.x * 0.16f + p.y * 0.07f + (Noise(p.x / 23, p.y / 23, 80) - 0.5f) * 8) / 5.2f, f = bed - Mathf.Floor(bed);
        return (Soft(0.28f, 0.72f, f) - f) * 5.2f * 0.75f + (Noise(p.x / 11, p.y / 11, 30) - 0.5f) * 5 + (Noise(p.x / 4.3f, p.y / 4.3f, 50) - 0.5f) * 2;
    }

    /// Snow lies in the gullies and on what is not too steep; the rest is rock, with broken stone below the walls. As GroundBuilder has it for the other mountains.
    static void Snow(TerrainData data, float[,] free)
    {
        int res = data.alphamapResolution, per = (data.heightmapResolution - 1) / res, w = (N - 1) / per, x0 = (PX + (int)(Landscape.Size / 2)) / per, z0 = (PZ + (int)(Landscape.Size / 2)) / per;
        var h = data.GetHeights(PX + (int)(Landscape.Size / 2), PZ + (int)(Landscape.Size / 2), N, N);
        var smooth = Landscape.Blur(h, 34);
        var paint = data.GetAlphamaps(x0, z0, w, w);
        float a = Wind.Heading * Mathf.Deg2Rad;
        var wind = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        for (int j = 0; j < w; j++)
            for (int i = 0; i < w; i++)
            {
                int x = Mathf.Clamp(i * per + 1, 2, N - 3), z = Mathf.Clamp(j * per + 1, 2, N - 3);
                float mine = free[z, x];
                if (mine == 0) continue;
                float y = Up(h[z, x]), patch = Noise((FX + x) / 13f, (FZ + z) / 13f, 60);
                var rise = new Vector2(Up(h[z, x + 2]) - Up(h[z, x - 2]), Up(h[z + 2, x]) - Up(h[z - 2, x])) / 4;
                float slope = rise.magnitude, hollow = Up(smooth[z, x]) - y;
                var down = -rise / Mathf.Max(slope, 0.01f);
                float line = 590 + (patch - 0.5f) * 130 - Mathf.Clamp(hollow * 5, -110, 130) - down.y * 100 - Vector2.Dot(down, wind) * 45;
                float snow = Soft(line - 70, line + 130, y) * (1 - 0.88f * Soft(0.9f, 1.6f, slope - Mathf.Clamp(hollow * 0.02f, 0, 0.5f)));
                float scree = (1 - snow) * Soft(0.95f, 0.7f, slope) * 0.7f, rock = 1 - snow - scree, strata = Soft(0.25f, 0.75f, Noise((FX + x) / 37f, y / 14 + (FZ + z) / 60f, 70));
                for (int l = 0; l < paint.GetLength(2); l++)
                    paint[j, i, l] = Mathf.Lerp(paint[j, i, l], l switch { 2 => rock * (1 - strata), 3 => scree, 4 => snow, 5 => rock * strata, _ => 0 }, mine);
            }
        data.SetAlphamaps(x0, z0, paint);
    }

    // ---------------------------------------------------------------- the headwall

    /// One scanned face of the climb, set up here at its own size.
    public class Slab
    {
        public WallBuilder.Pitch like;
        public Vector3 foot, into;
        public float size;
        /// Before its foot the ground runs out evenly to this height over this many metres; 0 leaves it as it is.
        public float apron, end;
        /// So near the path that it must not catch the feet; the ground behind it is solid anyway.
        public bool soft;
        /// How far its beds dip to one side, in degrees. Level, every wall was a box with a line of snow along its lid.
        public float dip;
        /// The mountain goes on above it and lies over its rim, which else wore one straight line of snow.
        public bool buried;
        public Vector3 Right => Vector3.Cross(Vector3.up, into);
        public Quaternion Turn => Quaternion.LookRotation(-into) * Quaternion.Euler(0, 0, dip);
        public float High => like.high * size;
        public float Wide => like.wide * size;
        public float Depth => High * like.Slope + 0.55f * size;
        /// How far beside its middle a place lies. One that leans far has its top beside its foot; for the others the few metres were never reckoned.
        public float Aside(Vector3 off) => Mathf.Abs(Vector3.Dot(off, Right) - (Mathf.Abs(dip) > 12 ? Mathf.Sin(dip * Mathf.Deg2Rad) * Mathf.Clamp(Vector3.Dot(off, into) / like.Slope, 0, High) : 0));
        /// How far behind it the ground falls away from its top. A small one on the edge of a ridge stood there with a cone of gravel at its back.
        public float Fall => High > 12 ? 6 : 2.5f;
    }

    /// Lets their beds dip, each its own way, and sinks them so far that the corner which rises stays in the ground.
    public static void Dip(IEnumerable<Slab> slabs)
    {
        foreach (var s in slabs)
        {
            float n = Noise(s.foot.x / 9, s.foot.z / 9, 71) - 0.5f;
            if (s.dip == 0) s.dip = Mathf.Sign(n) * Mathf.Lerp(4, 12, Mathf.Abs(n) * 3);
            s.foot.y -= Mathf.Tan(Mathf.Abs(s.dip) * Mathf.Deg2Rad) * s.Wide * 0.35f;
        }
    }

    const int Tiers = 4;
    static readonly float[] Tall = { 17, 22, 20, 18 };

    /// Metres from the waterline to the foot of a tier, and the height there, by the way one looks from the middle of the water (radians, 0 north).
    static (float out_, float y) Foot(int tier, float angle)
    {
        float n = Noise(angle * 2.3f, 0, 5) - 0.5f, out_ = 9 + n * 9, y = L + 0.6f + (out_ - 2) * 0.52f;
        for (int t = 0; t < tier; t++)
        {
            float ledge = 4.5f + 7 * Noise(angle * 3.1f, t * 3.3f, 15) - 2;
            out_ += Tall[t] / 4.33f + ledge;
            y += Tall[t] + ledge * 0.4f;
        }
        return (out_, y);
    }

    /// Fallen stone from the water up to the first cliff, then cliff and ledge in turn.
    public static float Steps(Vector2 p)
    {
        float out_ = Tarn.Out(p), angle = Mathf.Atan2(p.x - Tarn.Centre.x, p.y - Tarn.Centre.y);
        float y = L + 0.04f + Mathf.Min(out_, 2) * 0.3f + Mathf.Max(0, out_ - 2) * 0.52f;
        for (int t = 0; t < Tiers; t++)
        {
            var foot = Foot(t, angle);
            if (out_ < foot.out_) break;
            float past = out_ - foot.out_ - 2.6f; // set back, so that the gaps between the faces are corners and chimneys
            y = foot.y + Mathf.Clamp(past * 4.33f, 0, Tall[t]) + Mathf.Max(0, past - Tall[t] / 4.33f) * 0.4f;
            if (t == Tiers - 1) y += Mathf.Max(0, past - Tall[t] / 4.33f - 4) * 2.5f; // the mountain goes on as it is
        }
        return y;
    }

    /// Faces along both sides of the snow gully. `off` gives the distance from its middle line, and the line itself.
    public static List<Slab> Gully(Func<float, Vector2> middle, Func<Vector2, float> natural, Vector3[] path)
    {
        var dice = new System.Random(3);
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        var all = new List<Slab>();
        for (int side = -1; side <= 1; side += 2)
            for (float up = 17; up < 66;)
            {
                if (Tarn.Out(middle(up)) < 9) { up += 1; continue; } // the mouth of it stays wide
                Vector2 at = middle(up), along = (middle(up + 2) - middle(up - 2)).normalized, way = new Vector2(along.y, -along.x) * side;
                var like = WallBuilder.Pitches[dice.Next(12)];
                at += way * (5.8f + up * 0.05f + Any(-0.6f, 0.9f));
                float out_ = Tarn.Out(at), y = L + 0.04f + out_ * 0.3f + Mathf.Max(0, out_ - 4) * 0.5f, high = Any(10, 17);
                var into = Quaternion.Euler(0, Any(-12, 12), 0) * new Vector3(way.x, 0, way.y);
                float Over(float tall, float aside) { var q = at + way * (tall * like.Slope + 2 * tall / like.high) + along * aside; return natural(q) - y - tall; }
                while (high > 5 && Mathf.Min(Over(high, high * 0.35f), Over(high, -high * 0.35f)) < 0) high -= 1;
                var s = new Slab { like = like, size = high / like.high, foot = new Vector3(at.x, y - 1.2f, at.y), into = into, apron = 2.5f, end = y - 0.6f };
                up += s.Wide * 0.66f;
                if (high > 5 && path.All(c => (new Vector2(c.x, c.z) - at).magnitude > 8)) all.Add(s);
            }
        return all;
    }

    /// Where the faces stand. `natural` is the mountain before the cut; none is put where that does not reach its top, in the snow gully, or near the path.
    public static List<Slab> Slabs(Func<Vector2, float> natural, Func<Vector2, float> gully, Vector3[] path)
    {
        var dice = new System.Random(7);
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        var all = new List<Slab>();
        for (int t = 0; t < Tiers; t++)
            for (float angle = -1.8f + Any(0, 0.12f); angle < 1.35f;)
            {
                var like = WallBuilder.Pitches[dice.Next(12)];
                float size = Tall[t] * Any(0.95f, 1.15f) / like.high;
                var way = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                var (out_, y) = Foot(t, angle);
                float far = 10;
                while (Tarn.Out(Tarn.Centre + way * far) < out_) far += 0.25f;
                far += Any(-1.8f, 1.8f);
                var at = Tarn.Centre + way * far;
                var slope = new Vector2(Tarn.Out(at + Vector2.right * 3) - Tarn.Out(at + Vector2.left * 3), Tarn.Out(at + Vector2.up * 3) - Tarn.Out(at + Vector2.down * 3)).normalized;
                var s = new Slab { like = like, size = size, foot = new Vector3(at.x, y - 0.7f, at.y), into = Quaternion.Euler(0, Any(-16, 16), 0) * new Vector3(slope.x, 0, slope.y), apron = 5.5f, end = y - 2.4f };
                angle += s.Wide * 0.72f / far;
                bool fits = true;
                for (int i = -2; i <= 2 && fits; i++)
                    for (int k = 0; k <= 2 && fits; k++)
                    {
                        var q = s.foot + s.Right * (i * s.Wide * 0.25f) + s.into * (k * 0.5f * (s.Depth + 1.5f));
                        var p = new Vector2(q.x, q.z);
                        fits = gully(p) < 0.25f && path.All(c => (new Vector2(c.x, c.z) - p).magnitude > 5) && (k < 2 || natural(p) > s.foot.y + s.High * (i == 0 ? 0.5f : 0.92f));
                    }
                if (fits) all.Add(s);
            }
        return all;
    }

    /// Faces for the walls that the path has cut: under its outer edge down to the next turn or the slope below, and above its inner edge. `up` is the ground as it is cut.
    public static List<Slab> Beside(Vector3[] path, float half, Func<Vector2, float> up, Func<Vector2, bool> taken)
    {
        var dice = new System.Random(11);
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        // Thrown once for every step, or one wall that comes or goes changes all that follow it.
        var throws = path.Select(_ => (like: WallBuilder.Pitches[dice.Next(12)], turn: Any(-7, 7))).ToArray();
        var all = new List<Slab>();
        // How far one can go from a step before another turn of the path is in the way.
        float Clear(int at, Vector2 from, Vector2 way, float most)
        {
            for (float d = half + 1; d < most; d += 0.5f)
            {
                var p = from + way * d;
                for (int i = 0; i < path.Length; i++) if (Mathf.Abs(i - at) > 6 && (new Vector2(path[i].x, path[i].z) - p).sqrMagnitude < (half + 0.9f) * (half + 0.9f)) return d;
                if (taken(p)) return d;
            }
            return most;
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float next = 4, gone = 0;
            for (int k = 2; k < path.Length - 8; k++)
            {
                gone += Vector3.Distance(path[k], path[k - 1]);
                if (gone < next) continue;
                var from = new Vector2(path[k].x, path[k].z);
                var along = new Vector2(path[k + 2].x - path[k - 2].x, path[k + 2].z - path[k - 2].z).normalized;
                var way = new Vector2(along.y, -along.x) * side;
                float far = Clear(k, from, way, 20), edge = half + 0.9f, here = path[k].y, high = 0, foot = 0, end = 0;
                bool below = up(from + way * Mathf.Min(far, 7)) < here;
                var like = throws[k].like;
                for (float tall = 20; tall >= 5 && high == 0; tall -= 1)
                {
                    float deep = tall * like.Slope + 0.55f * tall / like.high;
                    if (below)
                    {
                        foot = edge + deep;
                        if (foot > far - 0.8f) continue;
                        // Its top runs back under the path. On a ridge it would come out on the other side as a blade.
                        bool buried = true;
                        for (float back = 0; back < 4.4f * tall / like.high && buried; back += 0.5f) buried = up(from + way * (edge - back)) > here - 0.6f - Mathf.Max(0, back - 2) * 0.3f;
                        if (!buried) continue;
                        // Deep enough that the stone before it does not lie steeper than it can.
                        float last = Mathf.Min(far - 0.3f, foot + 7), low = up(from + way * last);
                        if (here - 0.8f - tall < low - 0.3f || (here - 0.8f - tall - low) / (last - foot) > 1.5f) continue;
                        (high, end) = (tall, low);
                    }
                    else
                    {
                        // The top has to end in the mountain, and a strip of fallen stone stays before the foot.
                        // At both its ends too: what the ground behind it lacked was heaped up, and at the end of a ridge the wall stood as a tower of its own.
                        float aside = 0.36f * like.wide * tall / like.high;
                        for (float top = edge + 1.9f + deep; top < far; top += 0.5f)
                            if (up(from + way * top) >= here + tall + 0.3f && Mathf.Min(up(from + way * top + along * aside), up(from + way * top - along * aside)) >= here + tall - 1.5f) { (high, foot, end) = (tall, top - deep, here + 0.1f); break; }
                    }
                }
                if (high == 0) { next = gone + 3; continue; }
                var at = from + way * foot;
                var s = new Slab
                {
                    like = like, size = high / like.high, into = Quaternion.Euler(0, throws[k].turn, 0) * new Vector3(below ? -way.x : way.x, 0, below ? -way.y : way.y),
                    foot = new Vector3(at.x, below ? here - 0.8f - high : here + Mathf.Min(foot - half, 3) * 0.35f - 0.3f, at.y), end = end, apron = below ? Mathf.Min(far - 0.3f - foot, 7) : foot - half, soft = true,
                };
                next = gone + s.Wide * 0.7f;
                bool fits = true;
                for (int i = -2; i <= 2 && fits; i++)
                    for (int j = 0; j <= 2 && fits; j++)
                    {
                        var q = s.foot + s.Right * (i * s.Wide * 0.24f) + s.into * (j * 0.5f * s.Depth);
                        var p = new Vector2(q.x, q.z);
                        fits = !taken(p) && path.All(c => (new Vector2(c.x, c.z) - p).magnitude > half + 0.25f);
                    }
                if (fits) all.Add(s); else next = gone + 2;
            }
        }
        return all;
    }

    /// Smaller faces for whatever else stands too steep to be anything but broken rock, fitted to the slope they stand on.
    public static List<Slab> Patches(Func<Vector2, float> up, Func<Vector2, bool> taken, Vector3[] path, List<Slab> others, int most)
    {
        var dice = new System.Random(19);
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        var all = new List<Slab>();
        bool Covered(Vector2 p, float share) => others.Concat(all).Any(s =>
        {
            var d = new Vector3(p.x - s.foot.x, 0, p.y - s.foot.z);
            return Mathf.Abs(Vector3.Dot(d, s.Right)) < s.Wide * share && Vector3.Dot(d, s.into) is var into && into > -0.5f && into < s.Depth + 0.5f;
        });
        for (int i = 0; i < 34000 && all.Count < most; i++)
        {
            // The head over the cove, which the whole ridge looks at, then what stands by the path: put last they never had their turn, the water's side alone used up the lot. Then what is seen from the water, and the wall over the snow.
            bool head = i < 4000, first = i >= 24000 && i < 31000, above = i >= 31000;
            // Every try throws all its dice, or one face that comes or goes changes all that follow it.
            var step = path[dice.Next(path.Length)];
            float turn = Any(0, Mathf.PI * 2), u = Any(0, 1), v = Any(0, 1), tall_ = Any(0, 1), askew = Any(-14, 14);
            var like = WallBuilder.Pitches[dice.Next(12)];
            if (head && all.Count >= 14 || !head && !first && !above && all.Count >= 110) continue;
            var beside = new Vector2(step.x, step.z); // everything else is looked at from the path
            var p = first ? Tarn.Centre + new Vector2(Mathf.Lerp(-85, 85, u), Mathf.Lerp(-70, 70, v)) : above ? Tarn.Centre + new Vector2(Mathf.Lerp(-35, 60, u), Mathf.Lerp(50, 135, v)) : head ? new Vector2(Mathf.Lerp(155, 225, u), Mathf.Lerp(1436, 1478, v)) : beside + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * Mathf.Lerp(3.2f, 22, u);
            float out_ = Tarn.Out(p), apart = path.Min(c => (new Vector2(c.x, c.z) - p).sqrMagnitude);
            if (out_ < 5 || !head && out_ > (first ? 42 : above ? 112 : 78) && (first || above || apart > 22 * 22) || apart < 3.2f * 3.2f || taken(p) || up(p) < L - 1 && apart > 64 || Covered(p, 0.34f)) continue; // nobody sees the side that falls to the valley
            var rise = new Vector2(up(p + Vector2.right * 2) - up(p + Vector2.left * 2), up(p + Vector2.up * 2) - up(p + Vector2.down * 2)) / 4;
            if (rise.magnitude < (first ? 0.95f : 1.15f)) continue;
            var way = rise.normalized;
            float high = first ? Mathf.Lerp(4, 11, tall_) : head ? Mathf.Lerp(12, 20, tall_) : Mathf.Lerp(6, 12, tall_);
            // Lower it until its top ends in the mountain.
            float least = first ? 2.4f : 4.5f;
            // The back of its top has to lie in the ground: by the path, the camp and against the western sky entirely, elsewhere nearly.
            var aside = new Vector2(way.y, -way.x);
            float spare = apart < 100 || out_ < 22 && p.y < Tarn.Centre.y + 12 || p.x < Tarn.Centre.x - 6 ? 0.1f : 1.3f;
            bool Buried(float tall)
            {
                float scale = tall / like.high, top = up(p) - 0.9f + tall;
                for (float back = 0.3f; back < 3.8f * scale; back += 0.6f)
                    for (int a = -1; a <= 1; a++)
                        if (up(p + way * (tall * like.Slope + 0.55f * scale + back) + aside * (a * 0.38f * like.wide * scale)) < top + 0.3f - spare - Mathf.Max(0, back - 2 * scale) * 0.4f) return false;
                return true;
            }
            var into_ = Quaternion.Euler(0, askew, 0) * new Vector3(way.x, 0, way.y);
            // Lower too until it stands clear of the path: beside it only the small ones have room, and the flanks there stayed bare.
            for (; high >= least; high -= 0.5f)
            {
                if (!Buried(high)) continue;
                var s = new Slab { like = like, size = high / like.high, foot = new Vector3(p.x, up(p) - 0.9f, p.y), into = into_, soft = apart < 49 };
                bool fits = true;
                for (int a = -2; a <= 2 && fits; a++)
                    for (int b = 0; b <= 2 && fits; b++)
                    {
                        var q = s.foot + s.Right * (a * s.Wide * 0.24f) + s.into * (b * 0.5f * s.Depth);
                        var at = new Vector2(q.x, q.z);
                        fits = !taken(at) && path.All(c => (new Vector2(c.x, c.z) - at).magnitude > 2.9f) && (a == 0 || b == 2 || Mathf.Abs(up(at) - up(p)) < high * (first ? 1.6f : 0.8f));
                    }
                if (!fits) continue;
                all.Add(s);
                break;
            }
        }
        return all;
    }

    /// Clears the ground before the foot of a face down to the stone that lies there.
    public static float Before(List<Slab> slabs, Vector2 p, float y)
    {
        foreach (var s in slabs)
        {
            if (s.apron == 0) continue;
            var off = new Vector3(p.x - s.foot.x, 0, p.y - s.foot.z);
            float ahead = -Vector3.Dot(off, s.into), side = Mathf.Abs(Vector3.Dot(off, s.Right)), half = s.Wide / 2;
            if (ahead < -1.5f || ahead > s.apron || side > half + 1.5f) continue;
            float floor = Mathf.Lerp(s.foot.y + 0.35f, s.end, ahead / s.apron) + Mathf.Max(0, Noise(p.x / 3.7f, p.y / 3.7f, 63) - 0.35f) * 0.75f * (s.apron - Mathf.Max(0, ahead)); // what has fallen lies in cones against it, or it met the gravel in a straight line
            y = Mathf.Lerp(Mathf.Min(y, floor), y, Soft(half - 0.5f, half + 1.5f, side));
        }
        return y;
    }

    /// The ground behind the faces, so that it never shows through the middle of one and closes over its sides. Returns whether it is all theirs.
    public static bool Behind(List<Slab> slabs, Vector2 p, ref float y)
    {
        bool under = false;
        foreach (var s in slabs)
        {
            var off = new Vector3(p.x - s.foot.x, 0, p.y - s.foot.z);
            float into = Vector3.Dot(off, s.into), right = Vector3.Dot(off, s.Right), half = s.Wide / 2;
            float side = s.Aside(off);
            if (side > half || into < -1 || into > s.Depth + s.Fall) continue;
            if (into > s.Depth + (s.buried ? -0.8f : 1.2f))
            {
                // Where the mountain is a little lower behind the top it falls away to it: cut off there, the grid left a comb of teeth.
                float down = s.foot.y - right * Mathf.Tan(s.dip * Mathf.Deg2Rad) + s.High - 0.1f - (into - s.Depth - 1.2f) * 1.1f;
                if (!under && s.High > 12) y = Mathf.Lerp(y, Mathf.Max(y, down), 1 - Soft(half - 3, half - 0.2f, side));
                continue;
            }
            // The rim of a face curls back by a metre and a half and ends in there. Where two faces overlap the ground stays behind both.
            float deep = Mathf.Lerp(1.6f, 0.4f, Soft(half - 2, half - 0.3f, side)), wall = s.foot.y - right * Mathf.Tan(s.dip * Mathf.Deg2Rad) + Mathf.Clamp((into - deep) / s.like.Slope, 0, s.High - 0.1f);
            // It ends within the rim: past it the support of a face would stick out before the next one as a cone.
            y = under ? Mathf.Min(y, wall) : Mathf.Lerp(y, wall, 1 - Soft(half - 1.4f, half - 0.2f, side));
            under |= side < half - 0.8f;
        }
        return under;
    }

    /// How open the ground lies to the sky, in the ground's own picture of it, taken again where it has changed.
    public static void Shade(Terrain ground, int px, int pz, int n)
    {
        var data = ground.terrainData;
        var picture = (Texture2D)ground.materialTemplate.GetTexture("_GroundShape");
        int per = (data.heightmapResolution - 1) / picture.width, half = (int)(Landscape.Size / 2);
        var h = data.GetHeights(px + half, pz + half, n, n);
        float[] reach = { 12, 40, 140 }, weight = { 0.5f, 0.9f, 1.1f }; // as in GroundBuilder.Openness
        var shade = new float[n, n];
        for (int k = 0; k < 3; k++)
        {
            var mean = Landscape.Blur(h, (int)reach[k]);
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) shade[j, i] += Mathf.Max(0, mean[j, i] - h[j, i]) * weight[k] * Landscape.Height / reach[k];
        }
        for (int j = 0; j < n - per; j += per)
            for (int i = 0; i < n - per; i += per)
            {
                int x = (px + half + i) / per, z = (pz + half + j) / per;
                var old = picture.GetPixel(x, z); float rim = Mathf.Min(Mathf.Min(i, j), Mathf.Min(n - i, n - j)); // the blur knows nothing beyond the rim
                picture.SetPixel(x, z, new Color(Mathf.Lerp(old.r, Mathf.Clamp01(1 - shade[j, i]), Soft(20, 90, rim)), old.g, 0));
            }
        picture.Apply();
        EditorUtility.SetDirty(picture);
    }
}
