# 고침 인계 (2026-12-21)

브랜치 fixes-1221 (origin/integrate 72229b7에서), 작업 트리 /Users/epstein/Desktop/Games/WildCamping/.claude/worktrees/agent-ada679616fb320a1a.

## 먼저 알 것
- 새 작업 트리에는 fbx, jpg, wav, Assets/World/*.asset가 LFS 포인터로만 있다. 그대로 WorldBuilder.Build를 돌리면 Forest.cs:278에서 죽고 Rind.cs가 북벽 fbx마다 예외를 낸다. `git lfs checkout`(로컬 객체, 3초, 네트워크 없음)으로 채운다.
- 저장된 Lake.unity는 커밋되지 않은 세계 파일을 가리키므로, 새 작업 트리에서는 먼저 세계를 지어야 한다: `Tools/unity.sh FixesCheck.Build "LEDGE CHECKED"`(4분쯤, 세계를 짓고 걷기까지 본다).

## 고친 것
1. 폭포 뒤 길, 오른쪽에서 막힘 (0eb7340)
   - 까닭: 웅덩이 둘레에 흩어 놓은 떨어진 바위 하나(폭포 가운데에서 오른쪽 16.1 m, 벽에서 9.9 m, 웅덩이 위 1.1 m, 면이 85도)가 벽 쪽 비움 띠(WallAt + 3.5 = 9.67 m) 바로 바깥에 놓여 걷는 길을 막았다. 경사나 턱 높이 문제가 아니었다.
   - 고침: StreamBuilder의 그 돌들을 걷는 길(양쪽 대칭, (18,17)에서 (8,0.6)까지)에서 2.6 m 떨어뜨린다. 그 뒤 난수 순서가 바뀌어 웅덩이 둘레 돌 배치가 조금 달라진다.
   - 확인: `FixesCheck.Ledge`는 check_stream.sh walk와 같은 걸음을 편집기에서 한다(빌드 없이). 고치기 전 오른쪽 "5.1 m short, blocked by rock stones"(게임의 FAILED와 같은 거리), 고친 뒤 양쪽 모두 0.4 m, 턱 위 2.65 m.
2. 온천에 던진 찌가 바위 밑으로 (3246780)
   - 까닭: 온천 둘레의 땅은 바위 모델이고, 지형은 그 밑 1.5 m(가장 깊은 곳 1.96 m)에 묻혀 있다(Basins.Under). Angler.GroundAt은 지형만 읽어서 마른 바위에 떨어진 찌와 줄을 지형 높이에 그렸고, 물속 바늘 깊이도 지형까지로 쟀다.
   - 고침: SpringBuilder.Seen(모델 높이 식)을 Basins.Seen(p, 지형 높이)으로 옮기고, GroundAt이 온천 반경 12.5 m 안에서는 그것을 쓴다. SpringBuilder의 결과는 같은 식이라 바뀌지 않는다.
   - 확인: `FixesCheck.Spring`이 바위 충돌체에 2879곳 광선을 쏴 견준다: 평균 0.007 m, 95 %가 0.021 m 안(최대 0.37 m는 날카로운 테두리에서 12.5 cm 격자가 모서리를 자른 곳).

## 못 고친 것
3. 북벽의 희미한 직선
   - 찾은 것: WallCheck.Far의 far-low 사진(카메라 (75,520,1560)에서 아래로) 가운데의 밝은 가로줄은 x 47에서 64, z 1653, 높이 496.0 m의 걷는 길(WallBuilder.Ways) 윗면이다. 광선으로 보니 법선이 정확히 위(0도)이고, 위아래는 65도와 31도다(`FixesCheck.Lines`, Logs/lines.txt). 수평이고 곧은 평평한 띠가 해를 받아, 그늘진 북벽 위에 밝은 선으로 보인다. 그 끝에서 비스듬히 내려가는 밝은 선도 같은 길의 경사 구간이다.
   - 해 본 것: 평평한 칸의 밝은 절벽 층(5)을 어두운 바위와 풀로 바꿨지만 사진이 거의 그대로여서 되돌렸다(Logs/wall-paint-try). 칠이 아니라 모양과 빛이 원인이다.
   - 2차로 해 본 것(2026-12-21, 모두 되돌림): (가) 길 가운데 0.9 m 바깥을 20도 바깥으로 기울임: 바깥쪽은 36도가 됐지만 밝은 띠는 길 가운데의 평평한 1.8 m라 그대로(Logs/wall-tilt/far-low.jpg는 고치기 전, Logs/wall/far-low.jpg 자리에 찍었던 것은 덮임). (나) 턱 끝 돌을 1.2에서 3.5 m마다, 0.45 m부터: 100 m 밖에서 돌이 2에서 3 화소라 선이 끊기지 않음(Logs/wall-stones/far-low.jpg).
   - 남은 길: 걷는 가운데 자체가 수평 직선이라, 선을 없애려면 가운데 높이를 길이 방향으로 흔들거나(걷기 시험 필요) 땅 셰이더에서 평평한 면의 밝기를 낮춰야 한다(Ground.hlsl).
   - 처음 제안(WallBuilder.Carve, 걷기 시험 WallCheck.Walk를 다시 돌려야 함): 길 가운데에서 0.8 m 넘는 바깥쪽 윗면을 15에서 25도 바깥으로 기울게 하거나, 길 바깥 가장자리를 따라 2에서 4 m마다 돌과 풀 무더기를 놓아 선을 끊는다.

## 시험 명령
- 편집기(빌드 없이): `Tools/unity.sh FixesCheck.Again "LEDGE CHECKED"`(개울만 다시 짓고 걷기, Logs/ledge.txt), `Tools/unity.sh FixesCheck.Spring "SPRING GROUND CHECKED"`(Logs/spring-ground.txt).
- 합친 게임에서: `Tools/check_stream.sh walk` → "onto the ledge from right: ... ok"와 left도 ok. 온천: 탕 가장자리에 서서 찌를 물과 마른 바위 양쪽에 던져 볼 것. 물에서는 수면에 뜨고, 바위에서는 바위 위에 놓여야 한다. 사람이 볼 것: 바늘이 탕 바닥 위에 있는지.
- 게임을 빌드해서 돌려 보지는 않았다.

## 사진
- 북벽(고치기 전과 같음): Logs/wall/far-low.jpg, far-ledge.jpg, far-cone.jpg, far-below.jpg, far-air.jpg
- 칠을 바꿔 본 것: Logs/wall-paint-try/far-low.jpg

## 산정 호수 찌낚시 시험 (2026-12-21, 798ce66)
- 까닭: Frame이 시험 실행으로 보는 인자 목록(-bench, -soundcheck, -raincheck, -mirrorcheck, -streamcheck)에 -tarncheck가 없었다. 그래서 시작 화면과 저장 불러오기("player")가 돌아, 낚시 단계가 산정 호숫가에 놓은 플레이어를 저장된 아래 호숫가 야영지로 옮겼다(fish-1-waiting 사진이 아래 호수). 찌는 아래 호수 높이에 있었고, 온천 GroundAt 고침과는 상관없다.
- 고침: -tarncheck를 목록에 넣음. 이 작업 트리에서 빌드한 게임으로 `Tools/check_tarn.sh fish`: 곤들매기 0.18 kg, 은곤들매기 2.47 kg 모두 산정 호수, ok(Logs/tarn/run-01). `signs`: ok(Logs/tarn/run-02).
- 남은 위험: -campcheck, -boatcheck, -daycheck, -tacklecheck, -framecheck도 목록에 없다. 이 시험들은 시작 화면을 거치고, 끝날 때 Save.Write로 사용자의 저장을 덮어쓸 수 있다. 온천 시험(springsaved)처럼 저장을 일부러 쓰는 것도 있어 건드리지 않았다.
- 돌판 손끝(map and stone, lay-01 -100 mm): 끼임이 아니다. 돌판 두께가 45 mm라 -57 mm, -100 mm는 손끝이 돌 밑면 아래, 즉 가장자리를 밑에서 받쳐 쥔 것이다. lay-01, lay-02 사진에도 손가락이 돌을 뚫지 않는다. 고치지 않음.

## 물 읽기 표시 (2026-12-21)
- 개울의 솟음 고리: 개울 물은 HDRP 물 표면이 아니라 메시라서 Rings의 물 데칼이 닿지 않았다. Rings.Drop이 개울(Brook.Level이 있는 곳, 폭포 웅덩이와 온천 포함)이면 고리를 `_RiseRings`/`_RiseForce` 전역 배열(8개)에 넣고, Tick마다 Brook.Drift로 흘려 보내며 나이를 먹인다. StreamWater.hlsl의 RiseRings가 호수 데칼과 같은 모양(앞머리 뒤의 짧은 물결 묶음, 퍼지며 사라짐)으로 법선을 기울인다.
- 바람 속 호수 고리: Wind.Force가 3 m/s를 넘으면 높이를 최대 2.6배, 퍼짐을 최대 1.25배(9 m/s에서). 보통 오후(5 m/s)에는 1.5배. 바람이 셀 때 고리가 거품이나 선으로 그려지지 않고 물결만 커진다.
- 산정 호수 유입구: LiesBuilder.Runnel이 돌줄을 따라 좁은 물 띠(개울과 같은 stream_water 재질, 가파른 곳은 빠르고 부서진 물)를 깔고, Rill이 trickle.wav를 작게(0.45, 1.2 m부터 줄어듦) 튼다. 띠는 큰 바위를 타고 내려와 앞에서는 바위 앞의 가는 폭포로 보이고 위쪽은 가려진다. 돌들이 가파른 벽을 따라 올라가 앞에서 보면 쌓인 것처럼 보인다(전부터 있던 배치).
- 확인: `Tools/unity.sh FixesCheck.Water "WATER SHOT"`(세계를 지은 뒤), 사진 Logs/water/brook-rises.jpg와 brook-plain.jpg(같은 자리, 고리 없이), rill-near.jpg, rill-far.jpg. 단위 시험 `Tools/unity.sh TestRun.All "TESTS PASSED"` 136개 통과.
- 확인 못 한 것: 호수 데칼이 편집기에서 그려지지 않아 바람 속 고리는 사진으로 보지 못했다. 게임에서 볼 것: 바람 센 날 7 m 밖의 솟음, 개울에서 고리가 물살 따라 흘러가는지, 유입구 소리.

## 산정 호수 유입구 다시 (2026-12-21)
- 전에는 돌줄이 낭떠러지 벽을 따라 올라가 앞에서 보면 판돌이 허공에 층층이 떠 있었고, 물 띠는 큰 바위 뒤로 숨었다.
- 이제 눈 녹은 물이 실제로 내려올 곳, 산정 호수 북쪽의 눈 골짜기(TarnBuilder.Gully, Tongue와 같은 선)를 따른다. 눈 위의 물은 거의 안 보이므로 지형 칠에서 눈이 끝나는 쪽 자갈 가장자리를 따라(한쪽으로 줄곧, 부드럽게) 내려와, 맨 위 표면(지형이나 바위 메시)이 수면 아래로 내려가는 실제 물가에서 끝난다. 약 9 m, 5 m를 내려온다.
- 돌: rock_6..12, 0.22~0.55 m, 양옆 땅 높이의 낮은 쪽에 놓고 크기의 12 %를 묻는다. 물속에는 작은 것만.
- 물 띠는 땅에서 7~10 cm 띄운다(멀리서 지형이 거칠게 그려지면 얇은 막을 뚫고 올라옴). 너비 0.6~1.1 m.
- 물 닿는 곳 고리: Rill이 0.45~0.8초마다 0.6~1.1 m, 세기 0.35로(전에는 0.5~0.9 m, 0.22).
- 사진(편집기): Logs/water/rill-near.jpg(물 위 4 m에서), rill-shore.jpg(야영지 물가에서). 가까이에서는 하얀 물이 자갈 위로 호수에 드는 것이 보인다. 야영지 물가에서는 눈 가장자리에 가려 거의 안 보이고, 가운데 경사 부분도 둑에 일부 가린다. 편집기에서 물 데칼 고리가 그려지는지는 사진으로 확인하지 못했다.

## 유입구 앞의 밝은 판 (2026-12-21, 고치지 못함)
- rill-near.jpg 앞쪽의 모서리가 곧은 밝은 판은 메시도 데칼도 아니다. 광선이 맞는 것은 지형뿐이고(물 높이에서 0.00~-0.09 m), 그 자리에 경계 상자가 걸리는 렌더러가 없다. 물 표면을 끄면 그대로이고(rill-near-nowater.jpg), 지형을 끄면 그 자리에는 물 표면만 보인다(rill-near-noground.jpg). 즉 골짜기 입구에서 지형이 수면 바로 아래 몇 cm에 평평하게 놓인 턱이고, 아주 얕은 물 너머로 그 턱이 밝게, 지형 칸의 곧은 모서리로 보이는 것이다. 바로 옆은 -0.6 m로 깊다.
- 해 본 것(모두 되돌림): 물 메시를 1도마다, 실제 물가까지 6 m 더 넓힘(변화 없음). TarnBuilder.Basin에서 골짜기 앞 물속 비탈을 0.25로 완만하게(변화 없음).
- 다음에 볼 곳: 그 턱이 어디서 수면 높이로 맞춰지는지(TarnBuilder.Cut의 Basin과 Tongue 섞기, TarnRock의 SetHeights). 고친다면 골짜기 바닥이 물가에서 끊기지 않고 같은 비탈로 물속까지 이어지게. 조사 도구: `Tools/unity.sh FixesCheck.Band "BAND PROBED"`(Logs/band.txt).

## 비용 검토 (2026-12-21, 코드만 읽음)
고친 것
- Holding.Free: 매 틱 Search가 부르는데 `groups.Exists(g => g.key == key)`가 key를 잡는 람다라 매 프레임 할당(델리게이트와 클로저). 반복문으로 바꿈.

괜찮은 것(바꾸지 않음)
- Glimpse 가시 광선: 물고기마다 0.5~0.7초에 한 번, 80 m. 물고기 20마리면 초당 30번쯤, 무시할 만함.
- Risers/BrookRises: BrookRises는 Appetite.Beat마다 한 번(최대 Pick 4번, Seam 람다 하나 할당), Risers.Wet의 지역 함수는 대리자로 바뀌지 않아 힙 할당 없음.
- Rill: 0.45~0.8초에 한 번, Camera.main과 Rings는 한 번 찾아 둠(Wildlife가 없으면 0.5초마다 다시 찾음, 게임에는 늘 있음).
- StoneSounds: 매 프레임 조각 반복(열거자 할당 없음), 조각이 빠질 때만 새 목록.
- Ambience.Wavelets: 1.6~3.8초마다 GetAlphamaps 1x1 배열 할당 하나. Ambience.Insects는 밤에 벌레 소리 자리를 못 찾으면 프레임마다 woods.Tree를 다시 찾음(자리를 찾으면 멈춤).
- Feel/Rumble, Controls: 매 프레임 할당 없음. Controls.Any는 패드가 있으면 매 프레임 버튼 50여 개를 훑음(약 1 µs).
- Music: 1초에 한 번, Ask에서만 새 목록(곡을 고를 때).
- Hint.OnGUI: Controls.Words가 사전에 담아 둠, 문자열 새로 만들지 않음.
- 오늘 것 중 Renderer.enabled를 매 프레임 바꾸거나 property block을 쓰는 곳 없음.

남은 것(추정)
- Insects.Find: 날벌레 때인데 15 m 안에 물이 없으면 두 무리가 프레임마다 16곳씩 지형 높이를 읽음(프레임당 약 64번 SampleHeight, 0.05 ms 안팎). 0.5초에 한 번으로 줄이면 됨.
- LiesBuilder.Model(물에 쓰러진 전나무): LOD0이 전체 메시로 그림자를 드리움. 뿌리판처럼 가벼운 그림자 메시를 따로 두면 그림자 패스에서 나무마다 수천 삼각형을 덜 그림(몇 그루뿐이라 0.05 ms 안팎).
- LiesBuilder의 바위 더미(rock_N_look 프리팹)와 유입구 돌: 프리팹의 LOD를 그대로 쓰고, 유입구 돌은 그림자를 끔. 충돌체는 프리팹 것(유입구 돌은 걸을 때 발에 걸림, 의도).

## 유입구 앞 밝은 판, 두 번째 조사 (2026-12-21, 아직 못 고침)
- 앞서 적은 "평평한 턱"은 틀렸다. `FixesCheck.Shelf`(Logs/shelf.txt)로 1 m마다 재 보니 그 자리 지형은 물가에서 0.35~0.6 m/m로 고르게 기울고, 물가선이 동서로 8 m 넘게 곧게 뻗어 있을 뿐 턱은 없다.
- 아닌 것: 물 표면(꺼도 남음), 렌더러와 데칼(경계 상자에 걸리는 것 없음, Decal/Excluder 컴포넌트 없음), Ground.hlsl의 산정 호수 젖은 띠(배율 2.6을 4로 바꿔도 그대로, 되돌림), _Tarn 반경(64 m, 띠는 29 m). 지형 높이맵을 끄면(drawHeightmap) 사라지므로 지형이 그리는 것이다.
- 다음 후보: GroundTemplate.hlsl/Ground.shader에서 수면 아래 땅을 따로 칠하는 부분(물속 색이나 자갈 무늬가 수면 높이에서 딱 끊기는지), 지형 칠(TarnBuilder.Paint의 Pebble 층이 물가 아래에서 끊기는 곳). 사진 rill-near.jpg에서 띠 위쪽 경계가 물가선과 나란하니 높이나 Out으로 자르는 조건이 유력.

## 남았던 비용 두 가지 (2026-12-21)
- Insects.Find: 무리마다 0.5초에 한 번만(전에는 날벌레 때에 물이 멀면 프레임마다 16곳).
- 죽은 전나무 26그루(LiesBuilder 2, ShallowsBuilder, PlacesBuilder): LiesBuilder.Shaded가 단계를 만든다. 모든 단계의 그림자를 끄고, 둘째 단계 메시를 그림자 전용으로 복사해 가까운 두 단계에 넣는다(숲의 전나무와 같은 방식). 전에는 ShallowsBuilder와 PlacesBuilder의 전나무가 모든 단계에서 그림자를 드리웠다. 뿌리판은 이미 그림자 전용 메시를 쓰고 있었다.

## 유입구 앞 밝은 판, 세 번째 (못 찾음, 여기서 멈춤)
- 아닌 것 추가: 땅 셰이더에 물 아래 땅을 따로 칠하는 부분은 없다. TarnBuilder.Paint에도 물가에서 딱 끊기는 조건이 없다. 비에 젖음(Rain.hlsl의 Wet와 지붕 지도)은 편집기에서 _Wetness가 0이라 아니다. 지형 기본 지도 거리는 1500 m라 아니다.
- 남은 생각: 편집기 사진에서만 생기는 것일 수 있다(HDRP 물의 굴절이나 깊이 앞 처리, 30번 그린 사진의 시간 누적). 빌드한 게임에서 그 자리에 서 보는 것이 먼저다.

## 날벌레 떼가 흰 실타래로 보이던 것 (2026-12-21)
- 까닭: 편집기 사진에서만. Midges.Draw가 Graphics.RenderMeshInstanced로 그리는데, 이 호출은 다음 그리기까지 쌓인다. 플레이 중에는 틱마다 프레임이 끝나 비워지지만, 편집기 사진(HoldingCheck.Sizes처럼)은 프레임이 끝나지 않은 채 몇 초를 틱하고 그려서 그동안의 모든 그리기가 한 장에 겹쳤다. 날벌레 하나하나가 지나간 길 전체가 흰 실처럼 보인 것이다(움직임 흐림이었다면 곧은 줄이었을 것).
- 고침: 플레이가 아닐 때는 무리마다 그리기 한 번을 다음 그리기까지만 쌓는다(RenderPipelineManager.endContextRendering으로 셈). 플레이는 그대로. 덧붙여 플레이에서 무리가 처음 나타나거나 자리를 옮긴 프레임, 늘어난 날벌레는 이전 위치를 지금 위치로 두어 한 프레임 꼬리가 생기지 않게 했다.
- 확인: `Tools/unity.sh FixesCheck.Midges "MIDGES SHOT"`(해질녘 물가, 10초 동안 무리를 보며 틱한 뒤 찍음). Logs/water-midges/without-guard.jpg(보호를 끈 것: 흰 공), after.jpg(작은 점들). 단위 시험 통과.

## 북벽 직선 (2026-12-21, 줄임)
- 까닭(다시 확인): 높이 496 m 걷는 길의 평평한 가운데가 해를 받아, 그늘진 북벽 위에 곧고 밝은 줄로 보인다. 칠(어두운 바위로)과 바깥 기울이기는 효과가 없었다. 밝기는 칠이 아니라 빛에서 온다.
- 고침: WallBuilder.Rubble의 턱 끝 바위를 1~2 m로, 1.5~3.5 m마다(전에는 0.35~1.15 m, 2~8 m마다). 사면 차이 허용을 0.9에서 1.4 m로 넓혀 처진 턱 끝에도 놓인다. 걷는 폭과의 거리 조건은 그대로라 길은 막지 않는다. 100 m 밖에서 바위가 줄을 끊어 자로 그은 선으로 읽히지 않는다(완전히 사라지지는 않음).
- 확인: WallCheck.Far(Logs/wall-big/far-low.jpg, 전: Logs/wall-big-before/far-low.jpg), far-ledge.jpg(길 위에서 본 턱 끝 바위). WallCheck.Walk: 2곳에서 막힘(up 0 x 50.8, up 8 x 96.3), 둘 다 땅만 닿는 가파른 칸(55도, 46도)이라 바위와 상관없고 전부터 있던 것으로 본다(바위는 깎은 뒤에 놓여 땅을 바꾸지 않음). 단위 시험 통과.

## 유입구 앞 밝은 판, 네 번째 (못 찾음)
- 아닌 것 추가: 땅 모양 지도(_GroundShape, 열림)를 흰색으로 바꿔도 그대로. 산정 호수 물의 산란색은 어둡다(0.01, 0.11, 0.15).
- 앞서 "물 표면을 꺼도 남는다"고 적은 것은 믿을 수 없다. 그 사진에서도 오른쪽의 어둡고 반사하는 물이 그대로 그려졌다. 편집기에서 GameObject를 꺼도 HDRP 물이 계속 그려졌을 수 있다. 그렇다면 띠는 물가 0~9 cm 깊이의 물 그 자체일 수 있다.
- 편집기 사진으로는 가를 수 없다. 빌드한 게임에서 유입구 앞에 서서, 물 표면 디버그 보기를 켜거나 Tarn water 컴포넌트(enabled)를 끄고 보는 것이 다음 순서다.

## 북벽 직선, 바로잡기 (2026-12-22)
- bf2ac06의 큰 턱 끝 바위는 걷기 검사에서 길 0번과 8번을 막았다(바꾸기 전 integrate의 WallBuilder로는 0곳, 605초). 2 m 바위의 안쪽이 걷는 폭으로 0.2~0.3 m 들어왔기 때문. 바위 자체의 크기로 안쪽을 걷는 폭 밖에 두니 0곳이 되었지만, 그러면 바위가 턱 아래 비탈에 놓여 밝은 줄을 가리지 못했다. 무너진 돌무더기(고르지 않은 간격, 0.7~2.2 m, 몇 개씩 모임)도 같은 이유로 줄을 끊지 못했다. 바위 변경은 모두 되돌렸다(integrate와 같음).
- 진짜 고침: 땅의 열림 지도(_GroundShape)는 GroundBuilder가 북벽을 깎기 전에 만든다. 벽에 파낸 턱은 원래 비탈의 밝기를 그대로 가져 멀리서 밝은 줄로 보였다. WallBuilder.Add가 Carve 뒤에 TarnRock.Shade로 북벽 영역(520 m)의 열림을 다시 계산한다. 이제 496 m 길은 어둡고 풀빛 도는 가는 턱으로 보이고, 비스듬한 길도 덜 밝다(Logs/wall-open/far-low.jpg, 전: Logs/wall-big-before/far-low.jpg). 그리기만 바뀌고 땅 높이와 물건은 그대로라 걷기에는 영향이 없다.

## 유입구 앞 밝은 판, 빌드한 게임에서 (2026-12-22)
- 빌드한 게임에도 있다. `Tools/check_tarn.sh 30,31`(TarnPlay에 넣은 30-inlet, 31-inlet-nowater: 편집기 rill-near와 같은 자리, 13시)로 찍은 Logs/tarn/run-03/30-inlet.jpg에 같은 곧은 모서리의 밝은 판이 보인다. 편집기 사진만의 것이 아니다.
- 31-inlet-nowater는 실패: Tarn.Water.enabled를 꺼도 보고에 "water drawn"으로 나왔다. 게임 안에서 무언가(Tarn 쪽으로 보임)가 매 프레임 다시 켠다. 물을 끄고 보려면 그쪽을 먼저 막아야 한다.
- 새로 아닌 것: 유입구가 떨어뜨리는 물결 고리(물 데칼). 편집기에서 Ring 데칼을 모두 끄고 찍어도(rill-near-norings.jpg) 그대로.
- 지금까지 아닌 것 모두: 렌더러와 데칼, 땅 셰이더의 젖은 띠, 열림 지도, 비 젖음, 지형 기본 지도 거리, 땅의 턱(고른 비탈), 물 메시 범위, 물 산란색, 물결 고리. 남은 것: HDRP 물 자체(아주 얕은 0~9 cm 물), 게임에서 물을 제대로 끄고 보는 것이 다음 한 걸음.

## 유입구 앞 밝은 판: 눈 비탈의 반사, 닫음 (2026-12-22)
- 편집기 한 번에 세 가지(FixesCheck.Water): (b) 둘레 80 m의 눈 칠을 어두운 바위로 바꾸면 판이 사라진다(rill-near-b-nosnow.jpg). 판은 눈 비탈이 물에 비친 것이다. (a) 화면 공간 반사를 끄도 그대로(rill-near-a-nossr.jpg): 화면 공간 반사가 아니라 물 자체의 반사. (c) 카메라를 10도 숙여도 아래 모서리는 세계의 같은 자리에 있다(rill-near-c-pitchdown.jpg, pitchup): 화면 가장자리에서 반사가 끊기는 것이 아니라, 비친 광선이 눈에서 위쪽 어두운 절벽으로 넘어가는 자리로 보인다.
- 판단: 실제 물이 하는 일이다. 고칠 것 없이 닫는다. 앞서 "땅이 그린다"고 본 것은 지형을 끄면 눈도 함께 사라져서였다.
- 같이 고침: 유입구 물 띠가 물에 들 때 옆이 곧게 잘려 판처럼 보였다. LiesBuilder.Runnel이 7줄로, 옆으로 갈수록 불투명도와 거품이 0까지(가장자리는 조금 들쭉날쭉), 끝은 마지막 1.5 m에 걸쳐 흐려진다(rill-near.jpg).
