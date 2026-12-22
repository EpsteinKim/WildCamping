# Hands while fishing

Branch `worktree-agent-a07abb83ffbe677b3`. Code: Assets/Scripts/Body/Hands.cs (jobs of each hand), HandHold.cs (grips), Angler.cs and Tackle/AnglerTackle.cs (what the hands are told). No line for WorldBuilder is needed.

## Pictures
`Tools/unity.sh HandsCheck.Some "HANDS DONE"` makes one sheet per action, in time order, in a new Logs/hands/NN. Logs/hands/what.txt names the sheets (Rod Fly Bait Tie Change Small Big Lay); without it all. About two minutes for all. The saved scene must be as new as the code: `HandsCheck.Whole` builds the world first.
The log has `WRIST n left a right b`: degrees between forearm and hand in that picture. A wrist goes to about 70; more is a broken-looking hand.

## What the hands do
| action | hands |
|---|---|
| bait | hook in the left fingertips, bait threaded with the right (Baiting) |
| fly at camp | hook in the left, bobbin round it with the right (Tying) |
| another lure, fly, float or lead | the left hand takes the end of the line, goes down with it, comes up with the new one and lets it swing out (Angler.Fit) |
| cast, spinning rods | left on the butt; right index finger holds the line while loading and straightens on release |
| cast, fly | left hand hauls |
| strip | left draws; the line runs under the index finger of the rod hand, free while casting |
| reel | left on the knob, the wrist gives with the turn |
| rod to its rest | the right hand goes down with it, opens, both draw back |
| small fish landed | left on the line above the mouth |
| unhook | small: rod under the arm, the right hand turns the hook out. Big: the left does it, then goes under the belly |
| keep | the fish is lowered out of sight at the side (0.8 s, only drawn: the rig is new at once as before) |
| let go | left under the belly, right on the rod or, big, on the tail |

Nothing here delays or moves the simulation: the timers `fitting`, `keeping`, `risen` and `Unhooking` only draw. `risen` lifts the rod into view for 0.4 s, and only with no line in the water, because the tip carries the line.

The crank is pinched by the knob, not held in a fist. Tying has a thread from the hook to the bobbin. The elbow (`Hands.Reach`) swings to where the forearm runs on from the hand.

## Look for in the built game
- Every picture was made in the editor at fixed moments. Not seen in motion: the blends between jobs (0.32 s), the crank at full speed, the strip.
- Change a lure and cast at once: the hand must let go and the cast start as fast as before.
- Keep a fish and cast at once: the right hand must be on the rod.
- Camp work uses the same elbow rule and was not photographed after the change: chop, kettle, pot, flask.

## Weak
- Wrists: 43 to 62 while reeling, about 55 at bait and tying, up to 69 in a lure change. The first tying picture is 115, with the hands still below the view.
- Bait: the worm meets the hook beside the point, it is not seen going over it.
- Two-handed cast: the sleeves touch a little.
- Big fish kept: the view is empty of hands for about half a second before the rod comes back.
- No unit test measures the grips; the WRIST lines are the check.
