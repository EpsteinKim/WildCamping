# Handoff: fly, lure, bait, changing the tackle

Branch worktree-agent-a37970846b364c4e6, based on main cc26e72. The task text is in the order of the main session; the points that bind: the float fishing must feel unchanged, do not edit Angler.Choose(), stay out of Spring, Notebook and CookingSim, no push, no regenerated world files.

## State
Nothing is built yet. Read so far: the rules, PLAN, CONTENT, MOTION, Angler, FishingSim, FishingLine, Hands, HandHold, Forage, Pouch, Camper, Chore, Save, FishingTests. World not rebuilt, no Unity run, no test run. Species.cs did not exist on any branch when I looked (2026-12-16).

## Design (intended, untested)
- Assets/Scripts/Fishing (own asmdef, no scene access): `FlyLine.cs`, a rope of heavy points with a fixed 1/240 s step like FishingSim: weight, air drag stronger across the line than along it, floats on water, carried by the current per point. The loop must come from the rod tip stopping, not from an animation.
- `LureSim.cs`: sink by time, rise by reeling, flutter on a pause, dart on a twitch, snag and release; follow, bump, take.
- Both hand over to FishingSim for the fight once a fish is hooked, so landing, keeping and releasing stay one path. FishingSim has no entry for that yet: SendFish starts at Approaching and needs a wet hook.
- Angler keeps the rod, input and landing, and branches by a method enum (float, fly, lure). The float branch keeps its numbers.
- For Species: Angler shows method and bait as two read-only properties; the species code reads them through one call. Agree on its form with that agent's first commit.
- Bait: new Food values at the END of the enum (Pouch saves them as ints), with a name in Pouch.Names and a shape in pouch.shapes, set in CampLifeBuilder. Finds grow in Forage.Grow; its random draws are ordered, so draw new ones after the old or existing finds move.
- Rods at camp: a Chore plus a CampSpot, like the other camp things. Camper switches Angler.enabled, so changing must go through it.
- Save: new parts (`rod`, `bait`) with Save.Part; a missing part falls back to the float rod without bait, so old saves load.
- Scene setup: Assets/Editor/TackleBuilder.cs, `Add(player, ground)`, to be called after CampLifeBuilder.

## Left, in order
1. Rebuild the world once (WorldBuilder.Build, success text "WORLD BUILT"), look at the float fishing as it is.
2. FlyLine and its tests at 30 and 120 fps; fly in Angler, left hand on the line in Hands; commit.
3. LureSim, tests, snags at Sites.Bay; commit.
4. Bait, finds, baiting with the fingers; commit.
5. Rods at camp, changing, save, hints; sounds with CREDITS.md entries; commit.
6. Merge the Species.cs commit when it exists. One automatic catch per method, picture series: fly cast, rise, retrieve, baiting.

## How to check
`Tools/unity.sh <Class.Method> "<success text>"`. Existing tests: Assets/Tests/FishingTests.cs. No check of my own exists yet. Pattern for an automatic catch: Assets/Scripts/Camp/CatfishPlay.cs (Angler.bot, Hold, Reel).

## Known faults
None of mine, as there is no code. Risk: Hands draws the left hand only for crank, butt, landed line and release; stripping needs a new job there.
