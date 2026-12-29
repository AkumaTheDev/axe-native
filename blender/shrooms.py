# Glowing mushrooms in groups: slim bonnets made by formula, and three real ones, all CC-BY-4.0 (CREDITS.md): the fly agaric by Timothy Hsu,
# the blue oyster by Hialda Alpizar and the photographed shaggy parasol by Thomas Flynn. blender.sh -b --python blender/shrooms.py. The colour and the light are in Shroom.shader:
# uv: x round the cap, y from its middle to its rim; colour r: 0 stem, .5 gills, 1 cap; g: its own number; b: light held back; a: how far out it is
import bpy,math,os,random
from mathutils import Matrix,Vector
G=os.path.expanduser('~/projects/axe-native/unity/Assets/Game/')
def group(name,seed,many,spread,kind,n,k):
    random.seed(seed);V=[];F=[];U=[];C=[];spots=[]
    def ring(rows,M,col,own,wob,cap):
        o=len(V)
        for r,z,v in rows:
            for i in range(n+1):
                q=i/n*2*math.pi;e=1+wob*(math.sin(q*3+own*40)+.6*math.sin(q*5+own*70))*r/max(x[0] for x in rows);V.append(M@Vector((r*e*math.cos(q),r*e*math.sin(q),z)));C.append((col,own,.45+.55*min(1,abs(z)*0+.6),v));U.append((i/n,v))
        for j in range(len(rows)-1):
            for i in range(n): a=o+j*(n+1)+i;F.append((a,a+1,a+n+2,a+n+1))
    for m in range(many):
        for _ in range(40):
            d=spread*math.sqrt(random.random())*(0 if m==0 else 1);q=random.uniform(0,6.283);x,y=d*math.cos(q),d*math.sin(q)
            if all(math.hypot(x-a,y-b)>r for a,b,r in spots): break
        big=(1 if m==0 else random.uniform(.32,.8));own=random.random()
        if kind=='toad': h,rc,rs=.30*big,.125*big,.021*big+.004
        elif kind=='bell': h,rc,rs=.24*big+.04,.040*big+.012,.0055*big+.002
        else: h,rc,rs=.15*big+.03,.105*big,.022*big
        spots.append((x,y,rc*(1.25 if kind!='bell' else 1.5)));lean=Vector((x,y,0))*random.uniform(.25,.7)/max(spread,.01)*h+Vector((random.uniform(-.1,.1),random.uniform(-.1,.1),0))*h
        T=Matrix.Translation((x,y,0));o=len(V);S=k+2
        # the stem bends up to the light and is thicker at its foot
        for j in range(S+1):
            t=j/S;c=Vector((x,y,-.025))+Vector((lean.x*t*t,lean.y*t*t,(h+.025)*t));r=rs*(1.55-.75*t+.5*max(0,.18-t)*4+(.0 if kind!='funnel' else 2.2*max(0,t-.5)**2*4))
            for i in range(n//2+1): q=i/(n//2)*6.283;V.append(c+Vector((r*math.cos(q),r*math.sin(q),0)));C.append((0,own,.35+.65*t,t));U.append((i/(n//2),t))
        w=n//2+1
        for j in range(S):
            for i in range(n//2): a=o+j*w+i;F.append((a,a+1,a+w+1,a+w))
        up=Vector((lean.x*1.1,lean.y*1.1,h)).normalized();z=up;xx=z.orthogonal().normalized();M=Matrix((xx,z.cross(xx),z)).transposed().to_4x4();M.translation=Vector((x+lean.x,y+lean.y,h))
        K=k+4
        if kind=='toad': top=[(rc*math.sin(t*1.62)/math.sin(1.55),rc*.78*(math.cos(t*1.62)-.03)-(.10*rc*max(0,t-.85)*6),t) for t in [i/K for i in range(K+1)]];gill=[(rc*.985,rc*-.10,1),(rc*.8,rc*.05,.8),(rs*1.0,rc*.22,.15)]
        elif kind=='bell': top=[(rc*(t**.62)*(.86+.20*t),rc*2.0*(1-t**1.9)-rc*1.0,t) for t in [i/K for i in range(K+1)]];gill=[(rc*1.02,rc*-1.0,1),(rc*.8,rc*-.4,.7),(rs,rc*.55,.1)]
        else: top=[(rc*max(t,.02),rc*(.52*t**2.0-.18*t**7*1.4),t) for t in [i/K for i in range(K+1)]];gill=[(rc*1.0,rc*.24,1),(rc*.62,rc*.0,.6),(rs*1.5,rc*-.42,.1)]
        top[0]=(1e-4,top[0][1],0);ring(top[::-1],M,1,own,.045 if kind!='funnel' else .10,1);ring(gill,M,.5,own,.045 if kind!='funnel' else .10,0)
    bpy.ops.wm.read_factory_settings(use_empty=True);me=bpy.data.meshes.new(name+'__shroombell');me.from_pydata(V,[],F);l=me.uv_layers.new(name='UVMap');l.data.foreach_set('uv',[c for f in F for x in f for c in U[x]]);c=me.color_attributes.new('Col','BYTE_COLOR','POINT');c.data.foreach_set('color_srgb',[min(1,v) for q in C for v in q]);me.shade_smooth();o=bpy.data.objects.new(name+'__shroombell',me);bpy.context.scene.collection.objects.link(o);o.select_set(True)
    bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP',colors_type='LINEAR');me.calc_loop_triangles();print('P',name,len(me.loop_triangles),[round(x,2) for x in o.dimensions],flush=True)
for i,(kind,many,spread) in enumerate((('bell',13,.22),('bell',20,.38))): group(f'shroom_{i}',9+i,many,spread,kind,12,3)
import subprocess
D=os.path.expanduser('~/projects/axe-native/source/sf/')
def real(src,want,tall,upright=None):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=D+src+'.glb');obs=[o for o in bpy.data.objects if o.type=='MESH']
    if src=='parasol': obs=[o for o in obs if len(o.data.polygons)>5000]
    for o in obs: o.data=o.data.copy();o.data.transform(o.matrix_world);o.parent=None;o.matrix_world=Matrix()
    bpy.ops.object.select_all(action='DESELECT');[o.select_set(True) for o in obs];bpy.context.view_layer.objects.active=obs[0]
    if len(obs)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.remove_doubles(threshold=max(o.dimensions)*1e-5);bpy.ops.object.mode_set(mode='OBJECT')
    if src=='parasol':
        # only the grown mushroom, without the soil it was photographed on
        import bmesh;b=bmesh.new();b.from_mesh(o.data);zs=[p.co.z for p in b.verts];z0,h=min(zs),max(zs)-min(zs);top=[p.co for p in b.verts if p.co.z>z0+h*.75];cx,cy=[sum(p[i] for p in top)/len(top) for i in(0,1)];low=[p.co for p in b.verts if z0+h*.35<p.co.z<z0+h*.55];sx,sy=[sum(p[i] for p in low)/max(1,len(low)) for i in(0,1)]
        bmesh.ops.delete(b,geom=[p for p in b.verts if p.co.z<z0+h*.36 and math.hypot(p.co.x-sx,p.co.y-sy)>h*.17],context='VERTS');b.to_mesh(o.data);b.free()
    n=len(o.data.polygons);m=o.modifiers.new('d','DECIMATE');m.ratio=min(1,want/n);bpy.ops.object.modifier_apply(modifier='d')
    v=[p.co for p in o.data.vertices];lo=[min(p[i] for p in v) for i in range(3)];hi=[max(p[i] for p in v) for i in range(3)];k=tall/(hi[2]-lo[2]);foot=[p for p in v if p[2]<lo[2]+(hi[2]-lo[2])*.12];c=[sum(p[i] for p in foot)/len(foot) for i in(0,1)];o.data.transform(Matrix.Scale(k,4)@Matrix.Translation((-c[0],-c[1],-lo[2])));print('P',src,n,'->',len(o.data.polygons),[round((hi[i]-lo[i])*k,2) for i in range(3)],flush=True);return o
def cluster(name,key,o,seed,spots):
    random.seed(seed);out=[]
    for x,y,s,lean in spots: m=o.data.copy();m.transform(Matrix.Translation((x,y,-.02*s))@Matrix.Rotation(random.uniform(0,6.28),4,'Z')@Matrix.Rotation(lean,4,'X')@Matrix.Rotation(random.uniform(0,6.28),4,'Z')@Matrix.Diagonal((s*random.uniform(.92,1.08),s*random.uniform(.92,1.08),s,1)));q=bpy.data.objects.new('p',m);bpy.context.scene.collection.objects.link(q);out.append(q)
    bpy.data.objects.remove(o);bpy.ops.object.select_all(action='DESELECT');[q.select_set(True) for q in out];bpy.context.view_layer.objects.active=out[0]
    if len(out)>1: bpy.ops.object.join()
    q=bpy.context.view_layer.objects.active;q.data.shade_smooth();q.name=q.data.name=name+'__'+key;q.data.calc_loop_triangles();print('P',name,len(q.data.loop_triangles),[round(x,2) for x in q.dimensions],flush=True)
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP')
cluster('shroom_2','shroomagaric',real('agaric',1000,.30),3,((0,0,1,.06),(.20,.06,.62,.2),(-.13,.17,.5,.15),(.05,-.2,.38,.25)))
cluster('shroom_3','shroomoyster',real('oyster',3600,.34),4,((0,0,1,0),))
cluster('shroom_4','shroomparasol',real('parasol',1700,.26),5,((0,0,1,.05),(.24,.1,.7,.12)))
def pics(f,key):
    import json,struct
    b=open(D+f+'.glb','rb').read();n=struct.unpack('<I',b[12:16])[0];g=json.loads(b[20:20+n]);m=[x for x in g['materials'] if 'baseColorFactor' not in x.get('pbrMetallicRoughness',{})][0];at=lambda t:g['bufferViews'][g['images'][g['textures'][t]['source']]['bufferView']]
    for t,x in((m['pbrMetallicRoughness']['baseColorTexture']['index'],'diff'),(m.get('normalTexture',{}).get('index'),'nor')):
        if t is None: continue
        v=at(t);s=28+n+v.get('byteOffset',0);open(D+'pic','wb').write(b[s:s+v['byteLength']]);subprocess.run(['ffmpeg','-v','error','-y','-i',D+'pic','-pix_fmt','yuvj444p','-q:v','2',G+f'Textures/{key}_{x}.jpg'],check=True)
for f,k in(('agaric','shroomagaric'),('oyster','shroomoyster'),('parasol','shroomparasol')): pics(f,k)
