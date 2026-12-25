# Sound: handoff

Branch worktree-agent-a61bcec8dfa2391e2, merged with integrate 38b927b on 2026-12-21. Nobody has listened to any of it: everything here is measured.

## 사용자가 귀로 들어 볼 세 순간
아무도 아직 듣지 않았다. 셋 다 소리를 듣고 손을 움직이는 때라, 틀리면 바로 놓친다.
- 모닥불에 꼬치를 들고 굽기: 처음에는 거의 조용하다가, 갈색이 옆구리로 번지면서 지글거림이 불 소리보다 커지면 뒤집을 때다. 더 두면 지글거림이 죽고 마른 타닥 소리가 난다.
- 플라이 낚싯대를 뒤로 든 채 기다리기: 줄이 바람을 가르는 소리가 뒤로 지나간 다음, 손안에서 "톡" 하고 낮게 한 번 당긴다. 그때 놓으면 멀리 나간다.
- 큰 물고기가 줄을 끌고 달릴 때: 릴이 빨라질수록 크고 잦게 드르륵거리고, 줄이 끊어지기 직전에는 그 위로 가는 휘파람 같은 소리가 선다. 그 소리가 나면 손을 뗀다.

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
| Hooked, thrashing, thrown hook, leap, fall back | thrash, plop, the same for every weight | no size or kind | under 120 g patter, over 1.2 kg slap, between them as before; by kind as below |
| Water by kind | weight only | a carp and a trout alike | WaterVoices (Fishing assembly): carp, crucian, catfish wallow (Rise/wallow) for slap, burst, roll and slurp (Rise/slurp) for sip and pop; mandarin fish strikes (Rise/strike) for slap and burst; the rest clean. FishWater.Say and Crash take the model; FishingSounds passes Angler.Model, Risers the riser's |
| A large fish tired out at the bank | none between its runs | none | over 0.7 kg within 6 m: beats of the tail in twos and threes, fewer as it tires (FishingSounds.AtTheBank) |
| Landed | Fishing/land | no size | louder and lower with weight |
| Big fish (from 1.5 kg) in the arms | none | none | Fishing/armkick at the start of each slow kick (Angler.Kick), as hard as it kicks; no wriggle or drips then |
| Fish hanging from the line after landing | none | none | Fishing/wriggle (two to four wet flaps), more seldom as it hangs on, and Rain/drop dripping off it (FishingSounds.Hanging) |
| Let go | nibble going in, plop going off | borrowed | Rise/dip going in, bolt and burst or patter going off; the old char and the taimen leave in silence |
| Rise: sip, pop, back, roll, splash, slap | Fishing/nibble for all, only louder | borrowed: every rise sounds like a bite at the float | six sounds (Rise/); Risers calls FishWater with the kind and the weight |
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
| Wing beats of crow, songbird, loon | Fishing/cast, the rod's whip | borrowed | Ambience/wing, a soft push of air, pitched by the bird |
| Deer's alarm | said by Deer, played by nobody | none | Ambience/deer, a hoarse falling bark, once or twice, carries 15 m at full |
| Moth at the lamp | said by Insects, played by nobody | none | Ambience/moth, a tick on the glass and a flutter, very quiet |
| Camera | none | none | PhotoSounds: strap up and down, focus ring, a two-part shutter and the lever winding on |

### Hot stone
| Event | Was | Verdict | Now |
|---|---|---|---|
| Stone lifted, set down, pushed | Steps/rock, Steps/cliff | ok: stone on stone | unchanged |
| Piece laid on it | Fishing/land, a fish out of the water | borrowed: 2.4 s of splashing on a dry stone | Camp/lay |
| Cooking | Camp/sizzle, pitch by level | one sound for wet, fat and dry; the same bacon boils the kettle | three voices (StoneSounds): a hiss as it is laid down, fat that grows to the turn, a dry crackle when it is about to burn, by the doneness of the side below (CookingSim.Side.Near, Burning); the stick by the same numbers (CampSounds) |
| Turning | Steps/cliff | borrowed | a crackle as browned skin comes off, and the raw side hisses anew |
| Rain on the hot stone | the same bacon at 1.45 pitch | borrowed | Camp/dance |
| Cold stone in the rain | none | none: rain on stone is only heard on cliffs | Rain/stone, small, at the slab |

## Audit of 2026-12-21: what moves or is touched, and its sound
Read from the code of integrate 1c4dcc1 and the pad worktree agent-ae92feafae012dad5 (not committed there yet).

| Seen or touched | Sound | Verdict |
|---|---|---|
| A rill's mouth (Rill.Mouths: rings where a trickle enters still water) | none | FILLED: LiesBuilder gives Rill its own Stream/trickle; Rill now runs it by the ambience setting and rests it beyond 30 m (my Waterside copy taken out) |
| Hook taken out at the let-go (Angler: unhooked) | none | FILLED: Fishing/unhook, new TackleSound.Unhook |
| Let-go, from the bank or over the rail | Ripple says FishRise/Splash, FishWater.Heard turns it into dip, bolt and crash while kneeling | ok; over the rail not heard in a test |
| Snag on wood, ground or weed; shake; free; break | snag (lower in weed), shake, free, tear in weed, snap | FILLED: in sunken wood Fishing/snagwood, a hollow tock and the timber groaning (Angler.SnagOnWood) |
| Fallen firs and weed beds | only through the lure (above) and the hull (lilies) | ok |
| Boat runs onto a log | BoatSounds.Strike: knock and gravel | FILLED: gravel only where a rock, stone or boulder is within 0.4 m, a lower knock on wood |
| Stone: lay, turn, eat; mushroom and garlic | Camp/lay (higher for herbs), peel and fresh hiss, Camp/bite | ok |
| Karabiner into a piton, piton torn out, rope catching a fall, body on rock | none | FILLED: ClimbSounds, Climb/clip, rip, rope, bump |
| Breath on the wall (ClimbEvent.Breath) | none | GAP: left silent on purpose until someone listens; a voice is easy to get wrong |
| Death after a fall (Falls.Died) | none | FILLED: a soft low knock, and a low-pass on the listener that follows Falls.Darkness down to 300 Hz and back as the light returns (ClimbSounds; the filter is the one Spring uses for sinking, found once it is first dark) |
| Pad rumble moments (Feel.cs): bump, knock, nibble, take, strike, leap, snap, landed, axe split, wedged, missed, grab, slip, piton, rope, fall | each has a sound now | ok, except Death (above) |
| Crows and buzzards calling at night | Birds lets them call | FIXED in AnimalSounds: silent at night |

Night forest: it was -31 dB, louder than the wood by day, with owls at the ear (0.68) because an owl 45 m off played at full. Now owls carry 25 m at full (0.3 at the ear), crickets 0.3 instead of 0.4: -32.9 dB in a gust of 0.59, where trees in the wind are most of it, about the day wood (-33.1, gust 0.37). Judged right: the night is not quieter than the wind makes it, but nothing near calls.

## Music, audited 2026-12-21 (read from Music.cs and its callers; nothing heard)
Seven CC0 pieces, 17 minutes in all: dawn 1 (2.5 min), dusk 2 (2.2, 1.0), fire 2 (3.2, 2.0), view 2 (1.1, 5.6). A day is 40 minutes.
- Silence: first piece after 70 to 160 s, then 6 to 13 minutes between pieces; a piece is not played again within 45 minutes. Never constant: right.
- An hour of fishing at the camp shore covers a day and a half: dawn (about 5 min of real time) and dusk (about 5 min) are the only moments away from the fire, so two or three pieces an hour, none from 8 to 17:30. The water is the music then: right for this game.
- Repetition: dawn has one piece, so it can play only every other morning (45 min rule); the view and fire pairs alternate. More pieces would help most at dawn. Not added: none chosen without listening.
- Places: first arrival at the pass, the tarn (Pond) and the summit, the first bath in the spring, a summit stone, and landing an old fish ask for a piece. The north wall itself asks nothing; its top counts as a high place (View when still). Night had nothing but the fire.
- What was wrong, and changed: a piece could begin with a fish on the line, in heavy rain or while the screen was dark after a fall; now none begins then (Music.Hushed, also for Ask). A fish hooked during a piece now ducks it to 35 % over 3 s and lets it back after. Late evening (20:30 to 23:30) standing still within 25 m of water is now a dusk moment.

## Dawn pieces added 2026-12-21, chosen unheard
Dawn had Meadow Thoughts and Morning Sky (shared with dusk). Sixteen CC0 candidates from OpenGameArt (searches morning, dawn, sunrise, calm piano, peaceful) were downloaded and measured against the seven pieces in the game. Measures (Blender's decoder, 22 kHz mono): length, peak, clipped samples, loudness range of 3 s windows, silence at the ends, spectral centroid, energy over 4 kHz, onset sharpness in 2 to 9 kHz (99th over median flux: the game's pieces 1.6 to 15, a guitar loop 41), tempo.
The game's pieces: centroid 430 to 1600 Hz, nothing over 4 kHz, loudness range 4 to 15 dB, no clipping to speak of.

Taken, both CC0, level-matched to -20 like the rest by make_audio.py (music group):
- First Light Particles (Yoiyami): the author lists soft piano, ambient pads, "no groove, no percussion", "early morning light". 2.2 min, peak -3.6 dB, no clipping, centroid 680 Hz (Meadow Thoughts 770), onsets 15 (Snowfall 15, Meadow Thoughts 13.5), range 5.8 dB, fades out on its own. Very wide stereo.
- Daisy (Kistol, who made Snowfall; in the "Gentle Music" collection): 2.1 min, peak -1.1 dB, no clipping, centroid 500 Hz, onsets 4.7 (softer than any piece in the game), range 5.2 dB, fades out on its own. Its instruments are not described: a human should check there are no voices.
Not taken: Sunrise (Sudocolon, piano solo but 13 000 clipped samples, 1 min), pure morning (20 000 clipped), Sunrise Over Water (clipped, built from loops), November Snow (clipped, onsets 43: a beat), Bluebonnet and Catmint (clipped peaks), Calm Piano 1 (144 bpm), Waiting II (in a "Bittersweet" collection), Style of Harp (1.4 min, almost no dynamics: kept in mind), Lost in the Meadows (licence mixed with OGA-BY), Peaceful Forest (1 min), Blue Sunrise (licence unclear, onsets 10 with a 15 dB range), Piano Melody Solo 17 (-38 dB with onsets 49: sparse and hard).
Credits: CREDITS.md and Assets/Art/Frame/Resources/credits.txt. The other music files come out re-encoded when the music group runs; they were not committed.

## Water by where one stands, measured 2026-12-21 (run-16 before, run-17/18 after)
Recordings of 10 to 16 s at 13:00, bands of the whole mix (Blender's decoder):

| Place | rms dB | centroid Hz | <200 % | >4 kHz % | heard most |
|---|---|---|---|---|---|
| behind the fall | -23.7 | 1716 | 15 | 12 | cave 0.72, rumble 0.60, roar 0.35 |
| plunge pool bank | -23.8 | 1069 | 13 | 4 | roar 0.74, rumble 0.60 |
| 60 m below the fall | -23.9 | 774 | 16 | 1 | rumble 0.60 |
| riffle | -26.1 | 1128 | 11 | 4 | trickle 0.42 |
| glide | -28.2 | 1003 | 16 | 2 | glide, trickle 0.21 |
| rock shore (34 degrees) | -25.0 | 1472 | 3 | 7 | lapping 0.92 |
| camp shore | -27.2 | 1254 | 8 | 7 | lapping 0.62 |
| reeds | -28.5 | 1034 | 12 | 4 | lapping, waves, reeds 0.20 |
| tarn | -27.0 | 231 | 70 | 0 | ridge wind 0.69 |

The fall's three places already differ (cave hiss behind it, the roar at the pool, a rumble further off), and so do riffle and glide (2 dB, brighter). What was wrong:
- The distant rumble played at its full 0.60 at the pool and behind the fall, so near and far sounded alike underneath. Now it falls to 30 % within 25 m and is whole again from 120 m (Stream.Sound, one factor). Pool now: roar 0.74 and no rumble among the loudest.
- The lake's edge sounded the same on every shore. Now Ambience.Wavelets plays, within 14 m of the water, a wavelet now and then by the shore at the nearest edge: over 28 degrees of slope a hollow clop of rock (Water/slap), on the pebble layer the run-up and the backwash through the stones (Water/pebbles), on sand, mud or grass only the lapping. Every 1.6 to 3.8 s, up to 2.5 times as often and twice as loud in a wind. Rock shore: 3 slaps, no pebbles; camp shore: 3 pebbles, no slaps.
- The tarn was 70 % below 200 Hz: the ridge wind over its hollow at 0.69 was a constant low roar. Halved: 0.28 at the ear, the tarn -35.4 dB.
Not changed: behind the fall is bright (the curtain's hiss); a human should say if it wants more boom.

The fly-casting check had begun to fail after 44bc69b (fly aimed where one looks): between strokes the line keeps about 9 m/s, so the air never falls under 0.1 now. Fixed in the game (methods f572688, integrate d244e97); the check asks for silence (under 0.03) again: 1.6 s of it in run-20.

## Footsteps on the new things, 2026-12-21
Footsteps hears the painted ground, or, on any collider, rock for names starting "rock" and forest floor for all else. So a lying fir (dead_fir_*, LiesBuilder and ShallowsBuilder) sounded like leaf litter.
- Lying trunks, logs, stumps and other wood (names with fir, log, trunk, wood, stump): Steps/log, a dull knock of a solid log and bark under the sole, at the level of the other steps. Checked: 3 of 3 on the fir nearest the camp.
- Root plates: forest floor, as before (soil and roots); right.
- Tarn inlet stones: rock_N_look prefabs, so rock; right.
- At the waterline (0.06 to 0.3 m above the still water) a little water in every step, more the nearer the water: wet stones. Checked at -0.25 m: water with each step over the pebbles.
- After rain, on grass and forest floor, a soft wet squelch in each step by Weather.Now.Wet, so it dries as the ground does (Footsteps). Not in the sound check; compiled and unit tests only.

## Night water, 2026-12-21
Made on integrate 0fafe34, hooked to Lamplight (methods agent, c5833cb) on 893d565:
- The lantern hisses while lit (Camp/lantern, a thin hiss with the flame's flutter, -36 LUFS, half the effects level, 0.5 m near; ChoreSounds).
- NightWater (on Ambience): while Lamplight.At holds (lit, set down, by water, night), within 40 m of the ear, wind under 5.5 and no rain, every 8 to 25 s a moth falls on the water 1.2 to 4 m out on the side the lantern faces (Lamplight.Toward; lake or tarn); its wings on the surface (Ambience/moth lower) and tiny rings; half are taken by a small fish 0.6 to 3 s later (Rise/dimple and rings). Checked (run-23): Lamplight true, hiss 0.11 from 1.5 m, 6 moths and 3 dimples in 24 s when forced every 4 s.
- On a still night the float's plop, plucks and take carry up to half as far again (FishingSounds.Carry, from wind 5 down to 2).
- A catfish: plucks and take at the float are soft, and a low slow gulp is felt at the rod (Fishing/suck). Not in the check.
- Loons call now and then deep in the night too (0.3 of the evening rate, 23:00 to 02:00); owls were already there.
- A predator's rush into the small fish at the edge of the light (Holding.Prowl) now calls `NightWater.Slash(top, f.kg, g.who.model)`: a burst by kind and weight (a carp wallows, a mandarin fish strikes) that carries 1.3 times as far, instead of a borrowed bolt at 0.8 kg. Not in the check (needs a prowling fish). The minnows gathering at the lamp (Water.cs, fish agent) make no dimples of their own, only a scatter when startled, so NightWater's dimples are the only ones there: no doubles. If they get dimples of their own, call `FishWater.Say(FishWater.Mark.Dimple, at, kg, 0.8f)` there and drop NightWater.Taken.

## Swallows, 2026-12-21
Swallows (fish agent) now say WildSound.SwallowCall: every 3 to 10 s the nearest bird within 20 m twitters (Ambience/swallow, generated: four to eight thin sweeping chirps between 3.2 and 7 kHz), from 35 % at 20 m up to full at 3 m over the water; AnimalSounds plays it at 0.4, near 6 m. Checked once (run-27).
The night-lantern check now looks for a lantern spot as Lamplight would accept it: the straight run from the camp to the water was too flat (no 0.2 m of water within 2.5 m); the nearest good spot is 13 m from the camp.

## Release by strength and the anchor, 2026-12-21 (integrate 2eb6a32)
- Letting a fish go: how hard it kicks off follows Revival. Angler's kick-off ripple now takes vigour = 1 - 0.55 x tired (0.25 when weak): the rings, the spray (8 drops fresh, none spent) and the force FishWater.LetGo hears. A fresh fish bolts and crashes, a tired one only bolts softly, a weak one (force under 0.35 x 0.7) dips and is gone. Same for a big fish's later ripple.
- The anchor no longer borrows a fish's splash (Wildlife.Say Splash read as a 1 kg burst). BoatSounds.Anchor, called by Anchoring: down: a deep plunge (Boat/plunge), the rope rasping out over the rail (Boat/rope_out, lower for deeper water), and after depth / 1.5 m/s a dull knock of the bottom (Boat/anchor_bottom, 0.4 to 6 s); up: rope hauled hand over hand (Boat/rope_in, 3 s) and, when the stone breaks the surface, a lift and drips.
- Snag pull-free and line-break snaps already had their own sounds (free, tear, snap x3); unchanged.
Checked: compile and unit tests only (166 passed); no build test this time, so none of it has been heard or measured in the game.

## Fly line shooting, 2026-12-21
Chosen as the most missed: of the four options the line in the air (Fishing/line_air by speed), the lure landing (spoon, minnow), the drag by line speed and the fish in the hand already had sounds; the line shooting out on a loaded cast had none, though it is the moment a fly caster listens for.
- FishingSounds: while FlyCast is casting, how fast its Length grows is the speed of the line running out. From 0.5 m/s up to full at 12 m/s a loop (Fishing/shoot, generated: the coating hissing off the fingers and the line slapping through the rings) plays near the hands, 0.15 to 0.6 of the effects level, pitch 0.8 to 1.3.
- TackleTests.ALoadedCastShootsLineQuicklyEnoughToBeHeard: four good strokes shoot 7.8 m, fastest 10.4 m/s.
Not heard in the game; no build test this round.

## The mend, 2026-12-21
Looked over cast, hook, fight, land, release and cook again on integrate e6aa15c. The one wrong sound found: the new mend (AnglerTackle.Mend, methods agent) said TackleSound.Strip, so rolling the line over on the water sounded like a hand stripping line, at the rod tip. Now TackleSound.Mend at the middle of the line: the belly peels off the water with a short tear and is laid down upstream with a soft flat slap 0.3 to 0.4 s later (Fishing/mend, generated). Everything else in the loop has its own sound (see the tables above). Compile and unit tests only.

## Sounds for the new water effects, 2026-12-22 (integrate b59e4ce)
- Line slicing the water (Rings.Cut from the line): none before. A thin zip loop (Fishing/cut) at Angler.CutAt (new, one line), from 0.6 m/s up to full at 4 m/s of Angler.Cutting, only with the line taut (tension over 1 N); pitch 0.85 to 1.3.
- A fish's wake just under the surface (Rings.Cut from its back): none before. A soft rip and gurgle loop (Fishing/wake) over the fish, by how near the surface (0 to 0.25 m) and how fast (0.6 to 3.5 m/s), louder and lower for a heavier fish.
- Drips from a lifted fish (Rings.Drip): FishingSounds.Hanging already dripped, but on its own clock and without end. Now on Angler's: interval 0.5 to 1.5 x (0.05 + 0.035 s per second out), fainter, and none after 30 s.
- Splash crown (Rings.Heft): the fall back after a leap and the leap itself now sound as loud as Heft (kg, speed down) makes the spray, 0.35 to 1; the same for a rising fish's slap (Risers). Which sound (patter, burst, slap) was already by weight.
- Fillets skin-down or flesh-down: not done; the cooking model has no skin side for a fillet (only left and right flanks of a whole fish), so there is nothing to follow. Whole fish already crackle as the browned skin comes off when turned.
Compile and unit tests (176) only.

## Loudness balance of the fishing loop, 2026-12-22 (integrate 1cec431)
Measured: each clip's loudest 400 ms (momentary loudness, Blender's decoder), plus 20 log10 of the code's volume times the distance gain (near / distance beyond `near`), at typical places: hand 0.5 m, float 12 m, fish 10 m, line entry 8 m, bow 2.5 m. Reference at the camp shore: lapping -24 dB, open wind -30 dB.
Within -45 to -24 and left alone: cast -37, fly stroke -39, shoot up to -38, line in the air up to -33, float plop -33, spoon -33, minnow -31, nibble -32, take -26, catfish suck -37, lure knock -31, strike thrash -31, reel -40, drag up to -31, fly drag up to -30, strain up to -24 (only near breaking), hum up to -32, 3 kg slap -24, landing -31, wriggle -43, arm kick -37, let-go dip -37 and bolt -34, strip -40, back-cast tug -34, snap -27, pickup -44, anchor plunge -29 and rope in -38, stone boil up to -32 and fat -35, spoon throb -33.
Lost against the shore and raised (character unchanged): fly landing -49 to -40 (near 6 to 12 m, 0.5 to 0.7), line cut -51 to -41 (near 3 to 8 m, top 0.5 to 0.6), wake -42 to -38 (near 5 to 8 m), 0.05 kg fish falling back -55 to -46 and 0.5 kg -36 to -32 (one's own fish carries twice as far, as the awaited rise does; heft floor 0.35 to 0.5), drips -49 to -43 (0.04-0.14 to 0.1-0.3), unhook -50 to -37 (volume 0.45 to 1 and the file +6 dB), mend -53 to -40 (near 4 to 9 m, 0.5 to 1), anchor rope out -41 to -38 (0.5 to 0.7). Left quiet on purpose: the anchor's bottom knock (-45, felt more than heard).
No outlier stood out loud. Compile and unit tests only.

## Fishing cues in rain, 2026-12-22 (integrate 7db741f)
Model: each cue's loudest 400 ms in four bands (0-0.5, 0.5-2, 2-5, 5-11 kHz) at the ear (as in the loudness table) against the steady bed in the same bands; the margin is the best band. Beds: shore = lapping 0.6 + rain open, on water and in the trees by RainSounds' own gains (dense 0.2); stream = trickle 0.6 + rain open and in trees (dense 0.5). Light rain sky.Rain 0.25, heavy 1. Beds came to about -33 dB light and -31 heavy.

Margin in dB (shore dry / light / heavy, stream dry / light / heavy):
| cue | before | heavy rain after |
|---|---|---|
| rise, sip at 8 m | -11 / -12 / -15, -11 / -12 / -13 | masked, as rain does: unchanged |
| float plop | 6.6 / 3.5 / -0.5, 4.8 / 3.0 / -0.1 | 3.1 / 2.7 |
| bite tick (nibble) | 1.6 / 0.4 / -1.8, 1.7 / 1.1 / -0.3 | 0.2 / 1.0 |
| soft take (catfish) | 9.7 / 7.6 / 4.3, 5.3 / 4.7 / 3.5 | 7.3 / 4.6 |
| take | 15.7 / 13.6 / 10.3 | 13.3 / 10.7 |
| lure knock | 14.1 / 12.0 / 8.6 | 11.6 / 9.0 |
| strike | 10.4 / 7.3 / 3.3, 8.6 / 6.8 / 3.7 | 6.9 / 6.5 |
| drag | 1.1 / -1.7 / -4.0, -0.2 / -1.1 / -2.5 | about -1 |
| line cut | 1.3 / -1.8 / -5.8 | masked, unchanged |
| splash 0.5 kg / 3 kg | 4.9 / 1.8 / -2.2 ; 17.8 / 15.7 / 12.4 | unchanged |

Changed: RainSounds.Duck(): at the plop, a nibble, a take (float, catfish, lure bump and take) and the strike every rain voice steps back to 0.56 (-5 dB) within 0.1 s and returns over 1.5 s; rain keeps its sound, only its level dips. The drag, which runs too long to duck under, is up to 1.4 times as loud in rain (sqrt of sky.Rain). Rises, the line cut and small splashes stay masked in heavy rain on purpose. A bite tick is only about level with the lapping even in dry weather by this measure; it was heard clearly in the built checks, being a transient.
Compile and unit tests only.

## Bite bell on the ledger tip, 2026-12-22 (integrate b3f34ae)
Angler (where the ledger tip is knocked and drawn round) now says `Bell(knock, pull)` every frame while ledgering: knock is the same 0 to 1 that shakes the tip, pull 1 while a fish takes, tension / 10 while hooked. FishingSounds.Ring: a ting (Fishing/bell, a small brass bell, generated) each time the knock passes 0.5 going up, about 1.75 a second, and a jangle loop (Fishing/jangle) at the tip that follows the pull, 0.15 to 0.55, near 6 m. Only the knock was made a local in Angler and the call added; the rest of the ledger code is untouched. Compile and unit tests only.

## Eel, nymph, fly tying, moon, 2026-12-22 (integrate 6e08ca8)
- Eel (model "eel"): it borrowed surface splashes. The strike, a spooked fish and a thrown hook now give a heavy slow thump up the rod (Fishing/thump) instead of a splash; while hooked, a thump every 0.9 to 1.8 s as hard as the line is loaded (FishingSounds.Boring); no tail beats at the bank. In the hand it slithers (Fishing/slither, wet sliding and squelch) every 0.6 to 1.6 s instead of the flapping wriggle. The drips stay.
- Fly tying (Tying): silent before. While the thread is wound (Tying.Winding, new) a soft whirring rasp at the bobbin's turn rate at the hands (Camp/thread, ChoreSounds); a snip-click when the fly is finished or the hook put down (Tying.Ended, new). Two small additions in Tying.cs, CampLifeBuilder one line.
- Skipped: the nymph take (TackleSound.Bump, a knock felt in the rod, no splash) already fits "a tick with no splash"; the indicator has no motion of its own that would sound. The moon phases change nothing that moves or touches; nothing to add.
Compile and unit tests (201) only.

## Places and hours, 2026-12-22: the waiting and the night ledger
Weak, in order: the quiet of waiting had nothing of the fishing in it; a boat at rest had one even chuckle whatever the wind; the tarn has few layers and nothing that changes with the hour but the wind; at night music did not step back for plucks and the lantern loop was 8 s.
- 9709f75: Music.Fighting includes Nibbling (the piece ducks to 35 % while a fish is at the bait, so plucks and the ledger's bell come through). The lantern hiss is 40 s with an unsteady flutter. make_audio keeps the old lantern's random draws in its place so that every other file comes out byte for byte as before; new blocks go at the end of kinds().
- FishingSounds.Waiting: with the float or ledger out, nothing at the bait and the hands still, every 18 to 50 s (oftener in a wind) one small sound at the angler's end: on the ledger half the time the rod creaking in its rest (Fishing/restcreak), in a gust over 0.35 the line flicking the blank (Fishing/linetick), else one click of the reel's pawl as the line settles (Fishing/pawl). 0.25 to 0.5, never at the float, held off 8 s after any pluck or action. Not with the fly rod (it is held and worked).
- Boat at rest: the chuckle under the hull follows the wind (0.08 + 0.2 x gust, plus speed as before), and lying still (under 0.4 m/s) in a breeze over 0.15 the small waves knock at the planks, either side, every 1.2 to 4.5 s, oftener and up to 0.5 in a wind (Water/slap pitched up 1.15 to 1.35: the hollow clop under planks). BoatBuilder one line.
- The tarn through the hours (Waterside.Heights, within 160 m): by day (7 to 18:30) every 40 to 120 s a raven croaks circling 50 to 110 m above the rim (Ambience/raven: four croaks cut from an NPS recording of a common raven, public domain); at night (21 to 5) every 60 to 200 s a deer barks somewhere below the lip; none in rain. Each is given back once by the far wall of the hollow 0.6 to 0.9 s later at 30 %, the same call. At dawn and dusk (between those hours) every 30 to 90 s a ptarmigan croaks from the stones 50 to 120 m round the water (Ambience/ptarmigan: a short croak and the long rattling call, NPS Denali, public domain), with the same echo.
- The ledger's bell by night against crickets 0.3, calm lapping and the lantern, in its own 2 to 5 kHz band: a ting at 0.25 was 3.8 dB under, at 0.6 3.8 over. Tings now 0.55 to 0.9 (+3 to +7 dB), the jangle 0.3 to 0.8.
- The brook after rain: when Stream.Flow runs over 1.15 (full at 1.7), within 25 m of the nearest broken water stones roll along the bed of the riffle: dull underwater knocks (Stream/clack, generated) every 1.2 to 4.5 s, oftener and louder (0.2 to 0.5) the higher it runs.
- Midday: on land below 300 m, 10:00 to 16:30, sun over 0.5, no rain, wind under 5, every 70 to 200 s a bee passes 1.2 to 3 m off (Ambience/bee: one 2.8 s pass from an NPS recording, public domain; pitch 0.88 to 1.15). The hours from 9 to 17 had only sparse birds and wind before.
- Plunge pool: within 30 m of where the fall lands (full from 10 m) the spray settling on the stones round it patters under the roar (Rain/stone, the same thing physically), 0.4 at most, by the brook's flow (none below 0.4, full at 1.4).
- Rain on the boat: out on the lake the rain on water stood at the nearest shore, far off and faint; now on the water it is all round the listener (spread 180). In the boat its boards drum as a roof does (Rain/roof at the boat, 0.55 of the rain).
- After rain on rock (the tarn, the heights, steep ground): while the ground stays wet (Weather.Wet 0.2 to 0.8) and the rain has stopped, little runnels trickle all round (Stream/trickle at 1.45 pitch, up to 0.3 by how rocky it is). RainBuilder one line.
- Music and the night ledger: the duck under a pluck now goes down in 0.5 s instead of 3 (the first tings were under a full piece), back over 3 s; and the late-evening dusk moment does not begin while a ledger is out.
- Mornings in the wood (6 to 11, fading in the hour before rain): a woodpecker drums on a dead branch 40 to 120 m off in a tree, two or three bouts 8 to 20 s apart, then 2.5 to 7 minutes nothing (Ambience/drum, generated: 14 to 24 knocks at 16 to 22 a second, quickening and fading). A singer of Ambience; only where there are trees.
- Wading in the brook: standing in it, the current parts round the legs (Stream/trickle at the feet, near 0.8 m): 0.15 to 0.55 by depth (5 to 50 cm), times how quick it runs there (Brook.Drift, 0.1 to 1.2 m/s), lower in pitch the deeper. Before, only steps in water sounded.
- Wading in the lake or the tarn (letting a fish go from the shallows): the small waves lap round the legs (the lapping loop at 1.3 pitch at the feet, near 0.8 m), 0.2 to 0.6 by depth, with the same calm-to-choppy as the shore.
- Small birds (Birds, review's find): WildSound.SongbirdCall was raised but heard by nobody. A bird sitting near now gives a thin "tsip", one or two (Ambience/chip), every 3 to 16 s as Birds calls it; put up by the player it scolds in a hard run of four to six notes (Ambience/alarm). Generated; 0.45 of the call's loudness, near 8 m.
- FishWater.Heard (review's find): while kneeling, every water sound was turned into the let-go of the fish in the hands, a rise 30 m off too. Now only within 4 m of the angler.
- Sunny grass by day (10:30 to 17:30, sun, no rain, wind under 6.5, below 500 m): two groups of grasshoppers on grass 6 to 20 m off, fading in and out as one walks (Ambience/grasshoppers, generated 40 s loop: five singers, phrases of rasping pulses 0.8 to 3 s with rests), up to 0.4. The crickets of the night had no day counterpart.
- Single drops (the first heavy ones before rain, and those from the trees after): where one falls on water (lake, brook, tarn) it is now a smack and a bright bubble plink at the surface (Rain/plink, generated), not a splat on leaves. RainBuilder one line.
- Wavelets at the waterline and under a boat came from four takes each every 2 to 3 s, so each came round every 10 s or so; now eight of each (pebbles_4 to 7, slap_4 to 7, made the same way at the end of kinds()).
- Not added: frogs (no fitting free recording of the species of the place; the NPS ones are American), midge hum and damselfly wings (inaudible at the distances they are shown).

## All together: six places, two minutes each, 2026-12-22
Tools/sound/places_sim.py lays out two minutes at each place from the timers and conditions in the code (no built game may be run now), with each sound's level at the ear (its loudest 400 ms, the code's volume, distance) and the beds as steady levels; `--rule` applies the shared rule. A model, not a recording: what it says about overlaps is reliable, the levels to a few dB.

| place (beds) | rare sounds in 2 min before / after | rare pairs under 3 s apart | longest stretch of only water and wind | near a bite, in the bite's or bell's band |
|---|---|---|---|---|
| brook, early morning (brook -30, trees -34) | 16 / 8 | 6 / 0 | 6 / 7 s | 0 |
| lake shore, noon (lapping -24, wind -31, grasshoppers -40) | 34 / 15 | 16 / 0 | 7 / 13 s | 0 |
| tarn, night (ridge wind -38, lapping -42, rill -44) | 7 / 5 | 0 / 0 | 45 / 49 s | 0 |
| night ledger at the brook after rain (spate -27, crickets -38, drip -40) | 21 / 9 | 8 / 0 | 15 / 18 s | 5 / 0 |
| boat at anchor in a breeze (hull -33, wind -30) | 11 / 7 | 3 / 0 | 23 / 23 s | 0 |
| plunge pool (roar -26, spray -38) | 9 / 6 | 2 / 0 | 7 / 7 s | 0 |

Judged: nowhere long stretches of nothing but water and wind, except the tarn at night (45 to 49 s), which is meant to be still. Rare sounds fell on top of each other most at the lake at noon (swallow twitters every 3 to 10 s, songs, a bee, a crow, the waiting sounds): 16 pairs within 3 s. At the night ledger the knocking stones of the spate (0.6 to 2.3 kHz, every 2 to 3 s) sat in the band of the float's plucks right through a bite.
Rule (Lull, Assets/Scripts/Sound/Lull.cs): a rare sound takes its moment only if no other rare sound came within 6 s and no fish has been at the bait (nibbling, taking, hooked) for 8 s; otherwise it tries again a few seconds later. Rare are: the waiting sounds, a bee, a raven, a deer's bark or a ptarmigan at the tarn, a moth on the water, owls, loons, creaking trunks, the woodpecker, and the calls of loons, crows, buzzards and swallows from Wildlife. A sitting songbird's thin call keeps quiet while a fish is at the bait; a startled one still scolds. The spate's knocking stones stop while a fish is at the bait. Bell, plucks, take, strike and drag are never held.

Also in this batch: Music's late-evening hold applies only while the ledger is out (line over 3 m), not merely tied on (review's find). The catfish's gulp in the shallows at night (Signs, fish agent) said FishRise 0.55, which FishWater turned into a 0.6 kg burst with spray; now a low heavy slurp of a 2.5 kg catfish that carries 1.6 times as far. A carp or crucian tailing in the shallows (Holding) slaps the surface softly with every third stir or so (Rise/dip by its weight, heard within a few metres). The eel spinning and the catfish or carp rolling on the line happen under the water: nothing a player on the bank would hear beyond the wake the fish already makes near the surface.

## Thinner still, 2026-12-22 (lead's targets)
Lull now: 15 s between rare sounds counted from the last call of a bout (Lull.Still), after three in a minute 30 s, never with a fish at the bait or 8 s after; by the plunge pool all rests are up to 4 times longer (Lull.Spacing, from 70 m in to 25 m). Every singer's bout (songbirds, owls, loons, trunks, woodpecker) takes one moment; songbird bouts rest 20 to 60 s and sing two to six songs; from 11:30 to 15:00 they wake at 0.4 of the day's rate. A sitting songbird's thin call is a rare sound too. The ptarmigan calls every 150 to 330 s. Grasshoppers stay 20 m and more from the lake and fade out within 30 to 10 m of it, at 0.3. A moth taken by a fish is not heard while a fish is at the bait.
Tools/sound/places_sim.py, mean of 8 runs:

| place (beds dB) | rare sounds or bouts in 2 min | telling ones (rises, gulps, stones) | pairs under 3 s | longest stretch of only water and wind | in the bite's band during a bite | shortest rest between bird bouts |
|---|---|---|---|---|---|---|
| brook, early morning (brook -30, trees -34) | 5.5 | 3.1 | 0 | 23 s | 0 | 30 s |
| lake shore, noon (lapping -24, wind -31) | 6.0 | 2.8 | 0 | 26 s | 0 | (no bouts) |
| tarn, night (ridge wind -38, lapping -42) | 5.0 | 1.4 | 0 | 33 s | 0 | |
| tarn, dusk | 4.4 | 1.4 | 0 | 33 s | 0 | |
| night ledger, brook after rain (spate -27, crickets -38) | 7.5 | 0 | 0 | 26 s | 0.5 (a moth just before the first pluck, which no rule can foresee) | |
| boat at anchor, breeze (hull -33, wind -30) | 5.9 | 2.4 | 0 | 25 s | 0 | |
| plunge pool (roar -26, spray -38) | 2.8 | 0 | 0 | 61 s | 0 | |

No more sound work until a build has been heard (lead, 2026-12-22). The five moments to listen to are in HANDOFF.md under "다음 빌드에서 꼭 볼 것".

## Landing net, 2026-12-22 (integrate 2477270)
Netting borrowed TackleSound.Change (the gear clicks of changing a lure). Now its own: NetIn, NetOut, Netted, NetLaid (four values added to TackleSound; Netting's three calls changed, one added when the net is laid aside). FishingSounds: the hoop slipping into the water low and soft 0.6 s after F, as it arrives (Fishing/netin, 0.4); taken out empty, a little water running off (netpour at 0.25, higher); lifted with the fish, the water pours through the mesh (netpour 0.45 to 0.85 and lower for 1 to 6 kg) and drips after (six drops, further and further apart); laid aside, the pole's small click on the stones (Fishing/netpole, 0.3). All generated. Levels at the ear about -40 (in), -32 to -26 (pour, beside the landing at -31), -42 (click). None of them is a rare sound under Lull: they are the angler's own acts.

## Merging
- Needs one world build: new components (Waterside, FishWater on Ambience; StoneSounds from StoneBuilder) and clips. New files: Assets/Audio/Rise, Water and some in Fishing, Ambience, Rain, Camp. Fishing/snap became snap_0 to 2.
- Lines in files of others: Wildlife (enum: FishBolt, FishDimple), Holding.Scatter (says FishBolt), Signs (two FishDimple), Angler.Kilograms, AnglerTackle (FlyCast, TackleSound.Take in Took), Stream.Nearest (one factor), Tarn (loudness of the lapping), HotStone (its own sizzling taken out), StoneBuilder, ShallowsBuilder, RainBuilder, CampLifeBuilder.
- Risers.cs and Snags.cs of the fishing-methods branch are merged and hooked up: Risers calls FishWater.Say or FishWater.Crash with the fish's weight (One.kg); FishWater.Heard still turns FishRise from Signs and the let-go in Angler into sound. Snags calls Did(Snag) for a twitch and Did(Change) when the lure comes free; FishingSounds tells them apart by Sim.Stuck one frame earlier.
- StoneBuilder: FoodBuilder.Add now makes the pieces; the old HotStone.sizzling is gone (StoneSounds plays the cooking).
## How it is made
- Tools/make_audio.py, groups tackle, rises, edges_of_water, weather, stone (and fishing again for the longer loops). Downloads go to Sources/water once.
- Where a fish does something to the water: FishWater.Say(mark, place, kilograms, loudness). Weight sets pitch (0.68 to 1.4) and how far it carries.

## State on 2026-12-21
Unit tests: `Tools/unity.sh TestRun.All "TESTS PASSED"`: 137 passed, 0 failed (SoundTests: the voice of each kind).
Sound check: `LIMIT=400 Tools/check_sound.sh -w -new`. -w builds the world anew, needed whenever SoundBuilder or a clip list changes; without it the saved scene keeps the old clips. Last run Logs/sound/run-27 (world built in run-25, integrate 870c63e): 63 ok, 0 WRONG, no exception in the player log. Before it run-18: 60 ok. Before it run-15: 59 ok (run-14, -w, the same). Earlier run-13 (-w) it also covers unhook, the four climbing sounds and a rill 3 m off (0.12 at the ear). Earlier run-12: Wallow +29 dB, slurp +24, strike +25 over silence at 8 m for 0.7 kg; deer, moth and the four camera sounds each heard once. A build from a saved scene older than the code (integrate run-01) throws in HotStone, Spring and others and is no measure: rebuild the world first; a WAV of each part in that folder.

What the check measures now:
- "loudest" is the volume as it reaches the ear (source volume times minDistance over distance for 3D sources), not the source's own volume. The tarn's 0.99 was that mistake: there the lapping reaches the ear at 0.12, the ridge wind at 0.69.
- Fishing parts mute the Ambience object's loops and stop Ambience, Waterside, AnimalSounds and Wildlife (Risers say rises to FishWater straight), but leave FishWater on. Silence is measured after the tackle has settled and must hold no one-shot. Each mark is said three times, must be heard three times, and its loudest 50 ms must stand 10 dB over the loudest 50 ms of silence (rms over the whole recording hid short sounds and moved with the floor): dimple +15 dB at 3 m; pop +16, dip, patter +17, sip, bolt +23, swirl +26, roll +28, burst +29, slap +36 at 8 m (run-11).
- In the game the small marks carry a little further (FishWater.near: dimple 3, pop 6, dip 3.5, patter 5 m).
- The camera is left on, drawn empty: switched off, Camera.main was null and Trees, Lamp and Trickle threw every frame.
- Fights: a 0.04 kg fish patters and never slaps; a 6.5 kg fish slaps and never patters (its leap out is a burst). A landed 0.45 kg trout hanging from the line twisted 2 times and dripped 19 times in 6 s.
- Snag, shake, free, gear once each on spoon and minnow, the snag set up as Snags makes it (held by the ground, in the line's direction). The old WRONG was the check's: it set Sim.Stuck without the rest, so the lure came free at once.
- Rain hours by the wood's own clock (Rain.Late): four hours before hush 0.00, 13 songs; just before hush 0.95, 1 song; the last minutes before rain 15 single drops at rain 0.00; after it 31 drops, chorus 1.00, 8 songs.
- Places: no rod's whip; wing beats 0 to 15 in 12 to 16 s, 131 in the 9 s before rain (birds making for shelter), at 0.02 at the ear.

Fixed in the game too: the hush of the birds and the first drops followed the camp's clock; now the clock of the place (Ambience, RainSounds).

## Left
1. The arm kick is not in the check (the check's large fish is never landed). Bolt, dip and patter are the same for every kind.
2. Night wood (-31 dB) is as loud as the wood by day: crickets 0.40 and trees 0.43 at the ear, owls up to 0.68. Measured, not judged.
4. The wild rises after the Risers hookup are not counted by the check (they come when Rings sends them); the marks they use are.
5. The old full check (`Tools/check_sound.sh` without -new) stops after LIMIT s; set LIMIT=900 for it. Not run.

## A human has to listen, in this order
Fly casting from the camp's shore (rhythm, the tug); a rise at dusk with the eyes shut (a small fish's pop at 8 m is only 7 dB over silence: heard or not); a heavy fish near breaking; a landed fish hanging from the line (the wriggle must not sound like a splash); the hot stone from raw to brown; reeds and the brook's glides; the tarn; a crow flying over; a carp and a trout of one weight rising side by side; a deer's bark at dusk (it must not startle); the camera; the wood in the last hour before rain.

## Leftovers, not in git
Builds/SoundCheck.app, Logs/sound/run-01 to run-08, Sources/water, the regenerated Assets/World, Assets/Scenes, HDRPDefaultResources and Assets/Art/Fish/char_bones, char_still.
