using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What the water says where the fly or the lure is: a fish comes sooner to a seam, a drop-off, shade, sunken wood, a weed edge, a boulder or a stream mouth.
/// The float is left as it was.
public partial class Angler
{
    static readonly List<int> overhead = new();
    Reading reading;
    Vector3 readAt = Vector3.positiveInfinity;
    OldTrout oldOne; // the old fish of a lie, when it is the one coming

    Reading Read(Vector3 at)
    {
        if ((at - readAt).sqrMagnitude < 0.5f) return reading;
        readAt = at;
        var cover = Shallows.At(at);
        float hour = (float)(Save.Clock() % 24);
        reading = new Reading
        {
            seam = Lies.Seam(q => BrookRises.Speed(new Vector3(q.x, at.y, q.z)), at),
            drop = Mathf.Max(cover.edge, Lies.Drop(GroundAt, at, waterAt - GroundAt(at), waterAt)),
            wood = cover.timber,
            weed = Lies.WeedEdge(cover.weeds),
            stone = cover.stones,
            lamp = Lamplight.Edge(at),
            inlet = InStream ? 0 : Lies.Inlet(Rill.Far(at)),
        };
        if (life)
        {
            life.Woods.Near(at, 5, overhead);
            reading.shade = Lies.Shade(overhead.Count(i => !life.Woods.IsRock(i)), hour is > 6.5f and < 18.5f ? Weather.Now.Sun : 0);
        }
        return reading;
    }

    /// Once for each kind of place, when the first fish is hooked there.
    void TeachLie(Vector3 at)
    {
        if (Grounds.In(at) > 0.5f) Hint.Once("ground " + Grounds.Now, $"오늘은 물고기들이 {Grounds.Name(Grounds.Now)}에 모여 먹는다. 날씨와 날에 따라 모이는 곳이 바뀐다");
        var (lie, _) = Read(at).Best;
        if (lie == Lie.None) return;
        Hint.Once("lie-" + lie, lie switch
        {
            Lie.Seam => "빠른 물과 느린 물이 만나는 줄에서 물었다. 물고기는 느린 쪽에서 흘러오는 먹이를 기다립니다",
            Lie.Drop => "바닥이 갑자기 깊어지는 턱에서 물었다. 물빛이 짙어지는 곳을 노려 보세요",
            Lie.Shade => "나무 그늘 아래에서 물었다. 해가 높으면 물고기는 그늘에 숨습니다",
            Lie.Wood => "물에 잠긴 나무 곁에서 물었다. 걸리기 쉽지만 물고기가 모입니다",
            Lie.Weed => "물풀 가장자리에서 물었다. 물고기는 풀 속에 숨었다가 가장자리로 나옵니다",
            Lie.Stone => "물속 큰 바위 곁에서 물었다. 바위 그늘 밑에 물고기가 숨어 있습니다",
            Lie.Lamp => "등불 빛의 가장자리에서 물었다. 빛에 모인 작은 것을 큰 물고기가 노립니다",
            _ => "물이 흘러드는 곳에서 물었다. 새 물이 먹이를 실어 옵니다",
        });
    }
}
