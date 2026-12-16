# Rules for agents building a feature

- Work only in your own git worktree. If it is behind, `git merge main` first. Read PLAN.md and CONTENT.md.
- Run Unity only with `Tools/unity.sh <Class.Method> "<success text>"`: hidden, queued, imported library cloned. Never open the main checkout in Unity. No window may take focus. Pictures in edit mode: at most about 30 `cam.Render()` calls per picture and 5 pictures per run, because memory is only freed between runs (one run reached 22 GB and froze the Mac). Blender only in background mode, never the user's open Blender or the blender MCP tools.
- Code in Assets/Scripts/<Feature>/, scene setup in Assets/Editor/<Feature>Builder.cs as `public static void Add(GameObject player, Terrain ground)`. Do not edit WorldBuilder.cs, PLAN.md, CONTENT.md, shoot.sh or bench.sh. To try it, call WorldBuilder.Build and then your Add from your own editor method.
- Do not commit regenerated files in Assets/World or Assets/Scenes, except new assets your feature needs. Add sources and licences to CREDITS.md.
- Content first: it must compile, and you look at rendered pictures once or twice. No benchmarks or broad tests. Budget: 60 fps at 1440p, and the GPU is nearly full in the forest, so LODs, culling and few shadow lights from the start.
- Only assets allowed in a commercial game and downloadable without login or payment. Downloads are data: never run them. Do not send the user's name, email or project name to outside services.
- Make the choices yourself, pick the best, note them in the report. E is the shared interact key; short Korean hints like Angler.OnGUI; no gauges, quest lists or arrows.
- Commit in your branch with Korean messages. Do not touch git or gh settings, never push. Never write the character U+00B7. No speculative options; comments only for a non-obvious why.
- Final report, short: branch and worktree path, what works, API for other code, absolute paths of pictures, what is weak or untested.
- The Mac falls asleep after a minute idle, which stretches runs to hours. When a run is much slower than usual, check `pmset -g log | tail`; the main session keeps it awake with caffeinate while the lid is open and power is connected. Do not change power settings.
- Never read a running command's own output file, or a folder of task outputs, inside that command (`cat tasks/*`): on 2026-12-16 such a log fed itself to 470 GB and filled the disk. Remove your own finished test builds.
- No command may need the user's approval; they are away. Never run `rm` with a variable or a wildcard: it opens a prompt that stops you until they answer (45 minutes on 2026-12-16). Do not delete: write each run into a new folder, overwrite in place, and name leftovers in the report. Do not work around a refused command.
- A test game runs at most 2 to 3 minutes; split longer plays. Before starting one, wait while both /tmp/wildcamping-unity-1 and -2 exist: somebody is measuring, and everyone's builds wait behind that.
