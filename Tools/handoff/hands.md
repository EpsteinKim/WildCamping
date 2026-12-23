# Hands while fishing

Branch `real-hands`. Code: Assets/Scripts/Body/Hands.cs (jobs of each hand, shoulder and elbow), HandHold.cs (holds of camp things), Grips.cs (solved holds, written by a tool), Climb/HandPose.cs (measures of the hand), Arm.cs (model). Angler.cs and Tackle/AnglerTackle.cs tell the hands what to do; `method` owns them.

## The new hand (2026-12-23)
- Model: hand of Blender Studio's Human Base Meshes (CC0) with the creases, veins and nails of the old scan (CC BY). `Tools/make_hands.sh shape weights sleeve cloth bakes skin grips code export` makes all of it; HANDS_WORK, HANDS_BODY and HANDS_SCAN are explained in the script. `look` draws it on the rods of make_rods.py.
- Sleeve: Tools/hands/sleeve.py lays the cloth in soft slanted swells, the hem without any; `cloth` bakes its pictures (sleeve_d/n/m: 1.2 mm twill, seams, wear). It lies 3.5 mm outside the skin, or the forearm shows through at the cuff.
- A bent joint has a shape of its own (14 blend shapes, Arm.cs sets them). The hand's measures are in HandShape: change them only with the model.
- Holds are solved, not set by hand: `GRIPS=spin,fly STEPS=12000 Tools/make_hands.sh grips` searches until the skin touches, `code` writes Grips.cs. What is held is in Tools/hands/holds.py. Spinning rods: reel stem between middle and ring finger, thumb on top, hand at z 0.155 of the rod; fly rod z 0.14; two-handed cast: left at z -0.12 (float), -0.08 (lure). Camp things: a fist between six solved radii, thumb round the bar against the fingers (`along=-1` in holds.py).
- The elbow goes first (Hands.Reach): the forearm lies along the butt, 19 degrees over it, the shoulder gives up to 12 cm, the elbow swings after with weight. Wrist by calculation: 26 degrees on the spinning rods, 13 on the fly rod (43 to 62 before).
- A fist on a bar (tail, net, butt) turns about it, up to 60 degrees, to where the elbow hangs (Hands.Turn): net and tail 12 to 24 degrees, 55 to 60 before.
- A left hand on a spinning rod that has done nothing for 1.2 s goes down out of view (Job.Rest). On the fly rod LineHand (AnglerTackle.cs) rests by the hip, below the view, and comes up only to strip, haul and cast.
- The arm with the rod may bring its shoulder 20 cm round (Reach, `far`): wrist 22 degrees with the rod back over the shoulder, 54 before.
- Skin has no transmission: HDRP does not shadow the sun that comes through thick things, and fingertips glowed red behind rock.
- HandsCheck puts the arms of the art folder and the new rods into the scene by itself (Dress). `Held` in what.txt: each rod at 11, 19 and by the lantern; it asks for the light of the sky and waits, or evening and night keep the light of noon. `Places` and `Climb` there run LandingCheck.HandsPlaces and the climbing check; Climb in a run of its own, together they pass 12 GB.

## Pictures
Movement: `MoveFloat MoveFly` in what.txt, a picture every 0.05 s, eight in a row (cast, strike, winding, run, letting go); `CampLifeCheck.Strips` "LIFE DONE" the same for lantern, pouch, stick and tea (Logs/camplife/strip-*.jpg).
Stick over the fire: held knuckles up, the elbow 20 cm below the hand; with the back of the hand to the right the sleeve covered the corner. Lantern: hand at (-0.3, -0.11, 0.55).
`ClimbBuilder.Check` works on a copy of the ground since 2026-12-23. Before, every run dug the saved Ground.asset again, the cliff moved to another place and the upper climb failed; a worktree where it ran often needs a fresh Ground.asset.
From the boat, a small fish kept, a cast at once after keeping: `Tools/unity.sh LandingCheck.BoatStrips "LANDING SEEN"` (Logs/landing/NN).
The Net sheet has `net-lift-<kg>`: from the bag to the hands every 0.08 s; `NETLIFT` lines give fish and hands in the eye's space and the longest way the fish goes in one frame.
`Rock` in what.txt: the net from 0, 0.3, 0.5 and 0.75 m over the water; `ROCK` lines say WRONG when the drawn hoop is off the place where it catches or the hand off the pole. Both banks of the brook: `Tools/unity.sh LandingCheck.BrookStrips "LANDING SEEN"`.
The camp's chores: `CampLifeCheck.Prepare`, then `CampLifeCheck.Handwork` "HANDWORK SEEN" (Logs/camplife).
`Tools/unity.sh HandsCheck.Some "HANDS DONE"` makes one sheet per action, in time order, in a new Logs/hands/NN. Logs/hands/what.txt names the sheets (Rod Fly Bait Tie Others Screen Change Small Eel Big Lay FightFloat FightLure FightFly Net Rock Held); without it all. About two minutes for all. The saved scene must be as new as the code: `HandsCheck.Whole` builds the world first.
The Fight sheets show the wait, the cast, the strike, reeling in and a run for one rod; their `REEL` lines in the log compare the turns of the handle with the line that came in.
The log has `WRIST n left a right b`: degrees between forearm and hand in that picture. A wrist goes to about 70; more is a broken-looking hand.

## What the hands do
| action | hands |
|---|---|
| bait | hook in the left fingertips, point up; the right hand draws the bait over the point and round the bend in three pulls, the ends hang and writhe (Baiting; BaitLine is the line, Threaded bends the mesh). The rig's hook carries it bent the same way |
| fly at camp | held by the bend, eye to the right; the right hand winds the thread, fetches a feather, winds it into the hackle while the bobbin hangs, finishes with the thread (Tying; Dressed grows the fly's mesh). Still 2.6 s |
| another lure, fly, float or lead | the left hand takes the end of the line, goes down with it, comes up with the new one and lets it swing out (Angler.Fit) |
| cast, spinning rods | left on the butt; right index finger holds the line while loading and straightens on release |
| cast, fly | left hand hauls |
| strip | left draws; the line runs under the index finger of the rod hand, free while casting |
| reel | left on the knob, the wrist gives with the turn. While the button is held the handle turns as fast as line comes in, and in a fight at no less than 45 % of the full pace, also while the drag slips; let go, it stops (Angler.Turn) |
| fight on the fly rod | the slack is wound up, the left hand turns the fly reel's own handle (Angler.Knob; piece `flyspool`), now on the left side; when the fish runs and the button is not held the spool spins back and the hand opens beside it (LetRun) |
| landing net | the left hand leaves the reel, brings the net round from behind the shoulder and holds the cork while the hoop lies on the water (Job.Net; Angler.OnNet, NetHold). To wind it goes back to the reel and the end of the pole leans on the hip under the forearm, the hoop unmoved (netHip); 0.4 s after the last winding it takes the pole again |
| net from a rock or high bank | the hand and the left shoulder go down by Angler.Stoop, which follows `method`'s NetBend (0 to 0.55 m); the view stays, or the rod's tip would go down with it. The pole's grip does not follow the pitch of the view, as NetHoop does not: the drawn hoop is where the fish is caught |
| lift in the net | as long as the fish's own lift; the hand slides down the pole towards the hoop, the pole goes back past the hip; at 0.6 (hanging fish 0.7) of it the hand goes over to the fish and the net drops away to the left (Netting.Raise) |
| let go in a brook | the head is upstream. Lies that to the right, a fish in both hands changes hands on the way down: left on the tail, right takes out the hook and goes under the belly (Angler.Changed, Hands Job.Tail). It lies over the stones one sees, not in them, and is only let go where the water over them is deep enough (Angler.SeenBed: Brook.Bed is up to 0.3 m over the terrain, along the bank too). Kneeling, an elbow that would be in the stones turns up and out (HandShape.Above) |
| fish in both hands or the palm | its back lies 11 degrees away from the eyes (Armful), so that the flank shows; towards them, the flank turned down into the shade and looked black within a second |
| let go from the boat | straight over the side looked to (never askew, or an arm goes through the planks), the fish carried in an arc over the rail, both shoulders out past it (Angler.Bank, Knees) |
| rod to its rest | the right hand goes down with it, opens, both draw back |
| under 0.5 kg landed | comes up on the line, then lies in the open left hand, mouth to the right; the rod stays in the right hand |
| 0.5 kg and more landed | comes up on the line (from 1.5 kg level), then lies across both hands: left under the belly, right round the tail's root, the rod in the crook of the arm (Angler.InArms). `Big` (1.5 kg) still sets the times and how it swims off |
| eel landed, let go | the left fist closes round it behind the head (Job.Neck; Fish.Neck, NeckThick, Hang byNeck). In the water its head lies ahead and its body comes back beside the arm; the fist opens only to let it go. The body below the fist belongs to `fish` |
| unhook | under 0.5 kg: rod under the arm, the right hand turns the hook out. 0.5 kg and more: the left does it, then goes under the belly. Eel: the right hand comes from the lower right and draws the hook out to that side (Angler.Out) |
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
- The net from 0.75 m with the eyes level: for about 0.2 s of the lift fish and hands are below the picture.
- The net: the pole is let go and leans on nothing drawn (there is no body); where it goes when it drops away is below the picture. Wrist up to 82 for a moment as the hand takes the pole to lift.
- Net to hands at 1 to 1.5 kg: for about 0.15 s the fish is before the eyes with no hand on it, 5.8 cm in a frame at most (2.4 kg: 3.3). `method` changed two lines of Netting.Raise for it (8f7b15a, tried here before): the left hand meets it sooner, the pace is the same. The tail goes through the side of the bag on the way out.
- In the player's view the reel and the left hand lie at the lower edge of the picture; on the fly rod during a fight the hand is just below it. Raising them would move the rod's tip, and with it the fishing.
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
