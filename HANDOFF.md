# 인계 (2026-12-21 저녁)

2026-12-21에 사용자가 "사용량 50퍼까지 줄게 다시 진행해"라고 해서 다시 시작했다. 다음 세션은 이 글, PLAN.md, Tools/AGENT_RULES.md 순서로 읽는다.

## 사용자가 정한 것
- **낚시가 게임의 중심이다.** 낚시와 상관없는 새 기능은 늘리지 않는다. 찌낚시의 손맛은 바꾸지 않는다. 처음부터 찌로 낚던 물고기(무지개송어, 곤들매기 등)의 싸움도 손맛에 든다.
- 개발이 주. **시험은 이번 주 사용량을 거의 다 쓴 뒤 한 번** 한다(2026-12-21). 담당은 컴파일, 단위 시험, 편집기 사진까지만.
- 이번 주(12-28 13:00 초기화까지) 사용량은 100%까지(사용자, 2026-12-22). `Tools/usage.sh`가 95%에 마무리, 99%에 멈춤을 알린다.
- 패드(Xbox, 플레이스테이션, 스위치)로도 할 수 있어야 하고, 진동이 있다. 새 조작은 키보드와 패드 둘 다, 안내 글도 둘 다.
- `rm`을 쓰지 않는다. 창은 뒤에서 연다. 보이는 글은 모두 한국어. 가운뎃점(U+00B7) 금지.

## 저장소와 브랜치
- 원격: EpsteinKim 개인 비공개 저장소 `WildCamping`.
- `main`: 2026-12-22에 시험한 버전(`Builds/Play/WildCamping.app`, 게임 코드는 1fe1265). `integrate`: 그 뒤 전부. 합치기는 작업 폴더 `.claude/worktrees/agent-acd6f78e00af3e3b8`에서 한다.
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
- 안 한 것: 밤과 북벽 프레임, check_boat.sh, 달/뱀장어/님프를 빌드에서 눈으로 보기.

## 다음 빌드에서 꼭 볼 것 (2026-12-22부터 쌓는다)
- 밤 바닥낚시를 처음부터 끝까지: 찌낚싯대에서 휠 아래로 봉돌, 던지기, F로 내려놓기, 방울, 들어 올려 채기, 뱀장어. a5f9748 전에는 봉돌을 고를 수 없어 아무도 게임에서 해 보지 못했다. 지금 Builds/Play에도 그 고침이 없다.
- 루어를 던진 채 멈췄다 돌아온 뒤에도 물고기가 루어를 쫓는지(9da86f8).
- a5f9748의 나머지 여덟 고침은 코드로만 확인했다: 쏘가리와 플라이, 늙은 물고기 놓아주기, 닻과 배 되돌리기, 플라이 매는 중과 미끼 꿰는 중의 저장, 대를 두고 배 타기, 루어 걸림, 가득 찬 냄비.
- **빌드 전에 WorldBuilder.Build를 꼭 다시 돌린다**: 수첩의 물고기가 14종이 되어(069c0ae) 옛 장면이면 뱀장어 자리에 다른 그림이 나온다. 입구 물거품(ffd6bc1)도 그래야 보인다.
- 수첩 첫 장: 저녁에 펴 보기, 그날 본 징조가 적히는지, 패드로 J와 N. `Tools/check_species.sh notebook`.
- 휠로 플라이와 님프 바꾸기, 주머니에서 꿸 수 없는 까닭, 두 줄 안내(13d89f3).
- 손(64ccf94): 채비를 갈자마자, 챙기자마자 던지기가 전과 같은 때에 시작되는지. 손이 움직이는 모습.
- 소리: 밤 방울이 들리는지, 기다리는 동안의 작은 소리, 세워 둔 배, 산정 호수의 까마귀와 사슴, 비 온 뒤 개울의 돌.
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
