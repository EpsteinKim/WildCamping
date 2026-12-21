using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What the water says where the fly or the lure is: a fish comes sooner to a seam, a drop-off, shade, sunken wood or the brook's mouth.
/// The float is left as it was.
public partial class Angler
{
    static readonly List<int> overhead = new();
    Reading reading;
    Vector3 readAt = Vector3.positiveInfinity;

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
            inlet = InStream ? 0 : Lies.Inlet(Vector2.Distance(new Vector2(at.x, at.z), Brook.Mouth)),
        };
        if (life)
        {
            life.Woods.Near(at, 3.5f, overhead);
            reading.shade = Lies.Shade(overhead.Count(i => !life.Woods.IsRock(i)), hour is > 6.5f and < 18.5f ? Weather.Now.Sun : 0);
        }
        return reading;
    }

    /// Once for each kind of place, when the first fish is hooked there.
    void TeachLie(Vector3 at)
    {
        var (lie, _) = Read(at).Best;
        if (lie == Lie.None) return;
        Hint.Once("lie-" + lie, lie switch
        {
            Lie.Seam => "빠른 물과 느린 물이 만나는 줄에서 물었다. 물고기는 느린 쪽에서 흘러오는 먹이를 기다립니다",
            Lie.Drop => "바닥이 갑자기 깊어지는 턱에서 물었다. 물빛이 짙어지는 곳을 노려 보세요",
            Lie.Shade => "나무 그늘 아래에서 물었다. 해가 높으면 물고기는 그늘에 숨습니다",
            Lie.Wood => "물에 잠긴 나무 곁에서 물었다. 걸리기 쉽지만 물고기가 모입니다",
            _ => "개울이 흘러드는 곳에서 물었다. 새 물이 먹이를 실어 옵니다",
        });
    }
}
