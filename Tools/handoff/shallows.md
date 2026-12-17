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

@@STATE@@
