# 다듬기 인계 (2026-12-17)

브랜치 worktree-agent-ad9cf0796b52c8041, 작업 트리 /Users/epstein/Desktop/Games/WildCamping/.claude/worktrees/agent-ad9cf0796b52c8041. integrate dd989d7까지 합쳤다.

## 합치는 법
- 세계를 새로 만들어야 보인다: `./shoot.sh -b`. Builder 순서는 그대로다. Rind.cs의 번호가 올라 모델 전체를 한 번 다시 들여온다.
- 새 작업 폴더에 그림 파일이 LFS 포인터로만 있으면 먼저 `git lfs checkout`.

## 된 것
- 먼 산: Landscape.Valleys와 Drain. 물이 모이는 양만큼 골이 패고, 바위가 버티는 기울기에서 멈춘다. 높이 310m 위만, 북벽과 산정 호수 자리, 못, 오두막, 온천 길은 그대로(Landscape.Remote, Sites.SpringWay).
- 눈: 가파른 바위에서 미끄러지고 골에 쌓인다. 북쪽 비탈은 더 낮은 데까지(GroundBuilder.Retouch).
- 거울 못: 거친 비탈, 돌이 쌓인 물가, 젖은 띠(Ground.hlsl의 _Pond).
- 꼬치: 손이 늘 꼬챙이에 닿는다(Camper.Roast, Hands.Grasp). 꼬챙이는 1.44m로 그린다. 먹을 때는 손이 생선 쪽으로 옮겨 쥔다.
- 북벽의 얇은 날: Rind.Blunt가 들여올 때 무디게 하고, 껍질 바위의 가장자리가 땅 위로 나오지 않는다.
- CampCheck.Run이 끝까지 돈다.

## 보는 도구
- `Tools/unity.sh PolishCheck.Several "POLISH (ok|FAILED|DONE)"`: Logs/polish/run.txt에 적은 검사를 한 번에.
- PolishCheck.Shoot: Logs/polish/shots.txt에 적은 자리와 시각. 다섯 장까지.
- WallCheck.Survey: 잡을 곳을 1m마다 센다.
