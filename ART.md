# What worked

- Leaves (2026-12-23): HDRP gives whatever lets light through a full mirror at grazing angles, however rough. Leaves and grass against the sun turned white, and darkening their colour only hid it. `Wind.hlsl` turns the normal towards the eye instead (`GetLeafAndBuiltinData`).
- Trees: branches of a modelled bush, stretched, with sprays of scanned leaves where its leaf clusters were, look grown; branches from a script did not. Keep the thickest branches per level, let the bark's picture go round once.
- A leaf's true size matters more than the number of cards: 4 to 7 cm for alder. Far levels may have fewer sprays, but not much larger ones.
