# The dispensary's house number, 2027, in place of the one it came with: the same letters (Helvetica's figures; Liberation Sans has them, OFL),
# the same height, depth and places on its two walls. Numbers of the old pieces: what shop.fbx has there.
import bpy,math
from mathutils import Vector,Matrix
G='/root/projects/axe-native/unity/Assets/Game/Models/shop_number.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;font=bpy.data.fonts.load('/usr/share/fonts/liberation/LiberationSans-Regular.ttf')
def glyph(t):
    c=bpy.data.curves.new('t','FONT');c.font=font;c.body=t;c.size=1;c.resolution_u=5;c.extrude=.5;o=bpy.data.objects.new('t',c);sc.collection.objects.link(o);bpy.context.view_layer.update()
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()));bpy.data.objects.remove(o);return me
Z=glyph('0');lo=[min(v.co[i] for v in Z.vertices) for i in(0,1)];hi=[max(v.co[i] for v in Z.vertices) for i in(0,1)];ADV=.556
# the old 8 and 0: their boxes (x,y,z) from shop.fbx; the figures run from the one to the other
WALLS=[(((-5.161,4.701,4.838),(-5.032,5.142,5.518)),((-5.435,3.174,4.837),(-5.307,3.61,5.518))),(((1.299,-5.987,5.052),(1.651,-5.878,5.59)),((2.511,-6.205,5.05),(2.856,-6.096,5.591)))]
V=[];F=[]
for a,b in WALLS:
    mid=lambda q:(Vector(q[0])+Vector(q[1]))/2
    A,B=mid(a),mid(b);right=(B-A);right.z=0;far=right.length;right.normalize();up=Vector((0,0,1));out=right.cross(up);H=b[1][2]-b[0][2];K=H/(hi[1]-lo[1])
    # how deep they are: what is left of the box once the width along the wall is taken off
    wide=(hi[0]-lo[0])*K;thin=min(range(2),key=lambda i:b[1][i]-b[0][i]);deep=max(.03,(b[1][thin]-b[0][thin]-wide*abs(right[thin]))/max(abs(out[thin]),.1));print('NUM wall',[round(c,3) for c in right],'apart',round(far/3,3),'of',round(ADV*K,3),'deep',round(deep,3),'out',[round(c,2) for c in out])
    step=far/3;cell=(lo[0]+hi[0])/2*K
    for i,t in enumerate('2027'):
        me=glyph(t);n=len(V);at=B+right*((i-3)*step-cell);at.z=b[0][2]-lo[1]*K
        for v in me.vertices: V.append(at+right*(v.co.x*K)+up*(v.co.y*K)+out*(v.co.z*deep))
        for p in me.polygons: F.append([n+k for k in p.vertices])
me=bpy.data.meshes.new('number__shop_out_black');me.from_pydata(V,[],F);import bmesh
b=bmesh.new();b.from_mesh(me);bmesh.ops.remove_doubles(b,verts=b.verts,dist=.0005);bmesh.ops.dissolve_limit(b,angle_limit=.02,verts=b.verts,edges=b.edges);bmesh.ops.recalc_face_normals(b,faces=b.faces);bmesh.ops.triangulate(b,faces=b.faces);b.to_mesh(me);b.free()
me.set_sharp_from_angle(angle=math.radians(35));me.materials.append(bpy.data.materials.new('out_black'))
for n,uv in(('UVMap',(.5,.5)),('Light',(0,0))): me.uv_layers.new(name=n).data.foreach_set('uv',list(uv)*len(me.loops))
me.color_attributes.new(name='Lit',type='FLOAT_COLOR',domain='CORNER').data.foreach_set('color',[.054,.066,.078,1]*len(me.loops))
for p in me.polygons: p.use_smooth=True
o=bpy.data.objects.new('number__shop_out_black',me);sc.collection.objects.link(o);o.select_set(True);bpy.context.view_layer.objects.active=o
bpy.ops.export_scene.fbx(filepath=G,use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',colors_type='LINEAR',path_mode='STRIP');print('NUM tris',len(me.polygons))
# seen beside the shop's own walls
import sys
bpy.ops.import_scene.fbx(filepath=G.replace('shop_number','shop'));old=bpy.data.objects['shop__shop_out_black'];q=old.data;W=old.matrix_world;b=bmesh.new();b.from_mesh(q);bmesh.ops.delete(b,geom=[f for f in b.faces if all((W@v.co).z>4.8 for v in f.verts)],context='FACES');b.to_mesh(q);b.free()
cols=dict(out_blue=(.02,.25,.8),out_white=(.8,.8,.8),out_black=(.01,.01,.012),out_neon=(.3,.8,.9))
for m in bpy.data.materials:
    m.use_nodes=True;s=next((x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None)
    if s: [m.node_tree.links.remove(l) for l in list(s.inputs[0].links)];s.inputs[0].default_value=(*next((c for k,c in cols.items() if m.name.startswith(k)),(.4,.4,.42)),1)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[1].default_value=1
sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN'));sun.data.energy=3;sun.rotation_euler=(.8,0,-.9);sc.collection.objects.link(sun)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(c);sc.camera=c;sc.render.engine='CYCLES';sc.cycles.samples=10;sc.cycles.use_denoising=False;sc.cycles.max_bounces=1;sc.render.resolution_x,sc.render.resolution_y=700,420;sc.render.image_settings.file_format='JPEG'
for i,(a,z) in enumerate((((-15,3.0,4),(-5.2,4.2,4.9)),((1.0,-15.5,4),(2.1,-6,4.9)))): c.location=a;c.rotation_euler=(Vector(z)-Vector(a)).to_track_quat('-Z','Y').to_euler();c.data.lens=50;sc.render.filepath=sys.argv[-1]+f'/num{i}.jpg';bpy.ops.render.render(write_still=True)
