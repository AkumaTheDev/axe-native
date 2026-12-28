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
# clump of small forest plants
wipe();obs=[o for o in load('shrub_sorrel_01') if tris(o)<430]
for o in obs: center(o)
parts=[]
for i in range(26):
    s=random.choice(obs);o=bpy.data.objects.new('p',s.data.copy());a=random.uniform(0,6.28);r=.34*math.sqrt(random.random());o.data.transform(Matrix.Translation((r*math.cos(a),r*math.sin(a),0))@Matrix.Rotation(random.uniform(0,6.28),4,'Z')@Matrix.Scale(random.uniform(1.5,2.6),4));bpy.context.scene.collection.objects.link(o);parts.append(o)
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=parts[0];o.name='clump__shrub_sorrel_01';fbx('clump',[o]);tex('shrub_sorrel_01',leaf=True)
# young firs: keep some needles and make them bigger, so the tree stays full with far fewer triangles
def fir(src,out,keep_n,keep_b):
    wipe();obs=sorted(load('fir_sapling'),key=lambda o:o.name);o=obs[src];center(o);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='MATERIAL');bpy.ops.object.mode_set(mode='OBJECT');res=[]
    for p in [x for x in bpy.context.selected_objects]:
        k='fir_sapling_twigs' if 'twigs' in p.data.materials[p.data.polygons[0].material_index].name else 'fir_sapling_branches'
        if k.endswith('branches'): slim(p,keep_b)
        else:
            me=p.data;par=list(range(len(me.vertices)))
            def find(a):
                while par[a]!=a: par[a]=par[par[a]];a=par[a]
                return a
            for e in me.edges:
                a,b=find(e.vertices[0]),find(e.vertices[1])
                if a!=b: par[a]=b
            isl={}
            for q in me.polygons: isl.setdefault(find(q.vertices[0]),[]).append(q.index)
            tot=tris(p);ks=list(isl);random.shuffle(ks);n=len(ks);avg=tot/n;take=ks[:max(1,int(keep_n/avg))];grow=min(3.2,(n/len(take))**.42);vs=[];fs=[];uv=[];src_uv=me.uv_layers[0].data
            for r in take:
                idx={};pts=[]
                for pi in isl[r]:
                    f=[]
                    for l in me.polygons[pi].loop_indices:
                        v=me.loops[l].vertex_index
                        if v not in idx: idx[v]=len(vs)+len(pts);pts.append(me.vertices[v].co.copy())
                        f.append(idx[v]);uv.append(tuple(src_uv[l].uv))
                    fs.append(f)
                c=sum(pts,Vector())/len(pts);vs+=[c+(x-c)*grow for x in pts]
            nm=bpy.data.meshes.new('n');nm.from_pydata(vs,[],fs);u=nm.uv_layers.new()
            for i,x in enumerate(uv): u.data[i].uv=x
            print('EXP needles',n,'pieces avg',round(avg,1),'kept',len(take),'grow',round(grow,2));p.data=nm
            slim(p,keep_n)
        p.name=f'{out}__{k}';res.append(p)
    fbx(out,res)
fir(0,'fir_a',7000,1500);fir(1,'fir_b',6000,1200);fir(0,'fir_far',1300,250);tex('fir_sapling','fir_sapling_twigs',True);tex('fir_sapling','fir_sapling_branches')
# trunks: stump piece and falling piece
def ring(r,sd,z,sx,sy,H,n,k=1):
    t=z/H;rr=r*(1-.55*t)*(1+.9*math.exp(-max(z,0)*3.2))
    return [Vector((math.cos(a)*q+sx*t,math.sin(a)*q+sy*t,z)) for a in [i/n*math.tau for i in range(n)] for q in [rr*(1+.10*noise.noise(Vector((math.cos(a)*2,math.sin(a)*2,z*.8+sd)))+.16*math.exp(-max(z,0)*3)*math.sin(a*5+sd))]]
def tube(name,zs,cap_lo,cap_hi,r,sd,sx,sy,H=13,n=18):
    vs=[];fs=[];uv=[];rep=max(1,round(math.tau*r/1.1))
    for z in zs: p=ring(r,sd,z,sx,sy,H,n);vs+=p+[p[0]]
    m=n+1
    for j in range(len(zs)-1):
        for i in range(n): fs.append((j*m+i,j*m+i+1,(j+1)*m+i+1,(j+1)*m+i));uv+=[(i/n*rep,zs[j]/1.1),((i+1)/n*rep,zs[j]/1.1),((i+1)/n*rep,zs[j+1]/1.1),(i/n*rep,zs[j+1]/1.1)]
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);u=me.uv_layers.new()
    for i,x in enumerate(uv): u.data[i].uv=x
    for q in me.polygons: q.use_smooth=True
    o=bpy.data.objects.new(name+'__bark',me);bpy.context.scene.collection.objects.link(o);res=[o]
    for z,on,flip in((zs[0],cap_lo,1),(zs[-1],cap_hi,0)):
        if on:
            p=ring(r,sd,z,sx,sy,H,n);c=sum(p,Vector())/n;f=[(n,(i+1)%n,i) if flip else (n,i,(i+1)%n) for i in range(n)];m2=bpy.data.meshes.new(name+'cut');m2.from_pydata(p+[c],[],f);u=m2.uv_layers.new()
            for l in m2.loops: v=m2.vertices[l.vertex_index].co-c;u.data[l.index].uv=(.5+v.x/r*.32,.5+v.y/r*.32)
            q=bpy.data.objects.new(name+'_cut__wood',m2);bpy.context.scene.collection.objects.link(q);res.append(q)
    return res
wipe();CUT=.52
for i in range(4):
    r=(.27,.33,.38,.30)[i];sd=i*17.3;sx,sy=random.uniform(-.3,.3),random.uniform(-.3,.3)
    fbx(f'trunk{i}_base',tube(f'trunk{i}_base',[-.35,-.1,0,.1,.22,.36,CUT],0,1,r,sd,sx,sy));fbx(f'trunk{i}_top',tube(f'trunk{i}_top',[CUT,.7,.95,1.3,1.8,2.5,3.4,4.6,6.2,8.4,10.8,13],1,0,r,sd,sx,sy))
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
