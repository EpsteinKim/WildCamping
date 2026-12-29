"""Compiles the scripts with Unity's own compiler in seconds, without a Unity turn: python3 Tools/compile.py. Prints errors, then COMPILES or the count. Needs a Library that Unity has used once, and again after an .asmdef is added ("no rsp" or missing namespaces): then run Tools/unity.sh TestRun.All "TESTS PASSED" once."""
import glob, os, re, subprocess, json
U='/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/'
D=max(glob.glob('Library/Bee/artifacts/*E.dag'),key=os.path.getmtime); O='Logs/cc'; os.makedirs(O,exist_ok=True)
defs={os.path.dirname(p): json.load(open(p))['name'] for p in glob.glob('Assets/**/*.asmdef',recursive=True)}
def owner(f):
    d=os.path.dirname(f)
    while d:
        if d in defs: return defs[d]
        d=os.path.dirname(d)
    return 'Assembly-CSharp-Editor' if '/Editor/' in f else 'Assembly-CSharp'
src={}
for f in glob.glob('Assets/**/*.cs',recursive=True): src.setdefault(owner(f),[]).append(f)
names=['WildCamping.Weather','WildCamping.Save','WildCamping.Fishing']+[n for n in sorted(src) if n.startswith('WildCamping') and n not in('WildCamping.Weather','WildCamping.Save','WildCamping.Fishing','WildCamping.Tests')]+['Assembly-CSharp','Assembly-CSharp-Editor','WildCamping.Tests']
bad=0
for n in names:
    r=f'{D}/{n}.rsp'
    if not os.path.exists(r): print('no rsp',n); continue
    t=[l for l in open(r).read().split('\n') if not re.match(r'^"?Assets/.*\.cs"?$',l) and not l.startswith(('-out','/out','-refout','/refout','-analyzer','/analyzer','-additionalfile','/additionalfile'))]
    t=[re.sub(re.escape(D)+r'/((?:WildCamping\.\w+|Assembly-CSharp)(?:\.ref)?\.dll)',lambda m: f'{O}/{m.group(1).replace(".ref","")}' if os.path.exists(f'{O}/{m.group(1).replace(".ref","")}') else m.group(0),l) for l in t]
    t+= [f'-out:{O}/{n}.dll','-nowarn:0169,0649,0618,0414']+[f'"{f}"' for f in src[n]]
    if n=='WildCamping.Fishing': t+=[f'-r:{O}/WildCamping.Weather.dll',f'-r:{O}/WildCamping.Save.dll']
    if n=='WildCamping.Cooking': t+=[f'-r:{O}/WildCamping.Fishing.dll'] # Gear asks what was caught
    open(f'{O}/{n}.rsp','w').write('\n'.join(t))
    for _ in range(2): # the compiler itself crashed once with sound code (2026-12-24): only then a second go
        p=subprocess.run([U+'dotnet',U+'sdk/8.0.318/Roslyn/bincore/csc.dll','-nologo','-noconfig',f'@{O}/{n}.rsp'],capture_output=True,text=True)
        if not p.returncode or 'error' in p.stdout: break
    if p.returncode and 'error' not in p.stdout: print(n, p.stdout[-300:], p.stderr[-300:]); bad+=1
    e=sorted({l for l in p.stdout.split('\n') if 'error' in l}); bad+=len(e)
    for l in e[:15]: print(l[:260])
print('COMPILES' if not bad else f'{bad} ERRORS')
