# Photographs dense fir boughs (made from the real Poly Haven fir saplings) into one see-through texture with its normal map: 2 x 2 boughs, stem at the bottom of each.
import bpy,os,math,random
from mathutils import Matrix
R=os.path.expanduser('~/projects/axe-native/');PH=R+'source/ph/';OUT=R+'source/cards/';random.seed(3);N=2048
def photograph():
    bpy.ops.import_scene.gltf(filepath=PH+'fir_sapling/fir_sapling.gltf')
    src=sorted([o for o in bpy.data.objects if o.type=='MESH'],key=lambda o:o.name);sc=bpy.context.scene
    for o in src:
        o.data.transform(o.matrix_world);o.matrix_world=Matrix();v=[x.co for x in o.data.vertices];b=[a for a in v if a.z<.03];cx=sum(a.x for a in b)/len(b);cy=sum(a.y for a in b)/len(b);h=max(a.z for a in v)
        o.data.transform(Matrix.Scale(1/h,4)@Matrix.Translation((-cx,-cy,0)));sc.collection.objects.unlink(o)
    # each bough: three saplings on one stem, turned about it and pressed flat, a wide one low down and slimmer ones filling the tip
    for i in range(4):
        for k in range(4):
            o=bpy.data.objects.new(f'b{i}{k}',src[(i+k)%3].data);sc.collection.objects.link(o)
            w=(.62,.62,.7,.8)[k]*random.uniform(.92,1.08);l=(1,.93,.8,.62)[k]
            o.matrix_world=Matrix.Translation((i%2,k*.02,(i//2)+.005+(0,.03,.17,.35)[k]))@Matrix.Diagonal((w,.12,l*.96,1))@Matrix.Rotation(i*.7+k*1.57+random.uniform(-.3,.3),4,'Z')
    c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(c);sc.camera=c;c.data.type='ORTHO';c.data.ortho_scale=2;c.location=(.5,-6,1);c.rotation_euler=(math.pi/2,0,0)
    sc.render.engine='CYCLES';sc.cycles.samples=10;sc.cycles.use_denoising=False;sc.cycles.max_bounces=1;sc.render.film_transparent=True;sc.render.resolution_x=sc.render.resolution_y=N;sc.view_settings.view_transform='Standard';sc.render.threads_mode='FIXED';sc.render.threads=5;sc.render.image_settings.color_mode='RGBA'
    for m in bpy.data.materials:
        if not m.use_nodes or 'fir' not in m.name: continue
        t=m.node_tree;out=next(n for n in t.nodes if n.type=='OUTPUT_MATERIAL');bs=next(n for n in t.nodes if n.type=='BSDF_PRINCIPLED');s=bs.inputs['Base Color'].links[0].from_socket
        ao=t.nodes.new('ShaderNodeAmbientOcclusion');ao.samples=4;ao.inputs['Distance'].default_value=.12;t.links.new(s,ao.inputs['Color']);e=t.nodes.new('ShaderNodeEmission');t.links.new(ao.outputs['Color'],e.inputs[0]);t.links.new(e.outputs[0],out.inputs['Surface'])
    sc.render.filepath=OUT+'albedo.png';bpy.ops.render.render(write_still=True)
    m=bpy.data.materials.new('n');m.use_nodes=True;t=m.node_tree;t.nodes.clear();g=t.nodes.new('ShaderNodeNewGeometry');v=t.nodes.new('ShaderNodeVectorTransform');v.vector_type='NORMAL';v.convert_from='WORLD';v.convert_to='CAMERA'
    a=t.nodes.new('ShaderNodeVectorMath');a.operation='MULTIPLY_ADD';a.inputs[1].default_value=(.5,.5,-.5);a.inputs[2].default_value=(.5,.5,.5);e=t.nodes.new('ShaderNodeEmission');o=t.nodes.new('ShaderNodeOutputMaterial')
    t.links.new(g.outputs['Normal'],v.inputs[0]);t.links.new(v.outputs[0],a.inputs[0]);t.links.new(a.outputs[0],e.inputs[0]);t.links.new(e.outputs[0],o.inputs[0])
    bpy.context.view_layer.material_override=m;sc.view_settings.view_transform='Raw';sc.cycles.samples=6;sc.render.filepath=OUT+'normal.png';bpy.ops.render.render(write_still=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
if not os.path.exists(OUT+'normal.png'): photograph()
# spread the leaf colour into the empty parts, so no pale edges show from far away
import numpy as np
def rd(p): i=bpy.data.images.load(p);i.colorspace_settings.name='Non-Color';return np.array(i.pixels[:],dtype=np.float32).reshape(N,N,4)
def wr(p,x,q=None):
    i=bpy.data.images.new('w',N,N,alpha=True);i.colorspace_settings.name='Non-Color';i.alpha_mode='CHANNEL_PACKED';i.pixels=x.astype(np.float32).ravel();i.filepath_raw=p;i.file_format='PNG';i.save()
def spread(x):
    a=x[...,3:];c=x[...,:3]*a;acc=c.copy();w=a.copy();L=[]
    while c.shape[0]>1: c=(c[::2,::2]+c[1::2,::2]+c[::2,1::2]+c[1::2,1::2])/4;a=(a[::2,::2]+a[1::2,::2]+a[::2,1::2]+a[1::2,1::2])/4;L.append((c,a))
    f=np.zeros_like(L[-1][0])
    for c,a in reversed(L):
        if f.shape!=c.shape: f=f.repeat(2,0).repeat(2,1)
        k=np.clip(a*4,0,1);f=f*(1-k)+c/np.maximum(a,1e-4)*k
    f=f.repeat(2,0).repeat(2,1);k=x[...,3:];return x[...,:3]*k+f*(1-k)
x=rd(OUT+'albedo.png');y=rd(OUT+'normal.png');print('P covered',[(round(float((x[r*1024:(r+1)*1024,q*1024:(q+1)*1024,3]>.4).mean()),3)) for r in(0,1) for q in(0,1)],'mean',x[x[...,3]>.9][:,:3].mean(0))
z=np.dstack([spread(x),x[...,3]]);wr(OUT+'fir_diff.png',z);n=np.dstack([spread(np.dstack([y[...,:3],y[...,3]])),np.ones((N,N))]);wr(OUT+'fir_nor.png',n)
print('P done')
