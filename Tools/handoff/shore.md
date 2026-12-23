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
- Plunge pool: `Brook.Channel` had heaped a dry gravel bar into it, 2 to 5 m in from the outflow, where the pool is 1.5 to 2 m deep; every build so far has it. Gone, so the world must be built anew (terrain heights). The stream opens the sill, the bottom shows, soaked stones reach about a metre out of the water. The terrain under the pool lies 15 cm below the stones. SpeciesPlay and HoldingCheck stood on the bar and now stand on the bank (Place(-4, 18.8)).
- Rock behind the fall: blocks run into each other (`Relief`) instead of ending a column wide, which drew black steps. Wet moss is matt and grows closer to the fall. The black wall in older pictures was ShoreCheck not telling the shaders the fall's light; it does now.
- Foot of the fall: white water reaches further out, the boil is higher (`StreamBuilder.Pool`) and waves run out from it, gone 7.5 m away (StreamWater.hlsl). The flat strip with hard edges was only ShoreCheck: it drew the fall anew for each of its 28 renders, all on top of each other. It draws once now, with near sheets, drops and mist, and renews the light of the sky, without which all shade was too dark.
- Cobbles on the lake's shore lie in groups (`ShoreBuilder.Groups`): a few large ones let into the gravel, smaller ones about them, bare gravel between; close together on points, few in bays. 324 stones where 374 stood in a row, 47557 corners instead of 68000. Pictures: `ShoreCheck.Cobbles`.
- Straw and leaves with one end on a rock and the other beside it were drawn out into upright blades up to 1.6 m high, mostly at the tarn, none within 130 m of the camp. `Bit` leaves them out now.
- Clear water: `ShoreCheck.Boxes` puts a dark and a white box 15 cm down, 4 m from the eye. Tarn stays at 8 (16 only sharpens the line where the bed ends), Mirror pond 5 to 12, the plunge pool shows the dark box in sun and in shade as it is. `ShoreCheck.Clear`: the camp shore and the bay in the clearer lake, no hard edge or stretched stones found.
- Light net on the beds of lake, pond and tarn (`Net` in Ground.hlsl), 4 cm to 4.5 m deep, gone 28 m from the eye. Day.cs sets `_LightNet`: from 8 degrees of sun up, full at 30, less under cloud. Pictures: `ShoreCheck.LightNet`.
- Rain's curtain (Veil.shader): the front was a flat wall in beige, so looking along it just after it had passed cut the sky in two. It runs in tongues now, sets in more slowly the further off it is, and is cool grey. At the eye it keeps the hours of Weather.Fall. Pictures: `ShoreCheck.Front`, `.Coming`.
- The brook draws its own net of light (StreamWater.hlsl); it is now tied to _LightNet like the lake's, and gone at night, in rain and under a low sun. Under closed cloud (Weather.Sun <= 0.02) sun and moon make no highlight (Day.cs): the sun stood in the brook as a white disc in the rain.
- Lake in rain, far off: one random tilt per pixel sparkled white and black. Rings.hlsl now lets the tilts end where a pixel holds several patches and keeps their mean (leaning to the eye); Veil.shader lays the rain's grey thinly on the lake from 8 to 24 m on (from 4 m it washed out rises at 15 m; from 12 m a dark band stands where the mean leans but no grey covers it; both by distance alone left hard-edged patches of sky at dusk). Less smoothness was tried: under 0.9 the lake loses its screen reflections along a line and turns to brown earth. Tarn and pond get the first only. Pictures: `ShoreCheck.Matte`.
- Rises in the rain: `HoldingCheck.LightRainRings`, `.FullRainRings`, `.LightRainDusk`, `.FullRainDusk` (rings at 8, 15, 25 m and the float at 12 m through a long lens; `-all` as the bare eye sees it). The random tilts of the drops are 0.1 to 0.18 steep now, not 0.4: they, not the grey, hid the ring at 8 m from the bare eye in full rain. At 15 m a rise shows in stills only through the long lens.
- Tarn in rain: nothing to mend. The brown water and the light rim at dawn were in the check's pictures only: Mirror does not run without playing, so the water mirrored the bare brown cloud wherever the screen gave no reflection, and the rim was where the two met. `MirrorBuilder.Take` now does Mirror's work for pictures, for one hour a run: `ShoreCheck.TarnNoon`, `.TarnDawn`, `.TarnClear`, `.MatteNoon`, `.MatteDawn`, `.MatteNight`, and all of `Look`. Strips of several hours still go without it: do not judge the colour of still water by them. In the game it can show for the moment after a leap in time until Mirror has its new picture.
- Seen again with it: the rain's grey on the far lake stays right (without it a dark mauve band at noon in full rain), and rises read better than first judged, at dusk too.
- Evening (18:00) seen at the camp's shore, brook and tarn: nothing left to mend.
- Bench has the views `tarn` and `bay`.

## Look for in the built game
- The brown blade in Logs/input/play-06 to 08 (net) was the check's own fault: it chose its stand by the ground's height, inside the boulder rock_4 at the shore. From within only a fold of the rock is drawn. `InputPlay.Open` now asks for open sky over a stand (InputPlay, PadPlay); InputPlay and TacklePlay write NOTE when they put the player under or into something. Look: the net pictures at the new stand.
- Inside a boulder: on foot nobody gets in, but a save older than the boulder, or the boat drawn up with the feet behind it, can put one there. `Walker.Free` (Frame.Take, Rower.Done) sets one on its top if that is flat, roomy and less than 2.2 m up, or else on the nearest open ground at most 5 m higher or lower. Rocks, hollow logs and the cairn only; the body gets out of solid shapes by itself. Checks: `BuriedCheck.Saves` (what must move and what must stay), `BuriedCheck.Shore` (ways in).
- The light net in motion, whether fish in the shallows are still seen through it, and its cost.
- Seen as strips in the editor, not yet moving in the build: `ShoreCheck.Pass`, `.Bow`, `.Night`, `.NetLake`, `.NetBrook` (one sheet each).
- Best seen in `-tacklecheck` with the stage `pool` (stands at the outflow, casts to the fall, plays and lands a fish; 18:36) and the Bench view `fall`.
- Whether the waves from the fall move well and leave the rings of rising fish readable: only stills were seen.
- Plunge pool: casting from the bank to the fall and landing a fish at the outflow, now that the bar is gone; the stance of SpeciesPlay's lenok picture; HoldingCheck's fly casts into the pool (not run).
- Frame time at the camp's shore and at the tarn: not measured. Cobbles and litter cast no shadows, in 16 m pieces that stop at some 90 m and 30 m.
- Pieces of litter or cobbles popping while walking.
- The bait stone in the hands when turning stones for larvae.
- The silt tails in rain and at dusk.

## Weak
- Rocks standing in the lake (World/rock_N_look, shader Wet) have no wet colour under water; since the lake is clear (absorptionDistance 12) their sunken side looks pale and lilac.
- Plunge pool at noon: the wall's shadow cuts the water in two; the sunlit shallows are very bright. The front of the ledge behind the fall is smooth.
- Light net: only the terrain's bed has it, not cobbles, sunk rocks, plants or fish, nor the brook. It moves by the clock, not with the waves one sees. HDRP's caustics (WorldBuilder.Lake) stay on but only brighten the bed evenly.
- The walking check covers the camp's shore only, not the tarn. The way behind the fall: `ShoreCheck.Fallside`, passes on both sides. Cobbles have no colliders; at the pool two pieces of driftwood do.
- Undercut banks were left out on purpose: no fish holds there in the code.

## Checks
`Tools/unity.sh ShoreCheck.Lake "SHORE SEEN"`, `.Running`, `.Pool`, `.Evening`: pictures. `Tools/unity.sh ShoreCheck.Fallside "LEDGE CHECKED"`: results in Logs/ledge.txt. `Tools/unity.sh ShoreCheck.Walk "SHORE WALKED"`: the player's body along 100 steps of shore each way, with and without the new colliders.

## The three rods (2026-12-23, branch rods-1223)
- `Tools/make_rods.py` makes them in Blender (6 min with the baking; `quick look <folder>` 25 s a rod for a first look). Each rod is built twice: fine, to be baked from, and light (`LIGHT`) for the game; screws, knurls and threads are only in the pictures. `RodBuilder.Make()` puts them together as Assets/Art/Rods/rod_float, rod_lure, rod_fly.prefab, each with a `RodModel`. Order: float, lure, fly.
- z of the tip ring / where the blank starts to bend: float 3.70 / 0.36, lure 1.99 / 0.285, fly 2.695 / 0.235 m. The hand's middle is at z 0.152 on all three; the grips run on behind z 0.
- `RodModel.Lay(at, eye)` bends 32 bones, close together at the grip so that the arc starts right above it (reference-rods.md); RodCheck logs ROD BEND (off the curve, steps, corners) and ROD WRONG past the limits. `Bent(point)` tells where a point of the straight rod lies now. Blank and guides are skinned, nothing is rewritten each frame. `guides[]` are the rings' middles, the last is the tip ring. The far blank is thickened to about a pixel, the guides are not.
- Pictures: `Tools/unity.sh RodCheck.Eye "RODS SEEN"`, `.Close`, `.Rings`. The bend in them is the check's own, not the game's.
- Not joined to the game yet: Angler needs `public RodModel[] rods` (method), WorldBuilder a call that fills it (main). Until then the old rod shows.
- `left` is the other hand's place, `tail` the butt's end (behind z 0), `fork` the underside of the blank where a rest takes it. To lay a rod: turn = LookRotation(fork place - butt place), then move it so that `tail` lies on the butt place (RodCheck.Laid). With z 0 on the ground, as Angler.LayDown does it for the old rod, the grip and the reel go into the earth.
- The line: `Thread(points)` after Lay gives its way from the winding (`wound`) over the `roller` and through every ring to the tip, `guides.Length + 2` points. On the spinning reels `wound` goes round with the rotor. Seen from close by: `RodCheck.Ends`.
- Near, the shadow comes from the far model (`_shadow_far`, ShadowsOnly), 2 to 4 thousand triangles. In editor pictures switch off every SkinnedMeshRenderer whose name ends in `_far`.
- One picture of cork serves all grips by the place along the rod: hands have soiled it round z 0.14, -0.12, 0.05 and 0.24.
- More pictures: `RodCheck.Evening` (19 h), `.Night` (lantern at the feet), `.Rest` (laid on the bank, near and far model).
- Weak: frame time not measured (28 to 40 thousand triangles a rod near, 3 to 5 thousand far). At 19 h against the light the rod in the hand is nearly a silhouette. Not seen: with hands on it, moving; the left hand holding it at the landing.

# Night and dusk (branch night-1223)

`Tools/unity.sh NightCheck.<Dusk|Late|Cloud|Moon|Dark|Dawn|Lamp> "NIGHT SEEN"`: 2560 x 1440 at the game's lens, one moment a run, Logs/night/NN; the log says how much of the lower half is under 8 of 255. Strips now against new: Logs/night/strips (left column now). In the "now" camp pictures the white pillar is the check's own fault (smoke still lit by the evening sun).

- Day.cs: at night the exposure sits half a stop higher (compensation -0.5, was -1; 0.3 darker under cloud) and the sky's light on the ground counts 9.1, was 5.1. In twilight (sun 1 to 16 degrees down) half a stop more and a cool filter: HDRP's twilight is brown.
- Lantern: `beam` is now a point light with a cube cookie made in Lantern.Spread, dim downwards so that the ground is even to some 5 m; it burns while the lantern stands (0.6 m over the flame) as well as in the hand, where none goes back to the arm. The flame's own light is 3 cd, was 14: it burnt hand and sleeve.
- The lantern goes in the boat: E with it in hand, looking at the boat or sitting in it, puts it on the thwart behind the rower; it rides along and is saved so (`aboard`). There Lamplight.At is null, so no fish gather and no bite changes.
- Smoke.shader: what the fire lights stays orange and under half of white.
- The float's tip is 5 x 10 pixels at 15 m and reads at every hour: nothing changed. The bell rod's bead is 2 to 3 pixels at 14 m: asked of method (AnglerTackle.Rest, clamp 4 to 8).

Look for in the built game: the lantern into the boat and out (E looking back at the thwart), rowing off with it, a save made there; walking with it uphill and among trees; the eye opening after the fire; frame time with the lantern standing (one more light without shadows, nothing measured).

## Water and sky at dusk and by night (branch night-1223, after the restart)
- The white water, the bright bands at the screen's edges and the black hands of Logs/walk/17/55-dusk and 56-night were faults of the picture, not of the game: HDRP draws the sky that lights and is mirrored anew every half second of play, and outside play mode no time passes, so noon's sky lay in the water at dusk and the eye closed against it. `BodyCheck.Render` now asks for the sky before every render, so every check that uses it follows Day.Show. `WalkCheck.Shot` also takes the mirror and a settled exposure.
- `MirrorBuilder.Take` now works for several hours in one run: a face a render, readbacks waited for, all six faces twice.
- In the game a smaller form of it was real (read from HDRP's code, `SetupAmbientProbe`, not seen in play): a face is lit with the sky light of the time it was last drawn. After more than 0.2 h without a picture (out of the woods to the lake at dusk) the first one showed old, too bright land and mist for 5 s. `Mirror` draws twice then and shows only the second.
- Day.cs: + 3 x twilight on the indirect light; the moon's glint off while less than 8 % of it is lit; closed cloud by night is grey (moon colour) and sinks to 500 m, never nearer than 350 m above the eye.
- `Tools/unity.sh NightCheck.Water "NIGHT SEEN"`: one place at noon, dusk, clear, moonless and overcast night in one run.

## The three rods baked anew, and the cloudy night (branch night-1223, 2026-12-23)
- Assets/Art/Rods is the bake of 220c4472. check_asset passes for all three. Triangles near / far, old in brackets: float 29,953 / 4,041 (39,896 / 5,337), lure 27,981 / 3,718 (36,082 / 4,791), fly 22,588 / 2,611 (28,130 / 3,234). Seven materials a rod, 18 / 18 / 12 shadow casting renderers in the prefab, picture sizes and LODs as before.
- **Not passed by the picture-only judge after five rounds: float FAIL (narrow), lure FAIL (narrow), fly PASS.** Stopped there, as the rule says. Left: pale blue-white bail, crank and knob cap in overcast; the body a flat dark patch at dusk; rotor arms like bent tubes (real ones grow broad and flat out of the cup); body, stem and crank too much one grey; seat a plain pipe that turns to brass by the fire; fly cork too clean from the eye.
- Next to try: rotor cup and arms as one broad flat-faced shell; hoods of the seat in another finish; a rougher coat on bail and crank for overcast. For dusk see Day.cs: it lifts only diffuse indirect light, `reflectionLightingMultiplier` in twilight would let every metal catch the sky. Not done: the order was to mend the material, and it changes all things in the scene.
- Pictures: `Tools/unity.sh NightCheck.InHand|InHandLure|InHandFly "NIGHT SEEN"`, five each: eye at noon, overcast, dusk, by the fire, and close at noon. Held parts get motion vectors from the camera only in the check: no frame ends in edit mode, so they count as moving in every render and the upscaler dots their edges. Not looked at in play.
- The blank thickened to 1.3 px does not cover the tip guide. Guides can be followed to the tip at noon; at dusk the last ones are lost against dark cloud.
- Clouds by night: Day.Overcast thins them a little and darkens their hollows with the dark, so an overcast night has light and dark layers.

## Shade at noon was the picture tools' fault (2026-12-23)
- Outside play mode the read-back of the sky's soft light never arrives, so shade was drawn black. `Assets/Editor/SkyWait.cs` waits after every picture in batch mode, for all tools; do not add single waits.
- `Tools/unity.sh CardCheck.Run "CARDS SEEN"`: 18 % grey cards on the beach, cd/m2 before exposure. Noon, green channel: sun 3874, behind a trunk 559 (14 %), facing down 413 (11 %), as in reality. `CardCheck.Bare` leaves the wait out: 36 behind the trunk (1 %).
- Night and dusk were tuned with the sky's light in: NightCheck waited from its first version. Taken again through SkyWait, the five shore pictures have the same middle brightness within 2 of 255. Never compared with the built game: no build has these values yet.

## The night made readable (2026-12-23)
- Day.cs: by night the deepest shade is lifted (ShadowsMidtonesHighlights, under 0.05 only, up to 1.8 times at the very bottom), so stars, moon road and what the fire lights stay as they were. Closed cloud: the sky's light on the ground 16 times, was 9; no longer 0.3 stops darker; cooler and greyer, except where a fire lights. No moon: 0.3 stops darker than full moon, or the eye makes both nights alike.
- `NightCheck.Full`, `.Dark`, `.Cloud` (shore, camp, way, boat, wood) and `.Edge` (water's edge from 10 m, the camp without a fire); `CardCheck.Night` for the light itself. Lower half under 8 of 255 before / now: cloud way 55 / 12 %, wood 43 / 1 %, boat 41 / 19 %; new moon way 45 / 26 %, wood 39 / 15 %.
- Under closed cloud HDRP's ambient is stronger from below than from above and brown (the planet's ground under an undimmed moon). Only its colour is mended, by the filter.
- Weak: without a fire the tent is hard to tell from the rocks 30 m off. Eye adaptation from fire to dark not seen in play.
- Blue saw teeth in the water under the beached boat: reflection rays passed behind the hull and brought back the sky, because HDRP takes things for a hundredth of their distance thick (4 cm there). `ScreenSpaceReflections.compute` now takes 35 cm close by, HDRP's own value from 35 m on. Ten hundredths everywhere turned the mirrored twigs into curtains. Pictures: `NightCheck.Hull`. Weak: behind a lying trunk the dark mirror image is a little larger and ragged. GPU time not measured.
- **Way home:** whoever goes 12 m from the lantern after 14:00 or by night, with it standing unlit in the camp, leaves it burning low (`Lantern.Low`, 15 % of its light), with one line of text. Put out by hand it stays out till morning; at sunrise a low one goes out. Low, it is no lamp for the fish (`Lamplight.At` is null), so bites do not change. Whoever left before 16:30 comes back to a dark camp. `NightCheck.Edge` leaves it as the player does and stops if it is not low.
- **From the fire into the dark** (`NightCheck.Away`, reckoned with HDRP's own formula, not played): the eye opens by half of what is left each second. New moon: after 1 s the lit ground only, after 2 s shore and boat, after 4 s nearly all (0.6 stops short), after 8 s done. Left as it is.

- **The campfire no longer burns out what is next to it.** `glow` carries a cube cookie from `Lantern.Spread`, now one function for both: full from 14 degrees below level to 27 above it, falling with the power 1.7 towards the foot (a tenth straight down) and straight up (a quarter, for the pot's pole). Made once in Campfire.Begin: 64 x 64 x 6 half floats, 196 KB, one more fetch per pixel within the light's 16 m. No new light or shadow. `NightCheck.Hearth`: sitting and standing, flames, full moon, pot, coals. Brightest tenth of the lower half 167 to 120 with flames, 168 to 119 with coals; the eye opens 0.7 to 1.2 stops further, so ground, tent and rocks farther off look brighter with the same light on them. Left: the flame's core between the logs is a flat white patch (`fish`), the boulder 2 m off is brighter than the ring.
