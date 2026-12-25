# 구운 물고기와 먹기 인계 (2026-12-25)

브랜치 seen-things. 한 일은 커밋 말에, 방법은 ART.md("Roast fish: finding what lights a thing")에 있다. 여기에는 남은 것과 다시 하는 법만 적는다.

## 남은 것, 이 차례로
1. 새 물고기 그림(fish-art 237dd639, fc438d26, 89e3fe07)으로 굽기: 산천어, 잉어, 메기를 날것과 익음으로 정오에 한 장. 어두운 껍질에서도 금빛 테와 갈색이 맞는지 본다. 메기는 UV 배치가 바뀌었다. fish-art의 말로는 정오 꼬치의 다 익은 송어(brown 0.31/0.77)가 숯에 가깝게 어둡다. 판단은 아직 하지 않았다.
2. 꼬치에서 보는 면의 테(2d4d1ad8): 안쪽 가장자리를 얼룩으로 깨고 안으로 옅게 한 것을 그림으로 보지 않았다. GrillCheck.SeenNoon 한 번이면 된다.
3. 그릇 속 국물: team-lead가 까닭을 찾았다(Heat.hlsl은 짙은 빛깔의 국물을 맑게 둔다; Kettle.Serve가 이제 옅고 흐리게). 19시 16분 그림(Logs/camplife-story53)에서 국물은 흐려 바닥을 가리고 숟가락마다 낮아지지만, 금빛보다 옅은 회백색으로 조금 우유 같다. 손잡이는 Kettle.Serve의 Lerp 0.7(낮추면 더 금빛, 너무 낮추면 다시 맑아진다). 돌려 보지 않았다.
   베어 문 자리(team-lead의 `(p.z - _Low.z) * _Low.w > 0.12`)는 같은 날 낮에 보았다: 구멍 없이 살이 보이고, 꼬리는 양쪽 다 갈색, 분홍 없음.
4. 돌판 물고기 먹기: 꼬리를 쥔 손이 팔 끝이라 35 cm보다 멀다. 두 손이나 쪼갠 나무 위로는 하지 않았다.
5. 꼬치 먹기의 손: 뒤집을 때 손목 굴림(4.8~5.6초)과 뼈를 터는 동작(9.3~9.9초)은 hands에 부탁했다(Logs/camplife-story49). 빈 꼬치는 내려갈 뿐 어디 놓이지 않는다.
6. 해 질 녘 꼬치의 날것은 아직 크림빛(흰색의 0.54)이다. team-lead는 불빛이니 둔다고 했다.
7. 밤 꼬치의 타기 직전 0.124, 날것의 0.25. 익음의 반.

## 보지 않은 것
- 게임 안에서(검사가 아닌) 패드로 먹기를 끊는 것. 키보드와 패드는 같은 use다.
- 돌판의 기름 자국을 비 오는 날에, 돌판을 들었다 다시 놓은 뒤에.
- 프레임 시간. 김과 연기의 재질은 꼬치와 돌판에 하나씩 늘었다(Fish wisps). 기름 자국은 돌판 한 줄에 격자 하나(13x7)다.

## 다시 하는 법
- 단계의 밝기: CampLifeCheck.StoneWhole{Noon,Night}{A,B}, GrillCheck.Story{Noon,Dusk,Night}{A,B}. 로그의 FLANK 줄은 물고기 꼭짓점 자리의 밝기이고, 가운데 판(지느러미, 테)은 세지 않는다.
- 보는 면 네 단계: GrillCheck.SeenNoon. 무엇이 비추는지 하나씩 빼기: GrillCheck.ProbeNight(Heat.hlsl Borne, _HeatProbe).
- 먹기: GrillCheck.EatNoon과 EatNight(꼬치), CampLifeCheck.StoneEatNoon과 StoneEatNight(돌판), CampLifeCheck.StewNoonB(그릇).
- 구운 껍질 그림: Tools/make_cooked_skin.py(스캔 Grilled trouts, mrak, CC BY 4.0). 송어 UV가 바뀌면 다시 굽는다.
