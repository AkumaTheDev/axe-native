# The delivery van (source/van, out of the owner's file by unpack.py) as Zabubus's own: the same van in the same blue, the name on its sides and
# its back, and the Z in the ring on the grille where a leaf was. What nobody can see, the bales behind shut doors, is left out.
#   blender.sh -b --python van.py -- <picture.jpg or -> [turn up]     -> source/van/out/van.npz, sign.png
import bpy,sys,json,math,os
import numpy as np
from mathutils import Vector,Matrix
R='/root/projects/axe-native/';S=R+'source/van/';O=S+'out/';os.makedirs(O,exist_ok=True);A=sys.argv[sys.argv.index('--')+1:]
src=open(R+'blender/brand.py').read();exec(src[:src.index('for where,L in')])        # the marks, and how they are put on
z=np.load(S+'204sCookiesVan.npz');J=json.load(open(S+'204sCookiesVan.json'));B=J['bones']
# ---- the name on the sheet, in the place and the size of the old one
a=load(S+'tex/23sprinter_sign_1.png');paper=np.median(a[::64,::64,:3].reshape(-1,3),0);ink_=np.abs(a[...,:3]-paper).max(2)>.12;H,W=ink_.shape
q=8;s=ink_[:H//q*q,:W//q*q].reshape(H//q,q,W//q,q).any((1,3));g=grown(s,8);left=g.copy();boxes=[]
while left.any():
    y,x=np.argwhere(left)[0];m=np.zeros_like(left);m[y,x]=True
    while True:
        n=grown(m,6)&left
        if (n==m).all(): break
        m=n
    left&=~m;y,x=np.where(m&s);boxes.append((x.min()*q,y.min()*q,(x.max()+1)*q,(y.max()+1)*q))
print('P old names at',boxes)
a[...,:3]=paper;mh,mw=WORD.shape
# which of them is on the back doors: there it may not run over the hinges
rear=np.median(np.vstack([z[f'{k}_uv0'][(z[f'{k}_nor'][:,1]<-.9)&(np.abs(z[f'{k}_pos'][:,0])<.6)&(z[f'{k}_pos'][:,2]>.6)&(z[f'{k}_pos'][:,2]<1.2)] for k in range(5,12)]),0)*(W,H);rear=min(boxes,key=lambda b:math.hypot((b[0]+b[2])/2-rear[0],(b[1]+b[3])/2-rear[1]));print('P on the back',rear)
for x0,y0,x1,y1 in boxes:
    w=(x1-x0)*(.96 if (x0,y0,x1,y1)==rear else 1.16);h=w*mh/mw;cx,cy=(x0+x1)/2,(y0+y1)/2;X0,Y0,X1,Y1=int(cx-w/2)-4,int(cy-h/2)-4,int(cx+w/2)+4,int(cy+h/2)+4;t=a[Y0:Y1,X0:X1];paint(t,place(t.shape,WORD,4,4,X1-X0-4,Y1-Y0-4),(1,1,1))
save(O+'sign.png',a)
# ---- the pieces
def pieces(f,v):
    k,ix=np.unique(np.round(v,4),axis=0,return_inverse=True);ix=ix.reshape(-1);p=np.arange(len(k));g=ix[f]
    while True:
        m=np.minimum(np.minimum(p[g[:,0]],p[g[:,1]]),p[g[:,2]]);q=p.copy()
        for c in range(3): np.minimum.at(q,g[:,c],m)
        q=q[q]
        if (q==p).all(): return p[g[:,0]]
        p=q
def world(i):
    p=np.zeros(3)
    while i>=0: p+=B[i][2];i=B[i][1]
    return p
name=[b[0] for b in B];hubs=[('wheel_lf',0),('wheel_lr',0),('wheel_rf',1),('wheel_rr',1)];OUT=[];PART=[];gone=0
# what swings, and on which hinge: the two front doors, the one that slides, the two behind (the right one is called the boot), the bonnet, the wheel
MOVES=dict(door_dside_f=-66,door_pside_f=66,door_dside_r=-100,boot=100,door_pside_r=0,bonnet=50,steeringwheel=0)
def part(i):
    while i>=0:
        if name[i] in MOVES: return name[i]
        i=B[i][1]
    return 'body'
# the switch a lamp hangs on (Car.shader has the list)
LAMP={};SWITCH=dict(headlight=1,taillight=2,brakelight=3,indicator_l=4,indicator_r=5,reversinglight=6)
def switch(i): return next((v for k,v in SWITCH.items() if name[i].startswith(k)),0)
for k in range(J['n']):
    tex=J['shaders'][z[f'{k}_s'][0]]['tex'];t=(tex or ['none'])[0];t=tex[1] if t=='vehicle_generic_smallspecmap' and tex[1].startswith('23') else t;f=z[f'{k}_f'].astype(int);v=z[f'{k}_pos'][:,:3].astype(float);n=z[f'{k}_nor'][:,:3].astype(float);u=z[f'{k}_uv0'].astype(float);tag=str(z[f'{k}_t'])
    if t.startswith('prop_weed') or t in('none','vehicle_genericmud_car'): gone+=len(f);continue
    if t=='cookiesblue' and tag=='body':
        c=v[f].mean(1);p=pieces(f,v);keep=np.ones(len(f),bool)
        if ((abs(c[:,0])<.14)&(c[:,1]>3.1)).any():
            for i in np.unique(p):
                b=v[f[p==i]].reshape(-1,3);lo,hi=b.min(0),b.max(0)
                if lo[0]>-.115 and hi[0]<.125 and lo[1]>3.15 and hi[2]<.137 and lo[2]>-.0625: keep&=p!=i;print('P leaf gone',k,(p==i).sum())
        f=f[keep]
    if tag=='body':
        # the American plates with all that held them, black blocks in front and behind: British ones lie on the paint itself (Plate.cs)
        c=v[f].mean(1);p=pieces(f,v);keep=np.ones(len(f),bool)
        near=((abs(c[:,0])<.2)&(c[:,1]>3.19)&(c[:,2]<-.34))|((c[:,0]>-.62)&(c[:,0]<-.26)&(c[:,1]<-3.77)&(c[:,2]>-.27)&(c[:,2]<-.08))
        for i in np.unique(p[near]):
            b=v[f[p==i]].reshape(-1,3);lo,hi=b.min(0),b.max(0)
            if lo[1]>3.19 and lo[0]>-.16 and hi[0]<.16 and hi[2]<-.34 or hi[1]<-3.77 and lo[0]>-.615 and hi[0]<-.265 and lo[2]>-.265 and hi[2]<-.085: keep&=p!=i
        # nor the maker's star and the two names of the model
        if t=='rgbab6b6b6ff_dark':
            for i in np.unique(p):
                b=v[f[p==i]].reshape(-1,3);lo,hi=b.min(0),b.max(0)
                if hi[1]<-3.79 and lo[2]>.15 and hi[2]<.46 and (hi[2]<.20 or lo[0]>-.08 and hi[0]<.08): keep&=p!=i
        if not keep.all(): print('P badge or holder gone',t,(~keep).sum());f=f[keep]
    if tag=='body':
        w=z[f'{k}_bw'];bone=z[f'{k}_ids'][z[f'{k}_bi'][np.arange(len(w)),w.argmax(1)]] if f'{k}_ids' in z.files else np.zeros(len(v),int);own=np.array([part(b) for b in range(len(B))])[bone[f[:,0]]]
        lit=np.array([switch(b) for b in range(len(B))])[bone[f[:,0]]]
        for p_ in np.unique(own):
            for g_ in np.unique(lit[own==p_]): OUT.append((t,J['shaders'][z[f'{k}_s'][0]]['bucket'],v,n,u,f[(own==p_)&(lit==g_)]));PART.append(str(p_));LAMP[len(OUT)-1]=int(g_)
        continue
    if tag=='part13': continue        # both are the same wheel
    for h,turn in hubs:
        T=np.diag([-1,-1,1]) if turn else np.eye(3);OUT.append(('wheel_'+t,0,v@T.T+world(name.index(h)),n@T.T,u,f));PART.append(h)
print('P left out',gone)
# ---- the Z, its edge followed in the owner's picture, as thick as the leaf was and with its edges broken
m=ZED>.5;m=m[::2,::2];h_,w_=m.shape;P=np.pad(m,2);E={}
for y in range(P.shape[0]-1):
    for x in range(P.shape[1]-1):
        if P[y,x]!=P[y,x+1]: c=((x+1,y),(x+1,y+1));c=c if P[y,x] else c[::-1];E[c[0]]=c[1]
        if P[y,x]!=P[y+1,x]: c=((x+1,y+1),(x,y+1));c=c if P[y,x] else c[::-1];E[c[0]]=c[1]
loops=[]
while E:
    s0=next(iter(E));l=[s0];c=E.pop(s0)
    while c!=s0: l.append(c);c=E.pop(c)
    loops.append(l)
l=np.array(max(loops,key=len),float)
for _ in range(6): l=(np.roll(l,1,0)+l*2+np.roll(l,-1,0))/4
def rdp(p,e):
    if len(p)<3: return p
    a_,b_=p[0],p[-1];d=b_-a_;L=np.hypot(*d);r=p-a_;D=np.abs(d[0]*r[:,1]-d[1]*r[:,0])/L if L>1e-9 else np.hypot(*r.T);i=D.argmax()
    return np.vstack([rdp(p[:i+1],e)[:-1],rdp(p[i:],e)]) if D[i]>e else np.array([a_,b_])
k=len(l)//2;l=np.vstack([rdp(l[:k+1],.5)[:-1],rdp(np.vstack([l[k:],l[:1]]),.5)[:-1]]);l=l-(l.max(0)+l.min(0))/2;l/=np.hypot(*l.T).max();print('P the Z has',len(l),'corners')
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
c=bpy.data.curves.new('z','CURVE');c.dimensions='2D';c.fill_mode='BOTH';sp=c.splines.new('POLY');sp.points.add(len(l)-1)
for i,p in enumerate(l): sp.points[i].co=(p[0]*.082,-p[1]*.082,0,1)
sp.use_cyclic_u=True;c.extrude=.016;c.bevel_depth=.0035;c.bevel_resolution=2;o=bpy.data.objects.new('z',c);sc.collection.objects.link(o);me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()));bpy.data.objects.remove(o)
# (it lies in the flat; stood up it looks forward, and is read from in front; the ring's middle is at .0375 and leans back a little)
me.calc_loop_triangles();V=np.array([v.co for v in me.vertices]);F=np.array([t.vertices for t in me.loop_triangles]);Y=.0375;V=np.stack([-V[:,0],3.222+V[:,2]-V[:,1]*.10,Y+V[:,1]],1);co=V[F].reshape(-1,3)
N=np.array([me.loops[i].normal if hasattr(me.loops[i],'normal') else (0,0,1) for t in me.loop_triangles for i in t.loops]);N=np.stack([-N[:,0],N[:,2],N[:,1]],1);OUT.append(('cookiesblue',0,co,N,np.full((len(co),2),.5),np.arange(len(co)).reshape(-1,3)));PART.append('body');print('P Z',len(F),'triangles')
# and once more on the back, on the disc where the star was
Vb=np.array([v.co for v in me.vertices]);Vb=np.stack([Vb[:,0]*.68,-3.843-Vb[:,2]*.5,.386+Vb[:,1]*.68],1);co=Vb[F].reshape(-1,3);Nb=np.array([me.loops[i].normal for t in me.loop_triangles for i in t.loops]);OUT.append(('cookiesblue',0,co,np.stack([Nb[:,0],-Nb[:,2],Nb[:,1]],1),np.full((len(co),2),.5),np.arange(len(co)).reshape(-1,3)));PART.append('door_dside_r' if (co[:,0].mean()<0) else 'boot')
assert len(PART)==len(OUT)
T_={}
for p_,o_ in zip(PART,OUT): T_[p_]=T_.get(p_,0)+len(o_[5])
print('P parts',T_)
np.savez(O+'van.npz',n=len(OUT),part=np.array(PART),lamp=np.array([LAMP.get(i,0) for i in range(len(OUT))]),bones=json.dumps({b[0]:world(i).tolist() for i,b in enumerate(B)}),hinge=json.dumps({k:world(name.index(k)).tolist() for k in MOVES}),**{f'{i}_{k}':x for i,o in enumerate(OUT) for k,x in zip(('t','b','v','n','u','f'),o)});print('P van',sum(len(o[5]) for o in OUT),'triangles')
# where the plates go: how the bodywork lies there, and how far it bulges
def lies(x0,x1,z0,z1,front):
    best={}
    for t_,b_,v,n,u,f in OUT:
        if b_ or t_.startswith('wheel'): continue
        c=v[f];lo,hi=c.min(1),c.max(1);s=(hi[:,0]>x0)&(lo[:,0]<x1)&(hi[:,2]>z0)&(lo[:,2]<z1)&((lo[:,1]>2.8) if front else (hi[:,1]<-3.4))
        for a_ in c[s]:
            d=np.cross(a_[1]-a_[0],a_[2]-a_[0])
            if abs(d[1])<1e-12: continue
            for gx in np.linspace(x0,x1,9):
                for gz in np.linspace(z0,z1,5):
                    e0,e1,g=a_[1][[0,2]]-a_[0][[0,2]],a_[2][[0,2]]-a_[0][[0,2]],np.array([gx,gz])-a_[0][[0,2]];q=e0[0]*e1[1]-e0[1]*e1[0]
                    if abs(q)<1e-12: continue
                    i,j=(g[0]*e1[1]-g[1]*e1[0])/q,(e0[0]*g[1]-e0[1]*g[0])/q
                    if i<-1e-6 or j<-1e-6 or i+j>1+1e-6: continue
                    y=a_[0][1]+i*(a_[1][1]-a_[0][1])+j*(a_[2][1]-a_[0][1]);k=(round(gx,3),round(gz,3))
                    if k not in best or (y>best[k] if front else y<best[k]): best[k]=y
    return best
PLATES={}
for nm,w in (('front',(-.26,.26,-.48,-.369,True)),('back',(-.697,-.177,-.23,-.119,False))):
    q=lies(*w);print('P',nm,'plate over',len(q),'of 45 spots');zs=sorted({k[1] for k in q});xs=sorted({k[0] for k in q})
    # flat against what stands out furthest of it
    P_=np.array([(k[0],y,k[1]) for k,y in q.items()]);s=1 if nm=='front' else -1;k_=np.polyfit(P_[:,2],P_[:,1],1)[0];k_=max(-.35,min(.35,k_));zc=(w[2]+w[3])/2;side=0 if nm=='front' else -.049;y=(s*(P_[:,1]-k_*(P_[:,2]-zc)-side*(P_[:,0]-(w[0]+w[1])/2))).max()*s+s*.003;PLATES[nm]=(((w[0]+w[1])/2,y,zc),-math.atan(k_));print('P plate',nm,np.round(PLATES[nm][0],4),'leans',round(math.degrees(PLATES[nm][1]),1))
    for z_ in zs[::-1]: print('P  ',z_,[round(float(q.get((x,z_),9)),3) for x in xs])
if A[0]=='-': sys.exit()
# ---- to look at
M={}
def look(t,b):
    if (t,b) in M: return M[t,b]
    m=M[t,b]=bpy.data.materials.new(t);m.use_nodes=True;q=m.node_tree;s=q.nodes['Principled BSDF'];w=t.replace('wheel_','');p=O+'sign.png' if w.startswith('23') else f'{S}tex/{w}.png';s.inputs['Roughness'].default_value=.25 if w.startswith(('23','cookies')) else .5
    if os.path.exists(p): i=q.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(p);q.links.new(i.outputs[0],s.inputs['Base Color'])
    if os.path.exists(p) and b: q.links.new(i.outputs[1],s.inputs['Alpha'])
    if not os.path.exists(p): s.inputs['Base Color'].default_value=(.03,.03,.033,1) if not b else (.02,.025,.03,1);s.inputs['Alpha'].default_value=.55 if b else 1
    if 'smallspec' in t: s.inputs['Base Color'].default_value=(.45,.46,.48,1);s.inputs['Metallic'].default_value=1
    return m
OPEN='open' in A;A=[a for a in A if a!='open']
def swung(p,v,n):
    if not OPEN or p not in MOVES: return v,n
    h=world(name.index(p));g=math.radians(MOVES[p])
    if p=='door_pside_r': return v+np.array([.10,-1.25,0]),n
    c,s=math.cos(g),math.sin(g);Q=np.array([[1,0,0],[0,c,-s],[0,s,c]]) if p=='bonnet' else np.array([[c,-s,0],[s,c,0],[0,0,1]]);return (v-h)@Q.T+h,n@Q.T
for (t,b,v,n,u,f),p_ in zip(OUT,PART):
    v,n=swung(p_,v,n)
    me=bpy.data.meshes.new('m');me.from_pydata(v.tolist(),[],f.tolist());me.uv_layers.new().data.foreach_set('uv',np.column_stack([u[f.ravel()][:,0],1-u[f.ravel()][:,1]]).astype(np.float32).ravel());me.materials.append(look(t,b));me.normals_split_custom_set([tuple(x) for x in n[f.ravel()]]);o=bpy.data.objects.new('m',me);sc.collection.objects.link(o)
def plate(mid,lean,front):
    bpy.ops.mesh.primitive_cube_add(size=1,location=mid);o=bpy.context.object;o.scale=(.52,.004,.111);o.rotation_euler=(lean,0,0 if front else -.049);m=bpy.data.materials.new('p');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.85,.86,.84,1) if front else (1,.55,0,1);o.data.materials.append(m)
    c=bpy.data.curves.new('t','FONT');c.body='AB76 CDE';c.size=.105;c.align_x='CENTER';c.align_y='CENTER';x=bpy.data.objects.new('t',c);x.location=(mid[0],mid[1]+(.0025 if front else -.0025),mid[2]);x.rotation_euler=(math.pi/2+lean,0,math.pi if front else -.049);m=bpy.data.materials.new('k');m.diffuse_color=(0,0,0,1);m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.01,.01,.01,1);c.materials.append(m);sc.collection.objects.link(x)
if len(PLATES)==2: plate(*PLATES['front'],True);plate(*PLATES['back'],False)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.70,.80,.9,1);w.node_tree.nodes['Background'].inputs[1].default_value=.8
bpy.ops.mesh.primitive_plane_add(size=60,location=(0,0,-.84));turn,up=float(A[1]),float(A[2]);far=float(A[3]) if len(A)>3 else 9.5;at=Vector([float(x) for x in A[4:7]]) if len(A)>6 else Vector((0,0,.45))
x=bpy.data.lights.new('s','SUN');x.energy=3;x.angle=.05;o=bpy.data.objects.new('s',x);o.rotation_euler=(.8,.1,math.radians(turn+40));sc.collection.objects.link(o)
c=bpy.data.cameras.new('c');c.lens=48;o=bpy.data.objects.new('c',c);t,e=math.radians(turn),math.radians(up);d=Vector((math.sin(t)*math.cos(e),-math.cos(t)*math.cos(e),math.sin(e)));o.location=at+d*far;o.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(o);sc.camera=o
sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=False;sc.cycles.max_bounces=5;sc.cycles.transparent_max_bounces=12;sc.view_settings.view_transform='Standard';sc.render.resolution_x,sc.render.resolution_y=1000,620;sc.render.image_settings.file_format='JPEG';sc.render.filepath=A[0];bpy.ops.render.render(write_still=True)
