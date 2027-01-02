# NVIDIA's free things, slimmed for the phone -> source/donut/kit.npz: {name}_T (n,3,3), {name}_u (n,3,2; v down), {name}_t (picture or colour name), colours.json, and how far the surface moved.
#   blender.sh -b --factory-startup --python dn_kit.py
import sys,json;sys.path.insert(0,'/root/projects/axe-native/blender')
import bpy,bmesh,numpy as np
from mathutils.bvhtree import BVHTree
from obj_read import thing
S='/root/projects/axe-native/source/donut/';R='/root/projects/axe-native/source/nvidia/read/'
USD=dict(till=1600,toilet=900,urinal=420,pastry=1800,cooler=1500,espresso=2400,urns=2000,napkins=260,warmer=1200,booth=700,chair=560,donut_sugar=420,donut_choc=900,donut_jam=380,cupcake=620,cupcake2=620,muffin=560,croissant=420)
from dn_things import OBJ
out={};colour={};bpy.ops.wm.read_factory_settings(use_empty=True)
def slim(T,U,want):
    me=bpy.data.meshes.new('m');n=len(T);me.from_pydata(T.reshape(-1,3).tolist(),[],np.arange(3*n).reshape(-1,3).tolist());l=me.uv_layers.new(name='u');l.data.foreach_set('uv',U.reshape(-1,2).astype('f4').ravel())
    b=bmesh.new();b.from_mesh(me);size=float(np.ptp(T.reshape(-1,3),axis=0).max());bmesh.ops.remove_doubles(b,verts=b.verts,dist=max(1e-6,size*2e-5));bmesh.ops.dissolve_degenerate(b,edges=b.edges,dist=size*1e-5);b.to_mesh(me);tree=BVHTree.FromBMesh(b);b.free()
    o=bpy.data.objects.new('o',me);bpy.context.scene.collection.objects.link(o)
    if len(me.polygons)>want: m=o.modifiers.new('d','DECIMATE');m.ratio=want/len(me.polygons);m.use_collapse_triangulate=True
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();e.calc_loop_triangles();k=len(e.loop_triangles);v=np.empty(3*len(e.vertices),'f4');e.vertices.foreach_get('co',v);v=v.reshape(-1,3);vi=np.empty(3*k,'i4');e.loop_triangles.foreach_get('vertices',vi);li=np.empty(3*k,'i4');e.loop_triangles.foreach_get('loops',li);uv=np.empty(2*len(e.loops),'f4');e.uv_layers[0].data.foreach_get('uv',uv)
    t=v[vi].reshape(-1,3,3);far=max([tree.find_nearest(p)[3] or 0 for p in t.mean(1)[:3000].tolist()] or [0]);u=uv.reshape(-1,2)[li].reshape(-1,3,2);bpy.data.objects.remove(o,do_unlink=True);return t,u,far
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
