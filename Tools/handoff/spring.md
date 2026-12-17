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

## 시험 결과
- 걷기: 오르기 1997m, 16.5분(봇이 네 번 돌아감), 내려오기 1847m, 12.2분. 막힘 0.
- 들어가기, 시간 보내기, 나오기, 물속에서 끝내고 이어하기: 모두 통과(run-30). 그 뒤 바꾼 것은 물과 김의 그리기뿐이다.

## 남은 일
- GPU(최적화 담당): 새벽, 1440p. 물속 1.24ms(run-36)에서 화면 반사 추적과 깊이 패스를 뺐다. 그 몫은 0.31~0.83ms로 쟀지만 뺀 뒤 전체는 다시 재지 않았다. 물가 0.46~0.83ms, 야영지 약 0.1ms 이하.
- 같은 빌드도 잴 때마다 0.5ms쯤 다르다. `springgpu`는 유니티 두 차례를 모두 쥔다.

## 아는 흠
- 온천에 낚시찌를 던지면 바위 모델 밑으로 들어간다(Angler는 지형 높이만 안다).
- 눈 내리는 날씨는 게임에 없어서 비만 온다.
- 몇몇 방향으로는 물에서 걸어 나오지 못하고 다른 쪽으로 돌아야 한다(주 웅덩이는 위쪽 한 방향).
- 소리는 귀로 듣지 않았다. 사람이 해 보지 않았다.

## 만진 공유 파일
StreamWater.hlsl(WARM 안에서만), make_stream_shader.py, make_audio.py, StreamBuilder.cs(internal로만), Brook.cs(Wet 한 줄), Sites.cs(Tread와 Basins.Shape), CampSpot.cs, Sleeper.cs, Warmth.cs, PolishPlay.cs, CREDITS.md

## 그림 (Logs/spring 아래)
run-03/03-camp-dusk.jpg, run-12/soak-dusk.jpg, run-23/soak-knees.jpg, run-14/sheet.jpg(때마다), run-15/sheet.jpg(길), run-22/sheet.jpg, run-35/51-seat-dusk-plain.jpg, run-37(마지막 모습)
