# 안내 (Guide)

코드: `Assets/Scripts/Guide/` (Guide, Goals, Glow, GlowPass, Ink), 셰이더 `Assets/Shaders/Glow.shader`, `Ink.shader`, 장면에 넣기 `Assets/Editor/GuideBuilder.cs`.
WorldBuilder.Build에 한 줄: `GuideBuilder.Add(player, ground);` (ShoreBuilder.Add 다음, 맨 끝).

- **할 일**: `Goals.cs`의 표가 전부다. 게임 상태(`Goals.Now`)만 보고 위에서부터 맞는 첫 줄을 고른다. 새 할 일은 표에 한 줄과 `GoalTests`에 한 줄.
- **곳**: 자리는 `Guide.Where(name)`이 그때그때 Brook, Sites, CampSpot, SketchMap에서 읽는다. 숫자로 적은 자리는 없다. 말에 장소 이름이 나오면(`Goals.Named`) 표시가 뜬다. 새 장소 이름은 그 표에 넣는다.
- **외곽선**: `Glow.Show(renderer 또는 component, colour, seconds)`, `Glow.At(at, radius, colour, seconds)`, 몸이 없는 것의 이름은 `Glow.Note(name, at, radius, seconds, tall, called)`: V를 누르면 보이고, `called`가 0보다 크면 누르지 않아도 외곽선과 이름이 나온다. `tall`은 세로로 긴 테두리. 아무것도 빛나지 않으면 패스가 꺼진다. 반 크기 그림의 알파는 덮인 정도, 가장 밝은 색은 세기다. 선은 반쯤 덮인 곳에서 시작한다(조금이라도 덮인 곳에서 재면 계단을 따라 점선이 된다). 그림은 점마다 4번 재고(MSAA 4x), 5 m에서 15 m 사이에서 세기를 0.45배까지 낮추면 선도 함께 가늘어진다. 네 쪽이 다 덮인 틈(1440p에서 12점쯤까지)은 덮인 것으로 친다. 그림: `Tools/unity.sh GuideCheck.Edge "EDGE SHOT"`.
- **글씨**: `Ink`는 OnGUI와 편집기 검사가 같은 코드로 그린다. 그래서 검사 그림이 게임 화면과 같다.
- **조작**: V 누르고 있기(R3 꾹) 둘러보기, M(보기 단추 꾹) 지도, H(R3 꾹 + 보기 단추) 숨기기. 패드의 J와 N은 이제 떼는 순간에 듣는다.
- **설정** `Settings.Now.guide`: 0 끄기, 1 조금(할 일, 목표, 보고 있는 것), 2 자세히.
- **지도**: 축척과 왼쪽 아래 모서리는 `Spread.Of`가 자리들(Places, 폭포, 섬, 온천, 산정 호수, 개울 어귀)에서 계산한다. 숫자를 고칠 것이 없다. 세계를 지을 때 `GuideBuilder.Survey`가 이것과 옅은 밑그림 `Assets/World/map_faint.bytes`를 만든다. 땅을 바꾸면 세계를 다시 짓기만 하면 된다.
  가는 길의 점선은 곧은 줄이다. 물가를 돌아가는 길은 찾지 않는다. 땅은 +-2048 m까지만 있어, 종이가 더 넓으면 그쪽은 비어 있다.
- **조작말**: 할 일 표의 `keys`. 키보드 이름으로 쓰면 `Controls.Words`가 패드 이름으로 바꾼다.
- **첫 물가**: 천막에서 가장 가깝고, 1초쯤 눌러 던지면(23-31 m) 물고기가 오는 깊이인 곳. 규칙은 찌가 쓰는 `Species.Bites` 그대로다.
- **외곽선의 가려진 부분**: 땅에 묻힌 것은 늘 안 보인다(지형 높이와 견준다). 다른 것 뒤에 있는 것은 V를 누를 때만 옅게 보인다.

- **한 줄**: `Hint`는 한 번에 한 줄만 보인다. 소식(Say), 단추 안내, 가르침(Explain) 차례이고 기다리는 것은 앞의 것이 끝난 뒤에 나온다. 때가 지난 설명은 바로 거둔다: 던지면 던지는 법(`Done`), 입질이 오면 줄 서서 나온 설명(`Hold`), 걸리면 무엇이든(`Over`). 못 읽고 거둔 것은 다음에 다시 나온다. 시험은 `HintCheck.Dropped`.
- **줄 신호** (`LineSign.cs`): 걸린 동안 초릿대 끝에서 줄을 따라 흰 선. 늘어지면 토막 난 선, 위험하면(늘어진 지 오래거나 감다가 꼬이면) 붉게. 입질 때 찌 둘레의 고리는 두 마리를 낚을 때까지만.
- **큰 물고기가 달아날 때** (`FishingSim.Wear`): 달아나며 드랙(8 N)을 풀어 가는 동안 감으면 줄이 꼬인다. 3.5초(`Wears`)면 끊어지고, 손을 떼면 1.2초(`Eases`)에 다 풀린다. 꼬일수록 `BreakingLoad`가 20에서 8로 내려가서 소리, 대의 떨림, 패드의 떨림은 저절로 따라온다. 8 N을 못 당기는 물고기(무지개송어 약 0.8 kg 아래)는 감기만 해도 된다. 고칠 때는 `Tools/fights/run.sh`(유니티 없이 약 40초)로 견주고 `run.sh tests`로 FishingTests를 돌린다.
- **단추 그림**: 글에 단추 이름을 키보드 말로 쓰면 `Controls.Signs`가 표를 달고 `Ink.Line`이 그린다. 키와 패드 단추는 밝은 네모, 마우스는 눌리는 쪽이 찬 쥐 그림. 폭은 `Ink.LineWide`. 읽어야 하는 글의 바탕은 `Ink.Behind`.
- **초릿대 곁의 말**: 줄이 울면(Worn 0.35) "손을 떼세요", 늘어지면 "감으세요". 처음 두 번만, 아래의 긴 말과 함께.
- **우는 소리**: `FishingSounds`의 hum. Worn 0.15에서 시작해 커지고 높아진다. 다른 소리 위로 얼마나 솟는지는 `python3 Tools/sound/singing.py`(8초). 소리 크기나 파일을 바꾸면 그 안의 `singing`도 같이 고친다.
- **놓친 까닭** (`Missed.cs`): 이르다, 늦다, 줄이 끊어졌다. 처음 두 번은 다음에 볼 것까지, 그 뒤로는 까닭만.

처음 10분을 그림으로: `Tools/unity.sh WalkCheck.Fishing "WALKED"`, `WalkCheck.Fight`, `WalkCheck.Supper`, 글씨가 읽히는지는 `WalkCheck.Read`(대비도 잰다)(Logs/walk/NN), 그다음 `WalkCheck.Strip "STRIP"`(Logs/walk/captions.txt에서). 걷는 것과 마우스는 해 보지 않는다. 사람은 자리마다 옮겨 놓는다.
검사: `Tools/unity.sh GuideCheck.Run "GUIDE"` (그림 Logs/guide/NN), `GuideCheck.Cost "GUIDE COST"`, `GuideCheck.Logic "LOGIC CHECKED"`.
비용(편집기, 2560x1440, 2026-12-23): 외곽선 한 번 그리기 0.16 ms(곁의 12개), V를 누를 때 0.37 ms(59개; 그 뒤 화면 밖의 것을 빼고 빈 칸을 건너뛰게 고쳤으나, 고친 뒤의 값은 맥이 붐빌 때 잰 0.44 ms뿐이라 줄었는지 모른다). 한 장에 21번 겹쳐 그려 잰 값이다. MSAA를 켜기 전의 값이다. 글씨 0.05 ms, 쓰레기 0. 빌드에서는 재지 않았다.
던지기(게임의 낚싯줄로 계산, 물가에서): 0.3초 13 m, 0.55초 18 m, 0.8초 23 m, 1.1초 30 m. 천막 앞의 깊이는 차례로 약 1.0, 1.4, 1.7, 2.3 m이고 찌에는 1.6 m보다 깊어야 온다(갈대 속 붕어는 예외).

## 처음 하는 사람의 첫 20분 (코드의 순서로 따라간 것, 직접 해 본 것이 아님)

| 때 | 보이는 것 | 할 줄 아는가 |
|---|---|---|
| 0:00 | 호수만. 6초 뒤, 또는 1.5 m 걸으면 할 일과 표시 | 가만히 있으면 걷는 법이 나온다 |
| 0:06 | "물가에 서서 찌를 던지기 / 왼쪽 버튼을 1초쯤 눌렀다 놓기", 물가 16 m 표시 | 표시를 따라간다 |
| 0:25 | V 설명 | |
| 0:15 | 물가. 3초 서 있으면 던지는 법 | 얕으면 더 멀리 던지라는 말 |
| 1:00 | 찌가 닿으면 채는 법, 표시는 흐려짐 | 입질까지 5-16초 |
| 2-4 | 걸림, 감는 법, 챙기기/놓아주기 | 놓아주면 요리는 건너뛰고 미끼로 간다 |
| 4-8 | 장작더미, 모닥불, 굽기, 먹기 | 표시와 외곽선이 차례로 옮겨 간다 |
| 약 8:30 | 20시. "물가에 등불을 내려놓고 밤낚시 하기" | |
| 그 뒤 | "침낭에서 자기", 미끼 찾기, 루어대, 개울(달리기와 지도 설명), 배, 새 물고기 | |

## 날벌레 떼 (Midges, Assets/Shaders/Swarm.shader)

- 실제 모습(유튜브 vVSgmNQS9YI, EgwZjwVASGg, TmMPqVCgIHM, 위키미디어 "Mueckenschwarm 50p"와 "A swarm chironomids do nuptial flighting"): 날개는 보이지 않는 점, 어두운 숲 앞에서는 희고 하늘 앞에서는 검다. 느슨한 기둥이 바람에 기울고, 멀면 연기 같다. 실험실에서 잰 빠르기는 한 마리가 약 0.1 m/s.
- 메시도 행렬도 없다: `Graphics.RenderPrimitives` 한 번에 세 기둥 x 400점, 자리와 춤과 빛은 셰이더가 번호로 셈한다. 값은 자기 재질에만 넣는다. 스텐실 2(ExcludeFromTUAndAA)가 업스케일러에게 지워지지 않게 한다.
- 밤에는 물가에 내려놓은 등불(Lamplight.At) 앞에 하나가 모인다. 말은 "hatch" 하나, 플라이를 고르라는 말은 "hatch fly"(AnglerTackle).
- 그림: `Tools/unity.sh FixesCheck.MidgesDusk "MIDGES SHOT"` (Noon, Night도), Logs/midges/.

## 빌드에서 먼저 볼 것 (in the build, look first at)

- 날벌레가 움직일 때 깜박이거나 지워지는지(업스케일러에서 빼 두었다), 고개를 돌릴 때도.
- 저녁 물가에 처음 섰을 때 2초 안에 떼가 눈에 띄는지, 안내 표시를 끄고도.
- 외곽선이 걸을 때와 밤에, 1440p에서 끊기거나 너무 굵지 않은지.
- 줄이 우는 소리가 놓을 때를 알려 줄 만큼 들리는지.
- 패드의 떨림이 줄의 세기를 따라가는지(진짜 패드로는 해 본 적이 없다).
- V를 누를 때의 비용(마지막 값 0.44 ms, 맥이 붐빌 때).
- 모닥불 불꽃의 가장자리에 반점 무늬(광선 행진 시작점의 흔들림, Flame.shader)가 남는지. 편집기 사진은 TAA 이력이 쌓이지 않아 남는다. 게임에서도 보이면 프레임마다 움직이는 블루 노이즈로 바꾼다.
- 밑밥 위의 고리(Pouch.Drift, 0.45~0.8 m)와 보통 물고기 오름 고리가 보이는지. 편집기 사진에는 물 데칼이 그려지지 않는다.
