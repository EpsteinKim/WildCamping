using System;
using System.Collections.Generic;
using System.Linq;

/// The traveller's own gear made better by hand at the fire, a step at a time, from what fishing and the land give. A step once made stays; none makes a fish weaker, bite sooner or easier to strike.
public static class Gear
{
    public enum Thing { Line, Reel, Lantern, Float, Oar, Cloth, Rest, Seat, Crook, Trap, Grip, Loops, Rack, Hull, Cradle, Bowlamp, Smoker, Bell, Wall, Sign, Spoon, Woodfish, Rings, Window, Plumb, Disgorger, Hoop } // saves keep the levels by index: new ones only at the end; one without a step does not show yet

    public readonly struct Step
    {
        public readonly Thing thing;
        public readonly string does, done, wonder; // on the key; when it is made; in the notebook while what it takes is not learnt
        public readonly Food[] needs;
        internal readonly Predicate<List<Catch>> learnt;
        internal Step(Thing thing, string does, string done, string wonder, Predicate<List<Catch>> learnt, params Food[] needs) =>
            (this.thing, this.does, this.done, this.wonder, this.learnt, this.needs, gives, many) = (thing, does, done, wonder, learnt, needs, null, 0);
        /// Not a thing made better but stuff for the box (Stuff), and how many at a time.
        public readonly Food? gives;
        public readonly int many;
        internal Step(Food gives, int many, string does, string done, params Food[] needs) : this(gives, many, does, done, "", _ => true, needs) { }
        internal Step(Food gives, int many, string does, string done, string wonder, Predicate<List<Catch>> learnt, params Food[] needs) : this(default, does, done, wonder, learnt, needs) => (this.gives, this.many) = (gives, many);
        public bool Learnt(List<Catch> all) => learnt(all);
    }

    /// The print of a fish (Making.Print): stuff and time as for a step, but nothing of the gear.
    public static Step Printing(string does, Food[] needs) => new(default, does, "", "", _ => true, needs);

    /// A band on the quill float (FloatBook): the float in the hand, nothing of the gear.
    public static Step Banding(Food[] needs) => new(Thing.Float, "찌에 띠 두르기", "", "", _ => true, needs);

    /// Those of one thing stand in the order they are made in.
    public static readonly Step[] Steps =
    {
        new(Thing.Line, "줄에 생선 기름 먹이기", "줄이 매끄러워졌다. 찌와 루어가 조금 더 멀리 날아간다", "한 마리 낚아 보면 줄 다루는 법이 보일 것이다", all => all.Count >= 1, Food.Scrap),
        new(Thing.Line, "줄에 기름 한 번 더 먹이기", "줄이 손가락에서 미끄러진다. 찌와 루어가 더 멀리 날아간다", "여러 물고기를 만나 보면 줄을 더 잘 알게 될 것이다", all => all.Select(c => c.kind).Distinct().Count() >= 5, Food.Oil),
        new(Thing.Reel, "깃털로 릴에 기름칠하기", "릴이 가볍게 돈다. 빈 찌를 더 빨리 거둔다", "묵직한 물고기가 릴을 울려 보아야 안다", all => all.Exists(c => c.kg >= 0.5f || c.hours >= 24), Food.Scrap, Food.Feather),
        new(Thing.Reel, "릴 속까지 기름칠하기", "릴이 소리 없이 돈다. 빈 찌를 훨씬 빨리 거둔다", "더 큰 물고기가 릴 속까지 울려 보아야 안다", all => all.Exists(c => c.kg >= 1.5f || c.hours >= 72), Food.Feather, Food.Oil),
        new(Thing.Reel, "릴에 긴 나무 손잡이 깎아 달기", "길게 깎은 손잡이를 릴에 달았다. 한 바퀴에 줄이 더 감긴다", "릴을 며칠 더 돌려 보면 손잡이가 짧게 느껴질 것이다", all => all.Exists(c => c.kg >= 2.5f || c.hours >= 96), Food.Twigs, Food.Twigs, Food.Scrap, Food.Hair),
        new(Thing.Reel, "릴 축에 놋쇠 고리 끼우기", "축에 놋쇠 고리를 끼웠다. 손잡이가 흔들리지 않고 빈 찌가 더 빨리 돌아온다", "긴 손잡이로 며칠 감아 보면 축이 헐거워질 것이다", all => all.Exists(c => c.hours >= 72), Food.Brass, Food.Oil),
        new(Thing.Lantern, "등불 유리를 재로 닦기", "그을음이 닦였다. 등불이 더 밝다", "밤낚시를 해 보면 등불이 아쉬울 것이다", all => all.Exists(c => Openings.Night(c.hours)), Food.Coal),
        new(Thing.Lantern, "등불 유리를 털로 윤내기", "유리가 없는 듯 맑다. 등불이 훨씬 밝다", "밤에 몇 번 더 낚아 보면 안다", all => all.Count(c => Openings.Night(c.hours)) >= 3, Food.Hair, Food.Coal),
        new(Thing.Lantern, "등불 심지와 유리 새로 끼우기", "새 심지가 고르게 탄다. 등불이 더 멀리 비춘다", "사흘쯤 지내 보면 상인에게서 구할 것이 보일 것이다", all => all.Exists(c => c.hours >= 72), Food.Wick, Food.Glass),
        new(Thing.Float, "깃대로 찌 만들고 송진 입히기", "깃대로 찌를 만들고 송진을 얇게 입혔다. 가늘고 가벼운 찌다", "입이 작은 물고기를 만나 보면 안다", all => all.Exists(c => c.kind is "피라미" or "빙어" or "붕어"), Food.Feather, Food.Feather, Food.Resin),
        new(Thing.Oar, "노 손잡이에 가죽끈 감기", "노 손잡이에 가죽끈을 감았다. 손이 미끄러지지 않아 배가 더 빨리 나간다", "배를 저어 호수 한가운데서 낚아 보면 손잡이가 아쉬울 것이다", all => all.Exists(c => c.where == "호수 한가운데"), Food.Leather),
        new(Thing.Oar, "노를 길게 잇고 노받이 자리에 가죽 감기", "노가 길어졌다. 노받이에 닿는 자리에도 가죽을 감아, 한 번 저을 때마다 배가 더 멀리 나간다", "배에서 두 마리쯤 낚고 나면 노가 짧게 느껴질 것이다", all => all.Count(Afloat) >= 2, Food.Twigs, Food.Twigs, Food.Cord, Food.Resin, Food.Leather),
        new(Thing.Cloth, "주머니에 천 한 폭 잇기", "털실로 천을 이어 붙였다. 주머니에 네 개를 더 담는다", "열 마리쯤 낚고 나면 주머니가 좁을 것이다", all => all.Count >= 10, Food.Hair, Food.Hair, Food.Feather),
        new(Thing.Cloth, "주머니에 돛천 한 폭 더 잇기", "돛천을 밀랍 먹인 끈으로 꿰매 이었다. 주머니에 네 개를 더 담는다", "사흘쯤 지내 보면 상인에게서 구할 것이 보일 것이다", all => all.Count >= 15, Food.Sheet, Food.Thread),
        // Three alike: as many as are made can stand at three waters (Rests).
        new(Thing.Rest, "다른 물가에서도 찌낚싯대를 걸쳐 둘 받침 만들기", "낚싯대 받침을 만들었다. 물가에서 줄을 던져 놓고 F를 누르면 받침을 꽂고 낚싯대를 걸쳐 둡니다", "한 마리 낚아 보면 다른 물가에서도 찌낚싯대를 걸쳐 두고 싶을 것이다", _ => true, Food.Twigs, Food.Twigs), // from the first hour: whoever comes to the bench can make one thing
        new(Thing.Rest, "두 번째 낚싯대 받침 만들기", "받침이 하나 더 생겼다. 다른 물가에도 꽂아 둘 수 있다", "", all => all.Count >= 1, Food.Twigs, Food.Twigs),
        new(Thing.Rest, "세 번째 낚싯대 받침 만들기", "받침이 셋이 되었다. 이만하면 넉넉하다", "", all => all.Count >= 1, Food.Twigs, Food.Twigs),
        // Both belong to the seat one carries to the water (Stool).
        new(Thing.Seat, "통나무 자리에 깔 털 방석 만들기", "털 방석을 만들었다. 물가의 통나무에 깔고 앉으면 밤에도 몸이 천천히 식는다", "밤 물가에서 낚아 보면 통나무가 차고 딱딱할 것이다", all => all.Exists(c => Openings.Night(c.hours)), Food.Feather, Food.Hair, Food.Hair),
        new(Thing.Seat, "털 방석에 깃털 더 채우기", "방석이 두툼해졌다. 밤 물가에서 몸이 더 천천히 식는다", "밤 물가에서 몇 번 더 낚아 보면 안다", all => all.Count(c => Openings.Night(c.hours)) >= 3, Food.Hair, Food.Hair, Food.Feather, Food.Feather),
        new(Thing.Trap, "잔가지와 털로 통발 엮기", "버들 통발을 엮어 모닥불 곁에 두었다. F로 들고 가 개울 굽이나 마지막 웅덩이에 담그세요", "이틀을 지내거나 개울에서 한 마리 낚아 보면 통발 생각이 날 것이다", all => all.Exists(c => c.hours >= 48 || c.where is "개울 여울" or "개울 굽이" or "개울 어귀"), Food.Twigs, Food.Twigs, Food.Twigs, Food.Hair),
        // (나) 뒤에 Cord와 Coal: notebook's table; until then twigs and hair.
        new(Thing.Smoker, "생선 익힐 훈연대 세우기", "훈연대를 세웠다. 말리는 장대 곁에 있으니 작은 물고기를 E로 걸고, E를 길게 눌러 불씨와 생오리나무를 깔면 됩니다", "이틀쯤 지내며 여섯 마리를 낚아 보면 생선을 오래 두고 싶을 것이다", all => all.Count >= 6 && all.Exists(c => c.hours >= 48) || all.Exists(c => c.hours >= 120), Food.Twigs, Food.Twigs, Food.Twigs, Food.Cord, Food.Coal),
        new(Thing.Crook, "통나무 자리 곁에 세울 등불 걸이 만들기", "등불 걸이를 만들었다. 물가 자리 곁에 서 있으니, 등불을 들고 다가가 E로 거세요", "밤 물가에서 낚아 보면 낚싯대 끝이 어두울 것이다", all => all.Exists(c => Openings.Night(c.hours)), Food.Twigs, Food.Twigs, Food.Hair),
        new(Thing.Grip, "찌낚싯대 손잡이에 끈 감기", "손잡이에 끈을 감았다. 낚싯대가 손에서 미끄러지지 않는다", "두어 마리 낚아 보면 젖은 손잡이가 미끄러울 것이다", all => all.Count >= 2, Food.Scrap, Food.Cord),
        new(Thing.Grip, "손잡이 뒤쪽까지 끈 감기", "릴 뒤쪽까지 감았다. 낚싯대가 손에 붙는다", "며칠 더 낚아 보면 손잡이 뒤쪽도 아쉬울 것이다", all => all.Count >= 8 || all.Exists(c => c.hours >= 72), Food.Scrap, Food.Feather, Food.Cord),
        new(Thing.Loops, "주머니에 바늘 고리 달기", "주머니에 고리 셋을 달았다. 미끼와 바늘이 바로 손에 잡힌다", "여러 물고기를 만나거나 이틀 지내 보면 미끼를 더 빨리 갈고 싶을 것이다", all => all.Select(c => c.kind).Distinct().Count() >= 3 || all.Exists(c => c.hours >= 48), Food.Hair, Food.Hair),
        new(Thing.Loops, "주머니에 가죽 고리 둘 더 달기", "고리가 다섯이 되었다. 보지 않고도 바늘이 잡힌다", "며칠 더 지내 보면 고리가 모자랄 것이다", all => all.Select(c => c.kind).Distinct().Count() >= 6 || all.Exists(c => c.hours >= 96), Food.Hair, Food.Leather),
        new(Thing.Rack, "생선 장대에 가로대 하나 더 묶기", "낮은 가로대를 하나 더 묶었다. 생선을 여섯 마리까지 말린다", "하룻밤 자고 나면 생선을 더 말리고 싶을 것이다", all => all.Exists(c => c.hours >= 24), Food.Twigs, Food.Twigs, Food.Twigs, Food.Cord),
        // On the boat, and seen there (Boat.Dress).
        new(Thing.Hull, "배 바닥 긁고 송진과 기름 먹이기", "배 바닥을 긁어 내고 송진과 기름을 먹였다. 물이 덜 붙어 배가 훨씬 빨리 나간다", "배에서 낚아 보면 바닥에 낀 물때가 배를 붙드는 것을 알게 된다", all => all.Exists(Afloat), Food.Twigs, Food.Twigs, Food.Resin, Food.Oil),
        new(Thing.Hull, "배 바닥 틈에 못 치고 타르 바르기", "들뜬 판자에 못을 치고 타르를 두껍게 발랐다. 배가 물 위를 미끄러진다", "사흘쯤 지내 보면 상인에게서 구할 것이 보일 것이다", all => all.Count(Afloat) >= 2 && all.Exists(c => c.hours >= 72), Food.Tar, Food.Nails),
        new(Thing.Cradle, "뱃전에 묶을 낚싯대 걸이 만들기", "낚싯대 걸이를 만들어 뱃머리 오른쪽에 묶었다. 배에서 찌를 던져 놓고 F를 누르면 낚싯대를 걸쳐 둡니다", "배에서 낚아 보면 낚싯대를 내려놓을 데가 아쉬울 것이다", all => all.Exists(Afloat), Food.Twigs, Food.Twigs),
        new(Thing.Bowlamp, "뱃머리에 세울 등불 장대 만들기", "등불 장대를 만들어 뱃머리에 세웠다. 등불을 들고 배에 타면 장대에 걸립니다", "배에서 낚아 보고 밤 물가에도 서 보면 뱃머리가 어두울 것이다", all => all.Exists(Afloat) && all.Exists(c => Openings.Night(c.hours)), Food.Twigs, Food.Twigs, Food.Cord),
        new(Thing.Bowlamp, "등불 장대에 놋쇠 갓 달기", "장대의 등불 뒤에 놋쇠 갓을 달았다. 뱃머리 앞이 더 멀리까지 밝다", "사흘쯤 지내 보면 상인에게서 구할 것이 보일 것이다", all => all.Exists(Afloat) && all.Exists(c => c.hours >= 72), Food.Brass, Food.Nails),
        // To look through, over the side of the boat (Peering): for the third week, when the rest is made.
        new(Thing.Window, "바닥에 유리를 댄 나무 통, 창경 짜기", "바닥에 판유리를 대고 송진으로 메웠다. 배에서 옆의 물을 내려다보고 E를 누르세요", "배에서 열 마리쯤 낚고 나면 배 밑에 무엇이 있는지 보고 싶을 것이다", all => all.Count(Afloat) >= 10, Food.Pane, Food.Nails, Food.Resin, Food.Resin, Food.Cord),
        new(Thing.Window, "창경 안을 검게 칠하고 가죽 두르기", "안을 검게 칠하고 얼굴 닿는 데에 가죽을 둘렀다. 더 깊은 바닥이 보인다", "창경으로 바닥을 다섯 군데쯤 보고 나면 안에서 번지는 빛이 거슬릴 것이다", _ => Beds.All.Count >= 5, Food.Coal, Food.Coal, Food.Oil, Food.Leather),
        // Let down from the boat at rest (Sounding): for the fourth week, where the box sees no bed any more.
        new(Thing.Disgorger, "끝이 갈라진 바늘빼기 깎기", "바늘빼기를 깎았다. 바늘을 깊이 삼킨 물고기를 놓아줄 때 쓴다", "미끼를 깊이 삼킨 물고기를 세 번쯤 놓아주어 보면 손끝이 닿지 않는 바늘이 아쉬울 것이다", all => all.Count(c => c.released && Swallowed.Deep(c)) >= 3, Food.Twigs, Food.Oil),
        new(Thing.Plumb, "납을 부어 수심추 만들고 줄에 천 눈표 달기", "납으로 수심추를 부었다. 배에서 노를 거두고, 발치의 추를 내려다보며 E로 내리세요", "검게 칠한 창경으로 일곱 군데쯤 보고 나면 더 깊은 바닥이 궁금할 것이다", _ => Level(Thing.Window) > 1 && Beds.All.Count >= 7, Food.Lead, Food.Thread, Food.Cord, Food.Cord),
        new(Thing.Plumb, "수심추 줄 잇고 가죽 눈표로 바꾸기", "줄을 두 배로 잇고 1 m마다 가죽 눈표를 달았다. 손끝으로 세니 밤에도 잴 수 있다", "추로 여섯 군데쯤 재어 보면 줄이 짧게 느껴질 것이다", _ => Beds.Sounded >= 6, Food.Thread, Food.Cord, Food.Cord, Food.Leather),
        // Floats before the camp to be cast into (HoopAfloat): for the eleventh day.
        new(Thing.Hoop, "던지기를 익힐 버들 고리 엮기", "버들 고리를 엮어 야영지 앞 물가의 말뚝에 걸었다. 말뚝을 보고 E로 띄우세요", "열흘쯤 던지고 나면 바라는 자리에 딱 떨어뜨리고 싶어질 것이다", all => all.Exists(c => c.hours >= 240), Food.Twigs, Food.Twigs, Food.Cord),
        // Stands behind the fire (ReflectorWall).
        new(Thing.Wall, "불 뒤에 통나무 벽 세우기", "모닥불 뒤에 통나무 벽을 세웠다. 불가에 앉으면 몸이 두 배로 빨리 녹는다", "이틀을 지내거나 밤에 두어 마리 낚아 보면 등 뒤로 새는 불기운이 아까울 것이다", all => all.Exists(c => c.hours >= 48) || all.Count(c => Openings.Night(c.hours)) >= 2, Food.Twigs, Food.Twigs, Food.Twigs, Food.Cord),
        // On every rest of one's own (Rests.Belled).
        new(Thing.Bell, "받침에 달 방울 걸이 만들기", "받침마다 방울을 달았다. 걸쳐 둔 낚싯대가 더 멀리서도 들린다", "받침을 쓰며 세 마리쯤 낚아 보면 방울이 멀게 느껴질 것이다", all => all.Count >= 3, Food.Twigs, Food.Cord),
        // Cut into the cork with the point of the knife, then charcoal rubbed into the lines (Mended.Fish). Only to be looked at.
        new(Thing.Sign, "찌낚싯대 손잡이에 물고기 새기기", "코르크에 물고기를 새기고 숯가루를 문질러 넣었다", "다섯 마리쯤 낚고 나면 낚싯대에 제 표시를 하나 남기고 싶을 것이다", all => all.Count >= 5, Food.Coal),
        new(Thing.Spoon, "나무 숟가락 새로 깎아 기름 먹이기", "밝은 새 숟가락을 깎아 기름을 먹였다", "세 마리쯤 낚아 국을 끓여 보면 낡은 숟가락이 눈에 들어올 것이다", all => all.Count >= 3, Food.Twigs, Food.Twigs, Food.Oil),
        // Stands on the bench from then on (Workbench.Carved).
        new(Thing.Woodfish, "나무 물고기 깎아 기름 먹이기", "나무 물고기를 깎아 기름을 먹였다", "일곱 마리쯤 낚고 나면 잡은 물고기를 나무로도 깎아 보고 싶을 것이다", all => all.Count >= 7, Food.Twigs, Food.Twigs, Food.Oil),
        // On all three rods before the grip, one for each thing worth remembering (Deeds, Mended): for the second week, when the rest is made. Only to be looked at.
        new(Thing.Rings, "낚싯대에 첫 실 고리 감기", "밀랍 실을 촘촘히 감고 송진을 입혔다. 낚싯대를 들 때마다 보인다", "엿새쯤 지나 물의 하루나 늙은 놈을 남기고 싶어질 것이다", Worth, Food.Thread, Food.Resin),
        new(Thing.Rings, "낚싯대에 둘째 실 고리 감기", "밀랍 실을 촘촘히 감고 송진을 입혔다. 낚싯대를 들 때마다 보인다", More, Worth, Food.Thread, Food.Resin),
        new(Thing.Rings, "낚싯대에 셋째 실 고리 감기", "밀랍 실을 촘촘히 감고 송진을 입혔다. 낚싯대를 들 때마다 보인다", More, Worth, Food.Thread, Food.Resin),
        new(Thing.Rings, "낚싯대에 넷째 실 고리 감기", "밀랍 실을 촘촘히 감고 송진을 입혔다. 낚싯대를 들 때마다 보인다", More, Worth, Food.Thread, Food.Resin),
        new(Thing.Rings, "낚싯대에 다섯째 실 고리 감기", "밀랍 실을 촘촘히 감고 송진을 입혔다. 낚싯대를 들 때마다 보인다", More, Worth, Food.Thread, Food.Resin),
        new(Thing.Rings, "낚싯대에 여섯째 실 고리 감기", "밀랍 실을 촘촘히 감고 송진을 입혔다. 낚싯대를 들 때마다 보인다", More, Worth, Food.Thread, Food.Resin),
    };
    const string More = "물의 하루, 늙은 놈, 궂은 날의 한 마리가 더 있어야 한다";
    static bool Worth(List<Catch> all) => all.Exists(c => c.hours >= 120) && Deeds.Next(all) != null;
    /// What is made for the box: two or three at a time, so that one goes on to the thing itself at once.
    public static readonly Step[] Stuffs =
    {
        new(Food.Cord, 3, "사슴 털로 노끈 꼬기", "노끈 세 가닥을 꼬았다. 작업대에 두었습니다", Food.Hair, Food.Hair),
        new(Food.Oil, 2, "생선 조각 녹여 기름 내기", "생선 기름을 두 번 쓸 만큼 받았다. 작업대에 두었습니다", Food.Scrap, Food.Scrap),
        new(Food.Coal, 2, "식은 재에서 숯 고르기", "단단한 숯 두 토막을 골랐다. 작업대에 두었습니다"),
        new(Food.Resin, 2, "관솔에서 송진 녹여 받기", "송진을 두 번 쓸 만큼 받았다. 작업대에 두었습니다", Food.Twigs, Food.Twigs),
        new(Food.Leather, 2, "생선 껍질에 기름 먹여 무두질하기", "생선 껍질이 부드러운 가죽 두 장이 되었다. 작업대에 두었습니다", "1 kg이 넘는 물고기를 낚으면 가죽을 뜰 만한 껍질이 나온다", all => all.Exists(c => c.kg >= 1), Food.Scrap, Food.Scrap, Food.Oil),
    };
    static bool Afloat(Catch c) => c.where is "호수 한가운데" or "섬";

    static int[] levels = new int[Enum.GetValues(typeof(Thing)).Length];
    public static event Action Changed;
    /// A thing just made better is used for the first time: what that has brought, in words.
    public static event Action<string> Proved;
    static readonly Dictionary<Thing, string> fresh = new(); // what the last step brought, until it has been used


    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { (levels, Changed, Proved) = (new int[levels.Length], null, null); fresh.Clear(); Usual = 25; }

    public static List<int> Kept() => levels.ToList();
    public static void Restore(List<int> list)
    {
        fresh.Clear();
        for (int i = 0; i < levels.Length; i++) levels[i] = list != null && i < list.Count ? Math.Clamp(list[i], 0, Steps.Count(s => (int)s.thing == i)) : 0;
        Changed?.Invoke();
    }

    public static int Level(Thing thing) => levels[(int)thing];
    /// The next step of a thing, null when it is as good as it gets.
    public static Step? Next(Thing thing) { foreach (var s in Steps.Where(s => s.thing == thing).Skip(Level(thing))) return s; return null; }
    /// Some step still to come takes more of it than lies in the box.
    public static bool Wants(Food food) => ((Thing[])Enum.GetValues(typeof(Thing))).Sum(t => Steps.Where(s => s.thing == t).Skip(Level(t)).Sum(s => s.needs.Count(f => f == food))) > Stuff.Have(food);
    public static void Made(Thing thing) { if (Next(thing) != null) { fresh[thing] = Gain(thing); levels[(int)thing]++; Changed?.Invoke(); } }
    /// Said of a thing where it does its work: the first time after a step, that is told. True when it was.
    public static bool Used(Thing thing)
    {
        if (fresh.Count == 0 || !fresh.Remove(thing, out var gain)) return false;
        Proved?.Invoke("손본 보람이 있다. " + gain);
        return true;
    }


    /// What can be made now with this in it, null for nothing.
    public static Step? With(Food food, Func<Food, int> have, List<Catch> all)
    {
        foreach (var s in Can(have, all)) if (Array.IndexOf(s.needs, food) >= 0) return s;
        return null;
    }

    /// All that can be made now. What there is nothing of yet before a second step, and of those what takes the most: the simpler things would use its stuff up for ever.
    public static List<Step> Can(Func<Food, int> have, List<Catch> all) => ((Thing[])Enum.GetValues(typeof(Thing)))
        .Where(t => Next(t) is { } s && s.Learnt(all) && Missing(s.needs, have).Count == 0).Select(t => Next(t).Value)
        .OrderBy(s => Level(s.thing)).ThenByDescending(s => s.needs.Length).ToList();

    public static List<(Food food, int many)> Missing(Food[] needs, Func<Food, int> have) =>
        needs.GroupBy(f => f).Select(g => (g.Key, g.Count() - have(g.Key))).Where(m => m.Item2 > 0).ToList();

    /// Speed of the longest throw, for a reach 6 and 12 in a hundred further. Up to a load of 1.5 s nothing changes, so that the hand need not learn the near throws anew.
    public static float Throw(float load) => 1 + 0.045f * Level(Thing.Line) * Math.Clamp((load - 1.5f) / 0.1f, 0, 1);
    /// Metres a second an empty float is wound home at: a little more with each oiling, twice that with the long handle and with the brass on its axle.
    static float Home(int reel) => 2.8f + 0.5f * reel + (reel > 2 ? 0.5f : 0) + (reel > 3 ? 0.6f : 0);
    /// The same as the hand does it, the handle held for so long with so much line out: slow at first, to draw the bait a little, and slow for the last metres, less so the better the rod lies in the hand.
    public static float Winds(float held, float line) => Winds(held, line, Level(Thing.Reel), Level(Thing.Grip));
    static float Winds(float held, float line, int reel, int grip)
    {
        const float slow = 0.95f; // Angler.Winding
        float begins = grip == 0 ? 0.6f : grip == 1 ? 0.45f : 0.3f, takes = grip == 0 ? 0.8f : grip == 1 ? 0.5f : 0.3f, ends = grip == 0 ? 1.2f : grip == 1 ? 2 : 3;
        return Math.Min(slow + (Home(reel) - slow) * Math.Clamp((held - begins) / takes, 0, 1), Math.Max(slow, (line - 1) * ends));
    }
    /// From how far out this angler winds an empty float home, on the whole: the figures are told for that.
    public static float Usual { get; private set; } = 25;
    public static void Far(float line) { if (line > 10) Usual += (Math.Min(line, 40) - Usual) * 0.3f; }
    /// Seconds in which an empty float comes home from there.
    public static float Empty(int reel, int grip)
    {
        float line = Usual, t = 0;
        for (; line > 1.2f; t += 0.01f) line -= Winds(t, line, reel, grip) * 0.01f;
        return t;
    }
    /// Turns of the crank a second for a line coming in so fast: 70 cm a turn, more of it once the hand cannot go round quicker.
    public static float Turns(float speed) => Math.Min(speed / 0.7f, 4.3f);
    /// Times the lantern's strength. The nearby ground stays as bright and the ring of light grows with the cube root, 14 and 26 in a hundred wider (Lantern.Slope):
    /// merely brighter, the eye took it back at once and nothing was seen of it.
    public static float Light => 1 + 0.5f * Level(Thing.Lantern);

    /// Times the slip of the blades in a stroke (HullSim.Firm): hands that do not slide pull harder, and oars a hand longer reach further.
    public static float Row => Firm(Level(Thing.Oar));
    /// The share of the water's drag left on the hull (HullSim.Rough), less once it is scraped and tarred.
    public static float Drag => Rough(Level(Thing.Hull));
    public static float Firm(int oar) => oar switch { 0 => 1, 1 => 1.07f, _ => 1.17f };
    public static float Rough(int hull) => hull switch { 0 => 1, 1 => 0.7f, _ => 0.5f };
    /// Seconds from the home shore to the island (387 m) and to deep water (82 m), by the steps of the hull and the oars; measured with HullSim, and HullTests holds them to it.
    static readonly (int island, int deep)[,] Trips = { { (96, 27), (91, 26), (85, 25) }, { (86, 26), (81, 25), (76, 23) }, { (78, 25), (74, 24), (70, 23) } };
    public static (int island, int deep) Trip(int oar, int hull) => Trips[Math.Min(hull, 2), Math.Min(oar, 2)];
    /// Times as quick a rod is taken up for another, with cord on the grip; a bait or a lure put on, with loops on the pouch.
    public static float Handy => Quick(Level(Thing.Grip));
    public static float Loose => Quick(Level(Thing.Loops));
    static float Quick(int level) => level == 0 ? 1 : level == 1 ? 1.25f : 1.6f;
    /// Times the light of the lantern on its pole at the bow: the brass behind it throws forward what went to the rower.
    public static float Shade => Level(Thing.Bowlamp) > 1 ? 1.5f : 1;
    /// How many fish the pole by the fire holds.
    public static int Hangs => 3 + 3 * Level(Thing.Rack);
    /// Times as fast one cools on the hair pad.
    public static float Cools => Level(Thing.Seat) > 1 ? 0.22f : 0.33f;
    /// Metres to which the bell of a rod on its rest is heard as loud as beside it (FishingSounds): only heard, nothing bites sooner for it.
    public static float Rings(int bell) => bell > 0 ? 26 : 16;
    /// How many things the pouch's cloth holds.
    public static int Room => 12 + 4 * Level(Thing.Cloth);

    public static string Name(Thing thing) => thing switch
    {
        Thing.Line => "줄", Thing.Reel => "릴", Thing.Lantern => "등불", Thing.Float => "찌", Thing.Oar => "배: 노", Thing.Cloth => "주머니 천", Thing.Rest => "낚싯대 받침", Thing.Seat => "털 방석", Thing.Crook => "등불 걸이",
        Thing.Trap => "통발", Thing.Grip => "낚싯대 손잡이", Thing.Loops => "주머니 고리", Thing.Rack => "생선 장대", Thing.Hull => "배: 바닥", Thing.Cradle => "배: 낚싯대 걸이", Thing.Bowlamp => "배: 뱃머리 등불", Thing.Smoker => "훈연대", Thing.Bell => "방울 걸이", Thing.Hoop => "버들 고리", Thing.Wall => "불 뒤 통나무 벽", Thing.Sign => "손잡이 새김", Thing.Spoon => "나무 숟가락", Thing.Woodfish => "나무 물고기", Thing.Rings => "낚싯대 실 고리", Thing.Window => "배: 창경", Thing.Plumb => "배: 수심추", Thing.Disgorger => "바늘빼기", _ => thing.ToString(),
    };
    /// Where it stands on the bench's sheet.
    public static Recipes.Group In(Thing thing) => thing switch
    {
        Thing.Line or Thing.Reel or Thing.Float or Thing.Rest or Thing.Grip or Thing.Hoop or Thing.Bell or Thing.Sign or Thing.Rings => Recipes.Group.Tackle,
        Thing.Trap or Thing.Disgorger or Thing.Loops => Recipes.Group.Bait, Thing.Spoon => Recipes.Group.Food, Thing.Oar or Thing.Hull or Thing.Cradle or Thing.Bowlamp or Thing.Window or Thing.Plumb => Recipes.Group.Boat, _ => Recipes.Group.Camp,
    };
    public static int Most(Thing thing) => Steps.Count(s => s.thing == thing);

    /// To half a second, as one feels it; finer only where both would read the same.
    static float Half(float s) => (float)Math.Round(s * 2) / 2;
    static string S(float s) => s.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "초";
    static string From(float before, float after) => Half(before) == Half(after) ? $"{S(before)}에서 {S(after)}" : $"{S(Half(before))}에서 {S(Half(after))}";
    /// What the next step of a thing brings, before and after, in figures; the rest of the gear as it is now.
    public static string Gain(Thing thing)
    {
        int n = Level(thing), reel = Level(Thing.Reel), grip = Level(Thing.Grip), oar = Level(Thing.Oar), hull = Level(Thing.Hull);
        static string Sooner((int island, int deep) was, (int island, int deep) now) => $"섬까지 {was.island}초에서 {now.island}초, 깊은 물까지 {was.deep}초에서 {now.deep}초";
        return thing switch
        {
            Thing.Line => $"가장 먼 던지기 {31 + 2 * n} m에서 {33 + 2 * n} m",
            Thing.Reel => "빈 찌 거두기 " + From(Empty(reel, grip), Empty(reel + 1, grip)),
            Thing.Lantern => $"불빛이 닿는 둘레 {(n == 0 ? "5 m에서 5.7" : n == 1 ? "5.7 m에서 6.3" : "6.3 m에서 6.8")} m",
            Thing.Float => "찌 굵기는 절반 남짓, 길이는 4분의 1 더 길게",
            Thing.Oar => Sooner(Trip(oar, hull), Trip(oar + 1, hull)),
            Thing.Hull => Sooner(Trip(oar, hull), Trip(oar, hull + 1)),
            Thing.Trap => "저녁에 담그면 아침에 피라미 두서너 마리",
            Thing.Cradle => "노를 저을 때 낚싯대를 뱃전에 걸어 둔다",
            Thing.Bowlamp => n == 0 ? "뱃머리에 등불을 걸어 밤에도 앞이 보인다" : "뱃머리 등불이 절반 더 밝다",
            Thing.Cloth => $"담는 것 {12 + 4 * n}개에서 {16 + 4 * n}개",
            Thing.Rest => $"들고 다니는 받침 {n}개에서 {n + 1}개",
            Thing.Seat => n == 0 ? "앉아서 몸이 식기까지 10분에서 30분" : "앉아서 몸이 식기까지 30분에서 45분",
            Thing.Crook => "물가 등불 높이 땅바닥에서 1 m",
            Thing.Grip => $"빈 찌 거두기 {From(Empty(reel, n), Empty(reel, n + 1))}, 낚싯대도 더 빨리 바꿔 든다",
            Thing.Loops => $"미끼 꿰기 {From(3.1f / Quick(n), 3.1f / Quick(n + 1))}, 루어도 더 빨리 간다",
            Thing.Rack => "말리는 생선 3마리에서 6마리",
            Thing.Smoker => $"생선 익히기 말리면 하루, 훈제는 {Smoke.Hours:0}시간",
            Thing.Wall => "불가에서 몸 녹이기 45초에서 23초, 온기는 3할 더 오래",
            Thing.Hoop => "9, 12, 15 m에서 던져 넣는 연습을 한다. 입질은 그대로다",
            Thing.Bell => $"방울이 또렷이 들리는 거리 {Rings(0):0} m에서 {Rings(1):0} m",
            Thing.Woodfish => "잡은 물고기를 본떠 작업대 위에 세워 둔다. 낚시는 그대로다",
            Thing.Rings => $"낚싯대마다 실 고리 {n}개에서 {n + 1}개. 그날이 낚싯대에 남고, 낚시는 그대로다",
            Thing.Window => n == 0 ? $"배에서 물속을 {Beds.Sight(1):0} m 깊이까지 들여다본다. 물고기는 모르고, 낚시는 그대로다" : $"들여다보이는 깊이 {Beds.Sight(1):0} m에서 {Beds.Sight(2):0} m",
            Thing.Plumb => n == 0 ? $"배에서 {Beds.Reach(1):0} m 깊이까지 잰다. 잰 데가 늘면 공책에 깊이 선이 그려진다. 낚시는 그대로다" : $"재는 깊이 {Beds.Reach(1):0} m에서 {Beds.Reach(2):0} m, 밤에도 잰다",
            Thing.Disgorger => $"깊이 걸린 바늘 빼기 {S(Half(2.75f + Swallowed.Fumbles))}에서 {S(Half(2.75f))}. 물고기가 물 밖에 덜 있는다",
            Thing.Spoon => "맛은 그대로다. 국을 젓고 떠먹을 때 쓴다",
            Thing.Sign => "들 때마다 보이는 내 낚싯대의 표다. 낚시는 그대로다",
            _ => "",
        };
    }

    /// What a thing nothing more is made for does now, and how far that is from the first day; "" when there is nothing to say.
    public static string Now(Thing thing)
    {
        int reel = Level(Thing.Reel), grip = Level(Thing.Grip), oar = Level(Thing.Oar), hull = Level(Thing.Hull);
        static string Quicker(float now, float first) => $"{S(Half(now))}, 처음보다 {S(Math.Max(0.5f, Half(first - now)))} 빠름";
        return thing switch
        {
            Thing.Line => "가장 먼 던지기 35 m, 처음보다 4 m 멀리",
            Thing.Reel => "빈 찌 거두기 " + Quicker(Empty(reel, grip), Empty(0, grip)),
            Thing.Lantern => "불빛이 닿는 둘레 6.8 m, 처음보다 1.8 m 넓게",
            Thing.Float => "손수 만든 깃대 찌, 처음 것의 절반 굵기",
            Thing.Cloth => "20개를 담음, 처음보다 8개 더",
            Thing.Rest => "받침 셋을 들고 다님",
            Thing.Seat => "앉으면 45분을 버팀, 맨 통나무에서는 10분",
            Thing.Crook => "물가 등불이 1 m 높이에 걸림",
            Thing.Grip => "빈 찌 거두기 " + Quicker(Empty(reel, grip), Empty(reel, 0)),
            Thing.Loops => "미끼 꿰기 " + Quicker(3.1f / Loose, 3.1f),
            Thing.Rack => "생선 여섯 마리를 말림, 처음보다 셋 더",
            Thing.Smoker => $"작은 물고기 셋이 {Smoke.Hours:0}시간이면 익음",
            Thing.Wall => "불가에서 23초면 몸이 녹음, 처음의 절반",
            Thing.Hoop => "야영지 앞 물가의 말뚝에서 E로 띄움" + (Hoops.Learnt == 0 ? "" : $", {Hoops.Far[Hoops.Learnt - 1]} m까지 익힘"),
            Thing.Bell => $"방울이 {Rings(1):0} m까지 또렷이 들림, 처음보다 {Rings(1) - Rings(0):0} m 멀리",
            Thing.Woodfish => "손수 깎은 산천어가 작업대 위에 서 있음",
            Thing.Rings => Deeds.Wound.Count == 0 ? "낚싯대마다 손수 감은 실 고리" : string.Join(", ", Deeds.Wound.Select(k => Deeds.Words(k).Replace("의 하루", "").Replace("의 한 마리", ""))),
            Thing.Spoon => "손수 깎은 숟가락으로 국을 먹음",
            Thing.Sign => "손수 새긴 물고기 두 마리, 하나는 앞쪽에 하나는 뒤쪽에",
            Thing.Oar or Thing.Hull => $"섬까지 {Trip(oar, hull).island}초, 처음보다 {Trip(0, 0).island - Trip(oar, hull).island}초 빠름",
            Thing.Trap => "불가에서 F로 들고, 개울에 저녁에 담갔다 아침에 걷음",
            Thing.Window => $"{Beds.Sight(2):0} m 깊이까지 보임" + (Beds.All.Count == 0 ? "" : $", 적어 둔 바닥 {Beds.All.Count}군데"),
            Thing.Plumb => $"{Beds.Reach(2):0} m 깊이까지 잼, 밤에도" + (Beds.Sounded == 0 ? "" : $", 잰 데 {Beds.Sounded}군데"),
            Thing.Disgorger => "깊이 걸린 바늘도 금방 빠짐",
            Thing.Cradle => "배에서 찌를 던지고 F로 걸쳐 둠",
            Thing.Bowlamp => Level(thing) > 1 ? "뱃머리 장대에 걸린 등불이 절반 더 밝음" : "등불을 들고 타면 뱃머리에 높이 걸림",
            _ => "",
        };
    }

    /// What a step takes, what one has of it, and where the rest lies.
    public static string Takes(Food[] needs, Func<Food, int> have) => string.Join(", ", needs.GroupBy(f => f).Select(g =>
        (Stuff.Name(g.Key) ?? g.Key switch { Food.Scrap => "생선 조각", Food.Feather => "깃털", Food.Hair => "사슴 털", _ => "잔가지" }) + $" {Math.Min(have(g.Key), g.Count())}/{g.Count()}" + (have(g.Key) >= g.Count() ? "" :
        g.Key switch { Food.Scrap => "(챙긴 물고기)", Food.Feather => "(물가)", Food.Hair => "(낮은 가지)", Food.Resin => "(길가 가문비 줄기)", >= Food.Tar => "(상인)", >= Food.Cord => "(작업대)", _ => "(숲)" })));

    static bool Closed(string word) => (word[^1] - '가') % 28 != 0;
    /// Where it lies, to one who asks for it.
    public static string Lies(Food food) => food switch
    {
        Food.Scrap => "생선 조각은 낚은 물고기를 챙기면 나옵니다", Food.Feather => "깃털은 물가를 따라 걷다 보면 떨어져 있습니다",
        Food.Hair => "사슴 털은 숲의 낮은 가지에 걸려 있습니다", Food.Resin => "송진은 야영지 곁 길가의 부러진 가문비 줄기에 흘러 있습니다", >= Food.Tar => $"{Stuff.Name(food)}{(Closed(Stuff.Name(food)) ? "은" : "는")} 상인에게 있습니다. 이틀이나 사흘에 한 번 아침에 배로 옵니다", _ => "잔가지는 숲 바닥의 마른 나무 밑에 있습니다",
    };

    static string Where(Food food) => food switch { Food.Scrap => "챙긴 물고기에서 생선 조각", Food.Feather => "물가에서 새 깃털", Food.Hair => "숲의 낮은 가지에서 사슴 털", Food.Resin => "야영지 곁 길가의 부러진 가문비 줄기에서 송진", >= Food.Tar => "상인에게서 " + Stuff.Name(food), >= Food.Cord => "작업대에서 " + Stuff.Name(food), _ => "숲에서 마른 잔가지" };

    /// The notebook's line: what it is, and that it can be made now or what is missing and where that lies.
    public static string Says(string does, Food[] needs, Func<Food, int> have) => Missing(needs, have) is { Count: > 0 } lacks
        ? $"{does}. 모자란 것: {string.Join(", ", lacks.Select(m => $"{Where(m.food)}{(m.many > 1 ? $" {m.many}개" : "")}"))}."
        : $"{does}. 불가의 작업대에서 지금 할 수 있다.";

    public static string Line(Thing thing, Func<Food, int> have, List<Catch> all) => Next(thing) is not { } s ? "더 손볼 데가 없다." : s.Learnt(all) ? Says(s.does, s.needs, have) : s.wonder + ".";
}
