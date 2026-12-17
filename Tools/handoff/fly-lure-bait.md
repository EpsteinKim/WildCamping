# Handoff: fly, lure, bait, changing the tackle

Branch worktree-agent-a37970846b364c4e6. Contains integrate 5d8511c (tarn, shore plants, Appetite) and species 7b2939d. `Angler.Hunger` puts Appetite on all three rods. Binding: float fishing feels unchanged, no push, no regenerated world files in commits, no deleting command.

## Merging
- `TackleBuilder.Add(player, ground);` last in WorldBuilder.Build, after every other Add, before SaveScene. Without it: no bait, no rod rest, float only.
- Shared files touched: Angler, FishingSim, FishingLine, Hands, HandHold (Pinch), Arm (closed shoulder), FishingSounds, ChoreSounds, Forage, Pouch, StewSim (enum Food), CampSpot (enum Kind: Rod and Lure after Bath and Hung), Frame (key list), CREDITS.md. Food.Caddis must stay 5: saves hold the numbers.
- Untracked files that Add makes: Assets/World/tackle_*, bait_*.

## How it is built
- Scripts/Fishing: `FlyLine` (weighted chain, swing and stroke timing in its own 1/240 s step; `Lean` tips the rod 27 degrees out so the loop is seen; `Spoil` when a branch is touched), `Chase` (a fish that comes, takes or turns away), `FishingSim` with `lure` and `wooden`, `Hook`, `Carry`, `Spooling`.
- Scripts/Tackle: `AnglerTackle` (partial Angler), `Baiting`, `Rods`, `Tube`, `TacklePlay`.
- The fly line uses the rod's material, transparent in HDRP's sense, with `_ExcludeFromTUAndAA`: TAA wiped the moving loop out. It shines a little by day and not at night (ShowFly).
- `HandHold.Pinch`: thumb and index fingertip meet; the numbers come from a search over HandShape.Finger. Usable for any small thing.
- Saves: `rods` [in hand, on the back, 1 for the wooden minnow], `bait`. Missing or the older two numbers: fine.

## Looking without play mode
`Tools/unity.sh TackleCheck.Baiting "TACKLE SEEN"`, also `.Line` and `.Finds`: five 1440p pictures each, new folder Logs/tackle-edit/NN-name.

## The one check on the merged game
1. World with the Add line, then `Tools/unity.sh TackleBuilder.BuildCheck 'TACKLE PLAYER BUILT'`. Or `APP=/full/path/Game.app` before the next command.
2. `Tools/check_tackle.sh fly pool lure minnow bait rods`. At most 175 s a stage; new folder Logs/tackle/<stage>-NN, report.txt without WRONG, sheet-N.jpg.

| Stage | Look for |
|---|---|
| fly (stream, noon) | yellow loop opening to the left in fly-1NN-cast; a fish at the fly in fly-31; hooked, landed |
| pool (dusk) | the same; the line does not glow in the dark |
| lure | line ends at the spoon; lure-20 a fish behind it |
| minnow | floats after the cast, dives when reeled (depth in the report), comes up when left |
| bait | hook in the left fingertips, worm in the right; bait-hopper-leap, then caught by coming slowly |
| rods | rest by the fire, two lures on the bar, saves ok |

If no fish takes the fly: `drag` in the log must stay under 0.35 for some seconds.

## Never seen in the running game
All of this round: leaning cast, branch touch, minnow, hopper, pinch. From before: fishing from the boat, snag and release, letting go a fly-caught fish, sounds by ear, frame time.
## Weak
The line touches tree trunks and crowns as plain cylinders, not real branches. The hopper jumps in a straight arc without opening its wings.
