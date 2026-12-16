# Handoff: fly, lure, bait, changing the tackle

Branch worktree-agent-a37970846b364c4e6. Merged: main e6364f3, species c675abd. Binding: float fishing feels unchanged, do not edit Angler.Choose(), stay out of Spring, Notebook and CookingSim, no push, no regenerated world files, no deleting command at all.

## How it is built
- Assets/Scripts/Fishing (no scene): `FlyLine` (chain of weighted points, rod swing and stroke timing inside its fixed 1/240 s step), `Chase` (a fish that comes, takes, or turns away; for fly and lure), `FishingSim` with `lure: true`, `Hook` (fish straight on the line), `Carry`, `Bank`.
- Assets/Scripts/Tackle: `AnglerTackle.cs` (partial Angler: fly, lure, changing, bait on the hook), `Baiting` (Chore), `Rods` (Chore, E at the rest, Q swaps), `Tube` (small meshes), `TacklePlay` (automatic play).
- `Angler.Here()` passes `offer` to Species. Streams outside the plunge pool count as Waters.Fall.
- Bait is Food.Caddis, Worm, Hopper, Scrap, at the end of the enum. Forage grows it in `Bait()`, after and apart from the old finds.
- Scene: `TackleBuilder.Add(player, ground)`, last in WorldBuilder.Build, after BoatBuilder. Saves: parts `rods` and `bait`.

## Works, seen in an automatic run
- Fly: first version hooked, landed and kept a trout in the stream. The line was too thin to see then, and recasting a long line failed; both changed since, not yet seen again.
- Lure: cast, sunk, followed, taken, landed, kept.
- Unit tests 89 of 89 before bait was written.

## Written, not yet run
Bait finds, baiting the hook, the rod rest, Q, save and old save.

## Left, in order
1. Run stages rods, bait, fly, pool, lure; look at the sheets; fix; commit.
2. Merge the species branch again when it has new commits.
3. Report.

## Check
`Tools/unity.sh TestRun.All "TESTS PASSED"`. `Tools/unity.sh TackleBuilder.Again 'TACKLE PLAYER BUILT'` (needs a world built with this code's base), then `Tools/check_tackle.sh fly pool lure bait rods`. Each run writes a new folder Logs/tackle/<stage>-NN with sheet-N.jpg and report.txt.

## Weak
The back cast does not hit trees behind. Rings on the water are drawn only on the lake near the player. Sounds are the existing CC0 fishing sounds at other pitches.
