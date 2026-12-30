# 통발 (2026-12-30, seen-things)
1. 본 것: 사진 셋(러시아 모르다 CC0, 영국 뱀장어 바구니 PD, 웨일스 뱀장어 통발 CC BY 2.0; ~/Library/Caches/WildCampingWork/fish/photos/trap, 저장소 밖). 영상은 보지 않았다.
2. 모양: 길이 62 cm, 입 22 cm의 병 모양, 버들가지 58개(6 mm에서 꼬리로 가늘게, 배에서 1~2 cm 틈), 12 cm마다 가는 테, 입에 굵은 테, 안쪽 깔때기(목 6 cm), 꼬리는 묶은 다발. Tools/make_trap.py, Assets/Art/Camp/Resources/trap.fbx, 재질은 꼬챙이의 것을 그대로(새 재질, 새 그림 없음).
3. 만들기: Gear.Thing.Trap(열거의 끝), 잔가지 셋과 털 하나, 이틀이 지나거나 개울에서 한 마리 낚으면 배운다. Making은 잔가지 일로.
4. 들기와 담그기: 모닥불 곁에 생기고 F로 든다. 개울 굽이(Brook.Bend)나 마지막 웅덩이(Brook.Last)에서 6 m 안의 물을 보고 E로 담근다(낮 물고기의 모래, 폭포는 안 됨). 입은 하류로. 주머니에 생선 조각이 있으면 미끼로 하나 쓴다.
5. 걷기: 담그고 5시간 넘으면 E로 걷는다. 들 때의 수는 TrapDice.Caught(통발의 씨앗, 담근 시각, 걷는 시각, 미끼): 미끼가 있으면 대개 2~5, 없으면 적고, 가끔 없다. 다시 불러와도 같다.
6. 저장: Save.Part("trap"), 없던 저장은 모닥불 곁. 손에 든 채 저장하면 모닥불 곁으로.
7. 하지 않은 것: 가재(쓸 스캔 없음), 패드 단추(F와 E는 Controls의 키라 패드는 그 짝을 따른다), 목표 줄과 수첩 줄(notebook 몫, Diary.Saw("trap n")만 남김), 밑밥으로 쓰기.
8. 손과 몸짓 (arms, 2026-12-30). 본 영상: 줄로 통발을 걷는 dJt9G2MqayY 17~26초(~/Library/Caches/WildCampingWork/hands/film-haul/b.jpg, 저장소 밖): 줄은 기슭에 늘어져 있다가 손에서 물속까지 팽팽해지고, 통발은 물가에서야 물 밖으로 나온다.
   - 발은 제자리(walker.Seated), 눈만 옮긴다(Eyes, 세계 좌표). 담글 때는 한 걸음 들어가 두 손바닥에 받쳐 팔이 닿는 데까지 내리고, 나머지는 안의 돌 무게로 가라앉는다(Lay). 걷을 때는 물가에 쪼그려 줄을 번갈아 당기고(Haul: 손이 간 만큼만 통발이 온다), 0.55 m 물러나 마른 돌 위에서 기울인다.
   - 시선이 60도보다 가파르면 소매가 끝나는 데가 보인다: Gaze의 목표를 통발보다 멀리 둔다.
   - 피라미가 보이지 않던 까닭: 만든 것을 minnows[i]에 넣지 않았다. 길이는 메시에서 재어 9 cm로 맞춘다.
   - 말뚝(rodfork)의 기준점은 갈래다: 땅에 두면 통째로 묻힌다. 굽이의 서는 곳에 보이는 갈래 막대는 PlacesBuilder의 낚싯대 받침이지 말뚝이 아니다.
   - Water는 눈길을 바닥까지 따라간다(Bottom). 광선은 물낯에서 멎어 본 곳보다 앞을 쟀다. 발에서 3.2 m 안.
   - 가방에는 한도가 없다(Camper.GiveFish는 줄에 넣기만 한다).

9. Third run (2026-12-30) and what followed it.
   - Seen: under water the trap is dark, no longer white (`Sheen` takes the gloss of `wetWood` down over the first 12 cm; no new texture). Minnows are 9 cm and raw silver (`Camper.Paint` with a fresh `CookingSim`; without it the skin is drawn roasted). The right hand takes them up and they go with it.
   - Seen and wrong: the ball in the sleeve's end was inside the picture in 184 of 900 frames (TrapCheck counts it, also behind other things). Two causes: `Hands.Reach` lets the shoulder come 30 cm after the elbow, and a trap turned end for end in Lay kept its hands and crossed the arms. The cord's dry part lay under the pebbles. Minnows are hard to find on pebbles.
   - Changed after it, compiled, NOT seen: `HandHold.Tucked` (only the trap's holds) keeps the shoulder out of the view; Lay changes hands as the trap turns and drops a hold out of reach; strokes of 0.3 m; cord 8 cm over the dry ground; `Glow` round the minnows while they lie there (off with the guide setting).
   - The tan forked stick in the pictures is NOT the trap's stake but the rod rest of PlacesBuilder ("Forked stick"). Lake.unity here is older than `Rests`, so the check had an empty stake; it now adds `CampLifeBuilder.Forks`. The stake itself (`grey stake`) has not been seen yet.

10. Fourth run (2026-12-30).
   - Seen and good: minnows in their outline, cord on the stones to the stake, the hand that gathers; sleeve's end in 3 of 936 frames (a hand drawing back: now `Tucked` too). "Forked stick" is now the crooked mesh of rodfork.fbx (LOD1, some 800 triangles, `PlacesBuilder.Fork`), one material with the stake (`grey_twig`, `PlacesBuilder.Twig`, from the pole's picture; `Rests.grey` hands it to Trap). A world must be built for both. It was as pale as bone: tint halved, NOT seen since.
   - Seen and wrong: in Lay both hands let go and the trap went down by itself (the limit of 0.66 m to a hold was too short). Changed, compiled, NOT seen: nothing is let go; the eye 0.42 m behind the trap's middle instead of 0.6, set down 0.62 m under the eye instead of 0.78 (reckoned: the hands then reach without the shoulders coming into view at a view angle of 60 to 70 and a pitch of 43 to 50); the trap turns about its middle, not about its mouth.
   - TrapCheck measures how far a hand is off its hold, but not in the 0.3 s from one hold to the next.

11. Fifth and last run (2026-12-30): good enough to come in.
   - No half turn any more: from the camp's bank the trap was always carried the wrong way round, and at 90 degrees the wrists would have had to turn as far. `TakeUp` puts the tail to the side that lies upstream from where one stands; `Use` lays it across the view, at most 20 degrees askew. So laid from the other bank, or again straight after a lift, its mouth may look upstream (nothing in the dice asks for it).
   - `Tools/hands/trap_lay_reach.py` reckons frame by frame how far each hand falls short in Lay with the shoulders out of the view: 0 cm at view angles 60 and 65, up to 1.3 at 75 and 5.2 at 85 when askew. Try numbers there first.
   - Seen: sleeve's end in 0 of 936 frames, nearest 1.6 cm outside. Setting in and hauling: no hand more than 2 cm off its hold (sampled every 8th frame).
   - Still off: the right hand in three short moments of the lift: 7.6 cm as the tail tips away from it (5.5 s), 2.7 as it takes the minnows to the hip (9.1 s), up to 14.9 as it comes back under the trap (9.8 s).
   - Still odd: the open hands after letting go are stiff and alike; the gathering hand is a closed fist from which the minnows stick out; the stake is hard to see at dusk, one finds the pale cord first.

12. The three left over (sixth run, 2026-12-30). Sleeve's end 0 of 957 frames; a hand at most 2.4 cm off its hold (0.8 s, as it closes on the cord; it was 14.9).
   - Right hand: opens under the tail as the tipping begins and goes to the hip by its own `Closed`; back under the trap in an arc while the left still has the rim. The leap came from one frame without any hold at the end of `Gather`: never leave one between two holds, or `Hands` forgets where the hand was.
   - For every chore: `Hands` goes from an `Empty` hold to the next in a low arc with loose fingers, 0.3 to 0.55 s by how far it is; a hand let go of all goes limp finger by finger, left and right differently.
   - `HandHold.Gather(on)` with `Grips.Gathering` and `Gaping`: palm down over small slim things. Reckoned by Tools/hands/gather.py. Fit for fish, twigs and pebbles; only the trap uses it so far.
   - Changed after the run, NOT seen: a hand let go with its palm up sinks instead of rising at the wrist.

13. Hands cut off at the wrist under water, and white skin (seventh and eighth run, 2026-12-30).
   - The sleeve was there all the time. Wet cloth under water, with the water's own light over it, came out as bright as the bed (0.057 to 0.061 against 0.084; skin 0.33), so one saw hands without arms. Making the wet LESS dark brings it to the very colour of the bed (0.45 as dark: 0.082 to 0.089); it must be darker: `Arm.Sunk = 1.6`, coming on in half a second in play. "0 frames of the sleeve's end" counts only the end at the elbow: look at the picture.
   - The skin was the check's fault, not the game's: TrapCheck never called `Bounce.Refresh`, which the game does 4 times a second, and left the exposure to itself. With both, as in WalkCheck.Shot, the hands keep 0.27 to 0.29 of the light at 6:30 and are skin coloured. Any check with its own Shot needs the same.
   - NOT seen: the half second in which the sleeve darkens (outside play mode it is there at once).

14. Letting go with the palms up (2026-12-30, seen in the ninth run: thumbs up, palms facing, wrists whole).
   - The hand kept the palm-up turn it carried with, only the wrist bent by 26 degrees, and the thumb stayed bent back as it lay round the trap's edge. Now `HandHold.Rolled` turns both hands 45 degrees in the last 0.24 s before the trap is down, and `Hands` turns any hand let go palm up on to thumb up in 0.2 s, 5 cm out on the way. The whole turn is in the pose, so Arm shares it over the twist bones.
   - The right hand's thumb lay across the palm: `HandHold` mirrored its direction for the side and `HandShape.Finger` did so again. Only the trap uses that hold with the right hand.
   - To look: `Tools/unity.sh TrapCheck.Short "TRAP SEEN"`, 1.36, 1.48 and 1.58 s.
   - In that run the left hand was cut off at the wrist again at 1.58 s, this time by the bank: `Reach` kept the elbow over the ground only while something was held. It does now while a hand lets go too, and the wrist stays 8 cm over the ground. Seen in the tenth run: both arms whole at 1.58 s; at 1.48 s the left sleeve still ends a finger's breadth before the picture's edge.
   - Every hand that let go of anything leapt down by up to 45 cm in that one frame, since 2026-12-24: `Reach` lets a hand come up from below (`raised`), and a hand letting go was reckoned as one coming. Found on the hank, which was out of sight after 0.1 s. Mended (`rising: false`); a palm-up hand now starts at once and 5 cm down, or the trap would sink through its fingers. NOT seen.

- Run 11: the letting go of 41d37973c seen (let-go-run11.jpg at 0.03, 0.10, 0.25 s; trap-hands-run11.jpg): no leap down any more with hank, wood, kettle or trap.
