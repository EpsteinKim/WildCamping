# Handoff: the water and the banks of the lower brook

Branch worktree-agent-a37970846b364c4e6, on integrate c8fb2b6. Needs a world build: the water meshes carry a new coordinate, and Stream a list of stones.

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

## Second round: banks, fly line
- Bank: the gravel mesh now lies 3 cm over the land and reaches 2.9 m out from the water (`StreamBuilder.Bank`). Vertex colour green says how far it has thinned out, and WetBed.hlsl cuts away gaps first, then darker stones. Under it the ground is painted as meadow, so GroundCover's tufts come up between the stones. About 500 small half sunk stones on the line, drawn with their lightest model. The plunge pool's rim does the same.
- WetBed now has a `clip`, also for the stones that share it. GPU not measured.
- Fly line: the yellow band was motion blur. A LineRenderer's mesh is new every frame, so its motion vectors are nonsense. All lines of the tackle have motion vectors off now. Width: 1.4 mm, or two pixels where that is more.
- Torn water in fly-02: that world was built at 11:57, before the brook fix. Gone in Logs/tackle/fly-04 (built with it).

## Time to strike (FlyLine and Chase run alone, 40 fish for each of 20 cases, currents 0 to 0.6 m/s)
- Seen before the take: 0.7 s under the fly and 0.5 s rising. After the take 1.7 s until it spits, the first 0.18 s too early: 1.5 s to strike. The same in every current, since the fish drifts along.
- Free drift before the line drags the fly: 7 s and more at 0.45 m/s and at 0.6 m/s across or up the stream; under 1 s at 0.6 m/s straight down, where 6 of 40 fish turned away.

## Open
- TacklePlay's fly stage can hang for ever in `while (chase.Since < 0.35f)`: turning the long lens by more than about 65 degrees in one frame moves the rod tip over 3 m, Angler hangs up a new line, and the fish is gone. Only the test does that. Add `&& Of("chase") == chase`. Left alone, the file is another agent's now.
