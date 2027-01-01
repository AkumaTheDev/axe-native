# A look at what unpack.py took out of a file:  blender -b --python peek.py -- <folder> <out.jpg> <turn> <up> <name,name...> [x0 y0 z0 x1 y1 z1]
import bpy,sys,json,math,os
import numpy as np
from mathutils import Vector,Matrix,Quaternion
a=sys.argv[sys.argv.index('--')+1:];S,out,turn,up,names=a[0],a[1],float(a[2]),float(a[3]),a[4].split(',');lim=[float(x) for x in a[5:11]] if len(a)>10 else None
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;M={};lo=Vector((9e9,)*3);hi=-lo
def mat(t,glass):
    k=(t,glass)
    if k in M: return M[k]
    m=M[k]=bpy.data.materials.new(t);m.use_nodes=True;n=m.node_tree;b=n.nodes['Principled BSDF'];p=f'{S}/tex/{t}.png';b.inputs['Roughness'].default_value=.45
    if os.path.exists(p):
        i=n.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(p);n.links.new(i.outputs[0],b.inputs['Base Color'])
        if glass: n.links.new(i.outputs[1],b.inputs['Alpha'])
    else: b.inputs['Base Color'].default_value=(.35,.37,.4,1);b.inputs['Alpha'].default_value=.35 if glass else 1;print('P no picture',t)
    return m
for name in names:
    z=np.load(f'{S}/{name}.npz');J=json.load(open(f'{S}/{name}.json'));B=J['bones'];W=[]
    for b in B:
        q=b[3];L=Matrix.Translation(b[2])@Quaternion((q[3],q[0],q[1],q[2])).to_matrix().to_4x4();W.append(W[b[1]]@L if b[1]>=0 else L)
    for k in range(J['n']):
        s,bone=z[f'{k}_s'];p=z[f'{k}_pos'][:,:3].astype(float);f=z[f'{k}_f'];tag=str(z[f'{k}_t'])
        if f'{k}_bi' in z and len(B) and tag=='body':
            pass
        elif len(B) and tag=='body': T=np.array(W[bone]);p=p@T[:3,:3].T+T[:3,3]
        elif tag!='body':
            T=[i for i,b in enumerate(B) if b[0].startswith('wheel_l')];
            i=T[0] if tag=='part12' else T[-1];p=p+np.array(W[i])[:3,3]
        if lim: f=f[((p[f]>=lim[:3])&(p[f]<=lim[3:])).all((1,2))]
        if not len(f): continue
        me=bpy.data.meshes.new('m');me.from_pydata(p.tolist(),[],f.tolist());u=me.uv_layers.new();t=z[f'{k}_uv0'][f.reshape(-1)] if f'{k}_uv0' in z else np.zeros((f.size,2));
        if len(me.loops)==len(t): u.data.foreach_set('uv',np.column_stack([t[:,0],1-t[:,1]]).astype(np.float32).ravel())
        sh=J['shaders'][s];me.materials.append(mat((sh['tex'] or ['-'])[1 if len(sh['tex'])>1 and sh['tex'][0]=='vehicle_generic_smallspecmap' else 0],sh['bucket']>0));o=bpy.data.objects.new(f'{name}{k}',me);sc.collection.objects.link(o)
        q=p[np.unique(f)];lo=Vector(map(min,lo,q.min(0)));hi=Vector(map(max,hi,q.max(0)))
print('P',lo,hi);mid=(lo+hi)/2;r=(hi-lo).length/2
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.82,.9,1);w.node_tree.nodes['Background'].inputs[1].default_value=.9
l=bpy.data.lights.new('s','SUN');l.energy=2.5;o=bpy.data.objects.new('s',l);o.rotation_euler=(.8,.2,math.radians(turn+35));sc.collection.objects.link(o)
c=bpy.data.cameras.new('c');c.lens=50;c.clip_end=500;o=bpy.data.objects.new('c',c);t,e=math.radians(turn),math.radians(up);d=Vector((math.sin(t)*math.cos(e),-math.cos(t)*math.cos(e),math.sin(e)));o.location=mid+d*r*2.75;o.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(o);sc.camera=o
sc.render.engine='CYCLES';sc.cycles.samples=12;sc.cycles.use_denoising=False;sc.cycles.max_bounces=4;sc.cycles.transparent_max_bounces=12;sc.render.resolution_x,sc.render.resolution_y=960,600;sc.render.image_settings.file_format='JPEG';sc.render.filepath=out;bpy.ops.render.render(write_still=True)
