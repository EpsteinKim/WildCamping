"""Blender: the flask's bare metal as worn aluminium (thermos_d.jpg, thermos_m.png); paint, relief and mesh stay.
Tools/blender.sh --factory-startup -b -P Tools/make_flask.py -- Assets/Art/Camp <folder with thermos_d.jpg, thermos_m.png as make_camp.py wrote them from Poly Haven's modified_thermos>
The scan's cap is nearly white and smooth: at noon it mirrored sky all round and looked like glass. Used aluminium is grey with oxide, dull, and dark in its scratches and grooves."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); src = os.path.abspath(args[1])
c, m = linear(picture(src + '/thermos_d.jpg')[..., :3]), picture(src + '/thermos_m.png'); N = c.shape[0]; l = c.mean(-1); rng = np.random.default_rng(8); n = lambda *r: noise(rng, (N, N), *r)
bare = (m[..., 0] > .5) * ease(.12, .3, l) * ease(.12, .06, c.max(-1) - c.min(-1)); grime = np.clip(ease(.05, -.35, np.log(np.maximum(l, 1e-3) / np.maximum(blur(l, 16, 16), 1e-3))) + .5 * ease(.6, 2, n(30, 30)), 0, 1)
k = np.array((.36, .36, .35)) * (1 + .10 * n(24, 24) + .07 * n(2, 30))[..., None] * (1 - .6 * grime)[..., None]
save('thermos_d.jpg', srgb(mix(c, np.clip(k, .02, .6), bare))); m[..., 3] = m[..., 3] * (1 - bare) + bare * np.clip(.46 + .05 * n(8, 8) - .2 * grime, .15, .6); save('thermos_m.png', m); print('FLASK DONE bare', round(float(bare.mean()), 2))
