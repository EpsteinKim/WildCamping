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

## The deep wood (2026-12-22)
- What it costs, in pairs in the editor at the bench's `deep` view (`TreeCheck.DeepCost`, `DeepCostMore`, `DeepCostFar`; the GPU's part is what counts in the game): shadows of all firs 7.2 ms (GPU 3.6), of cards alone 1.9 to 3.4 (GPU 0.2 to 1.0), of models 40 to 70 m off 2.2 (GPU 1.4), of cards beyond 150 m 1.3 (GPU 0.3).
- Taken: the shadow model is the same twigs without what they hide: a tube for the trunk, 1 branch in 40. 4431/5655/3190 triangles before, 2144/1488/858 now: GPU 1.06 and 0.95 ms less in two runs, no difference to be seen in the morning or at noon. The shadows of all firs then cost 4.0 (GPU 1.0; another run, so only roughly comparable).
- Not taken: every 4th twig, twice as wide (GPU 0.4 ms more): the patches of light at the feet change shape. No shadows of cards: the far wood turns pale and its ground bright. A lighter model for the third level only: under a low sun its shadow reaches the feet, so patches would jump as one walks.
- No use: the merged cells beyond 330 m cost 5 to 9 ms in the editor, but 0 to 0.5 ms on the GPU, and 15 % less detail or a shadow distance of 450 m gained nothing that can be measured.

## Alders at the brook (2026-12-23)
- `alder_a`, `alder_b`, `alder_c` (about 11, 9, 7 m, several stems from one root): `Forest.Tree("alder_a")` gives `Assets/World/alder_a_look.prefab`, with a collider `alder_a.prefab`. Made by `Tools/make_barks.py`, `make_sprays.py leafy`, `make_wood.py alder_a,alder_b,alder_c`, `make_fir_cards.py`; the source bush is Poly Haven searsia_lucida (~/Library/Caches/WildCampingWork/forest-art/src).
- `StreamBuilder.Alders` plants them; `TreeCheck.Eyes` looks at them by number ("name hour alder 60 40": from 40 m at the 60th). `LeafLight.hlsl` dims the sky's light on everything in the foliage shader as far as Day.cs raises it at dusk and by night (`SkyShare.hlsl`; the ground under firs takes a smaller part of the same cut): by day nothing changes. The sky's light on their leaves is no longer raised in `Wind.hlsl` but lowered from behind (`Forest.Thin`): they glowed at dusk and by night.
- No free scan of an alder, willow or birch was found (Poly Haven, ambientCG).
- `Tools/check_asset.py ... near` does not pass: far levels under 5 px/cm and the leaves' round normals are meant; 188 edges in LOD0's branches where decimation folds faces are not mended and cannot be seen.
- LOD0 has 1680 sprays of half the size since 9540cb31. Overdraw from 6 m, cards on a covered pixel: 5.4 / 7.1 / 5.4 before, 7.0 / 8.6 / 7.1 now (95 %: 18 / 25 / 18); leaves really there 2.3 / 2.9 / 2.4; the crown covers some 22 % of the screen.
- Verdict of another agent after seven rounds (photographs beside renders): 190 m passed earlier, 40 m passes barely at noon and fails in the evening, 6 m fails: leaves like round paper, no veins and no difference between their sides; bark nearly black at noon. Not to be turned further without a scan of a broadleaf tree.

## Firs from a model (2026-12-23)
- Trunk with its foot, dead branches, and place, length and bend of the living branches come from Poly Haven fir_tree_01 and fir_sapling_medium; where the model has no branch a script puts one (model's own: 122 of 239, 52 of 188, 72 of 138). Needles are the old cards. `make_wood.py fir_a,fir_b,fir_c`, then `make_fir_cards.py`.
- Triangles LOD0 / 1 / 2 / shadow: fir_a 8066 3287 951 487, fir_b 8079 3115 764 399, fir_c 5332 2095 588 311; before 7628 3262 960 488, 5388 2582 688 376, 5256 2054 602 340.
- `Assets/Art/Trees/needles.asset` is the light profile of needles, without mirror; `Forest.ListNeedles` puts it on the scene's volume. A profile missing there makes needles purple.
- Verdict: 40 m and more passes. 5 m fails: sprays are flat plates seen close; bark streaked lengthwise where a real one has small scales; every tall fir has the same boot-shaped foot, cut off sharply by bare ground. Next: needles as short modelled twigs within some 8 m, a second trunk, litter around the foot (GroundCover). The ribs under the lowest boughs were thinned after that verdict.
- `check_asset.py near` does not pass: fir_a 3.8 px/cm at LOD0, some folded edges in the thinned trunk.

## Night (2026-12-23)
- Firs, grass and reeds looked at under the full moon, firs, an alder and grass by the fire (no reeds stand near it), after the change of normals: nothing glows or turns black. Pictures: Logs/trees/16, 17, 20, 21.
- Two faults of `TreeCheck.Eyes`, not of the game: a night picture right after a day one has white lamps on the ridges (take the night first), and reeds seen from far leave their cards in the next picture, black or pale.

## The floor of the wood (2026-12-23)
- `Tools/make_floor.py` (moss, twigs and bark from scans) makes `Assets/Art/Cover/floor_d.png`, `floor_n.jpg` and foot_0 (with roots), litter_0..2 (with cones), branch_0..1 (let down onto the ground, a third sunk), seedling_0, shrub_0 (sprigs of the camp's bilberry). `FloorBuilder.Add`, called by `MeadowBuilder.Add`, paints needles under each fir as far as `GroundCover.Boughs` reaches and hangs the pieces onto `cover.plants` from `GroundCover.Floor` on; `GroundCover.Grow` lays them. Moss on the feet of trunks and between the needles is in `Wind.hlsl` (bark) and `Ground.hlsl` (`looks[1]`).
- `FloorBuilder.Lay` does it to a scene that is built already, saves it and counts. At (1110, 130), all round, within 55 m: 492,290 triangles before there was a floor, 304,090 now (with the meadow's lighter grass). No shadows. Not measured: the frame, and the overdraw of the flat pieces. The order of `cover.plants` must fit `GroundCover.Grow`: after a change there, lay the floor or build the world again.
- Young firs stand in clumps (`light` in `Grow`). The ground under them is painted by `Tools/make_litter.py` (shared parts in `Tools/floor_parts.py`): forest_d/n/m.jpg, 2.2 m of needles, twigs, bark and cones at 9 px/cm, and moss.png (tone, height, slope), 1.2 m of moss_01 shoot by shoot. It starts from the scan forrest_ground_03 (Poly Haven, its diffuse and normal picture as `<sources>/forrest_ground_03/forest_d.jpg`), not from its own result. `FloorBuilder.Add` hangs moss.png on the ground, `Ground.hlsl` lays it where needles are painted. `GroundCover.Moss` is the same sum on the processor: heaps of needles lie beside the carpets. Change both together.
- What lies on the floor has `_Thickness` .85: `Wind.hlsl` then leaves it still. Before, needles and moss leaned with the grass.
- The scan of needles has an occlusion of .45 on average although its gaps are dark in the colour too: litter in the shade was black. `Ground.hlsl` lifts it for this layer only.
- **Verdict on the ground after eleven rounds: not passed** (Logs/trees/71). Trunks pass by the moon, at 17:42 and in one of three noon pictures; the ground is barely good enough in three and fails in two noon ones (round 9 failed three). After it root ends were sunk, black cones and the bluish tint of the heaps mended (72); no judge has seen that. What is left: needles without depth in the middle distance, flat moss, noon shade near black, small plants without stems.
- Ferns: `Tools/make_ferns.py` builds fern_2 (3 fronds and a rolled one), fern_3 (6) and fern_4 (11, brown ones round its foot) from the single fronds in fern_02_d.png, and paints the brown frond into its empty right side. `Ferns` in `GroundCover.Grow` sets 3 to 9 at the foot of 45 % of the tall firs and in hollows, none between. 25,925 triangles within 55 m, all five of one material.
- Low layer: bilberry and a little of the meadow's grass_2 (`thick` in `Grow`), about a third of the floor.
- Cushions of moss (tuft_0) are gone: two judges saw bowls, then mats. The bark of firs is tiled 2 by 2.4 (`Forest.Skin`), 60 cm a picture: whole turns only, or a seam runs up the trunk. Roots and fallen boughs wear the same bark (tile `bark` of floor_d.png): after `make_barks.py` run `make_floor.py`. Its mean colour is held at what the far cards were painted with.
- The soil of root plates (`Forest`, forest_d.jpg) was looked at with the new picture: right (Logs/roots).
- Three other scans were laid out on the ground (Logs/trees/57 forest_leaves_04, 58 ambientCG Ground015, 59 forest_leaves_02): from 5 m on all look like the one in use, so the source was not the fault; the baked picture stayed. `Ground.hlsl` now reads this layer with steps of 0.6, gives it more contrast and lets what lies on top be dry. No free scan of a spruce floor with cones was found.
- Moss: threshold 0.76 instead of 0.61, in `Ground.hlsl` and `GroundCover.Moss`. Bilberry and thin grass stand in groups where the boughs end.
- `Tools/make_far_ferns.py`: LOD1 and LOD2 of the ferns are one strip a frond (320 and 48 triangles): 87,797 within 55 m instead of some 320,000; the whole floor 340,791 instead of 475,737.
- Light on the floor (`SkyShare.hlsl`): `FloorGlow` is light thrown back by sunlit needles, by day only; `groundDull` takes the sky's mirror image off needles (`make_ground_shader.py`), which made shade blue; `ByNight` takes colour from needles, leaves and moss as `Day.cs` raises the sky's light. Alders at 17:42, 19:30, 21:30, 22:00 and noon: Logs/trees/65.
- Tried and wrong: green over the needles' own picture (a wash), cushions that decide alone where moss grows (duckweed), deep dark gaps between cushions (a repeating net), mounds a metre and more wide (boulders), no mirror at all on them (dark discs), smooth mounds (cones of green powder), upright cards round a cushion (their backs are black rims), dead fronds in the litter picture (tyre tracks), normals steeper than about 60 degrees in it (black pixels).
- `TreeCheck.Eyes` and `Shot` wait for the sky's soft light; the strips (`Walk`, `Twigs`, `TwigsAway`, `TwigsFar`, `TwigsWalk`, `DuskLeft`) do not and are good for shapes only. Pictures up to Logs/trees/31 lack that light: shade in them is far too black, and a factor 2 on bark was set by them. It is gone; the alder's bark is toned down instead (`Forest.Skin`, `TINT` in `make_fir_cards.py`), a pale scan that stood whitish after sunset. Looked at from 13 m at 12:00, 17:42, 19:30 and 22:00: Logs/trees/37.
- `Tools/check_loose.py` finds parts of a tree that hang in the air. `make_wood.py` keeps a branch only with all that carries it, holds the stems down to the ground and draws what still hangs to the nearest held part (`gather_in`).
- Take pictures in a run of their own after `Lay`: in a scene opened twice in one run the far trees have no crowns.
- `_SOFT_PLANT` and `_CARD` are keywords of the vertex stage: a pixel never sees them. `Wind.hlsl` tells bark by its `_Thickness` of 1.
- No free scan of a spruce cone was found: there are none.
- Alders: `make_wood.py` cuts the near cards closer and leaves out those that nobody sees from without (`HIDDEN`). Cards on a covered pixel from 6 m: 5.2 / 5.6 / 5.2 (95 %: 12 / 13 / 12), sky seen through as before (.21). LOD0 11379 / 10692 / 11116 triangles.
- fir_b has the trunk and foot of fir_tree_01_trunk_a; the bark of all firs is ambientCG Bark006 (small round scales; pine_bark had a pine's long plates), its wounds and its swell taken out by `Tools/make_barks.py`.
