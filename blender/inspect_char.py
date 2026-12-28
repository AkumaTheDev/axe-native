import bpy,os
from mathutils import Vector
R=os.path.expanduser('~/projects/axe-native/')
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=R+'source/schizo.glb')
for o in bpy.data.objects:
    if o.type=='MESH': print('MESH',o.name,len(o.data.polygons),[m.name for m in o.data.materials],[round(v,2) for v in o.dimensions],o.parent and o.parent.name)
    if o.type=='ARMATURE': print('ARM',o.name,[b.name for b in o.data.bones])
for m in bpy.data.materials: print('MAT',m.name,m.blend_method,[(n.type,getattr(n,'image',None) and (n.image.name,tuple(n.image.size))) for n in m.node_tree.nodes])
ms=[o for o in bpy.data.objects if o.type=='MESH' and o.data.materials]
P=[o.matrix_world@Vector(c) for o in ms for c in o.bound_box]; lo=[min(p[i] for p in P) for i in range(3)];hi=[max(p[i] for p in P) for i in range(3)];print('BOUNDS',lo,hi)
s=bpy.context.scene;w=bpy.data.worlds.new('w');s.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.6,.65,.7,1)
l=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN'));l.data.energy=3;l.rotation_euler=(.8,.2,.5);s.collection.objects.link(l)
c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));s.collection.objects.link(c);s.camera=c
t=Vector((0,0,(lo[2]+hi[2])/2));c.location=t+Vector((1.2,-3.6,.3));c.rotation_euler=(t-c.location).to_track_quat('-Z','Y').to_euler()
s.render.engine='CYCLES';s.cycles.samples=16;s.cycles.use_denoising=False;s.render.resolution_x=480;s.render.resolution_y=480;s.render.filepath=R+'renders/char.png';bpy.ops.render.render(write_still=True)
