# Our own characters for the mall's posters, on nothing: head and chest, and the whole figure.
#   blender.sh -b --factory-startup --python mall_people.py -- <model.glb> <out without ending> <samples>      -> <out>_bust.png, <out>_full.png
import bpy,sys,math,re
import numpy as np
from mathutils import Vector,Matrix
src,out,spp=sys.argv[sys.argv.index('--')+1:][:3];spp=int(spp)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=src);sc=bpy.context.scene;arm=next(o for o in sc.objects if o.type=='ARMATURE');B=arm.pose.bones
if arm.animation_data: arm.animation_data.action=None
for b in B: b.matrix_basis=Matrix()
def bone(*k):
    for w in k:
        for b in B:
            if re.sub(r'[^a-z]','',b.name.lower()).endswith(re.sub(r'[^a-z]','',w.lower())): return b
skin=[o for o in sc.objects if o.type=='MESH' and (o.find_armature() or o.parent is arm)]
for o in [o for o in sc.objects if o.type=='MESH' and o not in skin]: o.hide_render=True
bpy.context.view_layer.update();X=arm.matrix_world;at=lambda b,t=False:X@(b.tail if t else b.head)
def pts(o): e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=e.to_mesh();p=np.empty(len(m.vertices)*3,np.float32);m.vertices.foreach_get('co',p);e.to_mesh_clear();M=np.array(o.matrix_world);return p.reshape(-1,3)@M[:3,:3].T+M[:3,3]
V=np.concatenate([pts(o) for o in skin]);h=at(bone('head'));hf=next((b for b in B if b.name=='headfront'),None);ey=next((o for o in skin if 'EYES' in o.name.upper()),None);front=1 if (at(hf).y if hf else pts(ey)[:,1].mean())>h.y else -1
def swing(b,d,to):
    X_=X.to_3x3();q=(at(to)-at(b)).normalized().rotation_difference(d.normalized()).to_matrix().to_3x3();M=(X_.inverted()@q@X_@b.matrix.to_3x3()).to_4x4();M.translation=b.head;b.matrix=M;bpy.context.view_layer.update()
for s in('Left','Right'):
    u=bone(s+'Arm','upperarm'+s[0]);l=bone(s+'ForeArm','lowerarm'+s[0]);a=bone(s+'Hand','hand'+s[0]);k=1 if at(u).x>0 else -1;swing(u,Vector((k*.62,-front*.10,-1)),l);swing(l,Vector((-k*.55,front*.35,-.75)),a)
V=np.concatenate([pts(o) for o in skin]);top=V[:,2].max();low=V[:,2].min();H=top-h.z
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(1,.98,.96,1);w.node_tree.nodes['Background'].inputs[1].default_value=.8
for v,e,s in((Vector((.9,front,.9)),3.2,.3),(Vector((-1,-front*.8,.8)),2.6,.2)): l=bpy.data.lights.new('s','SUN');l.energy=e;l.angle=s;o=bpy.data.objects.new('s',l);o.rotation_euler=v.to_track_quat('Z','Y').to_euler();sc.collection.objects.link(o)
sc.render.engine='CYCLES';sc.cycles.samples=spp;sc.cycles.use_denoising=False;sc.cycles.max_bounces=3;sc.render.film_transparent=True;sc.view_settings.view_transform='Standard';sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA'
cd=bpy.data.cameras.new('c');cd.lens=70;cam=bpy.data.objects.new('c',cd);sc.collection.objects.link(cam);sc.camera=cam;cd.clip_start=.001;cd.clip_end=1e4
for name,aim,wide,rx,ry,side in(('bust',Vector((h.x,h.y,h.z+H*.30)),max(H*1.9,1.15*float(np.ptp(V[V[:,2]>h.z][:,0]))),900,900,.34),('full',Vector((h.x,h.y,(top+low)/2)),max((top-low)*1.06,float(np.ptp(V[:,0]))*1.1),700,900,-.30)):
    dist=wide/2/math.tan(cd.angle/2);cam.location=aim+Vector((side,front,.05)).normalized()*dist;cam.rotation_euler=(aim-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.resolution_x,sc.render.resolution_y=rx,ry;sc.render.filepath=f'{out}_{name}.png';bpy.ops.render.render(write_still=True)
print('P done')
