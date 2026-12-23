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
- **Photograph and render in one sheet, in the same poses, judged by an agent that sees nothing else.** It named the open fist four rounds running; in our own eyes it had looked closed.

What did not:
- Light through the skin: HDRP does not shadow it for the sun, fingertips glowed behind rock. Left out.
- Motion capture for the way back of a cast: true, but the hand leaves the view. Path and pace taken, the end cut short.
- Unwrapping again without baking every picture again: nails on the wrong place.
