# trees: the far firs look like the near ones

Beyond some 100 m a fir is three crossed cards (LOD3), beyond 330 m the same cards merged by cell. `Tools/unity.sh TreeCheck.Views "TREES SEEN"` and `TreeCheck.MoreViews` draw brook, meadow and camp at noon, evening and full moon; `TreeCheck.Goal` the same with the third model in place of every card, which is what the cards should look like; `TreeCheck.Cause` changes one thing at a time. Each prints the mean colour of the band the wood stands in.

## What was wrong, and the cure (no vertex, triangle or draw call added)
1. **Grey:** the cards' normals point up and they are seen edge-on, where even a rough surface mirrors sky and sun. Cure: specular colour black (`Forest.Surface`, `_card` and `_far`).
2. **Dark wedges with a bright line down the middle:** every card lay in the shadow of the two others; where they meet the shadow bias left a lit strip. Cure: in the shadow pass a card tree stands up to 7 m (times its size) further from the light (`Wind.hlsl`, `_CARD`); its foot stays.
3. **No shade side:** with sun or moon behind the wood the cards stayed lit. Cure: normals turned in the vertex shader, outwards at the sides and towards the eye in the middle (`_CARD`). The merged cells use the same shader without wind (`_STILL`).
- Band means, before / after / goal: brook noon 68 64 49 / 53 50 36 / 54 51 38; brook evening 52 44 27 / 44 38 20 / 49 42 24; brook moon 19 24 29 / 15 20 23 / 17 22 26; meadow noon 49 46 36 / 41 39 29 / 42 39 31; meadow evening 41 35 25 / 36 30 21 / 39 33 23; camp evening 27 24 14 / 22 19 10 / 27 23 13.
- Needs WorldBuilder.Build (the materials) after merging.

## Weak, next
- The cards are still too solid: round outlines and no light and dark inside the crown. Shade baked into the card pictures and sharper small mips would cure it.
- Not measured in a build: `deep`, `wood`, `to-wood`, `meadow`. The change from model to card has not been seen while walking.

## Dead firs in the water (2026-12-22)
- Their twigs fell apart into loose dashes for two reasons: branches of 1 to 3 cm against pixels of 3 cm (20 m) to 11 cm (80 m), and one-pixel lines taking now the bright top, now the dark underside.
- `Assets/Shaders/Twigs.hlsl` (keyword `_TWIGS` of `WildCamping/Wet`) keeps a branch a pixel wide, lights it as one, darkens it by what it grew, and leaves out every branch and twig that would have to thicken by more than 1.6 (from about 115 m at 720 lines and 155 m at 1440p only the trunk is left; with the main branches kept the far trees were white combs, `TreeCheck.TwigsFar`). It needs the second UV that `Tools/make_dead_firs.py` writes; whoever copies such a mesh must copy `uv2` and `uv3`. A branch grows out of the trunk between 1.6 and 1.3 (`TreeCheck.TwigsWalk`).
- `TreeCheck.Twigs` pictures them without and with it, walking.

## Shade in the card pictures (2026-12-22)
- `Tools/make_fir_cards.py` paints fir_a/b/c_card.png from LOD0 and the twig and bark pictures the near trees use: bare colour times the sky's light, no sun. STRENGTH and TONE were matched to `TreeCheck.Goal`. Same size, same meshes; Kaiser mips and a bias of -0.5 (`Forest.Picture`).

## From card to model while walking (2026-12-22)
- It was seen: the levels switched in one step, and against the sun the card was black where the model is green. Now the last near level melts into the card over about 10 m (`Forest.CardFade`; needs the fir prefabs built again by `WorldBuilder.Build`), and the cards' normals in Wind.hlsl point more upwards. The GPU resident drawer ignores `animateCrossFading`, so the fade is by distance.
- `TreeCheck.Walk`: strips of eight steps for each fir. Both levels are drawn within the fade: measure the wood in a build.
