using System;
using System.Collections.Generic;

/// What to do next, one thing at a time, worked out from the state of the journey alone. What the moment asks for (a fish to cook, a night to fish) goes before what is still new.
public static class Goals
{
    /// The state of the journey.
    public struct Now
    {
        public bool cast, afloat, shallow, fight, held, bag, roasting, log, laid, bare, lit, ate, bait, night, slept, rod, boat, brook, riffle, nearing, hearth; // brook: at a deep pool of it; riffle: beside it where it is shallow; afloat: a line is out; shallow: it lies where nothing bites; fight: a fish is on the line; held: one is in the hands or on its way there; bag: a fish to cook, also the one over the fire; log: in the hands or on the fire; laid: on the fire; bare: none left on the pile; rod: another than the float rod was taken; brook: one stands by it; nearing: half way there; hearth: one stands at the fire
        public bool camp, slung; // within 40 m of the fire; a lure or a fly rod is on the back
        public bool floats; // the float rod is on the back
        public bool away; // from any water one could cast into
        public bool stuck, weed; // the lure has caught on something; and that is weed, which wants the pull a stone does not
        public bool marked; // the ring to throw at lies on the water
        public bool casts; // the throw has begun
        public bool post; // at the brook, a few steps from the ring on the ground one throws from
        public bool worm, baited, empty; // bait in the pouch; bait on the hook of the float in the hand; none on it, and one has learned what it is for
        public bool rain; // it falls now
        public bool trader; // the trader's boat lies at the camp, nothing was ever bartered, and on this visit one has not come with empty hands
        public bool falls, wood; // not been to the fall yet; nor to the drowned wood, and it is evening
        public bool bench; // the bench by the fire has not been looked at yet
        public int trap; // the first time with it: 1 it lies by the fire and it is the hour to lay it, 2 in the arms, 3 in the brook, and a night has gone by
        public bool dry; // the rig has come down on land
        public bool lost; // the lure rod's line ends in nothing
        public int spares; // lures in the pocket
        public string match; // the box's fly like the insects over the water, while another is tied on
        public bool nymph; // the sinking fly on its line
        public bool took; // a fish has the lure in its mouth, or is at the float: the strike comes before all else
        public bool soft; // a fish has the fly and only plucks at it: no waiting then
        public bool aboard, rowing, over, moored; // one sits in the boat; with the oars in the hands; over water where fish bite; on its anchor
        public int lamp; // the lantern: 0 in the camp, 1 in the hand, 2 set down at the water
        public int way; // the rod in the hand, as Tackle has them: 0 the float, 1 the fly, 2 the lure
        public int fish, kinds, stream, dark; // caught: all, of how many kinds, in running water, by night
        public string ground; // where the fish gather today
        public string wish, wishAt, rig; // the first of the day's wishes (Wishes) still open, and where; null when there is none; what to go back with
        public string ready, readyKeys, readyAt; // what to have ready for the fish one is after (Quarry), before its hour; null when nothing
        public bool ledger, waits, beside, rings; // beside: and one is within reach of it; the lead is on instead of the float; the rod lies on its rest; there a fish draws at it, and one stands near
        public bool lead, onWorm, there; // of the fish that is gone back for: it wants the lead and the float is on; it wants a worm; one stands by its water
        public int tea; // cups in the thermos
        public bool soup, dried; // soup in it; a dried fish in the pouch, in the cold and not eaten yet
        public int seat; // of one's own at the water: 1 a few steps off, 2 one sits on it
        public int noon; // the fish to be seen at noon: 1 the way there, 2 at the pool and not found yet, 3 found, 4 frightened off
        public bool old; // that wish is one of the two old fish, which a wader or a fly on its head puts down
        public string care; // and what losing it has taught, said beside how to cast
        public bool back, wormless; // that wish is to go back for a fish that got away, and it is the hour for it now; it was on a worm and there is none
    }

    public struct Goal { public string key, words, keys, where; } // keys: how it is done, in the names of the keyboard (Controls.Words)

    /// How many kinds the notebook has a page for.
    public const int Kinds = 14;
    /// Names the guide finds a place for.
    public const string Bank = "물가", Fire = "모닥불", Pile = "장작더미", Block = "도끼", Bed = "침낭", Rest = "낚싯대 받침", Stream = "개울", Boat = "배", Bait = "미끼", Ground = "오늘의 자리", Reeds = "갈대", Lamp = "등불", Fork = "꽂힌 받침", Rack = "말리는 장대", Pot = "냄비", Sunny = "볕 드는 웅덩이", Bench = "작업대", Trader = "상인의 배", Trap = "통발", Smoker = "훈연대", Cradle = "낚싯대 걸이", Crook = "등불 걸이", LogWall = "통나무 벽", Bell = "받침의 방울", Hoop = "버들 고리", OldFloat = "옛 찌", Pole = "등불 장대", Twigs = "잔가지", Feather = "깃털", Hair = "사슴 털";

    /// Whoever walks to the brook comes there at nightfall and stays for its first fish: the lantern stands at the camp, 180 m back.
    static bool Stays(Now s) => (s.brook || s.riffle) && s.rod && s.stream == 0;

    /// How the rod in the hand is cast, and what to do with its line in the water: the float is watched, the fly left to drift, the lure wound in.
    static string Throw(Now s) => s.post ? "땅의 '설 자리'로 걸어가 고리 안에 서기" : s.way == 1 && s.match != null && !s.post ? $"물 위의 날벌레와 다른 파리다. 휠  {s.match}로 바꿔 달기" : s.way == 1 ? (s.brook && s.marked ? "'던질 곳'을 보며 " : "") + "왼쪽 버튼을 누르고 하나, 둘 센 뒤 놓아 던지기"
        : s.brook && s.marked ? "'던질 곳'을 보며 왼쪽 버튼을 누르고 있다가, 하늘색 고리가 거기 들어가자마자 놓기"
        : s.brook ? "왼쪽 버튼을 누르고 있다가, 하늘색 고리가 물 위에 있을 때 놓아 던지기" // it runs over the pool in a second
        : s.marked ? "'던질 곳'을 보며 왼쪽 버튼을 누르고 있다가, 하늘색 고리가 거기 닿으면 놓기" // two rings: which of them moves was not known before the button was down
        : "왼쪽 버튼을 누르고 있다가, 하늘색 고리가 먼 물에 닿으면 놓아 던지기";
    /// Before the cast: nobody throws from the tent. The key was named 18 m from the water, and whoever pressed it there had the float on the grass and was told to watch it.
    static string Out(Now s) => s.dry ? "물에 닿지 않았다. 오른쪽 버튼으로 끝까지 감고, " + (s.away ? "물가까지 걸어가 던지기" : "물을 보고 다시 던지기") : s.away ? "W  앞으로 걷기   물가에 닿으면 던지기" : null;
    /// Away from the brook, on foot, whatever the rod: the fish of the task is not to be had here.
    public static bool ToBrook(Now s) => !s.brook && !s.riffle && !s.aboard && !s.waits; // one who has laid the rod down waits here
    static string Thin(Now s) => "여기는 얕아 물지 않는다. 오른쪽 버튼을 누르고 줄을 끝까지 감은 뒤, " + (s.way == 1 ? "개울의 깊은 웅덩이로 가기" : (s.marked ? "'던질 곳'까지 " : "") + "더 멀리 던지기"); // the fly line reaches no deep water from the lake's shore
    // The line of words said "too shallow" while the corner said to let it drift (the reader of 2026-12-28).
    static string Fish(Now s) => s.shallow && !s.brook && !s.took && !s.soft && !s.stuck ? Thin(s) : s.way switch
    {
        1 when s.match != null && !s.soft => $"물 위의 날벌레와 다른 파리라 물지 않는다. 오른쪽 버튼으로 줄을 끝까지 감고, 휠로 {s.match} 달기", // of forty drifts at dusk none was taken with the wrong one, 21 with the right one (WalkCheck.RodCount)
        1 => s.soft ? "약한 입질: 바로 왼쪽 버튼을 눌러 채기" : s.nymph ? "저절로 흐르게 두다가, 물에 뜬 털뭉치가 멈칫하면 바로 왼쪽 버튼을 눌러 채기" : "저절로 흐르게 두다가, 물이 튀며 파리가 사라지면 '하나' 하고 왼쪽 버튼을 눌러 채기",
        2 when s.stuck && s.weed => "오른쪽 버튼을 누른 채 꾸준히 감아 물풀 뜯어내기",
        2 when s.stuck => "감지 말고, 왼쪽 버튼으로 톡톡 털어 빼기",
        2 when s.took => "물었다! 지금 왼쪽 버튼을 눌러 채기", // said beforehand too, one button had two meanings in one line (the reader of 2026-12-28)
        2 when s.brook => "오른쪽 버튼으로 감으면서 왼쪽 버튼을 톡톡 눌러 루어 튕기기", // the quick fish of running water strike at a darting thing; wound without it, not one took it (WalkCheck.LureWhy)
        2 => "오른쪽 버튼을 누르고 감아 루어를 헤엄치게 하기",
        _ when s.waits => s.rings ? "왼쪽 버튼  지금 채기" : Waits(s),
        _ when s.ledger => "F  낚싯대를 걸쳐 두고 방울 듣기   낚싯대 끝이 쑥 끌려가면 왼쪽 버튼으로 채기", // there is no float to be watched
        _ => "찌가 톡톡 흔들리면 기다리고, 쑥 잠기면 왼쪽 버튼으로 채기(낚싯대를 휙 당기기)",
    };

    /// With the rod on its rest both hands are free: what is good to do beside it, and what ends the wait.
    static string Waits(Now s) => (s.lamp == 1 ? "E  곁에 등불 내려놓기" : s.seat == 1 ? "통나무를 보고 E  앉기" : s.dried ? "Tab  말린 생선 꺼내 먹기" : s.tea > 0 ? $"T  보온병의 {(s.soup ? "국" : "차")} 마시기" : "N  수첩 펴기") + "   방울이 세게 울리면 왼쪽 버튼으로 채기";

    /// Setting out for the bank by night one takes the lantern along: from there it is a walk back in the dark.
    static bool Lampless(Now s) => s.back && s.night && s.lamp == 0 && s.camp && !s.afloat && !s.aboard && !s.wormless;

    /// The rod and rig that a plan names, when they are not in the hand yet: "님프로" alone says nothing to one who never held a fly rod.
    static string Take(Now s)
    {
        string with = string.IsNullOrEmpty(s.rig) ? s.wish ?? "" : s.rig;
        int way = with.Contains("님프로") || with.Contains("파리로") ? 1 : with.Contains("루어로") ? 2 : with.Contains("봉돌로") || with.Contains("찌로") ? 0 : -1;
        if (way < 0 || way == s.way) return with.Contains("님프로") && !s.nymph ? "휠  님프(가라앉는 파리) 달기" : null;
        return way == 0 && s.floats ? "Q  찌낚싯대로 바꾸기" : (s.slung ? "Q로 바꾸거나 " : "") + $"야영지 받침에서 {(way == 0 ? "찌낚싯대" : way == 1 ? "플라이(깃털 파리) 낚싯대" : "루어 낚싯대")} 들기";
    }

    /// Later nights by the lake: the day's errands, the brook and the boat, wait for the light. All the more what one has begun: nobody by the water is sent away from it.
    static bool Late(Now s) => s.night && !s.back && !s.brook && !s.riffle && !s.aboard && (!s.away || s.camp) && !(s.bait && s.stream > 0 && s.boat);

    /// Towards the fish that is gone back for, one step at a time: the notebook has the plan, but which key comes now it does not say.
    static string Towards(Now s) => s.old && s.there && !s.afloat && Take(s) == null && !Lampless(s) ? Out(s) ?? (s.way == 1 ? "멀찍이 서서 왼쪽 버튼을 누르고 하나, 둘 센 뒤, 그 자리 곁에 놓기" : "멀찍이 서서 왼쪽 버튼을 누르고, 하늘색 고리가 그 자리에 닿으면 놓기") + (s.care == null ? "" : "   " + s.care)
        : s.afloat ? Fish(s) : s.wormless ? "먼저 돌이나 나무토막을 들춰 지렁이 찾기" : Lampless(s) ? "먼저 등불을 보고 E로 들기"
        : s.rig == "" && s.lamp != 1 ? s.there ? Throw(s) : "N  수첩 보기   M  지도 보기" // a larger one of a kind one knows: with whatever one likes
        : s.there && s.onWorm && s.floats && s.lamp != 1 ? "Q  찌낚싯대로 바꾸기"
        : s.night && s.lamp == 1 && !s.aboard ? "물가로 가서, 바닥을 보고 E로 내려놓기" : Take(s) is { } take ? take + "   M  지도 보기" : !s.there ? $"{s.rig}   N  수첩 보기   M  지도 보기" : s.way != 0 ? Throw(s)
        : s.lead ? "휠  찌 대신 봉돌(납 추) 달기" : s.onWorm && !s.baited ? "Tab  주머니에서 지렁이 고르기" : s.onWorm ? Throw(s) : $"{s.rig}   N  수첩 보기   M  지도 보기";

    static readonly (string key, string where, Func<Now, bool> fits, Func<Now, bool> done, Func<Now, string> words, Func<Now, string> keys)[] all =
    {
        ("fight", "", s => s.fight, _ => false, _ => "물고기 끌어오기", _ => "오른쪽 버튼을 누르고 감기   달아나 줄이 풀리면 손 떼기"),
        ("held", "", s => s.held, _ => false, _ => "잡은 물고기를 챙기거나 놓아주기", s => s.slept ? "챙긴 물고기는 구워 먹거나, 상인의 배가 오면 물건과 바꿉니다" : s.ate ? "챙긴 물고기는 구워 먹거나, 아침에 오는 상인의 물건과 바꿉니다" : "챙긴 물고기는 모닥불에서 구워 먹습니다"),
        ("spare", "", s => s.lost && s.spares > 0, _ => false, _ => "새 루어 달기", s => $"휠  주머니에서 꺼내 달기   여벌 {s.spares}개"),
        ("lure", Rest, s => s.lost, _ => false, _ => "새 루어 달기", _ => "낚싯대 받침에 걸린 루어를 보고 E"),
        ("boat out", "섬", s => s.aboard && !s.fight, s => s.boat, s => s.over ? "배를 세우고 낚시하기" : "섬 쪽으로 노 저어 나가기", s =>
            !s.over ? s.rowing ? "W  앞으로   Shift  힘껏   A D  돌기   S  멈추기, 뒤로" : "W  노 잡고 젓기" : s.rowing ? "W에서 손을 떼고, 배가 느려지면 E  노 거두기" : s.moored ? Throw(s) : "앞을 보고 E  닻 내리기"),
        ("cast", Bank, _ => true, s => s.cast || s.fish > 0, s => $"물가에 서서 {(s.way == 1 ? "파리를" : s.way == 2 ? "루어를" : "찌를")} 던지기", s => Out(s) ?? Throw(s)),
        ("first", Bank, _ => true, s => s.fish > 0, _ => "첫 물고기 낚기", s => s.shallow && !s.took ? Thin(s) : s.afloat ? Fish(s) : Out(s) ?? Throw(s)),
        ("chop", Block, s => s.bag && !s.ate && !s.lit && !s.log && s.bare, s => !s.bare, _ => "통나무를 쪼개 장작 만들기", _ => "도끼가 박힌 나무토막을 보고 E"),
        ("log", Pile, s => s.bag && !s.ate && !s.lit, s => s.log || s.lit, _ => "장작더미에서 장작 가져오기", s => s.hearth ? "장작더미를 보고 E" : "장작더미 앞까지 걸어가 E"),
        ("fire", Fire, s => s.bag && !s.ate, s => s.lit, _ => "모닥불에 불 피우기", s => (s.hearth ? "모닥불을 보고" : "모닥불 앞까지 걸어가") + (s.laid ? " E  불 붙이기" : " E로 장작을 넣고, 다시 E로 불 붙이기")),
        ("cook", Fire, s => s.bag, s => s.ate, s => s.roasting ? "꼬치를 돌려 굽고, 익으면 먹기" : "모닥불에서 물고기 굽기", s => s.roasting ? "왼쪽 버튼  돌리기   휠  들기, 낮추기   익으면 E  먹기" : "타는 모닥불을 보고 E"),
        // The rod on its rest and one beside it: that is what one does now, whatever else is still new.
        ("wait", "", s => s.waits && s.beside && !s.back, _ => false, _ => "방울 소리 기다리기", Fish),
        // Gone by three, so before what waits.
        ("trader", Trader, s => s.trader && !s.afloat && !s.back && !Stays(s), s => !s.trader, _ => "상인의 배에 가 보기", s => (s.bag ? "야영지 물가의 상인을 보고 E  물고기를 물건과 바꾸기" : "물고기를 한 마리 챙겨, 야영지 물가의 상인을 보고 E") + "   오후 세 시에 떠난다"),
        ("bench", Bench, s => s.bench && s.ate && s.camp && !s.night && !s.afloat && !s.aboard && !s.back, s => !s.bench, _ => "불가의 작업대에서 첫 물건 만들기", _ => "작업대를 보고 E   낚싯대 받침은 바로 만들 수 있다"),
        ("trap", Trap, s => s.trap > 0 && !s.afloat && !s.aboard && !s.back && (s.trap == 2 || !s.night), _ => false, s => s.trap switch { 1 => "저녁에 개울에 통발 담그기", 2 => "느린 물에 통발 담그기", _ => "밤새 담근 통발 걷기" },
            s => s.trap switch { 1 => "모닥불 곁의 통발을 보고 F  들기", 2 => "개울 굽이의 물속을 보고 E  담그기", _ => "개울에 잠긴 통발을 보고 E  걷기" }),
        ("dark", Bank, s => s.night && !s.back && !Stays(s), /* a fish to be gone for now leads through the same steps, and further */ s => s.dark > 0, s => s.lamp == 2 ? "등불 곁에서 밤낚시 하기" : s.lamp == 1 && s.aboard ? "배에 등불을 놓고 밤낚시 하기" : "물가에 등불을 내려놓고 밤낚시 하기", s => s.lamp switch { 0 when s.afloat => Fish(s), /* the line in the water first: the lantern cannot be seen from there */ 0 => "등불을 보고 E로 들기", 1 => s.aboard ? "E  배에 등불 놓기" : "물가로 가서, 바닥을 보고 E로 내려놓기", _ => s.afloat ? Fish(s) : Throw(s) }),
        ("sleep", Bed, s => s.night && !s.back && !Stays(s), s => s.slept, _ => "더 낚거나, 침낭에서 자기", s => s.afloat ? Fish(s) : s.lamp switch { 2 when !s.aboard => "등불을 들고 야영지로 가서, 침낭을 보고 E", 1 => "야영지에 등불을 내려놓고, 침낭을 보고 E", _ => "침낭을 보고 E" }),
        ("late", Bank, Late, _ => false, _ => "밤낚시를 하거나, 침낭에서 자기", s => s.afloat ? Fish(s) : s.lamp switch { 1 => "물가로 가서, 바닥을 보고 E로 내려놓기", 2 => Throw(s), _ => "등불을 보고 E로 들기   자려면 침낭을 보고 E" }),
        // Found, threaded, thrown here, and a fish on it or a good while without one, or a lure or a fly thrown instead (Guide): with the worm in the pouch it was ticked off, and one was sent to the brook before it had been on the hook.
        ("bait", Bait, _ => true, s => s.bait, s => s.baited ? s.afloat ? "미끼를 단 찌 지켜보기" : "미끼를 단 찌를 물에 던지기" : s.worm ? "주머니의 미끼를 바늘에 꿰기" : "돌이나 나무토막을 들춰 미끼 찾기", s => s.baited ? s.afloat ? Fish(s) : Throw(s) : s.worm ? s.way != 0 ? "찌낚싯대를 들고   Tab  주머니에서 미끼 고르기" : s.afloat ? "오른쪽 버튼  찌 감아 들이기   Tab  주머니에서 미끼 고르기" : "Tab  주머니에서 미끼 고르기" : "호숫가 길의 썩은 나무토막이나 개울의 납작한 돌을 보고 E"),
        // Its hour is short, so it goes before what can be done at any time.
        ("back", "", s => s.back, _ => false, s => s.wish, Towards),
        ("noon", Sunny, s => s.noon > 0 && !s.aboard, _ => false, s => s.noon switch { 1 => "한낮 개울에서 물고기를 눈으로 찾기", 2 => "바닥에서 미끄러지는 그림자 찾기", 3 => "그림자 위쪽에 던져 흘려보내기", _ => "달아난 물고기 기다리기" },
            s => s.noon == 4 ? "가만히 서 있으면 몇 분 안에 제자리로 돌아온다" : s.afloat ? Fish(s) : s.noon switch { 1 => "뛰지 말고 다가가기   M  지도 보기", 2 => s.post ? "땅의 '설 자리'로 천천히 걸어가 멈춰 서기" : "가만히 서서 물속 바닥을 보기", _ => Throw(s) }),
        ("ready", "", s => s.ready != null && !s.afloat, _ => false, s => s.ready, s => s.readyKeys),
        ("rod", Rest, s => s.stream == 0, s => s.rod, _ => "받침에서 개울에 가져갈 새 낚싯대 들기", _ => "루어(가짜 물고기)나 플라이(깃털 파리) 낚싯대를 보고 E   찌낚싯대는 등에 메고 간다"),
        ("stream", Stream, _ => true, s => s.stream > 0, _ => "개울에서 물고기 낚기", s => s.afloat ? ToBrook(s) && !s.took && !s.soft && !s.stuck ? "여기는 호수다. 먼저 오른쪽 버튼을 누르고 줄을 끝까지 감은 뒤, 개울로 걸어가기" : Fish(s) : s.brook ? (s.post || s.marked || s.casts || s.way == 1 && s.match != null ? "" : "웅덩이의 하류 쪽 끝에 서서, 상류 쪽으로 ") + Throw(s) + (s.way == 2 && s.floats && !s.post ? "   Q  찌낚싯대로 바꾸기" : "") : s.riffle ? "물을 거슬러 깊은 웅덩이까지 올라가기" : "'개울' 푯말을 따라 걷기   Shift  달리기   M  지도 보기"),
        // Two places a minute off that nothing led to but their signs.
        ("falls", "폭포", s => s.falls && !s.night && !s.aboard, s => !s.falls, _ => "폭포 밑까지 올라가 보기", s => s.afloat ? Fish(s) : "'폭포' 푯말을 따라 걷기   M  지도 보기"),
        ("wood", "잠긴 나무", s => s.wood && !s.night && !s.aboard, s => !s.wood, _ => "저녁에 잠긴 나무에서 낚시하기", s => s.afloat ? Fish(s) : "'잠긴 나무' 푯말을 따라 걷기   M  지도 보기"),
        ("boat", Boat, _ => true, s => s.boat, _ => "배를 타고 섬 쪽으로 나가기", _ => "배를 보고 E,  W S  노 젓기   A D  돌기"),
        ("wish", "", s => s.wish != null, _ => false, s => s.wish, s => s.afloat ? Fish(s) : (Take(s) ?? "N  오늘 해 볼 것") + "   M  지도 보기"),
        ("kinds", Ground, _ => true, s => s.kinds >= Kinds, s => $"새 물고기 찾기  {s.kinds} / {Kinds}", s => $"오늘은 {s.ground}에 모인다   M  지도 보기"),
        ("ground", Ground, _ => true, _ => false, s => $"오늘 물고기는 {s.ground}에 모인다", _ => "M  지도 보기"),
    };

    public static Goal Next(Now s)
    {
        foreach (var (key, where, fits, done, words, keys) in all)
        {
            if (!fits(s) || done(s)) continue;
            string there = key == "back" && Lampless(s) ? Lamp : key is "wish" or "back" ? s.wishAt : key == "ready" ? s.readyAt : key is "dark" or "late" && s.lamp == 0 ? Lamp : key == "bait" && s.baited ? s.brook ? "" : Bank : key == "bait" && s.worm ? "" : key == "boat out" && s.over || s.aboard && where == Bank ? "" : where;
            // What is to be done ashore begins with the way back.
            bool ashore = s.aboard && there != "" && there != Ground && key is not ("boat out" or "wish" or "back");
            return new Goal { key = key, where = there, words = words(s), keys = ashore ? Back(s) : keys(s) };
        }
        return default; // the last one always fits
    }

    static string Back(Now s) => s.afloat ? "오른쪽 버튼  줄 감기   다 감으면 W  노 잡기" : s.rowing ? "물가로 저어 가, 배가 느려지면 E  내리기" : "W  노 잡기   물가에 대고 E  내리기";

    /// Whether what `key` asks for has been done: the line is ticked off, and not only changed for something more pressing.
    public static bool Done(string key, Now s) => Array.Find(all, g => g.key == key) is { done: { } done } && done(s);

    /// What is worth a sentence at the place one has come to, each once in a journey, or a null key. What the goal in the corner says already is only said here without it.
    public static (string key, string words) Beside(Now s, string goal, bool alone)
    {
        // In the boat: how to stop and to stay is in the corner; how to come back is asked when the line is in again.
        if (s.aboard)
            return s.fight || s.held || s.afloat ? default
                : s.boat ? s.rowing ? default : ("boat back", $"돌아갈 때는 W로 노를 잡아 {(s.night ? "" : "빨간 담요가 걸린 ")}물가로 저어 가고, 배가 느려지면 E로 내립니다")
                : !alone || !s.over || s.moored ? default
                : s.rowing ? ("boat stop", "여기쯤이면 물고기가 있다. W에서 손을 떼고, 배가 느려지면 E로 노를 거두세요") : ("boat moor", "앞을 보고 E를 누르면 닻을 내린다. 닻이 없으면 배가 바람에 떠내려갑니다");
        if (s.noon > 0) return default; // the pool has its own words
        if (alone && goal == "cast" && s.away && !s.dry) return ("to water", "호수 물가까지 걸어가 물을 보고 서면 낚싯대를 던질 수 있습니다");
        if (alone && s.hearth && goal == "boat") return ("boat here", "물가에 배가 있다. 배를 보고 E를 누르면 밀고 타서, 섬까지 저어 갈 수 있습니다");
        // Forty casts each at nine: the float had a bite at every one, the fly at eleven, the lure at none (WalkCheck.RodCount). Here it was said that the float is the wrong rod.
        if (s.brook && goal == "stream" && s.way == 2 && s.floats && !s.afloat) return ("float 개울", "루어는 천천히 익혀도 됩니다. 개울에서는 찌를 더 빨리 무니, 먼저 한 마리 낚고 싶으면 Q로 찌낚싯대를 드세요");
        if (alone && goal == "rod" && s.camp) return ("brook rods", "다음은 개울의 송어다. 루어(가짜 물고기)나 플라이(깃털 파리)를 써 볼 차례니, 낚싯대 받침을 보고 E로 하나 드세요. 쓰던 찌는 등에 멥니다");
        if (alone && goal == "stream" && s.camp) return ("way to 개울", "호수를 오른쪽에 두고 '개울' 푯말을 따라가면 깊은 웅덩이가 있는 개울이다");
        if (s.brook) return ("at 개울", s.rod ? "개울에 닿았다. 송어는 물살이 느린 깊은 웅덩이와, 큰 돌 바로 아래, 물이 흘러 내려가는 쪽의 잔잔한 곳에 머문다" + (alone && s.way != 1 ? ". 왼쪽 버튼을 짧게 누르면 웅덩이에, 오래 누르면 건너편 뭍에 떨어집니다" : "") : "개울에 닿았다. 송어는 깊은 웅덩이에 선다. 찌로도 잘 물고, 루어나 플라이는 야영지의 낚싯대 받침에 있다");
        if (s.riffle && goal == "stream") return ("shallow 개울", "여기는 얕아 물고기가 없다. 물을 거슬러 조금 올라가면 물빛이 짙은 웅덩이가 있다");
        if (s.nearing && goal == "stream") return ("to 개울", s.night ? "길가의 옅은 돌을 따라가면 개울이다. 물소리가 커지는 쪽이다" : "어두운 숲 앞에 줄지어 선 밝은 나무들이 개울가다. 길을 따라가면 닿는다");
        if (goal == "dark" && s.lamp == 2) return ("lamp set", "작은 물고기는 불빛에 모이고, 큰 물고기는 그 가장자리에서 노린다. 빛이 끝나는 어두운 물로 던지세요");
        if (alone && goal == "dark" && (s.lamp == 1 || s.hearth)) return s.lamp == 1 ? ("lamp in hand", "등불을 물가로 가져가, 바닥을 보고 E로 내려놓으세요") : ("night", "어두워졌다. 등불을 보고 E로 들어 물가에 내려놓으면 밤낚시를 할 수 있습니다");
        if (alone && goal == "sleep") return ("bed", $"밤낚시는 더 해도 된다. 졸리면 {(s.lamp == 2 ? "등불을 들고 " : "")}야영지로 돌아가 침낭을 보고 E로 누우세요");
        // The old trunk by the path is seen from the tent and from the bank (PlacesBuilder), what it is for is not.
        if (alone && goal == "bait" && s.camp && !s.worm && !s.baited && !s.afloat) return ("morning bait", "야영지와 물가 사이 길가에 쓰러진 줄기가 있다. 그 곁의 썩은 나무토막을 보고 E로 들추면 지렁이가 있습니다");
        if (!alone || !s.hearth || !s.bag || s.ate || s.roasting || s.log && !s.laid && !s.lit) return default; // log: one in the hand or in the fire
        if (s.lit) return ("cook here", "가방에 물고기가 있다. 타는 모닥불을 보고 E를 누르면 구울 수 있습니다");
        if (s.laid) return ("light here", "물고기를 구우려면 불이 있어야 한다. 모닥불을 보고 E로 불을 붙이세요");
        return ("wood here", s.bare ? "물고기를 구우려면 장작이 있어야 한다. 도끼가 박힌 나무토막을 보고 E로 통나무를 쪼개세요" : "물고기를 구우려면 장작이 있어야 한다. 장작더미를 보고 E로 들어 모닥불에 넣으세요");
    }

    /// The hook without bait: a fish took it or was caught on it, and nothing said so; the float stood over a bare hook until night.
    public static (string key, string words) Hook(Now s) => !s.empty || s.fight || s.held || s.hearth ? default // by the fire one cooks
        : s.worm ? ("hook bare", (s.afloat ? "바늘이 비었다. 오른쪽 버튼으로 찌를 감아 들이고, " : "바늘이 비었다. ") + "Tab으로 주머니를 펴서 새 미끼를 꿰세요")
        : ("bait out", "바늘에 미끼가 없다. 맨 바늘에는 입질이 뜸하다. 썩은 나무토막을 들추면 지렁이가 있습니다");

    /// Rain falls on the second day for sure, and whoever has never camped packs up: what it is good for, and what the fire needs in it.
    public static (string key, string words) Wet(Now s) => !s.rain || s.fight || s.held ? default
        : s.hearth && s.lit ? ("rain fire", "비에 불이 약해진다. 장작을 넉넉히 넣어 두면 빗속에서도 구울 수 있습니다")
        : ("rain", "비가 온다. 비 오는 동안과 막 갠 뒤에는 물고기가 더 잘 문다. 걷지 말고 계속 던져 보세요");

    /// What has just been made and stands somewhere: shown first, whatever else is told of meanwhile.
    public static bool Made(string place) => place is Trap or Smoker or Cradle or Pole or Crook or LogWall or Bell or Hoop;

    static readonly (string word, string place)[] named =
    {
        ("버들 고리를 엮어", Hoop), ("옛 찌가", OldFloat), ("통발을 엮어", Trap), ("훈연대를 세웠다", Smoker), ("낚싯대 걸이를 만들어", Cradle), ("등불 장대를 만들어", Pole), ("놋쇠 갓을 달았다", Pole), ("등불 걸이를 만들었다. 도끼", Block), ("등불 걸이를 만들었다", Crook), ("통나무 벽을 세웠다", LogWall), ("받침마다 방울을", Bell), ("낚싯대 받침을 만들었다", Bank), ("상인의 배", Trader), ("꽂힌 받침", Fork), ("작업대", Bench), ("모닥불 옆 장대", Rack), ("냄비에 물을 떠", Pot), ("썩은 나무토막", Bait), ("도끼", Block), // before the wood that is split with it
        ("모여 먹는다", Ground), ("자리를 옮기거나", Ground), ("그쪽으로 옮겨", Ground), ("갈대", Reeds), ("쓰러진 전나무 끝", "쓰러진 전나무 끝"), // the ground's own name may hold another place
        ("개울 어귀", Stream), ("개울", Stream), ("폭포", "폭포"), ("거울 못", "거울 못"), ("연못", "거울 못"), ("산정 호수", "산정 호수"), ("섬", "섬"), ("북쪽 만", "잠긴 나무"), ("잠긴 나무", "잠긴 나무"), ("바람 고개", "바람 고개"), ("연습 절벽", "연습 절벽"), ("북벽", "북벽"),
        ("온천", "산속 온천"), ("대피소", "대피소"), ("낚싯대 받침", Rest), ("야영지 받침", Rest), ("야영지", "야영지"), ("모닥불", Fire), ("장작", Pile), ("침낭", Bed), ("배를", Boat), ("배에", Boat),
    };

    /// What is said on coming to a place, and the place it tells of: one leads to the next, as in the pages of the journal. The tarn behind the summit is told of nowhere.
    public static readonly Dictionary<string, (string words, string next)> Onward = new()
    {
        ["폭포"] = ("폭포에 닿았다. 동쪽 숲 너머에는 산속 온천이 있다", "산속 온천"),
        ["산속 온천"] = ("산속 온천에 닿았다. 김이 오르는 물을 보고 E를 누르면 몸을 담근다", null),
        ["섬"] = ("섬에 닿았다. 깡통에 앞서 온 사람들의 쪽지가 있다", null),
        ["잠긴 나무"] = ("잠긴 나무에 닿았다. 여기서 산으로 오르면 바람 고개다", "바람 고개"),
        ["바람 고개"] = ("바람 고개에 닿았다. 더 오르면 거울 못이 있다", "거울 못"),
        ["거울 못"] = ("거울 못에 닿았다. 물이 넘쳐 흐르는 쪽으로 내려가면 대피소다", "대피소"),
        ["대피소"] = ("대피소에 닿았다. 그 위로 북벽이 서 있다", "북벽"),
        ["북벽"] = ("북벽 밑에 닿았다. 바위를 타면 정상이다. 야영지 뒤 연습 절벽에서 먼저 익히세요", "정상"),
        ["연습 절벽"] = ("연습 절벽이다. 바위에 다가가 E를 누르면 잡고 오른다. 흰 손자국이 난 턱을 따라가면 위까지 닿는다", null),
    };

    /// The place that words on screen speak of, or null. Of several the one that stands first in the table: the rod rest in the camp, not the camp.
    public static string Named(string text)
    {
        foreach (var (word, place) in named)
        {
            int i = text.IndexOf(word, StringComparison.Ordinal);
            if (i < 0 || i > 0 && char.IsLetter(text[i - 1])) continue; // only where a word begins: no 섬 in 어섬푸레
            if (!text.AsSpan(i + word.Length).StartsWith("에 닿았다")) return place; // where one stands needs no mark, the place told of next does
        }
        return null;
    }
}
