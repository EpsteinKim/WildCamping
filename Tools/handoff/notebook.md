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
