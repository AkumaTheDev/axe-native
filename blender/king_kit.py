# Schizo King's burgers made light enough for the phone -> source/king/kit.npz: {model}_{piece}_T (n,3,3), _U (n,3,2). The rest of the shop is light as it came.
# Each is cut to about as many triangles as it is allowed, and no further than its surface moves LIM.
#   blender.sh -b --factory-startup --python king_kit.py
import sys,time;sys.path.insert(0,'/root/projects/axe-native/blender')
import bpy,numpy as np,collections,king_read as m
from slim import slim
MOST=dict(sesame=1500,towerwhopp=2600,doublewhopp=2200,whopp=2200,whoppbeef=700,burger=1500,pendantlamp=900,burgerkingmainlogo_alter=1400);LIM=.0016
c=collections.Counter(n for n,*_ in m.places());out={};was=now=0;bpy.ops.wm.read_factory_settings(use_empty=True)
for n,most in MOST.items():
    T0=time.time();z,J=m.model(n);all_=sum(len(z[f'{k}_f']) for k in range(J['n']));b=0;worst=0
    for k in range(J['n']):
        f=z[f'{k}_f']
        if not len(f): continue
        T=z[f'{k}_pos'][:,:3].astype(float)[f];U=(z[f'{k}_uv0'].astype(float) if f'{k}_uv0' in z else np.zeros((len(z[f'{k}_pos']),2)))[f];got=(T,U,0.);goal=max(40,int(most*len(T)/all_))
        for h in (4,2,1):
            if goal*h>=len(T): continue
            t,u,far=slim(T,U,goal*h)
            if not len(t) or far>LIM and got[0] is not T: break
            got=(t,u,far)
        out[f'{n}_{k}_T']=got[0].astype('f4');out[f'{n}_{k}_U']=got[1].astype('f4');b+=len(got[0]);worst=max(worst,got[2])
    was+=all_*c[n];now+=b*c[n];print(f'P {n}: {c[n]} x {all_} -> {b}, moved at most {worst*1000:.1f} mm, {time.time()-T0:.0f} s',flush=True)
np.savez(m.S+'kit.npz',**out);print('P as they stand in the shop',was,'->',now,flush=True)
