# What worked in making assets

One section a subject. The standard is Tools/ART_BRIEF.md; how to run the tools is in Tools/handoff/.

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

What did not:
- Light through the skin: HDRP does not shadow it for the sun, fingertips glowed behind rock. Left out.
- Motion capture for the way back of a cast: true, but the hand leaves the view. Path and pace taken, the end cut short.
- Unwrapping again without baking every picture again: nails on the wrong place.
## Trees and leaves (2026-12-23)

- Leaves (2026-12-23): HDRP gives whatever lets light through a full mirror at grazing angles, however rough. Leaves and grass against the sun turned white, and darkening their colour only hid it. `Wind.hlsl` turns the normal towards the eye instead (`GetLeafAndBuiltinData`).
- Trees: branches of a modelled bush, stretched, with sprays of scanned leaves where its leaf clusters were, look grown; branches from a script did not. Keep the thickest branches per level, let the bark's picture go round once.
- Dark things (needles) need a light profile whose index of refraction is 1: the usual four parts in a hundred of mirrored light are brighter than their green, and boughs in the sun stood grey.
- Thin a scan first and bend it afterwards; decimation tears folded faces. The skirt of ground around a scanned trunk goes into the earth.
- A leaf's true size matters more than the number of cards: 4 to 7 cm for alder. Far levels may have fewer sprays, but not much larger ones.

## Rocks and cliffs (2026-12-23)
- A black "hole" in a stone is usually not a hole: a triplanar weight `max(0, a - min(a) - 0.1)` is nothing at all where a face looks along no axis, and 0/0 is drawn black. Keep it above 0.001 (Stone.hlsl).
- Scans of cliffs are open sheets. Draw their open edges back into the hill (Tools/make_cliff_back.py): boundary loops, a dozen rows, noise that is nothing at the edge itself. No picture from the front shows the fault; look from the side and from above.
- The scanned stones reflected 5 to 7 %, dry granite 25 to 35 %: that is why they were black lumps. Measure the median of the colour picture before touching any light (Tools/make_rock_skin.py).
- One 1024 picture with slope in red and green and brightness in blue (boulder_grain.jpg) at 1.5 m and 0.37 m gives every stone a grain for one read a plane. A height map of broad clouds does not: it looks like a blurred texture.
- What tells where a stone lies (soil at the foot, wet band, film under water, moss in the shade, lichen above) comes from its place in the world, not from the picture, so thirteen stones do for the valley.
- Noise never made a cliff: beds at even distances read as ribs. The depth of a real scan laid over the shape (Tools/make_fall_relief.py) helped a little; the scanned faces themselves, bent to the wall with their folds and sunk into it at their rims (StreamBuilder.Scans), helped far more and needed fewer triangles. Shown to a judge it still fell short: neighbouring faces have different grain, and moss coloured by the vertex shows the coarse triangles.
- Moss: grain in its colour squared and twice in its normal; even so it reads as paint on smooth steep faces.
- Give the judging agent the sheet without any word of what was changed. It was right about the ribs and the ledge when I was content.
