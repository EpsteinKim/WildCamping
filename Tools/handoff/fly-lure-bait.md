# Handoff: fly, lure, bait, changing the tackle

Branch worktree-agent-a37970846b364c4e6. Contains integrate 5d8511c (tarn, shore plants, Appetite) and species 7b2939d. `Angler.Hunger` puts Appetite on all three rods. Binding: float fishing feels unchanged, no push, no regenerated world files in commits, no deleting command.

## Merging
- `TackleBuilder.Add(player, ground);` last in WorldBuilder.Build, after every other Add, before SaveScene. Without it: no bait, no rod rest, float only.
- Shared files touched: Angler, FishingSim, FishingLine, Hands, HandHold (Pinch), Arm (closed shoulder), FishingSounds, ChoreSounds, Forage, Pouch, StewSim (enum Food), CampSpot (enum Kind: Rod and Lure after Bath and Hung), Frame (key list), CREDITS.md. Food.Caddis must stay 5: saves hold the numbers.
- Untracked files that Add makes: Assets/World/tackle_*, bait_*.

## How it is built
- Scripts/Fishing: `FlyLine` (weighted chain, swing and stroke timing in its own 1/240 s step; `Lean` tips the rod 27 degrees out so the loop is seen; `Spoil` when a branch is touched), `Chase` (a fish that comes, takes or turns away), `FishingSim` with `lure` and `wooden`, `Hook`, `Carry`, `Spooling`.
- Scripts/Tackle: `AnglerTackle` (partial Angler), `Baiting`, `Rods`, `Tube`, `TacklePlay`.
- The fly line uses the rod's material, transparent in HDRP's sense, with `_ExcludeFromTUAndAA`: TAA wiped the moving loop out. It shines a little by day and not at night (ShowFly).
- `HandHold.Pinch`: thumb and index fingertip meet; the numbers come from a search over HandShape.Finger. Usable for any small thing.
- Saves: `rods` [in hand, on the back, 1 for the wooden minnow], `bait`. Missing or the older two numbers: fine.

## Looking without play mode
`Tools/unity.sh TackleCheck.Baiting "TACKLE SEEN"`, also `.Line` and `.Finds`: five 1440p pictures each, new folder Logs/tackle-edit/NN-name.

## The one check on the merged game
1. World with the Add line, then `Tools/unity.sh TackleBuilder.BuildCheck 'TACKLE PLAYER BUILT'`. Or `APP=/full/path/Game.app` before the next command.
2. `Tools/check_tackle.sh fly pool lure minnow bait rods`. At most 175 s a stage; new folder Logs/tackle/<stage>-NN, report.txt without WRONG, sheet-N.jpg.

| Stage | Look for |
|---|---|
| fly (stream, noon) | yellow loop opening to the left in fly-1NN-cast; a fish at the fly in fly-31; hooked, landed |
| pool (dusk) | the same; the line does not glow in the dark |
| lure | line ends at the spoon; lure-20 a fish behind it |
| minnow | floats after the cast, dives when reeled (depth in the report), comes up when left |
| bait | hook in the left fingertips, worm in the right; bait-hopper-leap, then caught by coming slowly |
| rods | rest by the fire, two lures on the bar, saves ok |

If no fish takes the fly: `drag` in the log must stay under 0.35 for some seconds.

## Never seen in the running game
All of this round: leaning cast, branch touch, minnow, hopper, pinch. From before: fishing from the boat, snag and release, letting go a fly-caught fish, sounds by ear, frame time.
## Weak
The line touches tree trunks and crowns as plain cylinders, not real branches. The hopper jumps in a straight arc without opening its wings.

# Round of 2026-12-17, stopped by the user before it was finished

Merged in: integrate ca3f3bf, species up to c1535b2 (big fish in both arms), tarn 5b0f305 (rings), fish in sight (a8283e8bbbf937f20). Needs no new world parts; Rods.lures and the rest are as before.

## Done
- Boat: fly and lure from the thwart. `Boat.Round` leads the drawn line over the rail or under the keel. A fish on fly or lure may run under the hull (`FishingSim.Shelter`), the line then saws (`Snags.cs`, Hull) until one turns to its side, and it cannot be landed through the hull (`Barred`). The float does none of this. A lure trails behind the drifting boat once the reel was touched.
- Snags (`Scripts/Tackle/Snags.cs`): trunks, logs, weeds, ground. Twitching shakes it free, a steady pull tears it out of weeds, pulling from more than 55 degrees round or from right above frees it. Hauling breaks the line after some 4 s, with a warning at 12 N. In the boat the line draws the hull along, and the oars can be taken with a stuck lure.
- A broken line costs the lure (`Angler.Bare`). Both lures then hang at the rod rest, E ties one on. In the save: `rods`, third number 2.
- Letting go from fly and lure uses the species agent's way. Fixed: the lure hung 0.8 m under its line, the fly kept its far-off size in the mouth, the fly line was flung about on getting up.
- Rise: `Fishing/Rise.cs` decides the look by kind, weight and hour (nose, roll, splash, pop, back, swirl, slap), `Wildlife/Risers.cs` draws it. `Rings.Rise` calls `Risers.Show`; when and where stay with the tarn agent, who has agreed to this.

## Seen in the built game (Logs/tackle boat-01, snag-01, release-01, rises-01, at 593c11a)
Fly cast sitting, line over the rail, 1.9 kg landed into both arms and let go beside the boat, small and big fish let go from the shore, lure held by wood and by weeds, shaken free, freed from 60 degrees round, new lure tied on.

## Not seen, or failed and only then changed
- The last unit test run (593c11a) had 133 pass and 1 fail: the mandarin fish was sorted as Swirl. Corrected, tests not run again. Everything after 593c11a only compiles.
- A fish under the hull: 0 times in the one play, 9 of 15 in the unit test; its chance was raised from 0.45 to 0.6 since.
- Line broken on a snag, the bare line, the loss in the save and the weeds tearing out did not come about in the play: the test left the line slack. Test corrected.
- Small fish let go from the lure: the test hooked it while the rod was still being changed. Test corrected.
- Rises: the body was seen for Splash and Pop only, the pictures came too early for the others. The rings could not be made out in wind at 7.5 m; whether they are too weak is open. Nothing rises in the brook, its water draws no rings.
- The trailing lure was watched for 3 s only. Rowing round to a stuck lure was never played; while the oars are out, rod and line are not drawn.
- Sounds by ear, frame time.

## Next
`Tools/unity.sh TestRun.All "TESTS PASSED"`, a build, then `Tools/check_tackle.sh rises snag boat release`.

# Round of 2026-12-21: finished without a play

Merged integrate 72229b7 (Mirror.cs: integrate's side, which redraws after a leap in time). The fish agent's c1535b2 is in this branch unchanged; two-hand holding, smelt and stone food are theirs.

## Done and checked
- Unit tests: `Tools/unity.sh TestRun.All "TESTS PASSED"`, 135 pass, 0 fail (the mandarin fish is Splash now).
- `Snag.Slips` (Scripts/Fishing/Snag.cs): a stuck hook comes out only under a pull of 1 N or more, from more than 55 degrees round on stone and ground, 70 on sunken wood, or from right above. Unit test `AStuckHookComesOutFromTheOtherSideWhenPulled`. RodPlay's snag stage now reels a little at each step round the trunk.
- Roll rise: arch 0.04 l high and 0.8 l round (was 0.1 and 1.5): head, back and tail in turn, no longer the whole fish lying on the water.
- Edit-mode pictures, new: `Tools/unity.sh TackleCheck.Rises "TACKLE SEEN"` (each rise at 7 m, 7:30) and `TackleCheck.Boat` (fly cast over the bow, from behind, lure cast). Seen: Splash body and spray, Roll in three moments with rings, carp back, Pop, Sip nose; fly loop over the boat, lure 24 m out. TackleCheck now begins the Wildlife (Kinds needs its Woods).

## The play test, on the merged game
`Tools/check_tackle.sh rises snag boat release`
| Stage | Look for |
|---|---|
| rises | Roll shows head, back, tail, not a fish lying flat; Splash throws spray; rings readable at 7 m |
| snag | held by the trunk, shaken free, "came free NN degrees round" with NN over 70, line broken after some 4 s of hauling, bare line, loss in the save |
| boat | fly cast sitting, line over the rail; a fish under the hull at least once; lure trailing |
| release | small and big fish let go from fly and lure |

## Untested
Everything since 593c11a has never run in a built game: the boat, snag, break and release changes, the new Roll, the pull needed to free a snag. Rings in wind at 7 m are still faint in the pictures (wind 1.0); their strength is the tarn agent's. Nothing rises in the brook. Sounds by ear, frame time.

# Reading the water, 2026-12-21

## Built
- `Lies` and `Reading` (Scripts/Fishing/Lies.cs): seam (quick water within 1.1 m of slow, the slow side counts whole), drop (1.2 m of fall within 1.5 m, not the bank), shade (trees within 3.5 m, by day, most under a clear sky), wood (Shallows timber), inlet (within 8 to 26 m of Brook.Mouth). `Bites`: 1 over open water, the best lie adds up to 1.1, the others a quarter each, at most 2.4. Dry samples are left out, so a bank is no seam and no drop-off.
- `Angler.Read` (Scripts/Tackle/Reading.cs) multiplies the fly's and the lure's patience; the float and `Hunger` are untouched. Re-read when the bait moved 0.7 m. On the first hook-up at each kind of lie a short hint names it (`lie-Seam` and so on).
- `BrookRises` (Scripts/Wildlife/BrookRises.cs, added to Wildlife's list): fish rise in the brook's pools and runs and in the plunge pool, 6 to 25 m off, at a fifth of the lake's rate times the place's `Bites`; Risers draws them. No rings there: the stream water takes no decals.
- Unit test `FishHoldWhereTheWaterChanges`. 136 pass.

## Measured in edit mode (`Tools/unity.sh TackleCheck.Brooks "TACKLE SEEN"`, Logs/tackle-edit/02-brook for the pictures)
- Across the whole brook 156 of 2900 places are seams and 230 drop-offs; of the places where it lets a fish rise near the test pool, 260 of 479 are better than 1.5, so rises gather at the lies.
- The lake within 30 m of the camp shore: 7 of 428 places better than 1.5, all drop-offs. That shore is plain; wood, shade and the inlet lie elsewhere.
- Pictures: masu sipping and rolling in a pool, a lenok in the plunge pool.

## Play test
`Tools/check_tackle.sh reading`: by a brook pool at 17:30 for 100 s. Look for: at least one rise counted in report.txt, reading-rise-N.jpg with a fish at the surface. Then `fly` and `pool` as before: a fish should come sooner when the fly drifts along a seam than in the middle of a run.

## Untested
Never run in a built game. The bite gain is not measured in play; the hints are never seen. The tarn has no inlet in this rule.

# Structure to read before the camps, 2026-12-21

Supersedes parts of the round above: `Reading` now also has `weed` (the edge of a bed: `Lies.WeedEdge`, the thick middle counts nothing) and `stone` (Shallows' Stones haunts); `Drop` is now a break of slope (the deep side at least 0.3 m per m steeper than the shallow side), so an even slope like the tarn's bowl is no drop-off; shade counts trees within 5 m; inlet is `Rill.Far`, the nearest of Brook.Mouth and the rills, a rill counting as if twice as far.

## Built
- `LiesBuilder.Add(player, ground)` (Assets/Editor/LiesBuilder.cs), called at the end of TackleBuilder.Add, after Shallows exists; a second call returns when a `Lies` object is there. Lake, along the shore from the camp, the lane straight out kept open for the float, the boat's landing (18 m) and the mandarins' heaps (10 m) avoided: two fallen firs (Timber haunts, LOD 1 and 2 without shadows), three boulders with their backs out (Stones haunt), a weed bed with lilies and pondweed appended to Shallows.stands, three firs planted at the waterline (terrain trees; an earlier call's are removed first). Tarn: a runnel of nine stones and a `Rill` (Scripts/Tackle/Rill.cs) that drops small rings where it enters, within 45 m of the eye.
- Merging: no new world files beyond what Add writes into the scene and Ground.asset; no WorldBuilder change.

## Measured (`Tools/unity.sh TackleCheck.Waters "WATER camp"`, maps in the log, pictures in Logs/tackle-edit/14-waters)
- Lake, water within 20 m of the shore and 35 m along it from the camp: 37 of 317 better than 1.5 (12 %): wood 19, stone 10, weed 8. Before: 0.
- Tarn by its camp: 78 of 540 (14 %): drop 54, inlet 24. Before the new drop rule: 85 % drop-off.
- Brook with the new drop rule: 156 seams and 22 drop-offs of 2900 places; rises near the test pool are now mostly over plain water (31 of 476 better than 1.5). Tail-outs are not read.
- Pictures: lake-north (fallen fir, firs over the water), lake-boulders, lake-weed (the south fir and lily pads), tarn-rill (stones to the water).

## Weak, untested
- Never in a built game. The tarn rings were not seen in edit mode (its surface's decals); the rill reads as a line of stones, no running water. Shade is nearly never the best lie: the water deeper than 0.4 m lies over 5 m from the trees. Shallows' Calm picture does not know the new weed bed, so its lilies sit on waves. Planting firs at the waterline changes Ground.asset.
- Play test: `Tools/check_tackle.sh lure` and `fly` from the camp shore, casting to the fallen fir north of the camp; expect snags there and quicker takes than in the open lane.

## Fixes after the first look (2026-12-21)
- Fallen firs: each LOD mesh is cut by height where it lies (`LiesBuilder.Soaked`): `lies_wood_wet` (dark, glossy) below 0.12 m over the lake, `lies_wood_dry` (grey-brown) above; laid 0.05 m under the waterline at the butt and 0.3 m over the bed at the crown, so they lie half sunk. Add writes Assets/World/lies_fallen_*.asset and lies_wood_*.mat, like tackle_*: regenerated, not committed. The older firs of ShallowsBuilder still use the white `deadwood`.
- Shore firs are terrain trees drawn by Trees from the forest's fir_*_look, so crowns, LODs and shadow meshes are the forest's own; seen whole in 16-waters/lake-firs.jpg.
- `ShallowsBuilder.Calm(stands)` is public now and LiesBuilder calls it again, so the new pads lie on still water.
- After this merge of integrate the committed scene did not open in edit checks (a roast material gone) until `Tools/unity.sh WorldBuilder.Build "WORLD BUILT"` was run here. The world files that were in this worktree before are in the stash "a37970846-regenerated-world-before-merge-2026-12-21".
- Pictures: Logs/tackle-edit/16-waters. Counts unchanged: lake 12 %, tarn 14 %.

- The shallows agent's fallen firs (ShallowsBuilder.Sink) go through LiesBuilder.Soaked too, as Assets/World/shallows_fallen_*.asset (regenerated). Seen in Logs/tackle-edit/17-waters/old-fallen.jpg.
- The root plate is cut off at 0.45 m of the model and the trunk end capped with a splintered disc: seen end on it was a dark fin. Logs/tackle-edit/20-waters/old-fallen.jpg.

## Merged-build failures fixed (2026-12-21)
- Snag: reeling a stuck lure holds the line at 16 N (drag capped) and it breaks only after 3 s past the 12 N warning (`Patience`); the test's normal pulls no longer break it. The test tells a break from freeing, walks round the lure itself (it may be held by weed metres from the trunk), reels until the line pulls, twitches instead of hauling when the lure catches again on the way in, and jiggles the lure fast enough to catch.
- Fly: the test picks a bank with no tree within 2.5 m of the back and forward cast and casts up the stream; when the fly falls off the water it aims as far the other way, as a person would. The fly lands 10 to 25 degrees left of where one looks (FlyLine.Lean): a person corrects by eye, but it is a real bias in the game, left as it is.
- Pool: a protected fish (열목어) is expected not to be kept.
- Angler.Dress no longer throws while the game closes.
- `Tools/check_tackle.sh snag fly pool` with Builds/WildCamping.app from this worktree: all ok (Logs/tackle/snag-11, fly-11, pool-06; pool-05 had a lenok let go).
- Reading stage: the float lay on the grass because the rod stayed in hand from the stage before and its rig hung where it was left. The stage now puts the rod away (Angler disabled) while it watches, and photographs each rise through a long lens at `BrookRises.Last`, 0.6 s after it is counted. Not run since: by the user's plan the built game is tested once at the end of the week. Command: `Tools/check_tackle.sh reading fly pool snag` after `Tools/unity.sh Builder.All "PLAYER BUILT"`, with `APP=$PWD/Builds/WildCamping.app`.
- Fly direction (game): `FlyLine.Aim`, set each frame from the eye, drives the running leg of the loop that way and damps what the leaned rod throws aside; the animation is unchanged. Edit mode `Tools/unity.sh TackleCheck.Aim "AIM END"`: 1.6 to 2.2 degrees right of the look in four casts (before: 10 to 25 left). Unit test `AnAimedFlyLandsWhereOneLooks`.

# A fish worth going back for, 2026-12-21

## Why this one
After an hour a fisher here has learnt the rods and the water, and every fish is one of the table's: what is missing is a reason to come back to one place at one hour with care. Moving between waters already has reasons (Appetite by hour, rises, the lies), and the notebook already keeps kind, weight, hour and place of each catch. So the single best addition is one known fish: the old trout of the fallen fir north of the camp. It uses what was built before (lies, rises, fly aim, drift) and asks for all of it at once.

## Built
- `Wise` (Scripts/Fishing/Wise.cs, pure): about only at the hatch (Rises.Hatch) and when not put down; a fly landing within 0.7 m of it, or somebody within 6 m, puts it down for 2 hours; once hooked, landed or lost, it keeps away 48 hours. Unit test `TheOldTroutFeedsAtTheHatchAndIsEasilyPutDown`. 140 tests pass.
- `OldTrout` (Scripts/Tackle/OldTrout.cs) on "Old trout" under `Lies`, placed by LiesBuilder past the crown of the north fallen fir, 1.5 m deep, 15.5 m from the nearest bank: a slow roll (Risers, 2.6 kg 무지개송어) every 35 to 80 s at dawn and dusk within 45 m, a hint once; a bow wave and scatter sound when frightened; saved as "old trout" (the hour it is back).
- `Angler.Come`: a fly or lure (not the float) that comes within 1.8 m of its lie while it is about brings the old trout instead of the table's fish; `Strike` tells it it was hooked.
- Edit mode `Tools/unity.sh TackleCheck.Old "OLD END"`: depth and distance, two pictures of its roll at 19:12 (Logs/tackle-edit/02-old-trout; dark at that hour; the white tangle on the right is the edit-mode spray, not part of it).

## Untested
Never played. Whether 15.5 m from the bank is reachable with the fly without wading closer than 6 m: the fly line reaches about 14 m, so the angler must wade a little or take the boat; check in play. The hint texts are never seen.
Play test idea (not written): stand on the beach south of the fallen fir at 19:00, cast the fly to the lie, expect "the old trout" in the log within a few minutes; cast onto it and expect no more rolls for two hours.

## Old fish, second round (2026-12-21)
- The trout's lie is now found by stepping out from the crown until the nearest bank is 11.5 m off: 11.5 to 12.5 m from the bank, 1.1 m deep, within a long careful fly cast; the shore firs and the fallen fir's butt are the cover to come up behind. Wading or the boat still work.
- Learning it is there: each roll also plays a quiet heavy splash (WildSound.Splash 0.4), heard at the camp at dusk; once seen within 35 m the notebook's page of that kind gets "쓰러진 전나무 끝에서 저녁마다 크게 구르는 놈이 있다." until a fish that heavy is caught (`OldTrout.Note`, called from Notebook.Notes). Saved per kind ("old 무지개송어", "old 산천어").
- `OldTrout` is now one component for any old fish (kind, kg, place); `OldTrout.Taking` is what Angler.Come asks. The second: an old 산천어 of 0.9 kg in the plunge pool under the ledge of the fall, Brook.Place(-4, Landing + 2.2), 2.2 m deep. Same rule (Wise): rolls at dawn and dusk, put down by a fly on its head or by wading within 6 m, away two days once hooked. The tarn already has the species agent's 늙은 곤들매기, so nothing was added there.
- Not checked: Tools/compile.py fails on integrate's new Pad assemblies (Unity itself compiles; 145 tests pass), so compile through `Tools/unity.sh TestRun.All` until it is updated. Never played.

# The first hour for a newcomer, 2026-12-21

A read of the code path from the start to the first fish on each rod (float, fly, lure, bait) found ten places where a newcomer gets stuck; the worst three are fixed, with one more that cost two lines.
1. A fish frightened by steps or a shadow said "너무 일렀다. 물고기가 달아났다" though nothing was pressed (Angler.cs, the wary check calls Sim.Strike), and with fly and lure it said nothing. Now it says "발소리에 놀라 달아났다" or "그림자가 물에 드리워 달아났다", and once: brook and pond fish hear steps and see shadows, stand still with the sun not behind you.
2. The fly's drift hint told the player to strip with the right button, which drags the fly, and a dragged fly is refused (drag over 0.35 m/s, Chase leaves over 0.22) without a word. The hint now says to take in only the slack; a fish turning from a dragged fly says so (Teach "drag"); stripping the line too short says to cast again.
3. Baiting was silently impossible unless the float rod was in hand and reeled in: the pouch now says why ("찌낚싯대에만 꿸 수 있습니다" / "찌를 감아 들이면 꿸 수 있습니다", `Baiting.Why`).
4. Q did nothing before a rod was taken from the rest: it now says the other rods are at the rest by the camp, or to reel in first.
Float timing and feel are unchanged. 145 unit tests pass; none of this has been played.

Left, in order: the lure strike window is 1.3 s and its hint appears in the same frame (Chase.cs:93); 산천어 on the float takes for only 0.55 to 0.8 s (Species.cs:174, species agent's table); the float hint says "쑥 잠기면" but 붕어 lifts the float (Angler.cs:212); queued fly and lure casting hints can be dropped behind the rest's offer (Hint.cs:43); "바늘이 빠졌다" gives no cause (2.5 s of slack); the fly gets none of the float's "too shallow / not at this hour" lines.

## Hint wording fixed (2026-12-21, second pass)
- Float: "쑥 잠기거나 솟아 누우면"; the first crucian take (nature.lifts) says at once "찌가 솟아 눕는다. 붕어는 이렇게 문다". PadCheck's sample text follows.
- Lure: the strike is taught while it sinks ("덜컥 무는 느낌이 오면 곧바로 왼쪽 버튼으로 챕니다"); at the take only "덜컥! 채세요", the cue itself. The old "톡 채 보세요" (twitch) is gone from that hint, so left is no longer taught as two things at once.
- Fly and lure casting hints are said at once (Teach) instead of queued, so the rest's offer can no longer push them out.
- "바늘이 빠졌다" the first time says why: the line went slack (2.5 s, FishingSim.SlackLimit).
- Left as they are, for a human to judge by hand: the float bite windows of the species table (산천어 takes 0.55 to 0.8 s after 0.05 to 0.3 s of looking, Species.cs:174; lake trout 0.9 to 1.5 s), the lure take window of 1.3 s (Chase.cs:93), the fly's 0.4 s breath before the strike (TheStrikeComesABreathAfterTheRise), and the slack limit of 2.5 s.
- Fly and lure now say what the float says where nothing will come (`Silent`, on the fly landing and the lure splash): warm water, too shallow (under 0.3 m), or a quiet hour (Species.Bites false; in the brook "날이 밝으면 나오겠지").

# A different day, 2026-12-21

## Why this one
Weather already changes the appetite (before and after rain, rain itself, the glare of noon) and the hatch the hour, so days differ in how much fish feed but not in where. Wind cannot be the driver here: its heading is fixed (Wind.Heading, used by water, rain, clouds and the boat) and its strength only moves near a rain front. A fly-pattern hatch needs a choice of flies, a new piece of tackle and its teaching. So: where the lake's fish feed together today, chosen by the weather first and by the day otherwise, seen from afar by the loons fishing there and near by more rises, and learnt from one hint the first time a fish is hooked there.

## Built
- `Feeding` (Scripts/Fishing/Feeding.cs, pure): water still wet from rain (Weather Wet over 0.5) sends them to the brook's mouth; a strong wind (over 1.15) to the downwind shore; the first day to that shore too, near the camp; otherwise a hash of the day, never the same place two days running. Grounds fade out between 25 and 50 m. Unit test `TheFishFeedSomewhereElseFromDayToDay`; 148 pass.
- `Grounds` (Scripts/Tackle/Grounds.cs): the four places, on the map: the brook's mouth 15 m out (614 m from the camp), the lip of the cove's shelf south of the camp (968, -12; 2 m deep, 97 m), the drowned firs' bay (306 m), off the island's camp side (363 m).
- Effects: fly and lure come up to 1.8 times sooner there (the float is untouched); Rings' rises are 1.8 times as many there (`Appetite.Rises` takes a `more`; Water.cs passes it); the loons settle on today's ground when it is 95 to 420 m off (Birds.cs, Loons), else as before; the first hooking there says "오늘은 물고기들이 …에 모여 먹는다".
- Edit mode `Tools/unity.sh TackleCheck.Days "DAYS END"`: the eight first days at 9 and 21 h went cove, bay, mouth, cove, mouth (rain), bay, island, mouth.
- Shared files touched: Appetite.cs (optional parameter), Wildlife/Water.cs (one argument), Wildlife/Birds.cs (loons settle there).

## Untested
Never played. Whether the loons read as "fish there" at 100 to 400 m, and whether the mouth (614 m) is too far on foot; rain often sends them there.
- When `Silent` speaks (warm, shallow, quiet water), the first-cast teaching of that rod (lure-sink, minnow, drift) waits for a cast into living water, so neither line hides the other.
- Fly aim, second version (the sound agent found the line no longer paused between false casts): Aim no longer drives the loop. On the forward stroke only, the level part of each running piece's velocity is turned (5 rad/s, never sped up) towards the point 13 m ahead of the eye, from the tip; the back cast is free. TackleCheck.Aim: 1.2 to 2.5 degrees in four casts; the line's speeds through the strokes are now those of the unaimed line.

# The dusk hatch and a fly to match, 2026-12-21

- `Hatches` (Scripts/Fishing/Hatches.cs, pure): at the hatch hours (Rises.Hatch) and not in rain, a day has dark midges or pale mayflies (a hash of the day, one kind all day). Three flies: 갈색 파리 (as before), 검은 깔따구 파리 (black, 0.7 size), 흰 하루살이 파리 (cream, 1.3 size); out of a hatch any does, in one only its match. Unit test `AHatchWantsAFlyLikeIt`; 150 pass.
- Angler: `Pattern`, `Tie(n)` colours the fly's feather material and scales it (once, on a change); the wheel goes through the box while the fly rod is in hand, the fly out of the water and the pouch shut ("…를 달았다"); saved as "fly". In a hatch the matching fly brings fish 1.8 times sooner; with another the fish come up, look and go down (Chase's picky + 0.8) and the first time it says so and to change with the wheel. The first fly landing in a hatch says once what a hatch is.
- World: rises over the lake are twice as many during a hatch (Water.cs); on a mayfly evening the Midges creature draws a third as many insects, three times larger at the least and climbing at half the pace (Insects.cs). Controls page: "파리 바꾸기 (플라이, 줄을 감은 뒤) / 휠" (Frame.cs). Pouch.Open made public for the wheel.
- Edit mode `Tools/unity.sh TackleCheck.Hatch "HATCH END"`: Logs/tackle-edit/04-hatch/evening-Midge.jpg and evening-Mayfly.jpg (the mayflies read larger and brighter; edit mode smears all the insects into streaks), and the three flies' colours in the log. A close picture of the fly came out empty in edit mode, so its look is unseen.
- Untested in play: the wheel on a pad (shoulder buttons through Controls.Wheel), whether the evening insects read as two kinds at 10 m, and whether refusals at 0.8 are too harsh for a first hatch.
- Hatch placement: during a hatch the Midges clouds are only placed over water at least 0.5 m deep, 0.9 m above it (16 tries instead of 8); otherwise as before. Edit mode (Logs/tackle-edit/06-hatch) shows the cloud over the lake 0.9 m up, seen from the shore; in edit mode the cloud renders as one white blot whether moving or held still, so its true look needs the built game.

# The boat's stone anchor, 2026-12-21

- `HullSim.Anchor` / `Rope` / `Bow` (Boat/Hull/HullSim.cs, the boat agent's file): a stone on the bed tied to the bow. The rope reaches sqrt(rope² - depth²) along the bed; drawn further it pulls the bow back (900 N/m, damped only when it goes away), and while held the wind across the hull swings the stern downwind (1.2 across² at the bow's lever). Without an anchor nothing changes, so rowing and drifting feel as before. Unit test `AnAnchorHoldsTheBowIntoTheWind` (bow within the rope's reach, heading within 15 degrees of the wind, still; loose it drifts on). 153 pass.
- `Anchoring` (Scripts/Tackle/Anchoring.cs), a Chore added by TackleBuilder: in the boat with the oars in and the eye not looking down (the oars' own offer is there), "E  닻 내리기" lets the stone down under the bow with rope for 1.5 times the depth plus 2 m, a splash and ring; "E  닻 올리기" takes it up; a stroke of the oars takes it up too ("닻을 올리고 노를 잡았다"). The first time: "닻을 내렸다. 배가 뱃머리를 바람 쪽으로 돌리고 이 자리에 머뭅니다". Rope: a LineRenderer from the stem head, sagging by its slack; the stone a small rock_3_look. Rods work from an anchored boat as from a drifting one (nothing in Angler asks).
- Not saved: a loaded game has the anchor up.
- Edit mode `Tools/unity.sh TackleCheck.Anchor "ANCHOR END"`: 25 m off the camp shore, 2.2 m deep, rope 5.3 m: after a minute the bow is 4.6 m from the stone, 16 degrees off the wind, still. Logs/tackle-edit/09-anchor: anchored.jpg (the rope from the bow into the water; under the water neither rope nor stone is drawn in edit mode) and anchored-without-water.jpg (rope and stone on the bed).
- Untested in play: the offer against the oars' "E 노 잡기" in the first five seconds after taking the oars in; how the swing looks; the drift with the wind along a shore, which works as before (Boat's wind).
- Anchor, second pass: saved as "anchor" (down, rope, the stone's place) and laid again on loading; the anchor stays down when stepping ashore and only an oar stroke takes it up; Anchoring finds the one boat itself instead of Rower.Under. Rower's Idle offer "E  노 잡기" is now only for a look down at the oars when an Anchoring is aboard (W still takes the oars), so one E offer at a time. The save round trip was not run.

# Jigging from the boat, 2026-12-21

- When: the lure rod, in a boat that moves under 0.4 m/s (anchored or still), water over 3 m deep, the lure within 1.5 m of the bed and hanging straight under the rod tip (`Lies.Under`). Then once: "루어가 배 밑 바닥에 닿았다. 오른쪽 버튼으로 늘어진 줄을 감고, 왼쪽 버튼으로 툭 들었다 떨어뜨리세요. 떨어질 때 툭 하고 물면 챕니다". The right button must be turned once: while it sinks the spool lets line go (Spooling).
- The lift: a left click lifts the lure at 1.8 m/s for 0.3 s (`FishingSim.Jerk`, only with no fish on); it flutters down at its own sinking speed (about 0.45 m/s).
- The fish: a lure jigged there is looked at twice as keenly and may be met with less line out (2.5 m); it comes from 1.5 m off, and `Chase` with `jig` stays down by the bed with it, touches it on the falls (Bumped, the tick, felt through Feel as other bumps are) and takes only as it falls. On the take only "툭! 채세요" is said. Strike and fight are the lure's as before; FishingSim's fight code is untouched.
- Who comes is the table's own: in the deep lake at dawn that may be the old char (늙은 곤들매기, deeper than 3 m, 4.3 to 8 h); trout otherwise. No char lives in the open lake besides it, so jigging is the way down to it.
- Unit test `AJiggedLureIsTakenOnTheFall`: 10 of 10 jigged chases took on a fall, 0 of 10 cast chases moved the same way near the bed. 158 pass.
- Edit mode `Tools/unity.sh TackleCheck.Jig "JIG END"`: anchored over 10.9 m at 6 h; the lure lifts 0.5 to 0.65 m a click and falls back; a 무지개송어 took on a fall after some 50 s of jigging and was hooked. No picture (under water nothing is drawn in edit mode).
- Untested in play: the feel of the click as a lift, whether 50 s is too long, the pad's rumble on the tick.

# Night fishing by the lantern, 2026-12-21

- `Lamplight.At` (Scripts/Tackle/Lamplight.cs): the lantern's place when it is lit, set down, within 1.5 m of a still water's level with water 2.5 m off, and it is night (20.5 to 4.8 h); else null. Read twice a second. For the fish agent: this is the lit lantern by the water to gather fish to. `Lamplight.Edge(p)` is `Lies.LampEdge` of the distance: 0 within 1.2 m, 1 from 2.5 to 6 m, 0 past 8 m.
- Effects: a new lie, `Lie.Lamp`, so fly and lure come sooner at the edge of the light; the float's wait goes up to 2.2 times faster there (how soon only: Send and every bite window are as they were); rises over the lake are up to 3 times as many there (Water.cs). The first fish hooked there says once "등불 빛의 가장자리에서 물었다. 빛에 모인 작은 것을 큰 물고기가 노립니다". Insects in the light were already there (Moths go to w.lamps).
- Catfish: its bite on the float was already the slow slide (Nature.Digger: keeps 3 to 4.5 s, takes 0.025); the first one says once "찌가 천천히 미끄러져 간다. 메기는 이렇게 문다. 서두르지 말고 챕니다".
- The float's tip already carries luminous paint (Angler, 0.4 exposure-free); seen in Logs/tackle-edit/03-night/float-by-lantern.jpg: lantern by the water at 22:30, the float flicked 2.6 m out into the edge of its light, its tip a bright point. Unit test `TheEdgeOfALanternsLightIsALie`; 159 pass.
- Edit mode `Tools/unity.sh TackleCheck.Night "NIGHT END"`. Untested in play: whether the light pool reaches the water from where a player sets the lantern down, catfish actually coming to the lamp's edge (the table decides who comes).
- Lantern on the water: TackleBuilder adds one point light "Lantern on the water" (14 cd, 2000 K, range 9, no shadows), placed by `LampOnWater` 2.2 m out from the lantern towards the water and 0.45 m over it, on only while Lamplight.At holds. Logs/tackle-edit/05-night: the shallows lit warm under the surface and a faint warm smear on it. The one extra light is the whole cost.

# The brook after rain, 2026-12-21

- `Spate` (Scripts/Fishing/Spate.cs, pure): from the rain spells of the last three days (Weather.Of): a long, heavy rain fills it to 1 by its end, a shower hardly stirs it, and it clears over 36 h. Unit test `TheBrookRisesBrownAfterRainAndClearsInADayAndAHalf`; 161 pass. The first days of a journey at noon and midnight: 0, 0, 0, 0.51, 0.10, 0.18, 0.04, 0.
- Stream (the stream agent's file): `Stream.Muddy = Spate.At`, sent to the shaders as `_Brook.w`; `Flow` now keeps up with it (0.6 Muddy against 0.7 Puddles, whichever is more), so the brook runs faster and the fall roars louder (both already read Flow) for as long as it is coloured.
- StreamWater.hlsl (not the hot spring's WARM branch): silt absorbs strongly and the water turns a milky tea colour with `_Brook.w`; the bed shows only at the very edge. Logs/tackle-edit/01-spate/clear.jpg and after-rain.jpg (0.8).
- Fish: the slack along the banks and behind stones becomes a seam lie in proportion to Muddy (Reading); bait on the float in the brook and the plunge pool comes up to 2.5 times as soon (`Washed`; how soon only, the bites are as they were); in coloured water the pale fly (the large one) is taken up to twice as readily, the small black one less. Once, on a cast into the coloured brook: "비로 개울이 불고 흐려졌다. 물고기는 물살이 느린 가장자리와 바위 뒤로 모이고, 미끼와 큰 파리를 잘 문다".
- Not done: the water does not rise; the brook's level and banks are built once and are the stream agent's. Untested in play.
- Toned (second pass): silt goes with the square of Spate, so 0.5 is strong tea showing the bed at the edges and only 1.0 is near opaque; a spate adds foam streaks to quick water (white += 0.4 Muddy where it runs). Logs/tackle-edit/02-spate (clear, 0.5, 1.0). That pool is slow, so its streaks show little; the runs above it would show them.

# Wind by the day: not done; the foam lane on the prevailing wind, 2026-12-21

## Why the heading stays fixed
Wind.Heading is read at runtime by Wind (the shader's _Wind), Rain (twice), Heights, Stream, Boat, Wildlife.Breeze, Waterside sound and Spring, and baked at build time by WorldBuilder (the lake's swell orientation and the sky's cloud wind), DayBuilder, GroundBuilder, WallBuilder, TarnRock, and the trees leaning with it (BoatBuilder, PlacesBuilder, TarnBuilder). The runtime readers would follow a changing heading, but two things would not: (1) Wind.hlsl and Wind.Gust move the gust field as `_Wind.xy * (speed * time + lead)`, a scalar distance along one direction; turning the direction swings that whole travelled distance (kilometres after an hour) round, so every tree and grass blade would sweep through gusts while it turns. It needs a 2D offset in the shared Wind.hlsl and its readers. (2) The lake's swell and the clouds are oriented in the scene; their orientation would have to be driven at runtime and the HDRP water swell re-simulates when it changes. With the bent trees and the walls built to the prevailing wind, the honest version is a few degrees of veer around Heading, which changes no shore. So: medium risk, small gain; left for whoever owns Wind.

## Built instead
- A foam lane along the camp's shore, the shore the prevailing wind blows onto (LiesBuilder.Foam): shore points 3 m apart up to 120 m either way where the shore faces into the wind, the lane 2 m out; a strip of mesh 1.4 m wide, its own material (HDRP Lit, transparent, clipped where there is no scum, matte so the strip's clear part does not show), a texture of clots and flecks (Assets/World/foam_lane.asset, foam_lane.mat, foam_lane_mesh.asset, all regenerated by Add). 43 points, 137 m.
- `FoamLane` (Scripts/Tackle/FoamLane.cs): thickens and thins with the wind over some 20 s (alpha in its own material), creeps along slowly; `FoamLane.At(p)` = how much a place is in it, times the wind (none in a calm). New lie `Lie.Foam`: "바람이 몰아붙인 거품 줄에서 물었다. 바람 받는 물가에 먹이가 모입니다". The feeding ground already goes to this shore when the wind is strong (Feeding.Downwind).
- Logs/tackle-edit/03-foam: along-the-shore.jpg, from-above.jpg. Unit test extended; 161 pass.

# The arms while fishing, 2026-12-21

Strips (8 frames each, left to right, top to bottom) from `Tools/unity.sh TackleCheck.Arms "ARMS END"`: Logs/tackle-edit/05-arms/float-cast.jpg, float-reel.jpg (close on the reel), fish-on.jpg (a 1.6 kg trout on the float rod, reeled when the pull allows), fly-false-casts.jpg, lure-cast.jpg.

- Fixed: the fly's line hand never moved in a cast. Now each stroke hauls: the hand pulls down towards the hip in 0.16 s and drifts back up to the rod over 0.64 s (`Haul`, only where the hand is drawn: LineHand, which Hands reads; the line's own speed and the strip's pull are unchanged). In the strip the hand drops out of sight at each stroke and comes back.
- Seen and left, because the fix would move the rod tip and so the line, its timing and forces: (1) in the fly's back cast the rod hand comes up to the face, the grip filling the corner (elbow high): the rod turns about a point low in the hand; keeping the hand at the shoulder would move the tip path. (2) With a fish on, the float rod is held at 38 degrees and its bend (up to 0.8 m at the tip) points along the line towards the eye, so it reads as straight; anglers hold it higher, which shows the arc, but that changes the line's angle to the water and with it the fight that the user set.
- The reel hand holds the handle and goes round with it; the float and lure casts load back and throw through without a visible stop of the wrist, but at this distance from the eye that reads as natural.
- Rod bend, drawn only (second pass): BuildRod bows the blank between the hand and the tip, out to the side of the pull (the bend direction turned 70 degrees about the rod), up to 0.3 m at full bend, fullest a little below the middle; the tip it returns and the butt are as before, so the line and the fight are untouched. All three rods share it. Logs/tackle-edit/07-arms/fish-on.jpg: the arc now reads. The fly back-cast elbow is left: the drawn hand holds the grip, so lowering the arm means moving the grip and with it the rod and its tip.

# Pressure: fished-out spots, 2026-12-21

## Three that a player would feel after a few evenings
1. (Built) A spot fished all evening keeps biting as on the first cast, so there is no reason to move once a good lie is found. Now every fish landed makes its place warier.
2. The evening's catch out of sight: kept fish go into a bag and the notebook. A stringer in the shallows by the camp, the kept fish hanging on it in the water, would make an evening's work something to look at, and a reason to keep or let go. Needs the camp agent (Camper.GiveFish) and fish bodies in water.
3. Tomorrow is unreadable: the feeding ground (Feeding) and the hatch (Hatches) are chosen by the day without warning. The evening sky, the swallows low or high, a ring round the moon, could foretell tomorrow's wind and rain and so where the fish will be. Needs the day and wildlife agents.

## Built
- `Pressure` (Scripts/Fishing/Pressure.cs, pure): each fish landed adds a load at the place it was hooked, full within 10 m and gone at 25 m, fading to a third in 14 h; a place's readiness is 1 / (1 + 0.35 load), at least a quarter. Four fish in an evening leave 0.43 there, 0.64 next morning, 0.96 two days on, and nothing 60 m away. Unit test `ASpotFishedHardGrowsWaryAndRecovers`; 163 pass. Saved as "pressure" (the last 48 catches).
- It multiplies `Hunger` (every rod: how soon, never how a fish bites; the fights are untouched) and the lake's rises (Water.cs), so a fished-out bay also goes quiet to the eye. Once, casting into a place under 0.55: "여기서 여러 마리를 낚았다. 남은 물고기들이 조심한다. 자리를 옮기거나 내일 다시 와 보세요".
- Untested in play: whether the camp front, where a new player fishes most, goes too quiet on the first evening (four fish halve it).
- Softened (second pass): the floor is a half, a released fish counts half (half on landing, the other half when it is kept: Angler adds it on the keeping click), and the first in-game day has none. Four kept fish in an evening now leave 0.50.

# The stringer, 2026-12-21

- `Stringer` (Scripts/Tackle/Stringer.cs) on a stake LiesBuilder knocks in knee deep (0.3 to 0.45 m) 3.5 m north along the camp's shore: it shows the camper's bag, up to 8 fish, hanging by the gills round the stake with heads at the surface and stirring a little, restrung whenever the bag's count changes. Cooking takes from the bag as before (Camper.TakeFish, next first), so the stringer empties as the evening's fish are cooked. Camper.cs (camp agent) gained one read-only line: `Camper.Bag`. Updated only within 50 m of the eye.
- Edit mode `Tools/unity.sh TackleCheck.Stringer "TACKLE SEEN"`: Logs/tackle-edit/02-stringer/three-kept.jpg (two trout and a crucian at dusk).
- Untested in play. A save loads the bag, and the stringer follows on its first Update.

# For PLAN: reading tomorrow (not built)
What: the evening tells the next day. Signs an angler reads, each tied to what the game already decides by the day: a ring round the moon or high thin cloud at dusk before a rain spell (Weather.Of(day + 1).Comes); swallows feeding low over the water before rain and high in fair weather; a still, cold evening with mist before a midge morning (Hatches.Now for the next dawn); the wind falling at sunset before a calm day.
Why: Feeding.Today and Hatches.Now already make days differ, but a player only learns the day by fishing it. Reading it the evening before makes the camp evening part of the fishing and gives a reason to plan where to go at dawn.
Who: the day agent (sky, moon halo, mist), the wildlife agent (swallows' height), the fishing side only exposes `Feeding.Today(day + 1, …)` and `Hatches.Now(next dawn)`; no hints beyond one line the first time a sign is seen.
- Stringer, second pass: the stake is a cut green branch (LiesBuilder.Branch: bent a little, tapering, a short fork a hand below the top, sharpened into the bed; bark.mat; Assets/World/lies_stake.asset), and a thin cord (rope.mat, 4 mm) runs from just above the water at the stake along the surface to each gill. Logs/tackle-edit/03-stringer/three-kept.jpg.

# Reading tomorrow, built 2026-12-21

- `Tomorrow` (Scripts/Fishing/Tomorrow.cs): `Rain(clock)` (Weather.Of of the next day), `Hatch(clock)` (Hatches at the next dawn), `Ground(clock)` (Feeding at 9 the next morning), `Mist(clock)`. For other agents: this is what tomorrow already is.
- Signs, each true only when tomorrow is so (unit test `TheEveningTellsTomorrow` over 39 evenings: 20 before rain, 14 misty before 14 midge dawns, none wrong):
  - Before a day of rain, thin high cloud spreads over the sunset and lasts the night (Weather.At, the day agent's file: `High` up to 0.55 from 17 to 19.5 h, fading in between 34 and 28 h before the rain and handing over to the rain's own cloud 5 h before; never the first evening and night, so WeatherTests' clear first evening and no-jump tests still hold). Day draws High as its veil, so the sunset is milky and the clouds dull: Logs/tackle-edit/02-omens/before-rain.jpg against before-a-dry-day.jpg.
  - Before a midge dawn, mist settles on the water from 19.8 h and is gone before midnight (Day.Mist, the day agent's file, one line): 01-omens/mist-before-midges.jpg.
  - Once each, the first evening it is there: "저녁 하늘에 엷은 구름이 번진다. 내일은 비가 오겠다" / "고요한 저녁 물 위에 안개가 앉는다. 내일 새벽엔 깔따구가 많이 나겠다" (Rings, Water.cs).
- Not built: swallows low before rain (there are no swallows; a new creature for the wildlife agent: low over the water when `Tomorrow.Rain` or rain is near, high otherwise) and a moon halo (the day agent's sky). 164 tests pass.
- Moon halo: `MoonHalo` (Scripts/Tackle/MoonHalo.cs, its own file) with a LensFlareComponentSRP on Day.moon, added by TackleBuilder (TackleBuilder.Halo; data Assets/World/tackle_moon_halo.asset: one soft ring, about the size of the old 22-degree halo). Shown only on a night before rain with the high cloud up (Tomorrow.Rain, Weather.High over 0.25), eased in over a minute, off otherwise. Logs/tackle-edit/02-halo: before-rain.jpg (faint ring, its lower arc clearest), clear-night.jpg (none). Faint on purpose; whether it reads in the built game is untested.
- Lantern at the camp shore (second pass): Lamplight.At accepts a lantern with any water (over 5 cm) within 1.5 m, the way the shore falls; `Lamplight.Water` is the lit water out that way where it first gets 0.6 m deep (at most 8 m; `Lies.LampWater`), and `Lamplight.Edge` is the ring round the lantern or within 3.5 to 6 m of that water (`Lies.LampLit`). Wildlife.LampOnWater (the fish agent's gathering) now returns `Lamplight.Water`. At the camp's waterline straight out from the camp it is accepted, the lit water 0.65 m deep some 6 m out. Unit test `ALanternAtTheCampsEdgeLightsWaterDeepEnough`; 165 pass.

# Mending the fly line, 2026-12-22

- `FlyLine.Mend(way, metres)`: the part of the line lying on the water is rolled over towards `way`, 1.5 m at the middle, nothing at the fly or at the rod; those points take the water's speed so nothing is flung. Unit test `AMendUpstreamTakesTheDragOff`: across 0.9 m/s of current the fly's drag, second by second after a mend at 4 s, is 0.11, 0.12, 0.15, 0.21 against 0.17, 0.23, 0.27, 0.30 without, so it stays under the 0.22 at which a rising fish turns away about three seconds longer. 168 tests pass.
- Control: the wheel (on a pad the shoulder buttons, through Controls.Wheel and PadMap's "휠"), with the fly on running water, mends upstream (against the mean current along the line), at most once in 0.6 s, with a small flick of the rod and the strip sound. Out of the water the wheel still changes the fly. On still water it does nothing. Hint once, when the line first drags in the brook: "줄이 물살에 휘어 파리를 끈다. 휠을 굴려 줄을 물살 위쪽으로 고쳐 놓으세요". Controls page: "줄 고쳐 놓기 (플라이, 흐르는 물 위에서) / 휠" (Frame.cs).
- Edit mode `Tools/unity.sh TackleCheck.Mend "TACKLE SEEN"`: Logs/tackle-edit/03-mend/drift-and-mend.jpg, the line across the plunge pool from the eye; the view from above did not hold (the camera is put back each step), so the belly is hard to read there. The unit test is the evidence. Untested in play.

# Soft takes on fly and lure, 2026-12-22

- `SoftTakes.Chance(shy, hugs, clock, waters, speed)` (Scripts/Fishing/SoftTakes.cs): 0.1, plus 0.3 in cold water (before 8.5 h, after 21 h, the tarn and the plunge pool), 0.25 times the kind's shyness, 0.2 for a fish of the ground, up to 0.2 for a slow fly or lure (under 0.15 m/s full, none over 0.6), at most 0.8. A bold fish at noon on a quick lure: 0.15; a wary one at dawn on a dead drift: 0.8; the tarn: 0.63. Unit test `SoftTakesComeFromWaryFishInColdWaterOnASlowBait`; 171 pass.
- Decided when the fish comes (Begin), from the fly's drag or the lure's speed. A soft take (TookSoftly): no rise ring or spray, only a tiny ring for a fly; the rod tip twitches along the line (a fifth to a third of a hard take's kick); TackleSound.Bump, which FishingSounds plays as a soft knock and Feel as Kick.Bump, a light rumble; the fish then takes the fly under or the lure goes heavy as Chase's Taken already does. The strike window and its timing are the same as any take's (fly 1.7 s with the breath before, lure 1.3 s); unstruck, it lets go as before. The first one says "약한 입질! 채세요".
- The float is not touched. No editor picture: a soft take is a twitch and a knock; untested in play whether it is readable without the hint.

# Lure retrieve styles, 2026-12-22

What was there: the reel (right) brings the lure in and makes a spoon climb; a left press while it comes jerks the rod; a fish following warmed to a stop after a run (+0.6) and to a jerk (+0.4) whatever its kind, and slowly to anything else.
- `Retrieve` (Scripts/Fishing/Retrieve.cs): the style of the last 3 s from the reel's share, how often it started again and the jerks, and the lure's height over the bed: 꾸준히 감기 (steady), 멈췄다 감기 (stop and go), 톡톡 채며 감기 (twitch, two jerks or more), 바닥 가까이 천천히 감기 (slow roll, within 0.6 m of the bed, which a spoon only keeps with stops). Liked style by kind and water: 쏘가리 and 메기 slow roll; 무지개송어 stop and go, slow roll in cold water; 산천어 and 열목어 twitch; the chars twitch, slow roll in cold water; 자치 and the rest steady. Cold is before 8.5 h, after 21 h, the tarn and the plunge pool.
- `Chase.Liking` (the fish agent's Chase, three lines): every warming of a fish following a lure is times 1.8 for its style, 0.7 for another, 1 when the lure is not worked. Unit tests `EachFishHasItsRetrieve` and `ALikedRetrieveIsTakenSooner` (12 of 12 taken in 7.3 s against 14.0 s); 174 pass. Jigging is apart and unchanged.
- Controls are the existing ones (right and left on keyboard and pad). Hints: from the second lure cast on, once: "감는 방법: 오른쪽 버튼을 꾹 누르면 꾸준히, 끊어 누르면 멈췄다 감기, 감으며 왼쪽 버튼을 톡톡, 바닥까지 가라앉혀 바닥을 끌듯이"; on the first fish hooked on a worked lure, once: "…에 물었다. 물고기마다, 물이 찬지 따뜻한지에 따라 좋아하는 감기가 다르다. 수첩에 적어 둔다".
- Notebook: each fish hooked on a worked lure is kept as kind and style (save part "retrieves"); the kind's page says "루어는 멈췄다 감기에 물었다 (3번)." for its most frequent style (`Retrieve.Note`, called from Notebook.Notes).
- No picture: the styles are timing; untested in play whether the stop-and-go and slow roll are told apart as players do them.

# The lure itself matters, and the spoon tells the bottom, 2026-12-22

Why: of the three methods, the lure had the one choice without a consequence: the spoon and the wooden minnow differ in how they move, but every fish came to either alike; and the count-down the lure hint asks for ("속으로 세어 보고") had nothing to end it, so the depth was never read.
- `Retrieve.LureLiking`: the upper-water hunters (무지개송어, 산천어, 열목어, 자치) want the minnow in low light (before 8.5 h, after 17.5 h, or cloud over 0.6) and the spoon in bright light; the fish of the bed and the deep always the spoon. 1.3 for the right lure, 0.85 for the other, on top of the retrieve style's liking. Notebook line now names the lure: "나무 루어로 멈췄다 감기에 물었다 (2번)." (old saves read as the spoon). Unit test `TheMinnowForLowLightTheSpoonForBright`; 176 pass.
- The spoon reaching the bed after a cast: the tip springs back, TackleSound.Bump (a soft knock, a light rumble on the pad), and once: "툭, 루어가 바닥에 닿았다. 그때까지 센 수가 이곳의 깊이다". Once a cast; not for the floating minnow.
- Nothing in float fishing or the fights changed. Untested in play.

## Tackle models (Tools/make_tackle.py)
- `Blender -b --factory-startup -P Tools/make_tackle.py -- Assets/Art/Tackle` writes tackle.fbx: spoon (cupped blade, red stripe, nickel back, split rings, treble), minnow (two jointed pieces, lip, painted eyes, gill mark, two trebles), dry fly (hook with barb, tail, ribbed body, cupped split wings, hackle), float (pear body on a keel, black waist, banded antenna, luminous tip, eye), fly reel (ported spool, cage pillars, handle, foot). Each piece sits about the point the code holds it by, in Unity axes, so lure, fly, bobber and flyReel transforms and the line ends are unchanged.
- TackleBuilder.Add sets Angler.tackle; Angler.Piece puts a piece under the old transform and maps its slot names to runtime paints (flyFeather stays the "feather" slot, so Tie still recolours the fly; "line" is flyLine; float "bright"/"tip" keep the emissive paints). Without `tackle` (unit tests, or a scene not rebuilt since) the old primitives are made, so the committed scene shows the new models only after WorldBuilder.Build.
- The camp rest lures and the fly rod's reel there use the same pieces with Skin assets.
- TackleCheck.Close / CloseBefore: eight tiles a hand from each piece (CloseBefore forces the primitives). The spinning reel was already a Blender model (make_hands.py) and is unchanged.

## Rods, reel paint and the float rig's hook (make_tackle.py, second round)
- New pieces in tackle.fbx: guide (double-foot ring with insert, made for a 10 mm ring), snake (fly), tiptop, wrap (unit cylinder), flygrip (cap, walnut up-locking seat, knurled rings, full-wells cork, winding check, in the rod's frame: z from the butt), baithook (size 8, as Tube.Hook: eye at origin, shank -z, point up), worm. Solid now writes UVs (cork texture).
- Angler.BuildRod: the blank's centre line is the local function At(t); the arithmetic is unchanged. Guides and their wraps are placed on it each time the blank is drawn (Guides(...) lists share and size; spin set for Lure and Float, fly set for Fly). No shadows on guides or wraps.
- Fly rod: Dress hides the spinning handle (its cork renderers) and shows flygrip; spinning reel renderers as before.
- Float rig: rigHook hangs by its eye at Sim.HookPosition, its shank away from the float, seen side on; the bait now sits on its bend (about 1 cm from HookPosition). Baiting's hook in hand is the same model scaled to Size. Without Angler.tackle everything is as before.
- BodyBuilder.Handle: reel body dark anodised (metal 1, smooth 0.62), new rod_spool gold anodised for the spool's metal, line darker and glossier. The rod_*.mat and rod.prefab change on the next build and are left uncommitted.
- TackleBuilder: the worm prefab is the model; the camp fly rod gets flygrip. The camp rods have no guides yet.
- TackleCheck.Kit: 8 tiles (reel both sides, spinning grip, butt guide, fly butt, fly stripping guide, snake guide, worm on hook).

- Camp rack rods: guides and wraps from Angler.SpinRings / FlyRings (shared lists), on the straight blank; TackleCheck.Rack photographs them.

## Notebook as a record
- Notes order: size (and the best one's sky and hour), the lure and retrieve learnt, where and when (hour most often per part of day), the old one still there, how they went back (only tired ones get a word), taste or remark. Lines above the foot of a print end before it; weight and length and the last two words are held together with no-break spaces; the taste/remark line is dropped before notes run into the next drawing. NotebookCheck.Pages fills a fuller season (tired releases, retrieves, both old ones seen, a taimen) and prints all three spreads.
- Catch.by: "fly:N", "bait:N" (Food), "lure" or "float", set on landing before the bait is taken off; null in old saves. Notebook.Learnt picks the method that took most (lure from Retrieve.Learnt, fly and bait from the catches) for the second line. The big one's line drops its place when the where line named it. NotebookCheck.Learnt throws if these lines go wrong (Notebook is outside the test assemblies).

## Boat audit
- TackleCheck.BoatKit: 8 tiles from the anchored boat (seated, hull, rowlock, bow rope, rod, lure by the side, fish over the gunwale, stone with the water off). The lure under the side does not draw in edit mode.
- Anchor: anchorstone in make_tackle.py (a 31 cm river stone in a crossed rope sling with a knot and an eye); TackleBuilder saves it as tackle_anchor_stone.prefab and always sets Anchoring.stone. The old rock was rock_3 at 0.3 scale, 64 cm. The drawn rope now ends at the eye (Anchoring.Tie 0.21 m above the bed); HullSim.Anchor is unchanged.

## Casting audit
- TackleCheck.Casting: strips from the eye (lure cast, fly false casts, fly laid out, float landing). Side cameras showed nothing at 6-9 m (the lines are thinner than a pixel there) and were dropped.
- ShowFly smooths a copy of the chain (4 passes of 1-2-1) before the Catmull curve: the loop turned over in one 25 cm joint and was drawn as a sharp Z, now a U. FlyLine itself is untouched (Room made public for the buffer).

## Hints audit
- Hint.Explain: first-time explanations (the Once queue, Teach, lift/slide/anchor) have their own line at 0.84 for 2.5 s + 1 s per 14 characters (6 to 9 s); news and offers that come meanwhile show above at 0.77 instead of wiping it. The Once queue waits until no explanation is being read.
- HintCheck.Lines measures every literal hint with PadMap PlayStation names at 1920x1080, 2560x1080, 1680x1050, 1024x768 (all one line after shortening the longest) and draws the two longest over the lake.
- Shortened: jig, retrieve ways, lure sink, retrieve learnt, snag. Plain-imperative endings in Holding made polite.

## Rod under load
- BuildRod: the shape between butt and tip is t^shape, shape from load (|bend|/1.1): spinning 3 to 2.1, fly 2.2 to 1.75 (lower exponents drew a straight, drooping rod). curve(1) is 1, so the tip, the line and the guides end where they did. Near the breaking load (75 to 100 %) the blank shivers 14 mm at mid-length, tip fixed.
- TackleCheck.Bend: side views from below against the sky at 1.5, 6 and 19 N for both rods; the line slack and tight from the eye.

## Night float
- Angler.Glow (each Show): the luminous tip 3.5x emissive by night, 0.4 by day; the fluorescent orange 0.08 by night, 0.45 by day (same day curve as the fly line). Bite timing untouched.
- TackleCheck.NightKit: float at 8, 15, 25 m lantern lit, 15 m unlit, at midnight (moon) and 03:30 (moon set).

## Place names
- Angler.Where uses the map's names: 폭포 밑 (was 폭포 아래), 잠긴 나무 (was 잠긴 나무 만); within 6 m of an old fish's lie it is that spot's own name (OldTrout.Near), so the where line and the big-one line share it. Saved catches with the two old names are renamed on load.

## Night ledger (two commits)
- FishingSim(ledger: true): 25 g lead to the Floor, Hang 0.05, slack taken up once down; everything else is the float's code. FishingTests.TheFloatPathIsUnchanged fingerprints the float path (taken before the change).
- Angler: Ledger (saved "ledger"), wheel at the hand on the float rod (ChooseRig), Ledgering 1.6 by night / 0.8 by day on the wait only, knocks while Nibbling and a pull while Taking added to the bend, Catch.by "ledger[:food]", notebook "지렁이로 바닥낚시".
- make_tackle.py: sinker, rest (forked hazel, origin in the crotch, scaled down to the ground), bead (tipGlow). Rest() puts the rest under the rod 0.95 m from the butt while it waits and drops it when a fish takes. TackleCheck.Ledger photographs it. No bell sound (no clip made).
- Laying the ledger rod down (F, pad West): Lay() puts the butt on the bank 0.35 m back and to the right, the rest 0.55 m out with its fork 0.45 m up, the rod across the view toward the lead; PoseRod blends the rod to that world pose (layBlend), Hands draws no arms while Laid. The strike, reeling, F beside it or walking back to it after going 1.6 m away takes it up. The bead is scaled with distance from the eye (1 to 4x). In edit checks pose again (Step) after turning the eye: the rod is its child.

## Fly tying (commit 1)
- Food.Feather, Food.Hair (appended; Baiting.Is now Caddis..Scrap). Forage.Dressing places one feather on open low shore and one tuft of deer hair under firs per cell, with numbers of its own. TackleBuilder.Feather/Hair shapes.
- Hatches: Dressing (shade 0..1, size), Patterns = the three box flies, Matches(Dressing) by value; Matches(int) goes through Patterns and equals the old rule (TackleTests.TheThreeFliesMatchAsBefore).
- Tying (Chore, own file): Pouch E on feather/hair by the fire with both in the pouch; wheel shade, left button size, E ends after 2.6 s, Tab gives back. Angler.Tied (saved "tied flies", loaded before "fly"), Pattern 3+ are tied flies, Dressed/FlyName, Shade(): the box colours exactly at 0, 0.35, 1.
- Fly tying (commit 2): make_tackle.py fly_small (midge: slim, sparse hackle, no wings) and fly_large (mayfly: long tails, tall wings), own rng, the box fly unchanged. Angler.flyLooks picks by size for tied flies (LookOf), the box three always the old fly; FlyCopy(d, parent) for the vice and the cloth. Pouch lists the tied flies after the things (E ties one on; they stay). Catch.by "tied:shade:size" (invariant culture), notebook "손수 맨 흰 큰 파리를 흘려서 물었다".

## Nymph (commit 1)
- TackleTests.TheDryFlyPathIsUnchanged fingerprints FlyLine (taken before). FlyLine.Sinks (0 dry) lowers the floating level of the pieces below Indicator; FlyLine.Mouth pins the fly to a fish's mouth (nymph only). Angler.Nymph (saved "nymph") is wheel slot 3 between the box dry flies and the tied ones; Pattern and tied indices unchanged. Nymphing 1.7 by day in the stream, 1.1 other hours there, 0.8 elsewhere; no hatch match or refusal for a nymph; takes show through Mouth = chase.At on the indicator. Catch.by "nymph", notebook "님프를 깊이 흘려서 물었다".
- Nymph (commit 2): make_tackle.py nymph (gold bead, tapered dubbed body, rib, wing case, legs, tails) as the fourth child of the fly (LookNymph shows it), indicator (orange yarn tuft on a rubber ring), kept in the eye at distance/1.2 up to 8x. Tie() clears Nymph. TackleCheck.Nymph: the deepest slow run, cast down along it, a trout brought from below when none can come (the run is narrow), indicator strip and a close look.
- Nymph approach: Approach.Nymph (Fishing) looks along the drift line within 0.8 m of the nymph, 0.3 m to either side, water at least 0.2 m deep, at the nymph's depth; Angler.Come uses it for a nymph only, the dry fly and lure loop untouched. TackleTests.ANymphInANarrowRunIsComeTo (a 2.6 x 3.4 m pocket, 0.8 m deep). In the brook run of TackleCheck.Nymph Come now finds a place; the indicator holds still about 0.2 s, then sinks 33 cm in 0.6 s.

## 2026-12-22 (method)
- Hints filled: soft take explained the first time and why a late strike failed; nymph refused for drag points to the wheel mend; a fish that followed a lure and turned says to change the retrieve; each retrieve is named once the first time it is kept up 1.5 s; lie and ground lessons wait for the second fish.
- Ledger: footsteps more than 3 m from the laid rod's butt no longer spook the fish. ChooseRig: either wheel direction swaps float and lead, then rests 0.5 s.
- Nymph indicator scales with distance without the old cap (13x at 12 m) and its dips are scaled as the float's.
- Landing net on branch net-1222 (ab1dd5d, from origin/integrate, user not yet decided): FishingSim.NetOnly/Net/NetReach, Tackle/Netting.cs, make_tackle.py 'net', FishingTests.TheNetChangesOnlyTheLanding, TackleCheck.Net. Open: left hand on the net grip (hands agent has NetHeld/NetGrip), lifting the fish in the net, three sounds (net in, net out dripping, pole on stone).

## Rods, 2026-12-25 (method), and what waits for next week
- Tapers (RodBeam.Taper): float 2.0 Hz at 3.7 m, action 1.6, tip 0.01, through 0.6; spinning 3.3 Hz, action 1.6, tip 0.006; fly 3.0 Hz, action 1.4, tip 0.004. The bend runs down the whole blank from the eye (Logs/method-1225/rods-taper.jpg). Throw tables (FishingSim.Pace, Angler.FloatLets) retuned for them: casts within 2 % of before, ring and splash within 0.3 m (TackleCheck.RodCastCurve).
- Pose after the strike and in the fight (Angler.PoseRod, acrossTo, leanSide, closing): the float and spinning rods turned to their side till the butt is about 55 degrees off the way to the fish (float at most 44), away from a fish off to one side; the hand low and to the other side. A fish within 6 m: the rod lowered 50 degrees and turned 40 to the side. Measured by TackleCheck.RodStrikeView (tip, bend and line in the picture, pull), RodBendFloat/Lure/Fly/FlyNear (strips, eye and side).
- Waiting: the float rod's tip sits at the left edge of the view (x 0.05 to 0.1) and leaves it for the 0.8 s while the lean changes sides (fish to the left); a fish at one's feet closes butt and line to 45 to 60 degrees, as it swims (RodBendFlyNear); the spinning rod's upper half turns 30 to 35 degrees at 1 kg, not the 60 of photographs, held as low as the view needs.
- Waiting: the bail and the landing net looked over by day and at 21:00; the fly line's edge (first try, soft alpha over the outer quarter: Logs/method-1225/flyline-edge-0900-x4.jpg), a second try if steps still show.
- Large strips of the new tapers, 640 px a cell, 0.4 to 1.1 s: Logs/method-1225/taper-large-{float,lure}-{eye,side}.jpg (logs are not in git: rerun TackleCheck.RodBendFloat/RodBendLure).
- hands (2026-12-25): the wrist stops at 37 degrees, then the elbow follows the hand; the nearer rod and forearm lie in one line, the more it bends to the little finger (16 degrees between them: 34, over 25: about 20). The grip turns 15 degrees about the rod since 5a19a98a. hands looks at the fight's wrist once a0597b5d is in integrate.
- Waiting (fish-art): the float rig's hook in the mouth of a fish under 100 g (smelt) is drawn as large as its eye; half size there (make_tackle.py line 369, Tube.Hook, size 8).

## Fight poses that keep the bow seen from the eye (method, 2026-12-28), for hands
- The grip (Angler.PoseRod `at`, eye-local metres) must stay where it is; bend the elbow (shoulder, pole) to reach it, do not move the grip:
  float rod (FloatUp 15, FloatAcross 0.2, FloatOut 0.06, FloatLow 0.12, FloatFwd 0.1): after the strike's (0.09..0.16, -0.2, 0.34) plus (0.06, 0.12, 0.1) times `up`;
  spinning rod (FightUp 15, FightAcross 0.6, FightOut 0.04, FightLow 0.12, FightFwd 0.2): plus (0.04, 0.12, 0.2) times `up`.
  Moved back toward the body the grip leaves the frame (it was at y -0.39 of the picture), moved forward the right arm stands straight (it does now: hands' to mend).
- A fish off to a side gets the whole 55 degrees across (acrossTo), ahead only FloatAcross / FightAcross of it.
- Strips: Logs/method-1225/fold-float-*, right2-*-eye, heavy-*-eye (TackleCheck.RodBendFloat/Lure, ...Right, ...3).
- Not done: the 0.8 s while the lean changes sides (leanSide MoveTowards dt / 0.8).

## Fight poses settled (method, 2026-12-28)
- Float and spinning rods: strike across (acrossTo), fight pose of its own per rod (FloatUp/FightUp etc.), the float rod upright on the far side of the fish with the arch opening to it (sideRight, sideOn), also with the fish ahead after 1.2 s (lastSide, dead zone 8 degrees), the change of side begun by the fish's way across (crossing, 1.2 s ahead), RunLower 12 while it runs, a fish within 6 m: the rod lowered and turned (closing).
- Pull against 0d14ab70 (RodStrikeView, seeded, one run is enough): within 6 % at 25c3b614 for float and lure, 0.3 to 3 kg, left, ahead, right. With the side pose 12 degrees lower (74e4c67c) the float's left side went to -7.3 %; put back to 8.
- Probes: TackleCheck.RodStrikeView (tip, bend, line in view, pull, bow), RodBowSweep (pose sweep), RodBendFloat/Lure/Fly, ...Right, ...3, ...Run12/20, ...FloatOver, ...FloatSwap/SwapBack (FishingSim.Shift carries the fish, probes only), RodBendFlyNear.
- Open: the right wrist at 38 to 44 degrees (hands, Hands.cs limit); the left hand off the crank with the spinning rod turned for a fish on the right (hands); after the change right to left the arch is small for 2 s and the line a little slack (swap4-rl-eye); a fish at one's feet closes butt and line to 45 to 60 degrees; the float tip at x 0.05 at the left rim; float, bail, net; the fly line's edge (one try in); the smelt's hook.
- Fish at the feet (TackleCheck.RodBendFloatNear / RodBendLureNear, wound in while the pull is under 7 N, seeded): the spinning rod keeps butt and line 70 to 130 degrees apart; the float rod 45 to 63 once the line is tight. Lowering it further (62 instead of 50, the upright pose given up) brings the rod down past the bottom of the picture with only the cork across it (Logs/method-1225/near62-float-eye.jpg): not taken. The angle read from the line's first piece jumps 30 to 160 while the line is slack; judge by the tight frames only.

## Rods from the eye, 2026-12-29 and 30 (method)
- Fight pose: all three rods take a fish ahead (up to 12 degrees right, back under 4, 2 s on a side unless beyond 30) upright on the right, the bend opening left, within 0.8 s of the strike; beyond that over to the left with the hand 40 cm over (FloatOver/LureOver/FlyOver, tied to leanSide; less under 60 degrees field of view). Upright on the right the float and spinning rod hand is 8 cm further out (RightOut). Pull and fight times within 2 % (TackleCheck.RodSideCount, 20 fights each).
- Lift from the water (Landing.cs ToHands, Angler hanging pose): 0.8 s, the rod held 50 to 55 degrees, the fish up to the hands' height first and then in, hanging under the tip on a straight line (RodLiftTip, a real landing).
- Mono line at least 1.6 px wide and its own light by day 0.12 (MonoPixels, MonoDay); at 2560x1440 the line from the tip to the float reads at 3 kg (Logs/tackle-edit/01-rods-lines/float3-full.jpg). The hook on a fish's mouth is sized to it (half on a smelt).
- Float wound home with nothing on: 3.0 / 6.2 / 9.5 s from 5 / 15 / 25 m (RodRound).
- Probes: RodEyeBends, RodPoseAB (PoseB: the film's low pose, read worse), RodRound, RodLines, RodSideCount, RodLiftTip, RodPumpCount/Strip.
- Open: the rod stands high and its tip turns over like a question mark (the film holds it out at 45 degrees; kept as decided); at 640 px strips line and fly line still break into dots (not at full size).

## The leader turns over (2026-12-30)
- FlyLine.LeaderPieces 9 to 11 (2.75 m). Air held the leader's pieces 1.25 to 2.75 times as hard as the line for their weight; by breadth over weight (nylon 0.5 to 0.15 of the line's breadth, 0.8 to 0.12 of its weight) it is held no more than the line. AnglerTackle.LineAt counts the leader by LeaderPieces, not 9.
- Outside Unity (a copy of TackleTests' tip, 27 casts released 0 to 0.4 s after the tug, 27 released 0.3 to 0.86 s into the back stroke): past the line's end at touchdown 1.75 of 2.25 m (78 %) before, 2.35 of 2.75 m (86 %) after; hurried 68 % and 72 %. One stroke, fair: 75 to 90 % before, 93 to 97 % after; hurried one stroke 27 to 85 %.
- In Unity (TackleCheck.RodFlyTurn, Logs/tackle-edit/01-rods-flyturn): first cast down 2.23 s after the release, 9.4 m from the feet, line 8.7 m, leader past the line's end 1.96 m as the fly touches and 2.69 m 1.4 s later.

## The fly comes down where one looks (2026-12-30)
- Cause of the spread (walk/496: 0.4 to 2.0 m off the mark): FlyLine.Turn threw the line from where the fly lay to where it was to come down, so a line lying off the aim went back mirrored and came forward mirrored again; and what swung across in the running leg (a line lifted off the aim, the leaned back cast) swung on through the turn and threw the fly aside. Now the stroke drives along its plane (heading = the aim, ahead or behind) and the driven leg loses its sideways speed (6/s). AnglerTackle aims from the tip at the look as far out as the fly will come (Reaching + 0.85), not 13 m, and the turn by line length (the old shortcut) is gone: on a 10 m pickup it threw the fly 2 m right.
- Outside Unity (FlyLine with the game's pose and aim, no RodBeam bend; 35 casts: first, picked up, drifted left and right in a current, look turned 15 degrees, released 0.1 to 0.5 s after the tug): aside sd 1.02 m, -1.0 to +2.75, before; sd 0.17 m, -0.18 to +0.50 after. Released hurried (0.45 s into the back stroke) it no longer scatters sideways either.
- In Unity (TackleCheck.RodFlyAim, Logs/tackle-edit/21-rods-flyaim): six casts at a mark 9.4 m out, the look turned 12 degrees between them: -0.22, -0.16, +0.39, +0.09, -0.23, +0.01 m aside, 0.2 to 1.2 m beyond. FlyAside (0.65 left) and BrookMarks.Eyed's shift are gone.
- 2026-12-30, after: the 13 m cast that came down behind was the stand-in's (water behind the angler, and the old turn by length still in it). Mended in the line all the same: a fly ticked on the water behind no longer ends the cast (wading, the boat); a stroke always has the aim's heading, also with the fly hanging by the tip; a mend leaves half a metre of fly line past the leader (TackleTests.AMendDoesNotSnatchTheFly 30 degrees: 0.37 m with the straight leader).
- In Unity (22-rods-flyaim): four casts at 9.9 m: -0.24, -0.31, +0.12, -0.11 aside, 9.7 to 10.0 m out; after 2 false casts 13.9 m out, -0.04 aside; after 3 false casts the fly came down by the feet (0.62 s, +1.36 aside): not seen outside Unity, mended blind by the heading above, not yet seen in Unity.
- Length: a fair first cast (0.3 s after the tug) goes 9.9 m from the feet, pickups 9.7 to 10.0; the ring's Reaching + 0.85 is near for pickups and 1 m short for a first cast from the line hanging at the tip.
- 2026-12-30, last: Lead.Cast 9.9 (BrookMarks.First is Lead.Cast now), and the fly's stand may go back 2.1 m instead of 1.6 (the cast grew by half a metre). NoonTests outside Unity (the compiled WildCamping.Tests.dll run by reflection): fly 914 of 1200 at 9.4, 816 at 9.9 with 1.6 m back, 896 with 2.1 (2.6 gives no more); the bar is 900, so it fails by 4.
- TackleCheck.RodFlyFar (01-rods-flyfar): four throws at 13.5 m after three false casts. The first 14.5 m out, -0.59 aside; the other three by the feet. No branch in any. Why: with 12 m and more out the forward false cast was on the water within the probe's fixed 1.1 s, so each back cast was a lift of 12 to 13 m off the water (7.5 lifted, the rest hauled), lay low behind (fly 0.3 to 0.9 m up, straight 0.41 to 0.52, loaded 0 to 0.13), and the tug came late by the time rule; the forward cast from it had nothing to throw. A player who waits that long fails the same way; the probe's timing, not the aim.
- WalkCheck.Midday (Logs/walk/11 of this worktree): 6 of 6 through the window, none frightened, the fish came twice; fell 0.2 to 0.5 m from the ring, line within 1.45 m of the fish at the nearest.
- NoonTests' 896: no place to refuse. The misses were spread over all pools, banks and waters (more in spate), and most were the throw half a metre long, which laid the line over the fish: the ring could lie no further than BrookMarks.Far_ 9.9, the first cast now went 9.9 too, so the ring was pressed to its edge. Far_ is Lead.Cast + 0.5 now (the test passes the same): 916 of 1200, 11258 looks at the current at most (the bar 12000).
- Told why, for the long false cast that fell at the feet: the line lying straight ahead in the air is felt as a lighter tug (rod, sound, pad: AnglerTackle.Ahead); with more than 10 m out the strokes are told again however well one casts (Stroke.Long); after a cast spoiled so, Stroke.Why.Front (a false cast lay on the water before it was taken up) or Why.Behind (the back cast touched the water behind) says what to do. Checked outside Unity on Stroke alone, not seen in the game.

## The float on the water (2026-12-31)
- A crucian's lift bite: the float rises, tips and lies flat (Lincolnshire Life, Angling Times: "the float lifts out of the water and lies flat"). No film found that shows one close (ZZwvzJrGQxM 60 to 90 s: none). Drawn: upright while Raised < 0.3, then over to 85 degrees by Raised 1 (some 1 s), across the view to a side the place picks, at the top of the water. Before it leaned 56 degrees along the line, toward the angler, and read as near upright from the eye.
- The slack line: from where it comes down on the water (7.5 m of 12) to the float's foot and the hook it is drawn sunk 2.5 cm in a bow by sunkLine (dim, no glow); the main line ends at the water. Before, it lay on the water in the line's glow, and with the line in the air it made the V seen under the float.
- TackleCheck.RodFloatLift (Logs/tackle-edit/02- before, 04- after): every 0.15 s from the take, noon and 19:54, from the eye with 13 degrees of view. FishingSim untouched: a stand-in trace of three seeds (lift bites, 25 s each) is the same to the last digit before and after.
- 2026-12-31, after: once the float has settled the slack is drawn taken up over 1.5 s (Angler.takenUp, drawing only): the line hangs from the tip in a gentle bow, a little more downwind (the _Wind global), comes down to the water 0.5 to 1.5 m before the float (8 % of the way) and the short sunk stretch runs to its foot. With a fish on it goes back to the sim's line in 0.15 s. The lying float rides the waves (three reads of WaterLevel), its axis 1.2 cm a scale under the top and tipped to 82 degrees, so the belly is half wet and the orange stem stays up. Logs/tackle-edit/07-rods-floatlift: far (16 m), day, dusk, each a rest picture, a strip and a whole one. FishingSim trace the same as before.
- 2026-12-31, last: the taken-up line thins to nothing over its last 2 m and wherever it would cross the float in the view (Widen, within some half the float's drawn height round its middle). The lying float's axis is at the top of the wave again: 4 cm under it, the water was drawn over the orange and it went pale pink by day (07); the belly end goes half in by the 82 degrees alone. Logs/tackle-edit/10-rods-floatlift. The build stage `check_polish.sh <name> afloat` did not cast (the float hung at the tip in all three hours, the guide saying to stand at the water: its stand lay on rocks), so it showed nothing of this.
