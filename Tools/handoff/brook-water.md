# Handoff: the water and the banks of the lower brook

## 2026-12-25, where it stopped (branch brook-water-1224; what follows below this section is of 2026-12-17)
Needs a world build. The boulder before the pool at 24.5 m stays (lead, 2026-12-25).

Done: shade over shallow water shows its bed (`hills` in StreamWater.hlsl), clots in white water, wet foot and broken foam line at boulders, gravel beside the steps let out along the brook, no pale leaves at brook-28's right bank, earth and shingle instead of the white cliff paint on the copse's slopes, the rain pool shows its bed at the edge. In real rain (clock 930.5) boulders have no milky gloss with shore's Sheen at 0.4.

Open, in this order:
1. Done 2026-12-28: the builder hands its pool heights to Brook (`Stream.pools`, `Brook.Pools`, set in Stream.Awake; a tool that looks at the saved world without play sets it itself, as RockScan's `float`). `Brook.Top`, `Level` and `Stands` give what is drawn, `Node.level` is the slope as before, `Dip` may be negative. In 20 pools from 20.5 m on, drawn minus Brook: medians -40 to 38 cm before, 0 to 3 cm after (lines `STREAM pool` in the builder's log). Places that bite: 8428 of 10110 with and without (`WADE bites`). What drifts and lies still goes by the drawn depth.
2. Done 2026-12-28: that boulder's top is level with the water (`up - 0.03`), and hides the lip and most of the gravel. WadeCheck: from below 14 of 184 on a stone (12 with the old low boulder, 16 with it 15 cm higher), beside 0 of 21, above 11 of 182, 492 m waded, no stop. A lure wound in 8 cm deep meets a stone from 10 of 11 stands there, as in the other cascade pools; before, from half of them or fewer. A strip of gravel is left beside its right gap.
   White shards like torn paper at upright stones (2026-12-28, done, StreamWater.hlsl only): white was laid by the depth of the water over a stone (12 cm in `white`, 5 cm in `line_`), which on an upright side is a solid strip that wide. `white` now takes only sides that lean back (lie.y 0.65 to 0.9), `line_` 2 cm. The mesh was not the cause: hiding `water` showed the shard to have the outline of the stone's side under water.
   Foam where the cascades land (2026-12-28, done; needs a world build): it was a sheet of snow. White now fades from where it strikes (`Struck`), the heap is 11 cm high, not 25 (`Tongue`), the wave behind it a third, and dark rents stay in the whitest water (`boil`, `Thrown`). Left: from beside, the pool at 24.5 m still steps down in front of the foam.
   Pools ending as a plate in the air (brook-34, 2026-12-28, done; needs a world build): the gravel dam of every row lay 17 cm under the water. Its head now stands 4 cm out of it but at the gaps (`rim` in Gravel). WadeCheck: from below 14 of 184, 492 m, no stop, 8428 places bite. brook-34 draws 448660 triangles, 427195 before: other boulders found room. Left: the lip of the wide right jet at brook-34 is still straight.
   Stones in rain and the angular lip at 24.5 m (2026-12-28, done, f5022ea6; needs a world build): stone is wet once, by the brook or by the rain (`Drenched` in Spray.hlsl, `dryer` in Boulder.hlsl), sides too, dark pebbles less, pale ones more. Not map's change in Rain.hlsl. Stones on the bank below the height of the water were painted as under water: brown, dry in rain. Each row of falls has dice of its own now. WadeCheck: 14 of 184 from below, 11 of 182 from above, 492 m, no stop, 8439 places bite. Left: a ledge of gravel with a drawn-out side at the right bank of brook-28, its pebbles still the darkest thing in rain.
   In a views file `stream` must be the FIRST line; anywhere else it does nothing and the old meshes are drawn.
3. brook-5, front jet: done 2026-12-28, the stones of the riffles' steps are 0.98 of their room, not 1.12, and no longer reach into the gap.
4. Done 2026-12-28 (needs a world build). Boulders lie on their broad side: the four pointed kinds stay out of the rows (`pointed`), tilt 4 to 16 degrees; those on the bank lie as the slope does, a third or more in the ground (`land` in Stone). Stripes: not the picture laid from above but `Spread` (RockTint.hlsl), which stands still on a 45 degree slope that rises towards (0.6, -0.8); there Ground.hlsl takes moss and tufts from the plan (`at`). GroundCover.Moss still reckons with Spread, so on such banks its cushions need not lie on the painted moss. The bed before a lip is wet stone, not silt. WadeCheck: from below 14 of 184, beside 0 of 21, above 12 of 182 (11 before), 492 m, 8439 places bite. The fish's boulder at 24.5 m lies at up - 0.08: at - 0.03 the broad kind gave 16.
   Left: a small striped patch under the large boulder of brook-34 and one at the right edge of brook-46; the ends of that boulder still stand a little free.
5. brook-5: hard rim of the moss on boulders (Boulder.hlsl, shore's); a flat yellow disc at the right edge, a moss cushion as it seems (forest-art's).
6. Rings of the rain on the pool are seen only near by; white water of brook-3 in clear weather reads a little as torn paper.
7. Fifty trees beside the falls: 24905 triangles in one shadow map, the largest casts to about 327 m by calculation. Frame time not measured, nor that of the water shader (white water within 15 m reads its noise 4 times instead of once, steep thin water twice more).
8. Judge 15 (2026-12-28, blind, 4 photographs among 8): told all four renders from photographs; brook-5 6, brook-46 5, brook-34 4, brook-28 3.5 of 10. Worst first: gravel steeper than it can lie, and its knife-straight edge against the grass (brook-28 right: the bank that holds the pool is higher than the meadow; rounding the heap twice did not help, the way up runs there, so no stones may lie on it); falls hang before the rock as ribbons instead of clinging to it; boulders perch instead of being sunk among cobbles; foam patches without direction; a tree grows through the boulder at the right of brook-34; pale chips float over the grass at brook-28.
9. Done 2026-12-28: the sharp dark roof at brook-28's right was the gravel sheet itself, cut off 0.4 m from the water where the ground still lay 0.6 to 1.2 m below it. Gravel now thins out only where the ground is close under it. Do not raise the ground there in Dig instead: from 0.1 m on, 74 places fewer bit, from 0.9 m on still 12.
10. Judge 16 (2026-12-28, blind, opus, the same 4 photographs): all four renders told again; brook-5 5.5, brook-46 5, brook-34 3.5, brook-28 3 of 10, no better than judge 15. Worst in three of four: the steep walls of painted gravel, drawn out on their crests and at brook-34's lower left. Wanted: real stones half sunk along the margin and gentler banks. Then: glassy water at the lip that clings to the rock; the tree through the boulder at brook-34's right.
   Ground steeper than 45 degrees wears turf and moss from its side (`bank` in Ground.hlsl), no more reads than before. WadeCheck at 7000cf98: from below 15 of 184, beside 0 of 21, above 12 of 182, 492 m, no stop, 8439 places bite.
11. Banks and falls (2026-12-28, 5ba51875 to this commit). The banks of the cascades are covered with real stones (StreamBuilder, rng 61), the first pass lays steps at brook-28. The falls: `Drape` in StreamBuilder.Tongue lets each thread of one skin fall and slide along the stones it meets; `Thrown` in StreamWater.hlsl shows the stone through it and whitens it with the way fallen. Film: WLitEfCRrOI at 40 s, pu20xcb64Mo at 40 s: the places where the stone shows stay, only the threads run. Do not fray the sides more (n125: torn cloth again). By night: `Taken(1.6)` there and `pow(SkyShare(), -0.35)` in Fall.shader; the white had no emission, it kept too much of the raised sky.
12. Judge 17 (blind, opus, same 4 photographs, on 0cb32e3b, whose falls were frayed too much; mended after it, not judged again): all four renders told; brook-5 6, brook-46 5, brook-34 4, brook-28 4. Open: boulders that stand on their tip or hang over the bank (brook-5 right, brook-28 right, brook-34 left), upright pebble walls (brook-34 lower left, brook-46 right), no drops or splash to be seen at the foot, the glass edge of the pool over brook-28, wax-like folds of the mountain, the great fall as two ribbons.

Tools: `RockScan.Look` reads Logs/rocks/views.txt; lines `stream` (brook anew in memory), `hour H`, `hide <renderer>`, `set <shader value> <number>`, `float <right> <along>` (a stand-in at Brook.Level, not the game's float), `brook-<name> across height along across height along`. Views: brook-28 0.4 1.8 29 0 0 20; brook-34 -1 1.8 39 0.6 0 32; brook-5 2.4 1.65 66 -0.3 0 58; brook-46 2.6 1.7 51 -0.5 0 43; brook-3 -2.6 1.65 304 0.3 0 294; brook-1 3.2 1.65 425 0 0 415; brook-pool 2 1.65 299 0.3 0 293.
Others in StreamWater.hlsl: `RiseRings` is notebook's (its time is also in Water.cs `Carry`), `OpenNight` shore's.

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

## 13. The great fall and the riffle on the small land (2026-12-29)
- Reference: film 2BxzuvIKsOA at 43 s (a fall into a pool; its size was not found out). Its body is white from edge to edge, the dark rents run aslant and move down with the clumps, no single drops are seen from the pool, the foot is white down to the water.
- Fall.shader: clumps shorter and aslant, the other way in each sheet; `body` fills the middle; the sides bulge with every clump (vertex); `facing` takes away a sheet that turns its edge; drops at most 2 cm; `dust` keeps the foot white. Above the step `cover` is 0.72 of what it was, or the sunlit jet was a cream ribbon.
- `_FallShade` was set in `Stream.Update` only, so every picture of the fall before this day (RockScan) showed it without sun. `Light(true)` sets it now. `_FallSun.w` is 1 for the sun, 0 for the moon: only the moon's light is dimmed by SkyShare.
- Riffle (StreamWater.hlsl, `boil`): soft threshold, grain drawn out along the run, foam 0.82 as white as in the pool. With grain that is not drawn out it is a carpet of white dots.
- `PlacesBuilder.Casts` is worked out when asked for: `StreamBuilder.Again`, WadeCheck and `stream` pictures threw on the small land.
- WadeCheck there: 2890 places, 2427 bite, 2828 fly, the same with and without `pools` (there are none: drawn water is Brook.Level); 131 m waded, no stop, no narrow place.
- Judge 18 (opus, small stills): all four renders told. Whole / water: noon fall 5/5, foot 5.5/5.5, steps 4/3, run 5.5/4. Its two remarks on the upper jet and the ledge's mist were mended afterwards and not judged again. Open: the foot meets the pool in a line, without a churning mound; mist is smoke, not droplets; rock beside the fall looks dry; in the steps the water is a film on the rock without a body of its own, foam does not follow the stones.

## 14. Steps and quick water (2026-12-29, 723de38a)
- The small land has no `rows`: Tongue, Drape, Heap, Springs and `level` never run there. Its 21 steps (0.10 to 0.22 m) are drawn by the mesh of Water() alone.
- Collars() in Water(): by the true outline of the stones (Crest at every point) a raised white collar upstream, a thinner one along the flanks, a smooth dark tongue behind. After `drawn`, so Agree and Brook.Pools do not hear of it.
- Over a step the drawn water falls in a bow (`past_`); Brook.Between, which fish and feet go by, is as it was. White begins 6 cm before it lands.
- The two triangles in the pool at 15 m were no water: the sill of the step stood between two gaps as a tent of gravel, for the bed's points lie 0.55 m apart and the gap fell 2 m within 0.25 m. Now 0.6 m within 0.8 m. This is the bed's collider too; WadeCheck was not run after it.
- Judge 19 (opus, same four places, whole / water, before in brackets): noon fall 6/5 (5/5), foot 6/6 (5.5/5.5), steps 4/3 (4/3), run 5/4 (5.5/4). All four told. The steps did not gain: the slabs there lie just under the surface, so water has no body and no level surface between the steps. That is the shape of bed and stones, not the shader.

## 15. The slabs in the steps (2026-12-29)
- They came from Boulders' loose bars: a stone meant to be 0.15 to 0.45 m wide was made larger until it reached from the bed to the surface, so up to 3.4 m wide. After the bars and before the step boulders, 15 of them (0.8 m and wider, 8 to 28 m) are now drawn 0.4 to 0.75 m wide and stand on the bed. `stones`, which the current and with it the seams and the fish go by, is untouched.
- `WadeCheck` also writes every place by itself to Logs/wade-spots.txt (holding places, bite, fly, seam, stone near the bottom and just under the surface); the line `wade` in RockScan's views does the same on the brook of the pictures. Before and after, 2612 places: holding places, depth, bite, fly and seam all the same. A stone within 9 cm of a hook near the bottom: gone at 66 places, new at 2; just under the surface: gone at 30, new at 8; all between 9 and 27 m, none elsewhere. 131 m waded, no stop, no narrow place, with the gravel of section 14.
- The froth line along a stone (`line_`) comes in beads and fades: unbroken it was a white string.
- Judge 20 (opus, whole / water, before in brackets, but among fewer pictures than last time): steps 5.5/4.5 (4/3), quick water 5.5/4 (5/4). Both still told. Open: foam reads as flecks on a surface instead of air in falling water, densest at the drop and fading downstream; no boil at the foot of a step; in the quick water the water between the stones has hardly any body.

## 16. What the build of d93f1493 showed at the fall (2026-12-30)
- Grid of dots in the mist: its faintest layers were thinned by a pattern that changes with every frame, for history to smooth; the game is drawn at 67 % and history is kept off where water falls (stencil), so the pattern stayed. Now they fade out softly, no pattern (Fall.shader). A faint weave is still in the falling sheets themselves, from the enlarging without history.
- Bow: 0.3 of the sun instead of 1.4, narrower, no second bow, fading at the pool and 3 to 7 m above it.
- White bar in the pool: the fall's mirror image (StreamWater, `seen`) ran on whole to where the pool's mesh ends. Now torn by the chop and gone before 11.5 m from where the fall lands.
- Wet rock: `Damp` in StreamBuilder reaches 23 m aside at the foot and 10 m above, in streaks. It is vertex colour: seen only after the world is built anew. WetWall smoothness at most 0.66: 0.5 was tried, the sun's sheen then lay over all of it and it looked dry.
- Foam: `air` in the brook is now a milky cloud under the surface, densest where it lands (up to 0.52), torn by `heads`; the froth on top has softer edges. By night and in rain looked at once, nothing shines.
- No geometry, layer, material, texture or shadow added; one noise pattern a pixel less in the mist. WadeCheck not run again: no stone, bed or height changed. Frame times not measured.
- Judge 21 (opus, whole / water): steps 6/5 (5.5/4.5), quick water 7/5 (5.5/4), fall from the game's place at 17:30 5/4 (new view), foot at 17:30 5/5 (6/6 at another hour). All told. Open: mist brown like dust in the low sun and in puffs; foam at the foot of the fall in hard flecks; wet rock in the low sun like foil; the cliff's forms look melted.

## 17. Mist, foot and wet rock once more (2026-12-30)
- Mist: sun part 0.6 towards white and brighter in the thick of a puff, sky part 1.45 to 1.65 times and cooler, both by day only (`_FallSun.w`); by night as it was, looked at once.
- Foot of the fall: the same `air` and `heads` as in the brook (section 16), softer edge of the froth, no mirror where it is full of air (that was the blue flecks). The hot spring (WARM) is untouched.
- Wet rock: normal 0.55 towards the smooth one where wet, smoothness at most 0.76. 0.8 was tried: polished bronze. Only partly mended: glints are fewer and broader, but in the low sun still foil.
- The weave in the falling sheets, NOT mended. It is neither dots nor the picture's repeat: measured period 3.1 pixels up and down. HDRP's TemporalAntialiasing.shader gives pixels with stencil bit 2 (`_Mark`) the nearest pixel of the small picture, no filter, so at 67 % two pixels lie on three as 1 and 2. Precise tilts (`near`) and softer reads of the picture did not change it.
  To try: `m.SetFloat("_Mark", sheets ? 0 : 2);` in StreamBuilder.Air. Air is called by Add only, not by Again, so `stream` pictures do NOT show it: set it on stream_sheet.mat in RockScan too, or build the world. To look for: whether the water smears. The bit has been there since 088f4af6.
- Judge 22 (opus, whole / water): from the game's place 17:30 5/4 (5/4), foot 17:30 4.5/4 (5/5), from the game's place at noon 5.5/5.5 (new). All told. It says: far too much mist, in two puffs left and right; pool too still; froth at the foot grainy like gravel; rock beside the fall not dark enough.
- No layer, material, texture, shadow or triangle added. Frame times not measured. No stone, bed or height changed.

### The cliff that looks like melted clay (not touched)
- Tools/make_fall_wall.py: nine pieces of two scans (Poly Haven rock_face_01 `broad`, rock_face_02 `bedded`, CC0): recess, left and right shoulder, brow, left and right above, left and right end, left top; behind them StreamBuilder.Face's own wall; blocks from the boulder scans at the foot. 56,613 / 28,323 / 13,418 triangles, one material (WetWall).
- Likely why: each scan is drawn 3.0 to 4.4 times its size, so its cracks are as wide as an arm and its edges as round as pillows; `unfold` evens out what doubles back; then it is decimated to 43,000 + 14,000 over a wall 34 m high. The shader's fine grain cannot give back sharp edges.
- A mending: more pieces at 1.5 to 2 times their size, sharp edges and joints kept, the big shapes as they are; far LODs as now. At the same triangles a square metre that is about four times as many pieces, but no more triangles, as long as the budget is cut by what is seen (the script does that already). No new material. Rough guess of the work: one round for the script and grey pictures in Blender, one for Unity with a world build.
- What it could touch: the mesh is also the collider: the way up to the ledge (WAY), the blocks in the pool, where lines and lures strike. So the lists of WadeCheck before and after (section 15), and the holding places stay as they are, for they go by Brook.
