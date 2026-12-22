# Shore: looking into the water, and the edge of it

Branch `shore-1222`. Pictures: Logs/shore/NN (not in git); 01 and 02 are from before.

## Main has to add
In WorldBuilder.Build, after TackleBuilder.Add: `ShoreBuilder.Add(player, ground);`. A second call replaces the first. Without it only the beds, the foam and the bait stone change.

## Done
- Beds (Ground.hlsl for lake, pond and tarn; WetBed.hlsl for brook and plunge pool): lit under water instead of black and glittering, stones filmed brown, silt further down.
- Brook: silt lies where `Brook.Pace` is slack, so the pale tail behind each of `StreamBuilder.Blocks` is where trout hold. No lie was moved. Vertex blue now means wetness up to 0.5 and depth above it; use `StreamBuilder.Damp`.
- Foam lane (LiesBuilder.Foam, FoamSkin): thin broken threads of bubbles 2 m out and at the water's edge, none where the boat is drawn up. FoamLane.line, which the fish read, is as it was. Editor pictures show it as at 5 m/s of wind, an ordinary afternoon; in the game it fades with the wind and is gone below 1.5 m/s.
- ShoreBuilder: cobbles along the waterline of the camp's shore, the tarn and the plunge pool; a line of straw, leaves and twigs above the water; driftwood; sunk leaves behind the brook's stones. Models and grain come from Tools/make_shore.py, no source.
- Bait stone (TackleBuilder.StreamStone): the stream's material cuts away meshes without vertex colours, so the stone in the hand was invisible. It has its own material now.
- Dead firs (Tools/make_dead_firs.py, no longer in make_places.py): the old model had lost the branches that bore its twigs, at every level of detail, so all 26 trees had twigs in the air. Branches are now grown from inside the trunk, once per level. Positions, colliders and haunts are as they were.

## Look for in the built game
- Frame time at the camp's shore and at the tarn: not measured. Cobbles and litter cast no shadows, in 16 m pieces that stop at some 90 m and 30 m.
- Pieces of litter or cobbles popping while walking.
- The bait stone in the hands when turning stones for larvae.
- The silt tails in rain and at dusk.

## Weak
- No light net on the lake's bed in edit mode, although WorldBuilder.Lake has caustics on. Look for it in the built game before adding one to Ground.hlsl.
- The walking check covers the camp's shore only, not the tarn or the plunge pool. Cobbles have no colliders; at the pool two pieces of driftwood do.
- Undercut banks were left out on purpose: no fish holds there in the code.

## Checks
`Tools/unity.sh ShoreCheck.Lake "SHORE SEEN"`, `.Running`, `.Evening`: pictures. `Tools/unity.sh ShoreCheck.Walk "SHORE WALKED"`: the player's body along 100 steps of shore each way, with and without the new colliders.
