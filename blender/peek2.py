# The second store put together, looked at:  blender -b --python peek2.py -- <out.jpg> <sign of the turn> eye x y z to x y z [cut height]
import bpy,sys,json,math,os
import numpy as np
from mathutils import Vector,Matrix,Quaternion
a=sys.argv[sys.argv.index('--')+1:];out,sg=a[0],float(a[1]);eye,to=Vector(map(float,a[2:5])),Vector(map(float,a[5:8]));cut=float(a[8]) if len(a)>8 else None
S='/root/projects/axe-native/source/store2';P=json.load(open(S+'/places.json'));mi=next(p for p in P if p['name']=='MilosCookiesCol')
# the shell stands at (-935.6,-1174.4,9.6) in the map (its corners are those of the map's solid), the rooms where the map puts them
ROOM=Matrix.Translation(Vector(mi['pos'])-Vector((-935.6,-1174.4,9.58)))@Matrix.Rotation(sg*2*math.asin(mi['rot'][2]),4,'Z')
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;M={};n=0
def mat(t,glass):
    k=(t,glass)
    if k in M: return M[k]
    m=M[k]=bpy.data.materials.new(t);m.use_nodes=True;q=m.node_tree;b=q.nodes['Principled BSDF'];p=f'{S}/tex/{t}.png';b.inputs['Roughness'].default_value=.5
    if os.path.exists(p):
        i=q.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(p);q.links.new(i.outputs[0],b.inputs['Base Color'])
        if glass: q.links.new(i.outputs[1],b.inputs['Alpha'])
    else: b.inputs['Base Color'].default_value=(.35,.37,.4,1);b.inputs['Alpha'].default_value=.3 if glass else 1
    return m
def put(name,X,floor=-.35):
    global n
    z=np.load(f'{S}/{name}.npz');J=json.load(open(f'{S}/{name}.json'));T=np.array(X)
    for k in range(J['n']):
        p0=z[f'{k}_pos'][:,:3].astype(float);f=z[f'{k}_f']
        if floor is not None: f=f[p0[f][:,:,2].max(1)>floor]
        p=p0@T[:3,:3].T+T[:3,3]
        if cut is not None: f=f[p[f][:,:,2].min(1)<cut]
        if not len(f): continue
        me=bpy.data.meshes.new('m');me.from_pydata(p.tolist(),[],f.tolist());u=me.uv_layers.new();t=z[f'{k}_uv0'][f.reshape(-1)] if f'{k}_uv0' in z else np.zeros((f.size,2))
        if len(me.loops)==len(t): u.data.foreach_set('uv',np.column_stack([t[:,0],1-t[:,1]]).astype(np.float32).ravel())
        sh=J['shaders'][z[f'{k}_s'][0]];me.materials.append(mat((sh['tex'] or ['-'])[0],sh['bucket']>0));o=bpy.data.objects.new(name,me);sc.collection.objects.link(o);n+=len(f)
put('vb_24_bld1',Matrix(),None)
for p in P:
    if p['name'].startswith('0x') or p['name'] in('MilosCookiesCol','CookiesBackRoom'): continue
    q=p['rot'];put(p['name'],ROOM@Matrix.Translation(p['pos'])@Quaternion((q[3],-q[0],-q[1],-q[2])).to_matrix().to_4x4(),-.35 if p['name']=='MilosCookies' else None)
print('P triangles',n)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.82,.9,1);w.node_tree.nodes['Background'].inputs[1].default_value=1
l=bpy.data.lights.new('s','SUN');l.energy=2.5;o=bpy.data.objects.new('s',l);o.rotation_euler=(.7,.3,-.6);sc.collection.objects.link(o)
c=bpy.data.cameras.new('c');c.lens=26;c.clip_end=500;o=bpy.data.objects.new('c',c);o.location=eye;o.rotation_euler=(to-eye).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(o);sc.camera=o
sc.render.engine='CYCLES';sc.cycles.samples=14;sc.cycles.use_denoising=False;sc.cycles.max_bounces=5;sc.cycles.transparent_max_bounces=12;sc.render.resolution_x,sc.render.resolution_y=960,600;sc.render.image_settings.file_format='JPEG';sc.render.filepath=out;bpy.ops.render.render(write_still=True)
