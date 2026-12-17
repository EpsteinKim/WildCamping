# 산정 호수와 때맞춘 입질: 인계

브랜치 worktree-agent-a32ef8e32a65049f4, 작업 트리 /Users/epstein/Desktop/Games/WildCamping/.claude/worktrees/agent-a32ef8e32a65049f4. integrate fac6a6e와 어종 가지 2f99102까지 합쳤다.

## 합치는 법
- WorldBuilder.Build는 이미 TarnBuilder.Add를 부른다. 세계를 새로 만들면 보인다.
- 호수만 다시 만들 때: `Tools/unity.sh TarnBuilder.Base 'TARN BASE KEPT'`로 호수 없는 바탕을 Logs/tarn-base에 한 번 만들고, 그 세 파일을 제자리에 복사한 뒤 TarnCheck.Round(호수, 걷기, Logs/tarn/shots.txt에 적은 사진 다섯 장까지).

## 있는 것
- 자리 (-366, 1811), 834m, 약 84 x 50m, 깊이 10m쯤. 정상 바로 아래에서 돌무더기를 보고 갈라지는 650m 길(Tarn.Way). 뒤 절벽에는 골과 바위 조각, 물가까지 내려온 눈길. 물가 자갈밭에 침낭, 앉는 돌, 불자리, 쪽지.
- Tarn.cs: 윤곽(Out), 물을 켜고 끄기, 쉼(Frame.RestHere), 소리, 지도 표시. WaterLevel.Still(p): 서 있는 곳의 잔잔한 물 높이(개울, 산정 호수, 호수).
- Species 표: Waters.Tarn = 256, 은곤들매기 한 줄(표의 끝), 곤들매기 줄에 haunt 하나, `tint`.
- Appetite.cs: 때와 날씨로 정한 식욕 하나. 입질을 기다리는 시간(Angler 한 줄), 물결 고리(Rings), 깔따구(Midges), 피라미 떼(Shoal)가 같이 읽는다. 고리가 난 자리 가까이 던지면 두 배까지 빨리 온다.
- 둘레의 바위(TarnRock.cs): 서쪽과 북쪽 봉우리는 Landscape.Drain으로 물이 깎은 골과 능선. 물 위의 절벽은 너덜, 절벽, 턱이 네 층이고 북벽의 바위 모델 열두 장을 크기를 바꿔 세웠다(Slabs, Gully, Beside, Patches: 모두 330장쯤). 땅은 모델 뒤로 물러나 있다(Before, Behind).
- 길 가까이의 바위(soft)에는 충돌체가 없다. 발에 걸리지 않게 하려는 것이고, 바로 뒤의 땅이 막는다.
- 물결 고리: 식욕이 분당 몇 번인지를 정한다(Appetite.PerMinute, Rises). 5~29m 안의 1.6m보다 깊은 물에서 난다. 산정 호수와 거울 못에서도 난다.
- 젖은 물가: Ground.hlsl의 `_Tarn`.
- 글: 대피소 일지(page_4)에 한 줄, 호숫가 쪽지(tarn_note). 그림은 Tools/make_pages.py.

## 확인한 것
- 단위 시험 95개 통과. AppetiteTests가 신호와 입질이 같은 값을 읽는지, 산정 호수에 제 물고기만 오는지 본다.
- 편집 모드에서 플레이어의 몸으로 걷기: 돌탑에서 야영 자리까지 왕복, 걸림 0, 한쪽에 걸어서 약 4분. `Tools/unity.sh TarnCheck.Walk 'TARN WALK DONE'`
- 편집 모드 사진: Logs/tarn/*.png (이름은 TarnCheck.Shoot에 있다). 호수는 돌탑에서 서쪽으로 4m만 가면 보이고, 남쪽 골짜기에서는 보이지 않는다.

## 합친 게임에서 돌릴 것 (나는 돌리지 않았다)
먼저 세계와 `Tools/unity.sh Builder.Mac 'PLAYER BUILT'`. 하나에 4분 안쪽, 결과는 새 폴더 Logs/tarn/run-NN. 틀린 줄에는 WRONG이 붙고 명령이 1로 끝난다.
- `Tools/check_tarn.sh walk`: 돌탑에서 길을 따라 내려갔다 올라온다. `down`과 `back up`이 stuck 0, 무릎 깊이에 서기, 깊은 데서 바닥으로 가라앉지 않기가 ok여야 한다.
- `Tools/check_tarn.sh fish`: 자갈밭에서 아무거나 한 마리, 은곤들매기 한 마리. 둘 다 ok, 잡은 곳이 "산정 호수". fish-1-waiting에서 찌가 물에 떠 있는지, fish-3-landed-은곤들매기가 푸르스름한 은빛인지 본다.
- `Tools/check_tarn.sh signs`: 잠긴 나무와 산정 호수에서 30초 동안 난 고리 수. 끝줄이 ok여야 한다. 여러 번의 평균은 `TarnCheck.Signs`와 AppetiteTests가 증명한다(한낮 0, 비 오기 전 7, 갠 뒤 11).
- `Tools/check_tarn.sh gpu`: 호수 물의 값과 둘레 바위의 값을 세 자리에서. 물은 1ms 안팎, 바위는 2ms 안쪽을 바란다. 넘으면 Patches의 개수(240)부터 줄인다.
- `Tools/check_tarn.sh 01,02,03,04,05,06` 그리고 `07,08,09,10,11,12,13`: 사진.

## 아는 흠
- 눈길 위의 봉우리와 절벽 맨 위쪽 몇 군데는 아직 매끈하다. 물가에서는 멀다.
- 소리는 귀로 듣지 않았다: 물가의 찰랑임, 가끔 돌 구르는 소리와 메아리.
- 호수 물의 GPU 값은 재지 않았다. 700m 안이고 호수보다 높은 데 있을 때만 켜진다.
- 물결 고리(WaterDecal)가 산정 호수의 물에도 그려지는지는 합친 게임의 signs 사진에서 처음 보게 된다.
- 하늘을 비추는 반사 사진(Mirror)은 편집 모드에서 돌지 않으므로 사진의 반사는 화면 반사뿐이다.
