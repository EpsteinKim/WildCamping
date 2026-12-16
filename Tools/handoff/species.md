# Fish species: handoff

State 2026-12-16 evening. Branch worktree-agent-afbf5d79e7f31ba6b. All of the code is written; the built game has not been played yet with it.

## Fish (Assets/Scripts/Fishing/Species.cs is the truth)
| Fish, model | Place and time | Character |
|---|---|---|
| 붕어 crucian | shallows 0.85 to 1.7 m, dawn (bay too) | the float rises and leans instead of sinking; circles |
| 잉어 carp | bay of drowned trees, 12:30 to dusk, rarer at night | 4 to 8 slow plucks, long runs |
| 빙어 smelt | off the island, 4:20 to 10:30, over 2.2 m | float trembles, 6 to 22 g, the next bites soon |
| 쏘가리 mandarin | a boulder within 7 m of the float, dusk, rarer at night | no plucks, float shot under, wedges itself |
| 산천어 masu | brook pools over 0.4 m, by day; some under the fall | flees from steps and shadow; short, quick, small window |
| 열목어 lenok | under the fall, morning and evening | leaps; can only be let go |
| 자치 taimen | middle of the lake over 6 m, 18:30 to 1:00 | one fish, 12 %, long runs and sulks; can only be let go |

## Done
Table, natures in FishingSim (the first five proved unchanged by SpeciesTests), models, drawings, notebook of three spreads (E turns, N closes), stick, pot, signs on the water (Wildlife/Signs.cs), automatic catches (Camp/SpeciesPlay.cs).

## Left, in order
1. Commit the .meta, .mat, .prefab files that Unity makes in Assets/Art/Fish (not Assets/World, Assets/Scenes).
2. Run the checks below, look at the pictures, fix.
3. Report.

## How to check
- `Tools/unity.sh TestRun.All "TESTS PASSED"`
- `Tools/unity.sh SpeciesCheck.Build "PLAYER BUILT"`, then `Tools/check_species.sh crucian carp smelt mandarin masu lenok taimen notebook signs`; pictures and reports in a new folder Logs/species/run-NN.
- Models: make_fish.py needs the CC0 scans as <first 8 letters of the id>.glb; ids are in CREDITS.md, files in huggingface.co/datasets/allenai/objaverse (object-paths.json.gz).

## Others
The tarn agent (worktree-agent-a32ef8e32a65049f4) adds Waters.Tarn = 256, a row at the end of All, Appetite.cs and a `tint`.
Shared files touched: Angler, Notebook, Journal, Kettle, CampBuilder, BodyBuilder, PlacesBuilder, BodyCheck, FrameCheck, PolishPlay, FishingSounds, Wildlife, Water (Shoal), CREDITS.md.
