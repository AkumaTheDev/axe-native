# The places to climb: an old stone fort sinking into the forest, and a wooden lookout, from the Poly Haven sets (CC0).
# blender.sh -b --python blender/fort.py. Everything .64 size, so the walls stand 5.4 m over his 1.2.
import bpy,os,math,shutil,random,subprocess
from mathutils import Matrix,Vector
R=os.path.expanduser('~/projects/axe-native/');PH=R+'source/ph/';G=R+'unity/Assets/Game/';S=.64;random.seed(6)
def load(n): bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=PH+n+'/'+n+'.gltf');return {o.name:o for o in bpy.data.objects if o.type=='MESH'}
def tris(o): o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def base(o):
    o.data=o.data.copy();o.data.transform(o.matrix_world);o.parent=None;o.matrix_world=Matrix();v=[x.co for x in o.data.vertices];c=[(min(a[i] for a in v)+max(a[i] for a in v))/2 for i in(0,1)];o.data.transform(Matrix.Translation((-c[0],-c[1],0)))
def put(o,x,y,turn=0,sink=0,flip=False):
    m=o.data.copy();m.transform(Matrix.Translation((x,y,-sink))@Matrix.Rotation(math.radians(turn),4,'Z'));n=bpy.data.objects.new('p',m);bpy.context.scene.collection.objects.link(n);made.append(n);return n
def join(name,obs,keys):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join();o=bpy.context.view_layer.objects.active;o.data.transform(Matrix.Scale(S,4));bpy.ops.object.select_all(action='DESELECT');o.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='MATERIAL');bpy.ops.object.mode_set(mode='OBJECT');out=[x for x in bpy.context.selected_objects]
    for x in out:
        k=next(v for q,v in keys.items() if q in x.data.materials[x.data.polygons[0].material_index].name);x.name=x.data.name=f'{name}__{k}'
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP')
    v=[p.co for x in out for p in x.data.vertices];print('P',name,sum(tris(x) for x in out),[round(min(p[i] for p in v),2) for i in range(3)],[round(max(p[i] for p in v),2) for i in range(3)],[x.name for x in out],flush=True)
def tex(n,part,key,size):
    d=PH+f'{n}/textures/{n}_{part}_'
    for a,b in(('diff','diff'),('nor_gl','nor'),('arm','rough')): subprocess.run(['ffmpeg','-v','error','-y','-i',d+a+'_2k.jpg','-vf',f'scale={size if a!="arm" else 512}:-1:flags=lanczos','-q:v','2',G+f'Textures/{key}_{b}.jpg'],check=True)
P=load('modular_fort_01');[base(o) for o in P.values()];p=lambda n:P['modular_fort_01_'+n];made=[]
for n,o in P.items(): v=[x.co for x in o.data.vertices];print('S',n[16:],[round(max(a[i] for a in v)*2,2) for i in(0,1)],flush=True)
if __name__=='__main__':
    # the fort: a round tower in one corner, walls round a yard, one side broken down low, a stair up to the walks
    L=14.82
    put(p('tower_round'),-13,13,0,1.2)
    put(p('wall_thin_straight_02'),-17.5,-2.6,0,.25);put(p('wall_thin_straight_01'),-17.5,-17.2,0,2.1)
    put(p('wall_thick_straight_02'),2.4,17.5,90,.3);put(p('wall_stairs_straight_01'),2.4,14.2,90,.3)
    put(p('wall_thin_gate_01'),2,-24.4,90,.2);put(p('wall_thin_straight_01'),-8.8,-24.4,90,3.2);put(p('wall_thin_straight_04'),9.4,-24.4,90,5.9)
    put(p('wall_thick_corner_01'),12.5,17,180,.6)
    put(p('wall_thin_straight_02'),17.5,4.5,180,1.4);put(p('wall_thin_straight_03'),17.5,-6.5,180,5.2);put(p('wall_thin_straight_04'),17.5,-19,180,6.6)
    # two long walls close together, to run from one to the other; steps of broken wall to jump up
    put(p('wall_thin_straight_01'),-6.4,-6,0,1.0);put(p('wall_thin_straight_01'),-1.4,-8,180,.5)
    put(p('wall_thick_end_01'),7,-4,90,6.2);put(p('wall_thick_end_02'),8.5,-9.5,0,5.0);put(p('wall_thick_end_01'),5,-14.5,180,3.4)
    for q in [o for o in bpy.data.objects if o not in made]: bpy.data.objects.remove(q)
    join('fort',made,{'_wall':'fort_wall','_trim':'fort_trim','_plaster':'fort_trim'});tex('modular_fort_01','wall','fort_wall',1024);tex('modular_fort_01','trim','fort_trim',1024)
    # the lookout: the pier's four lengths on their posts, thinned out, a lift of deck over the last
    P=load('modular_wooden_pier');made=[]
    for n,o in P.items():
        o.data=o.data.copy();o.data.transform(o.matrix_world);o.parent=None;o.matrix_world=Matrix()
        m=o.modifiers.new('d','DECIMATE');m.ratio=.30;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier='d')
    for k in range(1,5): put(P[f'modular_wooden_pier_section_0{k}'],0,-5.8,0,-.55)
    for q in [o for o in bpy.data.objects if o not in made]: bpy.data.objects.remove(q)
    join('lookout',made,{'_planks':'pier_planks','_poles':'pier_poles'});tex('modular_wooden_pier','planks','pier_planks',1024);tex('modular_wooden_pier','poles','pier_poles',1024)
    # a ladder of round poles, 3.6 m, its rungs .19 apart, facing -y
    bpy.ops.wm.read_factory_settings(use_empty=True);made=[]
    def pole(a,b,r,n=10):
        a,b=Vector(a),Vector(b);d=b-a;u=d.normalized().orthogonal().normalized();w=d.normalized().cross(u);V=[];F=[];U=[];K=max(1,int(d.length/.3))
        for k in range(K+1):
            for i in range(n+1): t=i/n*2*math.pi;q=r*(1+.09*math.sin(k*2.3+i*1.7+a.x*40+a.z*9));V.append(a+d*(k/K)+(u*math.cos(t)+w*math.sin(t))*q)
        for k in range(K):
            for i in range(n): o=k*(n+1)+i;F.append((o,o+1,o+n+2,o+n+1));U+=[(i/n*.25,k*.3),((i+1)/n*.25,k*.3),((i+1)/n*.25,k*.3+.3),(i/n*.25,k*.3+.3)]
        for e in(0,K): o=len(V);V.append(a+d*(e/K));F+=[(e*(n+1)+i,e*(n+1)+i+1,o)[::1 if e else -1] for i in range(n)];U+=[(.1,.1),(.12,.1),(.11,.12)]*n
        m=bpy.data.meshes.new('p');m.from_pydata(V,[],F);l=m.uv_layers.new(name='UVMap');[setattr(l.data[i],'uv',x) for i,x in enumerate(U)];m.shade_smooth();o=bpy.data.objects.new('p',m);bpy.context.scene.collection.objects.link(o);made.append(o)
    H=3.6
    for s in(-1,1): pole((s*.24,0,-.3),(s*.225,0,H+.32),.034)
    for k in range(int(H/.19)): pole((-.27,.0,.2+k*.19),(.27,.0,.2+k*.19+random.uniform(-.006,.006)),.018,8)
    S=1;m=bpy.data.materials.new('x_poles')
    for o in made: o.data.materials.append(m)
    join('ladder',made,{'_poles':'pier_poles'})
