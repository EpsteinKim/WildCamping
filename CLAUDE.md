# WildCamping

First-person calm fishing game, Unity 6 HDRP, macOS. Read in this order: HANDOFF.md (where work stopped, branches, known problems), PLAN.md (decisions, performance notes), Tools/AGENT_RULES.md (how to run Unity, tests and agents).

## Rules from the user
- Fishing is the centre. Deepen it; no unrelated features. Never change the float-fishing feel.
- Everything the user reads is Korean. Never write U+00B7.
- Never type `rm` or `find -delete`: move old things to Builds/old or Logs/old, or write to a new folder.
- Windows open hidden in the background; Unity only through Tools/unity.sh, Blender only in background mode via Tools/make_*.py.
- Build content first; the merged build is tested once, near the end of the usage budget. Check usage with Tools/usage.sh before new work.
- The game must stay playable with keyboard and mouse and with a gamepad; new controls get both, and pad hints.
- Assets: only free for commercial use without login; record them in CREDITS.md (and credits.txt for CC BY).
- Personal repo: commit and push as EpsteinKim (see ../CLAUDE.md).

## Layout
- Code per feature in Assets/Scripts/<Feature>/; scene setup in Assets/Editor/<Feature>Builder.cs `Add(player, ground)`, called from WorldBuilder.Build (only the main session edits WorldBuilder).
- `python3 Tools/compile.py` checks compilation in seconds. Merged-build test: Tools/check_new.sh, then Tools/check_all.sh -s for frame times.
- Tests run with -...check or -bench flags and save into a temp folder, never the player's save (~/Library/Application Support/EpsteinKim/WildCamping).
