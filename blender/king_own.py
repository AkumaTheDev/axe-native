# Schizo King: each model's own pictures, by model, for many in the second file share a name and not a picture -> source/king/out/own/<model>/tex
#   ~/tools/py/bin/python -I king_own.py
import sys,os,hashlib,glob,runpy;sys.path.insert(0,'/root/projects/axe-native/blender')
from rsc import R
from PIL import Image
K='/root/projects/axe-native/source/king/';src=open('/root/projects/axe-native/blender/unpack.py').read();ns={'__name__':'x'};sys.argv=['x',K+'out/own_'];exec(src[:src.index('for path in sys.argv[2:]')],ns)
seen={};n=0
for path in sorted(glob.glob(K+'bk_props/*.y[df][rt]')+glob.glob(K+'bk/x64/levels/gta5/models.rpf/*.ydr')):
    r=R(path);m=os.path.basename(path)[:-4].lower();dr=r.p(0x30) if path.endswith('.yft') else 0;g=r.p(dr+0x10)
    if r.p(g+8) is None: continue
    ns['O']=K+'out/own/'+m;os.makedirs(ns['O']+'/tex',exist_ok=True)
    for t in r.dict(r.p(g+8)): ns['picture'](r,t)
    for f in os.listdir(ns['O']+'/tex'): h=hashlib.md5(open(ns['O']+'/tex/'+f,'rb').read()).hexdigest();seen.setdefault(f,{}).setdefault(h,[]).append(m);n+=1
print(n,'pictures')
