# The owner's dispensary (source/shop, read out of its own files by rsc.py) for the Unity game: every piece in its own place
# with its own textures, the light of its neon, spots and windows worked out once and its own solid shape. The light of what is large is
# kept in a picture; what is small (packs, plates, the counters' triangles) would get no point of it, and carries its light in its corners.
import bpy,json,math,os,sys,struct,subprocess
from mathutils import Vector,Quaternion,Matrix
R='/root/projects/axe-native/';S=R+'source/shop/';G=R+'unity/Assets/Game/';d=json.load(open(S+'shop.json'));SIZE,SPP=int(sys.argv[-2]),int(sys.argv[-1]);FLOOR=-8.709;DOOR=Vector((-31.8,-14.5,FLOOR));K=.8
# the building stands 5 degrees off its own axes; straightened, its door at the middle, shrunk to suit him
FIT=Matrix.Scale(K,4)@Matrix.Rotation(math.radians(-5.06),4,'Z')@Matrix.Translation(-DOOR)
bpy.ops.wm.read_factory_settings(use_empty=True);sys.path.insert(0,R+'blender');import shop_out;shop_out.textures(S);SOLID=[];sc=bpy.context.scene;M={};v=[];f=[];uv=[];nor=[];mi=[];ms=[]
GLASS=lambda t:'glass' in t or t=='shell_win';GLOW={'shell_neon':3.2,'shell_led':2,'shell_cookies2':1.2,'fridge_cj_sprunk_front2':1.2,'out_neon':4}
import hashlib
SAME={}
for q in sorted(os.listdir(S+'tex')): SAME.setdefault(hashlib.md5(open(S+'tex/'+q,'rb').read()).hexdigest(),q[:-4])
ONE={q[:-4]:SAME[hashlib.md5(open(S+'tex/'+q,'rb').read()).hexdigest()] for q in os.listdir(S+'tex')}
def mat(t):
    if t not in GLOW and not t.startswith('side_'): t=ONE[t]
    if t in M: return M[t]
    m=M[t]=bpy.data.materials.new(t);m.use_nodes=True;n=m.node_tree;b=n.nodes['Principled BSDF'];i=n.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(S+'tex/'+t+'.png');n.links.new(i.outputs[0],b.inputs[0]);b.inputs['Roughness'].default_value=.8
    if t in GLOW: n.links.new(i.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=GLOW[t]
    if any(q in t for q in('shell_cookies','Logo','door_bud','plate3_c16','out_neon')) and t!='shell_cookies2': n.links.new(i.outputs[1],b.inputs['Alpha'])
    ms.append(m);return m
def put(k,X):
    N=X.to_3x3().inverted().transposed()
    for g in d[k] if isinstance(k,str) else k:
        # triangles that share a corner and a face stay together, or each is lit for itself and its edges show
        m=mat(g['tex']);j=ms.index(m);W=[(N@Vector(p)).normalized() for p in g['n']];same={};at=[]
        for p,n in zip(g['v'],W):
            q=X@Vector(p);key=(*[round(c*1000) for c in q],*[round(c*4) for c in n])
            if key not in same: same[key]=len(v);v.append(q)
            at.append(same[key])
        for a in range(0,len(g['idx']),3):
            t=g['idx'][a:a+3]
            if len({tuple(g['v'][x]) for x in t})<3: continue
            if len({at[x] for x in t})<3: continue
            f.append([at[x] for x in t]);uv.extend((g['uv'][x][0],1-g['uv'][x][1]) for x in t);nor.extend(W[x] for x in t);mi.append(j)
# the ceiling came out beyond the back wall
U=Matrix.Rotation(math.radians(10.12),4,'Z')@FIT;Ui=U.inverted()
for g in d['shell']:
    for i,p in enumerate(g['v']):
        q=U@Vector(p)
        if q.y>17: q.y=17;g['v'][i]=tuple(Ui@q)
# what shop_out.inside() builds new is left out here, and with it the stray triangles and sheets lying twice
def pieces(g):
    Y=[U@Vector(p) for p in g['v']];key=[tuple(round(c*250) for c in p) for p in Y];L={};P={}
    def r(k):
        while L.setdefault(k,k)!=k: k=L[k]
        return k
    T=[g['idx'][a:a+3] for a in range(0,len(g['idx']),3)]
    for t in T: L[r(key[t[0]])]=r(key[t[1]]);L[r(key[t[1]])]=r(key[t[2]])
    for t in T: P.setdefault(r(key[t[0]]),[]).append(t)
    for q in P.values(): p=[Y[i] for t in q for i in t];yield q,[min(c[i] for c in p) for i in range(3)],[max(c[i] for c in p) for i in range(3)]
gone=0
for g in d['shell']:
    t=g['tex'];keep=[]
    for q,l,h in pieces(g):
        n=len(q);out=t in('shell_win','shell_t1','shell_t2','shell_t3','shell_km_v_offtable') or t=='shell_metal' or t=='shell_neon' and l[2]>.69 and h[2]<.76 and h[1]<14.2
        if t=='shell_wall': out=n==115 or n==12 and h[2]>5.9 or l[2]>3.92 and h[2]<3.94 or n<3 and h[2]-l[2]<3.5 and l[1]<1 or n==6 and h[2]<.41 and h[1]<2 or l[0]>7.3 and h[0]<7.5 and h[1]<-5.4
        if t=='shell_cookies' and l[1]>12 and h[1]<12.2 and h[2]<.8:
            for i in {i for a in q for i in a}: p=U@Vector(g['v'][i]);p.y+=.015;g['v'][i]=tuple(Ui@p)
        if out: gone+=n
        else: keep+=[i for a in q for i in a]
    g['idx']=keep
print('P left out',gone)
put('shell',FIT)
inner,firm,panes=shop_out.inside();put(inner,shop_out.fit(-10.12))
outside=shop_out.build();put(outside,shop_out.fit(-10.12))
# the sign is its neon alone (the thick black letters over it filled their own holes from below); the house numbers thinned out
for g in json.load(open(S+'sign.json')):
    if g['tex']=='black':
        q=bpy.data.meshes.new('l');Y=[U@Vector(p) for p in g['v']];q.from_pydata(Y,[],[t for t in (g['idx'][a:a+3] for a in range(0,len(g['idx']),3)) if all(Y[i].x<-5.6 or Y[i].z>5.02 for i in t)]);x=bpy.data.objects.new('l',q);sc.collection.objects.link(x);bpy.context.view_layer.objects.active=x;x.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.delete_loose();bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.remove_doubles(threshold=.0004);bpy.ops.object.mode_set(mode='OBJECT');z=x.modifiers.new('d','DECIMATE');z.ratio=.22;bpy.ops.object.modifier_apply(modifier='d')
        P=[(x.data.vertices[i].co.copy(),f.normal.copy()) for f in x.data.polygons for i in f.vertices];print('P letters',len(g['idx'])//3,'to',len(P)//3);bpy.data.objects.remove(x);g=dict(tex='out_black',uv=[(.5,.5)]*len(P),idx=list(range(len(P))))
    else:
        P=[(U@Vector(p),Vector()) for p in g['v']];g=dict(tex='out_neon',uv=g['uv'],idx=g['idx'])
        for a in range(0,len(g['idx']),3):
            t=g['idx'][a:a+3];n=(P[t[1]][0]-P[t[0]][0]).cross(P[t[2]][0]-P[t[0]][0])
            for i in t: P[i][1].__iadd__(n)
    # the big one over the canopy's edge, the small one and the numbers a little off their walls
    if not P: continue
    if g['tex']=='out_black': P=[(Vector((-5.855+(p.x+5.69)*.5,p.y,p.z)) if p.x<-5.6 else Vector((p.x,-5.555+(p.y+5.39)*.6,p.z)),n) for p,n in P]
    g['v']=[];g['n']=[]
    for p,n in P: off=Vector() if g['tex']=='out_black' else Vector((-.05,-.05,0)) if p.z>3.5 and p.z<5.02 and p.x>-5.5 and p.x<-2.6 else Vector((-.06,-.06,0)) if p.z<3.5 else Vector((0,0,0));g['v'].append(tuple(p+off));g['n'].append(tuple(n.normalized() if n.length else (0,0,1)))
    put([g],shop_out.fit(-10.12))
# the doors hang on posts of their own: as they came, they stood free of the pillars and swung through them
for at,second,long in(((-.35,.72),False,1.048),((.70,-.38),True,1.032)): put(shop_out.leaf(d['door'],at,second,long),shop_out.fit(-10.12))
for k,p,q in d['place']:
    if k!='door': put(k,FIT@Matrix.Translation(p)@Quaternion((q[3],*q[:3])).inverted().to_matrix().to_4x4())
me=bpy.data.meshes.new('shop');me.from_pydata(v,[],f);a=me.uv_layers.new(name='UVMap');a.data.foreach_set('uv',[c for p in uv for c in p])
for m in ms: me.materials.append(m)
me.polygons.foreach_set('material_index',mi);me.normals_split_custom_set(nor);o=bpy.data.objects.new('shop',me);sc.collection.objects.link(o);bpy.context.view_layer.objects.active=o;o.select_set(True)
print('P tris',len(f),'materials',len(ms),'size',[round(x,2) for x in o.dimensions],flush=True)
area=[p.area for p in me.polygons];small=[i for i,x in enumerate(area) if x<.02];tiny=set(small);print('P small',len(small),flush=True)
L=me.uv_layers.new(name='Light');me.uv_layers.active=L;L.data.foreach_set('uv',[0]*(len(me.loops)*2));me.polygons.foreach_set('select',[i not in tiny for i in range(len(me.polygons))]);
bpy.context.tool_settings.mesh_select_mode=(False,False,True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=.0016,area_weight=0,scale_to_bounds=False);bpy.ops.object.mode_set(mode='OBJECT')
# a corner of a second picture for each small triangle
CELL=7;WIDE=math.ceil(math.sqrt(len(small)));SM=WIDE*CELL;K=me.uv_layers.new(name='Small');K.data.foreach_set('uv',[0]*(len(me.loops)*2))
for j,i in enumerate(small):
    x,y=j%WIDE*CELL,j//WIDE*CELL
    for l,(u,w) in zip(me.polygons[i].loop_indices,((0,0),(CELL-1,0),(0,CELL-1))): K.data[l].uv=((x+u+.02)/SM,(y+w+.02)/SM)
# light: the six lamps it came with, the spots' own places, the sky through the windows
for p in d['lights']:
    l=bpy.data.objects.new('l',bpy.data.lights.new('l','POINT'));l.data.energy=70;l.data.color=(.62,.70,1);l.data.shadow_soft_size=.5;l.location=FIT@Vector(p);sc.collection.objects.link(l)
for x in(-34,-29,-24,-19,-15):
    for y in(-19,-14,-9,-4):
        if x<-31 and y<-13: continue
        l=bpy.data.objects.new('s',bpy.data.lights.new('s','SPOT'));l.data.energy=260;l.data.color=(1,.93,.82);l.data.spot_size=2.2;l.data.spot_blend=1;l.data.shadow_soft_size=.2;l.location=FIT@Vector((x,y,-4.7));sc.collection.objects.link(l)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.62,.70,.74,1);w.node_tree.nodes['Background'].inputs[1].default_value=.9
im=bpy.data.images.new('light',SIZE,SIZE,float_buffer=True,alpha=False);im.colorspace_settings.name='Non-Color'
ims=bpy.data.images.new('small',SM,SM,float_buffer=True,alpha=False);ims.colorspace_settings.name='Non-Color';SPOT=[]
for m in ms:
    n=m.node_tree;i=n.nodes.new('ShaderNodeTexImage');i.image=im;SPOT.append(i);u=n.nodes.new('ShaderNodeUVMap');u.uv_map='Light';n.links.new(u.outputs[0],i.inputs[0]);n.nodes.active=i
    for q in n.nodes:
        if q.type=='TEX_IMAGE' and q!=i: z=n.nodes.new('ShaderNodeUVMap');z.uv_map='UVMap';n.links.new(z.outputs[0],q.inputs[0])
    if GLASS(m.name): b=n.nodes['Principled BSDF'];[n.links.remove(x) for x in list(b.inputs['Alpha'].links)];b.inputs['Alpha'].default_value=.12
sc.render.engine='CYCLES';sc.cycles.samples=SPP;sc.cycles.use_denoising=False;sc.cycles.max_bounces=5;sc.cycles.diffuse_bounces=4;sc.cycles.sample_clamp_indirect=6;sc.cycles.transparent_max_bounces=6
import time;t=time.time();me.uv_layers.active=L;bpy.ops.object.bake(type='DIFFUSE',pass_filter={'DIRECT','INDIRECT'},margin=0,use_clear=True,uv_layer='Light')
for i in SPOT: i.image=ims
me.uv_layers.active=K;bpy.ops.object.bake(type='DIFFUSE',pass_filter={'DIRECT','INDIRECT'},margin=0,use_clear=True,uv_layer='Small');print('P baked in',round(time.time()-t),'s',flush=True)
import numpy as np
P=np.empty(SIZE*SIZE*4,np.float32);im.pixels.foreach_get(P);P=P.reshape(SIZE,SIZE,4)[:,:,:3].copy();W='/tmp/claude-0/s/088478064063/scratchpad/zab/bake';os.makedirs(W,exist_ok=True)
# where one thing stands inside another no light comes: such spots take the light beside them, or it would smear out dark
full=P.max(2)>.012;beside=sum(np.roll(full,(a,b),(0,1)).astype(int) for a in(-1,0,1) for b in(-1,0,1));full&=beside>2
def grow(P,full,n):
    P=P.copy();full=full.copy()
    for _ in range(n):
        s=np.zeros_like(P);c=np.zeros(full.shape,np.float32)
        for dy,dx in((0,1),(0,-1),(1,0),(-1,0),(1,1),(-1,-1),(1,-1),(-1,1)): r=np.roll(full,(dy,dx),(0,1));s+=np.roll(P,(dy,dx),(0,1))*r[...,None];c+=r
        e=~full&(c>0);P[e]=s[e]/c[e][:,None];full|=e
    return P,full
Q,full=grow(np.where(full[...,None],P,0),full,14)
for n,A in(('hdr',Q),('alb',np.ones_like(Q)*.8),('nrm',np.ones_like(Q)*(0,0,1))): open(f'{W}/{n}.pfm','wb').write(b'PF\n%d %d\n-1.0\n'%(SIZE,SIZE)+A.astype('<f4').tobytes())
e=subprocess.run(['python3',R+'blender/denoise.py',W],capture_output=True,text=True,env={k:q for k,q in os.environ.items() if not k.startswith(('PYTHON','LD_'))});print('P denoise',e.returncode,e.stderr[-300:],flush=True)
if e.returncode==0: Q=np.frombuffer(open(W+'/out.pfm','rb').read().split(b'\n',3)[3],'<f4').reshape(SIZE,SIZE,3)
Q,_=grow(np.where(full[...,None],Q,0),full,8);print('P light mean',Q[full].mean(0).round(2),'99%',np.percentile(Q[full],99).round(2))
# square root of the light over 4: fine steps in the dark, room for the bright
E=np.ones((SIZE,SIZE,4),np.float32);E[:,:,:3]=np.sqrt(np.clip(Q/4,0,1));z=bpy.data.images.new('out',SIZE,SIZE);z.colorspace_settings.name='Non-Color';z.pixels.foreach_set(E.ravel());z.filepath_raw=G+'Textures/shop_light.png';z.file_format='PNG';z.save()
# the small ones: a plane laid through each one's points gives its three corners, evened out where they meet
P=np.empty(SM*SM*4,np.float32);ims.pixels.foreach_get(P);P=P.reshape(SM,SM,4)[:,:,:3];pt=[(x,y) for y in range(CELL) for x in range(CELL) if x+y<=CELL-2];n=len(small);J=np.arange(n);X,Y=J%WIDE*CELL,J//WIDE*CELL
Q=np.stack([P[Y+y,X+x] for x,y in pt],1);seen=Q.sum(2)>0;print('P points a small one',seen.sum(1).mean().round(1),'of',len(pt),'none',int((seen.sum(1)==0).sum()));T=CELL-1;B=np.array([(1-(x+.5+y+.5)/T,(x+.5)/T,(y+.5)/T) for x,y in pt])
W_=np.linalg.pinv(B);C=np.einsum('kp,npc->nkc',W_,Q);C=np.clip(C,Q.min(1)[:,None],Q.max(1)[:,None]);sums={}
for j,i in enumerate(small):
    p=me.polygons[i]
    for k,vi in enumerate(p.vertices): key=(*[round(c*400) for c in me.vertices[vi].co],*[round(c*3) for c in p.normal]);a=sums.setdefault(key,[0,0]);a[0]=a[0]+C[j,k]*(area[i]+1e-6);a[1]+=area[i]+1e-6
lit=me.color_attributes.new(name='Lit',type='FLOAT_COLOR',domain='CORNER');Z=np.zeros((len(me.loops),4),np.float32)
for j,i in enumerate(small):
    p=me.polygons[i]
    for l,vi in zip(p.loop_indices,p.vertices): a=sums[(*[round(c*400) for c in me.vertices[vi].co],*[round(c*3) for c in p.normal])];Z[l,:3]=np.sqrt(np.clip(a[0]/a[1]/4,.0006,1));Z[l,3]=1
lit.data.foreach_set('color',Z.ravel());print('P corners mean',Z[Z[:,3]>0,:3].mean(0).round(2),flush=True);me.uv_layers.remove(me.uv_layers['Small'])
# one mesh a material
me.uv_layers.active=me.uv_layers['UVMap'];bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.separate(type='MATERIAL');bpy.ops.object.mode_set(mode='OBJECT');obs=[x for x in bpy.data.objects if x.type=='MESH'];import shutil
for x in obs:
    t=x.data.materials[x.data.polygons[0].material_index].name.replace('-','_');x.name='shop__shop_'+t.lower();x.data.name=x.name
    s=t if os.path.exists(S+'tex/'+t+'.png') else t.replace('_Bite_','-Bite-').replace('Logo_Blue','Logo-Blue');shutil.copy(S+'tex/'+s+'.png',G+'Textures/shop_'+t.lower()+'.png')
for t in('shell_floor_n','shell_floor_s','out_blue_n'): shutil.copy(S+'tex/'+t+'.png',G+'Textures/shop_'+t+'.png')
def fbx(n,L):
    bpy.ops.object.select_all(action='DESELECT')
    for x in L: x.select_set(True)
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+n+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',colors_type='LINEAR',path_mode='STRIP')
fbx('shop',obs);V=[];F=[]

# the outside is solid as it looks, and so are the coolers, which came without
for g in outside+firm: o0=len(V);V+=[shop_out.fit(-10.12)@Vector(p) for p in g['v']];F+=[[o0+x for x in g['idx'][a:a+3]] for a in range(0,len(g['idx']),3)]
A=[p for g in d['fridge'] for p in g['v']];lo,hi=[[f(p[i] for p in A) for i in range(3)] for f in(min,max)]
for k,p,q in d['place']:
    if k!='fridge': continue
    X=FIT@Matrix.Translation(p)@Quaternion((q[3],*q[:3])).inverted().to_matrix().to_4x4();o0=len(V);V+=[X@Vector([(lo,hi)[i>>a&1][a] for a in range(3)]) for i in range(8)];F+=[[o0+i for i in t] for t in((0,2,1),(1,2,3),(4,5,6),(5,7,6),(0,1,4),(1,5,4),(2,6,3),(3,6,7),(0,4,2),(2,4,6),(1,3,5),(3,7,5))]
# (without the post that stood unseen in the middle of the doorway)
post=lambda p:.5<p.x<.73 and .47<p.y<.72
# (nor the side door as it came: it could not open)
old=lambda t:all(5.70<p.x<6.97 and -5.30<p.y<-4.9 and -.05<p.z<2.42 for p in t) and max(p.z for p in t)>.06
for b in d['solid'][1:]: o0=len(V);Y=[U@Vector(p) for p in b['V']];V+=[FIT@Vector(p) for p in b['V']];F+=[[o0+x for x in t] for t in b['tri'] if len(set(t))==3 and not all(post(Y[x]) for x in t) and not old([Y[x] for x in t])]
q=bpy.data.meshes.new('shop_solid');q.from_pydata(V,[],F);q.validate();x=bpy.data.objects.new('shop_solid',q);sc.collection.objects.link(x);wins=[]
# the glass is a thick block in the whole opening: he can neither pass it nor hang on to a sill in front of it
for i,(a,b) in enumerate(panes):
    z=bpy.data.meshes.new(f'pane_{i}');z.from_pydata([shop_out.fit(-10.12)@Vector([(a,b)[k>>j&1][j] for j in range(3)]) for k in range(8)],[],[(0,2,1),(1,2,3),(4,5,6),(5,7,6),(0,1,4),(1,5,4),(2,6,3),(3,6,7),(0,4,2),(2,4,6),(1,3,5),(3,7,5)]);z=bpy.data.objects.new(f'pane_{i}',z);sc.collection.objects.link(z);wins.append(z)
fbx('shop_solid',[x]+wins);print('P solid',len(q.polygons),[round(i,2) for i in x.dimensions],'pieces',len(obs))
