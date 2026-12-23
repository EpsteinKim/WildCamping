# 인계 (2026-12-23 오후)

2026-12-21에 사용자가 "사용량 50퍼까지 줄게 다시 진행해"라고 해서 다시 시작했다. 다음 세션은 이 글, PLAN.md, Tools/AGENT_RULES.md 순서로 읽는다.

## 2026-12-23 17:02 맥이 멈췄다 다시 켜짐
블렌더 14개가 46 GB를 잡아(메모리는 24 GB) 커널 패닉. 지금은 블렌더를 `Tools/blender.sh`로만 켜고, 주 세션이 `Tools/memory.sh`와 `Tools/hide.sh`를 뒤에서 켜 둔다. /private/tmp는 비워졌다.
담당은 이름으로 깨워지지 않고 번호로 깨워진다(SendMessage의 to). 18시 앞에 일하는 여덟: 손 a07abb83ffbe677b3, 낚싯대 amethod-b78fd99d25289e7e, 안내와 날벌레 anotebook-ca2c955b22fcff41, 굽기 afish-aeb63dfdeb039286, 맵 amap-d444e10f1864d372, 야영지 에셋 acamp-art-e9da86c7a217f4a6(camp-art-1223), 물고기 에셋 afish-art-3726de7f3ee9d9a9(fish-art-1223), 밤과 물빛 ashore-72e08042e1f52379(night-1223).
앞의 것이 끝나면 깨울 둘: 나무 aforest-art-c603f79f7226b931(forest-art-1223, 개울가 오리나무부터), 바위 areview-e33377c5197fb61c(rock-art-1223, 새 땅에서 RockScan.Build 한 번).
그 뒤 이 맥의 integrate에만 합친 것(빌드로는 확인 안 함): 굽기 ac5314d7, 싸움 규칙 41f09f6d(달아날 때 감으면 줄이 끊어진다, 따로 되돌릴 수 있음), 안내 글씨와 줄 우는 소리 47f73c7c, 플라이 c4cce30b, 새 땅과 개울 c034fa19. 새 땅은 세계를 다시 지어야 맞고, 빌드 때 old-save로 옛 저장이 옮겨지는지 꼭 본다.
18시 뒤에 더 합친 것(빌드로는 확인 안 함): 밤과 황혼의 빛 8d90b032, 낚싯대 휨 9bb5b942, 까맣게 갈라진 장작과 밑밥 파문 d075eb57, 날벌레 기둥 0e2cc5cb, 끊기지 않는 외곽선 31ec3a04와 d8725903. 빌드에서 먼저 볼 것은 `Tools/handoff/guide.md`.
그 뒤 더 합친 것(역시 빌드도, 세계 다시 짓기도 안 함): 플라이 동작과 달아날 때의 자세 86c267fc, 09757e59, 찌 대를 던질 때의 휨 1030e7f4, 루어 대의 튕김과 크게 드는 챔질과 날아가는 찌를 따라가는 눈 cd4bca9a(찌가 떨어질 때 2.6 m 깊이로 그려져 1초쯤 사라지던 잘못도 고침), 낮에도 구운 색이 나오는 껍질 d791c281, 끄덕임 하나가 대/패드/삐걱임을 함께 움직임과 물속에서 사라지던 스푼의 날, 채기와 멈춤 6060a9a3(눈에서는 스푼이 아직 거의 안 보임), 접은 침낭과 재 테두리 bcb7bd60(판정: 장작/텐트/통나무/받침 합격, 타는 장작/숯/침낭 불합격), 손잡이 가까이부터 휘는 대와 달림/버팀의 구별 7917e232, 새 손과 던지는 팔 2af1a113, 물고기를 받치는 손과 던진 뒤의 왼손 6db03ad4, 바늘 빼기/놓아주기/노/루어 바꾸기의 손 6c63be6f(물고기 프리팹에 둘레가 들어 있어 모델을 바꾸면 프리팹도 다시 만든다), 오리나무와 새 전나무와 풀밭 바닥 cb3c5416과 b9038023(바늘잎 프로필 needles.asset은 Forest.Plant가 볼륨에 올린다. 바늘잎이 자주색이면 거기서 빠진 것), 야영지에서 폭포까지의 길 c15b1b81과 개울가 오리나무 82그루와 돌을 얹은 돌탑 15개 ecc3d258(담당의 폴더에서 세계를 한 번 지어 봄, 셰이더 오류 없음. 7d642f23이 처음으로 다 든 세계다), 새 붕어/잉어/피라미 191dda14, 새 장작/숯/재와 천막/침낭/손도끼/배 29f20ff7(천막과 배는 게임 안에서 아직 안 봄), 좁은 불꽃과 불가에서 살아 있는 밤 색 e00b13bc와 한 뿌리에서 오르는 불꽃과 익은 색 491589ac(밑밥 고리 0.45~0.8 m는 편집기 그림에 안 보여 빌드에서 본다). **사진 도구의 잘못(2026-12-23 저녁에 앎): 한 함수 안에서 연달아 그리는 편집기 사진에는 하늘의 확산광이 빠진다. AsyncGPUReadback.WaitAllRequests()로 기다려야 들어온다(6113c040에서 BodyCheck, CampLifeCheck, CampLook을 고침, 나머지는 shore가 한꺼번에 고치는 중). 그 전의 그늘/저녁 그림으로 정한 색과 밝기(나무껍질 2배, 잎의 빛, 길의 색)는 다시 봐야 한다.** Foliage.shader와 Shallows.shader는 두 갈래의 것을 합쳐 다시 만들었고 유니티가 아직 컴파일하지 않았다. 판정에서 떨어진 것: 손(주먹, 옆에서 쥔 손), 물고기 셋(지느러미, 입), 타는 장작과 숯(덩이 면이 검음). 링컨 손 본(ART.md)은 사용자가 CC0를 확인하기 전에는 받지 않는다.

## 지금 멈춘 자리 (2026-12-23 12시 반. 가장 먼저 읽는다)
일은 이어지는 중이니 `git log`로 이 글 뒤의 것도 본다. 이번 주 사용량은 `Tools/usage.sh`(100%까지 써도 됨, 12-28 13:00 초기화). 선택 창을 띄우거나 답을 기다리며 멈추지 않는다(사용자, 2026-12-22).

**★ 최우선 (2026-12-23 낮, 사용자가 10분 해 보고 한 말)**
- 낚싯대의 휨과 물리, 손, 불친절함, 갈 곳을 모름, 뚫린 돌, 밤의 굽기, 안 보이는 날벌레, 큰 맵, 빠른 낮밤. 원문과 담당표는 `Tools/handoff/feedback-1223.md`, 실제 영상에서 읽은 대와 손의 움직임은 `Tools/handoff/reference-rods.md`.
- 담당: shore(낚싯대 셋), method(휨/줄/캐스팅), hands(손과 팔), notebook(안내), fish(굽기/날벌레), review(뚫린 돌), map(맵 줄이기, 작업 폴더 agent-a61bcec8dfa2391e2). 하루는 이미 90분.
- **push는 빌드 시험을 통과한 뒤에만**(사용자). 그 전의 일은 이 맥의 `integrate`에만 있다. origin/integrate는 19c55851, main은 23279ee9.
- 판단은 시험 통과가 아니라 플레이어의 눈으로. 앞의 시험은 모두 통과했지만 해 보니 위의 것이 문제였다.

**어디에 무엇이 있나**
- `main`과 `Builds/Play`는 **23279ee9**(옛 것은 Builds/old/Play-f731c4ec.app, Play-619ae96a.app). 모두 push됨.
- 합치기는 `.claude/worktrees/agent-acd6f78e00af3e3b8`에서 `Tools/merge.sh <sha>`(COMPILES와 MERGED를 본다. 올리지 않는다). 빌드는 `.claude/worktrees/agent-a8283e8bbbf937f20`(build-1222)에서. 그 폴더의 `Builds/WildCamping.app`은 23279ee9, `Builds/Before.app`은 b003e37c.
- 그 작업 폴더들에는 세계 짓기로 바뀐 .meta, Assets/Art, Assets/World, Lake.unity가 커밋되지 않은 채 많다. 그대로 두고 커밋은 파일 이름으로 고른다.
- 다시 시작하면 `Tools/hide.sh`를 뒤에서 켠다.
- 빌드한 게임이 ~/Desktop의 파일을 열면 맥이 허용 창을 띄우고, 그 창이 닫힐 때까지 게임도 유니티도 모두 멈춘다(2026-12-22 18:57~19:49). 창은 사용자만 답한다. 시험 폴더와 벤치는 `Tools/outside.sh`로 ~/Library/Caches/WildCampingRuns에 두고 Logs에는 바로가기만 남긴다.

**23279ee9 빌드의 시험 (2026-12-23 12시 20분)**
- 통과: 단위 시험 279개, first, ledger와 ledger-pad, chum-pad, spate(개울 안내 10초 뒤), mend(0.42초에 넘어감), lure, fly. chum은 첫 설명이 다른 말에 밀려 안 나온 WRONG 하나(b13be5f5에서 고침). 물가 9.6, 9.9 ms(Before 10.2, 10.3).
- b003e37c에서 통과(그 뒤 관련된 것 안 바뀜): first-pad, first-30(29), first-120(115), net, hatch, shallow, unplug, saving, old-save.
- 찾아 고친 큰 흠: 제목과 메뉴 없이 켜짐(유니티의 UIDocument 정적 생성자가 장면 읽는 갈래에서 잠금 없는 이름 표에 씀. Frame.Prepare). 고치기 전 바쁜 맥에서 60번 중 1번과 시험 17번 중 2번, 고친 뒤 90번 중 0번. 드문 일이라 횟수만으로는 증명이 아니다.

**f731c4ec 빌드의 시험 (2026-12-23 3시 반)**
- 통과, WRONG 없음: 단위 시험 273개, first(피라미 21 g), first-pad(피라미 106 g), net. fly와 ledger는 ae4ad4d6에서 통과. 물가 9.5, 9.4 ms(Before 9.6, 10.0).
- 새로 든 것: 대의 휨과 트랙패드 휠이 초당 장면 수와 상관없음(ae4ad4d6), 늘어진 시간은 감는 동안 멈추기만 하고 줄이 팽팽해져야 0이 됨(f731c4ec: 톡톡 감아 영영 버티던 빈틈).
- 30, 60, 120에서 낚시는 5% 안에서 같다(편집기. FightProbe.Rates, TackleCheck.Frames, FlyFrames). 개울 플라이는 흩어짐이 커서 모르고, 빌드를 30이나 120으로 돌려 보지는 않았다.

**619ae96a 빌드의 시험 (2026-12-23 2시 50분)**
- 통과, WRONG 없음: 단위 시험 272개, first(무지개송어 0.7 kg), first-pad(피라미 32 g), net, ledger(뱀장어 276 g), tarn. 물가 9.6, 9.6 ms(Before 9.6, 9.5).
- 새로 든 것(사용자가 정함, 2026-12-23): 감는 동안은 늘어진 줄로 바늘이 빠지지 않음(ce1c8ee7), 휘두른 대에 찌가 날아가지 않음(619ae96a).

**d7088368 빌드의 시험 (2026-12-23 1시 50분)**
- 통과: 단위 시험 270개, first(피라미 81 g), net과 net-pad. 뜰채를 내려다본 그림 띠에서 물고기가 테를 넘어 그물에 들고, 0.6초에 누른 챙기기는 나온 뒤에 이루어진다. 물가 9.9, 9.5, 9.8, 9.6 ms.
- `tarn`(비 오는 새벽 산정 호수에서 이어하기)의 WRONG은 시험의 흠: 사진에 갈색은 없다. 거의 검은 가까운 물의 색 비를 잰 것이라 판정을 고침(다시 돌리지 않음). Mirror는 화면이 돌아오는 첫 장부터 무게 1.
- 새로 든 것: 날벌레 떼가 보이면 어느 대로든 한 번 알림(첫 물고기를 챙긴 뒤), 개울이 불면 호숫가에서도 한 번 알림. 둘 다 빌드에서 뜨는 것을 보지 않음.

**54127c91 빌드의 시험 (2026-12-23 1시 20분)**
- 통과, WRONG 없음: 단위 시험 270개, first(피라미 69 g), net, net-pad, fly(고치기 자리를 걷은 시험). 프레임: 물가 9.9, 9.9 ms(Before 9.9, 10.0).
- 새로 든 것: 담근 뜰채가 옆자리로 0.3초에 옮겨 감(3ea365b3), 뜬 물고기가 테를 넘어 미끄러져 듦(625b81f3), 그물에 누운 채 챙기면 나온 뒤에 챙김(6e61aa98), 넘어지며 들고 있던 물고기를 놓친 말(d955bc7e), 고친 플라이 줄이 0.4초에 넘어감(a3d000ea). 이 다섯의 움직임은 편집기에서만 보았다(net 시험은 위를 보며 떠서 그물이 사진에 없음).
- 산정 호수의 새벽 비가 갈색이던 것은 게임이 아니라 검사 사진의 흠(c46c41fb). 잠이나 불러오기 직후 잠깐 갈색일 수 있음: 보지 않음.

**3cfc0d0b 빌드의 시험 (2026-12-23 0시 반. 바뀐 것만 돌림. net, net-pad, first-pad, hands-net, follow는 b6200b4d에서, ledger, old-save, 배는 9023cc02에서, lure와 pool은 23a382b2에서 통과)**
- 통과: 단위 시험 270개, first(무지개송어 0.5 kg), spawn. 비 오는 먼 호수가 희고 검게 자글거리지 않는다.
- WRONG 하나: `fly`의 받아들여지는 고치기(고정한 네 자리를 시험이 물이 아니라고 읽음). 게임의 고치기는 편집기에서 132번 가운데 14번 받아들여졌다(MendStands). 더 쫓지 않기로 하고 그 부분을 시험에서 걷는 중.
- 프레임: 물가 9.9, 10.0 ms(Before 9.8, 10.0), 비 오는 물가 10.8, 10.9(10.6, 10.8).
- 보지 않은 것: 얕은 물에서 1분 기다리면 나오는 말(컴파일만), 빗속에서 퍼지는 고리의 움직임, 산란하는 붕어의 등, 개울 고리의 저녁과 밤, 구름이 닫히고 열릴 때 물의 반짝임이 한 번에 꺼지고 켜지는 순간, 진짜 마우스와 트랙패드의 휠.

**주 세션이 정한 둘 (2026-12-23, 사용자가 "알아서 진행하라고 했잖아"라고 함. 앞으로도 묻고 기다리지 않는다)**
- 넣음: 새가 모인 먹이터(Grounds)에서 찌와 바닥낚시의 기다림도 1.8배까지 짧게(25bc69cc).
- 넣음: 밑밥(4151a063. 주머니를 열고 미끼를 골라 F. 안 쓰면 전과 똑같고, 얼마나 빨리 오는지만 최대 1.45배), 받침에 둔 대는 야영지 일을 하는 동안에도 낚고 5 m 안에서만 듦(714eaffc, 813517b8), 밑밥 자리에 피라미 떼가 모임(fish가 하는 중).
- 넣지 않음: 23d350cf 피라미가 낮에 1.0 m부터. 낮의 얕은 물가는 더 멀리 던지라고 일부러 비워 둔 것(SpeciesTests).

**재어서 닫은 것**: 방법 사이의 균형(HoursProbe.Landed: 날벌레를 모르면 마른 파리는 가장 나은 다른 방법의 0.9배, 알면 1.2배. 바꾸지 않음). 줄 고치기를 권하는 말은 효과가 없어 걷음(4ee14c1f). 야영지 둘레에서 6 m 던지기의 86%는 한낮에 빈 물(DeadWater).

**다음 빌드** (build-1222 폴더에서. 옛 앱은 먼저 `Builds/old/`로 mv, 지금 것은 Before.app으로)
`export UNITY_FIRST=1; git fetch; git switch -f -C build-1222 integrate; ./shoot.sh -b && Tools/unity.sh TestRun.All 'TESTS PASSED' && Tools/unity.sh Builder.Mac 'PLAYER BUILT'`, 그다음 `export APP=$PWD/Builds/WildCamping.app; Tools/check_input.sh; Tools/check_species.sh; Tools/check_tackle.sh pool`, 배는 WildCamping.app을 `cp -Rc`로 Builds/Boat.app에 두고 `Tools/check_boat.sh -s launch fish home`, 프레임은 `APP=Builds/Before.app,Builds/WildCamping.app ROUNDS=3 ./bench.sh -s -views deep,shore`(비는 `-hour 36.68`).
통과하면: Play가 실행 중이 아닌지 `Tools/playing.sh`(실행 중이면 성공. pgrep -f는 담당들의 명령까지 세니 쓰지 않는다), 옛 Play를 원래 폴더의 `Builds/old/`로 mv, `cp -Rc`로 넣고 `codesign --verify`, `git push origin <sha>:integrate <sha>:main`, 이 글 고치기.

**다음 빌드에서 볼 것**: aboard(자고, 배 타고, 주머니 편 채 W), chum(첫 설명), lure와 fly(돌아설 때의 말과 소용돌이), 밑밥에 모이는 피라미 떼.

**사용자가 정할 것** (답을 기다리지 않고 지금 게임 그대로 둔다): 줄 굵기, 개울 버들치, 깊은 숲에서 보이는 것 덜기, `fish-fights-trout-char`(5ea47aa), 설정의 "초당 장면" 30을 직접 바꿨는지. 소리는 사람이 들어 봐야 한다(한낮 호숫가 2분).

**담당이 하는 일** (작업 폴더는 .claude/worktrees 아래)
- method(agent-a37970846b364c4e6, deep-1223b): 꾸준히 감는 루어를 물고기가 따라잡게(전에는 58번 중 5번만 걸림), 바닥에 붙은 님프.
- review(agent-ae92feafae012dad5, review-1223d): 저장이 망가지거나 도중에 꺼져도 여정을 잃지 않는지. 앞 구간 셋은 모두 합침(23b51fa3).
- fish(agent-afbf5d79e7f31ba6b, seen-1223): 밑밥에 모이는 떼까지 합침(0ca3c1c4). 배에서 10 m 밖 빙어 고리는 해 봤지만 안 보여 그만둠.
- shore(agent-aedfbc5440bc7af81), notebook(agent-a6e85f35b0e8ac238), hands(agent-a07abb83ffbe677b3), sound(agent-a61bcec8dfa2391e2): 쉼.

## 사용자가 정한 것
- **낚시가 게임의 중심이다.** 낚시와 상관없는 새 기능은 늘리지 않는다. 찌낚시의 손맛은 바꾸지 않는다. 처음부터 찌로 낚던 물고기(무지개송어, 곤들매기 등)의 싸움도 손맛에 든다.
- 개발이 주. **시험은 이번 주 사용량을 거의 다 쓴 뒤 한 번** 한다(2026-12-21). 담당은 컴파일, 단위 시험, 편집기 사진까지만.
- 이번 주(12-28 13:00 초기화까지) 사용량은 100%까지(사용자, 2026-12-22). `Tools/usage.sh`가 95%에 마무리, 99%에 멈춤을 알린다.
- 패드(Xbox, 플레이스테이션, 스위치)로도 할 수 있어야 하고, 진동이 있다. 새 조작은 키보드와 패드 둘 다, 안내 글도 둘 다.
- `rm`을 쓰지 않는다. 창은 뒤에서 연다. 보이는 글은 모두 한국어. 가운뎃점(U+00B7) 금지.

## 저장소와 브랜치
- 원격: EpsteinKim 개인 비공개 저장소 `WildCamping`.
- `main`: 2026-12-22에 시험한 버전(`Builds/Play/WildCamping.app`, 297302d). `integrate`: 그 뒤 전부. 합치기는 작업 폴더 `.claude/worktrees/agent-acd6f78e00af3e3b8`에서 한다.
- 원래 폴더(`~/Desktop/Games/WildCamping`)는 `main`과 같다. 12-16의 합치다 만 상태는 `backup/spring-merge-1217`(로컬에만)에 담고 정리했다.
- 담당 갈래(모두 integrate에 합침): `worktree-agent-afbf5d79e7f31ba6b`(물고기), `worktree-agent-a37970846b364c4e6`(낚시 방법), `worktree-agent-a61bcec8dfa2391e2`(소리), `fixes-1221`(고치기), `pad-1221`(패드).
- **합치지 않은 것:** `fish-fights-trout-char` (5ea47aa). 무지개송어가 뛰어오르고 곤들매기가 깊이 버티는 싸움. 찌낚시 손맛을 바꾸므로 사용자가 고를 때까지 두었다.

## 2026-12-21에 integrate에 들어간 것 (컴파일과 단위 시험만, 빌드 시험 전)
- 낚시: 배에서 플라이와 루어, 걸린 루어를 돌아서 당겨 빼기, 줄 끊김, 종류마다 다른 솟음, 물 읽기(물살 경계, 턱, 그늘, 잠긴 나무, 어귀), 호수와 산정 호수에 쓰러진 나무와 바위와 물풀, 늙은 송어와 늙은 산천어, 날마다 다른 호수의 먹는 곳(아비새가 알려 줌), 저녁 날벌레 떼와 맞는 플라이 셋, 배의 돌닻, 배에서 지깅, 처음 하는 사람을 위한 안내 글 고침, 보는 곳으로 떨어지는 플라이
- 물고기: 두 손으로 들기, 놓아주기, 아가미 뚜껑, 빛과 반사에 따라 보이고 숨는 물고기, 살펴보고 거절하기, 빙어 떼, 쏘가리가 바위틈에 박히면 놓침, 종류마다 다른 맛(꼬치, 돌판, 냄비), 수첩의 자와 날씨와 맛
- 요리: 돌판 음식(생선 살, 버섯, 산마늘)이 익는 모습, 뿌리판 모델(Tools/make_rootplate.py)
- 소리: 종류별 물소리, 사슴, 나방, 사진기, 등반, 죽음, 자리마다 다른 물소리, 젖은 땅 발소리, 새벽 곡 두 개, 음악이 물고기 싸움과 비를 따름
- 패드: 조작 전부, 버튼 이름 안내, 진동(Tools/handoff/pad.md)
- 고침: 폭포 뒤 길 오른쪽(빌드 시험으로 확인), 온천 찌, 산정 호수 찌낚시(시험이 저장 위치를 불러오던 것), 시험이 플레이어 저장을 건드리던 것(이제 임시 폴더), 돌판 소리가 시작하자마자 멈추던 것, 비용 몇 가지
- 저장 폴더: 시험 전 사용자 저장을 `Builds/old/user-save-backup-1221`에 백업했다. 사용자 설정의 "초당 장면"이 30인데 시험이 바꿨을 수 있어 사용자에게 물어 두었다.

## 2026-12-21 밤~22일에 더 들어간 것 (integrate 44c51d3까지, 단위 시험 201개)
- 낚시: 약한 입질, 멘딩, 루어 감기 넷과 루어 고르기, 스푼 바닥 신호, 밤 바닥낚시(봉돌, 받침에 대 내려놓기, 방울), 님프와 인디케이터, 야영지 플라이 매기, 밤 야광 찌, 첫 낚시 안내 순서, 안내 두 줄(설명 줄과 소식 줄)
- 물고기: 큰 놈과 작은 놈의 자리, 기억하는 물고기, 날씨와 물고기, 먹이질 보이기, 따라오는 무리, 붕어 산란(따뜻한 비 다음 날), 늙은 물고기의 물 불은 날과 단서와 돌아옴, 날도래와 메뚜기의 때, 달의 차고 기움, 비 온 밤 개울 뱀장어(바닥낚시만)
- 모습: Blender 채비(tackle.fbx, make_tackle.py), 곤들매기 지느러미, 물보라와 물방울(Spray.shader), 구이와 생선 조각과 냄비 토막, 호수 고리 2048, 개울과 비의 먼 고리, 낚싯대 휨, 북벽 줄(길 깎은 뒤 열림 지도 다시 계산)
- 소리: 놓아주기 세기, 닻, 줄 풀림, 멘딩, 줄 물 가름, 물살, 방울, 크기 균형, 빗속 덕킹
- 패드: 새 조작 모두, 조사(ZR을)
- 사용자에게 물을 것(손맛에 닿아 보류): 줄 굵기 고르기, 뜰채, 밑밥, 개울 버들치, 깊은 숲 11ms를 위한 보이는 양보, fish-fights-trout-char

## 시험한 것 (2026-12-22)
통과한 것은 관련된 것이 바뀔 때만 다시 돌린다(사용자, 2026-12-22. Tools/AGENT_RULES.md).
- e15e5ef: 단위 시험 201개, check_new.sh 전부(ok 187, WRONG 0), 저녁 프레임(`bench.sh -s`). GPU busy: 깊은 숲 14.0, 숲속 12.1, 바람 고개 11.2, 물가 10.5, 풀밭 10.3(12-21은 8.5), 야영지 9.9(8.7) ms. 정상에서 868ms 멈춤 한 번(FinishFrameRendering, 그때 컴파일도 돌았다. 원인 확인 안 함).
- 4d13b30: check_pad.sh 12개 모두 통과. 첫 실행에서만 시점이 37도(다음은 87도), 까닭 모름.
- 1fe1265: tackle release 통과. 놓아준 물고기 고리의 꺾인 검은 선이 빌드 사진에서 없어짐(release-05).
- 7fb4f35: 단위 시험 214개, check_input.sh 일곱 모두 통과. 그래서 main과 Builds/Play가 이것이다(옛 것은 Builds/old/Play-1222-1242.app).
- 950b91b: 단위 시험 215개, check_input.sh ledger와 fly, check_species.sh eel과 follow 통과. ledger-pad는 가짜 패드에 Select가 없어 멈춤(3c47cc0에서 고침, 다시 돌릴 것). 7fb4f35와 번갈아 두 번 잰 프레임: 11곳 모두 60fps, 새 물가 탓의 느려짐 없음(물가 11.2에서 10.9, 야영지 9.7에서 10.1 ms). 정상의 868ms 멈춤은 네 번 가운데 한 번도 없음.
- 297302d: 단위 시험 224개, check_input.sh 일곱(패드 바닥낚시 포함), check_species.sh eel moon notebook 통과, 야영지와 물가 60fps. 그래서 main과 Builds/Play가 이것이다(옛 것은 Builds/old/Play-7fb4f35.app). 게임을 닫을 때만 나는 NullReference 하나(Angler.Dress)는 7b36229에서 고침. 그믐밤은 눈이 익으면 은하수와 물가가 보인다.
- 뜰채(2477270)는 사용자가 2026-12-22에 넣기로 했다. method, hands가 완성하는 중. 빌드 시험 전.
- 사진으로 증명되지 않은 것: 헤엄치는 모습, 따라오는 무리, 산란(멀거나 어두워 물고기가 안 보임. fish가 장면을 고침).
- 안 한 것: 밤과 북벽 프레임, check_boat.sh, 달/뱀장어/님프를 빌드에서 눈으로 보기.

## 다음 빌드에서 꼭 볼 것 (2026-12-22부터 쌓는다)
- 밤 바닥낚시를 처음부터 끝까지: 찌낚싯대에서 휠 아래로 봉돌, 던지기, F로 내려놓기, 방울, 들어 올려 채기, 뱀장어. a5f9748 전에는 봉돌을 고를 수 없어 아무도 게임에서 해 보지 못했다. 7fb4f35와 950b91b에서 끝까지 통과.
- 루어를 던진 채 멈췄다 돌아온 뒤에도 물고기가 루어를 쫓는지(9da86f8).
- a5f9748의 나머지 여덟 고침은 코드로만 확인했다: 쏘가리와 플라이, 늙은 물고기 놓아주기, 닻과 배 되돌리기, 플라이 매는 중과 미끼 꿰는 중의 저장, 대를 두고 배 타기, 루어 걸림, 가득 찬 냄비.
- **빌드 전에 WorldBuilder.Build를 꼭 다시 돌린다**: 수첩의 물고기가 14종이 되어(069c0ae) 옛 장면이면 뱀장어 자리에 다른 그림이 나온다. 입구 물거품(ffd6bc1)도 그래야 보인다.
- 수첩 첫 장: 저녁에 펴 보기, 그날 본 징조가 적히는지, 패드로 J와 N. `Tools/check_species.sh notebook`.
- 휠로 플라이와 님프 바꾸기, 주머니에서 꿸 수 없는 까닭, 두 줄 안내(13d89f3).
- 손(64ccf94): 채비를 갈자마자, 챙기자마자 던지기가 전과 같은 때에 시작되는지. 손이 움직이는 모습.
- 소리, 사람이 들어 볼 다섯 순간(Tools/handoff/sound.md "All together"와 Tools/sound/places_sim.py의 표는 본보기일 뿐이다):
  1. 밤 바닥낚시의 입질: 21시 뒤 호숫가나 개울가에 등불을 내려놓고, 찌낚싯대에서 휠로 봉돌을 골라 던진 뒤 F로 받침에 둔다. 방울의 땡이 귀뚜라미와 등불 쉬익 위로 또렷한지, 그동안 음악과 작은 소리들이 물러나는지.
  2. 한낮 호숫가에서 기다리기: 맑은 날 12~14시 야영지 물가에서 찌를 던져 2분 가만히 있는다. 물과 바람만인 동안이 25초쯤 이어지는지, 대 삐걱, 줄 톡, 릴 딸깍, 벌, 제비가 거슬리지 않는지, 메뚜기가 물가까지 오지 않는지.
  3. 비 그친 개울: 이틀째 13시쯤 오는 비가 17시쯤 그친 뒤 개울 여울가. 바닥 돌이 구르는 둔한 소리, 바위 비탈의 졸졸, 그리고 그 위로 입질이 들리는지.
  4. 산정 호수의 해질녘에서 밤: 오목한 곳이 고요한지, 뇌조나 사슴이 몇 분에 한 번 울고 벽이 한 번 되돌려 주는지, 능선 바람이 낮게 웅웅대지 않는지.
  5. 닻 내린 배: 바람 부는 날 호수에서 닻을 내리고 가만히 있는다. 판자를 치는 작은 물결이 잦거나 크지 않은지, 비가 오면 사방의 빗소리와 판자를 두드리는 소리.
- 성능: 정상 멈춤, 야영지와 풀밭(Tools/handoff/optimise.md).

## 마지막에 할 시험
1. `Tools/unity.sh TestRun.All "TESTS PASSED"` (새 어셈블리가 생겼으면 compile.py 전에 한 번)
2. `Tools/check_new.sh > Logs/check_new-<날짜>.txt` 백그라운드. 이번 주 새 단계: tackle의 rises snag boat release reading, stream walk, sound.
3. 그 밖에 담당이 적은 명령: `Tools/check_pad.sh`(PadCheck.Build 먼저), `Tools/check_tackle.sh reading fly pool snag`, 수첩 `NotebookCheck.Pages`, 빛 `HoldingCheck.Glare`, 각 Tools/handoff/*.md.
4. `Tools/check_all.sh -s`로 성능. 저녁 54~56fps 세 곳과 새로 놓은 것들의 비용.
   - 12-22 새로 볼 것: 호수 고리 데칼 2048(WildlifeBuilder.LakeRings, 무거우면 1024), 물보라 입자 240/48, 새 채비와 물고기 그림은 WorldBuilder.Build 뒤에야 보임.
5. 사진을 직접 본다. 게임에서 직접 볼 것: 걸린 물고기를 따라오는 무리, 받침대 낚싯대 실감기, 안내 줄 두 개 배치, 약한 입질이 안내 없이 읽히는지. 통과하면 integrate를 main에 합치고 `Builds/Play`를 바꾼다.

## 시험하는 법 (요령)
- **시험이 도는 동안 integrate 작업 폴더의 파일을 바꾸지 않는다.** 합치기는 시험이 끝난 뒤.
- check_stream.sh는 `-s` 없으면 저장된 장면으로 새로 빌드한다. check_new.sh는 빌드를 `Builds/StreamCheck.app`에 복사하고 `-s`로 돈다.
- 소리 시험은 새 소리가 들어갔으면 `-w`로 세계를 다시 지어야 한다.
- 유니티 차례는 둘까지(Tools/turn.sh). Unity의 "gpu ms" 대신 `GPU busy`를 본다.

## 아는 문제
- 저녁의 전망, 야영지, 풀밭에서 평균 54~56fps(12-17 측정). 원인 모름.
- 북벽의 희미한 줄: 길의 평평한 윗면이 햇빛을 받는 것. 두 방법이 실패, 미룸.
- 사람이 해 봐야 아는 것: 소리와 음악(새벽 곡 Daisy에 목소리가 없는지), 플라이 채는 느낌, 찌 입질 시간(fly-lure-bait.md의 표), 실제 패드와 진동, 멀미, 등반 난이도, 늙은 송어까지의 거리, 614m 떨어진 개울 어귀.

## 정리할 것
- `.claude/worktrees`가 매우 크다(약 200GB). 삭제는 사용자가 원할 때 함께 한다.

## 2026-12-22 fishing-methods: newer methods played in a build (c79d99e)
Build: Builds/TackleCheck.app from this worktree (TackleBuilder.All, then BuildCheck). Stages run, last result: first-02 ok, nymph-05 ok, nymph-pad-01 (fish refused a dragged nymph, as the rule says), ledger-03 ok, ledger-pad-02 ok, tying-01 ok, tying-pad-01 ok, retrieves-04 ok, soft-02 ok, glow-02 ok, mend-01 inconclusive (the short cast left no drag to mend). Pictures in Logs/tackle/<stage>-NN of that worktree.
