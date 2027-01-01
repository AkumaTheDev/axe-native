# The second shop made light: jars, buds and trinkets of thousands of triangles brought down to what one sees of them, the rooms nobody can look
# into and the stairs to the grow room left out, and the old name's letters (new ones are set in two.py).
#   blender.sh -b --python two_cut.py   -> source/store2/cut.npz
import bpy,sys,time
import numpy as np
sys.path.insert(0,'/root/projects/axe-native/blender')
from two_read import *
T0=time.time();OUT=[];GONE={('MilosCookies',k) for k in(46,47,30,31,53,60,61,35,2,17)}|{('MilosCookieMirror',0)}|{('vb_24_bld1',k) for k in(0,1,5)};was=0
def mesh(T,u):
    k=np.round(T.reshape(-1,3)*2500).astype(np.int64);_,i,inv=np.unique(k,axis=0,return_index=True,return_inverse=True);f=inv.reshape(-1,3);ok=(f[:,0]!=f[:,1])&(f[:,1]!=f[:,2])&(f[:,0]!=f[:,2]);f=f[ok];u=u[ok]
    _,a=np.unique(np.sort(f,1),axis=0,return_index=True);a.sort();f=f[a];u=u[a];m=bpy.data.meshes.new('m');m.from_pydata(T.reshape(-1,3)[i].tolist(),[],f.tolist());m.uv_layers.new(name='U').data.foreach_set('uv',u.astype(np.float32).ravel());return m
sc=bpy.context.scene
for n,k,t,b,T,u in pieces():
    was+=len(T)
    if (n,k) in GONE: continue
    c=T.mean(1)
    # the shell only round the shop itself; the sealed room behind the mural, what the rooms have behind their own walls
    if n=='vb_24_bld1': keep=(T[:,:,0].min(1)<13.9)&(c[:,0]<20)
    else: keep=~((T[:,:,0].max(1)<-10.37)&(c[:,1]>4.25))
    T,u=T[keep],u[keep]
    if not len(T): continue
    size=np.linalg.norm(T.reshape(-1,3).max(0)-T.reshape(-1,3).min(0));many=len(T);want=many
    glass=t.startswith('km_v_barglass');big=size>1.1
    if size<.22: want=min(many,80)
    elif size<.36: want=min(many,130)
    elif size<1.1: want=min(many,dict(weedbudtexture=260,dustygrey=90).get(t,150 if glass else 300 if many>900 else many))
    elif n=='MilosCookieFive' and many>1500: want,big=620,False
    elif n in('ch_chint02_degenatron_neon','MilosCookieMirror'): want,big=many*.3,False
    elif n in('MilosCookiesOffice','MilosCookiesBathroom') and many>500: want,big=many*.55,False
    elif many>900: want=many*.5
    if want<many:
        m=mesh(T,u);o=bpy.data.objects.new('o',m);sc.collection.objects.link(o)
        if big: d=o.modifiers.new('p','DECIMATE');d.decimate_type='DISSOLVE';d.angle_limit=.03;d.delimit={'UV'}
        else: d=o.modifiers.new('d','DECIMATE');d.ratio=want/len(m.polygons)
        o.modifiers.new('t','TRIANGULATE');e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());q=e.to_mesh();p=np.empty(len(q.vertices)*3,np.float32);q.vertices.foreach_get('co',p);f=np.empty(len(q.loops),np.int32);q.loops.foreach_get('vertex_index',f);w=np.empty(len(q.loops)*2,np.float32);q.uv_layers[0].data.foreach_get('uv',w);T=p.reshape(-1,3)[f].reshape(-1,3,3).astype(float);u=w.reshape(-1,3,2).astype(float);e.to_mesh_clear();bpy.data.objects.remove(o);bpy.data.meshes.remove(m)
    OUT.append((n,k,t,b,T,u,many))
N=sum(len(o[4]) for o in OUT);print('P triangles',was,'->',N,'pieces',len(OUT),round(time.time()-T0),'s')
import collections;c=collections.Counter()
for o in OUT: c[o[0]]+=len(o[4])
print('P',c.most_common());[print('P',o[0],o[1],o[2],o[6],'->',len(o[4])) for o in sorted(OUT,key=lambda o:-len(o[4]))[:14]]
np.savez(S+'cut.npz',T=np.concatenate([o[4] for o in OUT]).astype(np.float32),u=np.concatenate([o[5] for o in OUT]).astype(np.float32),at=np.cumsum([0]+[len(o[4]) for o in OUT]),name=[o[0] for o in OUT],k=[o[1] for o in OUT],tex=[o[2] for o in OUT],bucket=[o[3] for o in OUT])
