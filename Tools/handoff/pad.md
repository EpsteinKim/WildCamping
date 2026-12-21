# 패드 (게임패드 조작과 진동)

브랜치 `pad-1221` (origin/integrate에서). WorldBuilder.cs는 고치지 않았다: 진동은 `Rumble`이 장면을 읽을 때마다 플레이어(Walker)에 `Feel`을 스스로 붙인다(RuntimeInitializeOnLoadMethod). 합칠 때 따로 할 일 없음.

## 구조
- `Assets/Scripts/Pad/Map/` (어셈블리 WildCamping.Pad, 장치 없이 시험됨)
  - `PadMap`: 키와 마우스 단추마다 어느 패드 단추인지(`For(Key)`), 패드 종류마다의 이름(`Name`), 안내 글 바꾸기(`Words`), 오른쪽 스틱 시선(`Look`: 데드존 0.15, 제곱 곡선, 끝까지 0.3초 밀면 0.5초에 걸쳐 1.8배), 왼쪽 스틱 걷기(`Walk`), 달리기 걸쇠(`Sprint`).
  - `Buzz`: 진동 모양. 한 번의 느낌(`Of(Kick)`), 사그라듦(`Fade`), 물고기 싸움(`Fight`), 끊어지기 전 떨림(`Warning`).
- `Assets/Scripts/Pad/Controls.cs`: 게임 코드가 묻는 곳. `Controls.Pressed(Key.E)`, `Held(Key.F)`, `LeftHeld/RightHeld/LeftPressed/RightPressed`, `Wheel`, `Axis(Key.W, Key.S)`, `Running`, `Look`, `Words(text)`, `PadLast`, `Family`. 키보드와 마우스는 예전 그대로 답하고, 패드가 같이 답한다.
- `Assets/Scripts/Pad/Rumble.cs`: 모터 둘. `Rumble.Kick(Kick.X, 세기)`, 프레임마다 `Rumble.Hold(new Vector2(low, high))`. 가장 센 것 하나 x 설정값. 멈춤(timeScale 0), 창이 초점을 잃을 때, 끝낼 때 모두 멈춘다(ResetHaptics).
- `Assets/Scripts/Pad/Feel.cs`: 낚시, 배, 장작, 바위, 추락의 사건을 받아 Rumble에 보낸다. 소리 쪽(FishingSounds, ChoreSounds, BoatSounds)과 같은 사건을 듣는다.
- 고친 곳: Walker, Climber, Camper, Angler(입력 두 줄, `Who`를 public으로), PhotoCamera, Prints, Journal, Rower, Rods, SummitStone, Sleeper, Bather, Frame(멈춤 단추, 설정 두 줄, 조작 안내가 패드 이름으로), Page(메뉴를 패드로), Settings(`Look()`, padSensitivity, rumble), Hint(그릴 때 `Controls.Words`).
- 찌낚시 손맛: 트리거는 마우스 단추처럼 켜고 끄기(누름점 0.5)로만 읽는다. 힘과 때는 그대로다.

## 조작표 (Xbox / PlayStation)
| 하는 일 | 키보드 | Xbox | PlayStation |
|---|---|---|---|
| 걷기 | W A S D | 왼쪽 스틱 (아날로그) | 왼쪽 스틱 |
| 둘러보기 | 마우스 | 오른쪽 스틱 | 오른쪽 스틱 |
| 달리기 | Shift | LS 누르기 (스틱을 놓을 때까지). 어깨 단추로는 달리지 않는다 | L3 |
| 뛰기 / 바위에서 손 놓기 | Space | B | ○ |
| 앉기, 불, 요리, 바위 잡기, 배 타기, 다음 장 | E | A | × |
| 던지기, 채기, 챙기기, 젓기 (왼쪽 버튼) | 왼쪽 버튼 | RT | R2 |
| 감기, 놓아주기, 초점 (오른쪽 버튼) | 오른쪽 버튼 | LT | L2 |
| 휠 (고르기, 당겨 보기, 높이기) | 휠 | RB 위 / LB 아래 | R1 / L1 |
| 바위에서 발 옮기기 | Shift와 버튼 | LB 누른 채 트리거 | L1 누른 채 |
| 피톤 박기, 빼기 | F | X | □ |
| 주머니 | Tab | Y | △ |
| 사진기 | C | 십자 위 | 십자 위 |
| 보온병 | T | 십자 아래 | 십자 아래 |
| 낚싯대 바꾸기 | Q | 십자 왼쪽 | 십자 왼쪽 |
| 찍은 사진 | P | 십자 오른쪽 | 십자 오른쪽 |
| 수첩과 지도 | N | 보기 단추 | CREATE (DualShock 4는 SHARE 자리) |
| 일지 | J | RS 누르기 | R3 |
| 멈춤 | Esc | 메뉴 단추 | OPTIONS |
| 메뉴: 고르기 / 바꾸기 / 정하기 / 뒤로 | 화살표, Enter, Esc | 십자나 왼쪽 스틱 / A / B 또는 메뉴 단추 | 십자나 왼쪽 스틱 / × / ○ |

종류는 `Gamepad.current is DualShockGamepad`(DualSense 포함)면 PlayStation, 형식 이름이 SwitchPro로 시작하면 Nintendo, 나머지(Xbox, 일반 패드)는 Xbox 이름. 단추는 자리로 정해진다: Nintendo에서 아래 단추(B)가 상호작용, 오른쪽(A)이 뛰기와 뒤로, 왼쪽 Y, 위 X, L R ZL ZR, + 단추와 - 단추. 안내 글은 마지막으로 만진 장치를 따른다(패드 스틱이나 단추 → 패드 이름, 키보드나 마우스 → 원래 글).
설정에 "패드 감도"(0.2~2.2)와 "패드 진동"(0이면 끔)이 생겼다. 위아래 반전은 둘 다에 걸린다.

## 진동표 (low = 무거운 모터, high = 가는 모터, 0~1)
| 때 | low | high | 길이 | 비고 |
|---|---|---|---|---|
| 찌를 건드림 (Nibble) | 0 | 0.2 | 0.06초 | 가볍게 톡 |
| 찌가 잠김 (Take) | 0.35 | 0.3 | 0.2초 | 더 깊게 |
| 루어를 툭 (Bump) / 덥석 (Take) | 0.1 / 0.6 | 0.3 / 0.5 | 0.07 / 0.15초 | |
| 챔질에 걸림 (Hooked) | 0.8 | 0.5 | 0.25초 | 무게만큼 0.6~1 |
| 싸움 (계속) | 장력 x (0.15 + 0.7 x 무게/4kg), 0.4 x pace Hz로 천천히 출렁 | wriggle x 크기 x 장력, 16Hz(작은 것)~5Hz(2kg 이상)로 두드림 | 걸려 있는 동안 | hugs(바닥을 파는 종)는 1.5배 세고 0.8Hz 묶음으로 끊어 흔든다 |
| 쏘가리 | 중간 | 세고 짧게 끊어 흔듦 | | hugs, wriggle 0.8 |
| 잉어 | 가장 무겁고 느린 당김 | 약함 | | 4kg 무렵 |
| 빙어 | 거의 없음 | 가늘고 빠른 떨림(16Hz, 0.35 아래) | | 몇 그램 |
| 약한 입질 (SoftTakes) | 0.12 | 0.45 | 0.1초 | 툭(0.3)보다 조금, 덥석(0.5)보다 훨씬 약하게 |
| 줄이 물을 가름 (싸움 중) | 0 | 0.12까지 | 계속 | 줄 속도 0.6~3.6 m/s, 싸움의 떨림 밑에 |
| 지깅에서 떨어질 때 문 입질 | 0 | 0.9 | 0.04초, 딱 멈춤 | 루어 덥석 대신 |
| 닻돌이 바닥에 닿음 | 0.45 | 0.1 | 0.12초 | 내리고 깊이/1.5초 뒤(0.4~6초), 소리와 같은 때 |
| 닻줄이 팽팽해짐 | 0.55 | 0.05 | 0.3초 | 처짐 0.1m 아래면 팽팽, 0.5m 넘게 처져야 다시 느슨 (Buzz.Taut) |
| 뛰어오름, 다시 떨어짐 | 0.2 | 0.55 | 0.2초 | |
| 걸림 (Stuck이 켜짐) | 1 | 0.25 | 0.14초, 딱 멈춤 | 걸린 동안 장력 x 0.5 |
| 걸림이 빠짐 | 0 | 0.7 | 0.07초 | 톡 튐 |
| 끊어지기 직전 (장력/끊는 힘 0.8 위) | 0.5까지 | 12Hz 떨림 | 계속 | |
| 줄 끊어짐 | 0.9 | 1 | 0.09초, 딱 멈춤 | |
| 물고기를 올림 (Landed) | 0.3 | 0.15 | 0.4초 | |
| 노가 물을 잡음 | 0.35 x 세기 | 0.05 | 0.35초 | 탄 배만 |
| 장작이 쪼개짐 / 박힘 / 헛침 | 0.8 / 0.5 / 0.15 | 0.6 / 0.3 / 0.1 | 0.16 / 0.12 / 0.1초 | |
| 바위를 잡음 / 발 디딤 | 0.12 | 0.35 | 0.07초 | |
| 피톤 망치 / 피톤 뽑혀 나감 | 0.2 / 0.9 | 0.6 / 1 | | |
| 손발이 미끄러짐 | 0.4 | 0.7 | 0.25초 | |
| 몸이 바위에 부딪힘 | 0.6 | 0.3 | 0.15초 | 세기에 비례 |
| 떨어져 땅에 닿음 / 줄에 걸려 멈춤 | 1 x 높이/7m | 0.6 | 0.35초 | |
| 죽음 | 1 | 1 | 0.5초 | |

**macOS에서의 진동**: Unity Input System이 macOS에서 모터를 돌릴 수 있는지는 패드와 연결 방식에 달렸다. DualShock 4와 DualSense는 USB나 블루투스 HID로 대체로 되고, Xbox 패드는 macOS 드라이버가 진동 출력을 Unity에 열어 주지 않으면 조용하다(오류는 없다). 실제 패드로 확인해야 한다.

## 시험
- 단위 시험 (PadTests, 다섯 개: 키 대응, 안내 글, 스틱 곡선, 종마다 다른 싸움, 한 번의 느낌과 떨림): `Tools/unity.sh TestRun.All "TESTS PASSED"`
- 안내 글 사진: `Tools/unity.sh PadCheck.Hints "PAD HINTS DRAWN"` → `Logs/pad/hints-xbox.png`, `hints-playstation.png`, `hints-nintendo.png`
- 빌드한 게임에서 가짜 패드로 (InputSystem.AddDevice<Gamepad>, 키보드와 마우스는 건드리지 않음, 2분 남짓):
  `Tools/unity.sh PadCheck.Build "PAD PLAYER BUILT"` 그다음 `Tools/check_pad.sh` (또는 `APP=<합친 게임> Tools/check_pad.sh`, -padcheck 인자를 읽는 PadPlay가 들어 있는 빌드여야 한다).
  보는 것: report.txt의 줄이 모두 ok (시작, 걷기 2m 넘게, 시선 60도 넘게, 달리기 4m/s 넘게, 진동이 모터까지(창이 뒤에 있으면 skip이 맞다), 멈춤에 진동 0, 설정 슬라이더, B로 빠져나오기, RT로 던지고 LT로 감기). 사진 title, pause, settings, keys(조작 안내가 Xbox 이름으로), cast.
  이 빌드 시험은 돌리지 않았다.

## 사람이 실제 패드로 해 볼 것
1. Xbox 패드와 DualSense를 각각 연결하고 안내 글이 그 패드 이름(RT / R2, A / ×)으로 나오는지, 키보드를 만지면 바로 원래 글로 돌아오는지.
2. 진동이 오는지(특히 Xbox 패드는 macOS에서 안 올 수 있음). 찌 건드림과 잠김의 차이, 쏘가리, 잉어, 빙어의 차이, 걸림의 멈춤과 빠질 때의 톡, 끊어지기 직전 떨림이 너무 세거나 약하지 않은지. 세기는 Buzz.Of와 Buzz.Fight의 숫자다.
3. 오른쪽 스틱 감도와 가속이 편한지(PadMap.Across 160, Upward 110도/초, Boost 1.8). 멀미가 나면 Boost를 낮춘다.
4. 멈춤, 다른 창으로 가기, 게임 끄기에서 진동이 바로 멈추는지.
5. 제목, 멈춤, 설정, 조작 안내 페이지를 패드만으로 오갈 수 있는지.
6. 바위 오르기(트리거 두 개로 두 손, LB 누른 채로 발), 배 젓기(왼쪽 스틱 아날로그), 장작 패기, 사진기(십자 위, RT 찍기, LT 초점, LB RB 당겨 보기).

## 약한 곳
- 패드를 꽂은 채 키보드로만 하면 안내 글은 키보드 글이지만 진동은 온다(진동 설정 0으로 끈다).
- Switch Pro는 macOS에서 Unity가 알아보는지, 진동이 오는지 확인하지 않았다. 알아보지 못하면 일반 패드로 Xbox 이름이 나온다.
- 새 어셈블리 WildCamping.Pad가 생겼다. 합친 뒤 `python3 Tools/compile.py`는 그 폴더에서 Unity가 한 번 컴파일하기 전까지 "no rsp WildCamping.Pad"를 내고 Assembly-CSharp에서 오류가 난다. Unity를 한 번 돌리면(예: `Tools/unity.sh TestRun.All "TESTS PASSED"`) 풀린다.
- 사진기에서 LB RB를 누르고 있으면 계속 당겨지고, 한 번 누르면 휠 한 칸이다.

## 2026-12-21 저녁에 더한 것 (integrate 6495290 위)
- 지깅(RT로 들기, LT로 감기), 뱃머리 닻(A/×), 손에 든 물고기 사진(십자 위), 줄 감은 뒤 파리 바꾸기(LB RB), 물가에 등불 두기(A), 꿰미(입력 없음), 걸린 줄을 돌아가서 빼기(입력 없음), 거품 줄과 늙은 송어 안내: 모두 이미 Controls를 거친다. 새 안내 글의 키 이름은 기존 규칙으로 바뀐다(시험에 넣음).
- 조작 안내 페이지에 "닻 내리기, 올리기 / 손에 든 물고기 찍기  E / C" 줄.
- integrate에 Controls 밖의 Keyboard.current, Mouse.current는 Page(제 패드 처리), Sleeper와 Bather(아무 키나)뿐이다.

## 2026-12-22 (integrate 5f0a4df 위) 패드 점검
- 플라이 줄 고치기: LB나 RB 한 번(0.6초에 한 번). 안내 "휠을 굴려"는 "LB, RB 단추로"로 바뀐다. 줄 고칠 때 진동은 없다(손에 오는 무게가 아니다).
- 루어 감기 넷: 꾸준히 = LT 누르고 있기, 끊어서 = LT 눌렀다 떼기를 되풀이(트리거 누름점 0.5, 떼는 점 그 아래라 또렷하다), 톡톡 = 감으며 RT, 바닥 가까이 천천히 = 바닥에 가라앉힌 뒤 LT. 네 가지가 서로 다른 손가락 동작이다. 조작 안내 페이지에 한 줄.
- 약한 입질은 Kick.Soft, 스푼이 바닥에 닿는 톡은 Kick.Bump, 지깅 톡은 Kick.Tick, 닻돌 소리와 진동의 때를 맞춤, 줄이 물을 가를 때 가는 떨림(Buzz.Cut). 물살 자국(wake)은 보이는 것이라 진동 없음.
- Hint.Explain도 Controls.Words를 거친다.
- 조사: 키 이름에 붙은 을/를, 이/가, 은/는, 으로/로는 바뀐 이름을 소리 내어 읽은 끝에 맞춰 다시 고른다(PadMap.Ending, Particle). R 알, L 엘, 1 일은 ㄹ(로), M 엠, 3 삼, ← 왼쪽은 받침(으로, 을), 나머지 글자와 ×, ○, □, △는 모음. 조사 뒤에 한글이 붙어 있으면(이나, 로프) 건드리지 않는다.
