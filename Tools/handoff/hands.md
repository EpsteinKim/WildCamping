# Hands while fishing

Branch `worktree-agent-a07abb83ffbe677b3`. Code: Assets/Scripts/Body/Hands.cs (jobs of each hand), HandHold.cs (grips), Angler.cs and Tackle/AnglerTackle.cs (what the hands are told). No line for WorldBuilder is needed.

## Pictures
From the boat, a small fish kept, a cast at once after keeping: `Tools/unity.sh LandingCheck.BoatStrips "LANDING SEEN"` (Logs/landing/NN).
The Net sheet has `net-lift-<kg>`: from the bag to the hands every 0.08 s; `NETLIFT` lines give fish and hands in the eye's space and the longest way the fish goes in one frame.
`Rock` in what.txt: the net from 0, 0.3, 0.5 and 0.75 m over the water; `ROCK` lines say WRONG when the drawn hoop is off the place where it catches or the hand off the pole. Both banks of the brook: `Tools/unity.sh LandingCheck.BrookStrips "LANDING SEEN"`.
The camp's chores: `CampLifeCheck.Prepare`, then `CampLifeCheck.Handwork` "HANDWORK SEEN" (Logs/camplife).
`Tools/unity.sh HandsCheck.Some "HANDS DONE"` makes one sheet per action, in time order, in a new Logs/hands/NN. Logs/hands/what.txt names the sheets (Rod Fly Bait Tie Others Screen Change Small Eel Big Lay FightFloat FightLure FightFly Net Rock); without it all. About two minutes for all. The saved scene must be as new as the code: `HandsCheck.Whole` builds the world first.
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
| let go | left under the belly, fingers up one flank and thumb up the other, opening only as it goes; right on the rod or, from 0.5 kg, on the tail |

Nothing here delays or moves the simulation: the timers `fitting`, `keeping`, `risen` and `Unhooking` only draw. `risen` lifts the rod into view for 0.4 s, and only with no line in the water, because the tip carries the line.

The crank is pinched by the knob, not held in a fist. Tying has a thread from the hook to the bobbin. The elbow (`Hands.Reach`) swings to where the forearm runs on from the hand.

The drawn blank stays straight inside the cork and bends from there (Angler.BuildRod); butt and tip are where they were.

## Look for in the built game
- Settings during baiting: field of view and head movement changed in the menu, then back to the game.
- A long run on the fly reel, and reeling against a fish that takes line: the handle slows under strain and stops when the button is let go.
- Every picture was made in the editor at fixed moments. Not seen in motion: the blends between jobs (0.32 s), the crank at full speed, the strip.
- Change a lure and cast at once: the hand must let go and the cast start as fast as before.
- Keep a fish and cast at once: the right hand must be on the rod (it is in the strip kept-then-cast).
- Letting go from the boat: the lean over the rail in motion, and the fish swimming off from the hull. Black scraps on the water beside the hands in the editor's strips (Logs/landing/07): the water's screen space reflection (enabledTransparent) counts rays that pass behind a hand or the line as hits; depthBufferThickness 0.001 instead of 0.01 makes them thin. To be mended in MirrorBuilder after a look at the far shore.
- Baiting and tying bend the head closer: the view narrows by 36 % in 0.7 s, times the setting for head movement (0: not at all), and widens again (Closer, Camper.Bend, Chore.Fine), and the mouse turns as much slower. Leave a tying half way, open the photo camera or the settings during it: the view must come back to the player's own width.
- Camp work uses the same elbow rule: chop, stew and tea looked right in pictures.
- While tying, change shade and size while the thread is going round.

## Weak
- The net from 0.75 m with the eyes level: for about 0.2 s of the lift fish and hands are below the picture.
- The net: the pole is let go and leans on nothing drawn (there is no body); where it goes when it drops away is below the picture. Wrist up to 82 for a moment as the hand takes the pole to lift.
- Net to hands at 1 to 1.5 kg: for about 0.15 s the fish is before the eyes with no hand on it, 5.8 cm in a frame at most (2.4 kg: 3.3). `method` changed two lines of Netting.Raise for it (8f7b15a, tried here before): the left hand meets it sooner, the pace is the same. The tail goes through the side of the bag on the way out.
- In the player's view the reel and the left hand lie at the lower edge of the picture; on the fly rod during a fight the hand is just below it. Raising them would move the rod's tip, and with it the fishing.
- Wrists: 43 to 62 while reeling, about 55 at bait and tying, up to 69 in a lure change, 125 in the first instant of baiting while the hand is still below the view.
- Two-handed cast: the sleeves touch a little.
- No unit test measures the grips; the WRIST lines are the check.

## Stopped here (2026-12-22, paused by the user)
- Black scraps on the water: not mended. Shown again in Logs/landing/19/boat-water-trout.jpg. The line to try is `screen.depthBufferThickness.Override(0.001f);` in MirrorBuilder.Add after screenFadeDistance; it made them thinner, not gone (Logs/landing/09/2-thin.jpg), and turning the water's reflection off removed them (1-no-mirror-in-water.jpg). The before and after pictures of the lake in Logs/landing/18 are weak: noon was overcast, one dusk view looks inland. GPU time not measured. The temporary shots are in Logs/hands/shards.txt (not in git).
- The brown blade at the shore in Logs/input/play-07 of another worktree is an object, not a reflection; `shore` has it.
- Build stage: Camp/HandsPlay.cs, `Tools/check_species.sh hands-bank hands-boat hands-dusk hands-net`. It compiles and has never run. Still to add: the net from a rock, and a release in the brook with upstream to the right.
- Letting go is now offered only where the water over the stones one sees is deep enough; how often the hint is missing along a brook was not looked at.
- In the boat against the sun the flank of trout and minnow is dark: light, not the pose.
