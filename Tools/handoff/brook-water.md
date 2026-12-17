# Handoff: the water of the lower brook

Branch worktree-agent-a37970846b364c4e6, on integrate a138462. Needs a world build: the water meshes carry a new coordinate, and Stream a list of stones.

## Cause of the stripes
StreamWater.hlsl multiplied the metres from the spring (up to 467) by a share that changes with the speed. The further down, the more each small change of speed pressed the pattern together: 2 times at the pool, 58 to 67 times at 400 m. The builder stored the speed in steps of a whole node, so pressed and whole bands took turns every 25 cm.

## Now
- `Brook.Node.laid` is that share summed up along the stream. The mesh has it in uv.y. The pattern lies 0.55 to 0.93 times on a metre everywhere.
- One speed for all: `Brook.Pace` (middle, slower at the banks, nearly still behind stones), `Brook.PoolPace` for the plunge pool. The mesh draws it and `Brook.Drift` carries float and fly with it. Before, they drifted at about a third of what was seen. After rain both go faster (`_Brook.z`).
- Wading still uses `Brook.Push`, unchanged.
- FishingSim: in a current a fish on its way keeps up with the bait. Without a current nothing changed.
- Riffles break where the water is thin and quick, glides are smooth, every 10 to 17 m in the meadow a block stands out of the deeper water, with slack water and a seam behind it (StreamBuilder.Boulders, Blocks).
- Hot spring: under WARM the shader is the same arithmetic as before, with its own time. Its mesh is untouched.
- GPU: no texture read added. A few dozen more stones in meshes that were there.

## Look at it
`Tools/unity.sh BrookCheck.Noon "BROOK SEEN"` and `BrookCheck.Dusk`: five pictures at 1440p in a new folder Logs/brook/NN-name. It makes stones and water anew in the saved scene without saving it, and fails if what is drawn and what drifts differ by more than 0.4 m/s (0.06 measured).

## In the merged game, look for
- fly: does it drift as fast as the ripples beside it; is there still time for a rise in a glide (0.35 to 0.6 m/s); the stripes gone at the mouth (stage bait, caddis stone)
- pool: the float below the fall goes outwards more slowly near the rim and quicker near the fall than before
- GPU cost was not measured. Hot spring was compared as text, not in a picture: the saved scene here has none.
