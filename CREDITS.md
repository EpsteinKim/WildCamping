# 에셋 출처

게임 안 크레딧 화면(만든 것들)의 글은 Assets/Art/Frame/Resources/credits.txt에 있다. 여기에 CC BY 항목이나 글꼴을 더하면 그 파일에도 같은 글을 넣는다. CreditsCheck가 비교하고, 빠진 것이 있으면 빌드가 멈춘다.
CC BY 항목은 한 줄에 `"제목" by 만든 사람, 링크, licensed under CC BY 0.0 (라이선스 링크). Modified: 바꾼 것.` 모양으로 쓴다.

바닥 재질: Poly Haven (polyhaven.com), CC0. 오솔길: grass_path_2. 풀밭(Ground/grass_*)은 가져온 그림이 아니라 Tools/make_sward.py가 잎을 하나씩 심어 구운 것
- grass: withered_grass(Poly Haven)와 Grass004(ambientCG, ambientcg.com, CC0)를 섞었다, Tools/make_meadow.py / forest: forrest_ground_03 / rock: rock_boulder_dry / cliff: lichen_rock / pebble: ganges_river_pebbles / snow: snow_02
- grass를 뺀 나머지의 `_m.jpg`(매끈함, 가림, 높이)는 같은 재질의 arm, disp 그림으로 Tools/make_ground_masks.py가 만들었다.

나무(전나무 세 그루, 오리나무 세 그루): 바늘잎과 줄기와 가지 모양은 Poly Haven fir_tree_01과 fir_sapling_medium, 오리나무의 줄기와 가지는 Poly Haven jacaranda_tree, 전나무와 그 뿌리, 떨어진 가지의 껍질은 ambientCG Bark006, 모두 CC0. 오리나무의 잎과 껍질은 Wikimedia Commons의 사진에서 떴다(Tools/make_alder_sources.py): Alnus incana 010701(퍼블릭 도메인), Ольха чёрная листья(CC0), AnRo0002의 20130711Grauerle Marlach5(CC0), Common alder trunk with leaves(CC0). 숲 바닥(이끼, 솔잎 더미, 떨어진 가지, 어린 전나무, Tools/make_floor.py)은 Poly Haven moss_01, dry_branches_medium_01, bark_debris_01과 위의 바늘잎, CC0. 바닥에 깔린 솔잎과 이끼 그림(Assets/Art/Ground/forest_d.jpg, forest_n.jpg, forest_m.jpg, moss.png, Tools/make_litter.py)은 Poly Haven forrest_ground_03 위에 같은 재료를 뿌려 구웠다, CC0. 솔방울은 직접 만들었다. 가지 그림(Tools/make_sprays.py), 껍질(Tools/make_barks.py), 거리별 모델(Tools/make_wood.py), 먼 카드(Tools/make_fir_cards.py)는 직접 만들었다.

풀, 고사리, 바위, 쓰러진 나무: Poly Haven grass_medium_01, grass_medium_02, fern_02, rock_moss_set_01, rock_moss_set_02, dead_tree_trunk, CC0. Tools/make_cover.py로 변환했다. 썩은 그루터기(stump_0, stump_d, stump_n)는 톱질한 침엽수 그루터기의 스캔(ambientCG 3DTreeStump001, ambientcg.com, CC0)을 Tools/make_stump.py로 깎고 물들인 것이고, 벗겨진 나뭇결은 Poly Haven rough_wood(CC0)다. 이끼 방석의 그림(cushion_d, cushion_n)은 바닥의 moss.png(Poly Haven moss_01, CC0)를 물들인 것이다(Tools/make_cushions.py). 지렁이가 숨는 썩은 나무토막은 dead_tree_trunk의 부러진 끝이다(Tools/make_rotten.py). 뜯긴 자리와 그 밑의 찢긴 토막(Places/sliver_0~2)의 속살 그림(Cover/rotten_heart)은 야영지 장작의 결에 Tools/make_rotten_pictures.py로 썩은 조각과 이끼를 그려 넣은 것이다. 바위의 빛깔(Tools/make_rock_skin.py)은 같은 스캔을 마른 화강암 밝기로 고친 것이고, 바위의 알갱이(boulder_grain)는 Poly Haven rock_08, CC0에서 만들었다.
첫 미끼 통나무 밑의 나무 부스러기(mulch_d, mulch_n): Poly Haven wood_chips, CC0. Tools/make_rotten_pictures.py로 1 m만 잘라 붉게 썩은 빛으로 바꿨다.
길가의 돌탑(waymark_0~3): 위의 rock_moss_set_02 스캔 돌을 납작하게 눌러 쌓고, 무늬는 바닥 재질의 rock(rock_boulder_dry)을 네 가지 빛깔로 쓴다. 모두 CC0. Tools/make_cairns.py로 만들었다.

정상의 돌탑, 고개의 돌담, 옛 모닥불 자리(cairn, windbreak, firering): 같은 rock_moss_set_02 스캔 돌을 하나씩 쌓았다. 타다 남은 막대의 그림(rest_d, rest_n)은 야영지의 장대(pole)와 숯(char) 그림에서, 재와 숯 조각은 야영지 모닥불에서 왔다. Tools/make_rest.py로 만들었다.

숲길을 가로지르는 뿌리(roots): Poly Haven single_root(드러난 소나무 뿌리의 스캔), CC0. 높이를 고르고 둘레의 흙을 땅속으로 내려 Tools/make_roots.py로 만들었다.
먼 산의 바위 면(Ground/crag.png): Poly Haven marble_cliff_02, CC0. 높이와 기울기와 밝기만 뽑아 Tools/make_crag.py로 만들었다.
너덜의 깨진 돌(Ground/scree.png): Poly Haven gray_rocks, CC0. 돌 사이의 낙엽과 풀을 지우고 밝기와 높이와 기울기만 뽑아 Tools/make_scree.py로 만들었다.

야영지: Poly Haven folding_wooden_stool, Lantern_01, brass_pot_01, modified_thermos, dry_branches_medium_01(모델)과 pine_bark, rough_wood, rough_linen, burned_ground_01(재질), CC0. 장작, 통나무, 꼬챙이, 숯, 천막, 침낭, 줄에 넌 담요는 직접 만들었다. 모두 Tools/make_camp.py로 변환하거나 만들었다. 꼬챙이는 Tools/make_stick.py로 새로 만들었다(깎은 속나무는 Poly Haven hinoki_planks, CC0, 껍질은 직접 그림). 냄비의 그을음은 Tools/make_soot.py가 그 그림 위에 그린다. 장작, 통나무, 모탕, 냄비대는 pine_bark와 rough_wood에서 Tools/make_firewood.py로, 천막은 Tools/make_tent.py로, 침낭과 베개는 Tools/make_gear.py로 새로 만들었다. 손도끼는 Poly Haven wooden_axe_02, CC0를 줄이고 날을 갈아 넣은 것이다.
- "Surface of Yakisugi" by japanese_craft_construction, https://commons.wikimedia.org/wiki/File:Surface_of_Yakisugi.jpg, licensed under CC BY 2.0 (https://creativecommons.org/licenses/by/2.0/). Modified: cropped, made to repeat, turned into maps of cracks, ash and slope, and laid on the coals. (Camp/char.png, coal_*.jpg/png)
- "Spargel Zander Kartoffeln" by Benreis, https://commons.wikimedia.org/wiki/File:Spargel_Zander_Kartoffeln.JPG, licensed under CC BY 3.0 (https://creativecommons.org/licenses/by/3.0/). Modified: the fried skin cropped, its relief, browning and shine taken apart into a pattern for cooked fish skin. (Camp/crisp_skin.png)
- "Grilled trouts" by mrak, https://sketchfab.com/3d-models/grilled-trouts-e3fbea5e62ef415a919b6ddeb8eb6535, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: laid onto our fishes' layout as their cooked skin. (Objaverse에서 받음; its texture rendered from above, the left trout laid onto our fishes' UV layout by place along and across the body, its own spots blurred out, as the cooked skin of every fish (Assets/Art/Camp/cooked_skin_d.png, Tools/make_cooked_skin.py).)
- "Slicing salmon steaks" by Jakub Kapusnak, https://www.rawpixel.com/image/448360/slicing-salmon-steaks, CC0 1.0 (public domain). Its cut face set square, the light evened out, the gut cavity filled, stretched onto our own trout and crucian sections (grey for the white fish) for the steaks on the hot stone (Assets/Art/Camp/steak_*_d.png, Tools/make_steak_faces.py).
성냥과 성냥갑(matchbox, match, matches_*)과 성냥 불꽃(matchflame_d): Tools/make_matches.py로 직접 만들었다.

상인의 배에 실린 짐(Places/trader_*): Poly Haven wooden_crate_02(James Ray Cock, Jurita Burger), wicker_basket_02(Kuutti Siitonen), jug_01(Kuutti Siitonen), CC0. 저울, 장부판, 종, 담요, 방수포는 Tools/make_trader.py로 직접 만들었다.

상인(Places/trader_man*): 몸은 Blender Studio "Human Base Meshes" 1.4.1(아래 손과 같은 원본), 모자는 Poly Haven fishermans_hat(PierreB3D), 모두 CC0. 손은 이 게임의 손(Art/Hands). 옷과 장화는 Tools/make_trader_person.py, 줄이고 굽기는 Tools/make_trader_person_low.py로 직접 만들었다.
절벽: Poly Haven rock_face_01, rock_face_02, mountainside, CC0. Tools/make_cliff.py로 조립했다. 그 옆과 뒤는 Tools/make_cliff_back.py가 이어 붙인다. 손가락 폭 틈은 Tools/make_cliff_plate.py가 막는다. 벽을 오르는 몸의 바지와 재킷(Tools/make_trousers.py), 암벽화(Tools/make_shoe.py)는 직접 만들었다. 폭포 둘레의 큰 바위(fall_wall.fbx)는 rock_face_01, rock_face_02와 Cover의 돌로 Tools/make_fall_wall.py가 짠다. 폭포 바위의 요철(fall_relief.png)은 북벽의 같은 스캔에서 Tools/make_fall_relief.py로 떴다. 피톤과 카라비너는 같은 스크립트가 만든다. 북벽의 벽 열네 장(Climb/Wall)도 같은 스캔으로 Tools/make_wall.py가 만든다. 북벽에서 손 닿는 바위의 살결(Climb/hold_d, hold_n, hold_m)은 ambientCG Rock043L, CC0. Tools/make_hold.py로 밝기를 고르고 높이와 거칠기를 한 장에 담았다.

물가(떠밀려 온 나무와 나뭇결, 조약돌): Tools/make_shore.py로 직접 만들었다. 조약돌의 겉은 바닥 재질의 rock(rock_boulder_dry)이다.

배: 나무배는 Tools/make_boat.py로, 노는 Tools/make_oar.py로 직접 만들었다. 닻돌은 Poly Haven rock_moss_set_02의 스캔 돌(CC0)을 물에 닳은 듯 둥글게 다듬은 것이다(Tools/make_tackle.py). 나뭇결은 Poly Haven hinoki_planks, CC0. 물때와 닳은 자국은 직접 만들었다. 섬의 쪽지는 Tools/make_pages.py가 쓴다. 깎은 나무 루어와 칼, 깎는 가지는 Tools/make_carved.py로 직접 만들었다.

낚시 도구와 미끼: 파리, 스푼 루어, 바늘, 플라이 릴, 날도래 애벌레, 낚싯대 받침은 코드(Tube.cs, TackleBuilder.cs)로 직접 만들었다. 지렁이는 사진을 보고 Tools/make_baits.py로 직접 만들고 칠했다.
- "Anas platyrhynchos (AM LB13331-4)" by Auckland Museum, https://commons.wikimedia.org/wiki/File:Anas_platyrhynchos_(AM_LB13331-4).jpg, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: three feathers cut out, recoloured, one with barbs drawn in, laid on models. (오리 깃털과 파리의 날개, Tools/make_feather.py, Tools/make_flyskin.py, 반드시 표시)
- 메뚜기: "CC0 ハネナガイナゴ ♀ Long-winged Rice Grasshopper" by ffish.asia / floraZia.com, https://sketchfab.com/3d-models/11056cd43a844f8abc67831314dfc762, CC0, 표시 의무 없음. Objaverse에서 로그인 없이 받아 Tools/make_baits.py로 면을 줄이고, 마르면서 바랜 풀빛을 되살리고, 더듬이를 다시 이었다. (Tackle/hopper)
 들추는 돌과 나무토막은 위의 바위와 장작이다.

## 소리와 음악

Tools/make_audio.py로 자르고, 거르고, 크기를 맞추고, 이어지게 만들었다. 게임 안 크레딧 화면에는 아래 "반드시 표시"의 글을 그대로 넣어야 한다.

### 반드시 표시
- "Water Step Splashes (Yo Frankie!)" by Blender Foundation, https://opengameart.org/content/water-step-splashes-yo-frankie, licensed under CC BY 3.0 (https://creativecommons.org/licenses/by/3.0/). Modified: filtered, mixed with other splashes, level changed. (Steps/water)

### 표시를 부탁받음 (의무는 아님)
- National Park Service, 미국 퍼블릭 도메인: Wind Soundscape from Gem Lake, Dawn Soundscape from Big Meadows, Morning Soundscape from Finch Lake (NPS / J. Job), Common Loon (Yellowstone), Common Raven (Grand Teton), Bee (Yosemite), Ptarmigan (Denali). (Ambience/wind_open, bird, loon, raven, bee, ptarmigan)

### CC0
- 음악: Meadow Thoughts (Écrivain, https://opengameart.org/content/meadow-thoughts), Morning Sky, piano (Centurion_of_war, https://opengameart.org/content/morning-sky), Snowfall (Kistol, https://opengameart.org/content/snowfall), Daisy (Kistol, https://opengameart.org/content/daisy), First Light Particles (Yoiyami, https://opengameart.org/content/first-light-particles-%E2%80%93-cc0-atmospheric-pianoambient-track), Contemplation (Joth, https://opengameart.org/content/contemplation-0), A Small Fire Will Do (Trex0n, https://opengameart.org/content/a-small-fire-will-do-calming-loop), Beautiful Forest (nene, https://opengameart.org/content/beautiful-forest-orchestra), Derrière les nuages (Monplaisir, https://archive.org/details/Monplaisir-Rose)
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
- Giovanni Raciti: Ticino River Park, Pavia, Italy, approaching crows nearby the river (aporee_15133_17657). (Ambience/crow)
- Peter Cusack: Chediston, East Suffolk, a plaintive buzzard cries close by (aporee_68716_81478). (Ambience/raptor)

- 배 (Assets/Audio/Boat, 모두 radio aporee / archive.org):
  - erno.raitanen, Milos Zahradka: Helsinki, Finland - Rowing to Vartiosaari (aporee_16396_19003) → dip, lift
  - RorySmith: Phewa Lake, Pokhara, Nepal - Rowing to Bahari Temple island (aporee_22939_26641) → lock
  - David Pitt: Rowing on the Meare, Thorpeness, UK (aporee_66988_77511) → hull, drip
  - abyssence: Midnight at the canoe pontoon (aporee_40403_46142) → knock
- 비 (Assets/Audio/Rain, 모두 radio aporee / archive.org):
  - alas23/sala: Sirutėnai, Lithuania, rain on leaves (aporee_66409_76780) → leaves; Pačkėnai, Lithuania, rain in the forest (aporee_47589_54069) → open; Omiš, Croatia, narrow street, rain (aporee_61325_70532) → stone; Pavyžintys, Lithuania, more rain and thunder (aporee_64314_74209) → thunder_4
  - clement.grumberg: france_pyrenees_morning_rain on tent_thunder (aporee_69445_80843) → tarp
  - Curtis James: Great Lingy Hut Bothy - Sheltering from the rain (aporee_53179_60766) → roof
  - Sneberbechev: Parve, Neeruti, Estonia - Soft rain drops over lake (aporee_49057_55889) → water (직접 합성한 물방울 소리를 섞음)
  - dthundr: Oulu, Finland - Thunder from my window (aporee_50040_57225) → thunder_0~3

- 개울과 폭포 (Assets/Audio/Stream, 모두 radio aporee / archive.org):
  - alas23/sala: Zakopane, Poland, Siklawica waterfall (aporee_70170_81768) → roar
  - stuartfisher60: Glen Einich, Waterfall at Coire Odhar (aporee_66287_76643) → rumble
  - Swindale, UK - waterfall (cave) (aporee_56764_64931) → cave
  - Tiago CarvE: Pitões das Junias, Mountain Stream: Water Between Stones (aporee_69234_80476) → trickle
  - anguscarlyle: Slopes of Tromsdalstinden, First mountain stream (aporee_65128_75222) → rush

- 물가와 물고기 (Assets/Audio/Water, Rise, 모두 radio aporee / archive.org, Public Domain Mark 1.0):
  - Peter Cusack: Spremberg, Germany - Reeds hissing in the wind (aporee_14890_17361) → Water/reeds
  - alas23/sala: Lithuania, Utena, reed leaves (aporee_16540_19196) → Water/reed, Fishing/tear
  - Flavien Gillié: Vallée des artistes, Linkebeek, Belgique - Small stream, petit ruisseau (aporee_65196_75293) → Water/glide
  - gabrielle.fry21: Currumbin Waters, Australia - Stones splashing (aporee_30928_35561) → Rise/slap
  - Rise/roll, burst와 Fishing/spoon, minnow는 위의 "40 CC0 water / splash / slime SFX"에 합성한 물방울을 섞었다.
- maciej janasik: fishing, casting a rod into the river (aporee_61394_70611). (Fishing/gear)
- Frank Schulte: Ulflingen, conifer forest, trees in the wind (aporee_14433_16800). (Ambience/trunk_0, 1)
- David Lagarde: Sound of Wind on top of the Canigou Mountain, 위와 같은 녹음 (Ambience/ridge)
- pedrolotti: Frying potatoes in a wood burning stove (aporee_56411_64528). (Camp/fry_fat)
- joshvandreumel: Bacon frying, 위와 같은 녹음에 합성한 거품을 섞음 (Camp/fry_wet)

- 온천 (Assets/Audio/Spring, 모두 radio aporee / archive.org, Public Domain Mark 1.0):
  - Pierrot Desperes: Zombie Spring, Wildwood, Missouri, Zombie Spring Source (aporee_59512_68326) → bubble, under
  - Peter Cusack: Yachats, Oregon, Musical bubbling creak next to the 500 year old Sitka Spruce (aporee_65239_75338) → spill

### 직접 합성
- Fishing/cast, nibble, reel, drag, strain, snap, slack, line_air, stroke, tug, strip, pickup, flydown, flyreel, flyrun, throb, knock, snag, shake, free, bait, hum
- Rise/sip, pop, dimple, swirl, bolt, patter, dip, Ambience/trunk_2~4, Rain/drop
- Camp/pop, ignite, log, pick, turn, bite, sit, out, page(종이), dance, lay, peel, lantern
- Rise/wallow, slurp, strike, Fishing/wriggle, armkick, unhook, snagwood, suck, Ambience/wing, deer, moth, swallow, Frame/shutter, advance, focus, strap, Climb/clip, rip, rope, bump, Water/pebbles, slap, Steps/log, Boat/plunge, rope_out, anchor_bottom, rope_in, bell, Fishing/shoot, mend, cut, wake, bell, jangle, thump, slither, linetick, restcreak, pawl, netin, netpour, netpole, Camp/thread, Stream/clack, Ambience/drum, chip, alarm, grasshoppers, Rain/plink (plunge from the CC0 splashes below)

### 쓰지 않은 것
- Scott Buckley와 Kevin MacLeod의 곡: 둘 다 YouTube Content ID에 등록되어 있어 방송하는 사람이 저작권 신고를 받을 수 있다(https://incompetech.com/music/royalty-free/youtube-contentid.html).
- 물속 걷기 녹음(Kunkel Lake): 올린 사람이 녹음한 사람이 아니어서 권리가 분명하지 않다.

동물: 아래 원본을 Tools/make_wildlife.py로 줄이고, 뼈대와 거리별 모델, 털 질감, 눈을 더했다. CC BY 4.0인 것은 게임 안 크레딧 화면에 아래 글을 그대로 넣어야 한다. 원본은 Objaverse(huggingface.co/datasets/allenai/objaverse)에 올라온 Sketchfab 공개 모델이다.
- 작은 새의 몸: "Emberiza calandra", Digital Archive of Natural History, CC0 (sketchfab.com/3d-models/aa7963bd254b41bea5784066f47c0bf6)
- 맹금: "Rough-legged buzzard", Virtual Museums of Małopolska, CC0 (e440e7d726f3411aa81ae37b10357124)
- "deer_full body" by zcxsad1, https://sketchfab.com/3d-models/2205809f7e61444db62640b2d02c89f3, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reduced, reshaped, rigged, antlers replaced, coat and eyes made anew. (사슴)
- "Red deer antler" by tuliii, https://sketchfab.com/3d-models/45356277d64f4bcb8df290bc98f46f0a, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reduced, coloured, mirrored for the other side. (수사슴의 뿔)
- "Crow" by Alexei Ostapenko, https://sketchfab.com/3d-models/d5a9b0df4da3493688b63ce42c8a83e2, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reduced, rig simplified, brightened, wings also used for the loon. (까마귀와 아비의 날개)
- "Dove Bird Rigged" by FourthGreen, https://sketchfab.com/3d-models/6b91be2a28fb4404a2d57d5ca98bd4dc, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: wings and wing beat fitted to another bird. (작은 새의 날개와 날갯짓)
- "Rabbit Rigged" by FourthGreen, https://sketchfab.com/3d-models/e7213589744d436b9d96e2dbb31198a5, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reshaped into a hare, rig simplified, sitting pose, coat and eyes made anew. (산토끼)
- "Common Loon" by Innovation Studio, https://sketchfab.com/3d-models/24374cff63c345cba6fff9e80feb2c17, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reduced, rigged, wings of another bird added. (아비의 몸, Carnegie Museum of Natural History 교육 소장품)
- "Dragonfly" by 7SkyArtist, https://sketchfab.com/3d-models/3cbbe9177ae24f1a8ca953ca7eb8bb86, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reduced, resized, rigged. (실잠자리)
- 나방, 하루살이, 물결 고리는 직접 만들었다.

글꼴: 고운바탕(Gowun Batang) Regular, The Gowun Batang Project Authors, SIL Open Font License 1.1. 원문은 Assets/Art/Frame/GowunBatang-OFL.txt. 종이와 붓 자국은 Tools/make_paper.py로 직접 만들었다.

장소(대피소, 돌탑, 휘어진 나무, 잠긴 나무): Poly Haven wood_planks_grey, old_planks_02, Lantern_01, wooden_stool_01, barrel_stove, wooden_bucket_01, can_rusted, dead_tree_trunk_02, CC0. 전나무와 바위는 위의 모델을 다시 썼다. Tools/make_places.py로 만들었다. 잠긴 전나무의 가지와 나무껍질의 이끼는 Tools/make_dead_firs.py로 직접 만들었다.

이정표: 판자는 Poly Haven wood_planks_grey, 기둥은 야영지의 막대 재질, CC0. 모양은 Tools/make_signs.py, 그림은 Tools/make_sign_pictures.py로 만들었다. 새긴 글자는 나눔고딕 Bold(Nanum Gothic), Copyright (c) 2010 NHN Corporation, SIL Open Font License 1.1로 그렸다. 글꼴 파일은 게임에 들지 않는다.

일지 글씨: 나눔손글씨 펜(Nanum Pen Script), Copyright (c) 2010 NHN Corporation, SIL Open Font License 1.1 (fonts.google.com/specimen/Nanum+Pen+Script). 앞 일곱 장은 Tools/make_pages.py가 그림으로 만들고, 마지막 장은 게임에 든 글꼴 파일(Assets/Art/Places/NanumPen.ttf, 라이선스 NanumPen-OFL.txt)로 쓴다. 종이는 직접 생성했다.

밤하늘(별, 은하수)과 새벽 안개 모양: 직접 생성(DayBuilder). 달 표면 사진: Unity HDRP 패키지에 든 MoonAlbedo.png, Unity Companion License.

## 물고기 (반드시 표시, CC BY 4.0)
Tools/make_fish.py로 면을 줄이고, 펴고, 텍스처를 옮겨 굽고, 뼈대를 넣었다. Sketchfab에 공개된 스캔을 Objaverse(huggingface.co/datasets/allenai/objaverse)에서 로그인 없이 받았다. 게임 안 크레딧 화면에는 아래 글을 그대로 넣어야 한다.
- "ビワマス Biwa Masu Salmon, Oncorhynchus masou ssp." by ffish.asia / floraZia.com, https://sketchfab.com/3d-models/126ba459d6dd4d2db660882a3c68a17b, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: retopologised, rigged, repainted as a rainbow trout. (Fish/trout)
- "オイカワ ♂ Pale Chub, Zacco platypus" by ffish.asia / floraZia.com, https://sketchfab.com/3d-models/44f5bb54600d42619bc7e65c8fe909e7, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: retopologised, rigged. (Fish/minnow, 물고기 떼)
- "ニッコウイワナ ♂ White-spotted Charr, S. l. pluvius" by ffish.asia / floraZia.com, https://sketchfab.com/3d-models/927130589c2e42ef8acc140206a5a8b6, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: retopologised, rigged. (Fish/char)
- 메기: "CC0 ナマズ ♂ Amur Catfish, Silurus asotus" by ffish.asia / floraZia.com, https://sketchfab.com/3d-models/c7b7b06dcd864db6843f8d2b3bee3f8a, CC0, 표시 의무 없음. 같은 방법으로 줄이고, 벌어진 입을 거의 닫고, 수염을 새로 만들어 뼈대를 넣었다. (Fish/catfish)
- 새 물고기 여덟 종도 모두 ffish.asia / floraZia.com의 CC0 스캔이라 표시 의무가 없다. 같은 방법으로 줄이고 뼈대를 넣었다.
  - 산천어: "CC0 ヤマメ・サクラマス ♂ Yamame Masu Salmon" https://sketchfab.com/3d-models/f1400a8f2c894a5281d2684389e557b1 (Fish/masu; 깎은 나무 물고기 Camp/Resources/woodfish도 이것에서, Tools/make_woodfish.py)
  - 열목어: "CC0 ヤマメ・サクラマス ♂ Yamame Masu Salmon" https://sketchfab.com/3d-models/4f108304ccc444d29c8e658652d97244, 열목어의 색과 점으로 새로 칠함 (Fish/lenok)
  - 쏘가리: "CC0 オヤニラミ ♂ Japanese Aucha Perch" https://sketchfab.com/3d-models/448a3538ffc74687ac0c5daf946fcfca, 같은 과의 꺽저기를 길게 늘이고 새로 칠함 (Fish/mandarin)
  - 잉어: "CC0 コイ Carp, Cyprinus carpio" https://sketchfab.com/3d-models/744c5a1c3a4d4a73aeed6c19fa94c4a0 (Fish/carp)
  - 붕어: "CC0 ギンブナ Crucian Carp, C. auratus langsdorfii" https://sketchfab.com/3d-models/ccd3144068d34cd9b15f3c38d2fb790b (Fish/crucian)
  - 뱀장어: "CC0 ニホンウナギ Japanese Eel, Anguilla japonica" https://sketchfab.com/3d-models/4e32ce898e4b4fad96860c45d9ac04af (Fish/eel)
  - 빙어: "CC0 ワカサギ Wakasagi Smelt, H. nipponensis" https://sketchfab.com/3d-models/1e5430e9353a4f38915c18c9eebdb40b (Fish/smelt)
  - 자치: 무지개송어와 같은 ビワマス 스캔(위, 지금은 CC0로 공개됨)을 길게 늘이고 새로 칠함 (Fish/taimen)

## 손
- 손과 팔뚝의 모양: Blender Studio "Human Base Meshes" 1.4.1, CC0, https://download.blender.org/demo/asset-bundles/human-base-meshes/human-base-meshes-bundle-v1.4.1.zip (GEO-body_male_realistic). 뼈, 굽힌 마디의 모양, 색은 Tools/make_hands.sh가 만든다.
- "Male Hand" by Lassi Kaukonen (thesidekick), https://sketchfab.com/3d-models/26b30d91fa114254a8defeca49042434, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: only its creases, veins and nails, laid on another hand. (Hands/arm_L, arm_R, skin) 반드시 표시. Objaverse에서 로그인 없이 받았다.
- "Hand Scan 5.1 Right Hand Holding Racket" by jmulibraries, https://sketchfab.com/3d-models/d71343bba2704bfab8ab024bd4b41732, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: only the shape of its closed hand and wrist, laid on another hand. (Hands/arm_L, arm_R의 닫힌 모양) 반드시 표시. Objaverse에서 로그인 없이 받았다.
- 팔의 움직임(던지기의 손 길, 팔꿈치가 가는 쪽, 손 뻗는 빠르기): CMU Graphics Lab Motion Capture Database (mocap.cs.cmu.edu). 연구와 상업용에 제한 없이 쓸 수 있다. BVH 변환 Bruce Hahne(추가 제한 없음), github.com/una-dinosauria/cmu-mocap. "The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217." 쓴 클립은 Tools/hands/mocap.py 머리말. 클립은 저장소에 넣지 않고 읽어 낸 숫자만 코드에 있다.
- 소매 천: Poly Haven terlenka, CC0. 소매의 주름은 Tools/make_hands.sh가 천을 흔들어 만든다. 옛 릴과 손잡이는 Tools/make_hands.py.

수첩의 지도: 게임의 지형에서 그때그때 그린다(SketchMap). 장소 그림도 직접 만들었다.

수첩의 물고기 그림: 위의 물고기 스캔 네 개로 Tools/make_notebook.py가 그렸다. 종이와 글씨는 일지 마지막 장과 같다.

비: 빗줄기, 튀는 물방울, 물 위의 고리, 비 장막, 무지개, 웅덩이 모양, 잎에서 떨어지는 물소리(Rain/drip)는 직접 만들었다. 호수 물 셰이더(RainLake.shadergraph)는 Unity HDRP 패키지의 예제 RainOcean을 Tools/make_lake_shader.py로 고친 것이다, Unity Companion License.

야영지에서 하는 일(채집, 냄비, 차, 장작): Tools/make_camplife.py로 줄이고 거리별 모델을 더했다.
- "Boletus Edulis" by armand_81, https://sketchfab.com/3d-models/5b44bf5273414a8193df3033c9cddb5e, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reduced. (그물버섯 한 쌍, 반드시 표시)
- "Boletus edulis mushroom" by JevinJones, https://sketchfab.com/3d-models/d4ce6c6ce6e5449485936f9efb46a97c, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reduced, recoloured. (그물버섯 하나, 반드시 표시)
- "Blueberry" by rufusrockwell, https://sketchfab.com/3d-models/2d6ec794ac5c45939a7f23cb9d219e10, licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: reduced, joined into a low bush; its sprigs laid into pictures of undergrowth. (빌베리 덤불, 반드시 표시)
- 숟가락, 놋쇠 냄비: wooden_spoon, brass_pot_01, Poly Haven, CC0.
- 그릇(돌려 깎은 사발, Tools/make_birch_bowl.py): 나뭇결 그림 white_maple_veneer, Jenelle van Heerden, Poly Haven, CC0.
- 열매, 산마늘, 생선 토막, 버섯 조각, 컵, 천, 냄비 걸이, 통나무는 직접 만들었다.
- 돌판과 생선 살(StoneBuilder)은 직접 만들었다. 돌 무늬는 위의 Poly Haven rock_boulder_dry, 돌 옮기는 소리는 위의 발소리를 다시 썼다.

개울과 폭포: 떨어지는 물의 무늬(Assets/Art/Stream/fall.png)는 Vassil의 사진 Diosaz 16072015 10 (https://commons.wikimedia.org/wiki/File:Diosaz_16072015_10.jpg), CC0에서 Tools/make_fall_texture.py로 떴다. 물줄기의 모양, 물보라, 물결과 거품 무늬, 폭포 둘레의 바위 모양은 직접 만들었다(StreamBuilder). 돌, 자갈, 고사리, 바위 질감은 위의 Poly Haven 것을 다시 썼다. 물과 젖은 바위 셰이더는 HDRP의 Lit을 Tools/make_stream_shader.py로 고친 것이다, Unity Companion License.

온천: 장화는 Poly Haven rubber_boots, CC0. 돌이 된 숟가락은 위의 wooden_spoon을 다시 썼다. 다리, 가지, 실, 찌는 직접 만들었다(Tools/make_spring.py). 물, 김, 광물 껍질, 웅덩이 모양은 직접 만들었다(SpringBuilder). 물과 바위 셰이더는 HDRP의 Lit을 Tools/make_stream_shader.py로 고친 것이다, Unity Companion License.

물가의 풀(갈대, 사초, 수련, 가래, 물속 풀): 갈대와 사초의 잎은 Wikimedia Commons의 W.carter, New reeds at Broälven Nature Reserve 2, 갈대 이삭은 AnRo0002, 20150316Phragmites australis1과 2, 모두 CC0. 수련 잎은 AnRo0002, 20170815Nymphaea alba1과 20170623Nymphaea alba3, CC0, 수련 꽃은 Nymphaea alba (weiße Seerose), 퍼블릭 도메인, 모두 Wikimedia Commons. 가래 잎은 ambientCG (ambientcg.com)의 LeafSet022, CC0. 줄기, 모양과 거리별 모델은 Tools/make_shallows.py로 직접 만들었다. 물풀 셰이더는 HDRP의 Lit을 Tools/make_foliage_shader.py와 Tools/make_shallows_shader.py로 고친 것이다, Unity Companion License. 가라앉은 나무와 속이 빈 바위는 위의 모델을 다시 썼다.
