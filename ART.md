# What worked in making assets

One section a subject. The standard is Tools/ART_BRIEF.md; how to run the tools is in Tools/handoff/.

## Rods and reels (2026-12-23)
- **Reel paint is lacquer (metal 0), not metal.** At dusk Day lifts only diffuse light; the first graphite with metal 1 was a black lump at 19 h. Rings and spool lip stay metal.
- **The bail wire makes a spinning reel.** Turned to the side the angler sees, it gave the outline that no change of the body had given.
- **Name the photograph's parts before modelling:** wedge-shaped gearbox, rotor as a bell, broad levers at the bail, three finishes. The first round, made without them, was called a blob.
- **Not passed (five rounds):** float and lure narrowly failed, fly passed. Finish was turned in every round, the rotor arms stayed tubes: shape first.
- **Look at the check before the asset:** dotted edges, bright water at dusk and white stones came from the check's pictures and cost two rounds.

## Hands and sleeves (2026-12-23)
What makes a hand look real, from the photographs (rod held from the side and from the eye, open hand, fist):
1. In a grip the pads and the web lie on the cork, the thumb's end joint is bent 15 degrees and presses.
2. In a fist no light comes between the fingers, the nails are out of sight, the thumb lies across index and middle finger.
3. Red is broad and soft, over knuckles, fingertips and pads; the back is cooler with a hint of veins.
4. Lines are thin: creases in the palm under 2 mm, rings only at the joints, and they go flat where a bent joint draws the skin tight.
5. Nails are pinker than the skin around them, with a pale edge.

What worked:
- **A clean base mesh with the scan only as pictures.** The scan's own mesh and normals looked like wax. From its photograph only what differs within 2 mm is kept; anything broader (up to 1 cm) reads as bruises or dirt. Its normals flattened by 40 to 60 %.
- **Solve the grip, do not pose it.** A search over 25 numbers moves hand and fingers until the skin touches (Tools/hands/grip.py): contact within 2 mm by calculation, and a change of rod is a new run of 40 seconds. Costs that brought the most: fingers closed up to each other, a wished angle for each joint of a fist (88, 111, 68), the end joint of the thumb.
- **Start the search from a hold that is right in kind.** Blind, it put the reel's stem behind the wrong finger with a better score.
- **Flesh as blend shapes driven by the bend:** the finger's sides swell 2.4 mm, the knuckle's head stands out 3 mm. Without them a fist is four tubes with gaps, whatever the angles.
- **Shade of the closed hand baked, and taken back as it opens.** The open palm else has black finger sides.
- **Folds into the normal map:** the sleeve went from 37,312 to 4,928 triangles and looks the same from the eye.
- **Photograph and render in one sheet, in the same poses, judged by an agent that sees nothing else.** It named the open fist five rounds running; in our own eyes it had looked closed.
- **Not passed (2026-12-23, five rounds).** Marks of the last round: rod from the side 4.5, from the eye 5.5, open back 7, open palm 6.5, fist 5 and 3 of 10. From one round to the next no column moved by more than 1.5, and both rod columns ended below round 3 (6 and 7): turning angles, costs and skin no longer helps. The open hand is good (shape: Blender Studio base mesh, creases and nails: a scan); what fails is every closed hand, because one open hand is bent by bones. Next, if it is taken up: a closed hand as the target for corrective shapes, on the same mesh and rig. Found, not downloaded: life casts of Lincoln's hands, right hand round a broom handle, left a fist (Smithsonian, CC0, https://sketchfab.com/3d-models/abraham-lincoln-hands-plaster-casts-1af75ba3fcd24ebcb4e2f924fb663d21; files without login at 3d-api.si.edu, package d8c642d6-4ebc-11ea-b77f-2e728ce88125).
- **Sixth round, on game pictures (2026-12-24): not passed.** Rod in the right hand 6 to 7 of 10, fly line in the left 3, fish in the hands 2 to 4. Mended since: the palm lies close under the belly and a little on the far side, so that it is no longer a stump below a gap, and wet skin darkens and shines half as much (in full it was orange wax).
- **Seventh round (2026-12-24): not passed.** Rod in the right hand 5 to 7 of 10, winding 4 to 7, fly line 3 to 5, fish in the hands 3 to 6. Named: no fingers seen on a fish, the palm ending in a square corner; the left hand not working on knob and line.
- **The way round the square palm was the angler's own view.** Photographs of catches are taken from the front; a head camera shows the fish in the fork between thumb and forefinger, the thumb over the near flank, the fingers gone behind the belly. A search over the baked fish with that as its cost (open palm in view, fingers over the back, thumb off the flank, wrist off the forearm) found it in one run where three rounds by eye had not. Give the judge photographs from the same eye as the pictures, too.
- **Eighth round (2026-12-24): not passed,** holds 2 to 7 of 10: contact was within a millimetre and still nothing looked held. A score of distances does not know what holding looks like.
- **Trace a photograph first, touch last, and within 5 degrees.** One round of this did what eight of searching for contact had not (Tools/hands/trace.py, held.py):
  1. One photograph from the angler's own eye with nearly all fingers seen. Mark fingertips, joints and knuckles in it, some 14 points.
  2. Reckon how far the hand is from the lens by the lengths of its own bones along the picture, not by feeling: 5 cm wrong and the fit bent the wrist or folded the thumb. Say which way hand and thing are turned (the camera's axes), and begin from two to five turns.
  3. Fit camera, wrist and all joints to the marks with a mild pull to a natural hand; lay the render over the photograph half transparent. Nails, knuckles and outline must fall together before anything else is done.
  4. Then `settle` it on each size of the thing: joints may move about 5 degrees, the hand 4 to 15 mm, to press the pads on; say in words where a finger must end (thumb on the near flank, fingertips beyond), or it slips round the other side.
  5. Look at it from four sides on bare shapes (seconds in plain Python), only then in the game.
- **A pose is one thing, the way into it another.** The first strip of 0.1 s showed the arm thrown across the view as a fish came off the line: the new hold followed the fish's spin. The hand takes the fish as it will lie, and the fish rolls into the grip.
- **Ninth and last round (2026-12-24, stills and strips): not passed.** Of 10 for shape / skin / hold / wrist: fly reel 7 6 7 6, minnow on the palm 7 6 5 7, spinning reels 6 6 5 5, trout across one hand 6 6 5 5, fly line 6 6 4 5, both hands 4 to 5 5 1 to 4 3; motion 3 to 4. What decided it is not a pose: fins that go through fingers and leave tips afloat (the carp's tail over the right hand, the masu's belly fin). Next: the right wrist over the tail is humped where the photograph shows it nearly straight; pads that do not whiten; nails with too white a rim; thumb and forefinger too close to the line's edge. Only written down: poses are not searched further.
- **Tenth and eleventh round (2026-12-24, stills): the rod at rest passed, the rest at 6 to 7 of 10. Closed.** Shape / skin / hold / arm, first and second time (another judge each):
  - Rods at rest 7 7 7 6, then 7 7 7 8: passed. Tried: the elbow alone lower (no difference), the hand turned round the cork (worse), the rod more forward and its tip at 0.9 m instead of 0.2 (kept). Left: thumb and back of the hand in one wedge, fingertips like a row of beads.
  - Winding 6 7 6 7, then 6 7 7 7: "a stiff hook, the lower fingers separate lumps". After it each finger got its own curl (Grips.Crank); not judged again.
  - Fish 6 6 6 5 both times. Tried: back turned 25, 35, 45 degrees to the eyes, the thumb over the back, the hold nearer the head. At 35 degrees the left wrist was bent and swollen, the worst picture of the second round; afterwards 25 degrees and the head 20 degrees steeper, the wrist straight; not judged again. The trout in both hands is the best of the five.
  - Slab 6 7 6 6, then 6 6 6 6: first the thumb beside the piece (mended by 2 cm), then "a mitten" (Grips.Ease afterwards; not judged again).
  - Match 6 7 6 4, then 7 7 7 6: the arm like a hose (straight now); left: a small hand on a large sleeve where it reaches far. The hand with the lit match was the best of all.
- **Give the solver the body where the hand really is.** It had the fish thinning towards the head as it does further forward, and in the game the thumb sank into the thicker flank there. The thumb's tip also needs a limit along the fish, or it ends on the gills.

What did not:
- Light through the skin: HDRP does not shadow it for the sun, fingertips glowed behind rock. Left out.
- Motion capture for the way back of a cast: true, but the hand leaves the view. Path and pace taken, the end cut short.
- Unwrapping again without baking every picture again: nails on the wrong place.
## Trees and leaves (2026-12-23)

- Leaves (2026-12-23): HDRP gives whatever lets light through a full mirror at grazing angles, however rough. Leaves and grass against the sun turned white, and darkening their colour only hid it. `Wind.hlsl` turns the normal towards the eye instead (`GetLeafAndBuiltinData`).
- Trees: branches of a modelled bush, stretched, with sprays of scanned leaves where its leaf clusters were, look grown; branches from a script did not. Keep the thickest branches per level, let the bark's picture go round once.
- Dark things (needles) need a light profile whose index of refraction is 1: the usual four parts in a hundred of mirrored light are brighter than their green, and boughs in the sun stood grey. The same holds for all that is dark and matt (needles on the ground, moss, bilberry; .01 to .03 of the light): in the sun half its brightness is that gloss, in the shade there is none, so colour and contrast go. Take the gloss away before touching colours or the light of the shade.
- Thin a scan first and bend it afterwards; decimation tears folded faces. The skirt of ground around a scanned trunk goes into the earth.
- A leaf's true size matters more than the number of cards: 4 to 7 cm for alder. Far levels may have fewer sprays, but not much larger ones.
- A floor of a wood is mostly its paint: darker needles, moss by a height mask, then few flat pieces on it. A closed low heap at a leaning trunk looks grown; an open ring stands off it.
- Bark: no scan of the right tree is no reason for lumps. Scales laid one over another by a script, as they lie on photographs, with a scan's grain and colour on them, passed at 1.5 m where the scan alone failed (`make_barks.py`). Fine dead twigs are painted on cards half as thick again as life; true to size they are gone at ten paces, twice as thick they are straps.

## Camp and boat (2026-12-23)
- **A thing must show what it is for.** The sleeping bag was called a lounger until its upper layer lay folded back with a checked lining; no better cloth had changed that.
- **Joints before surfaces.** The boat's loose thwarts, nails beside the ribs and stubs that held nothing were named again and again. Cut the end of a board to the slope it meets, bolt it, and put dirt where the two touch: without the dirt a board that does touch still seems to hover.
- **Narrow a picture, do not squeeze it.** A plank that tapers shows less of its picture. One plank's picture stretched over the whole transom looked like leather.
- **Ledges under 1 to 2 cm leak sunlight** past the shadow as a white line. Bevel them, as boat builders do.
- **Bare iron is metal with a colour of about .3 linear.** The scan's .06 was a black lump.
- **Bake with every other object hidden:** two meshes in the same place darken each other in blotches.
- **Thin cloth in grazing sun shows black blotches of its own shadow.** ClothShade casts the tent's shadow from a copy 15 cm along the light.
- **Saplings sweep in one or two long bends.** Noise every 30 cm made worms of the tent poles.
- **A wall of stones is laid, not strewn** (Tools/make_rest.py): scans pressed flat, each put where most is missing, turned and shifted until the gaps under it are smallest, and let down until a seventh of its underside is in the stones below. Resting on its one highest point, every stone hovered. Break all four sides off each scan (`block`): a boulder's own rim, pressed flat, is a blade. Stones of 10 to 20 cm between the courses, where it is lowest, make it look wedged by hand.
- **What lies behind gaps needs a core:** daylight through a hollow cairn, and through a wall two stones thick, gave it away at once.
- **Soot on ring stones by the colours of their points** (red 0.05 on the side to the fire); the splashed earth of Boulder.hlsl hid it until it stayed off what is that dark.
- `customdata_custom_splitnormals_clear` on a scan before thinning it, or the far model keeps normals that point into the stone.
- **Finished props whose sources are gone:** Tools/mend_lods.py mends their far levels in the FBX itself.
- **Still pictures in the editor (CampLook):** wait for the sky's readback (AsyncGPUReadback.WaitAllRequests), or shade is black; turn TAA and dynamic resolution off, or speckled ghosts of other frames stay. The old Lake scene wears old materials: dress what you photograph. When something looks wrong, first render once with those off.
- **What stands on a flat picture of pebbles looks cut off** at the ground, however good it is. Three stones of 11 to 19 cm round each foot (CampBuilder.Footed, the forest's stones at their last look, one mesh) end that.
- **A quilted thing out of the cloth simulation is an air mattress:** every tube round, pointed at the sides. Draw its sides straight as a zip does, lift the seams by half towards the height of the filling, crumple it with folds of a few centimetres (Tools/make_gear.py, `straight` and `level`).
- **Thin things (posts, rods, table legs) cast no sun shadow** while the first of the three shadow maps reaches 45 m (5 cm a texel): judges call them floating.
- **Not passed (five rounds or more each, or stopped):** burning logs and coals (too even in size and char; no free scan found), sleeping bag (six rounds; sides, sheen and mat mended after the last), seat log (its sawn end, black in the shade, reads as a plate stuck on; lighter wood since) and rods' rest (no shadows, see above), all three stopped after two rounds on 2026-12-24; boat (the whole passed on 2026-12-24 in bare pine; wood, dirt and oars did not, and were mended afterwards without another judge). Passed: firewood, tent (again on 2026-12-24), block.
- Charred wood: drawn cells look like tiles, whatever their size (failed six times). A frontal, evenly lit photograph of a burnt board (Wikimedia, CC BY) turned into cracks, ash and slope (Tools/make_firewood.py, `charred`) passed one judge and narrowly failed the next. Texels a bake never reached hold 0: give them a value of their own, or they glow as the hottest coal. Coals: thin glowing veins read as lava, and one layer with clean floor between is no heap; faces red all over, gaps yellow, crumbs between and black dust on the floor under them look right (not judged yet). Burning logs: ends eaten thin, the same picture drawn long in one place and square in another, white ash only on what looks up. CampLook's `bare` leaves the flames out, or nobody sees what the logs do.
- **HDRP lays a detail map on only by the blue of the mask map.** The boat's wear, dirt and water stains sat in boat_worn.png from the first day with blue at 0: none of it was ever seen in the game, and five verdicts said "wear too even". See a layer in the game before tuning its strength; Blender's preview had it on. It also squares the strength: .3 is hardly seen, .5 is a quarter of the way to black or white.
- **Look through a scan for its own clones** before choosing strips: hinoki_planks shows the same knots twice in boards 4 and 9 (counted from 0), and a judge finds a cloned knot first of all.
- **A stain with stepped edges is a mask that cuts, not a coarse picture.** Smooth normals lean by some degrees even on a flat board: a test such as "faces outwards" must also ask that the face does not look up. Write the function's value after each term (numpy, outside Blender) instead of guessing.
- A clinker hull (Tools/make_boat.py): each plank edge runs to its own height on the stem (`edge`); all to the stem's head gives pleats. The inner face of a plank sits on the outer face of the one below, or the lap shows the wrong way round inside. Lines under 1 cm belong in the plank's own picture, not in the second layout (2 px/cm).
- A narrow slope that looks up on the shaded side of a thin wall catches the sun through the shadow as a bright or dotted line: keep ledges facing down, worn edges at 3 mm, or paint the ledge dark.
- Painted planks with clean brown ribs give a boat away at once: what is riveted together was painted together.
- After a run read that every file was exported ("BOAT oar"): a comment put into the middle of a line had swallowed the oar's export for three rounds.

- **Litter is laid, not painted** (Tools/make_ash.py): 74,000 curled flakes, char shards and crumbs strewn in Blender and baked from above onto 1,060 triangles read as ash; five rounds of painted noise had read as cement. Its edge is a cut-out thinning to grains, for a bed that ends in a line looks like a plate.
- **Ash is judged by the pebbles beside it:** the photographs show it near white, but beside our pebbles a reflectance of 0.47 read as snow at noon and foil by the lantern. 0.27, char out to the ends of the logs and patches worn through to scorched earth read as ash.
- **A normal picture made half as large loses a third of its slopes:** multiply x and y by 1.5 before writing it.
- **Soot sits only on the side that sees the fire.** With the whole stone dark the ring looked like charred stumps; pale and different outsides made stones of them.
- **What lies on another thing needs two bearings, one on each side of its middle,** and slides when steeper than about 30 degrees (Campfire.Lie); else logs hang in the air as soon as the flames are gone.
- Moss on wood or stone: never one green over a mask. The forest's shoots (Ground/moss.png: tone, height) at .7 of their size, kept where the growth is over the shoot's own lack of height, so that at the margin only the tallest stand; round it a green film on the bark. A log people sit on has little of it, low and away from the fire (make_firewood.py `worn`).
- What a mesh gets from a picture is blurred to the size of its grid first; the sharp edge belongs to the normals. Else bark edges become petals.
- Folds in pulled cloth: height growing with the distance from the eyelet, times a smooth random wave over the angle with high and low sides, dying away after 0.4 m (make_tent.py `fan`). Narrow ridges of one sign look embroidered. Yarns a little lighter and darker than their neighbours make canvas of what looked like suede.
- A cloth's own shadow under a sun as steep as the cloth: the copy that casts it stands behind along the light and also 6 cm below (ClothShade).
- **A blanket thrown over a rope (make_airer.py):** hung straight it is a curtain. Askew by 10 cm, pushed together towards one end by a quarter of its width, bunches standing up from the rope, and pinned on an arc as wide as rope and wool together (17 mm), it is a blanket. Threads in the picture made linen of it: felted wool is mottled alike in every direction. Thin it by leaving out rows of its own grid, not by collapsing edges: stripes stay straight.
- A thing to be known by from 90 m needs one colour the land does not have, 1.5 m of it, before something dark: 20 px at 1440p caught the eye at once, the tent of the same size in the colour of the beach never did.

## Rocks and cliffs (2026-12-23)
- A black "hole" in a stone is usually not a hole: a triplanar weight `max(0, a - min(a) - 0.1)` is nothing at all where a face looks along no axis, and 0/0 is drawn black. Keep it above 0.001 (Stone.hlsl).
- Scans of cliffs are open sheets. Draw their open edges back into the hill (Tools/make_cliff_back.py): boundary loops, a dozen rows, noise that is nothing at the edge itself. No picture from the front shows the fault; look from the side and from above.
- **The top of a cliff is ground, not a scan laid flat.** Behind the rim the terrain is lifted over the rock (ClimbBuilder.Dig casts rays down on it): earth, grass and stones that run into the hill, for no triangle. What lies under it is cut from the mesh. A thin plate seen from the top is a sheet's own edge: find which one with a ray, bend it down and back, and leave the climbed 2.5 m either side alone.
- The scanned stones reflected 5 to 7 %, dry granite 25 to 35 %: that is why they were black lumps. Measure the median of the colour picture before touching any light (Tools/make_rock_skin.py).
- One 1024 picture with slope in red and green and brightness in blue (boulder_grain.jpg) at 1.5 m and 0.37 m gives every stone a grain for one read a plane. A height map of broad clouds does not: it looks like a blurred texture.
- What tells where a stone lies (soil at the foot, wet band, film under water, moss in the shade, lichen above) comes from its place in the world, not from the picture, so thirteen stones do for the valley.
- Noise never made a cliff: beds at even distances read as ribs. The depth of a real scan laid over the shape (Tools/make_fall_relief.py) helped a little; the scanned faces themselves, bent to the wall with their folds and sunk into it at their rims (StreamBuilder.Scans), helped far more and needed fewer triangles. Shown to a judge it still fell short: neighbouring faces have different grain, and moss coloured by the vertex shows the coarse triangles.
- A wall is a few pieces as large as houses, not many of a man's height: nine turned faces of rock_face_01/02 enlarged three to four times and sunk into each other (Tools/make_fall_wall.py) read as a real fall at once where a patchwork of eighteen pieces had failed five times. Judge the grey form from where one stands, with the old wall behind it closing the gaps; first the great shoulders, overhangs and the hollow, then blocks over the seams.
- Scans enlarged and bent fold over at their rims into blades: even out every edge whose two triangles face away from each other (unfold), and throw away scraps of fewer than 120 triangles.
- **Rock under the hand needs its own scan, 1 to 2 m wide.** Pictures made for a mountainside (4 to 5 m, beds in them) were hair and smoke at half a metre, whatever the shader did. A lichened face without direction (ambientCG Rock043L) at its true size within 7 m, the same once more at 6.7 m for patches and rust in its hollows, and laid on the nearest of 26 planes instead of three axes (Rock.hlsl, Hold): slabs at 45 degrees had drawn it out. Snow takes its broken edge from the same height, never from above.
- One bedding through the whole rock. The mountainside scan with its slanting pits, beside level beds, looked like another stone, melted; do not use it near the eye.
- What is climbed keeps the scan's own triangles. Thinned from 180k to 90k with the rest, or with its lip bent, ClimbBuilder.Check fell off while still ending in CLIMB CHECKED: read the lines "lower DONE" and "upper DONE".
- HDRP lets wet rock under an overhang mirror the open sky: white frost on every edge. Take specularOcclusion down by the normal's height (WetWall.hlsl). Pictures in the editor have neither the falling water nor the wetness of rain unless RockScan.Look sets them.
- Moss: grain in its colour squared and twice in its normal; even so it reads as paint on smooth steep faces.
- Give the judging agent the sheet without any word of what was changed. It was right about the ribs and the ledge when I was content.
- **Scans that run through each other can be made one skin** (Tools/make_wall_skin.py, a trial on p01, 2026-12-24, not in the game): what light reaches from the front on a grid of 3.5 cm, smoothed only within 9 cm of a crossing, thinned to the old number of triangles. The paper corners and hard patches of colour at arm's length are gone. Smoothed within 16 cm it was wax. But hand holds fell from 75 to 66 % of the places (probably the narrow gaps under ledges are filled; not looked into), and small blades stand where two pieces cross at a flat angle.
- Turned inside out, such a mesh looks right (the rock is drawn from both sides) and every ray goes through it: look at the holds, not only at the picture.

## Clothes on a moving body (2026-12-24)
- **Folds come from cloth laid over a bending leg, not from noise** (Tools/make_trousers.py): the leg is bent in Blender to 45, 90 and 118 degrees with cloth on it, and the three states become shapes of the game mesh, weighed by the angle of the knee. What the few rings leave out goes into the normal map.
- **What is sewn on is laid on the finished cloth, not simulated with it** (Tools/make_trousers.py trunk; Tools/make_shoe.py): zip, pockets, flaps, laces are small grids a few millimetres over the surface, their rims turned down into it. 48 points round a leg look like 72 from half a metre, once the lost folds are baked into the normal map again.
- **Seeing the back of a scan is not a hole; a hole is where no light comes.** A height field behind the whole face of the practice cliff closed nothing (11,000 triangles). What helped (Tools/make_cliff_plate.py): look at the rock from arm's length, all over, keep only looks into the dark that have rock on seven of eight sides, and set a small floor just behind the rim of each (2,157 triangles). **Reading an FBX back into Blender turns its vertex colours from linear to sRGB** unless `colors_type='LINEAR'` is given on import too: .02 became .0015, the shader took a fifth of the cliff for another rock, and it stood there in flat black.
- **A flash under water must beat the pebbles, not equal them:** at a pebble's brightness a feeding fish only vanished for that moment. From 8 m on it is drawn as a mirror, wider and longer than real. A flank in the open sun stays at its own paint: half as bright again is white paper.
- **Foam is bubbles, not the walls between them** (StreamBuilder.Ripples): cell walls gave a football net wherever foam lay thin. Round tops of three sizes, the radius drawn anew for each, with the same spread of brightness as before, so no threshold had to move. To make a picture anew that materials point to, do not overwrite it while they are loaded: they let go of it.
- A grid of 72 x 150 is enough. Four times as many points crept up the calf like a sock and took ten times as long. Behind the knee the cloth is caught between two bodies: make both hollower there, take friction down, and smooth that place alone afterwards.
- **Look where the player looks before mending the thing that was named.** The "ball of the knee" was the upper end of a thigh with no body over it. A jacket front with a belt mended it, set 5 cm behind the eye, or the chest hides the feet.
- The normal map of a sleeve on a wide chest in low sun gives the spots of a leopard: a fifth of its strength there.

## Clothes on a moving body (2026-12-24)
- A grid of 72 x 150 is enough. Four times as many points crept up the calf like a sock and took ten times as long. Behind the knee the cloth is caught between two bodies: make both hollower there, take friction down, and smooth that place alone afterwards.
- **Look where the player looks before mending the thing that was named.** The "ball of the knee" was the upper end of a thigh with no body over it. A jacket front with a belt mended it, set 5 cm behind the eye, or the chest hides the feet.
- The normal map of a sleeve on a wide chest in low sun gives the spots of a leopard: a fifth of its strength there.

## Flame (2026-12-24)
- **Sum the light between two steps instead of dithering the steps:** the flame is a thin skin where a noise field passes zero, and its light between two samples has an exact integral (`Sum` in Flame.shader), so 30 steps show neither layers nor dots.
- **What moves without motion vectors is marked for the upscaler** (stencil bit ExcludeFromTUAndAA, only where there is light), or STP leaves a grid of points in it.
- **By day a flame is pale yellow-orange and its thin parts vanish** against sunlit stones; it is strong only where folds lie together or before something dark (six daylight photographs). Weighed by the eye's exposure, from 9 EV on, so dusk and night keep their red-orange.
- **By night a flame must stay under the top of the screen's curve:** brighter, all of it turns white and pink at the rim. Dim it until the body is yellow (2.4 after exposure), and let it hide 60 % of what is behind: pale wood and ash added to it made it white again.
- **Firelight at 2900 K, not at its real 2000:** an eye beside the fire takes about half of the orange for white. At 2200 K every stone was the same orange; at 2900 K grey, red and brown ones can be told apart and still look warm (Campfire.cs).
- **One exposure cannot show a fire from afar:** opened for the starlight, it burnt the camp white and hid the flame in a halo ten metres wide. The fire's light on things falls to a twentieth for an eye 12 m away (`Dazzle` in Campfire.cs), the flame itself rises: flame, warm camp, stars and forest are all seen, as in photographs of a camp at night.
- **Guard sums of light against values below 0 before `pow`:** rounding in tanh gave a tiny minus, pow gave no number, and one such pixel made the whole picture black.

## Brook and falls (2026-12-24)
- **Clear water takes its colour by absorption alone, along the light's way down and the bent look up.** Dyed along the straight look at a low angle, a hand's depth was as green as two metres: swimming-pool turquoise. Red goes first, then blue (leaves): 0.33, 0.15, 0.21 a metre, hardly any scatter. Measured on photographs, red to green 0.2 to 0.8 and blue to green 0.4 to 0.9 in deep pools, 1.1 and 0.8 over a shallow bed.
- **The water's edge must know the pebbles.** Cut by the triangles of the bed it ended like a sheet of film. One read of the gravel's height picture within a hand of the edge lets it run round each stone; not on steep sides, where it cuts teeth.
- **Foam where the fish lie:** vertex blue of the water holds Lies.Seam over Brook.Drift, the same numbers the game reads, so picture and fishing cannot part.
- **Put a linear value in the vertex and its curve in the shader.** The wet band as a curve in the vertices was as wide as the triangles.
- What is drawn without depth (the fall) is in no mirror: the pool follows the look to the fall's plane by itself.
- **Far off, the number of layers is the look:** ten faint bands over each other make a solid bar, so each takes 1 - (1 - whole)^(1/3). At 600 m the fall is five pixels wide: only its brightness, a bright lip and a foot lost in spray can be seen.
- A wall in the mountain needs the mountain's own far rules (Ground.hlsl: light of the sky, ByNight, moon), or it stands out by day and glows by night.
- **Pictures from the editor:** what is handed to Graphics outside play mode stays for all later renders. Drawn each frame, the fall lay over itself dozens of times and was judged as smoke; RockScan.Look draws it once a run.
- **Falling water from a photograph, not a drawn picture:** Tools/make_fall_texture.py ranks a CC0 photograph of torn water, so a threshold leaves exactly the share asked for. Sharp it looked like flakes of torn paper: it falls on while one looks, so read it blurred downward (Fall.shader, `dy.y`).
- **Stones make the white:** a riffle painted white on a smooth mesh stayed a sheet; loose bars of stones out of the water with a broken tail behind each made it a brook.
- **An open scan shows its back somewhere:** LitSurface turns the normal of a back face only in its own copy of the input. A shader that wraps it must call ApplyDoubleSidedFlipOrMirror itself, or such patches are lit from within: hard-edged, by day hardly seen, navy at dusk (Rock.hlsl).
- **A scan with level beds may not lie flat as it stands:** its lines run towards whoever looks along x and seem to flow downhill (Grain in Stone.hlsl turns them). Where a sheet is drawn out, take its own picture away by vertex colour (make_cliff_back.py, `drawn`).
- The fall had 3 of 5 (2026-12-24, not a pass): two waters over each other from afar, hard flakes, a weak landing, foam like lace. All four were mended afterwards and not judged again.
- **The outline of a fall is made by rock, not by noise at its edges:** two stones at the lip and one slab two fifths of the way down (StreamBuilder.Perched, Stream.Strike). Each strand is one strip with a bend in its path; what goes over together arrives and leaves the slab together, and no layer is added. Its speed for the torn picture is kept per point (last number of uv1).
- **From afar a fall needs one outline over all its strands** (Fall.shader, `whole`): a thread at the lip, shifted by the ledge, then wider and thinner, with one ragged side. Drops and mist kept at a least size on the screen pile up into a bluish bar there: fade them out from 60 m on.
- **A riffle is made by its shape, not by its foam:** three judges in turn called the white on an even ramp lace, sheet and cloth, whatever its pattern, and a third texture read did not help. What did: the ramp cut into uneven steps held by stones (`Brook.Stairs`: only heights change; depth, speed and drift stay), a small hole below each, white only where a step's water strikes (`StreamBuilder.Struck`, 20 to 60 cm), waves that stand behind stones in the mesh (`Wake`), and a bed darkened under quick water. The pattern of the ripples lies drawn out along the stream; foam must take that back, or it lies there in streaks.
- **Shallow water is a surface first.** The bed under it at half its brightness, ripples even where it runs slowly, and the look bent only by a fifth of the slope for each metre of depth: more bend combs the pebbles into teeth, a brighter bed is glass laid on a floor. White only before stones and below drops.
- StreamWater.hlsl also makes the hot spring (WARM, SpringWater.hlsl): declare what both use outside the `#ifndef`, and look for "Shader error" in the log; compile.py does not see shaders.
- **Look at eight pictures 0.1 s apart (a name ending in `strip`):** foam that looked right in one picture came and went as a whole within half a second, because its streaks were longer than the step itself. Broken water needs a white that stays, with the pattern only running through it; streaks stay shorter than what they run over.
- Mist of many faint sprites: thin it out with interleaved gradient noise shifted by sprite, not with white noise. The second never settles in the history and boils.
- By moonlight a pale dry wall stood 3.3 stops over the grass, nearly all of it raised skylight, not moon. Bring pale stone down towards the wet (by its own brightness), or the wet parts go black with it.
- A second judge gave 2.5 of 5 (2026-12-24, stricter than the first, no pass): riffle foam a white cloth, two bars from afar, drops like pellets, a weak landing. Mended once more afterwards, not judged again.

## Fish (2026-12-24)
What makes a caught fish look real, from the photographs:
1. Its fins are one thin sheet that lets light through; straight fine rays fork on their way out. Out of the water the breast and belly fins lie folded back along the body.
2. The mouth is shut, one thin line.
3. The belly is pale and the back dark; a flank mirrors, but only where it is pale.
4. The eye is a wet dome with a black pupil and a ring of metal colour. The scans' eyes are dead and clouded.
5. Scales show at the lateral line and fade out towards the belly. Trout, char and smelt have hardly any to see.

What worked (Tools/make_fish.py, one table row a species):
- **Body from the scan, fins made new.** Scanned fins are thick, torn and black at the edge. Only their outline is kept, and a clean sheet is stretched between its root, front and hind edge.
- **Shut the mouth on the dense mesh:** turn the lower jaw up, remesh the whole head as voxels, iron the join, paint the line. Afterwards look whether the jaw bone still holds points: ironing too far forward swallowed the smelt's lower jaw, and the picture looked right.
- **Iron, remesh, iron again** where a fin was cut off. Smoothing alone draws its stub into a needle with all the points in the tip.
- **Hide slivers and eyes from the packing of the picture.** One sliver took a third of it; the catfish went from 11 to 27 px/cm without a larger picture.
- **Fin colour from a table, not from the scan,** then lightness set against photographs taken in shade. Limits meant for the back must leave the fins out: the smelt's dorsal stood black.
- **Spots warped by ten waves and more.** With two or three the mandarin's marks ran down its side like drips.
- A relative can stand in: lenok on a masu scan, taimen on a trout, mandarin on an aucha perch. Where the build differs, change it: a standing spiny dorsal for the mandarin, a head stretched by a third before the eye for the taimen (last of all, eyes moved but kept round).
- **Read the rays off a net four times as fine as the fin.** On the fin's own few triangles they broke at every edge and looked like fishnet.
- **Fins darker and with less light through them than seems right in Blender** (0.27 to 0.4, transmission 0.45). At full transmission they were cream paper at noon and glowed beside a dark flank in the evening. Judge fins in the game only.
- **Look at bellies and throats on the unrolled body** (length, angle round the axis), and fill holes there, not in the packed picture: neighbours in the picture are strangers on the fish, and the belly came out in square blots. The gill rays and the cut of the gill cover are drawn on the same map, colour and normal alike.
- **A fin folds by moving its bone, not by turning it.** Weight on `dorsal` grows with the height of the ray, so a shift back and down lays each ray from its own root. Fish.Combed is how far a hand covers it.
- **Fins that lie on the body let no light through** (red of the mask, on the fins' material): the flank is behind them. With light they were pale leaves at dusk; opaque and dark they were pasted leaves at noon, so the skin's own colour shows in them.
- **Settle slivers after each reduction or stretch** (`settle`). A sliver between three points in a row bent the light on the cheek into a small step.
- **Even the line of the belly** (`fair`): steps of 4 mm where fins were cut off are seen at once in the outline.
- **Look at the final head, not at the numbers for it.** Pressing the taimen's snout before the head was stretched made a beak four times; shaping the tip once, after the stretch, was right.
- **Move every bone to its end and look, before calling a fish done.** Ten of the twelve had no mouth: the skin was drawn out over the falling jaw like a muzzle, and a caught fish gasps all the time. Tools/fish_slits.py parts the skin along a line, folds a lining in from both lips and closes it in the throat; mouth and gill covers are the same cut. 1000 to 2000 triangles, near models only.
- **Cut where the picture shows the line.** Read it off the head from the side, with a ruler over it, not off the bone table: on four kinds it lay up to 1 cm beside the lips.
- **A wound is a slit in its true red.** The gills under a lifted cover were painted as red as they are, and in the sun each fish had a cut in its neck. What lies in shade is painted dark, the cover lifts once a breath and is shut the rest of the time.
- **Fins in the colour of the kind.** Set to one lightness for all twelve they were grey paddles: root, edge and belly fins each have their colour (PADDLE in Tools/make_fish.py), round or pointed, no two rays of one length, and light comes through towards the edge.
- **A scan is a dead fish.** The eel's fins lay folded flat, so it was a hose: breast fins and the two long ribbons are made new, the back is olive and the border to the pale belly sharp.
- **Read a big scan once.** Tools/make_fish.py keeps each one laid straight and thinned out as <scan>-small.blend: the carp took over 6 GB each time and was stopped for it.
- **Little mirror over dark shingle.** At 0.75 the smelt mirrored the stones and went black; 0.38 and a lighter colour look like silver.

What did not:
- Taking a fin off without closing the skin (eel): a hole. It keeps the ragged breast fins of the scan.
- 20 px/cm for the smelt: a fish of 12 cm is measured here as if it were a metre long. At its true size 1024 pixels give more than 100 px/cm.

## Animals (2026-12-24)
- What names an animal from ten metres is its outline and its markings, not its hair: black ear ends, the white under a black scut, the pale mirror of a deer. Paint these first, from photographs.
- Hair as strokes that lie on the skin: noise averaged along the coat's direction after that direction is laid into the surface (`hairs` in Tools/make_wildlife.py). Noise stretched along one direction in space, as before, cuts the body like wood and shows a grain. Take 17 samples along a stroke; 9 leave a grid of dots.
- Colour goes from dark roots over a tawny band to dark tips by the height of the stroke. Multiplying one colour by the noise looks like plush.
- One species can be drawn out into another by moving joints apart (`bend` with moves) and stretching points by their bone shares, as long as joints get the same change: a rigged rabbit became a hare without touching its run.
- **A hop played faster is not a gallop.** The rabbit's clip at nine metres a second never stretched. Now a table says when each foot is where (`FORE`, `HIND` in Tools/make_wildlife.py): a foot on the ground moves back by (its share of the bound) x (length of the bound), so it stands within 2 cm; two-bone reach and one wave each for back, pitch and height do the rest. Hare.cs goes from hop to bound between 3 and 7 m/s..
- A resting pose is not a frame of the run. The hare "sat" on its hind toes; now flat hind feet, rump down and straight fore legs come from two-bone reach to the ground (`seat`).
- Antlers, horns and beaks: use a scan of the thing itself. One real antler, mirrored, did more than any paint. Its picture went into the largest free square of the coat's atlas.
- An albedo that looks right on a grey background can glow in the low sun: brown fur reflects 15 to 25 % of the light.
