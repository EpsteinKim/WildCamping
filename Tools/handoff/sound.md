# Sound: handoff

Branch worktree-agent-a61bcec8dfa2391e2, on integrate e020e7b. Nobody has listened to any of it: everything here is measured.

## What can be seen or touched, and what it sounded like at e020e7b
Read from the code, not from play. ok: has its own sound or one that suits it. borrowed: plays the sound of something else. none: silent.

### Fishing
| Event or place | Was | Verdict | Now |
|---|---|---|---|
| Float: cast, splash, plucks, take, slack, strike | Fishing/cast, plop, nibble, take, slack, thrash | ok, kept | same files; take, landing and thrash a little lower for a heavy fish, higher for a small one |
| Reel winding, float and lure rod | Fishing/reel, a loop of 1 s | ok, seam every second | same clicks over 5 s |
| Drag slipping | Fishing/drag by line speed only, 1 s | ok, says nothing of the pull | same clicks over 5 s; louder and quicker the faster the fish takes line, never even. The drag gives at one load, so speed is how hard it pulls |
| Line under load | Fishing/strain from 4 N to the breaking load, so the same cue at 5 N and at 19 N | no warning of its own before it breaks | strain kept; from two thirds of the way to breaking a thin whistle on top (Fishing/hum) |
| Line breaks | Fishing/snap, one take | always the same | three takes |
| Fly line thrown back and forth | one Fishing/cast per stroke | borrowed: a float's whip, no line running through the air between | Fishing/line_air, as loud, as high and where the quickest of the line flies (FishingSounds.FlyLineInTheAir), and a rod stroke for each throw |
| Tug when the line is straight behind | Fishing/slack, as for stripping | borrowed, and the same as another cue | Fishing/tug, a soft knock in the hand |
| Hand strips fly line | Fishing/slack | borrowed | Fishing/strip |
| Fly reel in a fight | the spinning reel | borrowed: it is drawn as a fly reel | click and pawl: flyreel, flyrun |
| Fly comes down | Fishing/nibble | borrowed: it is the float's bite | Fishing/flydown, next to nothing |
| Fly lifted off the water | none | none | Fishing/pickup, by how much line lay there |
| Fish takes the fly | Fishing/take for 80 g and for 4 kg | borrowed, no size | pop, sip or roll by weight, with a turn under it |
| Line strokes a branch | Fishing/cast at 0.6 pitch | borrowed | Water/reed, low |
| Spoon and wooden minnow enter the water | Fishing/plop | borrowed: both are the float | Fishing/spoon (flat, bright), Fishing/minnow (a plop on wood) |
| Spoon or minnow at work in the rod | none | none | Fishing/throb, 9 beats a second, quicker and softer for the minnow; stops when the lure stops |
| Fish bumps or takes the lure | Fishing/nibble | borrowed: a bubble for a knock in the rod | Fishing/knock, heavier for the take (new TackleSound.Take) |
| Lure hangs fast, is shaken, comes free | Fishing/slack | borrowed, the same for all three | snag, shake, free; in weeds a tear as well |
| Rod changed, lure tied on | Fishing/slack | borrowed | Fishing/gear, real gear clicks |
| Bait put on the hook | none | none | Fishing/bait, two pushes, very quiet |
| Bait animals found, stone turned | leaves, wood, water of the steps | borrowed, suits | unchanged |
| Hooked, thrashing, thrown hook, leap, fall back | thrash, plop, the same for every weight | no size | under 120 g patter, over 1.2 kg slap, between them as before |
| A large fish tired out at the bank | none between its runs | none | over 0.7 kg within 6 m: beats of the tail in twos and threes, fewer as it tires (FishingSounds.AtTheBank) |
| Landed | Fishing/land | no size | louder and lower with weight |
| Fish in the hand or the arms | none | none | NOT MADE; Landed covers the first 2.4 s |
| Let go | nibble going in, plop going off | borrowed | Rise/dip going in, bolt and burst or patter going off; the old char and the taimen leave in silence |
| Rise: sip, pop, back, roll, splash, slap | Fishing/nibble for all, only louder | borrowed: every rise sounds like a bite at the float | six sounds (Rise/), chosen by loudness, see Merging |
| Smelt and crucians at the surface | none | none, rings only | Rise/dimple, only close by |
| Seen fish bolting | nibble at 1.5 pitch | borrowed | Rise/bolt; fry and shoals patter |

### Places
| Place | Was | Verdict | Now |
|---|---|---|---|
| Lake shore, wind in trees and on heights, birds, owl, loon, crickets | Ambience | ok | unchanged |
| Fall, behind the fall, from afar | Stream/roar, cave, rumble | ok | unchanged |
| Brook | trickle on the nearest node, rush on the strongest step; both by `drop` | a glide sounds like a riffle: trickle never falls under 0.35 | trickle goes to broken water, Water/glide to the nearest smooth stretch; Waterside.Broken is the measure the builder draws by |
| Blocks in the glides | none | none | trickle small and near at each block over 35 cm, higher for a small one |
| Tarn | the lake's lapping at a fixed 0.8 whatever the wind, a rolling stone and echo | shares the lake; louder than the lake in a calm; the valley's crickets end below it | lapping by the wind of the moment (0.1 to 0.65); wind on the ridge on the side it comes from; open and high wind halved in the hollow |
| Reeds in the wind | none | none | Water/reeds at the two nearest beds, by gust and how thick they stand |
| Reeds at the legs and the hull | Steps/grass | borrowed: grass under a boot | Water/reed, real reed leaves |
| Lilies under the hull | none | none | a slide along the planks and a drop |
| Hot spring, bathing | Spring, plops, drips | ok | unchanged |
| Night | crickets, owl, loon | ok; nothing moves in the wood | trunks that rub when a gust moves them (Ambience/trunk), also by day |
| Hour before rain | wind rises by half, birds sing on | nothing of its own | birds fall silent one after another over three hours; the first heavy drops one by one in the last minute or so |
| Rain, dripping, thunder | Rain | ok | unchanged |
| Hour after rain | drip in the wood only; birds silent until the last drop | nothing returns | all birds at once (by day), single drops around the listener in the wood |
| Boat | Boat | ok | unchanged |
| Deer's alarm, moth at the lamp | said by the animals, played by nobody | none | NOT MADE |
| Camera | none | none, not in this round | NOT MADE |

### Hot stone
| Event | Was | Verdict | Now |
|---|---|---|---|
| Stone lifted, set down, pushed | Steps/rock, Steps/cliff | ok: stone on stone | unchanged |
| Piece laid on it | Fishing/land, a fish out of the water | borrowed: 2.4 s of splashing on a dry stone | Camp/lay |
| Cooking | Camp/sizzle, pitch by level | one sound for wet, fat and dry; the same bacon boils the kettle | three voices (StoneSounds): water boiling off, then fat, by heat, wetness, kind and weight; browned and quiet is when to turn |
| Turning | Steps/cliff | borrowed | a crackle as browned skin comes off, and the raw side hisses anew |
| Rain on the hot stone | the same bacon at 1.45 pitch | borrowed | Camp/dance |
| Cold stone in the rain | none | none: rain on stone is only heard on cliffs | Rain/stone, small, at the slab |

## Merging
- Needs one world build: new components (Waterside, FishWater on Ambience; StoneSounds from StoneBuilder) and clips. New files: Assets/Audio/Rise, Water and some in Fishing, Ambience, Rain, Camp. Fishing/snap became snap_0 to 2.
- Lines in files of others: Wildlife (enum: FishBolt, FishDimple), Holding.Scatter (says FishBolt), Signs (two FishDimple), Angler.Kilograms, AnglerTackle (FlyCast, TackleSound.Take in Took), Stream.Nearest (one factor), Tarn (loudness of the lapping), HotStone (its own sizzling taken out), StoneBuilder, ShallowsBuilder, RainBuilder, CampLifeBuilder.
- Risers.cs (worktree-agent-a37970846b364c4e6) tells each kind of rise by loudness only, and FishWater.Heard reads it back: Pop 0.15, Sip 0.2, Swirl 0.3, Roll 0.35, Splash 0.9. Only Back (0.2) comes out as a sip. After the merge put there, with the weight, which is better for all six: `FishWater.Say(FishWater.Mark.Swirl, o.at, kg, 0.5f)` for Back and Swirl, `Mark.Pop`, `Sip`, `Roll` (0.4 to 0.6), `FishWater.Crash(o.at, kg, 0.9f)` for Splash and Slap. Drop the six Say lines then.
- Snags.cs there calls Did(Snag) for a twitch and Did(Change) when the lure comes free; FishingSounds tells them apart by Sim.Stuck one frame earlier. A broken line at a hull or a snag plays Fishing/snap like any other.

## How it is made
- Tools/make_audio.py, groups tackle, rises, edges_of_water, weather, stone (and fishing again for the longer loops). Downloads go to Sources/water once.
- Where a fish does something to the water: FishWater.Say(mark, place, kilograms, loudness). Weight sets pitch (0.68 to 1.4) and how far it carries.

## State on 2026-12-17: stopped by the user, not finished
The table's "Now" says what the code does, not what was heard. One run of a built game (world built anew, `Tools/check_sound.sh -w -new`, Logs/sound/run-01: sound.txt and recordings). It compiles. The unit tests were not run. The recordings were not analysed beyond their level.

| Measured in the game | Result |
|---|---|
| Fly casting | 5 tugs in 5 back casts, 2 lifts off the water, 4 strips, nothing of the float's; the air moves from 2 m before to 8 m behind the angler, but falls nearly silent only 0.6 s in all: strokes may run into one another |
| Fly fight, 0.45 kg trout | landed at up to 7.0 N; fly reel and its drag play |
| Spoon, minnow | own splash, beat in the rod at 0.48 and 0.35, no drag while sinking |
| Large fish at 8 N, breaking at 19.9 N | strain at 0.24; hum and snap: see sound.txt |
| Stone | boiling 0.44 falls as it dries, fat takes over, boils anew after turning; drops dance at 0.60 |
| Level (rms dB) | shore -33.4, reeds -31.1, glide -31.8, riffle -30.1, tarn -32.7, wood -30.3, after rain -28.8, night wood -30.4 |
| Seams of the 14 new or longer loops | step at most 1.48 times the 99th percentile step (flyreel); bands within 4.1 dB of the rest (glide, lowest band) |

Two checks said WRONG, the same for spoon and minnow: snag 2, shake 0, free 0, gear 3. Cause not proven; likely the check sets Sim.Stuck without Angler's `freedFrom`, so that Angler frees the lure at once. Until shown otherwise, shake, free and tear count as not working.

## Left
1. **Every sound of FishWater was silent in the run** (marks, rises, slaps, patter, the thrashing of small and large fish, at the bank). The check switches off the Ambience object, and FishWater sits on it. In play that object stays on, so it should sound, but nobody has seen it do so. In SoundCheckNew disable the components Ambience and Waterside instead of the object, and run again.
2. The stages before-rain and first-drops were already in full rain (weather reaches a place earlier or later than the camp, Rain.Late), so the hush of the birds and the first drops are untested. RainSounds times the drops by the camp's clock and may be off by the same amount elsewhere. After-rain had drip 0: its single drops are untested too.
3. At the tarn the lapping plays at up to 0.99, more than Tarn.cs asks (0.65): the main lake's voice of the same clip is in that number; check which.
4. Night wood was as loud as the wood by day: look at what plays there.
5. Unit tests: `Tools/unity.sh TestRun.All "TESTS PASSED"`.
6. Not made: fish in the hand, deer's alarm, camera.
7. The old full check (`Tools/check_sound.sh` without -new) now stops after 170 s; set LIMIT=900 for it. Not run.

## A human has to listen, in this order
Fly casting from the camp's shore (rhythm, the tug); a rise at dusk with the eyes shut; a heavy fish near breaking; the hot stone from raw to brown; reeds and the brook's glides; the tarn.

## Leftovers, not in git
Builds/SoundCheck.app, Logs/sound/run-01, Sources/water, the regenerated Assets/World, Assets/Scenes, HDRPDefaultResources and Assets/Art/Fish/char_bones, char_still.
