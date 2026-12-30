# WildCamping

First-person calm fishing game, Unity 6 HDRP, macOS. Read in this order: HANDOFF.md (where work stopped, branches, known problems), PLAN.md (decisions, performance notes), Tools/AGENT_RULES.md (how to run Unity, tests and agents).

## Rules from the user
- Fishing is the centre. Deepen it; no unrelated features.
- True to life comes first (2026-12-23): rods, line, hands, fish and fire look, move and behave as real ones do. Where the game and reality differ, mend the game, not the hint: we once told players to keep winding while a fish runs because the game let them; a real angler lets go. Unsure how it really goes: watch real footage first (Tools/handoff/reference-rods.md).
- Only the user changes the time to a bite, the strike window and the strength of fish. How rod, line and hands look, bend and move may be changed freely, on the float rod too.
- Friendly to someone who has never fished: they always know what to do next, where it is and which key, and after a failure why. Whatever the game tells them to look for is seen within two seconds, by night too, even if a little larger than life. Guide marks can be turned off in the settings, so the world itself must show the way as well.
- Judge by pictures and strips from the player's eye, not by passed tests: all tests were green when the user found the rod, the hands and the night wrong. Say plainly what still looks odd.
- Decide by yourself, tell the user in a line, go on. No choice dialogs, no lists of questions.
- Everything the user reads is Korean. Never write U+00B7.
- Never type `rm` or `find -delete`. What is no longer needed goes to the Trash with `/usr/bin/trash <full path>`, on your own and without asking (user, 2026-12-29): the project had grown to 280 GB.
  - Goes as soon as it is replaced: test builds (`*.app`, `*_BackUpThisFolder*`), copies of `Library` or `Assets`, benchmark runs, raw frames and bmp once the strip or sheet is made.
  - Stays: Builds/Play, the one older play build in Builds/old, WildCamping.app and Before.app in the build folder, Builds/old/user-save-backup-1221, everything in the player's save folder, sources, anything not committed that no script makes again, originals a handoff file names, the pictures of the last report.
  - Look inside first; only what this project made; unsure means it stays. The main session looks at the sizes once a day (`du -sh` of Builds, Logs and the worktrees) and says in a line what went. The user empties the Trash.
- Windows open hidden in the background; Unity only through Tools/unity.sh, Blender only in background mode via Tools/make_*.py.
- Until the user says otherwise (2026-12-23): time goes into new code, better assets and realism, not into testing. Unity runs are for making a thing and seeing it; compile.py and a short test of your own new logic are enough. No TestRun.All, no repeated checks, no measuring series, no test tools for their own sake. The full tests wait for the user's word; builds do not (see Push below). Check usage with Tools/usage.sh before new work.
- Realism must fit the frame (user, 2026-12-23): average 60 fps at 1440p on this Mac (M5 Pro), and the GPU is nearly full in the forest. Think of the cost while making, not afterwards:
  - LODs and culling from the start; far things merged; what repeats is instanced and shares material and mesh.
  - Few materials per thing, packed masks, textures no larger than the px/cm asked for, compressed, with mipmaps.
  - Little overdraw: few layered cards, small transparent areas (fire, mist, water, foliage). Few lights with shadows; small things cast none far off.
  - Detail goes into normal maps and near LODs, not into triangles nobody sees. No per-frame property blocks, no allocation per frame (Tools/AGENT_RULES.md).
  - A remade thing costs no more than the old one at the same place, or the report says how much more and where it was saved. Each report names triangles, materials, texture memory and shadow casters, old and new. Frame times are measured in the merged build.
- The game must stay playable with keyboard and mouse and with a gamepad; new controls get both, and pad hints.
- Assets: only free for commercial use without login; record them in CREDITS.md (and credits.txt for CC BY).
- Personal repo: commit and push as EpsteinKim (see ../CLAUDE.md).
- Build and push along the way, without being asked (user, 2026-12-30): once a few finished things are merged, build, see that it starts and look at its pictures, put it into Builds/Play when the user is not playing, then push integrate and main. Never push what has not been built and started; no long tests for it.

## Art: models, materials, rigs, motion (user, 2026-12-23)
Goal: not out of place beside a reference photograph. The user's full text is Tools/ART_BRIEF.md: read it before making or changing any asset. In short:
- First collect 3 or more real photographs (whole, side, close) and true measures in cm, and write down the 5 features that make it look real. Photographs stay out of the repo.
- Hands, animals, rocks and trees start from a scan or a high-polygon source free for commercial use (CREDITS.md), never from primitives. No such source: do not make it, report it.
- Order: silhouette, form in grey, material, wear; the next step only when the one before passes. No motion before the rig passes.
- Triangles: both hands 30k to 60k, held tools 10k to 30k, props 2k to 10k; each LOD at most half of the last. 20 px/cm on what is held, 5 to 10 around. Metres, scale 1, pivot at the grip or base, simple separate colliders.
- No light painted into colour; metal is 0 or 1; roughness varies; only colour is sRGB; light passes through skin and leaves; wear and dirt only where touched or gathered.
- At most 4 bones a vertex, weights add up to 1, three edge loops at a joint, forearm twist bones, IK with a pole; a rod bends over 8 or more bones.
- Motion starts from motion capture, IK only for the last moment of touch: feet slide 1 cm at most, hand and thing within 2 mm, weight and anticipation, never twice the same.
- `python3 Tools/check_asset.py <file> held|near|hand tex=<colour picture>` must pass. Then look at photograph and render side by side (front, side, close, player's eye) at clear noon, overcast, dusk and by the fire; hands also open, fist, thumb to little finger, grip, wrist at 90 degrees; motion as strips every 0.1 s. Each time write the 3 oddest things and mend the biggest. "Look once or twice" does not hold here; the limits on renders and memory per run do.
- Another agent, shown only photographs and renders, gives the final verdict. Failed after 5 rounds: stop and report whether the source must be replaced.
- Not done until these are handed over: check output; paths of wireframe, grey, final and photograph side by side; extreme poses and strips; a table of triangles, materials, picture sizes, LODs; what is still odd, what was left out and why. What worked goes into ART.md.
- This looking and checking is part of making; it is not the testing put off above.

## Layout
- Code per feature in Assets/Scripts/<Feature>/; scene setup in Assets/Editor/<Feature>Builder.cs `Add(player, ground)`, called from WorldBuilder.Build (only the main session edits WorldBuilder).
- `python3 Tools/compile.py` checks compilation in seconds. Merged-build test: Tools/check_new.sh, then Tools/check_all.sh -s for frame times.
- Tests run with -...check or -bench flags and save into a temp folder, never the player's save (~/Library/Application Support/EpsteinKim/WildCamping).
