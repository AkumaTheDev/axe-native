# Ground cover for the game: grass patches, sorrel clumps and dry fallen branches from the Poly Haven models, and the misty sky picture.
import bpy,os,math,random,shutil,subprocess
from mathutils import Matrix
R=os.path.expanduser('~/projects/axe-native/');PH=R+'source/ph/';G=R+'unity/Assets/Game/';random.seed(4)
def tris(o): o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def load(n): bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=PH+n+'/'+n+'.gltf');return sorted([o for o in bpy.data.objects if o.type=='MESH'],key=lambda o:o.name)
def flat(o):
    o.data.transform(o.matrix_world);o.parent=None;o.matrix_world=Matrix();v=[x.co for x in o.data.vertices];o.data.transform(Matrix.Translation((-(min(a.x for a in v)+max(a.x for a in v))/2,-(min(a.y for a in v)+max(a.y for a in v))/2,-max(min(a.z for a in v),-.03))))
def slim(o,want):
    n=tris(o)
    if n>want: m=o.modifiers.new('d','DECIMATE');m.ratio=want/n;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier='d')
def out(name,o,mat):
    o.name=f'{name}__{mat}';o.data.name=o.name;bpy.ops.object.select_all(action='DESELECT');o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP');print('P',name,tris(o),[round(x,2) for x in o.dimensions])
def patch(pick,n,r,s):
    ps=[]
    for i in range(n):
        o=bpy.data.objects.new('p',random.choice(pick).data.copy());a=random.uniform(0,6.283);d=r*math.sqrt(random.random());o.data.transform(Matrix.Translation((d*math.cos(a),d*math.sin(a),-.004))@Matrix.Rotation(random.uniform(0,6.283),4,'Z')@Matrix.Rotation(random.uniform(-.2,.2),4,'X')@Matrix.Scale(random.uniform(*s),4));bpy.context.scene.collection.objects.link(o);ps.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in ps: o.select_set(True)
    bpy.context.view_layer.objects.active=ps[0];bpy.ops.object.join();return ps[0]
obs=load('grass_medium_01');[flat(o) for o in obs];by=lambda *k:[o for o in obs if any(x in o.name for x in k)]
done={}
def slimmed(o,n):
    if o.name not in done: slim(o,n);done[o.name]=1
    return o
def joined(i):
    a=patch([slimmed(o,170) for o in by('tall')],(2,2,3)[i],.26,(.75,1.25));b=patch([slimmed(o,130) for o in by('tiny')],(3,4,2)[i],.34,(1.0,1.7));bpy.ops.object.select_all(action='DESELECT');a.select_set(True);b.select_set(True);bpy.context.view_layer.objects.active=a;bpy.ops.object.join();out(f'grass_{i}',a,'grass_medium_01')
for i in range(3): joined(i)
obs=load('shrub_sorrel_01');obs=[o for o in obs if tris(o)<430];[(flat(o),slim(o,120)) for o in obs]
for i in range(2): out(f'clump_{i}',patch(obs,11,.33,(1.5,2.6)),'shrub_sorrel_01')
for i,o in enumerate(load('dry_branches_medium_01')): flat(o);slim(o,900);out(f'dry_{i}',o,'dry_branches_medium_01')
def tex(n,leaf):
    d=PH+n+'/textures/'+n
    if leaf: subprocess.run(['ffmpeg','-v','error','-y','-i',d+'_diff_1k.jpg','-i',d+'_alpha_1k.png','-filter_complex','[1]format=gray[a];[0]format=rgb24[b];[b][a]alphamerge',G+f'Textures/{n}_diff.png'],check=True)
    else: shutil.copy(d+'_diff_1k.jpg',G+f'Textures/{n}_diff.jpg');shutil.copy(d+'_arm_1k.jpg',G+f'Textures/{n}_rough.jpg')
    shutil.copy(d+'_nor_gl_1k.jpg',G+f'Textures/{n}_nor.jpg')
tex('grass_medium_01',True);tex('dry_branches_medium_01',False)
for a,b in(('Diffuse','diff'),('nor_gl','nor')): shutil.copy(PH+f'tex/brown_mud_leaves_01_{a}.jpg',G+f'Textures/litter_{b}.jpg')
# sky: the misty pine forest photograph, small and soft
import numpy as np
for n in('misty_pines',):
    i=bpy.data.images.load(PH+f'hdri/{n}.hdr');i.scale(1024,512);x=np.array(i.pixels[:],dtype=np.float32).reshape(512,1024,4)[...,:3];e=np.median(x[300:420].mean(-1));y=x/e*.62
    print('P sky',n,'horizon',(y[262:300].reshape(-1,3).mean(0)).round(2),'up',(y[420:].reshape(-1,3).mean(0)).round(2))
    y=np.clip(y,0,4);y=y/(1+y*.18);y=np.where(y<.0031308,y*12.92,1.055*np.clip(y,1e-6,None)**(1/2.4)-.055);o=bpy.data.images.new('o',1024,512);o.colorspace_settings.name='Non-Color';o.pixels=np.dstack([np.clip(y,0,1),np.ones((512,1024))]).astype(np.float32).ravel();o.filepath_raw=G+'Textures/sky.png';o.file_format='PNG';o.save()
