# NVIDIA's free things, slimmed for the phone -> source/donut/kit.npz: {name}_T (n,3,3), {name}_u (n,3,2; v down), {name}_t (picture or colour name), colours.json, and how far the surface moved.
#   blender.sh -b --factory-startup --python dn_kit.py
import sys,json;sys.path.insert(0,'/root/projects/axe-native/blender')
import bpy,numpy as np
from slim import slim
from obj_read import thing
S='/root/projects/axe-native/source/donut/';R='/root/projects/axe-native/source/nvidia/read/'
USD=dict(till=1600,toilet=900,urinal=420,pastry=1800,cooler=1500,espresso=2400,urns=2000,napkins=260,warmer=1200,booth=700,chair=560,donut_sugar=420,donut_choc=900,donut_jam=380,cupcake=620,cupcake2=620,muffin=560,croissant=420)
from dn_things import OBJ
out={};colour={};bpy.ops.wm.read_factory_settings(use_empty=True)
def share(L,want):
    # every part its part of the whole: by the root of its triangles and its size, so that the small ones keep their shape
    w=np.array([np.sqrt(len(t))*np.linalg.norm(np.ptp(t.reshape(-1,3),axis=0))**.7 for t,_,_ in L]);return [max(12,int(want*x/w.sum())) for x in w]
def put(name,L,want):
    A,B,C=[],[],[];far=0;before=sum(len(t) for t,_,_ in L)
    for (T,U,p),n in zip(L,share(L,want)): t,u,f=slim(T,U,n);A.append(t);B.append(u);C+=[p]*len(t);far=max(far,f)
    A=np.concatenate(A);size=float(np.ptp(A.reshape(-1,3),axis=0).max());out[name+'_T']=A.astype('f4');out[name+'_u']=np.concatenate(B).astype('f4');out[name+'_t']=np.array(C);print(f'P {name}: {before} -> {len(A)} triangles, moved at most {far*1000:.1f} mm of {size*1000:.0f}')
for name,want in USD.items():
    z=np.load(R+name+'.npz');D={}
    for k in range(sum(x.endswith('_T') for x in z.files)):
        c,m=z[f'{k}_c'],z[f'{k}_m'];rgb=tuple(int(round(v*255)) for v in c);key='GLASS' if m[2]<.6 else 'nv_%02x%02x%02x'%rgb
        if key!='GLASS': colour[key]=rgb
        D.setdefault(key,[]).append(z[f'{k}_T'].astype(float))
    put(name,[(np.concatenate(v),np.zeros((sum(map(len,v)),3,2)),k) for k,v in D.items()],want)
for name,(d,want) in OBJ.items():
    T,U,G,p=thing(d);put(name,[(T[g],U[g],q) for g,q in((~G,'nv_'+name),(G,'GLASS')) if g.any()],want)
np.savez_compressed(S+'kit.npz',**out);json.dump(colour,open(S+'colours.json','w'));print('P',len(colour),'colours',sum(len(v) for k,v in out.items() if k.endswith('_T')),'triangles in all')
