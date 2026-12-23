"""fetch.py <folder> asset[:kind,...]  Poly Haven files at 2k: textures as jpg/png maps, models as blend with their textures."""
import sys, json, os, subprocess
out = sys.argv[1]
def get(u):
    return subprocess.run(['curl', '-sSfL', '--retry', '3', '-A', 'asset-fetch/1.0', u], check=True, capture_output=True).stdout
for a in sys.argv[2:]:
    f = json.loads(get('https://api.polyhaven.com/files/' + a)); i = json.loads(get('https://api.polyhaven.com/info/' + a)); d = f'{out}/{a}'; os.makedirs(d + '/textures', exist_ok=True)
    print(a, 'mm', i.get('dimensions'), 'maps', [k for k in f if k not in ('blend', 'gltf', 'mtlx', 'usd', 'fbx')], flush=True)
    if 'blend' in f and i['type'] == 2:
        r = f['blend'].get('2k') or f['blend'][min(f['blend'])]; b = r['blend']; open(f'{d}/{a}.blend', 'wb').write(get(b['url']))
        for n, x in b.get('include', {}).items(): os.makedirs(os.path.dirname(f'{d}/{n}'), exist_ok=True); open(f'{d}/{n}', 'wb').write(get(x['url']))
    else:
        for k, v in f.items():
            if k not in ('Diffuse', 'nor_gl', 'Rough', 'Displacement', 'AO', 'arm'): continue
            r = v.get('2k') or v[min(v)]; e = 'png' if k == 'Displacement' and 'png' in r else 'jpg' if 'jpg' in r else 'png'; open(f'{d}/{k}.{e}', 'wb').write(get(r[e]['url']))
