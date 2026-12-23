# The user played the game (2026-12-23). This comes before everything else.

Their words, whole: "낚싯대 물리가 조금 이상하고, 휘는 게 이상하고, 손도 이상하고, 실사에 가깝게 자연스럽게 3d 블렌더 사용해서 다시 에셋하고, 모델 모션도 자연스럽게 진행해주고, 게임이 너무 불친절하고, 이동하는 곳도 사실 어딘지 모르곘고, 무슨 개울이 있다고 했는데, 그리고 돌이 뚫려있는 곳도 있고, 고기 굽는 것도 뭐 밤이면 잘 안보이기도 하고, 언제 구워지는지도 모르겠고, 깔다구가 어디있는지도 안보이고 외곽선같은거 해주면 좋을 것 같고 더 좋은 방법 있으면 생각해보고 맵을 좀 줄여야 될 것 같은데, 낚싯대가 찌낚싯대 전용으로 하나하고, 플라이 낚싯대 물리가 좀 이상한 것 같고 실제로 유튜브 영상 보면서 어떻게 진행하는지 낚싯대가 어떻게 가는지 확인해보고 실사에 가깝게 진행해, 내가 말을 하지 않아도 알아서 진행해"

## What this changes in the rules
- Rod, line, hand and arm: model, bend, physics and motion may all change, the float rod's too. When fish come, the bite, the strike window and the strength of the fish stay as they are.
- Guidance may be plain: outlines, place markers with names and distances, what to do next. The earlier "no arrows, no quest lists" is gone. It can be turned off in the settings; it is on by default.
- All our checks had passed this build. So judge by looking as a player does: at game resolution, field of view and hour, moving, against a photo or a video frame of the real thing, and say honestly what still looks wrong.

## Who does what (a file has one owner; ask the owner for a hook)
| Agent | Work | Owns |
|---|---|---|
| shore | Three rods with their reels, new, in Blender: float, lure, fly | Tools/make_rods.py (new), Assets/Art/Rods (new), the rod prefab |
| method | How a rod bends and moves, the line, fly casting, for each of the three | Angler.PoseRod and the bend, FlyLine, FishingLine, Tackle/*Fly* |
| hands | Hands and arms, new, in Blender; grips and all their motion | Tools/make_hands.py, Assets/Art/Hands (arms), Scripts/Body |
| notebook | A friendly game: what to do, where to go, markers, map, outlines | Hint, Scripts/Map, Scripts/Guide (new) |
| fish | The insects one is told of can be seen; grilling can be seen at night and read | Wildlife/Insects, Camp cooking looks |
| review | Holes in rocks, seen or walked through, everywhere | rock and cliff meshes and colliders |
| map | A smaller world | Landscape, Sites, Brook, placement constants |
| main | WorldBuilder.cs, merging, builds, reference frames from real videos (Tools/handoff/reference-rods.md) | |

Nothing is pushed until a build with it has passed its tests (user, 2026-12-23): agents never push, and start from the local branch `integrate` (all worktrees share it), not origin/integrate.

Their second message: "낮과밤 너무 빠르고": the day gets longer (main does this).

One Unity runs at a time for seven agents: write first, check with Tools/compile.py, put many pictures into one run. Blender runs in background mode at any time, one at a time per agent. Tools/unity.sh itself waits while the user plays (Tools/playing.sh); never use pgrep -f for that, it finds the agents' own shells. Commit small and often; report in Korean with the sha read from git and absolute paths of pictures.
