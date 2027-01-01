# British traffic signals, after the Traffic Signs Manual chapter 6 (Open Government Licence): the three-light head with its backing board and white
# border (diagram 3000), the red and green man (4002.1), the push button box (4003) and the grey post with its cap, door and collar.
# Metres, life size. Each faces -y here; the post stands on the origin, the heads and the box are told from the post's middle at their own height.
#   blender.sh -b --python signals.py -- <out folder> [bake size] [1: also put it into the game]
# Everything has its own piece of one picture, baked with Cycles: grime in the corners, dust on what lies level, the spangle of the zinc.
import bpy,bmesh,math,sys,os,time
from mathutils import Vector,Matrix
A=sys.argv[sys.argv.index('--')+1:];OUT=A[0];SIZE=int(A[1]) if len(A)>1 else 1024;PIC=A[2] if len(A)>2 else ''
SRC='/root/projects/axe-native/source/roads/';os.makedirs(OUT,exist_ok=True);T0=time.time()
say=lambda *a:print('SIG',round(time.time()-T0,1),*a,flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
PI=math.pi;M=Matrix.Translation;Rot=lambda d,a:Matrix.Rotation(math.radians(d),4,a)
# ---- what things are made of. Each gives a colour, a roughness and a height; the lamps' own number goes into the corners' colour
mats={}
CLEAN={'red','amber','green','redman','greenman','face','wait'}
def mat(name,build):
    m=bpy.data.materials.new(name);m.use_nodes=True;t=m.node_tree;t.nodes.clear();N=lambda k,**v:(lambda n:([setattr(n,a,b) for a,b in v.items()],n)[1])(t.nodes.new('ShaderNode'+k))
    L=lambda a,b:t.links.new(a,b)
    col,rough,bump=build(t,N,L);mats[name]=m
    # dust where it faces the sky, grime where little light comes
    geo=N('NewGeometry');sep=N('SeparateXYZ');L(geo.outputs['Normal'],sep.inputs[0]);ao=N('AmbientOcclusion',samples=12);ao.inputs['Distance'].default_value=.09
    no=N('TexNoise');no.inputs['Scale'].default_value=38;no.inputs['Detail'].default_value=6;tc=N('TexCoord');L(tc.outputs['Object'],no.inputs['Vector'])
    up=N('MapRange');up.inputs[1].default_value=.35;up.inputs[2].default_value=1;up.inputs[4].default_value=0 if name in CLEAN else .5;L(sep.outputs['Z'],up.inputs[0])
    du=N('Math',operation='MULTIPLY');L(up.outputs[0],du.inputs[0]);L(no.outputs[0],du.inputs[1])
    dust=N('MixRGB');dust.inputs[2].default_value=(.21,.195,.165,1);L(du.outputs[0],dust.inputs[0]);L(col,dust.inputs[1])
    dk=N('MapRange');dk.inputs[3].default_value=1 if name in CLEAN else .34;dk.inputs[4].default_value=1;dk.inputs[1].default_value=.15;dk.inputs[2].default_value=.95;L(ao.outputs['AO'],dk.inputs[0])
    mul=N('MixRGB',blend_type='MULTIPLY');mul.inputs[0].default_value=1;L(dust.outputs[0],mul.inputs[1]);L(dk.outputs[0],mul.inputs[2])
    bs=N('BsdfPrincipled');bv=N('Bevel',samples=6);bv.inputs['Radius'].default_value=.0016;bp=N('Bump');bp.inputs['Strength'].default_value=.55;bp.inputs['Distance'].default_value=.0012;L(bump,bp.inputs['Height']);L(bv.outputs[0],bp.inputs['Normal'])
    L(mul.outputs[0],bs.inputs['Base Color']);L(rough,bs.inputs['Roughness']);L(bp.outputs[0],bs.inputs['Normal']);out=N('OutputMaterial');L(bs.outputs[0],out.inputs[0])
    em=N('Emission');m['c']=mul.name;m['r']=rough.node.name;m['ro']=list(rough.node.outputs).index(rough);m['e']=em.name;m['b']=bs.name;m['o']=out.name
    return m
def plain(c,r,scale=900,g=.5):
    def f(t,N,L):
        rgb=N('RGB');rgb.outputs[0].default_value=(*c,1);n=N('TexNoise');n.inputs['Scale'].default_value=scale;tc=N('TexCoord');L(tc.outputs['Object'],n.inputs['Vector'])
        big=N('TexNoise');big.inputs['Scale'].default_value=9;big.inputs['Detail'].default_value=5;L(tc.outputs['Object'],big.inputs['Vector']);mr=N('MapRange');mr.inputs[3].default_value=r-.10;mr.inputs[4].default_value=r+.14;mr.inputs[1].default_value=.3;mr.inputs[2].default_value=.7;L(big.outputs[0],mr.inputs[0])
        h=N('Math',operation='MULTIPLY');h.inputs[1].default_value=g;L(n.outputs[0],h.inputs[0]);return rgb.outputs[0],mr.outputs[0],h.outputs[0]
    return f
def galv(t,N,L):
    tc=N('TexCoord');v=N('TexVoronoi');v.inputs['Scale'].default_value=95;L(tc.outputs['Object'],v.inputs['Vector']);sh=N('SeparateColor');L(v.outputs['Color'],sh.inputs[0])
    st=N('Mapping');st.inputs['Scale'].default_value=(30,30,1.1);L(tc.outputs['Object'],st.inputs[0]);n=N('TexNoise');n.inputs['Scale'].default_value=1;n.inputs['Detail'].default_value=7;L(st.outputs[0],n.inputs['Vector'])
    mx=N('Math',operation='ADD');a=N('Math',operation='MULTIPLY');a.inputs[1].default_value=.42;L(sh.outputs[0],a.inputs[0]);b=N('Math',operation='MULTIPLY');b.inputs[1].default_value=.58;L(n.outputs[0],b.inputs[0]);L(a.outputs[0],mx.inputs[0]);L(b.outputs[0],mx.inputs[1])
    cr=N('ValToRGB');cr.color_ramp.elements[0].position=.22;cr.color_ramp.elements[0].color=(.19,.20,.205,1);cr.color_ramp.elements[1].position=.80;cr.color_ramp.elements[1].color=(.40,.415,.42,1);L(mx.outputs[0],cr.inputs[0])
    mr=N('MapRange');mr.inputs[3].default_value=.38;mr.inputs[4].default_value=.62;L(mx.outputs[0],mr.inputs[0]);h=N('Math',operation='MULTIPLY');h.inputs[1].default_value=.25;L(sh.outputs[1],h.inputs[0]);return cr.outputs[0],mr.outputs[0],h.outputs[0]
def board(t,N,L):
    # black with its white border, which goes round the corners
    tc=N('TexCoord');s=N('SeparateXYZ');L(tc.outputs['Object'],s.inputs[0]);rgb=N('RGB');rgb.outputs[0].default_value=(.011,.011,.012,1);no=N('TexNoise');no.inputs['Scale'].default_value=12;L(tc.outputs['Object'],no.inputs['Vector'])
    mr=N('MapRange');mr.inputs[3].default_value=.42;mr.inputs[4].default_value=.60;L(no.outputs[0],mr.inputs[0]);return rgb.outputs[0],mr.outputs[0],no.outputs[0]
def lens(c):
    # the small round pillows a lens is pressed with, and darker towards its rim
    def f(t,N,L):
        tc=N('TexCoord');v=N('TexVoronoi',feature='F1',distance='EUCLIDEAN');v.inputs['Scale'].default_value=82;v.inputs['Randomness'].default_value=0;L(tc.outputs['UV'],v.inputs['Vector'])
        u=N('VectorMath',operation='DISTANCE');u.inputs[1].default_value=(.5,.5,0);L(tc.outputs['UV'],u.inputs[0])
        rim=N('MapRange');rim.inputs[1].default_value=.20;rim.inputs[2].default_value=.5;rim.inputs[3].default_value=1;rim.inputs[4].default_value=.50;L(u.outputs['Value'],rim.inputs[0])
        d=N('MapRange');d.inputs[1].default_value=0;d.inputs[2].default_value=.62;d.inputs[3].default_value=1.0;d.inputs[4].default_value=.60;L(v.outputs['Distance'],d.inputs[0])
        q=N('Math',operation='MULTIPLY');L(rim.outputs[0],q.inputs[0]);L(d.outputs[0],q.inputs[1]);rgb=N('RGB');rgb.outputs[0].default_value=(*c,1);mx=N('MixRGB',blend_type='MULTIPLY');mx.inputs[0].default_value=1;L(rgb.outputs[0],mx.inputs[1]);L(q.outputs[0],mx.inputs[2])
        ro=N('Value');ro.outputs[0].default_value=.16;return mx.outputs[0],ro.outputs[0],d.outputs[0]
    return f
def image(file,rough,keep=None):
    def f(t,N,L):
        tc=N('TexCoord');i=N('TexImage');i.image=bpy.data.images.load(SRC+file,check_existing=True);i.extension='EXTEND';L(tc.outputs['UV'],i.inputs[0]);ro=N('Value');ro.outputs[0].default_value=rough
        if keep is None: return i.outputs[0],ro.outputs[0],ro.outputs[0]
        # a man: bright in his own colour on nearly black glass
        s=N('SeparateColor');L(i.outputs[0],s.inputs[0]);d=N('Math',operation='SUBTRACT');a,b=(0,1) if keep=='r' else (1,0);L(s.outputs[a],d.inputs[0]);L(s.outputs[b],d.inputs[1]);g=N('Math',operation='MULTIPLY',use_clamp=True);g.inputs[1].default_value=4.5;L(d.outputs[0],g.inputs[0])
        mx=N('MixRGB');mx.inputs[1].default_value=(.010,.010,.011,1);mx.inputs[2].default_value=(.95,.035,.02,1) if keep=='r' else (.02,.90,.34,1);L(g.outputs[0],mx.inputs[0]);return mx.outputs[0],ro.outputs[0],ro.outputs[0]
    return f
mat('poly',plain((.016,.0165,.018),.50));mat('hood',plain((.010,.010,.011),.72));mat('rubber',plain((.012,.012,.012),.8));mat('steel',plain((.42,.43,.44),.33,1400,.15));mat('galv',galv);mat('board',board)
mat('white',plain((.74,.75,.74),.38,500,.3));mat('red',lens((1,.045,.02)));mat('amber',lens((1,.42,.02)));mat('green',lens((.02,.95,.42)))
mat('redman',image('man_red.png',.14,'r'));mat('greenman',image('man_green.png',.14,'g'));mat('face',image('push_face.png',.28));mat('wait',image('push_face.png',.2));mat('lamp',plain((.5,.5,.5),.3))
# ---- the shapes
class Shape:
    def __init__(s,name): s.name=name;s.b=bmesh.new();s.uv=s.b.loops.layers.uv.new('own');s.id=s.b.faces.layers.int.new('which');s.mats=[]
    def m(s,n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def face(s,v,n,lamp=0,uv=None,smooth=True):
        if len({tuple(round(c,7) for c in q.co) for q in v})<3: return
        try: f=s.b.faces.new(v)
        except ValueError: return
        f.material_index=s.m(n);f.smooth=smooth;f[s.id]=lamp
        if uv:
            for l,q in zip(f.loops,uv): l[s.uv].uv=q
        return f
    def box(s,X,size,n,bev=.004,seg=3,lamp=0):
        # a box with round edges, its middle where X says
        t=bmesh.new();bmesh.ops.create_cube(t,size=1);bmesh.ops.scale(t,vec=size,verts=t.verts)
        if bev: bmesh.ops.bevel(t,geom=t.edges[:],offset=bev,segments=seg,profile=.5,affect='EDGES')
        vs={v:s.b.verts.new(X@v.co) for v in t.verts}
        for f in t.faces: s.face([vs[v] for v in f.verts],n,lamp)
        t.free()
    def slab(s,X,w,h,d,r,n,seg=6,edge=.0012):
        # a flat sheet with round corners in the plane x z, its front at y=0
        ring=[]
        for cx,cz,a0 in((w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)):
            for k in range(seg+1): a=math.radians(a0+90*k/seg);ring.append((cx+r*math.cos(a),cz+r*math.sin(a)))
        def inner(e): return [(x*(1-2*e/w),z*(1-2*e/h)) for x,z in ring]
        R=[[s.b.verts.new(X@Vector((x,y,z))) for x,z in q] for q,y in((inner(edge),0),(ring,edge),(ring,d-edge),(inner(edge),d))]
        k=len(ring)
        for a,b in zip(R,R[1:]):
            for i in range(k): s.face([a[i],b[i],b[(i+1)%k],a[(i+1)%k]],n)
        s.face(R[0][::-1],n);s.face(R[-1],n);return ring
    def frame(s,X,w,h,r,t,n,seg=6):
        # a flat band round the edge of a sheet, just proud of it
        def ring(w,h,r): return [(cx+r*math.cos(a),cz+r*math.sin(a)) for cx,cz,a0 in((w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)) for a in[math.radians(a0+90*k/seg) for k in range(seg+1)]]
        o,i=ring(w,h,r),ring(w-2*t,h-2*t,max(r-t,.004));O=[s.b.verts.new(X@Vector((x,0,z))) for x,z in o];I=[s.b.verts.new(X@Vector((x,0,z))) for x,z in i];k=len(o)
        for j in range(k): s.face([O[j],I[j],I[(j+1)%k],O[(j+1)%k]][::-1],n)
    def turn(s,X,prof,n,seg=32,a0=0,a1=360,lamp=0,close=True):
        # turned round the z of X: (radius, height) from first to last
        full=a1-a0>=360;c=seg if full else seg+1;rows=[]
        for r,z in prof: rows.append([s.b.verts.new(X@Vector((r*math.cos(t),r*math.sin(t),z))) for t in[math.radians(a0+(a1-a0)*k/seg) for k in range(c)]] if r>1e-6 else [s.b.verts.new(X@Vector((0,0,z)))]*c)
        for a,b in zip(rows,rows[1:]):
            for i in range(seg): j=(i+1)%c;s.face([a[i],a[j],b[j],b[i]],n,lamp)
        return rows
    def disc(s,X,r,bulge,n,lamp,seg=36,rings=6,look=None):
        # a lens: bulging, its picture laid straight on it from the front (-y)
        rows=[]
        for k in range(rings+1): q=r*k/rings;rows.append([s.b.verts.new(X@Vector((q*math.cos(t),-bulge*(1-(k/rings)**2),q*math.sin(t)))) for t in[2*PI*i/seg for i in range(seg)]] if k else [s.b.verts.new(X@Vector((0,-bulge,0)))]*seg)
        u=lambda k,i:(.5+.5*k/rings*math.cos(2*PI*i/seg),.5+.5*k/rings*math.sin(2*PI*i/seg))
        for k in range(rings):
            for i in range(seg): j=(i+1)%seg;s.face([rows[k][i],rows[k][j],rows[k+1][j],rows[k+1][i]] if k else [rows[0][0],rows[1][j],rows[1][i]][::-1],n,lamp,[u(k,i),u(k,i+1),u(k+1,i+1),u(k+1,i)] if k else [u(0,0),u(1,i+1),u(1,i)][::-1])
    def hood(s,X,r,n,long=.20,seg=34,thick=.0028):
        # the visor: a sheet bent round the lens, open below, its lower edges cut back
        V=[]
        for k in range(seg+1):
            a=math.radians(90-128+256*k/seg);off=abs(math.degrees(a)-90);l=long*(1 if off<52 else 1-.80*((off-52)/76)**.85);c,t=math.cos(a),math.sin(a)
            row=[]
            for q,y in((r,0),(r,-l*.5),(r,-l),(r+thick,-l),(r+thick,-l*.5),(r+thick,0)): row.append(s.b.verts.new(X@Vector((q*c,y+(-y)*.0,q*t+y*.10))))
            V.append(row)
        for a,b in zip(V,V[1:]):
            for j in range(5): s.face([a[j],b[j],b[j+1],a[j+1]],n)
        for e in(V[0],V[-1]): s.face([e[0],e[1],e[4],e[5]],n);s.face([e[1],e[2],e[3],e[4]],n)
    def done(s):
        bmesh.ops.remove_doubles(s.b,verts=s.b.verts,dist=1e-6);bmesh.ops.recalc_face_normals(s.b,faces=s.b.faces);bmesh.ops.triangulate(s.b,faces=s.b.faces);me=bpy.data.meshes.new(s.name);lamp=[f[s.id] for f in s.b.faces];s.b.to_mesh(me);o=bpy.data.objects.new(s.name,me);sc.collection.objects.link(o)
        for n in s.mats: me.materials.append(mats[n])
        ca=me.color_attributes.new('lamp','FLOAT_COLOR','CORNER')
        for p in me.polygons:
            for i in p.loop_indices: ca.data[i].color=(lamp[p.index]*.1,0,0,1)
        me.set_sharp_from_angle(angle=math.radians(38));say(s.name,'tris',len(me.polygons));return o
ASP=.305;FRONT=-.215
def aspect(s,X,lensname,lamp,hood=True,flat=False):
    # one light: the housing, its door with the seam round it, the collar, the lens, the visor, hinges and catches. Its middle is X, the door's face y=0
    s.box(X@M((0,.062,0)),(.292,.112,ASP-.003),'poly',.016,4);s.box(X@M((0,.003,0)),(.284,.022,ASP-.012),'poly',.007,3)
    F=X@Rot(90,'X');s.turn(F,[(.118,.004),(.118,.016),(.1155,.0185),(.109,.0185),(.1065,.016),(.1065,.0)],'poly',40)
    s.disc(X@M((0,-.0098,0)),.1068,.004 if flat else .015,lensname,lamp)
    if hood: s.hood(X@M((0,-.010,0)),.1135,'hood')
    for g in(-1,1):
        for z in(-.095,.095): s.turn(X@M((-.146,.004,z+g*.011)),[(0,-.009),(.0062,-.009),(.0062,.009),(0,.009)],'poly',10)
    for z in(-.095,.095):
        s.box(X@M((.147,-.001,z)),(.012,.020,.026),'poly',.003,2);s.turn(X@M((.140,-.010,z))@Rot(90,'X'),[(.0078,0),(.0078,.005),(.0064,.007),(0,.007)],'steel',14)
    s.box(X@M((0,.121,0)),(.20,.010,.18),'poly',.004,2)
def bracket(s,z,far,w=.05):
    # round the post, and the arm to the head
    s.turn(M((0,0,z-.026)),[(.0572,0),(.0665,0),(.0685,.002),(.0685,.050),(.0665,.052),(.0572,.052)],'galv',28)
    for g in(-1,1):
        s.box(M((g*.078,0,z)),(.026,.030,.046),'galv',.003,2)
        for k in(-1,1): s.turn(M((g*.080,-.018*1,z+k*.012))@Rot(90,'X'),[(.0068,0),(.0068,.006),(0,.006)],'steel',6)
    s.box(M((0,-(.060+far)/2,z)),(w,far-.050,.034),'galv',.005,2)
def head():
    s=Shape('head');H=3*ASP
    for k,(n,l) in enumerate((('red',1),('amber',2),('green',3))): aspect(s,M((0,FRONT,ASP*(1-k))),n,l)
    B=M((0,FRONT+.030,0));w,h,r=.45,H+.155,.045;s.slab(B,w,h,.003,r,'board');s.frame(B@M((0,-.0006,0)),w-.006,h-.006,r-.003,.030,'white')
    for x in(-.185,.185):
        for z in(-.44,-.15,.15,.44): s.turn(B@M((x*.93,0,z))@Rot(90,'X'),[(.0062,0),(.0062,.0028),(.004,.0042),(0,.0042)],'steel',10)
    for z in(-H/2-.022,H/2+.022): s.turn(M((0,FRONT+.066,z)),[(0,-.020),(.030,-.020),(.033,-.016),(.033,.016),(.030,.020),(0,.020)],'galv',20);bracket(s,z,.175)
    return s.done()
def men():
    s=Shape('men')
    for k,(n,l) in enumerate((('redman',4),('greenman',5))): aspect(s,M((0,FRONT,ASP*(.5-k))),n,l,True,True)
    for z in(-ASP-.022,ASP+.022): s.turn(M((0,FRONT+.066,z)),[(0,-.020),(.030,-.020),(.033,-.016),(.033,.016),(.030,.020),(0,.020)],'galv',20);bracket(s,z,.175)
    return s.done()
def push():
    # the box: 138 by 224 on the drawing; its face lies a little back in a frame, the button in a steel ring under the picture
    s=Shape('push');w,h=.150,.2435;y=-.125;s.box(M((0,y+.032,0)),(w,.060,h),'poly',.010,4);s.box(M((0,-.0735,0)),(.095,.040,.15),'poly',.006,2)
    fw,fh=w-.020,h-.020
    def sheet(n,lamp,x0,z0,x1,z1,y_):
        P=[(x0,z0),(x1,z0),(x1,z1),(x0,z1)];s.face([s.b.verts.new(M((0,y_,0))@Vector((x,0,z))) for x,z in P],n,lamp,[(.5+x/w,.5+z/h) for x,z in P],False)
    sheet('face',0,-fw/2,-fh/2,fw/2,fh/2,y-.0006-.0)
    Z=lambda v:h*(.5-v);sheet('wait',6,-.054,Z(.449),.053,Z(.313),y-.0012)
    b=M((0,y,Z(.877)))@Rot(90,'X');s.turn(b,[(.0205,0),(.0205,.004),(.0190,.0062),(.0155,.0062),(.0150,.0035),(.0150,.0035)],'steel',32);s.turn(b,[(.0146,.0),(.0146,.0068),(.0130,.0086),(.007,.0096),(0,.0098)],'steel',28)
    # the cone below that turns when one may cross
    s.turn(M((.035,y+.030,-h/2)),[(.0075,0),(.0075,-.006),(.0100,-.008),(.0100,-.022),(.0055,-.034),(0,-.0345)],'steel',16)
    for x in(-1,1):
        for z in(-1,1): s.turn(M((x*(w/2-.006),y+.0035,z*(h/2-.006)))@Rot(90,'X'),[(.0034,0),(.0034,.0042),(0,.0046)],'steel',8)
    for z in(-.085,.085): s.turn(M((0,0,z-.012)),[(.0572,0),(.0640,0),(.0655,.0015),(.0655,.0225),(.0640,.024),(.0572,.024)],'galv',28)
    return s.done()
def post(high=3.62):
    s=Shape('post');R=.05715
    s.turn(M((0,0,0)),[(R,-.30),(R,.02),(R,.5),(R,1.2),(R,2.0),(R,2.8),(R,high)],'galv',32)
    s.turn(M((0,0,high-.03)),[(R,0),(.0625,0),(.0640,.002),(.0640,.034),(.0600,.046),(.046,.058),(.024,.066),(0,.068)],'rubber',32)
    # the collar where it stands in its socket, and the door to the wires
    s.turn(M((0,0,-.02)),[(.118,0),(.118,.030),(.113,.036),(.078,.040),(.070,.052),(.0655,.075),(R,.077)],'rubber',32)
    s.turn(M((0,0,.45)),[(R,0),(.0598,.002),(.0612,.006),(.0612,.334),(.0598,.338),(R,.34)],'galv',14,-125,-55)
    for z in(.49,.75): s.turn(M((0,-.0605,z))@Rot(90,'X'),[(.0095,0),(.0095,.0030),(.0075,.0042),(.0038,.0042),(.0038,.0015),(0,.0015)],'steel',16)
    return s.done()
O=[head(),men(),push(),post()]
# ---- one picture for all four
for o in O:
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;me=o.data;uv=me.uv_layers.new(name='UVMap');me.uv_layers.active=uv
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=0,scale_to_bounds=False);bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT')
for o in O: o.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.object.mode_set(mode='OBJECT')
# what is looked at gets more of it, the long plain post less
import numpy as np
for o in O:
    me=o.data;u=np.zeros(len(me.loops)*2);L_=me.uv_layers['UVMap'].data;L_.foreach_get('uv',u);u=u.reshape(-1,2);names=[m.name for m in me.materials]
    for p in me.polygons:
        n=names[p.material_index];k=3.2 if n in('face','wait') else 1.7 if n in('red','amber','green','redman','greenman') else .55 if o.name=='post' and n=='galv' else 1
        for i in p.loop_indices: u[i]*=k
    L_.foreach_set('uv',u.ravel())
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.pack_islands(rotate=True,margin=.0025,shape_method='AABB');bpy.ops.object.mode_set(mode='OBJECT');say('packed')
# ---- baking
sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.use_denoising=False;sc.render.bake.margin=6;sc.world=bpy.data.worlds.new('w')
def bake(name,kind,samples):
    im=bpy.data.images.new(name,SIZE,SIZE,float_buffer=False);im.colorspace_settings.name='sRGB' if kind=='c' else 'Non-Color';sc.cycles.samples=samples
    for m in mats.values():
        t=m.node_tree;n=t.nodes.get('BAKE') or t.nodes.new('ShaderNodeTexImage');n.name='BAKE';n.image=im;t.nodes.active=n;out=t.nodes[m['o']];em=t.nodes[m['e']]
        if kind=='n': t.links.new(t.nodes[m['b']].outputs[0],out.inputs[0]);continue
        src=t.nodes[m['c']].outputs[0] if kind=='c' else t.nodes[m['r']].outputs[m['ro']];t.links.new(src,em.inputs[0]);t.links.new(em.outputs[0],out.inputs[0])
    bpy.ops.object.select_all(action='DESELECT')
    for o in O: o.data.uv_layers.active=o.data.uv_layers['UVMap'];o.data.uv_layers['UVMap'].active_render=False;o.data.uv_layers['own'].active_render=True
    for o in O:
        # (one after another: each only darkens its own corners)
        for q in O: q.hide_render=q is not o
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        bpy.ops.object.bake(type='NORMAL' if kind=='n' else 'EMIT',use_clear=False,margin=6)
    im.filepath_raw=OUT+f'/signals_{name}.png';im.file_format='PNG';im.save();say('baked',name);return im
I=[bake('diff','c',24),bake('nor','n',12),bake('rough','r',2)]
for o in O: o.hide_render=False;o.data.uv_layers['own'].active_render=False;o.data.uv_layers['UVMap'].active_render=True
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/signals.blend')
# ---- into the game: each as it is, thinner from some metres off, and a few faces far away; the same picture on all
if PIC:
    G='/root/projects/axe-native/unity/Assets/Game/';all_=[]
    for o in O:
        o.data.uv_layers.remove(o.data.uv_layers['own']);a=o.data.attributes.get('which');o.data.attributes.remove(a) if a else None;n=o.name;o.name=n+'_0'
        for k,share in((1,.20),(2,.05)):
            q=o.copy();q.data=o.data.copy();q.name=f'{n}_{k}';sc.collection.objects.link(q);m=q.modifiers.new('d','DECIMATE');m.ratio=share;m.use_collapse_triangulate=True
            bpy.ops.object.select_all(action='DESELECT');q.select_set(True);bpy.context.view_layer.objects.active=q;bpy.ops.object.modifier_apply(modifier='d');all_.append(q)
        all_.append(o)
    one=bpy.data.materials.new('signals')
    for o in all_: o.data.materials.clear();o.data.materials.append(one);o.data.polygons.foreach_set('material_index',[0]*len(o.data.polygons));say('into the game',o.name,len(o.data.polygons))
    bpy.ops.object.select_all(action='DESELECT')
    for o in all_: o.hide_render=False;o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=G+'Models/signals.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',colors_type='LINEAR',path_mode='STRIP')
    sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=93
    import subprocess
    for k,small in(('diff',SIZE),('nor',SIZE//2),('rough',SIZE//4)): subprocess.run(['ffmpeg','-v','error','-y','-i',OUT+f'/signals_{k}.png','-vf',f'scale={small}:{small}:flags=area','-q:v','2','-pix_fmt','yuvj444p',G+f'Textures/signals_{k}.jpg'],check=True)
say('done')
