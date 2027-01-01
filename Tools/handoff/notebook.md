# notebook: what a player learns, and why go fishing again tomorrow

One game day is 40 minutes of play. Weather, hatches, moon and feeding grounds come from the clock alone, so the days below are the same in every journey.

## Before this work (integrate ab2fa51)
- **Day 1 (40 min).** Learns the float, the first trout or minnow, letting go, that the notebook exists. The notebook has thirteen outlines and a map: reasons enough.
- **Day 3 (2 h).** First rain (day 2, 13 to 17 h), the brook in spate, midge and mayfly hatches, the old trout rolling, lures and flies. Each is explained by one hint that stays 6 to 9 seconds, once in the life of the save. The notebook writes none of it down: it has only what was landed, by kind.
- **Day 7 (4 h 40).** Most kinds that bite by day are met. Full moon on day 8 and the first crucian spawn on day 10 are announced once; a player asleep or looking elsewhere never hears of them. "omen rain" was told on the evening of day 2 and never again, so from day 3 the evening sky is there to be read but nothing tells the player that they could. **Here the reasons run out:** every sign has been used up, the book looks the same whether one opens it at dawn or dusk, and nothing in it is about tomorrow.
- **Day 20 (13 h).** What is left is the taimen, the eel (nights when the brook is up), old fish that come back after 30 days, new moon on day 23, second spawn on day 21. The player cannot know that any of these are near. The eel was not even in the book: landed, it left no trace.

Weakest first: (1) nothing looks ahead; (2) what was seen is lost with the hint; (3) patterns over days (before rain, where they gather after rain or in wind, which fly in which hatch) are never drawn together; (4) no eel; (5) an old fish's page says that it exists, not when it was seen.

## First round: the first leaf (Diary), the eel's page
- `Diary` (Fishing assembly) keeps `Seen`, sightings by hint key and hour, once a day each, saved as part "diary". It is fed by `Hint.Met`, raised on every `Hint.Once`, also when the words were said long ago; so a sign counts each evening it is there. **The keys are load-bearing:** "omen rain", "omen mist", "omen spawn", "crucian spawn", "crucian hungry", "ground <Ground>", "old <kind>", "old <kind> on", "hatch", "spate", "pressure".
- The book is now: the days, the map (`Notebook.MapAt` = 1, moved forward from the end), then the fish, two on a page instead of three (small writing was some 14 px high at 1280x720). The first leaf:
  - Left, "지난 며칠": what was landed by place, first or biggest of a kind, up to three things seen. Works from the catches of old saves.
  - Right, "내일" from 17:00, "오늘" before it: only from signs seen the evening before, with what this angler knows to do about them (fly for a midge dawn once matched twice; the crucian's hour once a spawn was seen; the eel once one was landed; the new moon up to six days ahead once a catfish was landed; the lost old fish's return). An evening without high cloud says "내일 비는 없겠다" once the rain sign is known.
  - "물가에서 알게 된 것": before and after rain (three fish on two days), the grounds after rain and in wind (seen on two such days), fly by hatch (two fish), the spawn, the spate, pressure. In old saves the last three come from the hints told.
  - "큰 놈": when each old fish was seen or lost, and its clues, which left the trout's page.
- The eel has a drawing (`make_notebook.py ... eel`) and a page.
- **Needs WorldBuilder.Build** (PlacesBuilder.Drawings): `Notebook.Kinds` has 14 entries, a scene from before has 13 drawings and the eel would take the old char's.
- Tests: DiaryTests, with a save from before the diary. Pictures: `Tools/unity.sh NotebookCheck.Pages "NOTEBOOK SEEN"` (spread-1 evening, 8 morning, 9 first evening; the map is not drawn there).
- In the built game, not done: `Tools/check_species.sh notebook`, `Tools/check_polish.sh <name> map map2`, FrameCheck's notebook step (all three adjusted to the new order). Look for: J and N with a pad, reading the first leaf at dusk, a sign written the evening it is seen.
- Weak: a day with two places repeats the weather; the leaf does not say where unmet kinds were glimpsed.

## Second round: glimpses under the empty outlines
- Signs.cs notes five signs when they are in view within 30 m: `Notebook.Glimpsed(kind)`, key "glimpse <kind>". The kind's empty outline then has the day and what was seen, never the name; the day's note has it too until the kind is landed. Timing, number and dice of the signs are unchanged.
- The sky is not repeated for a day's second place.

## Third round: the map says what was landed where
- Under a visited place's name, a row with up to three kinds landed there (`Diary.At`; the camp has the east shore and the fallen fir, the fall its ledge). Brook, far shore and mid-lake have no drawing and so no row.
- Words are placed in three rounds instead of one, never nearer to another place's drawing than to their own; each row is written on its own line. By the summit there is still too little room: the north wall's note touches the mirror pond's drawing.
- NotebookCheck.Pages now draws the map too (spread-2), with the real writing.

## Fourth round: days that differ, and something for every evening
- "지난 며칠" begins each day with what mattered: a first, the biggest so far (by a tenth, after three), a big one lost, five or more from one place, nothing landed. The other fish are only counted. Ordinary days older than yesterday are left out; the evening sky is noted only on a day with nothing else.
- New keys in `Diary.Seen`: "cast" (a day with a line in the water, so an empty day can be told), "lost near" / "lost broke" / "lost threw" (a hooked fish of 1 kg or more, `Notebook.Fished`, called first in `Angler.On`; near = under 5 m of line), "idea <key>".
- `Diary.Idea`: one line under "내일"/"오늘" when the signs give fewer than three. Only from this journey: a glimpsed kind not met (never named), a visited water without a catch, an old fish seen rolling, a kind not met for five days, dawn, night, the dry fly. It is the same all day, the one longest unwritten comes next, and none returns within three days (then the line is left out).
- Days 11 to 40 of a made-up season are in DiaryTests.TheEveningsUpToTheFortiethAreNotAlike; its log prints the leaf's words ("DIARY").
- What was learnt moved to the left page, below the days: the days give way first, down to three. Before, it was the first thing to go.
- The fullest leaf (spread-13 of NotebookCheck.Pages) fits. What does not fit is left out, never made smaller.
- Weak: in that fullest case only two of the things learnt are shown, and the second old fish's trail is left out. The lost lines have not been seen in a built game.

## Fifth round: the map's left page, days told in more ways
- Left of the map, `Diary.Undrawn`: brook, far shore, mid-lake, each with which kinds came at which hours and the last thing seen there. A water that gave nothing is not named. The rows stand over the north-west mountains; land drawn there is rubbed out under them.
- `Diary.Of`: a kind that had shown itself before it was landed gets its name ("죽은 나무 사이로 지나가던 넓은 등은 잉어였다."); other firsts take turns in four shapes. The sky only when it rained, had just cleared or blew. A sight is not told again within three days. A dull day is a few words, and gone after a day. DiaryTests.AJourneyOfTwentyDaysReadsLikeADiary prints twenty days (NIGHT, LEFT, WATER).
- Map labels have more positions to choose from, and in a tight spot the weather goes under the day: the north wall's note no longer touches the pond.
- Asked `method` to change the hint "notebook" to "N  낚은 것과 본 것을 적는 수첩".
- The book is finished: it should stay thin enough to read in a minute by the fire. Do not add to it.
- Days 21 to 40, read as text: no evening is empty. Mended: the new moon is told on its first and last night, not on all five; a kind long not met has two shapes; both old fish away are one sentence; an old fish lost is not told as seen the same day too.

## A lure whittled by the fire (plan, 2026-12-30)
1. Nothing like it exists: the box has the bought spoon and minnow and their second colours; Gear only makes numbers better. So: `Carving` (Fishing) keeps the box of carved lures, `Whittling` (Tackle) is the chore, begun by Pouch as Tying is.
2. It takes dry twigs, a feather or deer hair, and one spare lure out of the pocket for its hooks (there are no loose hooks). Ash and soot come from the fire, the pebble from its ring.
3. Three choices with the wheel, E goes on, Tab puts all back: slim or stout, light or with a pebble, ash pale or soot dark.
4. Bites: no number of its own. Light = the wooden minnow's rules and sinking, with a pebble = the spoon's; colour = the plain or the other colour that each of those has now (`Carving.Rule`). Slim or stout is only seen, heard and felt in the rod tip.
5. At the water the wheel goes through the plain lure, its other colour and the carved ones. A carved one that breaks off is gone, the notebook keeps it.
6. `Catch.by` = "lure:<n>"; tooth marks and the notebook's lines are counted from the catches, nothing else is saved. New save parts: "carved lures", "carved on the line".
7. Crafts tells of it once, when all it takes is in the pouch and the lure rod is carried. The notebook's eighth entry on the page of what can be made.
8. Model: `Tools/make_carved.py`: slim and stout body, knife, blank with bark; one material, 512 px; paint and tooth marks are laid into the picture when they change.
9. Seen in three Unity runs: whittling by the fire, in the hand and under the tip, swimming in clear water.
10. Left out: names given by the player, berries as a third colour, finding a lost lure again.

## 깎은 루어, 끝난 자리 (12-30)
- 모형 Tools/make_carved.py (carved.fbx, carved_d/n/m/p.png), 게임 쪽 CarvedLure.cs(칠과 이빨 자국을 한 장으로), Whittling.cs(손과 칼), TackleBuilder.Carved(재질, 필드). 새 씬 빌드가 있어야 게임에 나온다: 없으면 깎기는 아예 권해지지 않는다(Pouch.CanWhittle).
- 보는 법: Tools/unity.sh WalkCheck.Whittled "WALKED". 본 것은 Logs/walk/479, 그 뒤 고친 것(칼 방향, 손 거리 0.46 m, 깃털 꼬리의 털 부채 없앰, 칠과 칼날 그림)은 유니티에서 아직 못 보았다.
- 심판(사진과 그림만 본 다른 에이전트): 모형 5, 손에 든 것 6, 깎는 장면 3. 주먹은 arms가 고친다. 나무 밥(Shavings.cs, 12개), 깃털 감은 실, 둥근 몸, 물속 꼬리 크기(Carving.Tail)는 넣었고 유니티에서는 아직 못 보았다.

## 처음 한 시간과 둘째, 셋째 날 (12-30, 코드와 글에서 읽음. 직접 해 본 것이 아님)
하루는 90분(Day.Minutes), 한 시간은 3분 45초. 17:42에 시작한다. CONTENT.md의 40분은 옛 값.
| 분 (게임 시각) | 곳 | 새로운 것 | 정하는 것 | 다음으로 잇는 것 |
|---|---|---|---|---|
| 0~5 (17:42) | 야영지 물가 | 던지기, 입질, 첫 물고기 | 챙길까 놓아줄까 | 가방의 물고기 |
| 5~10 (19:00) | 모닥불 | 장작, 불, 굽기, 첫 끼, 수첩 | 언제 먹을까 | 밤 |
| 10~20 (20:30) | 등불 곁 | 밤낚시, 메기 | 더 낚을까 잘까 | 침낭, 새벽 |
| 20~30 (5:00) | 물가 길, 물가 | 지렁이, 새벽 입질 | 미끼 | 새 낚싯대 |
| 30~42 (8:00) | 받침, 개울 | 루어/플라이, 산천어 | 어느 대 | 배 |
| 42~50 (11:00) | 배, 섬 | 노, 닻, 쪽지 | 어디에 세울까 | 없음 |
| **50~65 (13:15~17:00)** | 아무 데나 | **거의 없음** | 없음 | "한 마리" |
| 둘째 저녁부터 | 해 볼 것 셋 | 자리/낚는 법 | 셋 가운데 고르기 | 까닭이 없음 |
| 셋째 날 | 같음 | 비, 불은 개울의 밤, 만들기 | 비에 나갈까 | 놓친 놈(있을 때만) |

- 십 분 넘게 새것이 없는 데: 한낮(11~17시, 22분), 둘째 날 밤, 셋째 날 아침 뒤 전부.
- 있는데 아무도 이끌지 않던 것: 밑밥(글 한 줄), 님프(개울에서 휠을 돌려야 앎), 폭포 밑의 은곤들매기, 물 위의 기척(수첩에만 조용히 적힘), 밤의 봉돌, 섬의 아침 빙어. 아직 그대로인 것: 국, 말리기, 받침(놓친 입질 셋 뒤에만), 사진, 걸린 나무.

## 노릴 놈 (Quarry, 12-30)
- 본 적 있고 낚은 적 없는 물고기 하나를 며칠에 걸쳐 쫓는다. 기척(Signs, Holding) -> 한 번 말함 -> 수첩의 짐작(어디, 언제, 무엇으로) -> 네 시간 전부터 지렁이, 한 시간 반 전부터 밑밥 -> 그 시각의 구석 글 -> 낚으면 "넓은 등의 놈이 이것이었다" -> 다음 기척을 보러 갈 곳과 때(Leads, 날마다 다름).
- 여섯: 쏘가리, 잉어, 열목어, 메기, 빙어, 은곤들매기. 자치는 너무 드물어 뺐다. 입질, 나타나는 확률, 힘은 안 건드림.
- 저장은 Diary.Seen 그대로, Sighting에 본 자리 x, z만 더함(옛 저장은 0, 그때는 자리 이름으로 이끈다).
- 하루의 바람은 여전히 셋까지. 날씨가 주는 것은 노릴 놈이 있으면 쉬운 것보다 먼저.
- 처음 보는 종류의 기척은 배고픈 때를 기다리지 않고 제때면 7~18초마다 나온다(Signs.Shows). 낮에 본 것은 제 시각(잉어는 저녁)에 노린다.
- 유니티 두 번(WalkCheck.Hunt, Logs/walk/481): 구석 글이 지렁이, 밑밥, 그 시각, 다음 놈으로 이어지고 쏘가리의 "본 자리" 표시가 물 위에 섬. 넓은 등이 지나가는 것은 못 봄: 검사가 물 한가운데 표시 위에 서서 하늘만 보았다. 검사는 고쳤으나 다시 돌리지 않음. 땅 파일로 셈하면 동쪽 물가(1028, 166)에서 보는 물의 0.79가 나올 만한 깊이다.

## 노릴 놈, 둘째 조각 (12-30)
- 짧은 이름: 잔고기 쫓던 놈, 넓은 등, 뛰어오르던 놈, 꿀럭이던 놈, 은빛 떼, 푸른 등. "잠긴 나무에서 넓은 등 노리기".
- 늘어나는 짐작: 제자리, 제 시각에 줄을 2분 넘게 담근 날마다 가장 오래 어긋난 것 하나(Guide.Vain, Quarry.Missing/Tried). 빈 바늘, 안 맞는 미끼, 바위에서 멂, 얕음/깊음, 밑밥 없음, 밝은 달, 어긋난 것 없음. 그 때가 지나야 수첩에 보인다. 세 번째 날부터 처음부터 끝까지 하는 법(Sign.plain). 물의 온도는 게임에 규칙이 없어 말하지 않는다.
- 섬의 쪽지: 한 번에 한 놈(Quarry.Read), 낚으면 다음 줄. "rumour "로 Diary.Seen에 남아 기척처럼 사냥을 연다. 글은 실행 중에 LastPage.Print로 옛 그림 밑에 덧쓴다(IslandNote.Add).
- 기척은 보이는 동안 바로 말하고 고리로 짚는다(Notebook.Glimpsed). 할 일은 그 뒤에.
- 본 것(Logs/walk/482): 14 m 앞의 넓은 등은 첫 1초만 작게 보이고 물살은 거의 안 보임, 고리와 글은 0.3초에 맞게 섬. 그 뒤 더 느리게, 끝에 물보라, 바위 곁은 피하게 고쳤고 아직 못 봄: `Tools/unity.sh WalkCheck.Hunt "WALKED"`.

## 노릴 놈, 셋째 조각: 넓은 등의 물살, 메기를 기다리는 밤 (12-30)
- 물살: `Rings.Wake`는 V자 그림 한 장(WaterDecal, 실행 중에 한 번 만듦). `Signs.Pass`가 물고기와 함께 옮긴다. 4.6초 지나가고 소용돌이로 가라앉는다. 비스듬히 이쪽으로 온다(옆으로만 가면 V가 한 줄로 눌린다). 앞 7~13 m, 옆 22도 안.
- 제 시각의 노릴 놈은 처음 뒤에도 다시 나타난다(`Quarry.Hunted`, 0.3).
- 메기는 톡톡 없이 3~4.5초만 물고 있다. 불은 물가에서 21 m, 뛰어도 3.4초: 메기의 밤은 낚싯대 곁이어야 한다. 톡톡 치는 물고기는 불가에서도 된다.
- 구석 글(`Goals.Towards`, `Waits`): 등불 들기, 내려놓기, 봉돌, 지렁이, 던지기, F로 걸치기, T 차 또는 N 수첩, 채기. "back"이 "dark"와 "sleep"보다 먼저.
- 잔을 든 채 방울이 세게 울리면 왼쪽 버튼 하나로 잔을 놓고 챈다(`Angler.Rung`, `Answers`, Flask).
- 걸쳐 둔 낚싯대 (Logs/walk/483, 484, 1080p): 숨기는 코드는 없다. 481의 h7-laid에도 대는 있었다: 밤에는 2픽셀 굵기의 검은 대라 그 위의 끊긴 흰 줄만 눈에 띄었고, 제 받침은 발 앞 1.4 m라 화면 아래에 있었다. 오른쪽에 선 막대는 남이 두고 간 받침(PlacesBuilder)으로 보인다: 이번 자리에서는 오른쪽 17 m에 하나 있다.
- 잰 것: 손자리 0.6 m 앞 / 받침 1.4 m 앞, 땅에서 0.56 m / 밑동 끝은 땅에서 5 cm / 대 끝 4.0 m, 높이 1.56 m. 던진 거리 30 m, 게임이 허락해서(CanLay) 걸쳤다.
- 잔을 들고 세게 울릴 때 왼쪽 버튼 한 번: 0.7초 뒤 걸림. 문 것은 호수가 보낸 고기이지 메기가 아니다. 먼저 톡톡 울린 뒤 세게 울리면 처음 말("T로 내려놓고...")이 남아 있던 것을 고쳤다: 세게 울릴 때 한 번 더 말하고, 잔은 채기가 치우니 T를 말하지 않는다. 고친 말은 그림으로 못 봤다.
- 남은 이상한 점(method): 밤에 대의 위쪽 절반이 어둡고, 대 위의 줄이 흰 점선으로 끊긴다. 대 끝의 연한 30 cm는 등불을 받침 곁에 두어도 안 보인다(구슬만 보인다). 걸친 뒤 줄이 팽팽하지 않고 꺾인 선으로 축 늘어진다. 1.6 m 넘게 떨어졌다 돌아오면 대가 저절로 손에 들려, 밤새 곁을 오가면 다시 F를 눌러야 한다.
- WalkCheck.Hunt는 그림 30장쯤에서 메모리 12 GB에 걸린다.

## 물가의 자리 (2026-12-30)
만드는 것, 드는 것, 쓸모:
1. 줄, 릴: 낚싯줄 조각, 깃털. 2. 등불 유리: 잔가지, 털. 3. 찌: 깃털, 털. 4. 노: 털, 줄 조각. 5. 주머니: 털, 깃털.
6. 낚싯대 받침: 잔가지 2. 7. 깎은 루어: 잔가지, 털이나 깃털. 8. 플라이: 깃털, 털. 9. 밑밥, 국, 차, 말린 물고기, 장작.
10. 새로: 물가 자리(더미의 통나무 하나), 털 방석(털 3), 등불 걸이(잔가지 2, 털 1). 뒤의 둘은 밤에 한 마리 낚은 뒤에 안다.

- Camp/Stool.cs: 자리는 하나. Camper.Begin이 실행 중에 붙이므로 월드를 다시 지을 일이 없다. 저장은 "stool".
- 등불은 Stool.Hook에 걸리고, 걸리면 roofed 쿠키를 써서 빛이 위로도 간다. 자리를 들면 등불은 땅에 내려진다.
- 앉은 채 물고기가 걸리면 저절로 일어선다(Camper.Settle). 뜰채질은 서서만 된다.
- 여섯 마리를 다 만난 뒤: Wishes.Further. 하루는 더 큰 놈("1.2 kg 넘는 잉어 낚기"), 하루는 그 종에 안 써 본 낚시법. 무게는 글 속에만 있다(Wish.Over).
- 들고 내려놓을 때는 Stool.Stoop이 눈을 나무 위 56 cm, 36 cm 앞까지 데려간다. 멀리서 팔을 뻗으면 어깨에서 끝나는 소매가 보인다. 그동안 발은 멈춘다(Walker.Seated).
- 방석은 Stool.Stuffed가 만든 메시(578 꼭짓점, 삼각형 1024), 재질은 주머니 천. 접은 천(pouch.folded)은 세워진 모양이라 깔개로 못 쓴다.
- 통나무를 든 동안, 그리고 대를 걸치고 앉아 있는 동안 둘레의 테두리는 꺼진다(Guide.Outline).
- 그림: WalkCheck.Seat, Logs/walk/485(처음), 487(고친 뒤). s4-pad, s6-rising은 검사에 넣었으나 아직 찍지 않음.

## 밤참 (2026-12-30)
- 셋(말린 생선, 국, 사진) 가운데 밤참을 끝까지 지었다. 사진은 이미 종류별 쪽에 붙는다(Notebook.Print, Photos.Best). 말린 생선과 국은 물가에서 쓸 데가 없었다: 말린 생선은 몸을 데우지도 않았고, 보온병은 생선국을 받지 않았다.
- `Camp/Nibbling.cs`(새 파일, Pouch.Awake가 붙인다): 주머니에서 E로 고르면 꼬리를 쥐고, 왼쪽 버튼 한 번에 한 입, 세 입이면 끝. Tab은 넣기이고 다음에 먹던 데서 잇는다. 방울이 세게 울릴 때 누르면 바로 채기(보온병 잔과 같다).
- `Warmth.Fed`(저장 "warmthFed"): 먹은 뒤 15분 동안 몸이 절반 빠르기로 식는다. 말린 생선 하나 1, 국 한 잔 0.4. 찬 몸은 손과 입김에만 보인다. 입질, 챔, 힘은 그대로.
- `StewSim.Pours`: 뜨겁고, 물이 있고, 익었으면 보온병에 담긴다. `Flask.Soup`.
- 말하는 때: 장대에서 거둘 때, 국을 담을 때, 저녁 불가(Crafts vigil, 이제 물가 자리가 있어도), 앉아 기다릴 때(Goals.Waits), 수첩의 자리 쪽(말린 생선, 보온병). 일기는 `supper `와 `made `를 하루 글로 쓴다(Diary.Supper, Diary.Made).
- 등불 앞 노란 조각은 둘이었다: 나방(Moths, 폭 40 mm에 흰빛)과 날벌레(반지름 3 mm짜리 원판). 나방은 14~25 mm, 두 마리, 어두운 빛(WildlifeBuilder.MothTint, 세계를 다시 지어야 든다). 날벌레는 등불 둘레로 옮기고 줄였다. 마지막 줄임(Swarm.shader의 ByLamp)까지 찍어 확인함(Logs/walk/480).
- Swarm.shader에서 `real`을 변수 이름으로 쓰지 말 것: HDRP에서 float로 바뀌어, 그 뒤에 float를 선언하면 셰이더가 통째로 깨진다.
- 남은 것: 말린 생선의 뜯긴 끝. 그림이 아니라 모양 문제다. 뜯긴 자리를 덮는 면이 없고, 껍질의 끝점들만 들쭉날쭉 모인다(Nibbling.Tear). 짧은 결이 선 살 단면을 따로 만들어야 한다.
- 검사 사진에서 "날벌레 떼" 표시가 떼 없는 자리에 남는 것은 검사에서만 그렇다: 편집기에서는 Time.time이 가지 않아 Glow.Note가 0.5초 뒤에 지워지지 않는다.

## 첫 사흘의 차례 (2026-12-30, 코드로만 읽음, 유니티로는 아직 안 봄)
- `Guide/Goals/Pace.cs`: 급하지 않은 새 이야기는 마지막 설명 뒤 120초가 지나야 나온다. 그 전이면 버리지 않고 다음 때를 기다린다(Hint.Once, While, Lore). 새 도움말을 더할 때 급하지 않으면 열쇠말을 여기 `later`에 적을 것. 시간은 Guide.Step이 Hint.Pass로 센다.
- 먹는 동안(말린 생선, 보온병, 꼬치)에는 Hint.Hold: 새 설명이 뜨지 않는다.
- Goals: `wait`(걸친 대 곁: 방울 소리 기다리기), `late`(둘째 밤부터 호숫가: 밤낚시나 잠. 개울, 배, 미끼 찾기는 날이 밝은 뒤). 줄이 물에 있으면 자러 가라고 하지 않는다. 놓친 놈, 본 놈을 노리는 목표는 첫 잠 뒤부터.
- Goals.Take: 수첩이 말한 낚시(님프로, 루어로, 찌로)에 드는 대가 손에 없으면 어느 대를 어디서 드는지 말한다.
- Crafts: 둘째 저녁에 방울(입질을 놓친 적이 없으면 받침, 자리, 방석, 밤참을 끝내 몰랐다), 한낮에 침낭 낮잠.
- 한 마리에 새 채비 이야기는 하나만(Openings).

## Noon at the brook (2026-12-30)
On a clear day from 11 to 15:30 (`Noon.Open`: no rain, cloud under 0.5, brook clear) one fish stands in the pool 79 m below the fall, 109 m from the fire, to be seen first and thrown to afterwards.
- `Fishing/Noon.cs`: the rules, the diary's words ("sight kind|cm|kg", "shy why"), the day's fish (`Pick`, off the table as every other, the first of 200 g or more: a smaller one is not made out from 8 m). `Fishing/Fright.cs`: what frightened a fish most, the words for it.
- `Guide.Sunny` (BrookMarks.cs) chooses the pool among the stands and lays the fish 0.6 m and more beside the line of a cast into the ring, 1.2 to 2.4 m below it (`LieBelow`); `Sighting` is how far one has come (`Goals.Now.noon` 1 to 4).
- `Holding.Sunny` puts it there; whoever already stands at the pool sees it come up after 20 s. Landed or broken off, it is gone for that day; frightened it is back after 70 to 160 s as all of them. Nothing about bites, the strike or strength was changed. `Eyed`: four seconds within 14 degrees of the look count as seen. Its shadow is 1.5 times its size and it feeds twice as often, for the eye alone. Standing still for 3 s brings a ring with "물고기" for 7 s.
- The plan: `Wishes.Pick`, at the first clear noon until it has come true once, then every third day. `Wishes.Next` now names the nearest hour still to come first.
- `WalkCheck.Midday` walks it all. Seen in it (Logs/walk/489): made out, thrown to, taken on the fourth cast, landed, written down; run, steps and splash answered with their reason. Not seen: wading, shadow and line over it (only the rule is tested), the ring with "물고기" and the four seconds, which came after the last run.
- Still weak: in a still picture the fish is a dark speck of 30 pixels at 1080p; it is its sliding and darting that gives it away, and no film of that was looked at.

## Marks while a fish has the bait (2026-12-30)
`Guide.Bitten`: from a nibble in the hand, or the take on any rod within 5 m, until landed or lost, `others` fades rings, names, places and outlines within 0.2 to 0.4 s and back in 0.7 s; LineSign (strike, fight), the corner and the hint line stay, and V held still shows all. Seen in Logs/walk/488 s8-rings and s6-rising (stills: the fade itself was not seen).

## Is the noon fish seen without marks (2026-12-30)
`WalkCheck.Midday` makes d2-bare0..9, 0.3 s apart, marks off, and frightens by wading and by shadow too. Strips cut to the pool: Logs/walk/491 (before), 493 (now).
- The body is a dark speck some 30 pixels long, its shadow a softer one below; gliding 40 cm in three seconds. The flank flashed too seldom (noon's appetite slowed it) and at a pebble's brightness only put the dark fish out for a moment. Now every 2 to 4 s for the noon fish, and in the sun `_FishSun.z` 2.6 instead of 1.8 for every brook fish. The shadow's size is unchanged.
- Wading is told as wading. The shadow as a reason came once (491) and twice as wading (492, 493): at 15:18 it is 2 m long, and to throw it on the fish one had to creep to 2.4 m, standing in the water. At noon it is under a metre: hardly ever the reason there.

## The ring that brings it to the fish (2026-12-30)
`Fishing/Lead.cs` looks for "던질 곳" back up the current from Noon.Lie, by Wary's own lane, reach and frights, for fly, float and lure apart; `Guide.Leads` keeps one for each rod. The lie itself, the window and the bites are as they were.
- Seen in Logs/walk/494, with the leader taken as 2.7 m: 3 of 6 fly casts through the window (2 takes), in the other 3 the line came down over the fish. The leader is 9 pieces, 2.25 m, and a first cast goes some 9.3 m whatever the ring: now that is reckoned with, and for the fly the place to stand moves back by up to 1.5 m.
- That second step is only proved by NoonTests.WhatIsThrownAtTheMarkDriftsPastTheFish (the brook's own current without its stones, a straight line, half a metre astray): 94 of 100 pass. Not seen in Unity: the new stand on the real bank, and how many of six pass.
- WalkCheck.Midday throws six times at the mark without striking and counts.
- Cost, measured outside Unity with Brook's own nearest node and pace: 5 ms on average and 9 at most for the fly, 38,000 looks at the current; now 0.7 and 1.3 ms, 8,400 looks, with the same rings. It is given out over frames all the same (`Guide.Reckon`, half a millisecond each, from 30 m off); until it is done, also after a change of rods, there is neither ring nor stand.
- Midday on the new world with the sand (Logs/walk/495): Noon.Lie (1013.94, -49.29), unmoved. Reckon: 21 frames, first 1.6 ms, then 0.6 at most. The fly's stand is 0.75 m behind the old one, dry, free, slope 0.29 (0.30 is the most allowed), a boulder touching its ring.
- Still only 3 of 6 pass. In the other three the line lay within 0.5 m of the fish as it came down. Lead takes the leader as straight (2.25 m) and the fish as shy as 0.6; in the five casts that could be read it reached some 1.7 m, and a masu's shyness is 1. With those two values the test gives 683 of 1200 for today's ring, as in the game. Not mended yet: see the report for what the test says of a ring nearer to the fish.
- Mended since (outside Unity only, not yet seen in it): Lead takes the shyness of the fish that is there (`Noon.Timid`, set by Holding; until then the shyest, 1; another fish, reckoned anew). `Lead.Reach` is the one number for the leader, now LeaderPieces times Piece: a measured reach goes there. The test then says 1119 of 1200 for the fly at 2.25 m. If the leader still falls to 1.7 m the game stays at about half.
- The stand: from a slope over 0.15 in half a metre Lead also tries 0.75 m to either side, and steepness counts against closeness to a first cast's 9.3 m. A ring without a stone within `Lead.Error` counts as one more passing throw. Whether that bank has a flatter place is only known after Midday.
- The marks: at noon the ring to throw at shows only from the stand, 0.7 m in radius (`Round`), its name on the side away from the fish. "물고기" is named until the fish has been made out and one stands there (`Noon.Marked`), then a pale ring without a name for 2 s, then nothing. V names it in the same seconds as before.
- Midday with method's leader (Logs/walk/496, a1f7772e1): Lead.Reach 1.96 m (as the line comes down), Lead.Cast 9.4 m. NoonTests then says 914 of 1200 for the fly, so its bar is 75 % instead of 80. In the game 4 of 6 pass, one fish came; the line was never nearer to the fish than 1.14 m, also as it came down, and nothing frightened it. The stand is 1.25 m behind the old one, slope 0.15.
- The two misses are the throw's own spread: aimed at the mark each time, the fly fell 0.4, 0.5, 1.1, 1.2, 1.5 and 2.0 m from the ring, mostly to the sides, to left and right alike. Lead.Error reckons with 0.7. FlyLine has no chance in it; why it spreads is not known.
- Mended since, not seen in Unity: before one stood there "던질 곳 14 m" was named without its ring. Still odd, with method: the fly's mark sits on the ring's right edge (FlyAside).

## Upgrades (2026-12-30)
Gear.Thing in this order: ..., Crook, Trap (fish's, no step here yet, so not on the page), Grip, Loops, Rack, then camp-art's Hull, Cradle, Bowlamp. Saves keep levels by index. Reel has a third step, Seat a second; the Oar's second is camp-art's. The net's step was taken out again (it works while a fish is on: the user's ground). Figures are rounded to half a second, for the distance the player usually winds in from (`Gear.Usual`). All rules and figures in Gear.cs; `Gear.Winds` is the one curve an empty float is wound home by, and `Gear.Gain` computes the figures from it (page, "made" line, first use through `Gear.Used`/`Gear.Proved`).
- Notebook.GearAt is one spread with all things; a new Thing appears there by itself, but give it a `Name`, a `Gain` and a place in `InOrder`. N by the fire opens there when something can be made. Told at most once a day (`Crafts.Today`).
- Looks are made in code: Tackle/Mended.cs (cord on the float rod, long crank and wooden knob), Pouch.Loops, Drying.Build (second pole), Stool pad.
- `WalkCheck.Upgrades`: Logs/walk/498, before and after. 25 m of empty line: 10.9 s, with all of Reel and Grip 7.0 s (line farther out than the 25 m of the figures). In it the things made pile up in the hand: it begins the next while the last is still being put away, which the game does not allow.
- Changed after that run, not seen since: the knob darker and slimmer, one first-use line per haul (the reel's was overwritten by the grip's), the low pole at 0.84 m. NOT seen at all: the second pole, the thicker pad.
- A thing nothing more is made for says what it does now (`Gear.Now`). The island, 387 m, by HullSim: 74.5 s, with the strap 71.0.

## The bench by the fire, step one of crafting (2026-12-30)
`Recipes` (Camp/Cooking) is the one table: Gear.Steps stand in it by themselves in the group `Gear.In` gives, then fly, lure and what is cooked elsewhere. `Workbench` is the round of wood by the fire (put up at run time, CampSpot.Kind.Bench) and the sheet in the hands; `WorkbenchPage` draws it, with pen drawings as strings: a new thing needs a line there. E makes it by the old ways (Pouch.Craft), or for what lacks stuff shuts the sheet and lets the guide point (Guide.Nearest).
- The corner leads there once after the first meal ("bench"); two twigs lie there the first time, and the first rod rest is learnt from the start, so that one thing can be made at once.
- Seen in Logs/walk/500: the bench by noon and in the evening, every sheet but the finished one, E through to the rest made, the gear page with all fifteen open (the boat's four together; sixteen fit), six fish on two poles, both pads, the knob, the words of the first use (reel, evening).
- In the pictures the marks lie over the sheet: only there, the check draws them itself; in the game Guide draws nothing while the hands are full (`Quiet`). The sheet is very bright in the noon sun, with the same glow as the journal; read it once in the game.
- After those pictures only the soup's handle and the head line of the gear page changed. Nobody has played it with keys or pad yet.

## Stuff for the bench, step two (2026-12-30)
Cord, oil and charcoal (`Food.Cord = 20` and on) lie in a box at the bench (`Stuff`, Save part "stuff"), never in the pouch: `Pouch.Count/Spend/Put` pass them on, and they have no entry in `Pouch.shapes`. `Gear.Stuffs` makes them, two at a time, quicker the second and third time; a further step of a thing is quicker too (`Making.many`). Charcoal needs a fire that burnt since the last search and is out (`Stuff.Ash`).
- Needs changed: Line 2, Reel 2, Oar 2, Hull take oil; both grips, Rack, Oar 2, Bowlamp cord; both lantern steps charcoal. Resin = 23, Leather = 24 are kept free for step three.
- `Gear.Thing.Bell`: a bell on every rest of one's own (Rests.Hang), heard to 26 m as loud as to 16 (FishingSounds). Only heard: no bite changes. `Smoker` stands in the enum for fish, without a step.
- Paper in the hand: `Journal.Lit` for journal, notebook and bench (it was white at noon); all writing has a thicker pen (LastPage.Write). While the bench's sheet is open `Hint.Page` holds every line back; the keys stand on the sheet.
- The bench stands as far from the chopping block as the ring of the fire allows (4.2 m). WalkCheck.Benched, Logs/walk/501 and 502.
- Not seen: the last look of the charcoal, the smaller key line. The box itself is not there to be seen yet (camp-art). Oil is rubbed out of the fish over a cup, not melted at the fire. Never heard: the bell at 26 m.

## Paper in the hand, trap on the page (2026-12-30)
- `WalkCheck.Papers` photographs the held sheet with several glows and whites at noon, in the evening, by the lantern and by the fire (Logs/walk/503). Chosen (Journal.Lit): day glow 0.1, white 0.7, no gloss: paper 189, ink 57 of 255 at noon. Night glow 0.3: by the lantern paper 47, ink 7; by the fire 44 and 7. The lights stand behind the sheet, so its face stays dark: still to mend.
- Pen strokes 7, letters' outline 1.1, mip bias -0.6 of LastPage.Blank.
- Trap: drawing, row under Bait, goal "trap" (Goals.Now.trap 1 to lay, 2 in the arms, 3 to lift; until the first "trap n" is in the diary), sentence in Diary.Trapped.

## Resin, leather, the trader's parts (2026-12-30)
- Food.Resin (two twigs), Food.Leather (skin and oil, after a fish of 1 kg) are Stuffs; Tar to Glass are Foods too (Stuff.Bought), lie in the same box and come from Trade.Take by Stuff.Of(ware). Trade.Unused is gone: a part is offered while a step still to come takes more of it than lies in the box (Gear.Wants).
- New last steps: Reel 4 (brass, oil), Lantern 3 (wick, glass), Cloth 2 (sheet, thread: 20 things), Hull 2 (tar, nails: Rough 0.5), Bowlamp 2 (brass, nails: Gear.Shade 1.5, a dish on the pole in Boat.Dress). Seconds in Gear.Trips measured by WalkCheck.Parts, which photographs all of it (Logs/walk/504, 505; near 12 GB: split it before adding to it).
- The bench's sheet writes as large as fits (WorkbenchPage.Draw), keys as caps (Keys, from Controls.Signs).
- Still to do: oil and resin melted in a small pot at the fire's edge, by the notes on real footage from arms; the paper's front by the fire stays dim.

## 밤 종이 (12-30)
- 밤에 종이를 드는 동안 Day가 눈의 적응 속도를 0.001로 두어 노출을 멈춘다(`Journal.Reading`). 멈추지 않으면 눈이 종이에 맞춰 끝없이 닫히고 야영지가 까맣다.
- 편집기는 플레이 중이 아니면 적응 속도를 무시한다. WalkCheck.NightPaper는 앞 사진의 노출값을 읽어 고정해 찍는다. 진짜 판정은 빌드의 `-bench <폴더> -page -hour 22.5`.
- 508에서: 불가의 땅 39/22가 종이를 들어도 36/20 (노출 고정).
- 종이 빛은 니트가 아니라 눈이 흰색으로 여기는 밝기의 몫이다. 불을 보느냐 등지느냐에 따라 눈이 네 단 가까이 달라(2.24와 -1.64), 니트로 하면 종이가 타거나 까맣다. 달빛 0.09, 불가 0.275(빨강)는 508의 값에서 셈한 것이고 그 값으로 찍은 그림은 없다.
- 밤에는 종이의 흰색을 0.05로 낮춘다: 하늘빛만으로 달밤에 216까지 탔다.
- 훈연대: 재료 잔가지 3, 노끈, 숯. 쪽지 줄 "훈제 생선", 그림 둘, 일기 "smoked "와 "supper smoked ".

## 손질 사다리 (12-30)
- Assets/Tests/LadderTests.cs: 하루 네 마리, 11푼, 잔가지 4 털 2 깃털 2 조각 3을 줍는 여행자(줍는 양은 어림, 세계에서 센 것이 아님). 첫 엿새에 빈 저녁이 없고, 하나를 처음부터 모으는 데 사흘을 넘지 않는지 단정한다. 반만 줍는 여행자의 표도 찍는다.
- 고친 값: 털 둘에서 노끈 셋(둘이었음), 가죽 한 번에 둘(하나였음), 방석은 털 둘과 깃털 하나(털 셋이었음). 모자라던 것은 털이다.
- 뱃머리 놋쇠 갓: 등불 빛 모양(cookie)을 뒤로 0.12만 가게(`Lantern.dished`), 새 조명 없음. 아직 그림으로 보지 않음.

## (마) 꾸미는 것
- 루어 무늬(작업대 `Marks`, `Whittling.Mark`): 낚싯대에 단 깎은 루어에만. 흰 것은 숯 1로 그리고, 검은 것은 나무가 나오게 긁어 송진 1을 바른다. 줄/점/비늘은 `Carving.Cut`의 64, 128, 둘 다(세이브에 그대로). 무늬는 `Carving.Mark`가 mm로 그리고 `Painted`가 칠의 결을 따라 얹는다. `Rule`은 무늬를 보지 않는다(시험 있음).
- 손잡이 새김(`Gear.Thing.Sign`, 숯 1): 낙인이 아니라 칼로 새기고 숯가루를 문지른 것. 선은 `Mended.Strokes`의 관 모양 획. 앞의 작은 것은 늘 보이고 뒤의 큰 것은 감을 때 보인다. 끈 감는 자리(0.236~0.284, 0.012~0.074 m)를 비켜 있다.
- 숟가락(`Gear.Thing.Spoon`): 새 모형을 만들지 않았다. 국에 쓰던 스캔 숟가락의 재질만 밝은 새 나무로 바꾼다(`Workbench.Whittled`).
- 기름과 송진은 모닥불이 탈 때만(`Recipes.Now.fire`).
- 물고기 두 마리는 메시 하나(1,284 삼각형, 숯 재질, 그림자 없음, LODGroup으로 몇 m 밖에서 사라짐).
- 나무 물고기(`Gear.Thing.Woodfish`, 잔가지 2, 기름 1, 일곱 마리부터): `Tools/make_woodfish.py`가 산천어 스캔에서 만든다(1,720 / 699 삼각형, 재질 하나, 1024 그림 셋, 가까운 LOD만 그림자). `Workbench.Woodfish`가 Resources에서 불러 숟가락의 재질에 제 그림을 끼운다. 장면을 다시 만들 필요가 없다. 작업대 바로 앞에 서면 등만 보인다: 옆구리는 불가의 자리에서 보인다.
- 문지르는 천은 `Making.spot`(물건의 가운데에서 m)으로 간다: 숟가락, 손잡이 새김, 나무 물고기.
- 사진: `WalkCheck.Marked`(열 장, 12-30, Logs/walk/510). 그 뒤에 고치고 아직 게임에서 보지 못한 것: 앞 손잡이의 작은 물고기를 굵은 윤곽만으로(여전히 점으로 보였음), 작업대의 칼을 Wet 셰이더로(밤에 희게 빛났음), 나무 물고기의 결을 가늘게 하고 칼자국 가장자리를 낮춤.
- 밤 종이: `MaterialPropertyBlock.SetColor`는 값을 sRGB로 알고 선형으로 바꾼다(0.275가 0.058). 빛의 세기는 `SetVector`로 넘긴다.

## 물의 하루 (2026-12-31)
- `Fishing/DayCloth.cs`: 한 물(`Beats`)의 새벽, 저녁, 밤에 낚은 물고기를 한 천에 모아 찍는다. 셋째 날(48시간)부터 작업대 야영지 쪽의 "물의 하루". 첫 칸은 가장 최근에 낚은 것(어느 물인지가 그것으로 정해진다), 나머지는 시작한 뒤 그 물에서 빈 때에 낚은 것만. 열린 천은 하나뿐, 여덟 물에 하나씩.
- 빈 칸은 아침마다 그날 해 볼 것에 든다(`DayCloth.Plan`, `Wishes.Pick`), 수첩 첫 장에도 적힌다. 찍는 동작은 `Printing` 그대로, 천은 `PrintLine`의 남는 두 장(탁본 셋 뒤)에 걸린다. 그림은 늘지 않았다.
- 저장 이름 "day cloths". 시험 `DayClothTests`, 사진 `WalkCheck.DayOfWater`. 숟가락은 야영지 쪽이 열 줄을 넘어 음식 쪽으로 옮겼다.
- 둘째 칸부터는 앞서 찍은 물고기가 보인다: `PrintLine.OnDay`가 천의 두 칸(지금 칸과 가장 가까운 찍은 칸)을 접어 잡고, `Already`가 줄에 걸린 그림을 그대로 옮긴다. 43 cm가 넘으면 꼬리가 천 밖으로 나간다. 75 cm가 넘으면 그 크기로 그친다.
- 한 때를 건너뛰면 그 이름이 접힌 자리 밑에서 내다보인다(`Printing.Fold`). 큰 물고기 위의 오른쪽 가장자리는 `Printing.Fish` 끝에서 고른다: 언제나 물고기보다 높게 두어야 배가 비치지 않는다.
- 줄에 못 걸리는 오래된 천은 상자에 말아 둔 것으로 수첩에 적힌다(`PrintLine.Rolled`). 상자 안에는 보이지 않는다.
- 빌드 점검: `Tools/check_polish.sh <이름> day day2 day3` (day3는 "day cloths"가 없는 저장).

## 둘째 주의 해 볼 것 (2026-12-31)
- 본 지 열흘이 지난 놈은 노릴 것(`Quarry.Open`)에서도 찾을 것(`Leads`)에서도 빠져 다시는 이름이 나오지 않았다. 하나라도 그런 놈이 있으면 더 큰 놈(`Wishes.Further`)도 열리지 않았다. 이제 새로 본 놈이 없으면 하루 걸러 하나씩 다시 떠올리고, 노릴 것이 없는 날은 찾을 것, 그 다음 더 큰 놈이나 다른 낚시로 넘어간다.
- 시험: `DiaryTests.NoDayOfTheSecondWeekIsWithoutANamedWish`.

## 늙은 큰 놈 노리기 (2026-12-31)
- `Fishing/Elders.cs`: 쓰러진 전나무 끝의 무지개송어와 폭포 턱 밑의 산천어. 구르는 것을 본 다음 날부터 사흘에 한 번 그날 해 볼 것이 된다(그날은 `Quarry`의 놈 대신). 모두 수첩에 남은 것(`old <kind>`, `old <kind> on`)과 낚은 것에서 읽고, 저장은 늘지 않았다. 무는 때와 놀라는 거리(`Wise`, `OldTrout`)는 그대로.
- 걸음(`Wish.Step`, 이름 뒤의 짧은 문장): 처음은 "살며시 내려놓는다", 놀라게 했으면 "열 걸음 떨어져 던진다", 놓쳤으면(이때만 물가의 던지는 글쇠 곁에도 남는다, `Elders.Care`) 놓친 까닭(`Returns.How`)대로. 까닭은 `tried <kind>|...`로 적힌다. 놓치면 이틀 뒤 첫 때에 다시, 놓아주면 서른 날 뒤, 가져오면 끝.
- 놓치거나 놀라게 한 그날은 구석이 다시 보내지 않는다(`Elders.Gone`). 그날과 다시 가는 날은 수첩의 "큰 놈"이 왼쪽 면, 지난 며칠 밑으로 간다(지난 날이 줄어 자리를 낸다).
- 구석: 이름 있는 것의 때가 지나면 아무 때나 되는 "한 마리"보다 그날 뒤에 올 이름 있는 것이 먼저(`Wishes.Next`).
- 시험 `ElderTests`, 그림 `WalkCheck.OldFish`, 빌드 점검 `Tools/check_polish.sh <이름> old`.

## 낚싯대 실 고리 (2026-12-31)
- `Gear.Thing.Rings` (enum 끝), 여섯 단계. 엿새째부터(120시간), 해낸 일 하나에 고리 하나: 다 채운 물의 하루(흰 실), 늙은 놈(붉은 실), 빗속의 한 마리와 불은 개울의 한 마리(주황 실. 푸른 실은 푸른 대에서 보이지 않았다). 일은 `Fishing/Deeds.cs`가 잡은 기록과 천에서 읽고, 감은 차례는 저장 "deeds"에 남는다("gear"보다 먼저 읽는다). 재료는 상인의 밀랍 끈과 송진 하나씩. 보기만 좋다.
- 그림: `Mended.ShowRings`가 세 낚싯대의 손잡이 위에 감는다. 고리마다 가까운 뼈에 달려 대와 함께 휜다. 찍기: `WalkCheck.Ringed`, 빌드 단계 `rings rings2`.
- 수첩 장비 쪽은 스물세 줄부터 간격이 저절로 좁아진다(`tight`). 하나 더 늘면 다시 볼 것.

## 그날의 파리 (2026-12-31)
- `Fishing/FlyBook.cs`: 벌레 먹는 물고기가 하루 안에 보여 준 벌레(`Openings`의 조건 그대로)를 닮게 매면 파리가 날, 물고기, 빛깔을 가진다("12일째 검은 깔따구 파리"). 빛깔은 날과 벌레로 정해지고 눈으로만 다르다. 무는 것은 전처럼 벌레(`Hatches.Matches`)로만 정한다.
- 잡은 기록의 `by`는 `tied:빛:크기:자리`. 자리는 `FlyBook.All`의 차례라 하나도 빼지 않는다. 벌레만 볼 때는 `FlyBook.Plain`.
- `Tackle/TiedFlies.cs`: 같은 벌레의 새 파리가 휠에서 앞의 것을 대신하고, 앞의 것은 수첩에 남는다. 맨 파리를 뺄 때는 `angler.Part(i)`(상인도). 저장 "fly book", "tied notes".
- 말하는 곳: 작업대의 플라이 줄, 매는 손 밑의 글, 수첩의 파리 상자(`Story`), 지난 며칠(`On`), 내일(`Ahead`), 저녁의 한 줄(`Crafts.Next`).
- 손에 든 파리의 색은 해가 지면 `FlyCopy`가 불빛 쪽으로 조금 물들이고, 옅은 색일수록 덜 빛난다. 날개는 빛을 거의 통과시키지 않는다(불 앞에서 하얗게 탔다).
- 파리 상자 오른쪽 아래의 한 줄(`FlyBook.Honest`): 빛깔로는 물지 않는다고 말해 둔다. 두 마리분을 적는 칸은 글씨가 44로 준다.
- 그림: `WalkCheck.FlyOfDay`, `WalkCheck.FlyTints`(빛깔 전부), `WalkCheck.FlyTintsFire`(불가의 하루살이 넷과 가득 찬 쪽). 빌드 단계 `flybook flybook2`.

## 찌가 한 말과 찌의 띠 (2026-12-31)
- `Fishing/FloatBook.cs`: 찌로 낚은 물고기마다 찌가 어떻게 움직였는지를 `Species.nature`의 값에서 바로 읽는다(`Of`, `Words`). 값을 고치면 글과 그림이 따라 바뀐다. 2026-12-31에 `FishingSim`만 떼어 어종마다 열두 번씩 돌려 재고 맞췄다. 움직임이 같은 물고기는 한 칸에 모인다. 봉돌로 낚은 것과 미끼를 적기 전의 옛 기록(`by`가 null)은 뺀다.
- 띠: 하루 안에 찌로 낚은 가장 큰 놈의 것 하나, 하루에 한 줄. 솟은 찌는 송진, 잠긴 찌는 숯. 다섯이 차면 깃털 하나를 더 들여 새 찌에서 다시 시작한다. 저장 "float book".
- 보이는 곳: 찌의 흰 배, 물에 닿는 선 아래(`Mended.ShowBands`, `BandAt`). 끝과 주황은 그대로다. 만드는 손은 `Making.Paint`, 작업대 줄은 `Recipes.Way.Band`, 저녁 한 줄은 `Crafts.Next`(파리 다음), 수첩은 `Places/FloatPage.cs`(`Notebook.FloatAt`).
- 그림: `WalkCheck.Banded`(손, 수첩 다섯 쪽), `WalkCheck.BandedWater`(14 m 앞의 찌를 띠 없이와 있이). 빌드 단계 `floatbook floatbook2`.
- 붕어의 "누웠다"와 셋째 그림은 method가 솟은 찌를 물에 눕힌 뒤(15ce2fd4f)의 모습이다.

## 물자리 (2026-12-31)
- 수첩의 물가 쪽(`Notebook.PlacesAt`부터 네 장, 한 곳에 한 면)이 위에서 본 그림이 되었다. 전의 글(`Beats.Line`)은 그림 밑에 그대로 있다. `Places/WaterPage.cs`가 땅의 높이, `Brook`의 둑과 흐름, 개울의 돌, `Shallows`의 풀과 나무와 턱에서 한 번 뜨고(`Survey`) 간직한다. 그 뒤에는 쪽을 열 때 물고기만 새로 그린다.
- 그 둘레를 아직 모르면(`Chart.KnowsAt`) 그리지 않고 그렇게 적는다. 물고기가 어디 있는지는 말하지 않는다. 그려지는 것은 낚은 것뿐이다.
- 잡은 기록에 `x, z, lie`가 늘었다(걸린 자리와 그때 읽은 `Lie`). 옛 기록은 0이라 그림에 없고 몇 마리인지 밑에 적는다. 그림 밖에서 문 것도 적는다.
- `Fishing/Spots.cs`: 셋 넘게 모인 곳 둘까지 ㄱ, ㄴ으로 두르고, 셋 중 둘 넘게 같은 것(자리, 어종, 방법, 때, 비)만 한 줄로 말한다.
- 저녁의 한 줄 "water page"(`Crafts.Next`, 찌 쪽 다음): 한 곳에서 셋을 낚은 뒤 한 번.
- 그림: `WalkCheck.WaterPages`(없음, 셋, 스물). 빌드 단계 `waters waters2`(낮, 어스름, 불가). 시험 `SpotsTests`.

## 수첩 넘기기 (2026-12-31)
- E 다음 장, Q 앞 장, 휠(패드 어깨 단추)이나 F(패드 X)로 갈래. 휠의 쪽은 작업대의 줄과 같다(아래로 굴리면 아래 갈래). 왼쪽 버튼은 지도의 표시라서 쓰지 않았다. 끝에서 처음으로 돈다. 덮는 것은 N뿐이다. M으로 편 지도에서도 똑같이 넘긴다.
- 갈래와 첫 장: `Notebook.Parts`. 쪽을 더 넣으면 여기도 고친다. 규칙은 `Fishing/Leaves.cs`, 글쇠는 `Journal.Update`, 아랫줄은 `Journal.Foot`.
- 색인표는 책 오른쪽 가장자리의 그물 하나와 그림 하나(`Notebook.Tab`, `DrawTabs`)라 그리는 수가 하나 는다. 작업대가 책을 빌릴 때(`Bare`)는 숨는다.
- 손이 찬 동안 낚싯대의 Q, F, 휠은 `Camper.Tick`이 막는다.
- 그림 `WalkCheck.Leaves`, 빌드 단계 `tabs`, 시험 `LeavesTests`.

## 상인의 부탁
- `Fishing/Favours.cs`: 부탁 여덟의 표, 열린 것 하나, 마친 것, 미뤄 둔 것. 저장 이름 "favours"(Trader.Start). 옛 저장은 빈 채로 열린다.
- 넷째 날(day 3)부터, 한 번 올 때 새 부탁은 하나까지. 기한은 없다. 다음에 왔을 때 "더 찾아보기"와 "다른 부탁 듣기"를 고르고, 미룬 것은 나머지를 다 지난 뒤 다시 나온다.
- 마쳤는지는 잡은 기록, 가방, Drying.Kinds, FishPrint와 DayCloth에서 읽는다. 다 되면 상인의 목록 맨 위에 선다(같은 물고기를 실수로 팔지 않게).
- 그날의 바람은 `Wishes`에 `Favours.Sought`로 시작하는 것으로 들어간다. 수첩 첫 장의 "상인의 부탁"은 `Favours.Lines`.
- 준 것: 노란 실과 옥빛 실은 `Deeds`의 "gift lenok", "gift risen", 황토는 `Mended.ShowBands`(찌 밑동에만, 찌톱과 흰 배는 그대로), 들깨는 `Favours.Season`(국의 말만 달라짐), 이야기는 `WaterPage`.
- 왼쪽 쪽의 엄지: `LastPage.Write`가 ThumbFrom에서 ThumbTo 사이의 줄을 안으로 들인다. 쪽마다 따로 하지 않는다.
- 사진 `WalkCheck.Favour`, 빌드 단계 `favour favour2`, 테스트 `FavourTests`.

## 편광 안경 (2027-01-01, 편집기에서 봄)
- 모습은 shore의 `Glasses`, 파는 것은 `Ware.Glasses`: 36푼(사나흘 치, 장비의 가장 비싼 걸음보다 조금 위), 늘 실려 있고 한 번만. 모자라도 무엇에 쓰는지 보임. 배의 짐은 한 덩어리 모형이라 안경 모형은 없음.
- 쓰고 벗기 `Trader.Update`: G, 패드는 십자→ 꾹. 십자→ 짧게는 사진(P)이며 이제 뗄 때 들음(`Controls.Longs`). 커서가 잠겨 있으면 어느 때나.
- 저장은 `Trade.Book.worn`, 가진 것은 `Trade.Have(Ware.Glasses)`. 옛 저장은 둘 다 없음.
- `Polar.hlsl`: 눈에서 돌아선 물결에서 0/0이 되어 먼 물에 검은 조각이 났음. `c`를 0.001 아래로 내리지 않음.
- 그림: `WalkCheck.GlassesSold`. 키와 패드는 빌드에서 `Tools/check_polish.sh <이름> glasses`(PolishPlay `Polarised`): 아직 안 돌림.

## 창경 (2027-01-01, 편집기에서 봄)
- 바닥에 유리를 댄 나무 통. `Gear.Thing.Window` 두 걸음: 배에서 열 마리 뒤(판유리, 못, 송진 둘, 노끈), 바닥 다섯 군데를 본 뒤(숯 둘, 기름, 가죽). 보이는 깊이 4 m, 8 m(`Beds.Sight`), 물빛은 `Peering.Dive`의 0.8과 1.7. 둘은 함께 고치고 `WalkCheck.GlassDepths`(3, 4, 5, 6, 8 m, 두 걸음)로 본다. 물빛은 얼굴을 넣을 때 정해지니, 점검에서 들여다보는 채로 걸음을 올리면 옛 물빛이 찍힌다(2027-01-01에 그래서 5 m로 잘못 낮췄다). 판유리는 `Ware.Pane` 11푼, 등불 유리는 굽은 것이라 따로 둔다.
- 모양은 강릉 창경(hdhy.co.kr 20912)과 미즈마키 박물관의 것: 물 쪽이 넓고 얼굴 쪽이 좁은 사다리꼴, 맨 널(`Taper`). 한국 것의 치수, 메운 재료, 안을 검게 하는지는 자료로 못 찾았다.
- `Boat/Peering.cs`: 노를 거두고 줄을 다 감은 채 배 옆을 내려다보면 E. 통은 코드로 만든다(널은 배의 재질, 줄은 닻줄, 유리는 등불). 물속 그림은 HDRP의 `underWater`를 들여다보는 동안만 켠 것이라 평소 프레임에는 없다.
- `Fishing/Beds.cs`: 2.2초 바라본 바닥의 깊이, 바닥, 본 물고기. 7 m 안은 한 자리. 저장 이름 "beds", 옛 저장은 빈 채로 열린다. 공책 그 물의 쪽에 작은 가위표와 깊이, 본 물고기는 속이 빈 것으로(`WaterPage`).
- 입질, 나타나는 물고기, 힘은 그대로. 들여다보는 동안만 물고기가 풀 사이로 내려가 서고(`Holding.High`) 수면의 흐림이 없다(`Hidden`). 창틀에 가린 것은 세지 않는다(`InGlass`).
- 점검 사진은 `Guide.Draw`를 늘 덧그려 통 속에도 표지가 보인다. 게임에서는 `Guide.Quiet`가 감춘다.
- 그림: `WalkCheck.GlassBox`(만들기, 배 옆으로), `WalkCheck.GlassBeds`(바닥, 공책, 작업대). 메모리 때문에 둘로 나눔. 시험 `BedsTests`, `LadderTests`.
- 서 있는 죽은 나무의 밑동이 까맣던 것은 물이 아니라 모형의 꼭짓점 색(산 전나무의 흔들림 무게, 밑동 0) 때문이었다. `Twigs.hlsl` 끝에서 줄기는 1로 두고 수면 아래는 반으로 어둡게 한다. 모형을 다시 만들지 않았다.
- 빌드 단계 `peer peer2`(`Camp/PeerPlay.cs`): 키로 물풀, 패드로 턱, 둘째 걸음으로 8 m, 들여다보기 전과 동안의 프레임, 공책, 이어 열기.

## 수심추 (2027-01-01, 20~30일째)
- `Boat/Sounding.cs`: 배 발치의 추를 내려다보고 E. 내리기, 바닥(한 번 들었다 다시 대 봄), 두 손으로 번갈아 걷기, 밑을 눈앞에 돌려 보기까지 저절로 가고, 내리는 동안 E로 그만둔다. 추와 줄, 눈표, 묻은 것 모두 코드로 만든다. 줄은 `Draw`의 네 점(추, 아래 손이나 뱃전, 위 손, 사리).
- 첫 줄은 10 m에 천 눈표(다섯째마다 빨강), 밤에는 등불이 있어야 한다. 둘째 줄은 20 m에 가죽 눈표, 밤에도 된다(`Beds.Reach`).
- 묻는 것(`Sounding.At`)은 `Ground.hlsl`의 앙금 식을 간추린 것이라 그림의 얼룩과 자리까지 맞지는 않는다. 4 m보다 깊으면 거의 늘 앙금.
- 적는 곳은 창경과 같은 `Beds`: `foot`이 null이 아니면 잰 곳, `bed`가 ""이면 창경으로는 안 본 곳, `over`는 줄이 모자란 곳("10+").
- 공책의 선: `Fishing/DepthLines.cs`(잰 곳과 물가를 삼각형으로 이음, 45 m보다 먼 사이는 잇지 않음), `WaterPage.Soundings`. 5 m와 9 m 선은 짐작으로 옅게 끊겨 늘 있고(`Sheet.guess`), 세 군데부터 잰 삼각형 안에서는 사라지고 3, 5, 7, 9 m의 또렷한 선이 대신한다.
- 재료: 상인의 납 한 덩이(12푼, `Ware.Lead`, `Food.Lead`). `LadderTests`의 보통 걸음으로 21일째와 24일째.
- 생김새는 사진을 보고 만들었다(2027-01-01): 위키미디어 공용의 Portable Antiquities FindID 709532(2.5 kg, 여덟 모, 불거진 밑, 납작한 귀와 둥근 구멍, 돌에 팬 자국)와 마드리드 해군 박물관의 추 둘. 밑의 홈과 눈표 달린 줄이 보이는 사진은 찾지 못해, 그 둘은 글(navyandmarine.org, yachtingmonthly.com)을 따랐다. 홈의 너비, 1 m마다의 눈표, 우리 민물에서 쓴 일은 짐작이다.
- 닿는 순간은 `Act.Feel`: 손이 조금 들리고 줄이 1.3초 늘어졌다가, 들어 보면 팽팽해지고, 다시 대면 늘어진다(`Draw`의 `Limp`).
- 그림: `WalkCheck.LeadHands`, `WalkCheck.LeadPage`. 그만두기만: `WalkCheck.LeadStop`(그림 없음). LeadHands에 그림을 더 넣으면 12 GB 제한에 걸린다. 빌드 단계 `plumb plumb2`(`Camp/SoundingPlay.cs`).

## 바늘빼기 (2027-01-01)
- `Fishing/Swallowed.cs`: 둘째 날부터 미끼(`bait:`, `ledger:`)로 낚은 0.5 kg 아래 물고기 넷 가운데 하나는 바늘을 깊이 삼킨다. 잡은 기록의 시각에서 셈하므로 저장할 것이 없다. 입질, 챔질, 힘은 그대로다.
- `Tackle/Disgorger.cs`(Angler의 한 부분): 맨손이면 물고기가 몸을 튼 뒤 손끝이 2.6초 더 더듬고(`Fumbling`, 세는 것은 `Swallowed.Step`: 전에는 프레임이 걸친 만큼 1초까지 짧아졌다), 그만큼 물 밖에 더 있는 것으로 친다(`Looks`). 바늘빼기가 있으면 오른손이 그것을 쥐고(`Hands.TakeHook`, `Wield`) 전과 같은 시간에 뺀다.
- 깊이 삼킨 것을 세 번 놓아주면 열린다. 잔가지와 기름. 작업대에서는 "미끼" 묶음("낚시"는 열 줄이 다 찼다).
- 모양은 Blaine 1858, 988쪽의 그림(위키미디어 공용). 길이 15 cm와 넷에 하나는 짐작이다.
- 그림: `Logs/hands/what.txt`에 Disgorge, `HandsCheck.Some`. 빌드 단계는 `disgorge`, `disgorge2`(`Camp/DisgorgePlay.cs`): 붕어를 `Meet`로 불러 낚고, 기록의 시각만 규칙이 깊다고 하는 다음 분으로 옮긴다. 빌드에서 모두 돌았다(맨손 5.2초, 도구 2.7초).
- 까닭을 알리는 글은 무릎을 꿇는 순간 `Teach`로 바로 뜬다. `Hint.Once`는 손이 빌 때까지(`Hint.Hold`) 기다리므로 물고기가 떠난 뒤에야 나왔다. 그때 "revive"는 다음 물고기로 미룬다.
- 막대와 갈라진 끝은 한 그물(`Split`), 나뭇결은 64x256 그림(`Grain`).
- 깎기는 `Camp/Paring.cs`(Handwork): 칼 여덟 번에 양쪽을 두 번씩 납작하게 깎고(사이마다 가지를 뒤집는다), 마지막에 날을 끝에 대고 눌러 가른다. 칼은 늘 왼손에서 바깥으로 간다. `Angler.Split(굵기)`의 점을 프레임마다 옮긴다(`Shape`). 가르고 나면 넓은 면을 눈 쪽으로 돌려 가까이 들어 갈라진 끝을 보인다(`After`). 그림: `WalkCheck.Slimmed`, 빌드는 `disgorge`.
- 손에 칼이 있는 동안(`Making.Cuts`, `Whittling.Busy`) 작업대의 칼은 보이지 않는다.

## 가진 것 (2027-01-01)
- `bag` 단계의 뒤 절반은 `Camp/BagPlay.cs`: 등에 멘 낚싯대, 맨 플라이, 안경을 E로, 통나무와 배에서 펴기, 패드의 십자 아래 길게(시트)와 짧게(보온병).
- 천에서 고른 작은 것(플라이, 깃털, 털, 벌레)은 앞자락으로 나오며 커지고(`Pouch.Seen`), 고른 것에는 안내 윤곽이 있다. 플라이만은 윤곽이 깃털 올을 다 따라가 가리므로 없다. 해가 지면 그림자 없는 작은 빛(`Pouch.Shine`)이 고른 작은 것에 떨어진다. 그림: `WalkCheck.PickedOut`, `PickedOutAtNight`, 빌드는 `bagaway`.
- 그 빛의 값(2027-01-01, 23시, 2560x1440, 번갈아 네 번씩): 켜면 17.28 ms, 끄면 17.35 ms. 잴 수 있는 차이가 없다.
- 노를 젓는 중에는 I가 열지 않고 "먼저 E로 노를 거두세요"라고 한다(`Journal.Free`). 의자 위에서는 열린다.
- 화면 너비의 0.56을 넘는 알림과 설명은 두 줄로 나뉜다(`PadMap.Middle`: 문장 끝, 쉼표, 가운데 빈칸 차례). 열쇠 안내는 전처럼 한 줄이다. 만든 뒤의 글은 `CraftsTests.ResultsPartInTwo`가 한 줄 62자 아래로 지킨다.
- 시트 아래의 열쇠 줄은 쪽을 넘으면 들어가는 크기로 줄고(`WorkbenchPage.Keys`), 패드에서는 짧은 Y로 덮으라고 한다(`Closes`). 키보드와 패드를 바꿔 잡으면 시트가 다시 그려진다(`HeldPage.padded`). 그림: `bag-pad`, `disgorge-row-pad`.
- 시트를 덮은 직후에는 낚싯대가 아직 손에 없어 `Rods.Swap`이 거절한다. 그래서 `Belongings.Change`가 돌아올 때까지 기다린다.
- 재료의 설명은 재료 자체의 쓸모만 말한다. 배우지 않은 물건의 이름은 넣지 않는다.
- 상인이 없는 오래된 장면으로 빌드하면 안경 줄에서 오류가 난다: 먼저 `WorldBuilder.Build`.

## 만든 뒤에 보이는 것 (2027-01-01)
- 만든 것은 글보다 조금 위로 올라오고(`Making.Show`), 글은 화면 맨 아래에 선다(`Hint.Under`).
- 통발은 다 엮으면 진짜 통발을 두 팔로 2.8초 들어 보인 뒤 모닥불 곁에 놓고 윤곽을 켠다(`Trap.Present`). 안내 표시도 개울이 아니라 통발을 가리킨다.
- 그림: `WalkCheck.Results`(여덟 가지, 일하는 중 / 들어 보임 / 그 뒤), `WalkCheck.ResultTrap`.
- 통발은 진짜 통발의 그물로 엮인다(`Camp/Weaving.cs`): 테에 살을 세 번에 나누어 꽂고, 겹가지 다섯 줄이 입에서 꼬리로 가며 살을 조이고, 끝을 묶는다. 면을 일의 차례로 한 번 늘어놓고 길이만 늘인다. 그래서 `trap.fbx`는 읽을 수 있어야 한다(isReadable). 그대로 `Trap.Present`로 이어진다.
- 훈연대는 장대 셋을 왼손에 쥐고 끈을 아홉 번 감은 뒤 벌려 보인다(`Camp/Lashing.cs`). 낚싯대 걸이와 등불 장대는 배에 서는 그 크기로 깎이고(`Boat.CradleSize`, `PoleSize`), 다 되면 묶을 끈이 감긴다. 놋쇠 갓은 갓을 문질러 닦는다.
- 안내가 훈연대, 낚싯대 걸이, 등불 장대로 이끌고 가까이서는 고리와 이름을 붙인다(`Goals.Smoker`, `Cradle`, `Pole`).
- 그림: `WalkCheck.Woven`, `WovenAtNight`, `ResultsOfWood`, 빌드는 `made`(밤에 패드로 엮어 들고 가 담그기).
- 2027-01-02: 엮는 동안 왼손은 테를 쥐고, 어두운 안감은 손에 든 통발에서 뺐다(살 사이로 불이 보인다). 다 엮은 뒤에도 엮던 것을 그대로 들어 보이고(`Weaving.After`), 그동안 바닥의 진짜 통발은 숨긴다(`Trap.Aside`).
- 끈은 두 가닥으로 꼰 갈색 털끈이고, 감는 손은 눈앞을 낮고 빠르게 지나 뒤로 천천히 돈다.
- 통나무 벽(`Camp/Stacking.cs`): 눈을 잠깐 감은 사이 말뚝과 아래 통나무가 서고, 위의 둘은 두 손으로 말뚝 사이에 내려놓은 뒤 양쪽을 끈으로 묶는다. 벽의 그물(`reflector.fbx`, isReadable)을 조각내어 쓴다. 벽 바깥쪽에 설 자리가 없으면 예전처럼 가지를 깎는다.
- 벽, 선반, 통발 엮는 차례는 세상이 뜰 때 미리 만든다(`ReflectorWall.Lay`, `Shelf.PutUp`, `Weaving.Ready`, `Stacking.Cut`): 벽이 서던 프레임 227 ms가 33 ms로 줄었다. 편집기에서 `WalkCheck.Costs`로 한 프레임 비용을 잰다.
- 등불 걸이는 다 되면 꺼진 등불이 8 m 안에 있을 때 그 등불을 걸어 보인다(`Making.HangLantern`). 물가 자리가 없으면 글이 통나무부터 옮기라고 한다. 방울은 받침에 달리는 바로 그 가지다(`Rests.Bell`).
- 안내: 방금 만든 것(`Goals.Made`)이 먼저고, 그 사이 들은 곳은 `Guide.next`에 기다렸다가 가까이 가 보거나 25초가 지나면 나온다.
- 그림: `WalkCheck.Stacked`, `Sticks`, `CrookAndBell`; 빌드는 `made`(밤의 통발)와 `sticks`(나머지 일곱, 그 사이 상인의 종).
- 11일째, 버들 고리(`Fishing/Hoops.cs` 규칙, `Camp/HoopAfloat.cs` 물건, `Camp/Bankside.cs` 물가 자리): 9, 12, 15 m에 띄우고 다섯 번 던져 세 번이면 익힘, 천 조각과 수첩(`Places/CastPage.cs`)이 남는다. 처음의 15, 20, 25 m는 버렸다: 누르는 동안 조준 고리가 15 m에서 초속 40 m, 20 m부터 100 m 넘게 달려 고리 안에 든 시간이 15 ms뿐이다(FullLoad 1.6 s의 곡선. 셈: ~/Library/Caches/WildCampingWork/notebook/casts.py).
- 조준 고리(`Angler.Lands`)는 9 m에서 실제로 떨어지는 자리보다 1.0~1.3 m 짧게 선다. 그래서 말이 "닿으면 놓으세요"이고, 한가운데에서 놓으면 길다. `Lands`를 고치면 이 말과 `HoopPlay`의 1.2 m도 고친다.
- 13일째, 떠내려온 옛 찌(`Fishing/OldFloat.cs`, `Camp/Adrift.cs`): 너머로 던져 감거나 배에서 E. 작업대 곁에 서고, 새겨진 세 마리를 수첩에서 제 물고기와 견준다.
- 그림 `WalkCheck.Hooped`, 빌드 단계 `hoop`(패드로 띄우고 네 번 던지고 옛 찌를 감아 온다)와 `hoop2`(저장).
- 긴 프레임: 단계 `hitches`는 사진 없이 여덟 가지를 만들고, 28 ms 넘는 프레임마다 스크립트, 그리기, 프레임 사이(그래픽이나 기계를 기다림)로 나누어 적는다(`FrameParts`). 물건이 다 되는 순간마다 등불 빛의 그물 넷을 다시 짓던 10~14 ms(`Lantern.Rubbed`)가 우리 것이었고, 빛이 달라질 때만 짓게 했다. 갓의 333 ms는 사진 없이는 나지 않았다.
- `SAVE=<저장 폴더> Tools/check_polish.sh 이름 hoop3`: 옛 저장을 베껴 20일째에 이어 한다.
- 고리에 흰 자작나무 껍질 여섯 띠: 안내를 꺼도 해 질 녘 9~15 m에서 보인다. 한밤(20:20)에는 안내 고리로만 보인다.
