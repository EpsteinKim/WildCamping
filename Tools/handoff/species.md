# Fish species: handoff

State 2026-12-21. Branch worktree-agent-afbf5d79e7f31ba6b, origin/integrate merged in (d582ff6). Logic tests: 130 passed.
Nothing below has run in a built game yet; it needs a world build (StoneBuilder, FoodBuilder, BodyBuilder).

## Twenty-third round (2026-12-21): the shoal follows a hooked fish
- Holding.Follows: while the angler fights a fish of a group's own kind within 8 m of its home, and the group keeps together (Species.shoals, or Habit.Nose or Cruise: crucian, smelt, minnow, lake trout), the calm ones follow it 0.8 m behind, side by side, at 0.9 m/s, and are not frightened by it; within 3.5 m of the angler or in water under 0.4 m they turn back. Others (brook trout, mandarin, other kinds) are frightened by it as before.
- Hint once: "걸린 물고기를 다른 물고기들이 따라왔다. 무리가 모여 있는 곳이다".
- No picture and no unit test: a hooked fish cannot be set up in edit mode without the fight itself. Untested beyond compiling and the 175 tests.

## Twenty-second round (2026-12-21): fish seen feeding
Already there: rises (Rings, Risers, BrookRises), Signs (swirls in the drowned trees, bubbles over the shallows, fry bursting between boulders, the lenok's leap), crucian nosing and flashing in the weeds, the night rush at the lamp. Missing: the fish one can see doing nothing but hold, so nothing said "this one is feeding, here, on this".
- Brook (Habit.Current): every 5 to 14 s divided by Appetite (1.6 times as often in a hatch) a calm fish moves 0.1 to 0.35 m up and up to 0.45 m aside to take something drifting, its flank flashing (roll), and goes back.
- Lake cruisers: every 8 to 20 s divided by Appetite, where it is under 2.5 m deep, it tips its head down to the bottom for about a second, its side showing.
- Hints, once each, when it happens within 14 m in sight: "물속에서 번쩍이는 물고기는 흘러오는 먹이를 받아먹고 있다. 그 물길로 미끼나 파리를 흘려 보라", "바닥을 쪼며 번쩍이는 물고기는 먹이를 찾고 있다. 미끼를 바닥 가까이 두면 좋다".
- Pictures: Tools/unity.sh HoldingCheck.Feeding "HOLDING SEEN", Logs/holding/1221-2342-feeding (1 a masu off its lie taking, small in the frame; 2 a trout head down with its pink flank showing). No unit test: only timing in Holding.

## Twenty-first round (2026-12-21): weather and the fish in sight
Already there, not repeated: Appetite (feeding before, in and after rain, dawn, dusk, high sun), Glimpse (how well one sees a fish through glare, ripple, rain), Spate.At (how brown the brook runs), Pressure.
New, for Holding's own fish only (float bites and fights untouched):
- Wary.Ripple(wind m/s, rain) and Wary.Unseen(ripple, spate): the walker's alarm times (1 - 0.5 ripple)(1 - 0.6 spate). On still water only; a brook's flow is in its habit already.
- In brown water (Spate.At over 0.05) a brook fish lies off the middle of its lane towards the shallower edge, up to 1.4 m at full spate (Holding.Edge).
- Wary.Cold(hour, the night's cloud): after a clear night, 4:00 to 9:30, cruising fish lie 0.3 of the depth lower and cruise at half pace.
- Hints, once each: "바람에 물결이 일면 물고기가 사람을 잘 못 본다. 다가가기 좋은 때다", "흙탕물에서는 물고기가 가까이 가도 사람을 잘 못 본다" (when a walker comes close and the fish stays), "추운 아침이라 물고기가 깊이 가라앉아 굼뜨다. 해가 들면 올라온다".
- Pictures: Tools/unity.sh HoldingCheck.Brown "HOLDING SEEN", Logs/holding/1221-2338-spate: the same masu mid-lane on a clear day (0.08 m off) and 1.1 m towards the bank in the brown water after rain (dusk, so dark; the brook's brown colour itself only shows in play).
- Test WaryTests.WeatherHidesTheAnglerAndColdSlowsTheFish; 172 passed.

## Twentieth round (2026-12-21): fish that remember
- Memory (Fishing/Memory.cs, saved as "fishMemory" by Holding): frights at places. Angler.Kneel adds the place a released fish was hooked (weight 1); Holding.Scatter adds a group's home when it bolts (0.45). Wariness(p, clock) 0..1 within 15 m: full the rest of that day, then exp(-(hours after midnight) / 18).
- Holding reads it for its own fish only: the walker's alarm times (1 + 1.2 w), a splash times (1 + 0.5 w), coming to fly or lure times (1 - 0.65 w), and a bolted group stays away up to twice as long. Float bites (Holding's float path included) and fights do not read it; Pressure stays what it was.
- Hint once, when a group bolts where it already remembers: "이곳 물고기들은 아까 일을 기억한다. 오늘은 쉽게 다가오지 않는다".
- Test WaryTests.FishRememberAPlaceTheRestOfTheDayThenForget; 168 passed. No picture: nothing new to see but fish leaving sooner.

## Nineteenth round (2026-12-21): big fish hold differently
- Wary.Bigness(species, kg) 0..1 over the kind's weights. With Appetite.Glare (high sun on open water): BigShy multiplies the alarm a walker raises (up to 1.8 for the biggest at noon), BigTakes multiplies coming to a fly or lure (0.55 at noon, 1.3 at dusk and night), BigDeeper sends it lower in the water, BigStrays keeps it close to its lie.
- Holding: One.big; High, Station, the walker's alarm and Work (fly and lure) use them. The float is untouched: Holding's own float path (Notice, Come, Look) and every float bite keep their numbers.
- Pictures: Tools/unity.sh HoldingCheck.Sizes "HOLDING SEEN", Logs/holding/1221-2330-sizes: a 2.2 kg and a 0.25 kg trout at one place; at noon the big one 0.77 m down and out of sight, the small one 0.49 m; at dusk both near 0.36 m and the big one plain to see. (The white tangles in the first dusk try, 1221-2329, are the midge swarms of another feature seen close in edit mode.)
- Test WaryTests.ABigFishIsCarefulByDayAndBoldAtDusk; 167 passed.

## Eighteenth round (2026-12-21): releasing well
- Angler counts `air`, seconds the landed fish is out of the water (held, photographed). Revival (Fishing/Revival.cs): Tired = (air - 12 s, 20 s for a big one) / 40, 0 to 1; Holding = tired times 7 s extra in the hand in the water, divided by 1.6 in a brook; Weak over 0.8 (about a minute in the hands for a small trout).
- Angler.Swims adds that time: the fish lies longer on the open hand; in still water it is moved gently forwards and back. A weak one leans on its side and wobbles off slowly (2 s more); a fresh one kicks away as before.
- Catch.weak (saved; old saves read false). Notebook: "...놓아주었다. 힘차게 돌아갔다." or "지쳐서 비틀거리며 돌아갔다" / "N 마리는 지쳐서 비틀거렸다".
- Teach once when a tired fish is let go: "오래 물 밖에 있던 물고기는 물속에서 한동안 받쳐 주어야 기운을 차린다". No other penalty.
- Pictures: Tools/unity.sh LandingCheck.Revive "LANDING SEEN", Logs/landing/31 (1 held reviving, 2 spent and wobbling on its side, 3 a fresh one kicking away). Test SpeciesTests.AFishLongOutOfTheWaterNeedsLongerInIt.
- Not done: facing the fish into the current in the brook (it only revives faster there).

## Seventeenth round (2026-12-21): swallows
- Wildlife/Swallows.cs (a Creature, its own file, joined in Wildlife's list): 4 to 6 birds (songbird rig, 0.8 size, no shadows, its LODs) over open water 25 to 70 m from the walker, 6:00 to 19:30, not in rain.
- Height: 22 m over the water in fair weather; 1.2 m when rain is coming (Tomorrow.Rain, or low cloud over 0.55 now) or a hatch is on (Hatches.Now). In a hatch they hold over the day's feeding ground (Grounds) when it is within 220 m, so they point to where the fish rise. When low they dip to the surface now and then and leave a small ring.
- Flight: each bird steers to a new point within 26 m of the centre, 9 m/s, quick beats then glides (Bird.Fly).
- Sound: none. WildSound has no swallow; a WildSound.SwallowCall with a few short twitter clips, said when a bird passes within 20 m, is the hookup for the sound agent.
- Pictures: Tools/unity.sh SwallowCheck.See "SWALLOWS SEEN", Logs/swallows/02 (1 high in fair weather, 2 skimming the lake with rain coming).
- Not seen: the dipping in a hatch, and in a built game at all.

## Sixteenth round (2026-12-21): who lives where, and when
SpeciesTests.EveryWaterHasFishAtEveryHour prints the whole table to the test log (3000 draws per cell, float bait). Gaps found and filled:
- The reed beds by day had nothing: crucian now also 8:30 to 20:30 among thick weeds (new Haunt.inWeeds, the least Spot.weeds it needs), 30 %.
- The shallows at night had nothing: catfish come up into them to hunt, 21 to 4, 40 %.
- Brook pools at night had nothing: bigger masu feed in the tails of the pools, 20:30 to 4:30, 45 %.
- Left empty on purpose: open lake water shallower than 1.6 m from 8:30 to dusk (one casts further, or into the reeds; EachKindComesWhereAndWhenItShould asks for it). The hot spring's outflow has no fish (Brook.Level counts it as a basin).
The notebook remarks agree with this (crucian lifting the float, masu fleeing shadows, silver char at low sun by the stones of the tarn).

| Water | dawn | morning | noon | evening | night |
|---|---|---|---|---|---|
| reeds, 1.1 m | crucian 84 % | crucian 29 % | crucian 29 % | crucian 29 % | catfish 40 % |
| open shallows, 1.2 m | crucian 42 % | none | none | none | catfish 40 % |
| lake past 1.6 m | trout, minnow | minnow, trout | minnow, trout | trout, minnow | catfish, trout, minnow |
| bay of drowned trees | trout, minnow | minnow, trout | minnow, carp, trout | trout, carp | catfish, trout, carp |
| boulders | trout, minnow | minnow, trout | minnow, trout | mandarin 54 %, trout | catfish, trout, mandarin |
| off the island, 4 m | smelt 81 %, old char 2 % | smelt 80 % | minnow, trout | trout, minnow | catfish, trout |
| middle, 12 m | trout, old char 15 % | minnow, trout | minnow, trout | trout, taimen 12 % | catfish, trout, taimen |
| brook pool | masu | masu | masu | masu | masu 45 % (new) |
| plunge pool | lenok 45 %, trout, masu | trout, masu | trout, masu | lenok, trout, masu | trout |
| pond | char | char | char | char | char |
| tarn | silver char 51 %, char | char | char | silver char 46 %, char | char |

## Fifteenth round (2026-12-21): the catch photographed
- Holding a landed fish (Angler.Holding: Sim.Fish == Landed, also while kneeling to let it go), C takes a picture at once, no viewfinder (PhotoCamera.Snap): the whole height of the view, 3:2, with the kind and weight in the Photo (new fields kind, kg; old saves read them as empty). Hint once: "C를 누르면 손에 든 물고기를 사진으로 남깁니다". The usual camera (C with free hands) is unchanged.
- Notebook: Photos.Best(kind), the heaviest one photographed, is taped as a small print right of the notes (they keep left of it and shrink to fit). Loaded once per file, freed with the notebook.
- Picture: Tools/unity.sh NotebookCheck.Pages "NOTEBOOK SEEN", Logs/notebook/09 (trout, carp, and a lenok photographed before it was let go). NotebookCheck writes into Logs/notebook/save, not the player's save.
- No unit test: Photos and the notebook live in the main assembly, which the tests cannot reach; NotebookCheck logs which print Best picked.
- Not tried in a built game: the snap's framing with the real view, and the shutter sound (Shot event) while holding a fish.

## Fourteenth round (2026-12-21): fish at night
- Built on the methods agent's Lamplight (Tackle/Lamplight.cs): Lamplight.At, the lantern set by the water at night, decides where the small fish come (Wildlife.LampOnWater: the water beside it) and the predators' ring (2.5 to 5.5 m from the lantern, Lamplight.Edge's lit edge, only where it is water).
- Wildlife.LampLit(p) 0..1, for sight: from the lamps (w.lamps) and Wildlife.Glows, a list others add their lights to (a glowing float): full in the near half of a light's range, gone at its end.
- Wary.Sight takes `lamp`; Glimpse passes the lamplight over the fish: by night a fish shows in the pool of light and is lost beyond it.
- Shoal (minnows; not the smelt): by night they come up to a lamp by the water and keep within a metre of it, lit (their veil follows the lamplight); when it goes out they are gone.
- Holding fish that eat small fish (Taste(SmallFish) > 0.5: trout, char, catfish) near such a lamp go round where its light fades, and every 10 to 25 s rush in: rings on the water, the minnows scatter, the flank shows in the light for that moment (Glimpse flash).
- Eyes and silver flanks: the lantern is a real light, so they catch it already.
Pictures: Tools/unity.sh HoldingCheck.Night "HOLDING SEEN", Logs/holding/1221-2018-night (1: minnows in the light, 2: the trout rushing in). Test WaryTests.ByNightOnlyLamplightShowsAFish.

## Thirteenth round (2026-12-21): taste by kind
Before: stick and stone said the same for every fish (white fillets only looked different); the stew knows no kind.
- Flavour (Camp/Cooking/Flavour.cs, Cooking assembly): per kind a line, oily 0..1 and muddy 0..1. Every kind that can be kept has one (test).
- Stick (Camper.Finish) and stone (Platter.Taste): done right, the kind's line. Carp (muddy 1) and crucian (0.6) taste "흙내" unless both sides reached Cooked 1.3 (CookingSim tops at 1.5) or, on the stone, wild garlic lay beside. Warmth: stick 0.45 + 0.15 oily, stone 0.28 + 0.12 oily (catfish, char, trout warm longest).
- Flavour.Tasted (saved as "tasted"): kinds eaten done right. The notebook writes their line instead of the species remark. Logs/notebook/08/spread-2.jpg (carp, smelt, mandarin tasted).
- Not done: the stew (its pieces carry no kind), no visual change.
Tests: StoneTests.EachKindTastesOfItself, SpeciesTests.EveryKindThatCanBeKeptHasATaste; 153 passed.

## Twelfth round (2026-12-21): fights by kind
Before: rainbow trout, char and minnow all fought as Nature.Plain (no leaps, same pace); mandarin wedged but nothing came of leaving it there. Carp, catfish (Digger), taimen and smelt were already distinct.
- Rainbow trout and char are float fish whose feel the user fixed: their own fights (trout leaps 0.35, veers 85; char hugs the bottom, pace 0.75, level 0.7, longer runs, tires 20) were taken back out and wait on branch fish-fights-trout-char, unmerged, for the user to choose.
- 쏘가리: Nature.snags. FishingSim counts the seconds it lies wedged with the line under 0.35 of its strength (and pays back at half speed under a heavier pull); over SnagLimit (5 s) it is lost: FishingEvent.Snagged, Angler's hint "바위틈에 박혔다", the slack sound.
- Nature.Plain and the recorded first-five fights are untouched (TheFirstFiveFightAsBefore passes); the bite of every kind is unchanged.
Tests: AMandarinLeftAmongStonesIsLostThere (the trout and char tests are on the other branch). In play look for a mandarin lost when the reel is left alone after the strike.

## Eleventh round (2026-12-21): the notebook
A species page already had: count and biggest weight, the two places met most and the hours, how many were let go, the kind's remark, and the old fish's line (OldTrout.Note) while it is not caught. Today's feeding ground (Grounds) is a thing of the day, not of a kind, so it stays off these pages (it is said by Reading's hint and shown by the loons).
Added (Notebook.Notes, Ruler):
- the biggest one's length in cm (Species.lengthAtKg times kg^(1/3)) after its weight, and a ruler drawn along the drawing as long as that fish: a tick every 5 cm, every 1 cm for small fish, a taller tick at the snout;
- for more than one: "<weather> <part of day> <hour>시에 낚은 것이다." from Weather.At of the biggest one's hour;
- for kinds that can only be let go, the count when more than one.
Pictures without play mode: `Tools/unity.sh NotebookCheck.Pages "NOTEBOOK SEEN"` prints the first two spreads from a made-up season, Logs/notebook/06 (it pumps UIElementsRuntimeUtility by reflection; Unity internals, may need a new name in another Unity version).
Weak: on a three-to-a-page side four lines come close to the next drawing (smelt over mandarin).

## Tenth round (2026-12-21)
- Glimpse (Holding.cs): the per-thing state of Wary.Sight (smoothed, mirrored-view raycast every half second), used by Holding fish, by each Shoal and by the angler's fish.
- Shoal (smelt, minnows): one material for the whole shoal, faded at once from the first fish's place. Smelt's silver is now Shoal.Tint, not a property block.
- The hooked or approaching fish (Angler, before landing): veiled too, but Fish.Flash (a fast turn, over 60 degrees a second) shows its flank through any glare for a moment. Landed fish are never veiled.
- Lake pictures from standing height on the open shore below the camp, a trout 5 m out: Logs/holding/1221-1909-glare/3-lake-8.5.jpg (sun behind, faint but there, seen 0.61) and 3-lake-17.5.jpg (into the evening sun, gone, 0.24).
- Crouching: there is no crouch in Walker, so no trade-off was made.

## Ninth round (2026-12-21): seeing fish depends on light
The HDRP water already reflects by Fresnel, glints, absorbs with depth and roughens with wind, but a fish under it stayed equally plain. Now:
- Wary.Sight(eye, fish, surface, sunward, sun share, rough, dark): what comes up from the fish (daylight, cloud, depth along the refracted path, ripple) against what the surface mirrors there (Fresnel, the sky brighter toward the sun, a sun glint that widens with roughness, a dark bank or trees mirrored instead of sky). 0 lost, 1 plain.
- Holding.Glare per visible fish, every frame, smoothed; one raycast per fish every half second along the mirrored view decides `dark`. Rough: Wind.Force times the hour's wind, +0.35 in a stream, +0.4 in rain. Lily pads over a fish count as dark.
- Fish.Veil(hidden): the fish's own material colours go over to the water's (0.05, 0.1, 0.1). Dye now tints its own materials too, instead of a property block, so the two do not fight.
- Not for the smelt and minnow shoals (Rig bodies) or the hooked fish.
Pictures: Tools/unity.sh HoldingCheck.Glare "HOLDING SEEN", Logs/holding/1221-1906-glare: the same masu in a brook pool from the bank across from the sun (lost in the glint, seen 0.38) and from the sun's side (plain, 0.63).
Test WaryTests.AFishIsSeenWithTheSunBehindAndLostInItsGlare; 148 passed.

## Eighth round (2026-12-21): fish one can see
Already there and checked in code: bolting from steps, a moving shadow, a hard splash and a fly line over them (Holding, Wary); a trout holding its head up the current and taking only what drifts down its lane; a dragged fly refused; a lure followed, bumped, taken.
Added:
- Chase `picky` (0.35 times Species.shy, from AnglerTackle.Begin): a wary fish comes up under the fly nose to it, drifts back with it and goes down without it.
- A lure follower sheers off where less than 0.18 m of water is left under the lure (the bank, the angler's feet), in Coming and Near.
- A bump is a visible nip: 0.25 s at the lure, then back behind it.
- Shoal (smelt and minnows): one slowly wandering heading for all and stronger alignment, so they point and turn together. Logs/holding/1221-1900-sights/4-smelt.jpg (before: 1221-1859).
Tests: TackleTests.APickyFishLooksAtTheFlyAndGoesDownAgain, AFollowerSheersOffWhereTheWaterGetsShallow; 147 passed. Pictures of a refusal or a sheer-off in motion were not taken (they need the fly or lure rod in an edit-mode script).
Root plate a little flatter (Logs/roots/15).

## Seventh round (2026-12-21)
- Fallen firs (LiesBuilder.Fallen): the straight trunk was buried in the rounded bank near the butt. It is now lifted until it lies on the ground along its length (at most bedded 0.12 m), so it runs from the plate into the water. Plate at 0.8 (about four times the trunk across), dry pale earth on its highest part, lighter roots. RootCheck.See: from the shore at eye height and from the water, Logs/roots/14.
- Red gills behind the covers: tried (faces at the cover's rear edge in a red material), but the band showed even with the cover shut and did not follow the painted edge. Reverted; covers stay as they were. A leftover Assets/Art/Fish/gills.mat is untracked and unused.
- Tools/compile.py now fails on integrate's new Pad assembly (no rsp); Unity itself compiles, tests 145 passed.

## Sixth round (2026-12-21)
- Gill covers: Tools/make_gills.py (Blender, on the exported fbx, no scans needed) gave every fish bones gill_l and gill_r under the head, weighted to the cover. Originals in Logs/old/fish-fbx. Fish.Breathe: mouth and covers in turn, quick and wide just landed (Life 1), slow when tired; gentle in the water. `Tools/unity.sh LandingCheck.Gills "LANDING SEEN"`, Logs/landing/24 (trout hanging, carp carried, shut and open). The opening shows stretched skin, not red gills.
- Root plate of the fallen firs: Tools/make_rootplate.py makes Assets/Art/Places/root_plate.fbx (LOD0-2 and a shadow mesh). LiesBuilder.Soaked now cuts the model's own flare at 0.4 (no splintered cap) and puts the plate there (RootPlate), beside the tree rather than under it: a LODGroup inside another hides the outer. Soil, roots, stones, litter, each with a darker shining copy below 0.12 m. BoxCollider. Used by both LiesBuilder and ShallowsBuilder. `Tools/unity.sh RootCheck.See "ROOTS SEEN"`, Logs/roots/12.
  In those pictures the trunk near the butt does not show: it lies in or under the ground there (also with the cut taken away), a matter of LiesBuilder.Fallen's placement, not the plate. Needs a world build to appear in the game.
- Mushroom slices from a slanted view: finer gills, matte when raw. Logs/landing/26 food-raw-close.
Logic tests: 137 passed.

## Fifth round (2026-12-21)
Seen in edit mode:
- Mushroom slices (FoodBuilder.Slice, Cap, Gills): cap skin, thin ragged gills of uneven shade (the slice is thinner there), stem fibres. Cooked: shrunk, wrinkled, rim curled up, chestnut brown that keeps the gills visible, wet shine (Heat.hlsl `shroom`, HotStone passes _Spine (-1, 1, 0) for mushrooms). Logs/landing/23 (food-raw-close, food-done-close).
- Raw fillets: flake lines in a W, closer towards the tail, each its own strength (FoodBuilder.Seam).
- Stew: pot.bits for mushroom and garlic are now FoodBuilder's slice and leaves, boiled (stew_mushroom.prefab, stew_garlic.prefab, made by StoneBuilder through FoodBuilder.Add(stone, pot)). The bowl uses them too. `Tools/unity.sh LandingCheck.Stew "LANDING SEEN"`, Logs/landing/21.
- A fish out of the water shines with slime and dries dull in about 85 s, wet again in water (Fish.Dry, each fish has its own material instances). `Tools/unity.sh LandingCheck.Dry "LANDING SEEN"`, Logs/landing/22. The difference is real but quiet.
Not done: dripping water and moving gill covers (the models have no gill bones; the jaw already gasps). Untested in a built game; in play look at a fish held for a minute and a half, and the stew with mushrooms.
Logic tests: 135 passed.

## Fourth round (2026-12-21)
Seen in edit mode and working:
- Big fish in two hands (carp on the bank, taimen in the boat), the silver smelt on the line, the lenok held in the water, the taimen let go over the side with the head bent down: Logs/landing/16 and 17, `Tools/unity.sh LandingCheck.Hold "LANDING SEEN"`.
- Food on the hot stone: raw, first side, done, burnt, and a close look at mushrooms and garlic: Logs/landing/15, `Tools/unity.sh LandingCheck.Food "LANDING SEEN"`. Heat.hlsl compiles. Cooking now goes gold, then deep brown at the edges and thin parts, then black; whole fish keep more of their skin pattern; blisters are milder.
- Why the earlier food pictures looked pale and plastic: in edit mode Campfire.Awake never set the global `_Grain` noise, so browning and char had none. LandingCheck.Food sets it now. The black lumps of wood behind the stone are the same thing for the fire's `_Burn` (camp side, not mine).
- Wild garlic was invisible: a NaN at the leaf tip (Pow of a tiny negative sine). Mushroom slices sank their caps into the stone when cooked; their rim now only rises.
- BodyCheck.Render copies per-material property blocks too, so the garlic's tint shows in pictures.
- A fish hanging out of the water flaps as its kind does: Fish.Hang takes Nature.wriggle (carp 0.5, crucian 0.7, mandarin 0.8 hang heavier and flap less often), and small fish beat faster (smelt about 1.5 times). Trout, masu, lenok and char are as before.
Untested: all of it in a built game. Turning and eating the new shapes, the bitten fillet, cooked garlic wilting in motion. The stew still uses the old slices and garlic. No new sound.
Play test after the world build: `Tools/check_species.sh crucian carp smelt mandarin masu lenok taimen notebook`, `Tools/check_polish.sh <name> stone stone2 stoneeat`. Look at: the stone pictures (gold to brown, not pale, not spotted like toast; mushrooms lying flat; garlic green then dark and limp), carp and taimen in two hands, the smelt trembling quickly on the line, a carp hanging heavy.

## Fish (Assets/Scripts/Fishing/Species.cs is the truth)
| Fish, model | Place and time | Character |
|---|---|---|
| 붕어 crucian | shallows 0.85 to 1.7 m, dawn (bay too); in thick reeds all day, less | the float rises and leans instead of sinking; circles |
| 잉어 carp | bay of drowned trees, 12:30 to dusk, rarer at night | 4 to 8 slow plucks, long runs |
| 빙어 smelt | off the island, 4:20 to 10:30, over 2.2 m | float trembles, 6 to 22 g, the next bites soon |
| 쏘가리 mandarin | a boulder within 7 m of the float (four heaps near the camp: BoulderBuilder.Heaps, the nearest at (1009, 160)), dusk, rarer at night | no plucks, float shot under, wedges itself |
| 산천어 masu | brook pools over 0.4 m, by day; some under the fall. A click throws 5 m: from the bank below the pool, not with the sun in the back | flees from steps and shadow; short, quick, small window |
| 열목어 lenok | under the fall, morning and evening | leaps; can only be let go |
| 자치 taimen | middle of the lake over 6 m, 18:30 to 1:00 | one fish, 12 %, long runs and sulks; can only be let go |

## Done
Table, natures in FishingSim (the first five proved unchanged by SpeciesTests), models, drawings, notebook: three spreads of fish, then the map (E turns, N closes), stick, pot, signs on the water (Wildlife/Signs.cs), automatic catches (Camp/SpeciesPlay.cs).

## How the play tests run
`Tools/unity.sh SpeciesCheck.Build "PLAYER BUILT"`, then `Tools/check_species.sh crucian carp smelt mandarin masu lenok taimen notebook signs`.
Each name is a game of its own that ends within 3 minutes and at the first exception. Reports and pictures: a new Logs/species/run-NN/<name>/. Look for lines with WRONG.
- every fish: `the kind that was meant`; <name>-2-hand.jpg shows it at arm's length. lenok, taimen: `cannot be kept` and -3-let-go.jpg. The rest: `kept`, `read back from the save`, `on the stick` (-4-stick.jpg)
- report numbers: crucian float up to about +0.06 m; mandarin 0 plucks; smelt 4 to 10 plucks; carp 4 to 8; lenok at least one leap
- masu and mandarin stand where CampLifePlay.BrookStands and Boulders say (SpeciesPlay.cs). Both were caught there in edit mode: `Tools/unity.sh SpeciesCheck.Places "SPECIES TRIED"`, lines TRIED in its log, pictures heap, smelt, stone in Logs/species
- notebook-1 to -3.jpg: 2+3, 3+2, 1+1 fish, no line of words over the next drawing; one more E shows the map
- signs-1 lenok in the air at the fall, -2 trout in the brook, -3 silver shoal close under the surface, -4 swirl among the trees
Unit tests alone: `Tools/unity.sh TestRun.All "TESTS PASSED"`. Models alone: `Tools/unity.sh BodyCheck.Fish2 "BODY CHECKED"` and Fish3, pictures in Logs/body.
Models anew: make_fish.py needs the CC0 scans as <first 8 letters of the id>.glb; ids in CREDITS.md, files in huggingface.co/datasets/allenai/objaverse (object-paths.json.gz).

## For the tackle agent
`Species.taste` holds how gladly a kind takes each `Offer` (Plain, Worm, Dough, Insect, SmallFish, Fly, Lure). Set `offer` in Angler.Here() and Choose uses it. `Sim.Hang` is float to hook; Angler.Suit shortens it in shallow water.

## Others
The tarn agent (worktree-agent-a32ef8e32a65049f4) adds Waters.Tarn = 256, a row at the end of All, Appetite.cs and a `tint`.
Shared files touched: Angler, Notebook, Journal, Kettle, CampBuilder, BodyBuilder, PlacesBuilder, BodyCheck, FrameCheck, PolishPlay, FishingSounds, Wildlife, Water (Shoal), CREDITS.md.

## Since the merge
- A click (under 0.12 s) flicks the float 5 m out, FishingSim.Flick; before, it did nothing. All other casts keep their numbers.
- FishingSim works in coordinates around the angler (`origin`). At the camp, a kilometre from the middle of the map, floats were too coarse: hook and fish circled each other and some bites never came. All public positions are still the world's.
- In a stream a fish swims with the drifting bait (Think, Approaching); before, it trailed it for ever. In still water nothing changed: SpeciesTests holds the first five to their recorded fights.
- No fish in the hot spring: Brook.Level counts it as stream water, so Angler.Kinds and InStream ask Basins first.
- HotStone: white fillets for white fish (Species.white). Every kind that can be kept lies on it: up to 0.25 kg whole, else two fillets.
- `Catch` lives in Species.cs, so that SaveTests can load a save from before the new fish, the map and the stone.
- Reeds, weed and logs (Assets/Scripts/Shallows) should leave 8 m around each of BoulderBuilder.Heaps free.

## Twenty-fourth round: the fish up close
- LandingCheck.CloseUp0/1/2: each of the 11 kinds held at arm's length, camera a little nearer (5 per run). Before: Logs/landing/36-38. After (char): Logs/landing/41.
- Judged: trout, masu, crucian, carp, mandarin, lenok, taimen hold up close (scan textures, scale sheen and wet coat already good, fins translucent). Smelt, minnow and catfish are fine at their size or darkness.
- Weakest was the char: its lower fins had no white leading edge. Tools/make_fish_marks.py (Blender, background) paints, by the mesh's own fin islands and UVs, a white leading edge, a dark line behind it and an orange fin onto char_d.jpg. Mesh, bones, gill bones, sizes and pivots untouched. The original picture is in Logs/old/fish-textures/char_d.jpg; to redo, copy it back first, then run the script once.

## Twenty-fifth round: the water a fish throws
- LandingCheck.SplashesA (take, leap, fall back, slap) and SplashesB (rings later, release kick, drips from a lifted fish), from a camera stood in the lake 2.6 m off the splash. Before: Logs/landing/44 and 43; after: 50 and 49. The check puts the new spray into the opened scene itself when the scene is older than WildlifeBuilder.
- Judged: the spray was the weakest, round grey-white pearls hanging over the water with no white where the fish broke it; drips from a held fish did not exist (Rings.Drip was only used by the oars). The decal rings do not show in editor renders at all, before or after, so they could not be judged here: look in play.
- Now: Assets/Shaders/Spray.shader, lit by the sky and the sun like Smoke. WildlifeBuilder.Spray: drops are stretched billboards along their flight, ended by a collision plane level with where they were thrown (lifetime 0.5-0.8 s, so they come down instead of vanishing in the air), and a child Foam system: 1 + drops/4 white ragged puffs when drops >= 4 (fish, birds, the bather; not drips or wading steps). Particle caps 160 + 24.
- Angler: while a landed fish is out of the water and not kneeling, drops fall from the lowest point of its picture (Fish.Looks bounds), every 0.05 s at first, slowing, none after 30 s of air. Timing, events and the fights are untouched.
- The Lake scene needs WorldBuilder.Build for the new spray (spray.mat, foam.mat in Assets/World).

## Twenty-sixth round: a splash as big as the fish
- Rings.Heft(kg, fall) = clamp(sqrt(kg) * (0.4 + 0.4 * |fall|), 0.3, 2.2); Rings.Spray(at, drops, heft): drops x heft, throw speed x sqrt(heft) (height x heft), foam size x heft, and above heft 0.8 a crown: a ring of 14 x heft streaks thrown up and out plus small white puffs at its foot. Foam is lifted by 0.4 of its size and falls slower (gravity 0.25), or the surface cuts it with a straight edge.
- Angler.Burst passes Heft(kg, FishingSim.FishVelocity.y) on FellBack and 0.6 of it on Leapt; Risers' slap passes Heft(kg, 1.5). Every other caller keeps heft 1. Caps 240 drops and 48 foam.
- A 1.5 kg trout at 2.5 m/s is heft 1.71, a 150 g fish 0.46. Before: Logs/landing/50/3-falls-back; after: 53 (3 and 4 trout, 5 small fish), 52/5b-slap-at-a-rise.

## Twenty-seventh round: the fight between the jumps
- LandingCheck.Fight: casts from the bank over the lake, plays fights as BodyCheck.Catch does, lets go anything but a rainbow trout over 0.9 kg, and turns the camera on the fish for each picture: 1 early, 2 line cutting (the line's way into the water moving > 1.2 m/s), 3 running shallow (< 0.15 m, > 0.8 m/s), 4 at 8 m, 5 last metres. Before: Logs/landing/55, 59; after: 60.
- Found: the fight is fought at about 30 m until the fish is spent, then it is drawn in at the surface and Landed from about 8 m (Near(tip)). At 30 m nothing of the line or the fish can be seen, and real spray would not be either. Near, the line stands steep and its way into the water hardly moves. The weakest was the spent fish in the last metres: a grey ghost just under the float, veiled by Glimpse's glare although its back was 4 cm under the surface, and the water over it did nothing.
- Now: Angler multiplies the hooked fish's veil by smoothstep(0.05..0.6 m under the surface), so one near the top shows its colours through glare (Glimpse itself and every other use are unchanged). Angler.Cut: drops torn off where the line goes in (Rings.Cut, size 1) when that point moves > 0.6 m/s on a tight line; and a fish within 0.25 m of the surface moving > 0.6 m/s throws drops and a foam trail (size (1 + 2 sqrt kg) x nearness, foam living 0.8-1.4 s) and every 5th time a small decal bulge. Purely drawn: the sim, its timing and the fights are untouched.
- Still weak: a fish drawn straight at the angler is seen end on, small. The bulge decal shows in play only.

## Twenty-eighth round: the catch at camp
- LandingCheck.RoastA/RoastB: every kind that can be kept on the stick, as Camper picks its look, raw / cooking (cooked 0.4) / done / burnt one above the other, ticked at heat 230 on both flanks. Before: Logs/landing/61, 62; after: 63, 64. LandingCheck.Food for the stone: 65.
- Found: 피라미, 곤들매기 and 늙은 곤들매기 had no look of their own on the stick or the stone and roasted as rainbow trout (CampBuilder took Species.All.Skip(5), a leftover from before the table was reordered). And a whole fish when done went an even pale cream: 65% toward a fixed cream, so spots, parr marks and the trout's band nearly vanished and the skin read as bread.
- Now: CampBuilder.Roasts() gives every kept kind its look (Camper.RoastFor finds it, HotStone too); BodyBuilder.Roasts() fills them, split out of BodyBuilder.Add. Heat.hlsl, whole fish only (cut pieces and mushrooms as before): done multiplies the skin to tan so the markings stay, and gold and deep brown are laid over the skin's own colour, not a flat colour. Burnt is unchanged. CookingSim and its timing are untouched.
- Needs WorldBuilder.Build for the scene (camp_minnow.mat, camp_char.mat and the meshes in Assets/World).
- Not judged: the pot (fish pieces in the stew were not photographed again), and a fish lying by the fire before cooking: there is none, the catch goes into the bag. Fillets on the stone still look pale and bready.

## Twenty-ninth round: fillets on the stone, fish in the pot
- LandingCheck.Fillets: a white fillet (쏘가리) and a red one (무지개송어) close on the stone: raw flesh up, the skin side after 30 s down, done (skin side up), burnt, done flesh up. LandingCheck.StewFish: the pot with a trout and with a mandarin fish. Before: Logs/landing/66 (fillets), 67 (pot); after: 70 and 72.
- Found: the skin side of a cooked fillet went the same pale cream as the flesh, with scales drawn on it: bread. Seared 30 s it even went bleached white. The flesh side read as cooked fish but changed little between raw and done. In the pot the steaks were painted with tree rings (one centre, concentric): slices of a log.
- Now, Heat.hlsl, cut fish pieces only (not mushrooms, not whole fish): the flesh is grey-cool and glossy raw, opaque, pale and dull cooked, with the flake lines kept, and gold then brown laid over it by multiplying; the skin side (uv.y >= 0.5 of the fillet picture) keeps its scales, spots and band and goes tan, then golden brown, a little glossy. Tools/make_steak.py repaints Assets/Art/Camp/steak_d.jpg: four muscle bundles round the backbone, each with fine rings, the partings between them, dark muscle at the sides, the vertebra and cord, the skin rim. The old picture is in Logs/old/camp-textures. make_camplife.py notes that make_steak.py must run after it.
- Not done: raw flesh is not really translucent (no transmission on this shader); a white fish's steak shows a cyan rim where Pot.Tint (0.88, 1.1, 1.1) meets the skin colour; the fillet's skin is the generic one FoodBuilder paints (spots only on the red kind), not each species'.

## Thirtieth round: fillets that read as fish
- The check's names were wrong last round: 70/fillet-3-done showed the skin side, 70/fillet-5 the flesh. Now named 2-skin-side-after-30s, 3-done-skin-side, 5-done-flesh-side. Before: Logs/landing/70 (and 66); after: 76. Pot: before 72, after 77.
- FoodBuilder: the flake lines (Seam) are now about eight bands over the fillet, a couple of centimetres each, in a W pointing along the body, closer towards the tail; each band its own shade; thin white lines of fat lying flush (no grooves in the normal map); the fine fibre and the scale hatching are nearly gone. Cooked, the flesh parts along wider copies of those lines (Split) in the blend shape. The fillet is flatter (4.5 to 13.5 mm), thinner at the belly flap and the edges, narrower at the tail and cut square behind the head; length, width and pivot as before.
- Heat.hlsl: cooked flesh keeps more of its picture (skin x 0.6 + 0.38), so the bands still show; the skin side cooks darker.
- Pot: Pot.whiteSteak (CampLifeBuilder loads Assets/Art/Camp/steak_white_d.jpg, Tools/make_steak.py paints it) replaces the colour Tint, which had turned the trout steak's skin rim teal.
- Still: the skin side up, curled by the cooked blend shape, is a smooth golden dome; it reads as crisp skin from above but plainly.

## Thirty-first round: reading the water from the bank
- Assets/Editor/ReadingCheck.cs (Dawn, Noon, Dusk): from the usual bank, rings laid at 10, 25 and 50 m as Risers and Signs lay them (a sip, a 1 kg trout's rise through Risers.Show, fry bursting by a boulder, a crucian's dimples), pictures in Logs/reading/NN. The check anchors the decal patch on the camera, as WildlifeCheck does; without that no ring is drawn outside play.
- Found: at 512 texels over the 60 m patch (12 cm a texel) a sip's ripples, some 15 cm apart, fell between the texels: no sip, fry or dimple ring showed even at 10 m (Logs/reading/04, noon). 50 m never shows anything, by design: Rings.Drop stops at 30 m and Appetite.Rises chooses 5 to 29 m.
- Now: WildlifeBuilder.LakeRings = 2048 (3 cm a texel; 1024 was tried, Logs/reading/06: the 10 m ring soft, 25 m gone). Rings stand 0.09 x force high instead of 0.055 (the drawn ripples are longer than real ones), capped at the old highest 0.19 m. After: Logs/reading/10 (noon), 09 (dawn), 07 and 08 (dawn, dusk with the old height). Timing, where and how often: unchanged.
- Cost: the lake's deformation map is 16 times larger (2048 squared); measure with Tools/check_all.sh -s in the merged build. If it shows, 1024 with the higher rings is the fallback.
- Not covered: midge swarms and Holding's feeding flashes (not in this check), the stream (StreamWater.hlsl draws its own rings).

## Thirty-second round: reading the brook
- HoldingCheck.BrookDawn / BrookDusk: from the bank of the slowest straight reach of the lower brook (node 748, near the mouth), a sip and a rise 10 and 25 m on, a masu feeding in its lane at each distance, and the two midge clouds put there. Before: Logs/holding/1222-0124-brook-19.3 (copied to Logs/old/brook); after: 1222-0125-brook-19.3 and -5.6.
- Found: the brook's rings (StreamWater.hlsl, drawn per pixel, no texture) have ripples 20 cm apart; at 25 m, low over the water, a pixel spans some 30 cm along the view, so the ripples fell between pixels and the rings were gone; at 10 m only a faint smear. The masu's take does not flash at dawn or dusk (Fish.Flash was 0 at the take, and there is no sun to flash), it is a faint dark shape at 10 m and nothing at 25 m: as it should be. Midge clouds read as specks against the sky at both distances.
- Now: RiseRings measures the pixel's footprint (fwidth) and draws the ripples no finer than about three pixels a wave and the packet no narrower than 1.3 pixels; near, nothing changes. The 25 m rings show at dusk and, fainter, at dawn. Cost: one fwidth per pixel of brook, nothing to measure.
- The riffles hide rings at any distance; that is the water, not the drawing.

## Thirty-third round: rises in the rain
- ReadingCheck.LightRain / HeavyRain (Weather 0.25 and 1, 15:00, the lake) and HoldingCheck.BrookRain (1, the brook): a sip and a rise at 10 and 25 m with the rain falling as in play (ReadingCheck.Raining sets Weather.Now and runs Rain's Awake, RainFrame its Update before every render). Before: Logs/reading/11 (light), 12 (heavy), Logs/holding/1222-0149-brook-15.0-rain (taken with the old Rings.hlsl); copies in Logs/old/rain. After: Logs/reading/15 (light), 14 (heavy), Logs/holding/1222-0147-brook-15.0-rain.
- Found: rises read well in rain at 10 m and as a small ring at 25 m; what failed was the rain on the water. Rings.hlsl draws drop rings a few centimetres across; from about 8 m a pixel is that wide, so they only glittered and then vanished, and the lake and the brook lay like mirrors in a downpour, with the falling streaks in front. Nothing to tell a rise from.
- Now, Rings.hlsl only: by the pixel's footprint (fwidth) the drop rings fade out between 2 and 6 cm a pixel and are replaced by pocks, a soft random tilt over 6 cm patches, new 7 times a second, 0.1 + 0.3 x rain strong, fading out from 60 to 120 m. Heavy rain now breaks up the reflections all over; a rise's single, larger ring still stands out at 10 m and can be found at 25 m. Rain and rise timing, the rain drops, and Weather: unchanged. Cost: a few hashes per pixel of water in rain only.

## Thirty-fourth round: the skin side of a cooked fillet
- The white fillet's skin (FoodBuilder.Flesh, white) was a plain olive-to-pale wash, so seared it became an even golden dough. Now it is mottled with dark blotches over back and flank, as the mandarin fish's and the char's are, and the crisp skin side blisters 1.8 times as much as flesh (Heat.hlsl, cut fish pieces only). Before: Logs/landing/76/fillet-3-done-skin-side; after: 78. The flesh side and the raw look are unchanged.

## Thirty-fifth round: the crucian spawn after the first warm rain
- Checked first: OldTrout (integrate) already has the old masu under the fall's ledge and the old rainbow at the fallen fir: dawn and dusk only (Wise.About), down for 2 hours after a fright, away 2 days once hooked, one notebook line once seen. Missing from my proposal: a spate as its time, a trail of clues, and coming back bigger next year. That is a smaller later job; I did not build a second old masu.
- Spawn (Fishing assembly, read off Weather alone like Tomorrow): a warm rain is a steady one (Strength >= 0.7) that ends by day (10 to 19 h), from day 2 on (day 1's rain is the welcome). Its next morning, 4.5 to 11 h, the crucians spawn; then they are hungry for two days; again after a later warm rain, but at least six days apart. With the weather as it is, the first is on day 9 after the rain of day 8.
- Species.Choose: Spot.clock (set only by Angler.Here; 0 everywhere else, which changes nothing) lets Spawn.Chance set the crucian's chance to 0 while spawning and x1.8 (at most 0.95) while hungry. The crucian's die is still thrown, so every other kind falls exactly as before; outside the windows nothing differs. Measured (HoldingCheck.CrucianSpawn, a worm by the reeds at 17:00, 10000 bites): crucians 3027 usually, 0 on the spawning morning, 5399 the evening after.
- Signs.Spawning: on the spawning morning, every 2.5 to 6 s, in thick reeds (weeds > 0.4, 0.25 to 1.2 m deep) 6 to 28 m before the walker, two or three backs thrash through (rings, spray, splash sound) and again a moment later; hints "갈대밭에서 붕어들이 등을 내놓고 첨벙거린다…" and, once hungry, "알을 낳고 난 붕어들이…"; the crucian's feeding dimples in Signs.Lake stop while they spawn. Rings.Omens: the evening of the warm rain, "따뜻한 비가 그쳤다. 내일 아침 갈대밭이 시끄럽겠다".
- Tests: SpawnTests (outside the windows every bite as before, for every water, hour, depth, bait; spawning takes no crucian and changes nothing else; spent crucians feed harder; the spawn follows a warm rain, not before day 3, at least six days apart, within the first 30 days, with the evening sign). Pictures: Logs/holding/1222-0203-spawn (the splashing is small at 15 m; the reed stems are not drawn outside play).

## Thirty-sixth round: the old fish's spate, clues and return
- Wise: About(clock, away, spate): also at any hour when the brook is up (Spate.At >= 0.35) for an old fish of running water (OldTrout.Brook: the masu; the lake trout passes 0). Home(clock, released): a released old fish is away Back = 30 days; Grows = 1.12 times its weight each return. Clue flags Spooked, WrongHour, Lost, Returned.
- OldTrout (both old fish): saves released, hooked, kept, kg, clues and how many catches it has read. Outcome() reads Angler.Catches once the fish is out of the hands (the catch is written at landing and marked released only at the water): ours if kind and kg match after Hooked(); kept means gone for good (no lie, no notebook line); let go means away 30 days and 12 % heavier. Hooked and then slack with nothing landed: Lost. A fright: Spooked. A fly or lure within twice its reach while it does not feed (AnglerTackle.Come asks Tried): WrongHour. Seen rolling again after a release: Returned. OldTrout.Clues gives the notebook at most two of these lines, under the old line, on the kind's page.
- Float numbers: untouched; an old fish never takes a float (Takes), and Species.Choose is not involved.
- Tests: OldFishTests (without a spate every About as before, for still water and below the threshold; a spate feeds it at noon but not after a fright, and comes on some noons in forty days, not most; back after 30 days, a little heavier; clue bits distinct). HoldingCheck.OldFish walks the masu through a dry noon, a spate noon, a fright, a release, ten days, a month, a loss and a kept catch with the notebook lines at each step: all ok.

## Thirty-seventh round: caddis and hoppers apart, each with its hours
- Most of hand-gathered bait already existed (Forage: caddis under a brook stone, worms under a log, jumping hoppers in the meadow; Pouch, E to bait; Species.taste per Offer; the notebook's best bait). Only the missing part was built; no digging.
- Offer: Insect is now Caddis (same column 3), and Hopper is new at the end; a hopper reads the caddis column of the taste tables (Species.Taste), so no table changed. AnglerTackle.Offered maps Food.Caddis and Food.Hopper apart.
- BaitHours (Fishing): a hopper is taken 1.6 times as readily from 14 to 20.5 h, 0.6 times from 21.5 to 8 h (none fall in at night and dawn); caddis 1.5 times on running water (Stream, Fall) from 18 to 22 h. In Species.Choose the raised chance never reaches certainty (at most 0.95 unless it was already higher); every other bait, place and hour as before.
- Notebook: on a kind's page, two or more of it on hoppers in their hours, or on caddis at dusk, give a line ("메뚜기는 오후 늦게부터 저녁까지 잘 먹었다…", "해 질 녘 개울에서는 날도래에 잘 물었다…"); float and ledger both count.
- Tests: BaitHoursTests (the old Choose copied word for word: worm, plain, dough, small fish, fly and lure give the same fish, weight and strength with the same dice everywhere; caddis outside its hours and hoppers from 8 to 14 as the old insect; in their hours more trout on hoppers, fewer at night; the caddis factor only on running water at dusk). SpeciesTests.EveryEntryIsWhole now expects one column fewer than Offer has.
- In the brook the masu is the only fish and takes whatever it is offered, so there the caddis hour changes nothing that can be counted; it shows where the masu shares the water.

## Thirty-eighth round: the moon's phases
- Moon (Weather assembly): Age and Lit off the clock alone, a 29.53-day month, half lit and waxing at 20:00 on the first evening (as the game always looked). Its place in the sky is unchanged (Day: south at 21:00 every night, its path on the lake around midnight). Light(lit) = 0.15 + 1.7 lit: 1 at the half, 0.15 at the new, 1.85 at the full; Day multiplies the moon's lux by it.
- Moon.Off(lit): 0 within Calm = 0.05 of half (a night or so either side of each half moon), out to -0.5 at new and 0.5 at full. Moonlit (Fishing): a nocturnal kind (Species.nocturnal: the catfish) has its chance times 1 - 0.9 Off at night (20.5 to 4.5 h): 1.45 at the new moon, 0.55 at the full, raised chances capped as BaitHours does; Holding: fish in the shallows take fright at a walker 1 + 0.6 Off times as quickly by night. Both exactly 1 near the half and by day.
- Signs: Rings.Omens says "오늘 밤은 그믐이다…" or "오늘 밤은 보름이다…" once per month between 18:30 and 22:00 (Moon.Named: lit below 0.06 or above 0.94). The catfish page: two or more caught on dark nights (lit < 0.3), more than twice those on bright ones: "달 없는 어두운 밤에 잘 물었다. 보름 무렵에는 뜸했다."
- The moon's shape: DayBuilder.Phases sets the moon light's celestial body to HDRP's manual shading (CelestialBodyShadingSource.Manual, sunIntensity 18000 so the full disc is about as bright as the emitted one was), and Day sets moonPhase = 1 - Age / Month (HDRP: 0 new, 0.5 full; backwards so a waxing moon is lit on its right). The lake mirrors the shape. Pictures: Logs/reading/moon-04 (sky, lit 0, 0.26, 0.51, 0.76, 1), moon-05 (the lake at lit 0, 0.51, 1); moon-03 is the trial of HDRP's direction. The scene needs WorldBuilder.Build (DayBuilder) for the manual shading; until then the disc stays full.
- Tests: MoonTests (the first evening is half; the month reaches new and full; factors exactly 1 near the half and by day; every bite at the half-moon nights and at all daytime hours as with no moon, same dice; catfish more on dark nights, fewer at the full). SpawnTests skips the moon's nights.

## Thirty-ninth round: the eel on rainy nights in the brook
- Logic (f826e8f): Species "뱀장어" (Species.Eel), last in the table so asked first. One haunt: Stream or Fall, 20.5 to 4.5 h, deeper than 0.35 m, Haunt.ledger (only a bait on the bed: Spot.ledger, set by Angler.Here from Sim.Ledger) and Haunt.spate 0.3 (Spot.spate = Spate.At on running water, 0 elsewhere). Where the haunt does not fit no die is thrown for it, so under a float, and on the bed anywhere else, every bite is what it was. Nature.Eel: long mouthing (2 to 5 plucks), a slow draw-away (keeps 5 to 8 s, seen on the laid rod and the bell through the existing ledger tip and Bell), bores down and holds (hugs, level 0.5), tires slowly (26), writhes in the hand (wriggle 1.6); a hint at landing that it slips ("미끈거려 손에서 자꾸 빠져나간다…"). Flavour: rich and sweet, oily 1. Tests: EelTests (float: every water, hour, depth, bait, spate, same dice with and without the eel; ledger outside the eel's water, hours or spate the same; on a risen brook at night the eel takes the worm on the bed, never under a float, in clear water or by day).
- Model (Tools/make_eel.py, Blender background, no scan): rings along +Y as make_fish.py lays the fish (head to -Y, back +Z, 1 m), an oval body flatter towards the tail, the fin fringe drawn out of the top from a third along and the bottom from halfway, round the tail, small breast fins; materials eel and eel_fins (fin faces); dark olive back, yellow-grey belly, small eye, faint lateral line; flat slimy normal, smoothness 0.88; bones head, jaw, spine_1..7, tail_1..2 weighted as make_fish.py weights them; LOD0..2 (9524, 3000, 800 triangles). No gill bones (Fish takes none). lengthAtKg 0.85 (SpeciesTests allows the eel up to 0.95). Pictures: Logs/body/fish-11-eel.jpg (swimming, BodyCheck.Eel), Logs/landing/80/close-11-eel.jpg (held, LandingCheck.CloseUp3). Needs WorldBuilder.Build for the prefab in the scene.
- Not seen: a whole ledger night on the brook in play (the bell, the slow pull, the fight).

## Fortieth round: the eel's skin
- The blotches came from noise across the body, and the seam from noise that did not meet itself where the picture wraps round (v 0 and 1, the right flank), in the colour and in the normal map. Now make_eel.py paints only by the angle round the body: near-black olive back, bronze flanks, yellowish belly, a 3 % unevenness along the body only, the lateral line at 5 %; the normal map is flat; smoothness 0.93, and BodyBuilder gives the eel's materials CoatMask 1. Before: Logs/old/eel (pictures and textures), Logs/landing/80/close-11-eel; after: Logs/landing/81/close-11-eel, Logs/body/fish-11-eel.
- Then the belly: a dull silver-grey (0.50, 0.50, 0.44) with a hint of yellow, olive-bronze flanks (0.17, 0.15, 0.07), the fin fringe only a shade darker (it read as a stripe down the belly). Logs/landing/83/close-11-eel.

## Forty-first round: the jagged ring of a released fish
- Cause: my own thirty-first round. The lake's rings went from 512 to 2048 texels and from 0.055 to 0.09 x force high, so that rises read at 10 to 25 m. A released fish's ring (reach 1.7, force 0.99) is then 9 cm high while its ripples, 3.6 to the radius, are only some 7 to 15 cm apart: at 512 that steepness was blurred away, at 2048 it reaches the water's mesh, whose vertices near the camera are far coarser than the ripples, and the surface folds into long straight black zigzags (release-02 of 21 December has the soft old ring, release-03 the folds). Whether shallow water adds to it was not checked: the cap removes the folds at the shore, where they were seen.
- Fix, Rings.Shape only: within 6 m of the eye no wave of a ring stands steeper than slope 1 (height at most wavelength / 2 pi), blending back to the full height from 6 to 12 m. Timing, number and reach of rings unchanged; from 12 m on exactly as before, so rises read from afar as they did. No GPU cost: one distance per live ring per frame.
- Check: ReadingCheck.RingNear (kneeling 1.5 m from a release ring at 0.3 and 0.8 s). Before: Logs/reading/16; after: Logs/reading/20 (slope 1; 17 is the trial at 0.6, too faint, 19 at 1.5, a black band again). Far: Logs/reading/21 (noon, 10 and 25 m) against Logs/reading/10.
- Then the rim (integrate 3ed493e, built game release-04: a thin black kinked line along the far edge). Two things my limit left out: a released fish leaves two rings at the same spot (Angler: one as it touches the water, Ripple 0.9 / 0.4, then the kick's, 1.7 / 0.99), whose slopes add; and the outermost wave is the steepest, being the highest and closed off by the ring's edge within a sixth of the radius (about a third steeper again). Now the limit near the eye is divided by 1.3 and by the number of live rings overlapping this one. The editor did not show the black line itself, neither before nor after (it is a built-game picture, at another light); ReadingCheck.RingNear now also lays the two release rings under the kneeling eye and looks at them at 1.3 and 2 s. Pictures: Logs/reading/23 (before), 24 (after), far 25.

## Forty-second round: each kind swims its own way, and opens its mouth on the take
- Fish.Gait (by Fish.kind, which BodyBuilder now sets to the model's name; an older prefab is known by its name): waves down the body, swing at head and tail, how it grows, beat against a trout, glide between beats. Eel: one and a half waves, the whole body like a snake, slower beats. Catfish: long slow broad swings. Carp and crucian: short beats and long glides. Minnow and smelt: quick beats, darts and glides. Mandarin: stiff body, the tail alone, long stillness. Taimen: unhurried. Trout, char, masu, lenok as before. A fighting fish never glides; the fight's strength, speed and the sim are untouched (drawing only).
- Fish.Take(): the mouth flies open and shuts within 0.45 s, the head lifting a little; Angler calls it once when the sim's fish goes to Taking (Angler: one bool, tookShown).
- Pictures: BodyCheck.Gaits, six kinds from above at two moments, Logs/body/gaits-1.jpg and gaits-2.jpg (small at this distance; the eel's S shows, the mandarin stays straight).
- In the hand (Fish.Hang): each kind flaps at its own beat (gait.beat: a minnow fast, a catfish slow); the eel does not flap in bursts but writhes on and on, its waves running all along it (7 rad down the body, a little stronger), fading with Life. The bends are sideways, towards and away from a viewer who sees the flank, so a still picture (Logs/landing/84/close-11-eel.jpg) hardly shows them.

## Forty-third round: crucians and carp tailing in the shallows
- Holding.Tailing (Nose habit, grubbing head down) where the water is hardly deeper than the fish is long (depth < 0.95 length + 8 cm): it goes steeply head down to the bed so the tail stands up, and every 0.5 to 1.1 s a little ring (0.3 to 0.5 m, force 0.3) spreads from where the tail is; hint "얕은 곳에서 꼬리가 물 밖으로 들락거리면 바닥을 뒤지는 붕어나 잉어다…". A sign told apart from a trout's nymphing flash (Current) and the cruisers' grubbing flash. HoldingCheck.Tailing (crucians in 35 cm off the camp's shore, 7:00): Logs/holding/1222-1132-tailing (from the bank the ring shows; close by the fish itself is a thin dark upright shape under the morning glare, the tail barely reaching the top).
- Hooked (fight above 0.25), each about its own length (Fish.Gait spin and rolls, drawing only): the eel spins in bursts (520 degrees a second at the height of one) to throw the hook, the catfish rolls heavily to and fro (75 degrees), carp and crucian turn their flanks (35); trout and the rest keep their headshakes. The roll is applied over whatever turned the fish (Rest, Holding), removed again next frame, and reset when it is lifted out. Flash counts the flank turned up by a roll too. Logs/body/fish-3-catfish.jpg (rolled, its back to the camera).
- Signs.Lake: when no other sign showed (so the others come as often as before), on a night when the catfish is out in the shallows, with a chance of 0.35 times Moonlit.Bite (more on dark nights), a catfish gulps at the top 5 to 22 m off in 0.6 to 1.6 m of water: a heavy ring (1.5 m, 0.7) and a second smaller one, no spray, the rise sound at 0.55; hint "밤 얕은 곳에서 묵직하게 꿀럭이는 소리는 사냥하는 메기다…". Not pictured (night).
- Fish.Veil(hidden, brown): in running water that is up and coloured (Spate.At; Holding's Coloured, the Angler's hooked fish when InStream) a fish fades into brown (0.13, 0.09, 0.045) instead of the clear water's green. Not pictured.
- Under a float (and on the ledger) the chosen fish is drawn from the moment it comes to the bait (Approaching, Nibbling) and as it leaves (Leaving), not only from the take: where Glimpse lets it be seen (clear, shallow, the sun right) a player can watch it nose in and pluck; each Nibble event half opens its mouth (Fish.Take(0.4)). Lures and flies keep their own chase drawing. Timing and the sim are untouched. LandingCheck.Nibble: at the usual 21 m and 0.84 m deep it is, rightly, not to be seen (Logs/landing/89); a shallow clear-water picture is still owed.
- Gait.gape and flare (times a trout's): the take's snap is a gulf for the mandarin (1.5), wide for the catfish (1.3) and taimen, small and sucking for carp and crucian (0.6), little for minnow and smelt; in the hand the mandarin lifts its gill covers wide (1.7), the eel none. Logs/landing/90/close-06-mandarin.jpg (one moment; the covers' lift comes and goes with its breath).
- Fish.Shaking (the fight's headshake bursts, trout-like kinds only; the eel spins and the catfish rolls instead) and Angler.Cut: a hooked fish at the top (within 15 cm) shaking hard throws a few drops every 0.22 s (Rings.Spray 2, heft by its weight). Not pictured.
- Fish leans into quick turns (bank up to 22 degrees, 0.09 times the turn rate in degrees a second; positive roll about +z puts the right side down, as a right turn wants). Cleared when lifted out. Not pictured.
- Wary.Sight takes moonlight by night (Holding: 0.1 x Moon.Light(lit) x the sky's sun share, so cloud hides it): a full moon shows a fish in clear shallow water faintly, a lamp far better; by day nothing changes, and with no moon (default 0) every call is as before. MoonTests.AFullMoonShowsAShallowFishFaintlyAndALampBetter.

## Forty-fourth round: the eel in the hand
- The pole in Logs/landing/84 was LandingCheck.CloseUp's camera, which moves 35 % of the way to the fish: closer than the player's eye. LandingCheck.HoldStrips now shows the hand from the player's own eye as a sheet of 8 frames over 2 s (eel, trout, carp, minnow). Before: Logs/landing/91/hold-eel.jpg (hanging nearly straight, bending towards and away from the eye, so unseen); after: Logs/landing/93/hold-eel.jpg.
- Fish.Hang: an eel turns its back, not its flank, to the viewer, so its side-to-side curves are seen; it writhes harder (17 degrees a bone) and its rear half hooks up towards the wrist, one way then slowly the other (14 to 26 degrees a bone). Hang(..., byNeck: true) puts the grip behind the head, not the snout, at the hand. Fish.Neck (Pose: the root of spine_1, forward towards the snout, up the back) and Fish.NeckThick (an eel's half thickness about Length x 0.024, others x 0.06) are for `hands`, who makes the grip and decides where Angler holds it.
- Tailing made true (the hint spoke of a tail out of the water): where the water is less than 0.85 of the fish's length deep, it stands up now and then for 1.2 to 2.2 s steep enough (asin((depth + 12 cm) / length), swaying) that the tail fin and a little of the tail stand clear, then lies at 45 degrees again; rings come oftener while it is up, and the hint is given only when a tail is up in view. Its pose no longer fights the Nose habit's own (Tailing returns whether it took the pose). HoldingCheck.Tailing: 22 cm of water off the camp shore, from 10 m at the player's eye, sheets of 8 frames 0.35 s apart at 7:00 and 19:00: Logs/holding/1222-1256-tailing (a small dark tail above the rings in most frames, both hours; at 1920 wide it is some 6 pixels: the size a real one is from there).

## Forty-fifth round: the fish at the bait, exactly one
- HoldingCheck.Nosing: noon, from the bank, a sheet of 8 frames 0.45 s apart from the moment a fish comes to the float, counting the fish bodies within 1.5 m of the hook in each frame; once a crucian Holding showed before (Meet), once one the angler sends unseen (Send).
- Meet (Logs/holding/1222-1323-nosing/nosing-meet.jpg): one fish all through coming and plucking (Holding draws it, angler.Shown). Send: my 0354063 drew the sent fish from its approach, but where float fish bite (crucians in weed from 0.6 m by day, everything else from 1.6 m; casts 10 to 15 m out) it cannot be seen at all (nosing-send.jpg there and in 1222-1332), so that part is taken out again: an unseen fish is drawn from the take, as before 0354063, and the Nibble mouth with it. Smelt (Holding.Nip) set angler.Shown too, or the shoal's smelt and the angler's would have been two.
- The eel's faces pointed inwards (make_eel.py built them ring by ring the wrong way round; a check in Blender found 86 of 4790 pointing out): what was drawn was the inside of the far wall, lit from behind, so at night a flat black shape. make_eel.py now has bmesh recalc_face_normals; all LODs point out. Night: Logs/landing/94/hold-eel-night.jpg (LandingCheck.HoldStripsNight, 22:30): a moonlit sheen along the body; day: Logs/landing/95/hold-eel.jpg. The old fbx is in Logs/old/eel/eel-inward.fbx.

## Fish art: where it stopped (2026-12-25, branch fish-art-1223; how the fish are made is in ART.md)
Open, first things first:
- Carp, gill cover: hanging upright at clear noon a bluish white thread lies along the cover's rear edge for the first 0.4 s, and lifted the cover shows a jagged inner edge (Logs/landing/286, `LandingCheck.Crawl`). Tried and taken back: no mirror and no glints in FishSkin.hlsl for the lining's place in the picture (uv.x > .936, uv.y < .39): the thread stayed. Not looked into: the hem that make_gills.py lays over the body at the cover's end.
- Head and gill cover have only small highlights round nostril and eye, no broad soft gloss. Not yet photographed with the sun straight on the head.
- Cherry salmon: a rounded rim still shows where the body ends before the tail. Crucian: a small dark piece above the gill cover, from make_gills.py too.
- No blind judgement since the last change of gloss and pictures. All twelve kinds, against photographs.
- Minnow and smelt under water: their half clear fins are drawn at 0.6 of their colour (`glassy` in Fish.cs). In Logs/hands/05 pale grey instead of white, still small loose pieces. `FreedTiny` needs a newly built scene (FoamLane).
- The whitish patch over a fish at the water's edge (Logs/landing/271, 272): shore takes it, from code and pictures, for the foam strip, which LandingCheck does not run, so it is drawn at its densest. To do in LandingCheck: call FoamLane's OnEnable at the end of `Open` and `lane.Tick(1 / 60f)` after `angler.Tick` in `Step`, wait 0.5 s after kneeling, photograph again. If the patch stays, tell shore.
- `LandingCheck.RoastA`: its row "done" is grey while the stick in the game is brown; not looked into.
To know:
- Baking a fish anew can move the places in its picture (the catfish's did): fbx, pictures, prefab, _still and _bones are committed together.
- The film's waves do not flicker at 1440p: fading them by the size of a dot changed no count and only widened the white band. Do not try again.

### 2026-12-28: gill cover, nape, tail root, lips
- One cause for the white thread and jagged edge of the gill cover, the white and blue lips and part of the masu's tail rim: skin and lining (or the two faces of a sharp edge) shared points, so the shading turned inwards on the skin side. It was not the hem. They have points of their own now (`crease` in fish_slits.py, `edged` in make_fish.py). Skin that is folded inwards by code always needs this.
- The dark flake on the crucian's nape was the hem of make_gills.py: it pushed the skin beyond the end of the slit too, and three triangles folded over.
- Tail root: the end of the body follows the middle of the fin and lies .8 mm (on 1 m) over it; its shade and gloss reach the fin's by `SEAM`. Letting it dip into the fin instead gave splinters.
- `settle` at .5 for all kinds halves the line of the char's mouth: only the crucian has it.
- BodyBuilder.Keep now saves `_still` and `_bones`; before, a LandingCheck run changed them in memory only.
- LandingCheck.Heads (list Logs/landing/art-head.txt): heads with the sun from three sides. LandingCheck runs FoamLane now.

### 2026-12-28, second half: gloss, carp's mouth, whitish patch
- White field on the back in the sun: the waves of the film (FishSkin.hlsl) bent only what the sky mirrors, not the sun. `_Ripple` .9 bends the skin's normal too; with `_NormalScale` 2.4, `_SmoothnessRemapMax` 1.06, `_Glints` .12 the sun breaks up by scales (BodyBuilder, all but eel and catfish). Under cloud and at dusk not duller.
- The crucian's scan has no scales on the shoulder: drawn like tiles by `shingled` in make_fish.py, relief and a thin dark edge; `_NormalScale` 1.6 there.
- Carp's mouth: the scan's lips are rolled in, cut as they were their edge ran in steps, and `fleshy` pushed the lining out over the lower lip and through the chin. Lips ironed before the cut (6 rounds, more takes their fullness), pushed straight outwards at the edge, lining left alone. Look at a mouth with the lining coloured by ring before guessing.
- Trying values: LandingCheck.Gloss and GlossGrey, one picture a line of Logs/landing/gloss.txt (`name _Property=value ...`), kinds in art-gloss.txt.
- The whitish patch at the water's edge was the foam strip not being run in LandingCheck: gone in the poses of 271 and 272 (306, 307). Closed.
- `_still` and `_bones` are only written by a roast run (LandingCheck.RoastA or RoastB) or the world build: after baking run one, then commit.

## 12-28 night: scales laid anew, hook in the mouth, second blind verdict
- `TILED` in Tools/make_fish.py lays regular rows of scales (crucian 30 along the side line, carp 37, minnow 44, smelt 58) and smooths the scan's own marks away under them. Relief over .6 with `_NormalScale` 2.4 breaks into dark ticks under cloud on crucian and minnow; the carp bears 1.
- `_Waves` in FishSkin: height of the film's waves. The catfish's "scales" were these waves, its chrome a too broad gleam: now smooth, `_Glints` 0.
- `_Glints` .3 under cloud was foil: .12 stays.
- Angler.ToMouth: in the hand the hook's bend sits inside the mouth, smaller for fish under 25 cm. The hook's origin is its eye, the bend 12 mm behind it.
- Blind verdict: every kind is still told from a photograph. Open: gill cover's rear edge a drawn slit (mandarin, taimen, lenok), fins like fur (crucian, lenok, char), dull under cloud.
- The fire scene needs about 12 GB: one fish a run.

## 12-29: a grey sky on wet skin, eyes
- Measured on photographs under cloud: flank as dark and as saturated as ours; the back is .9 to 3 times as bright as the flank, ours was .3 to .7. So `_Veil` (.2, the shader's default, one value for all) puts a band of sky where the film looks straight up, times `_Overcast`: noon and night are untouched. .4 was snow; a band from r.y .55 covered the whole back.
- `SCANNED`: the eyes of char (.0155), trout, lenok are smaller than the scan's, what was left of its ring is skin. Char's eye was 20 % of the head's length, photographs have 13 to 18.
- The eel does not share the catfish's fault: with the catfish's values it got scales. It looks dry because it hangs upright and mirrors dark shore.
- Remains, left on purpose: gill cover's rear edge a drawn slit; lips thin; fin rays like fur; the char's and trout's eyes sit too near the snout (24 % of the head, photographs 30 to 43): `LONG` could move them.

## 12-29, evening: waves of the film no wider than a scale
- The lumps on the crucian's shoulder were the waves of the film, 5.7 mm of a fish one metre long and as high as the scales' own relief. `_WaveSize` .5 and `_Waves` .6 for all but eel and catfish, `_NormalScale` 3.2 for crucian and carp: the light now runs along the scales' edges, by sun, cloud and evening.
- Under cloud (`_Overcast`) the even mirror and the coat are taken back, and the band of sky (`_Veil` .15) takes the colour and the marks of the skin. Terms are times grey: noon and night untouched.
- `RackBuilder.Dried` threw in every LandingCheck run in a world older than the fish rack; it now makes the mesh it misses.

## 12-29, night: the eyes
- Photographs of every kind agree: pupil .42 to .52 of the iris, a thin bright ring close round it, iris bright metal below and dusky above, a dark outer rim. The scans' own were dead, ours were dark and matt with a pupil of .6: a toy. `IRIS` holds now each kind's own two colours; `look` paints them, `gleam` makes the iris half a mirror and the painted light point small.
- Crucian: eye .0222 to .0195, the rest of the scan's ring is skin (`SCANNED`); belly and lower flank lighter and more silver (`TONE`, the hue by height).
- Only the crucian was baked anew (its UVs moved, so fbx, pictures, _still, _bones, prefab and make_dryfish.py go together). The other eleven had only the eye's place in _d, _n, _m painted by the same functions; a new bake gives the same.

## 12-29, late: gill cover, back fin and head of carp and crucian
- `covered`: head and cover smoothed (the scans had dried spots and pits), a little silver and more gloss; behind the cover a pale thin rim, its shadow, a strip of rosy skin; `behind` gives the line make_gills.py cuts along. Scales now begin right behind the cover, on the nape too, instead of at a fixed length.
- The teeth on the scales' rims were steps of the picture: `finer` takes `shingled` at four spots a point.
- Back fin of both: rays drawn (`dense` 1.25), not the scan's scratches; pale grey olive skin that lets light through.
- Every kind with an eye above .01: a dark soft fold painted round the ball. Dusk of masu's and mandarin's iris lighter.
- Baked anew: carp, crucian, masu, mandarin, trout, lenok, char, taimen; the last bakes of masu, lenok, char, taimen moved points and UVs a little, so all their files and make_dryfish.py go together.

## 12-29, last round: flashing scales, plates, barbels, the mandarin's gap
- Carp and crucian: relief 2.5 and 2.8 (was 3.2), uneven by scale, flatter to belly and tail; each scale's own `tone` makes a few of the flank mirrors (R and B of the mask), the quiet ones lose gloss; `_Glints` .07.
- `covered`: cheek, front cover and gill cover as three plates with a fine line, brass and faint rays on the last. `rimmed` gives the pale rim and shadow, also to mandarin, trout, lenok.
- Carp's barbels were there, thin, skin coloured and flat on the cheek: now longer, thicker, orange, without silver. Belly, hind and lower tail fin towards orange.
- Mandarin: the cover parts from the body no higher than `TOP` (make_gills.py) and flares 1.2 instead of 1.7 (Fish.cs); up on the shoulder the gap was a black cut. `FLAP` moved to fish_slits.py.
- White sheets in the shore tree come back whenever Assets/World is restored to what git holds: build the world after a restore.

## 12-30: eyes, the cherry salmon, pools of gloss (against new photographs, all twelve kinds in the hand by day)
- The oddest thing of each before: carp its barbels, crucian, mandarin, trout, lenok, char and smelt the eye (pale even iris, small pupil, painted light point, thick black fold), masu no gill cover, clouds for parr marks and an eye a third too large, taimen grit on the back, catfish too green, minnow a white crescent under the eye and blotches on the head, eel dry.
- `IRIS`: pupil .50 to .62, iris dusky, bright ring thin; the painted light point is gone (the sun makes its own); the fold round the ball is half as wide. The masu's eye .0220 to .0168.
- `parr`: nine upright ovals and small round marks for the masu, its tail olive grey instead of dark red; `covered` gives it a head with plates.
- Hem of the gill cover: no metal there (it mirrored the sky as a pale green thread), pale rim .16 instead of .26. On the carp a short pale piece is left at the very bottom.
- Gloss: `_Waves` .4 and `_WaveSize` 1.6 for small scales (pools), .3 and .5 for carp and crucian; finer and higher it was grit. Chosen from four values side by side, at clear noon only.
- A new bake may only put the points in another order: for the masu places and picture places were the same to 1e-4. Then new pictures fit the old fbx; _still and _bones belong to the fbx they were made from.
- LandingCheck.Gloss writes _still and _bones too: no roast run after a bake.
- The masu's tail root was mended once more after the last Unity run: seen in Blender only.
- Oddest now: catfish too green and even; minnow's and masu's eye in a flat pale disc; back fins of lenok and masu like fur, dark red.

## 12-30, second round: catfish, taimen, back fins, eyes in other light
- Catfish: dark olive brown, marbled (`cloud` and a coarser `ripple`), pale belly with a torn edge. In the game's sun it comes out nearer black than in Blender: the marbling shows only low on the flank. Lighter flank next, not darker.
- Taimen: photographs outside spawning show grey olive back and silver grey flank, red only on tail, hind and belly fins. The violet pink is gone; a faint breath is left before the tail.
- Pale disc round the eye (`SCANNED`): the skin there is now the blurred skin from both sides times the scan's own light and dark, not one median colour.
- Back fins of masu and lenok (and the masu's hind fin): drawn rays with clear dusky skin between, no fringe. The scan's colour is covered at .92.
- Masu's tail root: the scaly stump no longer ends in a dark line; by the fire its round edge can still be made out.
- `LandingCheck.LightsA` (masu and carp under cloud and at 19:00) and `LightsB` (four kinds side by side at noon, masu twice 0.1 s apart and carp by the fire), four 1440p pictures each. `Fish.Carry` turns a fish only bit by bit: set its rotation first when placing one for a picture.
- Eyes: under cloud and at 19:00 the ball mirrors the sky. By the fire the masu's pupil has no point of light at all, the carp's a small one.
- The code would also change char, trout and crucian by a hair (char 24 triangles more), so their old files stay.

## 12-30, third round: drops, the catfish's flank, the masu's eye by the fire
- White balls by the fire: drops off the fish (Rings.Drip) as the SAVED scene of this checkout has them, small spheres of an opaque white material (wild_drop). WildlifeBuilder.Spray has long made them streaks with Spray.shader; a built world has no balls. In a picture tool call `NewSpray()` and simulate the spray each step, or they hang still.
- Spray.shader: within 1.5 m of the eye a drop is clear, with a slightly darker rim and one bright point; beyond 3 m it is as it was, so that splashes are no fainter. The fire's point has an upper bound: unbounded, each drop was a candle flame. That bound, the softer rim and the change with distance came after the last Unity run: not seen.
- Catfish: flank (.33,.31,.23), finer and softer marbling; in the noon sun it now shows over the whole side.
- The masu's eye has no point of light by the fire because its own body stands between: the fire of `Hearth` reached 0 of 193 points of the eye, and the nearest place on it leaned 18 degrees off; on the carp 167 of 167, and 3 degrees. A rounder cornea in the normal map changed nothing and was taken out. Nothing was added: a point there would be false.
- The dry fish of masu and lenok were made before their last bake in the second round; made anew.
- `LandingCheck.Drops` took the place of `LightsA` and `LightsB`.
- Fourth round: the last Spray.shader went through Unity without error or warning, and spray 3.5 m off is there (70 drops, 15 of foam). The drops before the eye were in none of three pictures (nor in 05/fire-drops.jpg with the shader before it), so their bounded point and paler rim are still NOT seen. Each time they were thrown right after `spray.Clear()` and carried on by `Step`; where they showed (05/fire-masu, 06/noon-masu) older drops were still in the air. Cause not found: `Drops` now logs how many are in the picture before each shot.

## White water where a fish breaks the surface (2026-12-30)
- **The world must be built anew**: `WildlifeBuilder.Spray` now makes two children, "Foam" (lace flat on the water) and "Sheets" (torn water thrown up). In a world built before, there are no sheets and Rings' lace is shown by the old face-on blots.
- Seen in photographs (carp spawning, a leaping salmon on dark water, a trout in white water; Wikimedia Commons, outside the repo): the sheet thrown up is clear and has the colour of the water, white only in torn edges and at the foot; what stays is grey-white threads round holes. Of the films only one showed the surface, and none a fish breaking it.
- One material `foam` for both. The particle's colour carries data: red lies flat or not, green and blue the pattern, alpha 1 to 0 the age that eats the lace away. Flat patches are drawn 10 cm nearer along the line of sight, or the waves cut them.
- Quads across the line of sight, reckoned: a fish of 2.5 kg at most 0.82 m2 at once (cotton balls 0.78), one of 0.3 kg about 0.14 (was 0.03); over its 2 s 1.1 m2 s for the large fish (was 0.24).
- `EvaluateAmbientProbe` comes without `_IndirectDiffuseLightingMultiplier`: left out, foam was darker than the water at dusk and by night.
- Seen (LandingCheck.Foam, Logs/landing/10): 2.5 kg at noon, 19:00 and 21:30. By night it is paler than the water and below the foam on the shore; at dusk paler than the dark water, darker than the sky mirrored in it, and a little violet. At noon it is nearly gone at 1.2 s.
- A lure falling in, seen whole at 1080p 0.2 s after (Logs/landing/12, no shader error). Thin sheets vanish far off, and sheets thrown apart were two tufts like a pair of eyes. So from 10 m on they are larger, stand longer and lie close together (`tall`, `loose` in Rings.Spray) and are closed from 14 m on: one plume, about 30 cm high at 15 m and 35 at 25 m, thrown no faster than near by. At noon it is found at once at both. By night it is seen with its ring; at dusk the plume is grey and faint and the ring shows the place; in the rain, on pale water, only the dark ring does.
- Reckoned in Python with the same formulas: now and then (2 of 20 at 25 m, up to 7 of 20 at 15 m) a scrap comes off the plume. A fish of 2.5 kg 25 m off throws 55 cm; its sheets cover 0.96 m2 above the water, 0.06 % of the picture at 1440p (at 3.5 m 0.48 m2, 1.7 %).
- The colour of the sky in foam and drops is half grey, against the violet at dusk: the plume there is now nearly neutral.
- Not seen either: foam on running water, by the fire (it takes no firelight).
- Outside play mode a particle system that has come to its end takes no particles from Emit: `Wake()` in `LandingCheck.Foam`. That is probably why the drops before the eye were never in the pictures of `LandingCheck.Drops`, which still lacks it.

## The torn end of the dried fish in the hand (2026-12-30)
- `TornFish.Tear` (Nibbling calls it at each bite) cuts the skin through its triangles along a wavy line and fills it: a dark line under the edge, a plug of flesh reaching 7 mm back into the skin, 96 flat shreds, bent once, blunt, one to seven together. 600 triangles, one renderer, in the hand only. Material `camp_dryflesh` (both sides): the cooked white steak's picture tinted, the dried trout's normal map; no new picture.
- The flesh is a child "flesh" of `dried_fish.prefab` (RackBuilder.Dried). A world built before this has none: there the skin is drawn in to a ragged end as before (Nibbling.Tear).
- A fin the cut goes through is dropped whole: cut bits of it hung in the air. The plug narrows backwards: at 0.94 of the outline it came through the skin towards the tail. Needles looked like thorns, shreds 1 mm wide like wood shavings; 0.4 to 0.9 mm is right.
- Seen in LandingCheck.Bites, day after 1, 2 and 3 bites and night beside the lantern (Logs/landing/15). The hand there keeps the rod's grip, not the pinch: that is the check, not the game's hand.
