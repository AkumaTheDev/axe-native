# The mall's models made light enough for the phone -> source/mall/kit.npz: {model}_{piece}_T (n,3,3), _U (n,3,2), and what each lost.
# Every piece is halved for as long as its surface moves no more than LIM; what the walls are made of stays as it is.
#   blender.sh -b --factory-startup --python mall_kit.py -- <part 0|1 of 2>
import sys,time;sys.path.insert(0,'/root/projects/axe-native/blender')
import bpy,numpy as np,collections,mall_read as m
from slim import slim
W=int(sys.argv[sys.argv.index('--')+1]);T0=time.time();c=collections.Counter(n for _,n,*_ in m.places());KEEP={'MilosMallExterior','MilosMallExterior_deta1','MilosMallDoor','MilosMallDoorFrame'}|{r.removesuffix('Col') for r in m.ROOMS}
LIM=lambda n:.0035 if c[n]>1 and 'cloth' not in n.lower() and 'clot5' not in n else .007 if 'clot' in n.lower() else .005
size=lambda n:sum(len(m.model(n)[0][f'{k}_f']) for k in range(m.model(n)[1]['n']))
L=sorted(c,key=size,reverse=True);load=[0,0];mine=[]
for n in L:
    i=int(load[1]<load[0]);load[i]+=size(n)
    if i==W: mine.append(n)
out={};bpy.ops.wm.read_factory_settings(use_empty=True);was=now=wa=na=0
for n in mine:
    z,J=m.model(n);a=b=0;worst=0
    for k in range(J['n']):
        f=z[f'{k}_f'];T=z[f'{k}_pos'][:,:3].astype(float)[f];U=(z[f'{k}_uv0'].astype(float) if f'{k}_uv0' in z else np.zeros((len(z[f'{k}_pos']),2)))[f];a+=len(T);got=(T,U,0.)
        if n not in KEEP and len(T)>60:
            for h in (.5,.25,.14,.08,.05,.03):
                if len(T)*h<30: break
                t,u,far=slim(T,U,int(len(T)*h))
                if far>LIM(n) or not len(t): break
                got=(t,u,far)
        out[f'{n}_{k}_T']=got[0].astype('f4');out[f'{n}_{k}_U']=got[1].astype('f4');b+=len(got[0]);worst=max(worst,got[2])
    was+=a;now+=b;wa+=a*c[n];na+=b*c[n]
    if a*c[n]>12000 or a!=b and a>4000: print(f'P {n}: {c[n]} x {a} -> {b}, moved at most {worst*1000:.1f} mm',flush=True)
np.savez(m.S+f'kit{W}.npz',**out);print(f'P part {W}: {was} -> {now} triangles; as they stand in the mall {wa} -> {na}; {time.time()-T0:.0f} s')
