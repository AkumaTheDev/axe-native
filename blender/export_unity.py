# Exports the hero and the forest pieces for the Unity game, thinned out for a phone. Every mesh is named thing__material.
import bpy,os,math,random,shutil,json,functools
from mathutils import Matrix,Vector,noise
print=functools.partial(print,flush=True)
R=os.path.expanduser('~/projects/axe-native/');PH=R+'source/ph/';G=R+'unity/Assets/Game/';M=G+'Models/';T=G+'Textures/';random.seed(5);mats={}
def wipe(): bpy.ops.wm.read_factory_settings(use_empty=True)
def tris(o): o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def fbx(name,obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=M+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP')
    print('EXP',name,[(o.name,tris(o)) for o in obs])
def load(n): bpy.ops.import_scene.gltf(filepath=f'{PH}{n}/{n}.gltf');return [o for o in bpy.data.objects if o.type=='MESH']
def center(o):
    o.data.transform(o.matrix_world);o.matrix_world=Matrix();v=[x.co for x in o.data.vertices];o.data.transform(Matrix.Translation((-(min(a.x for a in v)+max(a.x for a in v))/2,-(min(a.y for a in v)+max(a.y for a in v))/2,0)))
def slim(o,want):
    n=tris(o)
    if n>want:
        m=o.modifiers.new('d','DECIMATE');m.ratio=want/n;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier='d')
def tex(n,key=None,leaf=False):
    key=key or n;d=PH+n+'/textures/';fs=os.listdir(d);f=lambda *k:next((x for x in fs if x.startswith(key+'_') and any(q in x for q in k)),None);mats[key]={'leaf':leaf};al=f('_alpha','_opacity')
    if al and leaf: 
        import subprocess
        subprocess.run(['ffmpeg','-v','error','-y','-i',d+f('_diff'),'-i',d+al,'-filter_complex','[1]format=gray[a];[0]format=rgb24[b];[b][a]alphamerge',T+key+'_diff.png'],check=True)
    else: shutil.copy(d+f('_diff'),T+key+'_diff.jpg')
    shutil.copy(d+f('_nor_gl'),T+key+'_nor.jpg');r=f('_rough','_arm')
    if r and not leaf: shutil.copy(d+r,T+key+'_rough.jpg')
def single(n,want,pick=None,leaf=False,names=None):
    wipe();obs=load(n)
    for i,o in enumerate(sorted(obs,key=lambda o:o.name)):
        if pick and i not in pick: continue
        center(o);slim(o,want);nm=f'{n}_{i}';o.name=f'{nm}__{n}';o.data.name=o.name;fbx(nm,[o])
    tex(n,leaf=leaf)
single('boulder_01',5000);single('dead_tree_trunk',5000);single('rock_moss_set_01',3500,(0,3,4));single('rock_moss_set_02',2200,(0,1,3,4));single('fern_02',1400,None,True)
# trees and young firs: trees.py; grass, clumps, branches and the sky: plants.py; marker: gun.py; jetpack: jetpack.py; buttons and paint: art.py
for a,b in(('pine_bark','bark'),('forrest_ground_01','ground')):
    for k,q in(('Diffuse','diff'),('nor_gl','nor'),('Rough','rough')): shutil.copy(f'{PH}tex/{a}_{k}.jpg',f'{T}{b}_{q}.jpg')
    mats[b]={'leaf':False}
# hero with his four animations
bpy.ops.wm.open_mainfile(filepath=R+'source/hero_game.blend');A=next(o for o in bpy.data.objects if o.type=='ARMATURE')
for o,k in(('Body','body'),('HAIR','hair'),('MOUTH','mouth'),('SCHIZOEYES','eyes'),('AXE','axe')): bpy.data.objects[o].name='hero__'+k
for a in list(bpy.data.actions):
    if a.name not in('idle','walk','run','swing'): bpy.data.actions.remove(a)
A.animation_data.action=None
for t in A.animation_data.nla_tracks: t.mute=False
print('EXP actions',[(a.name,tuple(a.frame_range)) for a in bpy.data.actions]);bpy.ops.object.select_all(action='DESELECT')
for o in bpy.data.objects:
    if o==A or o.type=='MESH': o.select_set(True)
bpy.ops.export_scene.fbx(filepath=M+'hero.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=True,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=.2,mesh_smooth_type='OFF',path_mode='STRIP')
W='/tmp/claude-0/s/612053069051/scratchpad/w/'
for f,k in(('img0.png','mouth.png'),('img1.jpeg','hair.jpg'),('img2.png','body.png'),('img3.png','eyes.png')): shutil.copy(W+f,T+k)
for k,q in(('diff','diff'),('nor_gl','nor'),('arm','rough')): shutil.copy(f'{PH}wooden_axe_03/textures/wooden_axe_03_{k}_1k.jpg',f'{T}axe_{q}.jpg')
json.dump(mats,open(G+'materials.json','w'),indent=1);print('EXP done',mats)
