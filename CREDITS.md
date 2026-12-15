# 에셋 출처

바닥 재질: Poly Haven (polyhaven.com), CC0
- grass: rocky_terrain_02 / forest: forest_leaves_03 / rock: rock_boulder_dry / cliff: lichen_rock / pebble: ganges_river_pebbles / snow: snow_02

나무: Poly Haven fir_tree_01, CC0. Tools/make_trees.py로 거리별 모델을 만들었다.

풀, 고사리, 바위, 쓰러진 나무: Poly Haven grass_medium_01, grass_medium_02, fern_02, rock_moss_set_01, rock_moss_set_02, dead_tree_trunk, tree_stump_01, CC0. Tools/make_cover.py로 변환했다.

야영지: Poly Haven folding_wooden_stool, Lantern_01, brass_pot_01, modified_thermos, hatchet, dry_branches_medium_01(모델)과 pine_bark, rough_wood, rough_linen, burned_ground_01(재질), CC0. 장작, 통나무, 꼬챙이, 숯, 천막, 침낭은 직접 만들었다. 모두 Tools/make_camp.py로 변환하거나 만들었다.

절벽: Poly Haven rock_face_01, rock_face_02, mountainside, CC0. Tools/make_cliff.py로 조립했다. 피톤과 카라비너는 같은 스크립트가 만든다.

## 소리와 음악

Tools/make_audio.py로 자르고, 거르고, 크기를 맞추고, 이어지게 만들었다. 게임 안 크레딧 화면에는 아래 "반드시 표시"의 글을 그대로 넣어야 한다.

### 반드시 표시
- "Water Step Splashes (Yo Frankie!)" by Blender Foundation, https://opengameart.org/content/water-step-splashes-yo-frankie, licensed under CC BY 3.0 (https://creativecommons.org/licenses/by/3.0/). Modified: filtered, mixed with other splashes, level changed. (Steps/water)

### 표시를 부탁받음 (의무는 아님)
- National Park Service, 미국 퍼블릭 도메인: Wind Soundscape from Gem Lake, Dawn Soundscape from Big Meadows, Morning Soundscape from Finch Lake (NPS / J. Job), Common Loon (Yellowstone). (Ambience/wind_open, bird, loon)

### CC0
- 음악: Meadow Thoughts (Écrivain, https://opengameart.org/content/meadow-thoughts), Morning Sky, piano (Centurion_of_war, https://opengameart.org/content/morning-sky), Snowfall (Kistol, https://opengameart.org/content/snowfall), Contemplation (Joth, https://opengameart.org/content/contemplation-0), A Small Fire Will Do (Trex0n, https://opengameart.org/content/a-small-fire-will-do-calming-loop), Beautiful Forest (nene, https://opengameart.org/content/beautiful-forest-orchestra), Derrière les nuages (Monplaisir, https://archive.org/details/Monplaisir-Rose)
- 발소리: Fantozzi's Footsteps (Fantozzi, https://opengameart.org/content/fantozzis-footsteps-grasssand-stone). (Steps/grass, rock, cliff)
- 물 튀는 소리: 40 CC0 water / splash / slime SFX (rubberduck, https://opengameart.org/content/40-cc0-water-splash-slime-sfx). (Steps/water, Fishing)

### Public Domain Mark 1.0 (녹음한 사람이 archive.org에 권리 없음으로 올린 것)
- Bojan Marusic: Pine forest in the wind (aporee_51715_59066), Wind in pine forest (aporee_59166_67894). (Ambience/trees_soft, trees_strong)
- David Lagarde: Sound of Wind on top of the Canigou Mountain (aporee_65562_75723). (Ambience/wind_high)
- alas23/sala: Lithuania, lake Tauragnas, waves (aporee_57020_65220). (Ambience/lake_calm)
- Flavien Gillié: Small waves on the lake (aporee_55366_63266). (Ambience/lake_waves)
- Piotrek Zyla: Night crickets only (aporee_51783_62256), 944 fireplace hiss and crackling (aporee_60408_69385). (Ambience/crickets, Camp/fire)
- jeff42: tawny owl singing (aporee_43984_50047). (Ambience/owl)
- isyizhou: The sound of footsteps crushing fallen leaves (aporee_63152_72660). (Steps/forest, grass)
- anguscarlyle: Walking on pebbles and rocks (aporee_65137_75231). (Steps/pebble, cliff)
- sonoquilibrium: WALKING ON THE SNOW (aporee_52977_60541). (Steps/snow)
- joshvandreumel: Bacon frying (aporee_30568_35167). (Camp/sizzle)

### 직접 합성
- Fishing/cast, nibble, reel, drag, strain, snap, slack와 Camp/pop, ignite, log, pick, turn, bite, sit, out

### 쓰지 않은 것
- Scott Buckley와 Kevin MacLeod의 곡: 둘 다 YouTube Content ID에 등록되어 있어 방송하는 사람이 저작권 신고를 받을 수 있다(https://incompetech.com/music/royalty-free/youtube-contentid.html).
- 물속 걷기 녹음(Kunkel Lake): 올린 사람이 녹음한 사람이 아니어서 권리가 분명하지 않다.

## 물고기 (반드시 표시, CC BY 4.0)
Tools/make_fish.py로 면을 줄이고, 펴고, 텍스처를 옮겨 굽고, 뼈대를 넣었다. Sketchfab에 공개된 스캔을 Objaverse(huggingface.co/datasets/allenai/objaverse)에서 로그인 없이 받았다. 게임 안 크레딧 화면에는 아래 글을 그대로 넣어야 한다.
- "ビワマス Biwa Masu Salmon, Oncorhynchus masou ssp." by ffish.asia / floraZia.com, https://sketchfab.com/3d-models/126ba459d6dd4d2db660882a3c68a17b, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: retopologised, rigged, repainted as a rainbow trout. (Fish/trout)
- "オイカワ ♂ Pale Chub, Zacco platypus" by ffish.asia / floraZia.com, https://sketchfab.com/3d-models/44f5bb54600d42619bc7e65c8fe909e7, licensed under CC BY 4.0. Modified: retopologised, rigged. (Fish/minnow)
- "ニッコウイワナ ♂ White-spotted Charr, S. l. pluvius" by ffish.asia / floraZia.com, https://sketchfab.com/3d-models/927130589c2e42ef8acc140206a5a8b6, licensed under CC BY 4.0. Modified: retopologised, rigged. (Fish/char)

## 손
- "Male Hand" by Lassi Kaukonen (thesidekick), https://sketchfab.com/3d-models/26b30d91fa114254a8defeca49042434, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: rigged, mirrored, relief and shine made from the photo. (Hands/arm_L, arm_R, skin) 반드시 표시. Objaverse에서 로그인 없이 받았다.
- 소매 천: Poly Haven terlenka, CC0. 소매, 릴, 손잡이는 Tools/make_hands.py가 만든다.
