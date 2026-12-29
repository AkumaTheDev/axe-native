# The wardrobe: pieces of the Schizodio file brought into the hero's own place and on to his bones, and one picture for all their colours.
# Blender 5.2: blender.sh -b --disable-autoexec source/sauce/SAUCEforsonny.blend --python blender/wardrobe.py -- <models> <textures>
# The yellow tracksuit is made here, from the shape of the body itself.
import bpy,sys,numpy as np
from collections import defaultdict
from mathutils import Matrix
MODELS,TEX=sys.argv[sys.argv.index('--')+1:][:2]
R='/root/projects/axe-native/source/';D=bpy.data
for a in ('VRM','Armature.005.rig'): D.armatures[D.objects[a].data.name].pose_position='REST'
def under(c):
    c.exclude=False;c.hide_viewport=False;c.collection.hide_viewport=False
    for k in c.children: under(k)
for k in bpy.context.view_layer.layer_collection.children: under(k)
PIECES={ # key: (objects of the file, only these materials or None)
 'hair_short':['HAIR_SHORT'],'hair_bob':['HAIR_CURTAINBOB'],'hair_rainbow':['HAIR_RAINBOB'],
 'hat_hodl':['ETHHODLCap#3'],'puff_candle':['GodCandle#25'],
 'eyes_scanner':['ACCESSORY_SCHIZ0SCANR_L'],'eyes_blue':['SafetyGlassesBlue#3'],'eyes_pink':['SafetyGlassesPink#3'],
 'top_puffer':['BluePuffer#20'],'top_slm':['SLMTshirt#20'],'legs_puffer':['BluePuffer#20.001'],'legs_jeans':['BOTTOM_JEANS'],
 'brows':['Standard#20'],'body':['Snowflake#20']}
SKINS={'wolf':'BoyWhoCryedWolf#5','brother':'Brother#20','gora':'Gora#20','greeny':'Greeny#20','lobster':'LobsterPink#20','urkle':'PurpleUrkle#20.001','blue':'SchizoBlue#20','panda':'SchizoPanda#2','snowflake':'Snowflake#20','stone':'StoneCyborg#20'}
for n in [x for v in PIECES.values() for x in v]+list(SKINS.values()):
    o=D.objects[n];o.hide_viewport=False;o.hide_set(False)
dg=bpy.context.evaluated_depsgraph_get();dg.update()

def picture(m):
    'the picture that colours a material, or its plain colour'
    p=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
    def feeds(sock,seen):
        for l in sock.links:
            n=l.from_node
            if n in seen: continue
            seen.add(n)
            if n.type=='TEX_IMAGE' and n.image: return n.image
            if n.type=='GROUP' and n.node_tree:
                r=inside(n.node_tree)
                if r: return r
            for i in n.inputs:
                r=feeds(i,seen)
                if r: return r
    def inside(t):
        for n in t.nodes:
            if n.type=='TEX_IMAGE' and n.image and 'nor' not in n.image.name.lower(): return n.image
            if n.type=='GROUP' and n.node_tree:
                r=inside(n.node_tree)
                if r: return r
    im=feeds(p.inputs['Base Color'],set()) if p else None
    return im or [float(x) for x in (p.inputs['Base Color'].default_value if p else m.diffuse_color)[:3]]
cache={}
def pixels(im):
    if im.name not in cache:
        w,h=im.size;a=np.empty(w*h*im.channels,'f4');im.pixels.foreach_get(a);a=a.reshape(h,w,im.channels);cache[im.name]=a if im.channels==4 else np.dstack([a[:,:,:3],np.ones((h,w),'f4')])
    return cache[im.name]
srgb=lambda c:np.where(np.asarray(c)<=.0031308,np.asarray(c)*12.92,1.055*np.maximum(np.asarray(c),1e-9)**(1/2.4)-.055)

class Piece: pass
class Pic:
    def __init__(s,n): s.name=n
def take(names):
    'corners as they are drawn: place, normal, uv, material, weights'
    P=Piece();P.v=[];P.n=[];P.uv=[];P.src=[];P.w=[];P.f=[];at=0
    for n in names:
        o=D.objects[n];e=o.evaluated_get(dg);me=e.to_mesh();me.calc_loop_triangles();M=np.array(e.matrix_world);N=np.linalg.inv(M[:3,:3]).T
        V=np.array([v.co for v in me.vertices])@M[:3,:3].T+M[:3,3];uv=me.uv_layers.active.data if me.uv_layers else None;cn=me.corner_normals;flip=np.linalg.det(M[:3,:3])<0
        names_=[g.name for g in o.vertex_groups]
        for v in me.vertices: P.w.append({names_[g.group]:g.weight for g in v.groups if g.group<len(names_)})
        P.v+=list(V)
        for t in me.loop_triangles:
            c=list(zip(t.vertices,t.loops));c=c[::-1] if flip else c
            P.f.append([a+at for a,_ in c]);P.uv.append([tuple(uv[l].uv) if uv else (0,0) for _,l in c]);P.n.append([N@np.array(cn[l].vector) for _,l in c])
            m=o.data.materials[t.material_index] if o.data.materials else None;c_=picture(m) if m else [.8]*3;P.src.append(Pic(c_.name) if hasattr(c_,'name') else c_);hasattr(c_,'name') and pixels(c_)
        at+=len(V);print('W',n,'tris',len(me.loop_triangles),V.min(0).round(3),V.max(0).round(3),'colours',{(s.name if hasattr(s,'name') else str(np.round(s,2))) for s in P.src})
    P.v=np.array(P.v);P.uv=np.array(P.uv);P.n=np.array(P.n);P.f=np.array(P.f);return P
got={k:take(v) for k,v in PIECES.items()}
skins={k:D.objects[n] for k,n in SKINS.items()}
def corners(P): return np.dstack([P.v[P.f].round(4),P.uv]).reshape(len(P.f),-1)
for k,o in skins.items():
    im=picture(o.data.materials[0]);px=pixels(im);h,w=px.shape[:2];s=1024;a=px[(np.arange(s)*h//s)][:,(np.arange(s)*w//s)]
    P=take([o.name]+(['SchizoPanda#2.001'] if k=='panda' else []));b=got['body'];same=len(P.f)==len(b.f) and float(np.abs(P.uv-b.uv).max())
    print('W skin',k,im.name,px.shape,'tris',len(P.f),'layout away from the first',same)
    # a skin painted for another layout brings its own body
    if same is False or same>.002: got['body_'+k]=P
    i=D.images.new('s_'+k,s,s,alpha=False);i.pixels.foreach_set(np.ascontiguousarray(a).astype('f4').ravel());i.file_format='JPEG';i.filepath_raw=TEX+f'/wear_skin_{k}.jpg';i.save()

# ---- into the hero's place
bpy.ops.wm.open_mainfile(filepath=R+'hero_game.blend');D=bpy.data
A=next(o for o in D.objects if o.type=='ARMATURE');A.data.pose_position='REST';bones={b.name for b in A.data.bones};hero=D.objects['Body'];HM=np.array(hero.matrix_world)
H=np.array([v.co for v in hero.data.vertices])@HM[:3,:3].T+HM[:3,3];HU=np.array([hero.data.uv_layers.active.data[l].uv for p in hero.data.polygons for l in p.loop_indices]);HV=np.array([v for p in hero.data.polygons for v in p.vertices])
face=np.unique(HV[(HU[:,0]>.69)]);face=face[H[face,2]>.95]
def near(a,b):
    r=[];i=[]
    for k in range(0,len(a),400): d=((a[k:k+400,None]-b[None])**2).sum(2);r.append(np.sqrt(d.min(1)));i.append(d.argmin(1))
    return np.concatenate(r),np.concatenate(i)
turn=np.array([-1.,-1,1]);B=got['body'].v*turn;off=np.zeros(3)
for _ in range(30): d,i=near(H[face],B+off);m=d<=np.quantile(d,.8);off+=(H[face][m]-(B+off)[i[m]]).mean(0)
d,_=near(H[face],B+off);print('W HEAD moved mm',(off*1000).round(2),'apart mm: median',round(float(np.median(d)*1000),3),'95%',round(float(np.quantile(d,.95)*1000),2))
if np.median(d)>.002: raise SystemExit('W the heads do not lie on each other')
for P in got.values(): P.v=P.v*turn+off;P.n=P.n*turn

# ---- the yellow tracksuit, from the body: a jacket and trousers a little outside it, black down the sides, a zip in front
def hem(P,ends):
    'the open edges are drawn straight: where a triangle was left out the edge would be a saw'
    where={};
    for i,k in enumerate(map(tuple,got['body'].v.round(4))): where.setdefault(k,[]).append(i)
    first={i:v[0] for v in where.values() for i in v};count=defaultdict(int)
    for t in P.f:
        for a,b in((0,1),(1,2),(2,0)): count[tuple(sorted((first[t[a]],first[t[b]])))]+=1
    for i in {i for e,c in count.items() if c==1 for i in e}:
        for axis,at,far in ends:
            v=P.v[i,axis]
            if abs(v-at)<far:
                for q in where[tuple(got['body'].v[i].round(4))]: P.v[q,axis]=at
                break
def suit(keep,out,yellow,ends):
    b=got['body'];P=Piece();n=np.zeros_like(b.v)
    for f,q in zip(b.f,b.n): n[f]+=q
    # one normal for each place, so the seams of the picture do not open
    key=[tuple(x) for x in b.v.round(4)];s=defaultdict(lambda:np.zeros(3))
    for k,q in zip(key,n): s[k]+=q
    n=np.array([s[k]/max(np.linalg.norm(s[k]),1e-9) for k in key]);f=[t for t in b.f if keep(b.v[t])]
    P.v=b.v+n*np.array([out(p) for p in b.v])[:,None];P.f=np.array(f);hem(P,ends);P.n=n[P.f];P.w=b.w
    # across the picture: how far to the side the cloth faces; so the stripe has a clean edge however few triangles there are
    side=np.abs(n[P.f][:,:,1]);P.part=None;P.uv=np.dstack([np.clip(side,.02,.98),np.full(side.shape,.5)]);P.src=[yellow]*len(f);return P
strip=np.ones((16,256,4),'f4');u=(np.arange(256)+.5)/256;edge=np.clip((u-.36)/.02,0,1)[None,:,None];strip[:,:,:3]=np.array([.035,.033,.038])*(1-edge)+np.array([.97,.76,.06])*edge
class Made: name='tracksuit'
cache['tracksuit']=strip
got['top_track']=suit(lambda t:(np.abs(t[:,0]).max()<.40 and t[:,2].min()>.545 and t[:,2].max()<.925) ,lambda p:.014+.010*np.clip((.66-p[2])/.12,0,1)*(abs(p[0])<.2),Made,[(0,.385,.05),(0,-.385,.05),(2,.555,.06)])
got['legs_track']=suit(lambda t:(t[:,2].max()<.665 and t[:,2].min()>.055 and np.abs(t[:,0]).max()<.2),lambda p:.011+.012*np.clip((.22-p[2])/.16,0,1),Made,[(2,.078,.05)])
# ---- the legs of the bodies are drawn in where every pair of trousers covers them, so that they do not come through the hem of his shorts
for k,P in got.items():
    if not k.startswith('body'): continue
    z=P.v[:,2];x=P.v[:,0];leg=(z>.262)&(z<.50)&(np.abs(x)<.17);mid=np.where(x<0,-.083,.083);less=np.clip((z-.262)/.03,0,1)*.32
    P.v=P.v.copy();P.v[leg,0]=(mid+(x-mid)*(1-less))[leg];P.v[leg,1]=(-.038+(P.v[:,1]+.038)*(1-less))[leg]

# ---- hair under a hat: whatever would come through it is pressed to its inside
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import bmesh
def finer(P):
    'every triangle in four, for hair too coarse to be pressed'
    Q=Piece();Q.v=list(P.v);Q.w=list(P.w);Q.f=[];Q.uv=[];Q.n=[];Q.src=[];mids={}
    def mid(a,b):
        k=(min(a,b),max(a,b))
        if k not in mids:
            mids[k]=len(Q.v);Q.v.append((P.v[a]+P.v[b])/2);w=defaultdict(float)
            for s in(a,b):
                for n,x in P.w[s].items(): w[n]+=x/2
            Q.w.append(w)
        return mids[k]
    for f,u,n,s in zip(P.f,P.uv,P.n,P.src):
        a,b,c=f;d,e,g=mid(a,b),mid(b,c),mid(c,a);ud,ue,ug=(u[0]+u[1])/2,(u[1]+u[2])/2,(u[2]+u[0])/2;nd,ne,ng=n[0]+n[1],n[1]+n[2],n[2]+n[0]
        for t,uu,nn in(((a,d,g),(u[0],ud,ug),(n[0],nd,ng)),((d,b,e),(ud,u[1],ue),(nd,n[1],ne)),((g,e,c),(ug,ue,u[2]),(ng,ne,n[2])),((d,e,g),(ud,ue,ug),(nd,ne,ng))): Q.f.append(t);Q.uv.append(uu);Q.n.append(nn);Q.src.append(s)
    Q.v=np.array(Q.v);Q.f=np.array(Q.f);Q.uv=np.array(Q.uv);Q.n=np.array(Q.n);return Q
def shell(points):
    'the hull of a hat without its peak, and its lower edge'
    p=points[points[:,1]<.235];bm=bmesh.new()
    for q in p: bm.verts.new(q)
    r=bmesh.ops.convex_hull(bm,input=bm.verts);bm.normal_update();t=BVHTree.FromBMesh(bm);bm.free();return t,float(p[:,2].min())
ownhat=np.unique(HV[(HU[:,0]<.69)]);ownhat=ownhat[H[ownhat,2]>1.235]
hats={'cap':shell(H[ownhat]),'hodl':shell(got['hat_hodl'].v)}
for h in('hair_short','hair_bob','hair_rainbow'):
    base=finer(finer(got[h])) if h=='hair_short' else got[h]
    for k,(tree,low) in hats.items():
        Q=Piece();Q.__dict__.update(base.__dict__);Q.part=None;Q.uv=base.uv.copy();v=base.v.copy();n=0
        for i,p in enumerate(v):
            if p[2]<low+.014: continue
            # from the middle of the head outwards, level with the point as long as that is below the crown
            c=Vector((0,-.05,min(max(p[2],low+.02),1.38)));d=Vector(p)-c;far=d.length
            if far<1e-4: continue
            hit=tree.ray_cast(c,d.normalized())
            if hit[0] is None: continue
            most=max(.05,hit[3]-.006)
            if far>most: v[i]=np.array(c+d.normalized()*most);n+=1
        Q.v=v;got[h+'_'+k]=Q;print('W UNDER',h,k,'edge',round(low,3),'pressed',n,'of',len(v))

# ---- one picture for everything but the skins
cells={};SIZE={'hair_rainbow':512,'top_slm':512,'legs_jeans':512,'hat_hodl':512}
def cell(k,s,uv):
    if not hasattr(s,'name'):
        a=np.ones((8,8,4),'f4');a[:,:,:3]=srgb(s);return a,np.array([0.,0]),np.array([1.,1])
    px=cache[s.name];h,w=px.shape[:2];lo=uv.reshape(-1,2).min(0);hi=uv.reshape(-1,2).max(0);most=SIZE.get(k,256)
    nw=int(np.clip((hi[0]-lo[0])*w,8,most));nh=int(np.clip((hi[1]-lo[1])*h,8,most));hi=np.maximum(hi,lo+1e-4)
    # the mean of what each new point covers
    S=4;xs=((lo[0]+(np.arange(nw*S)+.5)/(nw*S)*(hi[0]-lo[0]))%1*w).astype(int)%w;ys=((lo[1]+(np.arange(nh*S)+.5)/(nh*S)*(hi[1]-lo[1]))%1*h).astype(int)%h
    return px[ys][:,xs].reshape(nh,S,nw,S,4).mean((1,3)),lo,hi
jobs=[]
for k,P in got.items():
    if k.startswith('body'): continue
    groups=defaultdict(list)
    for t,s in enumerate(P.src): groups[s.name if hasattr(s,'name') else tuple(np.round(s,3))].append(t)
    for g,ts in groups.items():
        s=P.src[ts[0]];a,lo,hi=cell(k,s,P.uv[ts]);jobs.append([P,np.array(ts),a,lo,hi,hasattr(s,'name')])
W_=2048;PAD=4;x=y=row=0;place=[]
for j in sorted(jobs,key=lambda j:-j[2].shape[0]):
    h,w=j[2].shape[:2]
    if x+w+2*PAD>W_: x=0;y+=row;row=0
    place.append((j,x+PAD,y+PAD));x+=w+2*PAD;row=max(row,h+2*PAD)
HGT=next(s for s in(256,512,1024,2048) if s>=y+row);sheet=np.ones((HGT,W_,4),'f4')
for (P,ts,a,lo,hi,real),x,y in place:
    h,w=a.shape[:2];sheet[y-PAD:y+h+PAD,x-PAD:x+w+PAD]=np.pad(a,((PAD,PAD),(PAD,PAD),(0,0)),mode='edge')
    q=(P.uv[ts]-lo)/(hi-lo) if real else np.full(P.uv[ts].shape,.5);P.uv[ts]=np.dstack([(x+.5+q[:,:,0]*(w-1))/W_,(y+.5+q[:,:,1]*(h-1))/HGT])
print('W SHEET',W_,HGT,'see-through',round(float((sheet[:,:,3]<.5).mean()),3))
sheet[:,:,3]=1;i=D.images.new('sheet',W_,HGT,alpha=False);i.pixels.foreach_set(sheet.ravel());i.file_format='PNG';i.filepath_raw=TEX+'/wear_sheet.png';i.save()

# ---- zones of the bodies: head, trunk, upper sleeve, lower sleeve, hand, thigh, knee, shin, foot; a triangle counts to the most bare one it reaches
def zone(v):
    x=abs(v[0]);z=v[2]
    if z>.925 or z>.885 and x<.075: return 0
    if z>.62 and x>.16: return 2 if x<.255 else 3 if x<.372 else 4
    if z>.56 : return 1
    return 5 if z>.285 else 6 if z>.18 else 7 if z>.095 else 8
def zones(P):
    r=[]
    for t in P.f:
        q=[zone(v) for v in P.v[t]];r.append(0 if 0 in q else max(q))
    return r
for k in got: got[k].part=zones(got[k]) if k.startswith('body') else None
# the hero's own body the same way, with his own shirt, trousers, shoes and hat as parts 9 to 12
O=Piece();me=hero.data;me.calc_loop_triangles();O.v=H.copy();O.f=np.array([t.vertices[:] for t in me.loop_triangles]);uv=me.uv_layers.active.data
O.uv=np.array([[tuple(uv[l].uv) for l in t.loops] for t in me.loop_triangles]);O.n=np.array([[HM[:3,:3]@np.array(me.corner_normals[l].vector) for l in t.loops] for t in me.loop_triangles]);O.w=[{hero.vertex_groups[g.group].name:g.weight for g in v.groups} for v in me.vertices]
par=list(range(len(H)))
def top(a):
    while par[a]!=a: par[a]=par[par[a]];a=par[a]
    return a
seen={}
for i,k in enumerate(map(tuple,H.round(5))): par[top(i)]=top(seen.setdefault(k,i))
for a,b,c in O.f: par[top(a)]=top(b);par[top(b)]=top(c)
own=defaultdict(list)
for t,f in enumerate(O.f): own[top(f[0])].append(t)
O.part=[0]*len(O.f);skinzone=zones(O)
for ts in own.values():
    v=H[O.f[ts]].reshape(-1,3);u=O.uv[ts].reshape(-1,2);lo,hi=v.min(0),v.max(0)
    q=None if u[:,0].min()>.69 else 11 if hi[2]<.2 else 12 if lo[2]>1.1 else 10 if hi[2]<.7 else 9
    print('W OWN',len(ts),lo.round(2),hi.round(2),q if q else 'skin')
    for t in ts: O.part[t]=skinzone[t] if q is None else q
got['own']=O
# ---- meshes on his bones
# the file has bones the hero does not: twists go to the limb they twist, and its left upper arm is called shoulder.R.001
SAME={'shoulder.R.001':'upper_arm.L','hand.L':'hand.l'}
for a_,b_ in(('arm_twist','upper_arm'),('forearm_twist','lower_arm'),('thigh_twist','upper_leg'),('leg_twist','lower_leg')):
    for q in 'lr': SAME[f'{a_}.{q}']=f'{b_}.{q.upper()}'
def named(w):
    r=defaultdict(float)
    for n,v in w.items(): r[SAME.get(n,n)]+=v
    return r
for P in got.values(): P.w=[named(w) for w in P.w]
made=[]
for k,P in got.items():
    if P.part is not None:
        # Unity numbers the parts in the order it meets them
        q=np.argsort(P.part,kind='stable');P.f=P.f[q];P.uv=P.uv[q];P.n=P.n[q];P.part=[P.part[i] for i in q]
    used=np.unique(P.f);new=-np.ones(len(P.v),int);new[used]=np.arange(len(used));me=D.meshes.new('wear__'+k);me.from_pydata([tuple(v) for v in P.v[used]],[],[tuple(int(a) for a in t) for t in new[P.f]])
    if len(me.polygons)!=len(P.f): raise SystemExit('W lost triangles in '+k)
    if P.part is not None:
        for q in range(13 if k=='own' else 9): me.materials.append(D.materials.get(f'part{q:02d}') or D.materials.new(f'part{q:02d}'))
        me.polygons.foreach_set('material_index',P.part);print('W PARTS',k,np.bincount(P.part))
    uv=me.uv_layers.new(name='UVMap');uv.data.foreach_set('uv',P.uv.reshape(-1).astype('f4'))
    ln=P.n.reshape(-1,3);ln=ln/np.maximum(np.linalg.norm(ln,axis=1,keepdims=True),1e-9);me.normals_split_custom_set([tuple(a) for a in ln]);o=D.objects.new('wear__'+k,me);bpy.context.scene.collection.objects.link(o)
    head=k.startswith(('hair_','hat_','eyes_','puff_','brows'));vg={};lost=0;other=defaultdict(float)
    for a,b in enumerate(used):
        w={n:v for n,v in P.w[b].items() if n in bones and v>.004}
        for n,v in P.w[b].items():
            if n not in bones and not n.startswith('DEF-'): other[n]+=v
        if head and not k=='hair_short' or not w: lost+=not head and not w;w={'head':1.} if head else None
        if w is None: vg.setdefault('_none',[]).append(a);continue
        t=sum(w.values())
        for n,v in w.items():
            if n not in vg: vg[n]=o.vertex_groups.new(name=n)
            vg[n].add([a],v/t,'REPLACE')
    if vg.get('_none'): print(f'W {k}: {len(vg["_none"])} points hang on nothing',P.v[used][vg['_none'][:3]]);sys.exit(1)
    mod=o.modifiers.new('Armature','ARMATURE');mod.object=A;o.parent=A;o.matrix_parent_inverse=A.matrix_world.inverted();made.append(o)
    v=P.v[used];print('W OUT',k,'tris',len(P.f),'points',len(used),v.min(0).round(3),v.max(0).round(3),'bones',len(vg),'dropped names',dict((n,round(x,1)) for n,x in other.items()))
bpy.ops.wm.save_as_mainfile(filepath=R+'wardrobe.blend',copy=True)
bpy.ops.object.select_all(action='DESELECT');A.select_set(True);A.animation_data_clear()
for o in made: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=MODELS+'/closet.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP')
print('W DONE')
