# What the shop map leaves to GTA's own files, made new: the round turquoise tub chair, the office chair behind the desk, and the laptop with the
# melting face on its lid.   blender.sh -b --python seats.py -- [picture]     -> Models/{tub,chair,laptop}_0.fbx, Textures/seats_*.jpg
# Metres as in the game (the shop is .8 of life size). Each faces -y here; its middle on the floor is the origin (the laptop: its base's middle).
import bpy,bmesh,math,sys,os
import numpy as np
from mathutils import Vector,Matrix
R='/root/projects/axe-native/';G=R+'unity/Assets/Game/';S=1024;rng=np.random.default_rng(11)
SEAT=.45;RING=.205
def soft(m,s):
    r=int(s*3)+1;k=np.exp(-.5*(np.arange(-r,r+1)/s)**2);k/=k.sum()
    for ax in(0,1): m=np.apply_along_axis(lambda v:np.convolve(np.pad(v,r,'wrap'),k,'valid'),ax,m)
    return m
def noise(n,s): m=soft(rng.standard_normal((n,n)),s);return (m-m.mean())/m.std()
# ---- the picture: 4 x 4 cells of 256 (row 0 on top)
C=np.zeros((S,S,3));H=np.zeros((S,S));RO=np.full((S,S),.6)
def cell(i,j,w=1,h=1): return slice(j*256,(j+h)*256),slice(i*256,(i+w)*256)
def fill(at,col,rough,grain=0,bump=0,s=1.2):
    a,b=at;h,w=a.stop-a.start,b.stop-b.start;n=noise(256,s);n=np.tile(n,(h//256,w//256));C[a,b]=np.array(col)*(1+grain*n[...,None]);H[a,b]=n*bump;RO[a,b]=rough+.03*n
TURQ,CLOTH,LEATHER,METAL,PLASTIC,ALU,LID,KEYS,SCREEN=(0,0),(1,0),(2,0),(3,0),(0,1),(1,1),(0,2),(2,2),(2,1)
fill(cell(*TURQ),(.02,.74,.90),.42,.012,.05,3);fill(cell(*CLOTH),(.045,.047,.052),.95,.22,.5,.9);fill(cell(*LEATHER),(.050,.050,.054),.52,.10,.55,2.2)
fill(cell(*METAL),(.34,.35,.37),.30,.02,.02);fill(cell(*PLASTIC),(.055,.056,.060),.62,.06,.12);fill(cell(*ALU),(.27,.28,.30),.42,.025,.06,.8);fill(cell(0,2,2,2),(.27,.28,.30),.42,.025,.06,.8)
fill(cell(2,2,2,2),(.27,.28,.30),.42,.025,.06,.8);fill(cell(2,1,2,1),(.012,.013,.016),.25)
# the melting face on the lid (the owner's own logo), white, as large as the maker's mark would be
im=bpy.data.images.load('/root/projects/melting-face-promo/promo/assets/melt-logo.webp');w,h=im.size;a=np.array(im.pixels[:]).reshape(h,w,4)[::-1,:,3]
ys,xs=np.where(a>.5);a=a[ys.min():ys.max()+1,xs.min():xs.max()+1];LW,LH=.310,.205
def lay(mask,x0,y0,x1,y1,col,rough):
    yy,xx=np.mgrid[int(y0):int(y1),int(x0):int(x1)];u=(xx+.5-x0)/(x1-x0)*mask.shape[1]-.5;v=(yy+.5-y0)/(y1-y0)*mask.shape[0]-.5
    i0=np.clip(u.astype(int),0,mask.shape[1]-2);j0=np.clip(v.astype(int),0,mask.shape[0]-2);f=np.clip(u-i0,0,1);g=np.clip(v-j0,0,1)
    m=(mask[j0,i0]*(1-f)+mask[j0,i0+1]*f)*(1-g)+(mask[j0+1,i0]*(1-f)+mask[j0+1,i0+1]*f)*g;m=m[...,None];C[yy,xx]=C[yy,xx]*(1-m)+np.array(col)*m;RO[yy,xx]=RO[yy,xx]*(1-m[...,0])+rough*m[...,0]
hi=.42*512;wi=hi*(a.shape[1]/a.shape[0])*(LH/LW);lay(a,256-wi/2,768-hi/2,256+wi/2,768+hi/2,(.97,.98,.99),.35)
# the keys: five rows and a space bar, sunk in a dark tray, and the touchpad under them
X0,Y0=512,512
def rect(x0,y0,x1,y1,col,ro,up): s=(slice(int(Y0+y0*512),int(Y0+y1*512)),slice(int(X0+x0*512),int(X0+x1*512)));C[s]=col;RO[s]=ro;H[s]=up
rect(.07,.10,.93,.60,(.030,.031,.034),.6,-1.2)
for r in range(6):
    n=14 if r<4 else 12 if r==4 else 0;y=.115+r*.0795
    for k in range(n): x=.08+k*.84/n;rect(x+.004,y+.006,x+.84/n-.004,y+.072,(.085,.087,.093),.55,1)
    if r==5:
        for x0,x1 in((.08,.15),(.15,.22),(.22,.29),(.29,.65),(.65,.72),(.72,.79),(.79,.92)): rect(x0+.004,y+.006,x1-.004,y+.072,(.085,.087,.093),.55,1)
rect(.33,.66,.67,.94,(.235,.245,.262),.30,-.4)
# the screen: the till, only plain bars and panels, no words
def bar(x0,y0,x1,y1,col): C[int(256+y0*256):int(256+y1*256),int(512+x0*512):int(512+x1*512)]=col
bar(.03,.05,.97,.95,(.90,.95,.97));bar(.03,.05,.97,.17,(.03,.62,.72));bar(.05,.22,.30,.90,(.80,.88,.91))
for k in range(5): bar(.07,.27+k*.12,.28,.33+k*.12,(.45,.62,.68) if k else (.03,.62,.72))
for j in range(2):
    for i in range(4): bar(.34+i*.155,.24+j*.34,.47+i*.155,.52+j*.34,(1,1,1));bar(.36+i*.155,.27+j*.34,.45+i*.155,.42+j*.34,[(.03,.62,.72),(.12,.30,.55),(.35,.72,.50),(.55,.80,.86)][(i+j)%4])
def jpg(n,q):
    im=bpy.data.images.new(n,S,S);im.colorspace_settings.name='Non-Color';p=np.ones((S,S,4),np.float32);p[...,:3]=np.clip(q,0,1);im.pixels.foreach_set(p[::-1].ravel());im.filepath_raw=G+'Textures/'+n+'.jpg';im.file_format='JPEG';bpy.context.scene.render.image_settings.quality=92;im.save();return im
dx=(np.roll(H,-1,1)-np.roll(H,1,1))/2;dy=(np.roll(H,-1,0)-np.roll(H,1,0))/2;N=np.stack([-dx*.5,dy*.5,np.ones_like(H)],2);N/=np.linalg.norm(N,axis=2,keepdims=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
I=[jpg('seats_diff',C),jpg('seats_nor',N*.5+.5),jpg('seats_rough',np.repeat(RO[...,None],3,2))]
# ---- the shapes
class Shape:
    def __init__(s): s.b=bmesh.new();s.uv=s.b.loops.layers.uv.new('UVMap')
    def face(s,vs,uv,smooth=True):
        if len(set(vs))<3: return
        try: f=s.b.faces.new(vs)
        except ValueError: return
        f.smooth=smooth
        for l,q in zip(f.loops,uv): l[s.uv].uv=q
    def at(s,c,u,v): return ((c[0]+.03+.94*(u%1.0001))/4,1-(c[1]+.03+.94*(1-v%1.0001))/4)
    def grid(s,P,c,rep=(1,1),close=True):
        # rows of points going round, each cell of the picture mirrored to and fro so no seam shows
        n=len(P[0]);V=[[s.b.verts.new(p) for p in r] for r in P];tri=lambda t:1-abs((t%2)-1)
        for j in range(len(P)-1):
            for i in range(n if close else n-1):
                k=(i+1)%n;q=[(i,j),(i+1,j),(i+1,j+1),(i,j+1)];s.face([V[j][i],V[j][k],V[j+1][k],V[j+1][i]],[s.at(c,tri(a/n*rep[0]),tri(b/(len(P)-1)*rep[1])) for a,b in q])
        return V
    def cap(s,ring,c,flip=False):
        r=ring[::-1] if flip else ring;m=sum((v.co for v in r),Vector())/len(r);k=max((v.co-m).length for v in r);w=s.b.verts.new(m)
        for i in range(len(r)):
            a,b=r[i],r[(i+1)%len(r)];s.face([a,b,w],[s.at(c,.5+(v.co.x-m.x)/k*.48,.5+(v.co.y-m.y)/k*.48) for v in(a,b,w)])
    def tube(s,path,r,c,n=8,ends=True):
        path=[Vector(p) for p in path];rows=[]
        for i,p in enumerate(path):
            d=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized();x=d.cross(Vector((0,0,1)) if abs(d.z)<.9 else Vector((1,0,0))).normalized();y=d.cross(x);q=r[i] if isinstance(r,(list,tuple)) else r
            rows.append([p+x*q*math.cos(t)-y*q*math.sin(t) for t in[2*math.pi*k/n for k in range(n)]])
        V=s.grid(rows,c)
        if ends: s.cap(V[0],c,True);s.cap(V[-1],c)
    def pad(s,X,sx,sy,sz,c,e=.35,nu=20,nv=8,rep=(3,1)):
        # a stuffed cushion: a box with round edges (superellipsoid)
        p=lambda v,k:math.copysign(abs(v)**k,v);rows=[]
        for j in range(nv+1):
            f=-math.pi/2+math.pi*j/nv;rows.append([X@Vector((sx*p(math.cos(f),e)*p(math.cos(t),e),sy*p(math.cos(f),e)*p(math.sin(t),e),sz*p(math.sin(f),.6))) for t in[2*math.pi*(i+.5)/nu for i in range(nu)]])
        s.grid(rows,c,rep)
    def box(s,X,a,b,cells,bev=0):
        # cells: which piece of the picture each side shows (x0,y0,x1,y1 of the whole) for -x +x -y +y -z +z
        P=lambda x,y,z:X@Vector((x,y,z));(x0,y0,z0),(x1,y1,z1)=a,b
        Q=[[(x0,y1,z0),(x0,y0,z0),(x0,y0,z1),(x0,y1,z1)],[(x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)],[(x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1)],[(x1,y1,z0),(x0,y1,z0),(x0,y1,z1),(x1,y1,z1)],[(x0,y1,z0),(x1,y1,z0),(x1,y0,z0),(x0,y0,z0)],[(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)]]
        for q,(u0,v0,u1,v1) in zip(Q,cells): s.face([s.b.verts.new(P(*p)) for p in q],[(u0,1-v1),(u1,1-v1),(u1,1-v0),(u0,1-v0)],False)
    def out(s,name):
        bmesh.ops.remove_doubles(s.b,verts=s.b.verts,dist=1e-6);bmesh.ops.triangulate(s.b,faces=s.b.faces);me=bpy.data.meshes.new(name);s.b.to_mesh(me);o=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(o)
        P=[v.co for v in me.vertices];print('K',name,'tris',len(me.polygons),'from',[round(min(p[k] for p in P),3) for k in range(3)],'to',[round(max(p[k] for p in P),3) for k in range(3)]);return o
def tub():
    s=Shape();n=40;rows=[];inner=[]
    rim=lambda t:.455-.135*math.cos(t)          # low in front (t=0 looks to -y), high behind
    P=lambda t,r,z,back=0:Vector((r*math.sin(t),-r*math.cos(t)+back,z));T=[2*math.pi*i/n for i in range(n)]
    for k,(u,r) in enumerate(((0,.262),(.02,.272),(.18,.312),(.40,.338),(.62,.346),(.82,.340),(.94,.328),(1,.312))): rows.append([P(t,r,u*rim(t)) for t in T])
    s.grid(rows,TURQ,(6,2));s.cap([s.b.verts.new(p) for p in rows[0]],PLASTIC,True)
    # the black bowl: a stuffed lip, the sides going down, the round cushion
    for r,dz in((.312,0),(.306,.012),(.290,.018),(.270,.010),(.252,-.02)): inner.append([P(t,r,rim(t)+dz) for t in T])
    for f in(.35,.7,1): inner.append([P(t,.252-.026*f,(rim(t)-.02)*(1-f)+.262*f) for t in T])
    s.grid(inner,CLOTH,(8,3));cu=[[P(t,r,z) for t in T] for r,z in((.226,.262),(.228,.282),(.214,.303),(.16,.316),(.08,.320))];V=s.grid(cu,CLOTH,(8,2));s.cap(V[-1],CLOTH);bmesh.ops.scale(s.b,vec=(1.14,1.14,1.10),verts=s.b.verts);return s.out('tub__seats')
def chair():
    s=Shape()
    for k in range(5):
        a=2*math.pi*k/5+.3;d=Vector((math.sin(a),-math.cos(a),0));s.tube([d*.03+Vector((0,0,.085)),d*.14+Vector((0,0,.072)),d*.235+Vector((0,0,.058))],[.021,.017,.013],PLASTIC)
        e=Vector((d.y,-d.x,0));c=d*.235+Vector((0,0,.026))
        for g in(-1,1): s.tube([c+e*g*.006,c+e*g*.022],.026,PLASTIC,10)
        s.tube([c+Vector((0,0,.0)),c+Vector((0,0,.036))],.007,METAL,6)
    s.tube([(0,0,.06),(0,0,.25)],.024,PLASTIC,12);s.tube([(0,0,.25),(0,0,SEAT-.06)],.014,METAL,10)
    ring=[(.185*math.sin(t),-.185*math.cos(t),RING-.010) for t in[2*math.pi*i/24 for i in range(25)]];s.tube(ring,.010,METAL,8,False)
    for k in range(3): a=2*math.pi*k/3;s.tube([(0,0,RING-.02),(.185*math.sin(a),-.185*math.cos(a),RING-.010)],.007,METAL,6)
    M=Matrix.Translation;s.pad(M((0,0,SEAT-.066)),.10,.11,.018,PLASTIC,.4,12,4);s.pad(M((0,0,SEAT-.030)),.200,.195,.036,LEATHER,.42,24,8,(4,1))
    # the back leans a little, two cushions over each other, on a bent bar
    B=M((0,.205,SEAT+.02))@Matrix.Rotation(math.radians(-9),4,'X')
    s.tube([(0,.08,SEAT-.066),(0,.21,SEAT-.066),(0,.250,SEAT-.02),B@Vector((0,.045,.10)),B@Vector((0,.045,.26))],[.016,.016,.015,.014,.012],PLASTIC,8)
    s.pad(B@M((0,.004,.145)),.185,.030,.105,LEATHER,.42,24,8,(4,1));s.pad(B@M((0,.006,.345)),.175,.028,.100,LEATHER,.42,24,8,(4,1));s.pad(B@M((0,.030,.245)),.165,.012,.19,PLASTIC,.4,16,6)
    for g in(-1,1):
        s.tube([(g*.15,.03,SEAT-.062),(g*.222,.03,SEAT-.05),(g*.228,.03,SEAT+.03),(g*.228,.03,SEAT+.118)],.011,PLASTIC,8);s.pad(M((g*.226,.01,SEAT+.128)),.024,.10,.012,PLASTIC,.4,12,6)
    return s.out('chair__seats')
def laptop():
    s=Shape();c=lambda x,y,w=1,h=1,e=.02:((x+e)/4,(y+e)/4,(x+w-e)/4,(y+h-e)/4);A=c(1,1);q=[A]*6;D=Matrix.Identity(4);h=.013
    s.box(D,(-LW/2,-LH/2,.001),(LW/2,LH/2,h),[A,A,A,A,A,(1,1,.5,.5)])
    # the lid stands open 108 degrees on the far side: its inside is the screen, its back carries the face
    L=Matrix.Translation((0,-LH/2+.004,h))@Matrix.Rotation(math.radians(18),4,'X');b=.009
    s.box(L,(-LW/2,-.007,0),(LW/2,0,LH),[A,A,(0,.5,.5,1),c(3,0) if 0 else A,A,A]);k=c(0,1)
    s.box(L,(-LW/2+.002,0,.002),(LW/2-.002,.0008,LH-.002),[k]*6);s.box(L,(-LW/2+b,.0008,b*1.6),(LW/2-b,.0014,LH-b),[k,k,k,(.5+.03*.5,.25+.05*.25,.5+.97*.5,.25+.95*.25),k,k])
    s.tube([(-LW*.36,-LH/2+.004,h+.001),(LW*.36,-LH/2+.004,h+.001)],.0045,PLASTIC,8)
    return s.out('laptop__seats')
O=[tub(),chair(),laptop()]
for o,n in zip(O,('tub_0','chair_0','laptop_0')):
    bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=o;o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=G+f'Models/{n}.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP')
if '--' in sys.argv and len(sys.argv)>sys.argv.index('--')+1:
    sc=bpy.context.scene;m=bpy.data.materials.new('m');m.use_nodes=True;t=m.node_tree;q=t.nodes['Principled BSDF'];T=[]
    for i,x in enumerate(I): z=t.nodes.new('ShaderNodeTexImage');z.image=x;x.colorspace_settings.name='sRGB' if i==0 else 'Non-Color';T.append(z)
    t.links.new(T[0].outputs[0],q.inputs['Base Color']);t.links.new(T[2].outputs[0],q.inputs['Roughness']);nm=t.nodes.new('ShaderNodeNormalMap');t.links.new(T[1].outputs[0],nm.inputs[1]);t.links.new(nm.outputs[0],q.inputs['Normal'])
    for o in O: o.data.materials.append(m)
    def put(o,x,y,z,a): p=o.copy();p.location=(x,y,z);p.rotation_euler=(0,0,math.radians(a));sc.collection.objects.link(p)
    tu,ch,la=O;tu.location=(-1.15,0,0);tu.rotation_euler=(0,0,math.radians(25));put(tu,-.35,.15,0,200);ch.location=(.42,.0,0);ch.rotation_euler=(0,0,math.radians(30));put(ch,1.05,.1,0,205)
    bpy.ops.mesh.primitive_cube_add(size=1,location=(1.75,0,.2));bpy.context.object.scale=(.95,.5,.4);la.location=(1.55,-.02,.4);la.rotation_euler=(0,0,math.radians(20));put(la,1.98,0,.4,200);bpy.ops.mesh.primitive_plane_add(size=20)
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam;cam.location=(.45,-3.1,1.55);cam.data.lens=33;cam.rotation_euler=(Vector((.45,0,.30))-cam.location).to_track_quat('-Z','Y').to_euler()
    l=bpy.data.objects.new('l',bpy.data.lights.new('l','AREA'));l.data.energy=110;l.data.size=2.5;l.location=(-1.2,-2,2.8);l.rotation_euler=(Vector((.4,0,.2))-l.location).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(l)
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.85,.9,1);w.node_tree.nodes['Background'].inputs[1].default_value=.55
    sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=False;sc.cycles.max_bounces=3;sc.view_settings.view_transform='Standard';sc.render.resolution_x=1500;sc.render.resolution_y=640;sc.render.filepath=sys.argv[-1];bpy.ops.render.render(write_still=True)
