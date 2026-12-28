# The owner's dispensary (source/shop, read out of its own files by rsc.py) for the Unity game: every piece in its own place
# with its own textures, the light of its neon, spots and windows worked out once and kept in a picture, and its own solid shape.
import bpy,json,math,os,sys,struct,subprocess
from mathutils import Vector,Quaternion,Matrix
R='/root/projects/axe-native/';S=R+'source/shop/';G=R+'unity/Assets/Game/';d=json.load(open(S+'shop.json'));SIZE,SPP=int(sys.argv[-2]),int(sys.argv[-1]);FLOOR=-8.709;DOOR=Vector((-31.8,-14.5,FLOOR));K=.8
# the building stands 5 degrees off its own axes; straightened, its door at the middle, shrunk to suit him
FIT=Matrix.Scale(K,4)@Matrix.Rotation(math.radians(-5.06),4,'Z')@Matrix.Translation(-DOOR)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;M={};v=[];f=[];uv=[];nor=[];mi=[];ms=[]
GLASS=lambda t:'glass' in t or t=='shell_win';GLOW={'shell_neon':3.2,'shell_led':2,'shell_cookies2':1.2,'fridge_cj_sprunk_front2':1.2}
import hashlib
SAME={}
for q in sorted(os.listdir(S+'tex')): SAME.setdefault(hashlib.md5(open(S+'tex/'+q,'rb').read()).hexdigest(),q[:-4])
ONE={q[:-4]:SAME[hashlib.md5(open(S+'tex/'+q,'rb').read()).hexdigest()] for q in os.listdir(S+'tex')}
def mat(t):
    if t not in GLOW: t=ONE[t]
    if t in M: return M[t]
    m=M[t]=bpy.data.materials.new(t);m.use_nodes=True;n=m.node_tree;b=n.nodes['Principled BSDF'];i=n.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(S+'tex/'+t+'.png');n.links.new(i.outputs[0],b.inputs[0]);b.inputs['Roughness'].default_value=.8
    if t in GLOW: n.links.new(i.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=GLOW[t]
    if any(q in t for q in('shell_cookies','Logo','door_bud','plate3_c16')) and t!='shell_cookies2': n.links.new(i.outputs[1],b.inputs['Alpha'])
    ms.append(m);return m
def put(k,X):
    N=X.to_3x3().inverted().transposed()
    for g in d[k]:
        o=len(v);m=mat(g['tex']);j=ms.index(m);v.extend(X@Vector(p) for p in g['v']);W=[(N@Vector(p)).normalized() for p in g['n']]
        for a in range(0,len(g['idx']),3):
            t=g['idx'][a:a+3]
            if len({tuple(g['v'][x]) for x in t})<3: continue
            f.append([o+x for x in t]);uv.extend((g['uv'][x][0],1-g['uv'][x][1]) for x in t);nor.extend(W[x] for x in t);mi.append(j)
put('shell',FIT)
for k,p,q in d['place']: put(k,FIT@Matrix.Translation(p)@Quaternion((q[3],*q[:3])).inverted().to_matrix().to_4x4())
me=bpy.data.meshes.new('shop');me.from_pydata(v,[],f);a=me.uv_layers.new(name='UVMap');a.data.foreach_set('uv',[c for p in uv for c in p])
for m in ms: me.materials.append(m)
me.polygons.foreach_set('material_index',mi);me.normals_split_custom_set(nor);o=bpy.data.objects.new('shop',me);sc.collection.objects.link(o);bpy.context.view_layer.objects.active=o;o.select_set(True)
print('P tris',len(f),'materials',len(ms),'size',[round(x,2) for x in o.dimensions],flush=True)
L=me.uv_layers.new(name='Light');me.uv_layers.active=L;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=.0016,area_weight=0,scale_to_bounds=False);bpy.ops.object.mode_set(mode='OBJECT')
# light: the six lamps it came with, the spots' own places, the sky through the windows
for p in d['lights']:
    l=bpy.data.objects.new('l',bpy.data.lights.new('l','POINT'));l.data.energy=70;l.data.color=(.62,.70,1);l.data.shadow_soft_size=.5;l.location=FIT@Vector(p);sc.collection.objects.link(l)
for x in(-34,-29,-24,-19,-15):
    for y in(-19,-14,-9,-4):
        if x<-31 and y<-13: continue
        l=bpy.data.objects.new('s',bpy.data.lights.new('s','SPOT'));l.data.energy=260;l.data.color=(1,.93,.82);l.data.spot_size=2.2;l.data.spot_blend=1;l.data.shadow_soft_size=.2;l.location=FIT@Vector((x,y,-4.7));sc.collection.objects.link(l)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.62,.70,.74,1);w.node_tree.nodes['Background'].inputs[1].default_value=.9
im=bpy.data.images.new('light',SIZE,SIZE,float_buffer=True,alpha=False);im.colorspace_settings.name='Non-Color'
for m in ms:
    n=m.node_tree;i=n.nodes.new('ShaderNodeTexImage');i.image=im;u=n.nodes.new('ShaderNodeUVMap');u.uv_map='Light';n.links.new(u.outputs[0],i.inputs[0]);n.nodes.active=i
    for q in n.nodes:
        if q.type=='TEX_IMAGE' and q!=i: z=n.nodes.new('ShaderNodeUVMap');z.uv_map='UVMap';n.links.new(z.outputs[0],q.inputs[0])
    if GLASS(m.name): b=n.nodes['Principled BSDF'];[n.links.remove(x) for x in list(b.inputs['Alpha'].links)];b.inputs['Alpha'].default_value=.12
sc.render.engine='CYCLES';sc.cycles.samples=SPP;sc.cycles.use_denoising=False;sc.cycles.max_bounces=5;sc.cycles.diffuse_bounces=4;sc.cycles.sample_clamp_indirect=6;sc.cycles.transparent_max_bounces=6
import time;t=time.time();bpy.ops.object.bake(type='DIFFUSE',pass_filter={'DIRECT','INDIRECT'},margin=0,use_clear=True);print('P baked in',round(time.time()-t),'s',flush=True)
import numpy as np
P=np.empty(SIZE*SIZE*4,np.float32);im.pixels.foreach_get(P);P=P.reshape(SIZE,SIZE,4)[:,:,:3].copy();W='/tmp/claude-0/s/088478064063/scratchpad/zab/bake';os.makedirs(W,exist_ok=True)
full=P.sum(2)>0
def grow(P,full,n):
    P=P.copy();full=full.copy()
    for _ in range(n):
        s=np.zeros_like(P);c=np.zeros(full.shape,np.float32)
        for dy,dx in((0,1),(0,-1),(1,0),(-1,0),(1,1),(-1,-1),(1,-1),(-1,1)): r=np.roll(full,(dy,dx),(0,1));s+=np.roll(P,(dy,dx),(0,1))*r[...,None];c+=r
        e=~full&(c>0);P[e]=s[e]/c[e][:,None];full|=e
    return P
Q=grow(P,full,4)
for n,A in(('hdr',Q),('alb',np.ones_like(Q)*.8),('nrm',np.ones_like(Q)*(0,0,1))): open(f'{W}/{n}.pfm','wb').write(b'PF\n%d %d\n-1.0\n'%(SIZE,SIZE)+A.astype('<f4').tobytes())
e=subprocess.run(['python3',R+'blender/denoise.py',W],capture_output=True,text=True,env={k:q for k,q in os.environ.items() if not k.startswith(('PYTHON','LD_'))});print('P denoise',e.returncode,e.stderr[-300:],flush=True)
if e.returncode==0: Q=np.frombuffer(open(W+'/out.pfm','rb').read().split(b'\n',3)[3],'<f4').reshape(SIZE,SIZE,3)
Q=grow(np.where(full[...,None],Q,0),full,8);print('P light mean',Q[full].mean(0).round(2),'99%',np.percentile(Q[full],99).round(2))
# square root of the light over 4: fine steps in the dark, room for the bright
E=np.ones((SIZE,SIZE,4),np.float32);E[:,:,:3]=np.sqrt(np.clip(Q/4,0,1));z=bpy.data.images.new('out',SIZE,SIZE);z.colorspace_settings.name='Non-Color';z.pixels.foreach_set(E.ravel());z.filepath_raw=G+'Textures/shop_light.png';z.file_format='PNG';z.save()
# one mesh a material
me.uv_layers.active=me.uv_layers['UVMap'];bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.separate(type='MATERIAL');bpy.ops.object.mode_set(mode='OBJECT');obs=[x for x in bpy.data.objects if x.type=='MESH'];import shutil
for x in obs:
    t=x.data.materials[x.data.polygons[0].material_index].name.replace('-','_');x.name='shop__shop_'+t.lower();x.data.name=x.name
    s=t if os.path.exists(S+'tex/'+t+'.png') else t.replace('_Bite_','-Bite-').replace('Logo_Blue','Logo-Blue');shutil.copy(S+'tex/'+s+'.png',G+'Textures/shop_'+t.lower()+'.png')
for t in('shell_floor_n','shell_floor_s'): shutil.copy(S+'tex/'+t+'.png',G+'Textures/shop_'+t+'.png')
def fbx(n,L):
    bpy.ops.object.select_all(action='DESELECT')
    for x in L: x.select_set(True)
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+n+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP')
fbx('shop',obs);V=[];F=[]
for b in d['solid']: o0=len(V);V+=[FIT@Vector(p) for p in b['V']];F+=[[o0+x for x in t] for t in b['tri'] if len(set(t))==3]
q=bpy.data.meshes.new('shop_solid');q.from_pydata(V,[],F);q.validate();x=bpy.data.objects.new('shop_solid',q);sc.collection.objects.link(x);fbx('shop_solid',[x]);print('P solid',len(q.polygons),[round(i,2) for i in x.dimensions],'pieces',len(obs))
