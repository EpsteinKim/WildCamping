# Shallows, and the fish one can see: handoff

Branch worktree-agent-a8283e8bbbf937f20. Reeds, sedge, lilies, pondweed, weed, sunken firs, hollow rocks, ledges with a lip.

## WorldBuilder.Build
After `BoatBuilder.Add(player, ground);` and before `MapBuilder.Add(player, ground);`:

    ShallowsBuilder.Add(player, ground);

It changes heights and paint under water, adds 27 stones to the terrain's list and gives the Lake a waterMask. A second Add on the same ground digs twice: build the world anew, or restore Ground.asset.

## The question
`Cover c = Shallows.At(position);` in Assets/Scripts/Shallows/Shallows.cs. Each from 0 to 1, all 0 without a world.
- `weeds`: 붕어. `timber`: 잉어, 메기. `stones`: 쏘가리. `edge`: the lip of a ledge, for fish that hunt along it. `Any`: the largest.
- It knows only what ShallowsBuilder placed, not the 17 drowned firs of the bay nor the forest's stones. The stones under the hollow rocks are also terrain stones, so the search for boulders in Angler.Kinds finds them.

## Where (ShallowsBuilder: Beds, Trunks, Hollows)
Cove south of the camp (1020,-12) with its ledge; ledge with weed (1040,215); north and east shore of the bay of drowned trees; reeds (938,-76); far bays (541,-575), (-1065,-42), (-728,-430). Hollow rocks near (995,103), (900,368), (876,-135).
`Open` keeps the camp's shore, both landings and the way to the island free; the log of Add says `way to the island open`.

## How
- Shallows.cs draws 16 m cells with RenderMeshInstanced, three levels, reeds as two crossed cards from 42 m. Only reeds within 38 m cast shadows, from the cards.
- Shaders/Shallows.hlsl moves them: wind, walker (_Walker of GroundCover), hull, float. The second UV holds each stem's root.
- The waterMask (512 px) takes the waves out around plants, so leaves do not drown and beds show as smooth patches.
- The mud under the plants is painted as forest floor; GroundCover leaves out everything below the lake's surface, or ferns grow there.
- Minnows, the damselfly and rises are called to the plants through Shoal.Settle, Damselfly.Settle and Rings.Rise.
- Reeds against photographs (2026-12-24): leaves are straightened out of a photograph of real reed and fill their picture, the mesh tapers them (no cut-outs but the plumes); bare bleached stems with last year's stalks below, leaves from a third of the height, all turned to the lee. `Shallows.Sow` turns the whole bed off the wind (`Wind.Heading`), so a bed leans one way. Colour is held to photographs: red to green .86 (.87), blue to green .67 (.70); the material's blue is 1 for that. `_Thickness` .7 as grass: at .6 they were lit as needles in a wood.
- `ShallowsBuilder.Plants()` makes models and materials; `TreeCheck.Eyes` puts them on the saved world, so a change shows without a build. Look from (1029,4) yaw 208 and (1040,14) yaw 235.
- Models: Tools/make_shallows.py (sources in CREDITS.md). Shader: Tools/make_shallows_shader.py, after make_foliage_shader.py.

## Looking at it
`Tools/unity.sh ShallowsCheck.World "SURVEYED"` builds the world and asks the question; `ShallowsCheck.First`, `.Second`, `.Third` ("SHALLOWS SEEN") take pictures into a new Logs/shallows/<date>.

# Fish one can see

No line in WorldBuilder.Build: Wildlife makes the creature itself.
- `Scripts/Wildlife/Holding.cs`: groups of fish in cells of 8 m around the walker, two groups at most, bodies pooled by model. The dice of a cell hold for three hours of the game's clock, so the same fish stand there on a second look. Who, how heavy and whether at all: Species.Choose with Wildlife.Kind, depth, hour, rain, times Appetite.At. Where: Shallows.At and the great rocks of the terrain; pools of the brook (moved here from Signs). Minnows and smelt stay with their shoals; fish that are alone in the lake are never just seen.
- `Scripts/Fishing/Wary.cs`: the rules as numbers (steps, shadow, splash, whether it comes, whether it takes), tested by Tests/WaryTests.cs.
- Angler: `Meet(who, kg, strength, from)` beside Choose, and `Shaded` is public. Nothing else; a float with no seen fish near it waits and bites as before.
- A fish that takes is moved by FishingSim from then on; Holding shows its body until the take, Angler from the take on.

## With the tackle
- Float: `Angler.Meet`. Fly and lure: Holding.Work decides who goes for them, `Angler.Pursue` starts the Chase from that very fish, the angler shows the body while it follows, and Holding takes it back (Return) when it turns away. `Angler.Yield` puts the angler's body out of sight.
- Fly: a fish that faces the current sees what drifts down its lane (Wary.InLane: 3.2 m up, 0.9 m aside), a cruiser what lies within 2.5 m. Dragged, it is refused; then Chase's own rule goes on. A struck or pricked fish bolts, one that only turned away is back in its lane after some seconds and looks again after 10 to 30 s.
- The line (without its leader) across a fish frightens it: Wary.Line.
- Lure (Wary.ToLure): within 1.6 m of its rock a mandarin darts (Chase `bold`), further off it does not stir; trout follow from 3 m; whoever does not eat lures flees from 2 m.
- While a calm fish that would eat it is in sight, no unseen one comes to the fly or the lure (Holding.Watched). With none in sight everything is as before.

## For the species agent
- Signs.Pool is gone, `fish-signs` puts its trout there through Holding.
- Done in the table: `Haunt.weedy` (붕어) and `timbered` (잉어) multiply the chance by 0.7 on open water to 1.4 in the thick of it. Every Spot for the lake has to carry `weeds` and `timber` from Shallows.At (Angler.Here, Rings.Rise and Holding do); without them it counts as open water.
- Shallows.At now knows the drowned firs of the bay as timber.
- ShallowsBuilder leaves 8 m around BoulderBuilder.Heaps free of plants and does not raise the bed there.

## Looking at it
`Tools/unity.sh HoldingCheck.Whole "HOLDING SEEN"`: unit tests, world, who stands where at four hours, the stalk as numbers, one landed with the real rod, five pictures in Logs/holding/<date>. `HoldingCheck.Look` does the same on the saved world. Look for WRONG in its log.

`HoldingCheck.Rock`: the mandarin alone. `.Heights`: the same crucians from bank, boulder and boat. `.Rods`: who is about at six hours, and fly and lure with the real rods. `.Sights`: what the play test looks at, from the same stands. `.RodsAndGame`: Rods and a player build in one turn.

Merged with integrate up to the new brook. 130 unit tests pass; HoldingCheck.Everything in edit mode, and .Float after it, without WRONG except for a float trial that ran with the angler switched off and is mended.
- Fly, over a trout put in its lane: 21 drifting, 15 rose, 10 took, each hooked as itself; 25 dragged in short strips, 2 took. The line across the back: 5 of 5 bolt.
- Lure: a mandarin 1 m off goes for it in 3 to 7 of 8 casts and has it after 0.8 s, 3 m off never; a carp bolts in 7 of 8; a trout follows in half.
- Fish at 17 places beside cover: 10 at 5:30, 2 at 9:36 and 11:00, 8 at 13:00, 9 at 15:30 and 18:48. By day the resting ones (Group.rests) lie deeper, under lilies first, and take at 0.3 of the usual readiness. The numbers are Midday and Unwilling in Holding.
- Seeing them nine metres off: nothing from the bank (eye at 1.8 m), weed and fish from a boulder (3.4 m). The side of the light matters little, and the boat only helps by getting near. The water was left as it is. Whether the boulders can be climbed on foot was not tried.

Seen in a built game (Logs/shallows/run-01, before the last changes): reeds part round the walker, lilies keep clear of the hull, the stems move. The game also showed ferns and grass growing under water (mended in GroundCover, not seen again in a game) and a float 10 m out beside crucians.
The fish stage ran once too (run-02), but reeds and a boulder stood before the fish, so its pictures show none of them; the stands are chosen anew since and were only looked at in edit mode (HoldingCheck.Sights).
The white patches over the reeds on the title picture: the two clouds of midges, seen from 70 m because the old test had put the player there while the title camera stayed at the camp. Specks are never drawn smaller than two pixels, so from far off a cloud closed up. Midges now leaves out clouds beyond 30 m from the eye.

Not seen in a game: fish fleeing, the trout rising to a fly, the mandarin at a lure, brook trout, smelt, sound; frame time was 17 ms at 720p with the limit on, which says little.
Weak: a fleeing fish is out of sight within half a second or so. Fly and lure from the boat were not tried.

# Play tests
`Tools/check_shallows.sh shallows holding` after a build (`APP=<name>` for another one than WildCamping.app), each stage under three minutes. They are stages of CampLifePlay (Camp/ShallowsPlay.cs), so they get past the title; a picture is WRONG when the eye is not the player's, when its subject is out of view, or, for fish, when a stone or reeds stand between.
- shallows: 2, stems lean away from the feet; 4, no pad inside the boat; nowhere a fern under water.
- holding: 1 crucians in the weed, 2 they flee, 4 a trout in the brook, 5 smelt, 6 one before the hook; the last line tells whether one was landed.

# One colour, and real lilies (2026-12-24)
- Reeds turned straw in one place and mint in the next: `Wind.hlsl` lays the meadow's patches of fresh and dry green over everything with a thickness of 0.7, which water plants have for the night's light. `STANDS_IN_WATER` (defined in Shallows.hlsl) leaves the patches out. The blue that made up for them is gone again (`_BaseColor` 0.76 0.82 0.84).
- Nine in ten leaves of reed, sedge and weed were wound against their normals, and the game turns the normal of a face seen from behind: they were lit from below. `Mesh.make` in make_shallows.py winds every face by its normals.
- Red and blue against green at noon: near leaves .87 / .60, the bed at 25 m .91 / .59 everywhere; photographs .82 to .88 / .55 to .69.
- Lilies: leaves spread out of photographs from the heart to the rim, one in seventeen old and yellow; a flower of 20 petals in three rings on `lily_0`, a shut bud on `lily_1`. Triangles LOD0 / 1 / 2: 1808 210 102 and 1729 182 102 (before 1796 210 102 and 1700 170 102). Same atlas, same material. The flowers do not shut at evening: that needs a hinge in the vertex stage.
- Float and line before the reeds (2026-12-24, `Tools/unity.sh NightCheck.Reeds "NIGHT SEEN"`, float 13 and 19 m off, moon and noon): both stand out, the float by its red, the line pale before reeds and mountain. Nothing changed for it.
- 시든 수련 잎의 빛깔(2026-12-24): 주황 한 가지가 아니라 누런 올리브(.36, .345, .14)와 아직 초록인 곳(.27, .31, .13)을 섞고 가장자리만 갈색(.14, .108, .07)이다. make_shallows.py가 색 그림에만 쓴다. 모델과 법선 그림은 그대로다.
