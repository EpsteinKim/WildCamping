using System;
using System.Collections.Generic;

/// The flies that can be tied at the fire, one for each insect the fish of this lake feed on (Openings says when one is known). Each has its own model (Tools/make_tackle.py) and its own drawing in the notebook.
public static class FlyBox
{
    public readonly struct Fly
    {
        public readonly string key, name, drawing, flies, does; // of Openings; for the notebook: where and when the insect is about, which is all that is written while it is not known
        public readonly Dressing dress;
        internal Fly(string key, string name, string drawing, Dressing dress, string flies, string does) => (this.key, this.name, this.drawing, this.dress, this.flies, this.does) = (key, name, drawing, dress, flies, does);
    }

    public static readonly Fly[] All =
    {
        new(Openings.Midge, "깔따구 파리", "fly_small", new(0, 0.7f), "해 뜰 녘과 해 질 녘, 작고 까만 날벌레가 물 위에서 떼로 춤추는 날이 있다. 그때 한 마리 낚아 보면 안다", "깔따구 떼가 춤추는 때에 쓴다. 검은 깃털을 성기게 감는다"),
        new(Openings.Mayfly, "하루살이 파리", "fly_large", new(1, 1.3f), "해 뜰 녘과 해 질 녘, 날개를 돛처럼 세운 흰 날벌레가 물 위로 오르내리는 날이 있다. 그때 한 마리 낚아 보면 안다", "하루살이가 오르내리는 때에 쓴다. 줄무늬 깃을 날개로 세우고 긴 꼬리를 단다"),
        new(Openings.Larva, "날도래 님프", "larva", new(Hatches.Larva, 1), "개울 돌 밑에 무언가 붙어 산다. 그 물의 물고기 배 속을 보면 안다", "개울 바닥에 가라앉혀 흘린다. 마디진 몸을 굽은 바늘에 감는다"),
        new(Openings.Caddis, "날도래 파리", "fly_caddis", new(Hatches.Caddis, 1), "밤 아홉 시부터 열한 시까지, 날개를 지붕처럼 접는 갈색 날벌레가 개울 위를 낮게 난다. 그때 개울에서 파리로 낚아 보면 안다", "밤 아홉 시부터 열한 시까지 개울에 띄운다. 사슴 털을 지붕처럼 뒤로 눕힌다"),
        new(Openings.Moth, "나방 파리", "fly_moth", new(Hatches.Moth, 1.3f), "밤에 등불을 켜면 희고 통통한 날벌레가 불빛으로 모여들고, 더러 물에 떨어진다. 밤에 파리로 낚아 보면 안다", "밤에 쓴다. 통통한 몸에 흰 날개를 뒤로 눕힌다"),
    };

    /// The plain brown one of the box, which anyone can tie, and every insect that is known.
    public static List<Dressing> Known(List<Catch> all)
    {
        var known = new List<Dressing> { Hatches.Patterns[0] };
        foreach (var f in All) if (Openings.Open(f.key, all)) known.Add(f.dress);
        return known;
    }

    /// The insect's name for a fly dressed like it; null for one of the old mixed shades and sizes.
    public static string Name(Dressing d)
    {
        foreach (var f in All) if (Math.Abs(f.dress.shade - d.shade) < 0.01f && Math.Abs(f.dress.size - d.size) < 0.01f) return f.name;
        return null;
    }
}
