# Fish species: handoff

State 2026-12-16: only reading is done. No game code, model or test is written yet; world not rebuilt; nothing has been run.

## Fish chosen (from memory; habits still to be checked against sources)
| Fish | Place and time | Character |
|---|---|---|
| 산천어 | stream pools, by day | shy: steps and shadow drive it off; quick, light |
| 열목어 | pool below the waterfall, morning and evening | leaps at the fall; only let go (protected) |
| 쏘가리 | boulders on the shore, dusk | one hard strike without plucking, holds between rocks |
| 잉어 | bay of drowned trees, warm afternoon to evening | tests the bait long, slow, then runs very far |
| 붕어 | quiet shallows, dawn | float lifts a little instead of sinking, circles |
| 빙어 | shoals off the island, cold mornings | tiny trembling, many in a row |
| 자치 (legend) | deep middle of the lake, dusk to night | one fish; long heavy runs, sulks; only let go |

## Left, in order
1. Assets/Scripts/Fishing/Species.cs: table (water, depth, hour, day of season, weather, size, bite, fight, rarity, taste for float / fly / lure / baits). Move Angler.Choose into it, same odds for today's five, test in Assets/Tests. Commit alone: another agent edits casting and rigs in Angler.
2. FishingSim: bite and fight from the table instead of `digger`. Keep the feel of the present five.
3. Models through Tools/make_fish.py (scan -> 3 LODs, bones, textures), drawings through Tools/make_notebook.py, prefabs in BodyBuilder.
4. Notebook (five fixed slots on two pages now), Kettle.White, Camper.roasts, keep / let go (none for protected), old saves.
5. Hints in the water with Rings and Shoal (Assets/Scripts/Wildlife/Water.cs).
6. One automatic catch and one hand picture per new fish.

## Where today's fish are wired
Angler: fields trout, minnow, char_, catfish; `shoal` order; Choose, Send, On(Landed), Show, LetGo. Also Notebook.Kinds / Long, PlacesBuilder names, BodyBuilder, BodyCheck, CampBuilder roasts, Camper, Kettle, make_fish.py (FISH, EYES, MOUTH), make_notebook.py (DRAWINGS).
FrameCheck, BoatPlay, PolishPlay and CatfishPlay name kinds or shoal indexes and set Angler's private `kind` by reflection: renaming it breaks them.

## How to check
None of its own yet. Pattern to copy: CatfishPlay.cs, stage `catfish` of `-campcheck`, started by Tools/check_polish.sh. Editor methods: Tools/unity.sh <Class.Method> "<success text>".

## Known faults and open points
- Brook.InPool covers only the pool under the fall, so 산천어 and 열목어 need a second water test.
- No season found yet in the code (that search had not been read when this was written).
- Where the source scans (.glb) for make_fish.py lie is unknown; a search was still running.
- Shared files this will touch: Angler, FishingSim, Notebook, Camper, Kettle, CampBuilder, BodyBuilder, PlacesBuilder, CREDITS.md.
