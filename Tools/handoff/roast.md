# 구운 물고기와 먹기 인계 (2026-12-25)

브랜치 seen-things. 한 일은 커밋 말에, 방법은 ART.md("Roast fish: finding what lights a thing")에 있다. 여기에는 남은 것과 다시 하는 법만 적는다.

## 남은 것, 이 차례로 (2026-12-29 심사 뒤, Logs/camplife-story57)
1. 익은 껍질의 고른 점무늬. 심사: 몸 전체에 같은 크기의 검은 점이 위장무늬 같다. 사진은 은회색과 황갈색 바탕에, 불에 닿은 배와 옆구리에만 큰 그을음이 몇 군데 있다. 점은 Heat.hlsl의 blister(어두운 기포)와 스캔의 잔결(Grain p*40)이다. 불 쪽(아래 면, rise)에만 크게 몰고, 위쪽과 배는 밝게 남긴다. 지느러미와 꼬리는 마르고 말리게, 익은 눈은 반짝이지 않게(eyeMatt가 꼬치에서도 듣는지 볼 것).
2. 밤 불빛에서 네 단계가 둘로 뭉친다: 날것과 뒤집을 때, 익음과 타기 직전. 낮은 갈린다. 밤 수(꼬치): 날것 0.43, 뒤집을 때 0.31, 익음 0.23, 타기 직전 0.115. 밝기는 벌어졌으나 빛깔이 모두 주황이다. 불빛(위 불빛 0.02, 모닥불 2600 K)에 묻히지 않는 것(채도, 은빛의 거울, 탄 곳의 무광 검정)으로 가른다.
3. 그릇: 이제 솥의 삶은 덩어리(흰 결 살, 아래에 껍질 띠, 4d9c4745)다. 심사는 조개껍데기와 자갈 같다고, 국물이 안 보인다고 했다. 덩어리를 작게 부수고 국물에 반쯤 잠기게, 껍질 띠는 회갈색으로(지금 검다: FishSkin 재질은 Pot.Tint의 _BaseColor 블록을 듣지 않는 듯).
4. 송어와 잉어 익음이 첫째 물고기보다 짙다: 한 판의 둘째 물고기, 불이 세져 한 면의 갈색이 1.15~1.17일 때 다 익음 말이 난다. 살이 익기 전에는 1.05에서 멈추게 했으나(1d489364, CookingTests.TheSkinWaitsForTheFleshButStillBurns), 익은 뒤 다른 면을 기다리는 동안 더 간다. 그림은 갈색을 따른다.
5. 해 질 녘과 밤에 불 밖에서 든 물고기와 먹는 물고기가 검사에서 하얗다(0.75~0.89, 손도 하얗다). 검사가 노출을 모르는 탓으로 보이나 고치지 못했다(c8bf571c는 듣지 않았다). 게임에서는 보지 않았다.
6. 돌판 먹기에서 손이 멂, 꼬치 먹기의 손목 굴림과 터는 동작(hands).

## 보지 않은 것
- 게임 안에서(검사가 아닌) 패드로 먹기를 끊는 것. 키보드와 패드는 같은 use다.
- 돌판의 기름 자국을 비 오는 날에, 돌판을 들었다 다시 놓은 뒤에.
- 프레임 시간. 김과 연기의 재질은 꼬치와 돌판에 하나씩 늘었다(Fish wisps). 기름 자국은 돌판 한 줄에 격자 하나(13x7)다.

## 다시 하는 법
- 단계의 밝기: CampLifeCheck.StoneWhole{Noon,Night}{A,B}, GrillCheck.Story{Noon,Dusk,Night}{A,B}. 로그의 FLANK 줄은 물고기 꼭짓점 자리의 밝기이고, 가운데 판(지느러미, 테)은 세지 않는다.
- 보는 면 네 단계: GrillCheck.SeenNoon. 무엇이 비추는지 하나씩 빼기: GrillCheck.ProbeNight(Heat.hlsl Borne, _HeatProbe).
- 먹기: GrillCheck.EatNoon과 EatNight(꼬치), CampLifeCheck.StoneEatNoon과 StoneEatNight(돌판), CampLifeCheck.StewNoonB(그릇).
- 구운 껍질 그림: Tools/make_cooked_skin.py(스캔 Grilled trouts, mrak, CC BY 4.0). 송어 UV가 바뀌면 다시 굽는다.
