# 다듬기 인계 (2026-12-17)

브랜치 worktree-agent-ad9cf0796b52c8041, 작업 트리 /Users/epstein/Desktop/Games/WildCamping/.claude/worktrees/agent-ad9cf0796b52c8041. integrate db07eb3 뒤까지 합쳤다.

## 합치는 법
- 세계를 새로 만들어야 보인다: `./shoot.sh -b`. Builder 순서는 그대로다. Rind.cs의 번호가 올라 모델 전체를 한 번 다시 들여온다.
- 새 작업 폴더에 그림 파일이 LFS 포인터로만 있으면 먼저 `git lfs checkout`.

## 된 것
- 먼 산: Landscape.Valleys와 Drain. 물이 모이는 양만큼 골이 패고, 바위가 버티는 기울기에서 멈춘다. 높이 310m 위만, 북벽과 산정 호수 자리, 못, 오두막, 온천 길은 그대로(Landscape.Remote, Sites.SpringWay).
- 눈: 가파른 바위에서 미끄러지고 골에 쌓인다. 북쪽 비탈은 더 낮은 데까지(GroundBuilder.Retouch).
- 거울 못: 거친 비탈, 돌이 쌓인 물가, 젖은 띠(Ground.hlsl의 _Pond).
- 꼬치: 손이 늘 꼬챙이에 닿는다(Camper.Roast, Hands.Grasp). 꼬챙이는 1.44m로 그린다. 먹을 때는 손이 생선 쪽으로 옮겨 쥔다.
- 북벽의 얇은 날: Rind.Blunt가 들여올 때 무디게 하고, 껍질 바위의 가장자리가 땅 위로 나오지 않는다.
- 곧장 오르는 두 길: 잡을 곳은 모자라지 않았다(1m마다 손잡이 45~90%). 튀어나온 배가 머리 위로 넘어와 팔이 풀렸고, 첫 길(d03)은 위쪽 오른편을 521m 턱이 덮고 있었다. 배를 눕히고(Rind.Bellies) 턱을 물렸다. 자동 등반가도 같은 높이에서 손만 바꾸던 것을 고쳤다.
  - 성공: d03 12번 중 4번(평균 757초), d11 12번 중 7번(515초). 견줌: p07 11번(246초), p11 8번(387초). 안전한 길 전체는 5명 중 4명이 정상.
- 땅: 풀과 낙엽의 경계를 넓게 섞고, 낙엽을 실제 크기로(Ground.hlsl).
- 빛: 하늘빛을 1.3배, 해가 낮으면 더(Day.Show의 bounce). 그늘이 새까맣지 않게.
- 폭포 앞: 벽에 골짜기 바닥에서 되비친 빛(WetWall.hlsl), 네모난 낙엽 자리를 풀과 흩어진 낙엽 무더기로(StreamBuilder.Paint). 마른 바위가 번들거려 비탈이 하얗게 뜨던 것을 줄였다(Ground.hlsl, Rock.hlsl).
- 숲 바닥의 흙더미: Landscape.Settle이 물건을 놓기 전에 한두 칸짜리 뾰족한 것만 가라앉힌다(높이 3~300m, 가파른 바위는 그대로). Refine은 나머지 땅도 4cm 안에서 둥글린다.
- 북벽의 네모난 계단: 파낸 자리의 옆과 위를 들쭉날쭉하게, 턱의 자갈은 군데군데(WallBuilder.Carve, Paint).
- 호숫가의 젖은 띠: 아래.
- 폭포의 물안개: 게임에서도 납작한 판으로 보였다. 까닭은 둘이었다. (1) 희미한 겹이 수십 장이라 화면의 색 단계가 모자라 뒤의 바위가 뭉개졌다: 이제 알파가 0.06보다 작은 점은 확률로 골라 0.06으로 그린다(섞는 횟수도 준다). (2) 웅덩이는 깊이에 없어 물 위에서 선으로 잘렸다: 수면 위 1.4m까지 옅어진다. 안개에는 history를 막는 표시(_Mark)를 쓰지 않는다. 해를 마주 보면 빛난다.
- 풀밭: MeadowBuilder가 꽃 셋과 돌 둘을 GroundCover.plants 끝에 더하고(Flowers, Stones 번호), 돌이 비치는 자리를 칠한다. 놓는 규칙은 GroundCover.Grow뿐이고 그리기 코드는 그대로다. 한 칸에 놓는 수는 전보다 많지 않다. 닳은 흙은 Ground.hlsl의 `worn`.
- 빛: 낮 하늘빛은 1.1배로 되돌렸다(1.3은 잘못 나온 사진을 보고 정한 값이었다). 새벽 안개는 푸르게.
- 북벽의 곧은 선: 껍질의 옆선을 바위가 덮고(잡을 수 있는 너비가 조금 준다), 턱은 어두운 바위와 풀, 턱 끝은 처지고 돌이 놓인다.
- CampCheck.Run이 끝까지 돈다.

## 보는 도구
- `Tools/unity.sh PolishCheck.Several "POLISH (ok|FAILED|DONE)"`: Logs/polish/run.txt에 적은 검사를 한 번에.
- PolishCheck.Shoot: Logs/polish/shots.txt에 적은 자리와 시각. 다섯 장까지.
- WallCheck.Survey: 잡을 곳을 1m마다 센다.
- WallCheck.Walk, Climb, Line: 북벽 걷기와 오르기.

## 플레이 시험에서 볼 것
- 사진 도구(PolishCheck.Shoot)는 이제 그 시각의 하늘빛을 새로 만들고 풀과 폭포도 그린다. 새벽, 저녁, 밤을 믿어도 된다. 다만 한 번에 여러 시각을 찍으면 앞 사진의 햇빛이 구름이나 먼 산에 점으로 남을 수 있으니 밤을 먼저 찍는다. 물안개는 알갱이가 보이는데 게임에서는 부드럽다.
- 게임 안 사진: `Tools/check_stream.sh 05,07,08,22,40,41,42,43,44,45`. 시각을 갑자기 바꾸므로 물가의 배와 돌에 앞 시각의 되비침이 몇 초 남는다(44번). 게임의 시간은 이렇게 뛰지 않는다.
- 앉아서 굽기, 돌리기, 먹기까지 손과 꼬챙이: `Tools/check_camp.sh`. 생선이 예전보다 조금 비스듬히 보인다.
- 산이 거칠어져 땅의 삼각형이 늘 수 있다. 전망과 물가에서 gpu ms를 전과 견준다: `./bench.sh -s -views overlook,shore`. 재 보지 않았다.
- 온천까지 걷기: `Tools/check_spring.sh springwalk`. 길 둘레 60m는 그대로 두었지만 걸어 보지 않았다.

## 남은 일
- 북벽 옆의 바위 껍질이 74개에서 29개로, 산정 호수는 16개에서 10개로 줄었다(날이 서는 자리를 뺐다).

## 물가의 젖은 띠를 만드는 법
Ground.hlsl 끝의 `over`는 물 위로 몇 m인지이고 `wet`이 그것으로 정해진다. 값을 하나 더 읽는 텍스처는 없다.
1. 물이 적신 띠: over 0.46 아래는 다 젖고 0.68에서 끝난다. 색 0.38배, 매끈함 0.85. 물결이 높이 0.2~0.3m까지 덮으므로 그보다 높아야 보인다.
2. 축축한 띠: 1.15까지 0.6의 세기로 옅어진다. 돌 위쪽(mask.b)부터 마른다. 두 띠의 높이는 near.b로 흔든다.
3. 잔잔한 물은 좁다: 못은 `over = (p.y - 수면) * 4`. 자리는 재질의 `_Pond`(x, z, 반경, 수면)이고 GroundBuilder.Dress가 넣는다. 산정 호수는 벡터를 하나 더 만들어 같은 식을 쓴다(make_ground_shader.py의 Properties에도 넣는다).
4. 물가의 격자를 둥글게 하는 것은 GroundBuilder.Refine의 `shore`다. 못은 PondShore 안에서 수면 높이로 잰다.
