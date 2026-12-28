import bpy,os,glob
from mathutils import Vector
R=os.path.expanduser('~/projects/axe-native/source/ph/')
for g in sorted(glob.glob(R+'*/*.gltf')):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=g)
    for o in bpy.data.objects:
        if o.type=='MESH':
            b=[o.matrix_world@Vector(c) for c in o.bound_box];print('A',os.path.basename(g)[:-5],o.name,len(o.data.polygons),'size',[round(max(p[i] for p in b)-min(p[i] for p in b),2) for i in range(3)],'min',[round(min(p[i] for p in b),2) for i in range(3)])
