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
- Never type `rm` or `find -delete`: move old things to Builds/old or Logs/old, or write to a new folder.
- Windows open hidden in the background; Unity only through Tools/unity.sh, Blender only in background mode via Tools/make_*.py.
- Until the user says otherwise (2026-12-23): time goes into new code, better assets and realism, not into testing. Unity runs are for making a thing and seeing it; compile.py and a short test of your own new logic are enough. No TestRun.All, no repeated checks, no measuring series, no test tools for their own sake. The merged build and its tests wait for the user's word. Check usage with Tools/usage.sh before new work.
- The game must stay playable with keyboard and mouse and with a gamepad; new controls get both, and pad hints.
- Assets: only free for commercial use without login; record them in CREDITS.md (and credits.txt for CC BY).
- Personal repo: commit and push as EpsteinKim (see ../CLAUDE.md).
- Push (integrate and main) only after the merged build has passed; until then commit and merge locally.

## Layout
- Code per feature in Assets/Scripts/<Feature>/; scene setup in Assets/Editor/<Feature>Builder.cs `Add(player, ground)`, called from WorldBuilder.Build (only the main session edits WorldBuilder).
- `python3 Tools/compile.py` checks compilation in seconds. Merged-build test: Tools/check_new.sh, then Tools/check_all.sh -s for frame times.
- Tests run with -...check or -bench flags and save into a temp folder, never the player's save (~/Library/Application Support/EpsteinKim/WildCamping).
