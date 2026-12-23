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
- **Little mirror over dark shingle.** At 0.75 the smelt mirrored the stones and went black; 0.38 and a lighter colour look like silver.

What did not:
- Taking a fin off without closing the skin (eel): a hole. It keeps the ragged breast fins of the scan.
- 20 px/cm for the smelt: a fish of 12 cm is measured here as if it were a metre long. At its true size 1024 pixels give more than 100 px/cm.
