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

## With the tackle (merged)
- `Angler.Meet` returns null unless `Way == Tackle.Float`, and only a float is noticed. Fly and lure still bring the fish of Chase, not one in sight; they frighten by their splash. To join them: start Chase with the place, kind and weight of the nearest Holding.One.
- The bait counts: Holding asks `Species.Taste(angler.Offered)`, so a crucian in sight comes to dough and leaves a fly alone.

## For the species agent
- Signs.Pool is gone, `fish-signs` puts its trout there through Holding.
- Wish: `Haunt.weeds` (least Shallows.At(p).weeds, 0 for none) for 붕어 and `Haunt.timber` for 잉어, with the two numbers in Spot. Then unseen bites keep to the cover as the seen ones do already.
- ShallowsBuilder leaves 8 m around BoulderBuilder.Heaps free of plants and does not raise the bed there.

## Looking at it
`Tools/unity.sh HoldingCheck.Whole "HOLDING SEEN"`: unit tests, world, who stands where at four hours, the stalk as numbers, one landed with the real rod, five pictures in Logs/holding/<date>. `HoldingCheck.Look` does the same on the saved world. Look for WRONG in its log.

`HoldingCheck.Rock`: unit tests and the mandarin alone.

## State 2026-12-17
Merged with integrate up to the fly and the lure; 123 unit tests pass, HoldingCheck.Whole without WRONG. In edit mode: three crucians bear a still watcher, go at 4 m when he walks up, come back after a few minutes; one of the three is landed with the real rod and is then missing from the weed. Crucian, carp and mandarin seen in pictures.
- Found by the search at 17 places beside cover: 10 at 5:30, none at 9:30 and 13:00, 11 at 18:48. If that is too many or too few, the one number is in Holding.Ask (0.08 + 0.1 * appetite).
- Not seen: anything in motion, whether a bait other than the plain float changes what they do, the brook trout in its new home, smelt taking a float (Holding.Nip), the boat frightening them, sound, frame time, a built game.
- Stones are shells to the physics: ask Holding.Clear, not CheckSphere, whether a place is free of them.
- Weak: from the shore fish show only within some eight metres, beyond that the sky's reflection covers them. Reeds and logs do not hide a bolting fish, it dives and is put away after some 3 s.

# Play tests, not run
After the merged build (`APP=<name>` for another one than WildCamping.app), each into a new Logs/shallows/run-NN, report without WRONG:
- `Tools/check_shallows.sh shallows`: 1 and 2, the reeds part around the walker; 4, lilies give way to the hull and none stands inside the boat.
- `Tools/check_shallows.sh holding`: 1-nosing-0 to 3, three crucians with the head down, shadow on the bottom, sometimes one on its side; 2, they are off; 4, one before the hook; 5, no jump of the body when the float goes under; 6, the weight of one of the three.
