# Contact sheet: sheet.py -- <clip> <view side|front> <out dir>
import bpy,os,sys,math
from mathutils import Vector
R=os.path.expanduser('~/projects/axe-native/');clip,view,out=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.open_mainfile(filepath=R+'source/hero.blend');S=bpy.context.scene;C=S.collection;A=next(o for o in bpy.data.objects if o.type=='ARMATURE')
for t in A.animation_data.nla_tracks: t.mute=True
A.animation_data.action=bpy.data.actions[clip];n=int(A.animation_data.action.frame_range[1])
bpy.ops.mesh.primitive_plane_add(size=20);w=bpy.data.worlds.new('w');S.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.7,.75,.8,1)
l=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN'));l.data.energy=3;l.rotation_euler=(-.7,.4,0);C.objects.link(l);c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));C.objects.link(c);S.camera=c;c.data.lens=60
t=Vector((0,0,.85));c.location=t+(Vector((4.6,1.2,.2)) if view=='side' else Vector((1.0,4.7,.2)));c.rotation_euler=(t-c.location).to_track_quat('-Z','Y').to_euler()
S.render.engine='CYCLES';S.cycles.samples=10;S.cycles.use_denoising=False;S.render.resolution_x=300;S.render.resolution_y=320;S.render.use_persistent_data=True
low=[]
for i in range(6):
    S.frame_set(1+round(i*(n-1)/6));e=next(o for o in bpy.data.objects if o.name=='Body').evaluated_get(bpy.context.evaluated_depsgraph_get());low.append(round(min((e.matrix_world@v.co).z for v in e.data.vertices),3));S.render.filepath=f'{out}/{clip}_{i}.png';bpy.ops.render.render(write_still=True)
print('SHEET',clip,'lowest point per pose',low)
