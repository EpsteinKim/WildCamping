# Shallows: handoff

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
`Tools/unity.sh ShallowsCheck.Whole "SHALLOWS SEEN"` builds everything, asks the question and takes five pictures into a new Logs/shallows/<date>. After a change of the builder: copy Logs/shallows/base/Ground.asset to Assets/World and Lake.unity to Assets/Scenes, then `ShallowsCheck.Try`. `ShallowsCheck.First` and `.Second` only take pictures.

## Play test, not run
After the merged build: `Tools/check_shallows.sh`. Report without WRONG; 1 and 2: the reeds part around the walker; 4: lilies give way to the hull and none stands inside the boat.

## State 2026-12-17
Done and seen in edit mode. `ShallowsCheck.Third` showed that the batches of the game look like the still objects that the other pictures use.
Not seen: anything moving (wind, walker, hull while rowing, float), the rustle, minnows and damselfly among the plants, a built game, the frame time.
Weak: from the shore the lip of a ledge shows only within some ten metres, beyond that the sky's reflection covers it; from the boat it is clear. The two ledges made the water there shallower (0.6 and 0.75 m), so fish of Species with a smallest depth are met past the lip.
Leftovers in this worktree, not in git: Assets/Scenes/ShallowsTry.unity, Assets/World/shallows_*, Logs/shallows.
