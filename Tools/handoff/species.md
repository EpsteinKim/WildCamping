# Fish species: handoff

State 2026-12-16, 19:00. Branch worktree-agent-afbf5d79e7f31ba6b. Everything is written and committed; 75 unit tests pass.
Of the play tests only `crucian` was run (all ok); the others wait for the merged game, as the coordinator asked.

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

## Left: the one run on the merged game
`Tools/unity.sh SpeciesCheck.Build "PLAYER BUILT"`, then `Tools/check_species.sh crucian carp smelt mandarin masu lenok taimen notebook signs`.
Each name is a game of its own that ends within 3 minutes and at the first exception. Reports and pictures: a new Logs/species/run-NN/<name>/. Look for lines with WRONG.
- every fish: `the kind that was meant`; <name>-2-hand.jpg shows it at arm's length. lenok, taimen: `cannot be kept` and -3-let-go.jpg. The rest: `kept`, `read back from the save`, `on the stick` (-4-stick.jpg)
- report numbers: crucian float up to about +0.06 m; mandarin 0 plucks; smelt 4 to 10 plucks; carp 4 to 8; lenok at least one leap
- masu is the likeliest to fail: narrow brook, the shortest cast goes 12 m; read the `cast` lines (depth under the float, the words said). Place: `case "masu"` in SpeciesPlay.Place
- mandarin: `no boulder in the water` would mean that no rock over 0.9 stands near enough to 1.5 m of water; then lower the limits in Place and in Angler.Kinds (0.7, 7 m)
- notebook-1 to -3.jpg: 2+3, 3+2, 1+1 fish, no line of words over the next drawing
- signs-1 lenok in the air at the fall, -2 trout in the brook, -3 dark shoal (tinted through a property block, unproved), -4 swirl among the trees
Unit tests alone: `Tools/unity.sh TestRun.All "TESTS PASSED"`. Models alone: `Tools/unity.sh BodyCheck.Fish2 "BODY CHECKED"` and Fish3, pictures in Logs/body.
Models anew: make_fish.py needs the CC0 scans as <first 8 letters of the id>.glb; ids in CREDITS.md, files in huggingface.co/datasets/allenai/objaverse (object-paths.json.gz).

## For the tackle agent
`Species.taste` holds how gladly a kind takes each `Offer` (Plain, Worm, Dough, Insect, SmallFish, Fly, Lure). Set `offer` in Angler.Here() and Choose uses it. `Sim.Hang` is float to hook; Angler.Suit shortens it in shallow water.

## Others
The tarn agent (worktree-agent-a32ef8e32a65049f4) adds Waters.Tarn = 256, a row at the end of All, Appetite.cs and a `tint`.
Shared files touched: Angler, Notebook, Journal, Kettle, CampBuilder, BodyBuilder, PlacesBuilder, BodyCheck, FrameCheck, PolishPlay, FishingSounds, Wildlife, Water (Shoal), CREDITS.md.
