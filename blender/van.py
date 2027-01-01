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
for x0,y0,x1,y1 in boxes:
    w=(x1-x0)*1.16;h=w*mh/mw;cx,cy=(x0+x1)/2,(y0+y1)/2;X0,Y0,X1,Y1=int(cx-w/2)-4,int(cy-h/2)-4,int(cx+w/2)+4,int(cy+h/2)+4;t=a[Y0:Y1,X0:X1];paint(t,place(t.shape,WORD,4,4,X1-X0-4,Y1-Y0-4),(1,1,1))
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
name=[b[0] for b in B];hubs=[('wheel_lf',0),('wheel_lr',0),('wheel_rf',1),('wheel_rr',1)];OUT=[];gone=0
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
    if tag=='body': OUT.append((t,J['shaders'][z[f'{k}_s'][0]]['bucket'],v,n,u,f));continue
    if tag=='part13': continue        # both are the same wheel
    for h,turn in hubs:
        T=np.diag([-1,-1,1]) if turn else np.eye(3);OUT.append(('wheel_'+t,0,v@T.T+world(name.index(h)),n@T.T,u,f))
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
N=np.array([me.loops[i].normal if hasattr(me.loops[i],'normal') else (0,0,1) for t in me.loop_triangles for i in t.loops]);N=np.stack([-N[:,0],N[:,2],N[:,1]],1);OUT.append(('cookiesblue',0,co,N,np.full((len(co),2),.5),np.arange(len(co)).reshape(-1,3)));print('P Z',len(F),'triangles')
np.savez(O+'van.npz',n=len(OUT),**{f'{i}_{k}':x for i,o in enumerate(OUT) for k,x in zip(('t','b','v','n','u','f'),o)});print('P van',sum(len(o[5]) for o in OUT),'triangles')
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
for t,b,v,n,u,f in OUT:
    me=bpy.data.meshes.new('m');me.from_pydata(v.tolist(),[],f.tolist());me.uv_layers.new().data.foreach_set('uv',np.column_stack([u[f.ravel()][:,0],1-u[f.ravel()][:,1]]).astype(np.float32).ravel());me.materials.append(look(t,b));me.normals_split_custom_set([tuple(x) for x in n[f.ravel()]]);o=bpy.data.objects.new('m',me);sc.collection.objects.link(o)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.70,.80,.9,1);w.node_tree.nodes['Background'].inputs[1].default_value=.8
bpy.ops.mesh.primitive_plane_add(size=60,location=(0,0,-.84));turn,up=float(A[1]),float(A[2]);far=float(A[3]) if len(A)>3 else 9.5;at=Vector([float(x) for x in A[4:7]]) if len(A)>6 else Vector((0,0,.45))
x=bpy.data.lights.new('s','SUN');x.energy=3;x.angle=.05;o=bpy.data.objects.new('s',x);o.rotation_euler=(.8,.1,math.radians(turn+40));sc.collection.objects.link(o)
c=bpy.data.cameras.new('c');c.lens=48;o=bpy.data.objects.new('c',c);t,e=math.radians(turn),math.radians(up);d=Vector((math.sin(t)*math.cos(e),-math.cos(t)*math.cos(e),math.sin(e)));o.location=at+d*far;o.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(o);sc.camera=o
sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=False;sc.cycles.max_bounces=5;sc.cycles.transparent_max_bounces=12;sc.view_settings.view_transform='Standard';sc.render.resolution_x,sc.render.resolution_y=1000,620;sc.render.image_settings.file_format='JPEG';sc.render.filepath=A[0];bpy.ops.render.render(write_still=True)
