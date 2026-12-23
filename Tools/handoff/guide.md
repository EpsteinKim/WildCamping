# 안내 (Guide)

코드: `Assets/Scripts/Guide/` (Guide, Goals, Glow, GlowPass, Ink), 셰이더 `Assets/Shaders/Glow.shader`, `Ink.shader`, 장면에 넣기 `Assets/Editor/GuideBuilder.cs`.
WorldBuilder.Build에 한 줄: `GuideBuilder.Add(player, ground);` (ShoreBuilder.Add 다음, 맨 끝).

- **할 일**: `Goals.cs`의 표가 전부다. 게임 상태(`Goals.Now`)만 보고 위에서부터 맞는 첫 줄을 고른다. 새 할 일은 표에 한 줄과 `GoalTests`에 한 줄.
- **곳**: 자리는 `Guide.Where(name)`이 그때그때 Brook, Sites, CampSpot, SketchMap에서 읽는다. 숫자로 적은 자리는 없다. 말에 장소 이름이 나오면(`Goals.Named`) 표시가 뜬다. 새 장소 이름은 그 표에 넣는다.
- **외곽선**: `Glow.Show(renderer 또는 component, colour, seconds)`, `Glow.At(at, radius, colour, seconds)`, 몸이 없는 것의 이름은 `Glow.Note(name, at, radius, seconds)`. 아무것도 빛나지 않으면 패스가 꺼진다.
- **글씨**: `Ink`는 OnGUI와 편집기 검사가 같은 코드로 그린다. 그래서 검사 그림이 게임 화면과 같다.
- **조작**: V 누르고 있기(R3 꾹) 둘러보기, M(보기 단추 꾹) 지도, H(R3 꾹 + 보기 단추) 숨기기. 패드의 J와 N은 이제 떼는 순간에 듣는다.
- **설정** `Settings.Now.guide`: 0 끄기, 1 조금(할 일, 목표, 보고 있는 것), 2 자세히.
- **지도**: `SketchMap`의 Scale, West, South는 땅 크기에 맞춘 상수다. 땅을 줄이면 같이 고친다.

검사: `Tools/unity.sh GuideCheck.Run "GUIDE"` (그림 Logs/guide/NN), `GuideCheck.Cost "GUIDE COST"`, `GuideCheck.Logic "LOGIC CHECKED"`.
비용(편집기, 2560x1440, 2026-12-23): 글씨 0.05-0.07 ms, 외곽선은 물건 곁에서 약 0.4 ms, V를 누를 때 약 0.7 ms. 재는 잡음이 0.4 ms라 빌드에서 다시 재야 한다. 낚시 중에는 외곽선이 없다.

## 처음 하는 사람의 첫 20분 (코드의 순서로 따라간 것, 직접 해 본 것이 아님)

| 때 | 보이는 것 | 할 줄 아는가 |
|---|---|---|
| 0:00 | 호수만. 6초 뒤, 또는 1.5 m 걸으면 할 일과 표시 | 가만히 있으면 걷는 법이 나온다 |
| 0:06 | "물가에 서서 찌를 던지기", 물가 50 m 표시 | 표시를 따라간다 |
| 0:25 | V 설명 | |
| 0:30 | 물가. 3초 서 있으면 던지는 법 | 얕으면 더 멀리 던지라는 말 |
| 1:00 | 찌가 닿으면 채는 법, 표시는 흐려짐 | 입질까지 5-16초 |
| 2-4 | 걸림, 감는 법, 챙기기/놓아주기 | 놓아주면 요리는 건너뛰고 미끼로 간다 |
| 4-8 | 장작더미, 모닥불, 굽기, 먹기 | 표시와 외곽선이 차례로 옮겨 간다 |
| 약 8:30 | 20시. "물가에 등불을 내려놓고 밤낚시 하기" | |
| 그 뒤 | "침낭에서 자기", 미끼 찾기, 루어대, 개울(달리기와 지도 설명), 배, 새 물고기 | |
