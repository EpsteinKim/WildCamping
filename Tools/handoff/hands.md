# Hands while fishing

Branch `real-hands`. Code: Assets/Scripts/Body/Hands.cs (jobs of each hand, shoulder and elbow), HandHold.cs (holds of camp things), Grips.cs (solved holds, written by a tool), Climb/HandPose.cs (measures of the hand), Arm.cs (model). Angler.cs and Tackle/AnglerTackle.cs tell the hands what to do; `method` owns them.

## The new hand (2026-12-23)
- Model: hand of Blender Studio's Human Base Meshes (CC0) with the creases, veins and nails of the old scan (CC BY). `Tools/make_hands.sh shape weights sleeve bend cloth bakes skin grips code export` makes all of it. What lies between the stages is in ~/Library/Caches/WildCampingWork/hands (HANDS_WORK; not in the repo, not in /tmp: a crash emptied that). `look` draws it on the rods.
- `bakes` lays out the UVs anew in every run: after it always run `skin` and `export` too, or nails and shades sit in the wrong places. `skin` alone, `weights skin code export` and `grips code` are safe. Skin pictures land in the work folder's tex/ and are copied to Assets/Art/Hands by hand (skin_d, skin_n, skin_m, skin_w).
- One arm: skin 24,560 and sleeve 4,928 triangles, two materials. `coarse.py` takes the sleeve down; its folds are in the normal map. 20 bones on the skin (palm bones of ring and little finger, three forearm twist bones), 5 on the sleeve.
- A bent joint has a shape of its own (16 blend shapes on the skin with the two of the wrist; Arm.cs sets them). `weights` makes them: the knuckle's head stands out 3 mm, and the sides of the finger swell 2.4 and 1.4 mm, so that no light comes between the fingers of a fist. The sleeve has two for the elbow at 65 and 130 degrees (`bend`: cloth simulation).
- Arm.cs changes the skin with the hand: the baked shade inside a closed hand (`_AORemapMin`, taken back to a fifth as it opens) and the wrinkles (`_NormalScale`, half as strong in a fist). Water: a detail map (skin_w) that dries over a minute, drops first; the cuff darkens too (`Arm.Wet`).
- Skin pictures (skin.py): from the scan only what differs within 2 mm. Its broader marks look like bruises or wax, and the scan's normals are flattened by 40 to 60 %. Thumb edge, where back and palm of the scan meet, is made by us.
- Holds are solved, not set by hand: `GRIPS=spin,fly STEPS=12000 Tools/make_hands.sh grips` searches until the skin touches; `AGAIN=1` starts from the last solution, `ONLY=thumb` moves nothing else. `code` replaces only the holds it finds solved in Grips.cs. What is held is in Tools/hands/holds.py. `HandPose.Splay[0]` is the roll of the thumb, `HandPose.Cup` hollows the palm.
- `spin` is not solved from scratch: a blind search leaves the reel's stem behind the ring finger or the fingertips off the rod. Its fingers are the old ones, only the thumb is new.
- Spinning rods: reel stem between middle and ring finger, thumb on top, hand at z 0.155 of the rod; fly rod z 0.14; two-handed cast: left at z -0.12 (float), -0.08 (lure). Camp things: a fist between six solved radii.
- The crank: a pinch (holds.py `knob`): the thumb's pad on one side, the pads of forefinger and middle finger on the other, ring and little finger curled under them. The knob runs free on its pin (Angler.Turn, `Knob.Rotate`), so it stays still between the pads while the wrist makes the circle; `Turn(..., 150)` lets the hand go round with it. Pads pressed in 1.2 to 1.8 mm at rest and at four places of the circle, float and lure rod (`Reel`, KNOB lines).
- The elbow goes first (Hands.Reach): the forearm lies along the butt, 19 degrees over it, the shoulder gives up to 12 cm, the elbow swings after with weight. In a throw and in a turn faster than the rod follows (`Angler.Trailing`, 8 to 40 degrees), with nothing on the line, the forearm hangs at least 37 degrees down from the hand, or the sleeve lies across the view. `Throw` films it (`throw-*`, `turn-*`) and logs ELBOW: metres over the hand.
- The hands on a catch are solved too (holds.py `fish*` and `tail*`: the fish is a body of its true width and height, not a round bar). Six bellies (half width 7.5 to 62 mm) and three tails (half height 20 to 46 mm); the game goes between them by girth (Grips.Palm, Grips.Tail). Each fish prefab carries its own girth (Fish.belly, Fish.tail, in lengths), measured by BodyBuilder.Girths when the prefab is made: a new fish model needs its prefab made again and no new search. The belly's height is that of our species at that width; a much flatter or rounder fish will not fit as well.
- Holds on a catch are traced from an angler's own-eye photographs (method: ART.md). Tools/hands/trace.py fits hand and camera to marked points of a photograph (photographs, marks and fits: ~/Library/Caches/WildCampingWork/hands/trace; the fits also in Tools/hands/held.json); held.py settles them on each size and writes `Lying` (one hand), `Under`, `Tail`, `FlyKnob` and `Line` into Grips.cs: `Tools/make_hands.sh held`, two minutes, plain Python. Hands.Under blends them in while the fish is in the air; down in the water, where it may head any way, the older table `forks` holds it. Where the hand lies along the fish: Angler.Belly. A fish from the line rolls into the hold with the hand (Angler.Swung, FishGrip); let go, it turns back out of it on the way down (LetGo, `lainFrom`).
- A fish under 19 cm fades into another hold: on its side on the open palm, fingers side by side (`onPalm`, Angler.Armful). The hand under a belly sets Fish.Cupped, which folds the belly fins (bones `pelvic_l`, `pelvic_r`) 22 degrees up; masu, mandarin and lenok have no such bones.
- The tail hand closes 5 cm ahead of where the scales end (`Fish.scales`, `Ahead`, at most 8 % of the length), so that no finger comes out through the tail fin; `loin` is the girth 10 % further ahead, between them it is interpolated. All measured per fish by BodyBuilder.Girths, with each world build or alone (`Girths` in what.txt). held.py `tail` rolls the traced hand half way round towards a hanging elbow: in the photograph the forearm comes from above, and the wrist was bent by 40 degrees and more. Left in the solutions: 16 to 27.
- A new fish: look at its `belly` and `tail` in the prefab first (low below 0, high above); the masu's had been measured on its fins, because Unity numbers materials by the first face (BodyBuilder.Flesh).
- Fist 18 (oar, hatchet) is solved closer than the others (`along` below -1 in holds.py): the thumb under the index finger, the fingers in one row. Seen from the thumb's side, as the oars are, the thumb still looks long. 30 to 60 have not been solved so.
- A fist on a bar (net, butt) turns about it, up to 60 degrees, to where the elbow hangs (Hands.Turn).
- A left hand on a spinning rod that has done nothing for 1.2 s, counted from when it has reached the crank, goes down out of view (Job.Rest); called back on its way, it turns round at once. On the fly rod LineHand (AnglerTackle.cs) rests by the hip, below the view, and comes up only to strip, haul and cast. Stripping, it takes the line 3 cm beside, 3 cm under and 5 cm behind the rod hand's forefinger (`Forefinger()`), and on the way back the fingers give only 4 degrees, so that the line stays between thumb and forefinger.
- Skin has no transmission: HDRP does not shadow the sun that comes through thick things, and fingertips glowed red behind rock.

- The arms are exported in centimetres (export.py). In metres Unity flipped a third of the normals round a nail when it worked out those of the shapes, and dark spots stood on the ring finger's nail in every grip. In Blender nothing of it shows.
- `S_<finger>_0` moves nail and bed as one stiff piece (rig.py `stiff`), or the ring nail is dented when the hand closes.
- Skin colour: tanned (sRGB 172, 132, 112 on the back). Lighter it burnt out white in the boat, over dark water.
- Dusk: `Bounce.Paler` takes the violet out of the sky's light for what is held, `Day.Twilight` says when; in a wood a fifth of that sky is left, or the hand is chalk white before dark trunks. Look at `SeatFly` (row 2) and `Wood` side by side.
- The net's pole is bent at the yoke: hold it with `Netting.HoldPole`, not on the line from its end to the middle of the hoop. The net rises at a third of its pace until the hand is back from the reel.
- A thing that is tipped over (`HandHold.Turns`): the fist goes round it towards the elbow, or the sleeve lies across the view (flask).
- `SeatFly`, `SeatLure`, `SeatFish`, `Seat` in what.txt: large pictures of the eye's view and close by, 1280 x 720, two in a row. These are the ones to judge by. Not more than three or four sheets a run, or the memory guard stops it.

## From the water into the hands (Tackle/Landing.cs, 2026-12-24)
- One rule: a landed fish stays where the net, the shallows or the line has it until a hand has closed round it (`InHand`); from then on it goes only where that hand goes. `lift` waits at `Taken` (0.6), the net too. A press for the next thing waits for the hands (`toKeep`).
- 0.5 kg and more out of the net, and `Big` ones from the shore without a net: the right hand first, by the root of the tail (`TailFirst`), the left under the belly 0.4 s later, the net falls away. Without a net a big fish is drawn through the water to the feet, not swung up on the line. Smaller ones, and from high rocks and the boat: on the line, the left hand first.
- `Bowed` lowers both shoulders to the fish, not the eye; `Follow` nods the view down to it, at most 22 degrees times the setting for head movement.
- In the net the fish turns until its tail points right and away (`InBag`): lying the other way the forearm came down the line of sight and its sleeve hid hand and fish.
- On the line a fish shows the left flank, as in the hands. It showed the right one, had to flip over within half a second, and the arm with it.
- `Handover` in what.txt: trout 2.4 kg in the net, crucian 0.5, carp 5, every 0.1 s, with `HANDOVER` lines (when it is held, how far the hand is off).
- Editor pictures of the arms only through `BodyCheck.Render`: outside play mode a skinned mesh keeps the shape of its first picture, and the hand stands beside what it holds.

## Lighting the fire (Camp/Matches.cs, 2026-12-24)
- E at a cold fire with wood: down on a knee, a match struck on the box (1.1 s), under the wood (2 s), the fire takes (2.9 s), shaken out and thrown in. A second E once the match burns (1.17 s), or a step begun after the key, breaks it off; nothing burns then. An E before that is ignored: players pressed again because nothing burned yet, and that put an end to it. In rain the left hand is held round the flame (strip-match-rain, strip-match-broken).
- `match` and `matchbox` are parents whose z runs to the head; the models in them are turned by 180 degrees. After the stroke the picture is shifted by 18 mm to the burnt match. Made by Tools/make_matches.py, put on the player by CampLifeBuilder.Matchbox.
- The flame is drawn past the exposure (`_EmissiveExposureWeight` 0): with a brightness in cd/m2 it was a white ball by night. Its light is a real one.
- `Match` in what.txt: strips every 0.1 s and large pictures at 15 and 22 h (Logs/camplife/strip-match-*.jpg, match-*.jpg). `Fire`: a log taken and carried, now in both hands. `Chop`: the hatchet, lifted beside the ear; the view no longer lifts with it, that took the aim 15 cm beyond the log. `Lamp`: the lantern, now held out until one sees it hang from the hand, the flame at the lower edge.
- Under the wood the match is held anew (`HandHold.Regrip`: from the hook pinch to `Grips.Line` with the match on ahead of the fingers). Held across the fingers, the elbow had to go under the ground and the sleeve went 13 to 22 cm into the stones; now it is 8 to 12 cm over them from all four sides, wrist 5 degrees. In rain the left hand round the flame points down along the view: mostly its sleeve is seen.
- `Bounce.Lamp`: what comes back to hand and sleeve from the ground a carried lantern lights, 0.15 by eye (at 1 cream white, at 0 grey as stone). No light of its own.
- Night pictures in the editor need `CampLifeCheck.Hour` (eye adapted, `HandsCheck.Settle` for the hands' bounce); without it hands look greyer than in the game.
- `Oars` in what.txt: two strokes every 0.12 s. Both hands keep one time; in the first stroke the boat rocks 3 degrees from being laid down, so one hand is higher.

## Everything the hands do (review of 2026-12-24)
- `AtCamp`, `AtLake` and `Stone` in what.txt take one picture of each action from the player's eye (Assets/Editor/HandsReview.cs, names in names.txt beside them): the measure, taken again at the end of a round. `Worst`: the last three that were mended, step by step. Each in a run of its own: all in one took 12 to 13 GB and were stopped.
- Book, map, sheets, prints, island note: `HandHold.Leaf`, thumb on the page over the lower edge, fingers behind it. `Camper.Reading` holds them while `Walker.HandsFull`; whoever fills the hands sets it and clears it. The camera and the summit stone leave it empty.
- A hand that lets go is not switched off: Hands.Draw lets it sink to the hip in 0.35 s, whatever it held. Camper brings the rod out 0.3 s after the last hold.
- Things that are fetched rise with the hands from below (round of wood) or are taken where they lie (both halves, bending down), and are tossed the last bit to the pile.
- The pot hangs low before the thighs of one who looks down (`Kettle.Carried`). Before, the arm was stretched out at the height of the chin and the sleeve was half the picture.
- An elbow never goes below the ground while something is held (Hands.Reach): on the forest floor the sleeve was cut in two.
- Step by step in what.txt, each from the player's eye: `Swaps` (rod from the back, from the rest, laid on its rest), `Grill` (skewer, onto the slab, turned, eaten), `Gives` (fish and mushroom into the pot, berries eaten), `Heavy` (dry branch, boat pushed off, anchor down and up, stone on the summit; that one alone: `Peak`), `Burns` (sleeve in the wood in the sun). Two of these fit in one run.
- `CampLifeCheck.Play` steps HotStone too since 2026-12-24. Before, nothing on the slab was painted there: raw and cooked fillets were black in these pictures only, never in the game.
- `Look` in HandsReview renews Bounce after four frames. Before that the pictures had the sky's light of another hour, and sleeves in them were mint green.
- Sleeve and skin are darkened in the material (BodyBuilder: 0.8 and 0.94), not in the pictures: the forest floor returns 0.056 of the light, real needle litter 0.10 to 0.15, the eye opens for it, and cloth of 0.12 was cream in a sun fleck. If the floor's picture is made lighter, look at `Burns` again. Under crowns `Bounce` takes a third of what sunlit slopes return.
- Changing rods (AnglerTackle.PutAway, Hands.Exchange): the old rod stays in the hand until it stands on the rest or behind the shoulder; at the swap beam, tip and `lastEye` start anew, or the blank is a black loop for one frame. 1.7 s from the rest, 1.5 s from the back, laying down 1.4 s; tying a lure still 1.1 s.
- By the fire: on foot one kneels before it while roasting (Camper.Crouch) and in front of the slab (HotStone.Kneel); the eyes go to the fish in the first second only (`Walker.Toward`), then the mouse has them. Turning on the slab the fingers roll the piece and the wrist stays: turned with it, the sleeve swung over the fire.
- The roasting fish is drawn over the coals whatever the stick does (Camper.Broadside). Turned away from the fire (no fire in the middle of the view and the stick's aim over 0.6 m from it, so no heat either) it comes along in 0.6 s, low before the body (`brought`), and the view opens again; before, it stayed behind the player's back while the game said to eat it.
- Camp/Handing.cs: the free hand pinches a small thing, leans over with the body and lets it fall, or takes it to the mouth. Kettle and Pouch use it; the effect comes when the thing is there. Mushrooms, garlic, twigs and fish each take 1.2 s. Stopped halfway (pouch closed), body and hand go back from where they are; before, the view stayed bent over the pot.
- The anchor (Tackle/Anchoring.cs) lies on the boards and is the left hand's alone (`Job.Held` in Hands.cs, the only camp hold while the rod is out); the right one keeps the rod, also with a fish on. It goes down where it went in, 1.5 m from the bow. Oars wanted while it is down: `Haul(TakeOars)`. Stepping aboard a moored boat still takes it up at once, with no hand.
- Pitons are driven with the back of the camp's hatchet (Climber.Knock, a copy of Chopper.hatchet). Setting one takes 3.0 s instead of 2.5, and 0.35 s until the hand is free (ClimbSim.Placed to Stowed); the arm that holds on tires that much longer. The carabiner hangs over the side of the eye and lies on the rock; the first end of the rope is tied to it (`Climber.Knot`, a mesh made on the spot).
- WallBuilder.Summit took the first object named "cairn", and that was one beside a path: the stone for the summit lay there. It now takes the one nearest Sites.Summit; right only after a world build.
- Still without a hand: wheel of the pot crane, thermos taken from its place, sleeping bag, stepping into the boat, a log put back on the pile.
- Next in line: the hung float (sleeve before the hand).

## Motion from motion capture
- Tools/hands/mocap.py reads the CMU clips named in it. Taken from them: the path of the casting hand (CastArm.cs), where the elbow goes (HandShape.Pole; error 43 to 16.5 degrees), pace and bow of a reach (0.39 + 0.81 s per metre, start and stop like people).
- The cast is cut short on the way back: a real hand goes behind the ear, and the player would not see how far the rod is drawn.
- No clip fits: line stripping, unhooking, tying, baiting, winding, netting. Those are ours. Fingers have no data in CMU. The fly cast belongs to FlyLine. Climbing stays as it was.
- Fight pose (Angler.PoseRod): the rod 7 cm up, fly 11 cm, or reel and left hand lie under the picture.
- Camp: lantern and hatchet are reached for first, then lifted; the hatchet is let go after the split; the thermos goes down the way it came; the stick is held 13 cm from the fish while eating, in view.

## Pictures
Movement: `MoveFloat MoveFly` in what.txt, a picture every 0.05 s, eight in a row (cast, strike, winding, run, letting go); `CampLifeCheck.Strips` "LIFE DONE" the same for lantern, pouch, stick and tea (Logs/camplife/strip-*.jpg), also chop and pick.
`Scenes`: each size of fish held, unhooked, in the water, let go, on its way to the bag. `Chores`: lure, worm, fly, oars, pinch of bait, stick, hatchet; one cell each from the eye.
`Likeness`: the poses of the reference photographs at noon, overcast and dusk. `Rig`: open, fist, thumb to little finger, bar, wrist at 90 degrees, forearm turned, elbow bent. `Reel`: three rods at rest and at four angles of the crank, with `KNOB` lines (gaps in mm).
Stick over the fire: held knuckles up, the elbow 20 cm below the hand; with the back of the hand to the right the sleeve covered the corner. 
`ClimbBuilder.Check` works on a copy of the ground since 2026-12-23. Before, every run dug the saved Ground.asset again, the cliff moved to another place and the upper climb failed; a worktree where it ran often needs a fresh Ground.asset.
From the boat, a small fish kept, a cast at once after keeping: `Tools/unity.sh LandingCheck.BoatStrips "LANDING SEEN"` (Logs/landing/NN).
The Net sheet has `net-lift-<kg>`: from the bag to the hands every 0.08 s; `NETLIFT` lines give fish and hands in the eye's space and the longest way the fish goes in one frame.
`Rock` in what.txt: the net from 0, 0.3, 0.5 and 0.75 m over the water; `ROCK` lines say WRONG when the drawn hoop is off the place where it catches or the hand off the pole. Both banks of the brook: `Tools/unity.sh LandingCheck.BrookStrips "LANDING SEEN"`.
The camp's chores: `CampLifeCheck.Prepare`, then `CampLifeCheck.Handwork` "HANDWORK SEEN" (Logs/camplife).
`Tools/unity.sh HandsCheck.Some "HANDS DONE"` makes one sheet per action, in time order, in a new Logs/hands/NN. Logs/hands/what.txt names the sheets (Rod Fly Bait Tie Others Screen Change Small Eel Big Lay FightFloat FightLure FightFly Net Rock Held Rig Reel Likeness Walk MoveFloat MoveFly Catch Scenes Throw Chores); without it all. About two minutes for all. The saved scene must be as new as the code: `HandsCheck.Whole` builds the world first.
The Fight sheets show the wait, the cast, the strike, reeling in and a run for one rod; their `REEL` lines in the log compare the turns of the handle with the line that came in.
The log has `WRIST n left a right b`: degrees between forearm and hand in that picture. A wrist goes to about 70; more is a broken-looking hand.

## What the hands do
| action | hands |
|---|---|
| bait | hook in the left fingertips, point up; the right hand draws the bait over the point and round the bend in three pulls, the ends hang and writhe (Baiting; BaitLine is the line, Threaded bends the mesh). The rig's hook carries it bent the same way |
| fly at camp | held by the bend, eye to the right; the right hand winds the thread, fetches a feather, winds it into the hackle while the bobbin hangs, finishes with the thread (Tying; Dressed grows the fly's mesh). Still 2.6 s |
| another lure, fly, float or lead | the left hand takes the end of the line, goes down with it, comes up with the new one and lets it swing out (Angler.Fit) |
| cast, spinning rods | left on the butt until 0.8 s after the throw (0.45 s if the player winds), the rod stopped and sinking; then half shut from below to the crank, the back of the hand turned to the eye first. Both casts of CMU 79_35 keep both hands on the rod for more than a second after the stroke. Right index finger holds the line while loading and straightens on release |
| cast, fly | left hand hauls |
| strip | left draws; the line runs under the index finger of the rod hand, free while casting |
| reel | left on the knob, the wrist gives with the turn. While the button is held the handle turns as fast as line comes in, and in a fight at no less than 45 % of the full pace, also while the drag slips; let go, it stops (Angler.Turn) |
| fight on the fly rod | the slack is wound up, the left hand turns the fly reel's own handle (Angler.Knob; piece `flyspool`), now on the left side; when the fish runs and the button is not held the spool spins back and the hand opens beside it (LetRun) |
| landing net | the left hand leaves the reel, brings the net round from behind the shoulder and holds the cork while the hoop lies on the water (Job.Net; Angler.OnNet, NetHold). To wind it goes back to the reel and the end of the pole leans on the hip under the forearm, the hoop unmoved (netHip); 0.4 s after the last winding it takes the pole again |
| net from a rock or high bank | the hand and the left shoulder go down by Angler.Stoop, which follows `method`'s NetBend (0 to 0.55 m); the view stays, or the rod's tip would go down with it. The pole's grip does not follow the pitch of the view, as NetHoop does not: the drawn hoop is where the fish is caught |
| lift in the net | as long as the fish's own lift; the hand slides down the pole towards the hoop, held low before the belt; there it waits until the right hand has the tail, then the left goes under the belly and the net drops away to the left (Netting.Raise) |
| let go in a brook | the head is upstream. Lies that to the right, a fish in both hands changes hands on the way down: left on the tail, right takes out the hook and goes under the belly (Angler.Changed, Hands Job.Tail). It lies over the stones one sees, not in them, and is only let go where the water over them is deep enough (Angler.SeenBed: Brook.Bed is up to 0.3 m over the terrain, along the bank too). Kneeling, an elbow that would be in the stones turns up and out (HandShape.Above) |
| fish in both hands or the palm | its back lies 11 degrees away from the eyes (Armful), so that the flank shows; towards them, the flank turned down into the shade and looked black within a second |
| let go from the boat | straight over the side looked to (never askew, or an arm goes through the planks), the fish carried in an arc over the rail, both shoulders out past it (Angler.Bank, Knees) |
| rod to its rest | the right hand goes down with it, opens, both draw back |
| under 0.5 kg landed | comes up on the line, then lies across the fingers of the left hand, the head away to the right, the flank to the eyes; under 17 cm on the open palm (Angler.Palmed); the rod stays in the right hand |
| 0.5 kg and more landed | from 1.5 kg drawn to the feet and lifted by the tail, below that up on the line; then lies across both hands: left under the belly, right round the tail's root, the rod in the crook of the arm (Angler.InArms). `Big` (1.5 kg) still sets the times and how it swims off |
| eel landed, let go | the left fist closes round it behind the head (Job.Neck; Fish.Neck, NeckThick, Hang byNeck). In the water its head lies ahead and its body comes back beside the arm; the fist opens only to let it go. The body below the fist belongs to `fish` |
| unhook | under 0.5 kg: rod under the arm, the head turned ahead (30 degrees to the left), the right hand pinches the hook from the side and draws it out. 0.5 kg and more: the left does it, then goes under the belly. The hook leaves towards the hand that draws it (Angler.Out): straight ahead it showed an open palm, and from above the hand hid a small fish. Eel: the right hand comes from the lower right and draws the hook out to that side (Angler.Out) |
| keep | the right hand lets go of the tail at once and has the rod back in view after 0.3 s, while the left lowers the fish to the hip; out of sight after 0.4 s (0.8 s in all, only drawn: the rig is new at once as before) |
| let go | left under the belly, at the mouth only for the half second in which the hook comes out, and down out of the view as soon as the fish leaves; right on the rod or, from 0.5 kg, on the tail. Then the hand goes to the rod under the arm first and lifts it (Carried: hand 1 to 0.35, rod 0.5 to 0) |

Nothing here delays or moves the simulation: the timers `fitting`, `keeping`, `risen` and `Unhooking` only draw. `risen` lifts the rod into view for 0.4 s, and only with no line in the water, because the tip carries the line.

The crank is pinched by the knob, not held in a fist. Tying has a thread from the hook to the bobbin. The elbow (`Hands.Reach`) swings to where the forearm runs on from the hand.

The drawn blank stays straight inside the cork and bends from there (Angler.BuildRod); butt and tip are where they were.

## Look for in the built game
- Settings during baiting: field of view and head movement changed in the menu, then back to the game.
- A long run on the fly reel, and reeling against a fish that takes line: the handle slows under strain and stops when the button is let go.
- Every picture was made in the editor at fixed moments. Not seen in motion: the blends between jobs (0.2 s and more, by distance), the crank at full speed, the strip.
- Change a lure and cast at once: the hand must let go and the cast start as fast as before.
- Keep a fish and cast at once: the right hand must be on the rod (it is in the strip kept-then-cast).
- Letting go from the boat: the lean over the rail in motion, and the fish swimming off from the hull.
- Baiting and tying bend the head closer: the view narrows by 36 % in 0.7 s, times the setting for head movement (0: not at all), and widens again (Closer, Camper.Bend, Chore.Fine), and the mouse turns as much slower. Leave a tying half way, open the photo camera or the settings during it: the view must come back to the player's own width.
- Camp work uses the same elbow rule: chop, stew and tea looked right in pictures.
- While tying, change shade and size while the thread is going round.

## Weak

- Fins go through fingers: belly fins of masu, mandarin and lenok (fish-art makes bones).
- The right wrist on a trout held in both hands still rises in an arch; on a carp none of the four fingers under the tail is seen.
- **The hand has not passed the judge** (nine rounds, the last on stills and strips; marks and what was named: ART.md). Agreed with `main`: no further search for poses.
- The net from 0.75 m with the eyes level: for about 0.2 s of the lift fish and hands are below the picture.
- The net: the pole is let go and leans on nothing drawn (there is no body); where it goes when it drops away is below the picture. Wrist up to 82 for a moment as the hand takes the pole to lift.
- Net to hands: the sleeve goes through the rim of the hoop, and the tail through the side of the bag on the way out.
- Wrists: held to 37 degrees since 268f7707 (`Bends`), 25 under load; before that 55 to 62 for a moment.
- No LODs on the arms: they are always near the eye.
- Hands by the fire at night have not been looked at closely. The walk with the rod (arm gives with the steps, Footsteps.Stride, Angler.PoseRod) is seen in pictures only (`Walk`, which also shows the wet hand).
- Climbing: the index finger on a hold points straight up while the others curl (Logs/climb/upper-3-roped.jpg).
- Wrists at bait, tying and a lure change have not been measured with the new hand.
- Two-handed cast: the sleeves touch a little.
- No unit test measures the grips; the WRIST lines are the check.

## For the build
- Stages: Camp/HandsPlay.cs, `Tools/check_species.sh hands-bank hands-boat hands-dusk hands-net hands-rock hands-brook`. Their places, the private names they call and the jumps are checked in the editor: `Tools/unity.sh LandingCheck.HandsPlaces "LANDING SEEN"`, lines `PLACES`.
- First run in the build (e9ce7bd, Logs/species/run-20 of the main session's worktree): hands on the fish within 0.1 cm, both brook banks right. Three things mended after it; none has run in a build yet:
  - `NetRock` found no rock: it sent rays out from where the player stood, and only from the editor's stand (the water's edge) did one meet a top. Now it feels every rock with a mesh collider within 300 m; the scene's start and four other stands all find one.
  - "No jump" measured speed, and a fish swung in from 4 m goes 10 m/s, smoothly. It now measures how far a step is from going on as before (`Jump`, under 1) and names the moment, the step and whether it is on the picture. One real jump was behind it: with the pole on the hip after winding, the net was at once in the hand as the fish landed, and bag and fish went 17 cm aside in one frame. Netting.cs `Raise` now starts from the hip.
  - Hands and sleeves burnt white over dark water in the boat: while `Angler.Kneeling`, Day.cs keeps the eye from opening up further (adaptation from light to dark almost stopped); afterwards it goes on at its own pace of 1. Look at hands-boat/boat-day-over-the-rail.jpg; the stage is WRONG over 0.15 % of the picture burnt white (0.55 before). Editor pictures use a fixed exposure and cannot show this.
- Second run (b627b431, run-21): all right but one jump, 1.2 kg out of the net (1.44). The bow over the rim (65281f8) ended dead at 60 % of the way. It now lasts the whole way, and the hands take every fish from the bag at 0.6 of the lift (0.7 before for a light one). A fish kept before it is in the hands comes on the way instead of leaping there, and the net is laid aside from where it is. Editor, 60 and 30 frames, 1 to 5 kg: at most 0.60, kept at 0.2 s at most 0.81.
- After 23a382b2, editor only: an eel comes on the way too when kept early (at most 0.71; it leapt), and out of the net it goes by the neck, not the snout (2.41 to 0.51). The net is laid down first and then aside: at 5 kg one point of nine goes through the mesh, not two. Logs/landing/37/sheet-*.jpg, upper row before, lower after. Weak: kept 0.2 s after landing without a net, the eel passes the reaching hand rather than lying in it, and a fish kept that early out of the net still goes through the mesh.
- Dusk: the held eye left hands and fish nearly black. Day.cs now holds it by the height of the sun only: not at all under 3 degrees, fully over 12. Look at hands-dusk/boat-dusk-over-the-rail.jpg again.
- Black scraps on the water beside hands and line: gone in the editor (Logs/landing/27/held-0.01.jpg; before: 23/held-0.01.jpg). They came from reflection rays that return towards the eye when one looks steeply down. Assets/Shaders/ScreenSpaceReflections.compute, written by Tools/make_water_shader.py, does not trace those; MirrorBuilder puts it in HDRP's global settings. The lake at noon and dusk is the same (24 to 26). GPU time: compare in the build.
- The brown blade at the shore in Logs/input/play-07 of another worktree is an object, not a reflection; `shore` has it.
- In the boat against the sun the flank of trout and minnow is dark: light, not the pose.
- Letting go is offered only where the water over the stones one sees is deep enough. Along both banks of the brook, 2300 places within 0.4 m of the edge: all of them before, now 90 % for a masu of 0.15 kg, 81 % at 0.8 kg, 76 % at 2 kg.
