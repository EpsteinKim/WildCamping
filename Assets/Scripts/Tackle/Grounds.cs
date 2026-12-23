using UnityEngine;

/// Today's feeding ground of the lake on the map (Feeding chooses which): fish come sooner to a float, fly or lure there, more of them rise, and the loons fish there.
public static class Grounds
{
    /// The cove south of the camp is the shore the wind blows onto: the lip of its shallow shelf, 2 m deep, some 90 m from the camp.
    static readonly Vector2 Cove = new(968, -12);

    public static Feeding.Ground Now
    {
        get
        {
            double clock = Save.Clock();
            var sky = Weather.At(clock);
            return Feeding.Today((int)(clock / 24), sky.Wet, sky.Wind);
        }
    }

    public static Vector2 Where(Feeding.Ground g) => g switch
    {
        Feeding.Ground.Mouth => Brook.Mouth + Brook.Down[^1].along * 15, // out in the lake where its water spreads
        Feeding.Ground.Downwind => Cove,
        Feeding.Ground.Bay => Sites.Bay,
        _ => Island.Centre + new Vector2(Island.Reach + 12, 0), // off its side towards the camp
    };

    public static string Name(Feeding.Ground g) => g switch
    {
        Feeding.Ground.Mouth => "개울 어귀",
        Feeding.Ground.Downwind => "바람이 밀어붙이는 야영지 남쪽 물굽이",
        Feeding.Ground.Bay => "죽은 나무가 선 북쪽 만",
        _ => "섬 둘레",
    };

    /// How much of today's ground a place on the lake is in, 0 to 1. Nothing off the lake.
    public static float In(Vector3 p) => Wildlife.Kind(p) is var k && (k & (Waters.Lake | Waters.Bay)) == 0 || Mathf.Abs(p.y) > 3 ? 0 : Feeding.Near(Vector2.Distance(new Vector2(p.x, p.z), Where(Now)));
}
