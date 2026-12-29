"""Blender: the pole by the fire on which small fish hang to dry (Drying): two forked stakes in the ground and a thin pole laid in them.
Tools/blender.sh --factory-startup -b -P Tools/make_fishrack.py -- Assets/Art/Camp [look <folder>]
After photographs of cod tied by the tail over a round pole and of small fish on a line in the smoke of a camp fire. Pictures are the camp's own: `pole` for the bark, `split` for cut ends.
Origin on the ground in the middle, the pole along x, its middle 1.36 m up (Drying.Bar), 15 mm thick each way."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
kit.out = os.path.abspath(args[0]); clean()
BAR, R = 1.36, .015
parts = []
for x, lean, seed in ((-.62, .05, 31), (.60, -.03, 37)):
    c = BAR - R - .012   # the crotch, just under the pole
    s = 1 if x < 0 else -1
    parts += branch([(x + lean * 1.6, .035, -.36), (x + lean, .02 * s, .10), (x + lean * .5 + .012, -.012, .55), (x + .006, .008, 1.0), (x, 0, c - .06), (x + .002, .014, c + .01), (x + .004, .040, c + .075), (x + .008, .052, c + .15)], .0215, .0115, seed, 14, 3)
    parts += branch([(x, .002, c - .07), (x, -.006, c - .025), (x - .003, -.030, c + .03), (x - .006, -.050, c + .10)], .0145, .0095, seed + 5, 12, 0)
parts += branch([(-.86, .004, BAR + .012), (-.45, -.003, BAR + .002), (0, .002, BAR), (.45, 0, BAR + .003), (.88, -.004, BAR + .016)], .0165, .0125, 43, 14, 5)
rack = distances('fishrack', join('fishrack', parts), (4200, 1000, 220))
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); dress({'split': ('split', (1.35, 1.33, 1.2), .8)}); sky()
    shoot(f'{folder}/rack_0.jpg', (.5, -3.2, 1.5), (0, 0, .75), 45); shoot(f'{folder}/rack_1.jpg', (-1.1, -.5, 1.6), (-.6, 0, 1.33), 45)
