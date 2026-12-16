# Handoff: fly, lure, bait, changing the tackle

Branch worktree-agent-a37970846b364c4e6. Contains main e6364f3 and species 7a81622. Binding: float fishing feels unchanged, do not edit Angler.Choose(), no push, no regenerated world files, no deleting command.

## Merging
- `TackleBuilder.Add(player, ground);` last in WorldBuilder.Build, after BoatBuilder (and after Spring and Tarn), before SaveScene. Without it: no bait, no rod rest, float only.
- Shared files touched: Angler, FishingSim, FishingLine, Hands, FishingSounds, ChoreSounds, Forage, Pouch, StewSim (enum Food), CampSpot (enum Kind), Frame (key list), CREDITS.md. In both enums the new values must stay at the end in the order saved games know: keep Food.Caddis = 5.
- Untracked files that Add makes: Assets/World/tackle_*, bait_*.

## How it is built
- Scripts/Fishing: `FlyLine` (weighted chain, rod swing and stroke timing in its own 1/240 s step), `Chase` (a fish that comes, takes or turns away), `FishingSim` with `lure: true`, `Hook`, `Carry`, `Spooling`.
- Scripts/Tackle: `AnglerTackle` (partial Angler), `Baiting`, `Rods`, `Tube`, `TacklePlay`.
- Saves: parts `rods` and `bait`; missing means float rod, no bait.

## The one check on the merged game (about 10 minutes)
1. World with the Add line, then `Tools/unity.sh TackleBuilder.BuildCheck 'TACKLE PLAYER BUILT'`. Or `APP=/full/path/Game.app` before the next command to use another build.
2. `Tools/check_tackle.sh fly pool lure bait rods`. Each stage ends within 150 s; new folder Logs/tackle/<stage>-NN, report.txt without WRONG, sheet-N.jpg.

| Stage | Look for |
|---|---|
| fly (stream, noon) | pale line seen in the air and on the water without a long lens; fly-31 a trout at the fly; hooked, landed. Log `drag` should stay under 0.35 for some seconds |
| pool (dusk) | the same; the line must not glow |
| lure | line ends at the spoon, spoon hangs still after the change, lure-20 a fish behind it |
| bait | bait-hook-0..6: hook upright in the left fingertips, worm from the right, both to be seen |
| rods | rest near the fire, saves ok |

## Seen working before the last changes
Lure catch, worm catch, three finds, rods and saves (old save too). Fly catch once, in the first version.
## Changed since and never seen in the game
Fly: line brighter and wider, drag limit wider, tug when the back cast is straight, casting across the stream; in the last run (before this) the fly was cast well 14 m but nothing rose in 10 casts, because it dragged. Baiting hands turned round. Lure line end, lure after a change. Everything together with the new species.
## Never checked
From the boat, snag and release in the game, pool at dusk, letting go a fly-caught fish, sounds by ear, frame time.
## Weak
The back cast passes through trees behind. Stone for caddis is yellower than its neighbours. While turning a stone the open end of the right sleeve shows for a moment.
