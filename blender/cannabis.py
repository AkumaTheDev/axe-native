# Flowering cannabis from two free models: the plants of "Maria Tach Field" by Francesco Coldesina and the photographed "Weed Bud" by Shanti,
# both CC-BY-4.0 (CREDITS.md). A photographed bud on every tip, two levels of detail. blender.sh -b --python blender/cannabis.py
import bpy,math,os,random,subprocess
import numpy as np
from mathutils import Matrix,Vector
R=os.path.expanduser('~/projects/axe-native/');G=R+'unity/Assets/Game/';D=R+'source/sf/'
z=np.load(D+'field.npz');V,T,U,I=(z[k] for k in 'VTUI');q=np.load(D+'own.npz');W,B=q['W'],q['B']
def wipe(): bpy.ops.wm.read_factory_settings(use_empty=True)
def slim(o,want):
    n=len(o.data.polygons);bpy.context.view_layer.objects.active=o
    if n>want: m=o.modifiers.new('d','DECIMATE');m.ratio=want/n;m.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier='d')
def arrays(o):
    me=o.data;me.calc_loop_triangles();n=len(me.loop_triangles);v=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('co',v);t=np.empty(n*3,np.int32);me.loop_triangles.foreach_get('vertices',t);l=np.empty(n*3,np.int32);me.loop_triangles.foreach_get('loops',l);u=np.empty(len(me.loops)*2,np.float32);me.uv_layers[0].data.foreach_get('uv',u);return v.reshape(-1,3),t.reshape(-1,3),u.reshape(-1,2)[l].reshape(-1,3,2)
# a flower: petals (bracts) set round a core in the spiral plants use, wrapped in the photograph of a real one, with its hairs and small leaves.
# colour: r how much light reaches it, g how far up the plant, b which shade it is, 1: a hair
class Flowers:
    def __init__(s): s.v=[];s.t=[];s.u=[];s.c=[];s.n=[];s.leaf=([],[],[],[])
    def add(s,pts,tris,uv,col,nor): o=len(s.v);s.v+=pts;s.c+=[col]*len(pts) if len(col)==4 and not isinstance(col[0],tuple) else col;s.n+=nor;s.t+=[tuple(o+x for x in t) for t in tris];s.u+=[uv[x] for t in tris for x in t]
    def cola(s,base,way,L,Rr,H,far):
        base=Vector(base);way=way.normalized();a=way.orthogonal().normalized();w=way.cross(a);ph=random.uniform(0,6);own=random.random()*.8
        def prof(t,q=0): return Rr*(.55+.75*math.sin(min(1,t*1.25+.18)*math.pi*.62))*(1-t**3.2*.88)*(1+.22*math.sin(q*2+t*L*75+ph)*math.sin(t*L*48+q+ph))
        def frame(t,q,out,lift):
            e=a*math.cos(q)+w*math.sin(q);y=(way*lift+e*(1-lift)).normalized();x=y.cross(e).normalized();z=x.cross(y);M=Matrix((x,y,z)).transposed().to_4x4();M.translation=base+way*(t*L)+e*(prof(t,q)*out);return M
        g=lambda p:min(1,max(0,p.z/H));K,N=(4,6) if not far else (5,6);k=.76 if not far else 1.12;P=[];Q=[];X=[];ox,oy=random.random()*.4,.35+random.random()*.3
        for j in range(K+1):
            for i in range(N+1): t=j/K*(.96 if not far else 1.02);q=i%N/N*6.2832;e=a*math.cos(q)+w*math.sin(q);P.append(base+way*(t*L)+e*prof(t,q)*k);Q.append((e+way*(t-.4)*.5).normalized());X.append((ox+.5*i/N,oy+.3*j/K))
        F=[x for j in range(K) for i in range(N) for x in((j*(N+1)+i,j*(N+1)+i+1,(j+1)*(N+1)+i+1),(j*(N+1)+i,(j+1)*(N+1)+i+1,(j+1)*(N+1)+i))];s.add(P,F,X,[(.55 if not far else .9,g(p),own,1.) for p in P],Q)
        n=int((26+L*340) if not far else 9)
        for i in range(n):
            t=(i+.5)/n;l=.027*random.uniform(.7,1.4)*(.65+Rr*10)*(1 if not far else 1.5);wd=l*random.uniform(.52,.76);M=frame(t,i*2.39996+random.uniform(-.7,.7),random.uniform(.55,.95),random.uniform(.36,.84));R3=M.to_3x3()
            q=[(0,0,0),(-wd*.5,l*.42,0),(0,l*.36,wd*.46),(wd*.5,l*.42,0),(random.uniform(-.1,.1)*l,l,wd*.12)];nn=[(0,-.4,.9),(-.8,0,.6),(0,.1,1),(.8,0,.6),(0,.7,.7)];P=[M@Vector(p) for p in q];b=random.uniform(.62,1.0);ux,uy=random.random()*.86,.22+random.random()*.62;uv=[(ux+.05,uy),(ux,uy+.05),(ux+.05,uy+.05),(ux+.1,uy+.05),(ux+.05,uy+.12)]
            s.add(P,((0,2,1),(0,3,2),(1,2,4),(2,3,4)),uv,[(b*x,g(p),own,1.) for p,x in zip(P,(.42,.7,.95,.7,1.))],[(R3@Vector(x)).normalized() for x in nn])
        for i in range(int(n*.62) if not far else 4):
            t=random.uniform(.03,1);M=frame(t,random.uniform(0,6.283),random.uniform(.9,1.1),random.uniform(.1,.75));R3=M.to_3x3();l=random.uniform(.012,.027);h=.0011 if not far else .002;d=random.uniform(-.8,1.1)*l;x=random.uniform(-.5,.5)*l;P=[M@Vector(p) for p in((-h,0,0),(h,0,0),(x*.4+h,l*.6,-d*.3),(x,l,-d))]
            s.add(P,((0,1,2),(0,2,3)),[(.5,.5)]*4,[(random.uniform(.6,1),g(p),1.,1.) for p in P],[(R3@Vector((0,.2,1))).normalized()]*4)
        # the small leaves that stand out between the petals
        V_,T_,U_,N_=s.leaf
        for i in range(int((13 if not far else 5)*(.6+L*3))):
            t=random.uniform(0,.88);l=random.uniform(.04,.095)*(1.25-t*.5);wd=l*random.uniform(.17,.24);M=frame(t,random.uniform(0,6.283),.75,random.uniform(.3,.62));d=random.uniform(-.1,.6)*l;R3=M.to_3x3();o=len(V_);ux,uy=random.random()*.7+.1,random.random()*.5+.1
            V_+=[M@Vector(p) for p in((0,0,0),(-wd*.5,l*.4,-d*.16),(0,l*.38,-d*.16-wd*.22),(wd*.5,l*.4,-d*.16),(0,l,-d))];N_+=[(R3@Vector(x)).normalized() for x in((0,0,1),(-.3,0,1),(0,0,1),(.3,0,1),(0,.3,1))];uv=[(ux+.05,uy),(ux,uy+.07),(ux+.05,uy+.07),(ux+.1,uy+.07),(ux+.05,uy+.19)]
            for f in((0,2,1),(0,3,2),(1,2,4),(2,3,4)): T_.append(tuple(o+x for x in f));U_+=[uv[x] for x in f]
def make(name,k,height,dense,leaves,far):
    random.seed(k);rng=np.random.default_rng(k);base,top=B[k,:3],B[k,3:];S=height/(top[2]-base[2]);ids=np.where(W==k)[0];f=np.isin(I,ids);t=T[f];own=I[f];cnt=np.bincount(own,minlength=len(W));stem=ids[cnt[ids].argmax()]
    P=(V-base)*S;tris=P[t];mid=lambda z:(top[:2]-base[:2])*S*np.clip(z/height,0,1)
    # the tips: where a branch that starts at the stem ends
    tips=[]
    for i in ids[cnt[ids]>=39]:
        if i==stem: continue
        p=tris[own==i].reshape(-1,3);r=np.hypot(*(p[:,:2]-np.stack([mid(z) for z in p[:,2]])).T)
        if r.min()<.035 and r.max()>.09: tips.append(p[r>r.max()-.02].mean(0))
    good=[]
    for p in sorted(tips,key=lambda p:-p[2]):
        if p[2]>height*.24 and all(np.linalg.norm(p-g)>.085 for g in good): good.append(p)
    good=good[:13]
    wipe();keep=np.ones(len(t),bool)
    if far:
        lone=[i for i in ids if i!=stem and cnt[i]<=30];gone=set(rng.permutation(lone)[:int(len(lone)*.25)].tolist());keep=~np.isin(own,list(gone))
    tt=t[keep];u,inv=np.unique(tt,return_inverse=True);me=bpy.data.meshes.new('l');me.from_pydata(P[u].tolist(),[],inv.reshape(-1,3).tolist());l=me.uv_layers.new(name='UVMap');l.data.foreach_set('uv',U[tt.ravel()].ravel());o=bpy.data.objects.new('l',me);bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.remove_doubles(threshold=1e-5);bpy.ops.object.mode_set(mode='OBJECT');slim(o,leaves)
    # light held back near the middle; normals lean outwards so the plant is lit as one soft shape
    v,tri,uv=arrays(o);r=np.hypot(v[:,0]-top[0]*0,v[:,1]);ao=np.clip(.35+r/.22*.5+v[:,2]/height*.35,0,1)
    def mesh(n,v,tri,uv,c,nor=None):
        m=bpy.data.meshes.new(n);m.from_pydata(v.tolist(),[],tri.tolist());m.uv_layers.new(name='UVMap').data.foreach_set('uv',uv.astype(np.float32).ravel());a=m.color_attributes.new('Col','BYTE_COLOR','POINT');a.data.foreach_set('color_srgb',c.astype(np.float32).ravel());m.shade_smooth()
        if nor is not None: m.normals_split_custom_set_from_vertices(nor.tolist())
        x=bpy.data.objects.new(n,m);bpy.context.scene.collection.objects.link(x);return x
    vn=np.empty(len(o.data.vertices)*3,np.float32);o.data.vertices.foreach_get('normal',vn);vn=vn.reshape(-1,3);out=np.stack([v[:,0],v[:,1],(v[:,2]-height*.45)*.6+.12],1);out/=np.linalg.norm(out,axis=1)[:,None]+1e-6;vn=np.where((vn*out).sum(1)[:,None]<0,-vn,vn)*.75+out*.5;vn/=np.linalg.norm(vn,axis=1)[:,None]+1e-6
    # a long flower round the top of the stem, one on every tip
    bpy.data.objects.remove(o);fl=Flowers();c=mid(height*.80);t1=mid(height);fl.cola((c[0],c[1],height*.79),Vector((t1[0]-c[0],t1[1]-c[1],height*.2)),height*.235,.034*dense,height,far)
    for p in good:
        side=Vector((p[0],p[1],0));side=side.normalized()*.3 if side.length>0 else side;fl.cola((p[0],p[1],p[2]-.03),side+Vector((random.uniform(-.1,.1),random.uniform(-.1,.1),1)),random.uniform(.095,.15)*dense*(.8+.4*p[2]/height),random.uniform(.019,.025)*dense,height,far)
    LV,LT,LU,LN=(np.array(x,np.float32) for x in fl.leaf);LT=LT.astype(int);cc=np.stack([ao,np.clip(v[:,2]/height,0,1),ao*0+.5,ao*0+1],1);lc=np.stack([LV[:,0]*0+.95,np.clip(LV[:,2]/height,0,1),LV[:,0]*0+.5,LV[:,0]*0+1],1)
    a=mesh(name+'__weedleaf',np.concatenate([v,LV]),np.concatenate([tri,LT+len(v)]),np.concatenate([uv.reshape(-1,2),LU]),np.concatenate([cc,lc]),np.concatenate([vn,LN]))
    b=mesh(name+'__weedbud',np.array(fl.v,np.float32),np.array(fl.t),np.array(fl.u,np.float32),np.array(fl.c,np.float32),np.array(fl.n,np.float32))
    bpy.ops.object.select_all(action='DESELECT');a.select_set(True);b.select_set(True)
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP',colors_type='LINEAR');print('P',name,'leaves',len(a.data.polygons),'buds',len(b.data.polygons),'on',len(good),'tips',[round(x,2) for x in a.dimensions],flush=True)
for n,k,h,d in(('weed_a',0,1.62,1.15),('weed_b',8,1.22,1.1),('weed_c',16,1.42,1.2)): make(n+'_near',k,h,d,5600,False);make(n+'_far',k,h,d,1600,True)
def ff(a,b,v): subprocess.run(['ffmpeg','-v','error','-y','-i',D+a,'-vf',v,'-q:v','2',G+'Textures/'+b],check=True)
ff('field_0.jpg','weedleaf_diff.jpg','eq=contrast=1.12:saturation=1.05')
# dried in the photograph; fresh again: greener, the orange hairs stay
ff('bud1_0.jpg','weedbud_diff.jpg','colorchannelmixer=.62:.10:0:0:.10:.80:.02:0:0:.14:.46:0,eq=saturation=1.1:gamma=1.25')
ff('bud1_2.png','weedbud_nor.jpg','scale=1024:1024')
