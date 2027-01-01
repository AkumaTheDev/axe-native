# The van for the game: every part in four finenesses in the same file format as the car (car.py, read by Editor/Cars.cs), its normals taken over
# from the fine model, the shade of its own inside, and its pictures.   blender.sh -b --python van_game.py     -> source/van/out/{van.bytes,van_wide.png,van_fine.png}
import bpy,bmesh,json,struct,sys,math,time,os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R='/root/projects/axe-native/';S=R+'source/van/';O=S+'out/';sys.path.insert(0,R+'blender');T0=time.time()
z=np.load(O+'van.npz');N_=int(z['n']);BONE=json.loads(str(z['bones']));PART=[str(x) for x in z['part']];LAMP=z['lamp']
def img(n): i=bpy.data.images.load(n);i.colorspace_settings.name='Non-Color';a=np.empty(i.size[0]*i.size[1]*4,np.float32);i.pixels.foreach_get(a);return a.reshape(i.size[1],i.size[0],4)
lin=lambda c:float(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4)
# ---- what each surface is made of: picture, smoothness, metal, how it glows
BLUE=[lin(c/255) for c in(24,170,222)]
PICS=dict([('veh_lights',1),('16 (2)',2),('tiresidewallbmp_2',3),('int_badgesemis',4),('int_dails',5),('engi_spint',6),('reflector_bump',7),('amber_plastic',8)])
GLASS={'vehicle_generic_glasswindows2':(.02,.025,.03,.32),'glass':(.01,.01,.012,.3),'glass_light':(.16,.17,.18,.15),'glass_red_tail_dark':(.28,.004,.004,.45)}
LOOK={'cookiesblue':(*BLUE,0,.84),'black_dark':(.006,.006,.006,0,.35),'black1717171':(.008,.008,.008,0,.4),'rgba1717dark':(.010,.010,.010,0,.35),'rgba171717ff':(.012,.012,.012,0,.3),'rgba1717gray':(.033,.033,.033,0,.3),'rgbab6b6b6ff_dark':(.30,.30,.31,.9,.74),
 'rgbab60000ff':(.26,.002,.002,0,.85),'rgbab60000ff_drk':(.085,.001,.001,0,.85),'vehicle_generic_detail2':(.02,.02,.021,0,.3),'vehicle_generic_doorshut':(.02,.02,.021,0,.3),'grille6_diff':(.008,.008,.008,0,.3),'grille5_diff':(.012,.012,.012,0,.3),
 'wheel_vehicle_generic_smallspecmap':(.46,.47,.49,.95,.78),'wheel_black':(.008,.008,.009,.2,.6),'wheel_vehicle_generic_tyrewallblack':(.011,.011,.011,0,.16),'wheel_rotor_01':(.16,.16,.17,.9,.55)}
M=[];KEY=[];KIND=[]
def material(t):
    if t in KEY: return KEY.index(t)
    KEY.append(t)
    if t in GLASS: *c,a=GLASS[t];M.append([*c,a,0,0,.96,0]);KIND.append(3)
    elif t.startswith('23'): M.append([1,1,1,0,0,0,.84,0]);KIND.append(0)
    elif t=='script_rt_dials_feroci': M.append([.01,.01,.012,0,0,0,.9,0]);KIND.append(0)
    elif t in PICS: lamp=t=='veh_lights';M.append([1,1,1,0,PICS[t],0,.6 if lamp else .4,1 if lamp else 0]);KIND.append(4 if lamp else 2 if t in('int_badgesemis','int_dails','tiresidewallbmp_2') else 0)
    else: c=LOOK[t];M.append([*c[:4],0,0,c[4],0]);KIND.append(0)
    return len(M)-1
sub=lambda m:'glass' if KIND[m]==3 else ('fine' if KEY[m].startswith('23') else 'wide')+('holes' if KIND[m]==2 else '')
# ---- the parts, each with the whole of its surface welded, so that getting coarser opens no seam
WHEEL='wheel_lf';parts={}
for i in range(N_):
    p=PART[i]
    if p.startswith('wheel_') and p!=WHEEL or not len(z[f'{i}_f']): continue
    parts.setdefault('wheel' if p==WHEEL else p,[]).append(i)
at=lambda p:np.array(BONE[WHEEL if p=='wheel' else p]) if p!='body' else np.zeros(3)
# triangles of each part at each fineness, by how many it has
GOAL={'wheel':(5200,2200,700,160),'body':(46000,18000,6000,1300),'*':(3200,1300,420,90)}
def mesh(p):
    V=[];F=[];U=[];K=[];NN=[];o=0
    for i in parts[p]:
        m=material(str(z[f'{i}_t']));f=z[f'{i}_f'];u,ix=np.unique(f,return_inverse=True);V.append(z[f'{i}_v'][u]-at(p));F.append(ix.reshape(-1,3)+o);o+=len(u);U.append(z[f'{i}_u'][u]);NN.append(z[f'{i}_n'][u]);K.append(np.full(len(f),m*10+int(LAMP[i])))
    return np.vstack(V),np.vstack(F),np.vstack(U),np.vstack(NN),np.concatenate(K)
def coarse(p,V,F,U,K,goal):
    """welded and collapsed to so many triangles -> corner places, uvs, faces' materials"""
    me=bpy.data.meshes.new(p);me.from_pydata(V.tolist(),[],F.tolist());ks=np.unique(K)
    for k in ks: me.materials.append(bpy.data.materials.get(str(k)) or bpy.data.materials.new(str(k)))
    # (a mesh made so drops nothing: its faces are still in our order)
    me.polygons.foreach_set('material_index',np.searchsorted(ks,K).astype(np.int32));l=me.uv_layers.new(name='UV');l.data.foreach_set('uv',U[F.ravel()].astype(np.float32).ravel())
    b=bmesh.new();b.from_mesh(me);bmesh.ops.remove_doubles(b,verts=b.verts,dist=2e-5);bmesh.ops.dissolve_degenerate(b,edges=b.edges,dist=1e-5);b.to_mesh(me);b.free()
    n=len(me.polygons);ob=bpy.data.objects.new(p,me);bpy.context.scene.collection.objects.link(ob)
    if n>goal: d=ob.modifiers.new('d','DECIMATE');d.ratio=goal/n;d.use_collapse_triangulate=True
    q=bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()));q.calc_loop_triangles();c=len(q.loop_triangles)
    vi=np.empty(c*3,np.int32);q.loop_triangles.foreach_get('vertices',vi);li=np.empty(c*3,np.int32);q.loop_triangles.foreach_get('loops',li);mi=np.empty(c,np.int32);q.loop_triangles.foreach_get('material_index',mi)
    co=np.empty(len(q.vertices)*3,np.float32);q.vertices.foreach_get('co',co);uv=np.empty(len(q.loops)*2,np.float32);q.uv_layers[0].data.foreach_get('uv',uv);bpy.data.objects.remove(ob)
    return co.reshape(-1,3)[vi].astype(float),uv.reshape(-1,2)[li],ks[mi],n
def normals(P,V,F,NN,tree):
    """every corner leans as the fine model does where it lies, if that is the same side of the same sheet"""
    T=P.reshape(-1,3,3);g=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);g/=np.maximum(np.linalg.norm(g,axis=1),1e-12)[:,None];out=np.repeat(g,3,0);mid=T.mean(1);lost=0
    # a hair towards the middle of its face, or a corner on an edge would ask the neighbour
    Q=P+(np.repeat(mid,3,0)-P)*.04
    for i,(q,n) in enumerate(zip(Q.tolist(),np.repeat(g,3,0))):
        best=None
        for co,_,j,d in tree.find_nearest_range(Vector(q),.012) or ():
            f=F[j];m=NN[f].sum(0);dot=m@n/max(np.linalg.norm(m),1e-9)
            if dot>.35 and (best is None or d<best[0]): best=(d,j,co)
        if best is None: lost+=1;continue
        f=F[best[1]];a,b,c=V[f];p=np.array(best[2]);v0,v1,v2=b-a,c-a,p-a;d00,d01,d11,d20,d21=v0@v0,v0@v1,v1@v1,v2@v0,v2@v1;den=d00*d11-d01*d01
        if abs(den)<1e-16: continue
        y=(d11*d20-d01*d21)/den;w=(d00*d21-d01*d20)/den;m=NN[f[0]]*(1-y-w)+NN[f[1]]*y+NN[f[2]]*w;l=np.linalg.norm(m)
        if l>1e-6: out[i]=m/l
    return out,lost/len(P)
bpy.ops.wm.read_factory_settings(use_empty=True)
only=[a for a in sys.argv[sys.argv.index('--')+1:]] if '--' in sys.argv else []
done=[];full={}
for p in parts:
    V,F,U,NN,K=mesh(p);full[p]=(V,F,K);tree=BVHTree.FromPolygons(V.tolist(),F.tolist());goal=GOAL.get(p,GOAL['*'])
    for L in range(4):
        P,uv,k,n=coarse(p,V,F,U,K,goal[L]);nn,lost=normals(P,V,F,NN,tree)
        # the same corner once
        rows=np.concatenate([np.round(P,5),np.round(nn,2),np.round(uv,4),np.repeat(k,3)[:,None]],1);_,first,ix=np.unique(rows,axis=0,return_index=True,return_inverse=True);ix=ix.reshape(-1,3)
        done.append([p,L,P[first],nn[first],uv[first],np.repeat(k,3)[first],ix,k])
        print('P',p,L,n,'->',len(ix),'triangles',len(first),'corners, own normals',round(lost,3),round(time.time()-T0),'s',flush=True)
np.savez_compressed(O+'van_lods.npz',n=len(done),keys=json.dumps(KEY),mats=json.dumps(M),kind=json.dumps(KIND),**{f'{i}_{a}':x for i,d in enumerate(done) for a,x in zip(('p','l','v','n','u','k','f','fk'),d)})
print('P done',round(time.time()-T0),'s')
