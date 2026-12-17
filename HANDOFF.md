# 인계 (2026-12-16 18시 무렵)

다음 세션은 이 글, PLAN.md, Tools/AGENT_RULES.md 순서로 읽고 바로 이어서 한다.

## 사용자가 정한 것
- **낚시가 게임의 중심이다.** 나머지(탐험, 등반, 배, 요리, 온천)는 낚시하러 가는 이유와 쉼이다. 낚시와 상관없는 새 기능은 늘리지 않는다. 사용자가 해 보고 "생각보다 낚시가 잘되어있네"라고 했고, 이 방향을 "그렇게 하고"로 승인했다. 지금 찌낚시의 손맛은 바꾸지 않는다.
- 묻지 말고 스스로 골라 계속 만든다. 사용량은 70%까지. 얼마나 썼는지는 사용자만 `/usage`로 볼 수 있다.
- 승인 창이 뜨는 명령을 쓰지 않는다. 특히 변수나 `*`가 든 `rm` 금지. 지우지 말고 새 폴더에 쓴다.
- 창은 뒤에서 연다. 보이는 글은 모두 한국어. 가운뎃점(U+00B7) 금지.
- 테스트 방식(제안했고 반대는 없었다): 기능마다 만든 담당이 짧게, 두세 개 모아 합친 뒤 전체 테스트 한 번. 사용자가 말한 문제는 모으지 않고 바로 고친다.
- 푸시하지 않았고 원격 저장소도 없다. 사용자가 올려 달라고 하면 EpsteinKim 비공개 저장소로.

## 지금 상태
- main은 깨끗하고, `Builds/Play/WildCamping.app`은 cc26e72(나룻배, 섬, 폭포 다듬기까지)이다. 그 뒤 커밋은 문서와 도구뿐이다.
- 실행: `! open /Users/epstein/Desktop/Games/WildCamping/Builds/Play/WildCamping.app`
- 맥은 자정 무렵까지 잠들지 않게 해 두었다(`caffeinate`, 16:02부터 8시간). 전원 연결과 덮개 열림이 필요하다. 끄기: `pkill caffeinate`.

## 만들던 것 (담당은 세션과 함께 멈출 수 있다)
각 브랜치의 커밋과 `Tools/handoff/*.md`를 먼저 본다. 멈췄으면 같은 작업 폴더에서 이어 가게 새 담당을 시작한다. 작업 폴더는 `.claude/worktrees/agent-<번호>`, 브랜치는 `worktree-agent-<번호>`.

| 일 | 번호 | 18시 상태 | 인계 글 |
|---|---|---|---|
| 노천 온천 | ae69d03aaa141800e | 자리, 웅덩이, 몸 담그기 커밋. 다듬고 시험 중 | spring.md |
| 손으로 그리는 지도, 돌판구이 | a8671a28f847801b5 | 둘 다 커밋(7962392). 사용자 말로 17:53에 중단함. 마지막 시험 결과는 못 봤으니 합칠 때 확인 | map-and-stone.md |
| 물고기 7종과 종 표(Species.cs) | afbf5d79e7f31ba6b | 막 시작 | species.md |
| 플라이, 루어, 미끼 | a37970846b364c4e6 | 막 시작. Species.cs 첫 커밋을 받아 쓴다 | fly-lure-bait.md |

**다음 순서:** 온천, 지도, 돌판구이를 한 번에 합쳐 전체 테스트하고 새 버전을 준다. 그다음 물고기와 낚시 방법 둘을 함께 합친다. 이후는 낚시터마다 이유 만들기(정상 너머 산정 호수, 날씨와 때에 따른 입질)와 PLAN.md의 "다듬을 것".

## 합치는 법
1. `git merge --no-commit --no-ff worktree-agent-<번호>`를 차례로. CREDITS.md와 enum, make_audio.py 목록은 자주 부딪힌다: 양쪽을 다 살린다. 담당이 알려 준 자리에 `XBuilder.Add(player, ground);`를 WorldBuilder.Build에 넣는다. 지금 순서의 끝: Refine, Stream, Wall, Boat, SaveScene.
2. `Tools/check_all.sh`를 백그라운드로 (새로 쓴 묶음이라 통째로는 아직 돌려 보지 않았다. 안의 명령은 각각 써 온 것이다). **사진을 직접 본다.** 오늘 잡은 문제(떨어진 릴, 늘어난 조약돌, 초록 바위)는 숫자가 아니라 사진에서 나왔다.
3. 통과하면 만들어진 파일을 되돌리고 커밋한다: `git checkout -q -- Assets/World Assets/Scenes Assets/HDRPDefaultResources ProjectSettings`, `git add -A`, 커밋. `index.lock` 오류는 다시 하면 된다. 개인 계정(EpsteinKim, 로컬 user.email)인지 본다. 메시지 끝에 Claude-Session 줄.
4. 사용자가 게임을 켜 두지 않았으면(`pgrep -f 'Builds/Play/WildCamping.app'`) `mkdir -p Builds/old && mv Builds/Play/WildCamping.app Builds/old/Play-$(date +%m%d-%H%M).app && cp -Rc Builds/WildCamping.app Builds/Play/WildCamping.app` (`rm`은 승인 창이 뜰 수 있어 쓰지 않는다).
5. PLAN.md 진행을 고치고, 사진(SendUserFile)과 함께 한국어로 짧게 알린다.

**함정:** 3번에서 되돌리고 나면 저장된 장면이 옛것이다. 다시 빌드하기 전에 반드시 `./shoot.sh -b`로 세계부터 만든다. 안 하면 566MB짜리 옛 게임이 나온다(정상은 약 1.3GB).

## 오늘 배운 것
- 시험 게임이 멈추면 모두의 빌드가 막힌다. bench.sh가 5분 넘은 시험 게임(worktrees 아래)만 끈다. 사용자가 켠 게임은 건드리지 않는다.
- 실행 중인 명령의 출력 파일을 그 명령 안에서 읽지 않는다. 470GB까지 불어나 디스크를 채웠다. unity.sh는 20GB 아래면 시작하지 않는다.
- HDRP는 창 크기나 화질이 바뀐 직후 물 높이로 쓰레기 값을 준다. 물 높이는 `WaterLevel.Read`로만 읽는다.
- 멀리 있는 작은 것은 매 프레임 위치를 다시 쓰면 오차가 쌓인다(릴이 떨어진 원인). 돌리기만 할 때는 `Rotate`.
- 담당의 "시험이 잘못됐다"는 판단은 기록으로 확인한다. 나룻배의 NaN은 진짜 오류였다.

## 확인하지 않은 것
- 소리와 음악의 어울림, 멀미, 등반 난이도, 배의 속도감은 사람이 말해 준 적이 없다. 사용자의 말: 찌가 안 보인다(고침), 낚시가 생각보다 잘되어 있다.
- 배 위의 정식 프레임, 비와 밤의 새 북벽.

## 정리할 것
- `.claude/worktrees`가 124GB다. 위 네 개 말고는 모두 main에 들어갔다(aa5a734d10d3ade4e의 마지막 커밋 02c3395는 손으로 옮겨서 git에는 안 합쳐진 것으로 나온다). 큰 것은 각 폴더의 Library와 Builds. 삭제는 안전장치가 사람에게 묻는다: 사용자가 원할 때 함께 한다. 디스크는 450GB쯤 남아 있다.
