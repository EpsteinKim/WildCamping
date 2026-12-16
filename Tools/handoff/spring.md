# 온천 인계 (2026-12-16)

브랜치 worktree-agent-ae69d03aaa141800e, 작업 트리 /Users/epstein/Desktop/Games/WildCamping/.claude/worktrees/agent-ae69d03aaa141800e. main은 cc26e72까지 합쳤다.

## 합치는 법
- WorldBuilder.Build에서 `StreamBuilder.Add(player, ground);` 바로 다음 줄에 `SpringBuilder.Add(player, ground);`. 그 뒤 월드를 새로 만들어야 한다(Sites.Shape가 땅을 미리 판다).
- 그때 SpringBuilder.Try는 온천을 두 번 넣지 않게 Again()을 빼고 Builder.Mac()만 부르게 고친다.
- 만든 월드 파일은 커밋하지 않았다: Assets/World/stream_warm*, camp_spring_*.

## 된 것
- 자리 (1020, -1166), 389.9m. 웅덩이 셋과 흘러내림(Basins.cs), 껍질 바위, 물, 김(Steam.shader), 돌, 눈.
- 몸 담그기(Bather.cs), 시간 보내기(Sleeper에서 나눈 Nap), 온기가 세 배 오래감(Warmth.Deep), 젖은 소매.
- 돌이 된 숟가락과 찌, 내 찌 걸기(Keepsake.cs). 일지 일곱 장은 그대로.
- 소리 셋, CREDITS.md. 모두 퍼블릭 도메인이라 credits.txt에 더할 것이 없다.

## 시험
- `Tools/unity.sh SpringBuilder.Try 'PLAYER BUILT'` (월드 전체) 또는 `SpringBuilder.Again` (온천만).
- `Tools/check_spring.sh springwalk springbath springsaved springgpu`, 그림은 `spring -only 31,50`. 결과는 매번 새 폴더 Logs/spring/run-NN.

## 남은 일, 차례대로
1. run-22(그림)와 run-23(목욕, 저장) 보기. 물가의 어두운 홈이 없어졌는지(40, 50번).
2. 걷기 시간 다시 재기: 오르는 길은 막힘 0이지만 82분으로 나왔다. 시험 봇이 막힌 곳을 오래 민 시간이 들었다. 고친 봇은 아직 돌리지 않았다. 내려오기는 1856m, 12.2분.
3. GPU 다시 재기. 줄이기 전, 다른 작업과 겹친 채 잰 값: 물속 0.75, 물가 1.28, 야영지 0.57ms. 물가는 목표 1ms를 넘는다. 그 뒤 김을 46에서 36개로 줄였다.

## 아는 흠
- 온천에 낚시찌를 던지면 바위 모델 밑으로 들어간다(Angler는 지형 높이만 안다).
- 눈 내리는 날씨는 게임에 없어서 비만 온다.
- 몇몇 방향으로는 물에서 걸어 나오지 못하고 다른 쪽으로 돌아야 한다(주 웅덩이는 위쪽 한 방향).
- 소리는 귀로 듣지 않았다. 사람이 해 보지 않았다.

## 만진 공유 파일
StreamWater.hlsl(WARM 안에서만), make_stream_shader.py, make_audio.py, StreamBuilder.cs(internal로만), Brook.cs(Wet 한 줄), Sites.cs(Tread와 Basins.Shape), CampSpot.cs, Sleeper.cs, Warmth.cs, PolishPlay.cs, CREDITS.md

## 그림 (Logs/spring 아래)
run-03/03-camp-dusk.jpg, run-12/soak-dusk.jpg, run-12/soak-knees.jpg, run-14/sheet.jpg(때마다), run-15/sheet.jpg(길), run-18/sheet.jpg
