# The mall's pieces in its own straight axes (the building's: x across, y along, z up, its ground floor at 0).
#   pieces() -> shop, model, number, pictures, kind of glass, corners (n,3,3), places in the picture (n,3,2), colours (n,3,4)
import numpy as np,json
S='/root/projects/axe-native/source/mall/';P=json.load(open(S+'places.json'))
def turn(q): x,y,z,w=q;return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
back=lambda q:turn((-q[0],-q[1],-q[2],q[3]))
_m=next(p for p in P if p['name']=='MilosMallExterior');_R=back(_m['rot']);_t=np.array(_m['pos'])+np.array((0,0,.95))
# a shop's file holds its rooms' things in the rooms' own axes; the map says where the rooms are
ROOMS={p['file'].replace('_milo.ymap',''):(turn(p['rot']),np.array(p['pos'])) for p in P if p['file'].endswith('_milo.ymap')}
SHOP={'MilosHMMall':'MilosHMMallCol'};LEFT=('xs_arenawarsbanners','v_24_lgb_mesh_fire')
def places(known=True):
    """shop, name, turn, place, size"""
    for p in P:
        f,n=p['file'].rsplit('.',1)[0],p['name']
        if n.startswith('0x')==known or n in LEFT or f.startswith(('v_int','sp1_','xs_','lr_')) or p['file'].endswith('_milo.ymap'): continue
        R,t=back(p['rot']),np.array(p['pos'])
        if p['file'].endswith('.ytyp'):
            A,b=ROOMS[SHOP.get(f,f)];R,t=A@R,A@t+b
        yield f,n,_R.T@R,_R.T@(t-_t),p['scale']
_kept={}
def model(n):
    if n not in _kept: _kept[n]=(dict(np.load(S+f'out/{n}.npz')),json.load(open(S+f'out/{n}.json')))
    return _kept[n]
_kit={}
def pieces(kit=True,only=None):
    """kit: the slimmed ones (mall_kit.py), if not the files' own"""
    if kit and not _kit:
        for i in(0,1):
            z=np.load(S+f'kit{i}.npz');_kit.update({k:z[k] for k in z.files})
    for f,n,R,t,s in places():
        if only and only not in f: continue
        z,J=model(n)
        for k in range(J['n']):
            sh=J['shaders'][z[f'{k}_s'][0]]
            if kit: yield f,n,k,sh['tex'] or ['-'],sh['bucket'],(_kit[f'{n}_{k}_T'].astype(float)*(s[0],s[0],s[1]))@R.T+t,_kit[f'{n}_{k}_U'].astype(float);continue
            p=(z[f'{k}_pos'][:,:3].astype(float)*(s[0],s[0],s[1]))@R.T+t;i=z[f'{k}_f'];sh=J['shaders'][z[f'{k}_s'][0]];uv=z[f'{k}_uv0'].astype(float) if f'{k}_uv0' in z else np.zeros((len(p),2))
            yield f,n,k,sh['tex'] or ['-'],sh['bucket'],p[i],uv[i]
