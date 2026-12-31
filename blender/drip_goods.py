# The clothes store's stock, out of the wardrobe itself (Models/closet2.fbx): each piece with its arms down and made light, as loose triangles
# (place and uv), to be hung and stood about by drip.py.   blender.sh -b --python drip_goods.py   -> source/drip/goods.npz
import bpy,math,numpy as np
R='/root/projects/axe-native/';bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=R+'unity/Assets/Game/Models/closet2.fbx')
WANT=dict(top_puffer=800,top_long=330,top_short=330,top_track=380,top_vest=300,legs_jeans=260,legs_puffer=420,legs_track=300,hat_hodl=300,hat_stwo=300,eyes_scanner=114,body=1100);G={}
def down(P,deg=66):
    # arms hang: all beyond the shoulder turns about it, softly where it begins
    Q=P.copy();s=np.sign(P[:,0]);x=np.abs(P[:,0]);k=np.clip((x-.12)/.10,0,1);k=k*k*(3-2*k)*(P[:,2]<1.0);a=-np.radians(deg)*k;dx,dz=x-.150,P[:,2]-.845
    Q[:,0]=s*(.150+dx*np.cos(a)-dz*np.sin(a));Q[:,2]=.845+dx*np.sin(a)+dz*np.cos(a);return np.where(k[:,None]>0,Q,P)
def tris(o,most,only=None):
    bpy.ops.object.select_all(action='DESELECT');q=o.copy();q.data=o.data.copy();q.parent=None;q.matrix_world=o.matrix_world;q.modifiers.clear();bpy.context.scene.collection.objects.link(q);me=q.data
    if me.shape_keys: q.shape_key_clear()
    if only is not None:
        import bmesh;b=bmesh.new();b.from_mesh(me);bmesh.ops.delete(b,geom=[f for f in b.faces if f.material_index!=only],context='FACES');b.to_mesh(me);b.free()
    me.calc_loop_triangles();n=len(me.loop_triangles)
    if n>most:
        m=q.modifiers.new('d','DECIMATE');m.ratio=most/n;m.use_collapse_triangulate=True
    ev=q.evaluated_get(bpy.context.evaluated_depsgraph_get());d=ev.to_mesh();d.calc_loop_triangles();uv=d.uv_layers.active.data;M=q.matrix_world
    a=np.array([(*(M@d.vertices[v].co),*uv[l].uv) for t in d.loop_triangles for v,l in zip(t.vertices,t.loops)]);print('G',o.name,n,'->',len(a)//3,a[:,:3].min(0).round(2),a[:,:3].max(0).round(2),flush=True);return a
O=bpy.data.objects
for k,most in WANT.items():
    a=tris(O['wear__'+k],most)
    if k[:3]=='top' or k=='body': a[:,:3]=down(a[:,:3])
    G[k]=a.reshape(-1,3,5)
a=tris(O['wear__own'],420,11);a=a.reshape(-1,3,5);a=a[a[:,:,0].mean(1)>0];G['shoe']=a;print('G shoe',len(a),a[:,:,:3].reshape(-1,3).min(0).round(3),a[:,:,:3].reshape(-1,3).max(0).round(3))
np.savez_compressed(R+'source/drip/goods.npz',**G)
