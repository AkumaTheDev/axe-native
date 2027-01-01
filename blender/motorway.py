# The M1's furniture, life size in metres, after CD 127, CD 377 and the Traffic Signs Manual: the concrete step barrier of the central reserve
# (900 high, 542 wide at its foot), one bay of a beam-and-slab bridge with its edge beam and steel parapet, its pier, the gantry over the lanes
# with the lane signals, the marker post and the emergency telephone. x is along (the barrier, the bridge), z up.
#   blender.sh -b --python motorway.py -- <out folder> [look|game]
# Concrete and zinc are laid on by metres (uv = metres / 3 and metres), with the shade of the corners in the points' colour: sharp from close by.
import bpy,bmesh,math,sys,os,time
from mathutils import Vector,Matrix
A=sys.argv[sys.argv.index('--')+1:];OUT=A[0];WHAT=A[1] if len(A)>1 else 'look';HERE=os.path.dirname(os.path.abspath(__file__));SRC=HERE+'/../source/roads/';os.makedirs(OUT,exist_ok=True);T0=time.time()
say=lambda *a:print('MW',round(time.time()-T0,1),*a,flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;PI=math.pi;M=Matrix.Translation;Rot=lambda d,a:Matrix.Rotation(math.radians(d),4,a)
import json
SIGNS=json.load(open(SRC+'signs.json'))
MATS=['concrete','zinc','paint','black','orange','white','lens','red','sign','lit','board'];mats={n:bpy.data.materials.new(n) for n in MATS}
class Shape:
    def __init__(s,name): s.name=name;s.b=bmesh.new();s.mats=[];s.signs=[]
    def m(s,n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def face(s,v,n,smooth=True):
        if len({tuple(round(c,6) for c in q.co) for q in v})<3: return
        try: f=s.b.faces.new(v)
        except ValueError: return
        f.material_index=s.m(n);f.smooth=smooth;return f
    def box(s,X,size,n,bev=.01,seg=2,cut=0):
        t=bmesh.new();bmesh.ops.create_cube(t,size=1);bmesh.ops.scale(t,vec=size,verts=t.verts)
        if bev: bmesh.ops.bevel(t,geom=t.edges[:],offset=bev,segments=seg,profile=.5,affect='EDGES')
        for ax in range(3):
            k=int(size[ax]/cut) if cut else 0
            for i in range(1,k+1):
                c=[0,0,0];c[ax]=-size[ax]/2+size[ax]*i/(k+1);no=[0,0,0];no[ax]=1;bmesh.ops.bisect_plane(t,geom=t.verts[:]+t.edges[:]+t.faces[:],plane_co=c,plane_no=no)
        vs={v:s.b.verts.new(X@v.co) for v in t.verts}
        for f in t.faces: s.face([vs[v] for v in f.verts],n)
        t.free()
    def run(s,prof,x0,x1,n,cut=.5,close=False,ends=True,X=Matrix()):
        # an outline (y,z) drawn along x
        k=max(1,round((x1-x0)/cut));R=[[s.b.verts.new(X@Vector((x0+(x1-x0)*i/k,y,z))) for y,z in prof] for i in range(k+1)];c=len(prof)
        for a,b in zip(R,R[1:]):
            for j in range(c if close else c-1): s.face([a[j],b[j],b[(j+1)%c],a[(j+1)%c]],n)
        if ends: s.face(R[0],n);s.face(R[-1][::-1],n)
    def turn(s,X,prof,n,seg=24):
        rows=[]
        for r,z in prof: rows.append([s.b.verts.new(X@Vector((r*math.cos(t),r*math.sin(t),z))) for t in[2*PI*k/seg for k in range(seg)]] if r>1e-6 else [s.b.verts.new(X@Vector((0,0,z)))]*seg)
        for a,b in zip(rows,rows[1:]):
            for i in range(seg): j=(i+1)%seg;s.face([a[i],a[j],b[j],b[i]],n)
    def bar(s,a,b,w,h,n,bev=.006):
        # a square tube from a to b
        a,b=Vector(a),Vector(b);d=b-a;X=Matrix.Translation((a+b)/2)@d.to_track_quat('X','Z').to_matrix().to_4x4();s.box(X,(d.length,w,h),n,bev,1)
    def bolt(s,X,r=.016,h=.014): s.turn(X,[(r*1.7,0),(r*1.7,.003),(r,.003),(r,h),(0,h)],'zinc',6)
    def sign(s,n,x,z,y,what='sign',size=None):
        # a face of the sheet of signs, looked at from -y, its middle at x,z
        u0,v0,u1,v1,w,h=SIGNS[n]
        if size: w=h=size
        s.signs.append((u0,v0,u1,v1,x-w/2,x+w/2,z-h/2,z+h/2,y,what));return w,h
    def done(s):
        s.m('zinc');[s.m(q[-1]) for q in s.signs]
        bmesh.ops.remove_doubles(s.b,verts=s.b.verts,dist=1e-5);bmesh.ops.recalc_face_normals(s.b,faces=s.b.faces);bmesh.ops.triangulate(s.b,faces=s.b.faces);me=bpy.data.meshes.new(s.name);s.b.to_mesh(me);o=bpy.data.objects.new(s.name,me);sc.collection.objects.link(o)
        for n in s.mats: me.materials.append(mats[n])
        uv=me.uv_layers.new(name='UVMap').data
        # by metres, from whichever side it is seen
        for p in me.polygons:
            n=p.normal;ax=max(range(3),key=lambda i:abs(n[i]));k=1/3 if me.materials[p.material_index].name=='concrete' else 1
            for i in p.loop_indices:
                c=me.vertices[me.loops[i].vertex_index].co;uv[i].uv=((c.y if ax==0 else c.x)*k,(c.y if ax==2 else c.z)*k)
        if s.signs:
            q=bmesh.new();q.from_mesh(me);U=q.loops.layers.uv.active
            for u0,v0,u1,v1,x0,x1,z0,z1,y,what in s.signs:
                f=q.faces.new([q.verts.new(c) for c in((x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1))]);f.material_index=s.m(what);f.normal_update()
                for l,c in zip(f.loops,((u0,v0),(u1,v0),(u1,v1),(u0,v1))): l[U].uv=c
            bmesh.ops.triangulate(q,faces=q.faces);q.to_mesh(me);q.free()
        me.set_sharp_from_angle(angle=math.radians(35));say(s.name,'tris',len(me.polygons),[round(v,2) for v in o.dimensions]);return o
def barrier():
    s=Shape('barrier');h=[(.271,0),(.271,.030),(.262,.045),(.207,.238),(.196,.250),(.178,.258),(.172,.270),(.112,.872),(.104,.890),(.088,.900)]
    s.run(h+[(-y,z) for y,z in h[::-1]],-1.494,1.494,'concrete',.3)
    # the gap to the next one, sealed a little way in; and the slots the water runs through
    s.run([(y*.955,z*.99) for y,z in h+[(-y,z) for y,z in h[::-1]]],-1.5,1.5,'black',3)
    for x in(-.75,.75):
        for g in(-1,1): s.box(M((x,g*.262,.030)),(.30,.03,.055),'black',.008)
    return s.done()
DECK=5.3+1.1 # half the bridge's width: half the road with its footways, then the edge beam
def bay(high=1.0):
    # three metres of bridge: the slab, six beams under it, on either side the edge beam with its drip, the string course and the parapet
    s=Shape('bay');w=DECK
    for g in(-1,1):
        p=[(w-.52,.06),(w-.52,.17),(w-.50,.19),(w-.02,.205),(w,.185),(w,-.50),(w-.02,-.52),(w-.10,-.52),(w-.105,-.495),(w-.14,-.495),(w-.145,-.52),(w-.24,-.52),(w-.26,-.50),(w-.26,-.24),(w-.60,-.20)]
        s.run([(g*y,z) for y,z in p],-1.492,1.492,'concrete',.5);s.run([(g*(y-.006),z-.004) for y,z in p],-1.5,1.5,'black',3)
        # the post on its foot plate, the three rails with the joint sleeve, and the mesh's top tube
        y=g*(w-.26);s.box(M((0,y,.212)),(.30,.24,.022),'zinc',.004)
        for a in(-.11,.11):
            for b in(-.08,.08): s.bolt(M((a,y+b,.223)),.011,.030)
        s.run([(-.045,0),(.045,0),(.045,.010),(.006,.012),(.006,.068),(.045,.070),(.045,.080),(-.045,.080),(-.045,.070),(-.006,.068),(-.006,.012),(-.045,.010)],0,high+.02,'zinc',.5,True,True,M((-.04,y,.222))@Rot(-90,'Y')@Rot(0,'X'))
        for z,a,b in((.36,.075,.075),(.72,.075,.075),(1.02,.10,.11)):
            s.box(M((0,y-g*.085,.222+z)),(3.0,a,b),'zinc',.012,2,1.0);s.box(M((.9,y-g*.085,.222+z)),(.34,a+.008,b+.008),'zinc',.012,2)
            for q in(-.11,-.04,.04,.11): s.bolt(M((.9+q,y-g*(.085+a/2+.004),.222+z))@Rot(90*g,'X'),.008,.010)
    # (the road on it is lower at its edges than in its middle: the slab keeps well under that)
    s.box(M((0,0,-.19)),(2.99,2*w-.9,.14),'concrete',0,1,.9)
    for g in(-1,1): s.run([(g*3.42,-.15),(g*3.42,.085),(g*3.45,.105),(g*3.60,.11),(g*3.61,.10),(g*(w-.52),.135),(g*(w-.52),-.15)],-1.494,1.494,'concrete',.5)
    for i in range(6):
        y=(i-2.5)*1.92;f=[(.48,-.22),(.48,-.27),(.10,-.36),(.10,-.66),(.26,-.76),(.26,-.90),(.245,-.915)];s.run([(y+a,z) for a,z in f]+[(y-a,z) for a,z in f[::-1]],-1.5,1.5,'concrete',.75,False,False)
    return s.done()
def pier(high=4.95):
    # in the middle of the reserve: three round columns on a plinth, the crosshead with its bearings
    s=Shape('pier');w=DECK-.35
    p=[(-.55,-.95),(-.55,-1.55),(-.42,-1.78),(.42,-1.78),(.55,-1.55),(.55,-.95)];s.run(p,-w,w,'concrete',.6,True,True,Rot(90,'Z'))
    for i in range(6): s.box(M((0,(i-2.5)*1.92,-.932)),(.42,.42,.045),'black',.006);s.box(M((0,(i-2.5)*1.92,-.945)),(.60,.55,.03),'zinc',.006)
    for y in(-3.7,0,3.7): s.turn(M((0,y,0)),[(.40,-high-1.4),(.40,-high),(.40,-4),(.40,-3),(.40,-2.2),(.40,-1.86),(.43,-1.80),(.43,-1.76)],'concrete',36)
    s.box(M((0,0,-high-.35)),(1.25,9.6,1.1),'concrete',.03,2,.9)
    return s.done()
def seat():
    # where the bridge ends on the bank: the wall the beams lie on, with its wings
    # (x towards the other end of the bridge: it stands in the bank, a metre in from where the bridge begins)
    s=Shape('seat');w=DECK-.1;s.box(M((1.4,0,-2.2)),(1.0,2*w,2.5),'concrete',.02,2,.8)
    # the footways end in a block of stone, the parapets in a pillar, from which the crash rail leads on
    for g in(-1,1):
        s.box(M((-.2,g*4.93,-.4)),(.44,2.98,1.07),'concrete',.03,3,.7);s.box(M((-.2,g*6.1,.56)),(.5,.56,1.26),'concrete',.035,3,.6);s.box(M((-.2,g*6.1,1.23)),(.6,.66,.12),'concrete',.03,3)
    for i in range(6): s.box(M((1.5,(i-2.5)*1.92,-.932)),(.42,.42,.045),'black',.006)
    return s.done()
SPAN=17.6 # from leg to leg: three lanes, the strip, the shoulder and a metre of verge
def gantry():
    s=Shape('gantry');H=6.35;D=.62;T=1.15
    for x in(-SPAN/2,SPAN/2):
        s.box(M((x,0,.10)),(1.5,1.5,.9),'concrete',.03,2,.7);s.box(M((x,0,.57)),(.78,.98,.05),'zinc',.006)
        for a in(-.31,.31):
            for b in(-.41,-.14,.14,.41): s.bolt(M((x+a,b,.595)),.022,.06)
        for y in(-D/2,D/2): s.box(M((x,y,.58+(H+T-.48)/2)),(.25,.25,H+T-.50),'zinc',.016,2,1.5)
        k=6
        for i in range(k):
            z0=.75+(H-.85)*i/k;z1=.75+(H-.85)*(i+1)/k;s.bar((x,-D/2 if i%2 else D/2,z0),(x,D/2 if i%2 else -D/2,z1),.09,.09,'zinc')
        for z in(.7,H*.5,H-.1): s.bar((x,-D/2,z),(x,D/2,z),.10,.10,'zinc')
        for g in(-1,1): s.box(M((x+g*0,g*(D/2+.13),.80)),(.02,.20,.42),'zinc',.003)
    for y in(-D/2,D/2):
        for z in(H,H+T): s.box(M((0,y,z)),(SPAN+.5,.17,.17),'zinc',.012,2,1.4)
    n=14
    for i in range(n+1):
        x=-SPAN/2+SPAN*i/n
        for y in(-D/2,D/2):
            s.bar((x,y,H),(x,y,H+T),.07,.07,'zinc')
            if i<n: X=SPAN/n;s.bar((x if i%2 else x+X,y,H),(x+X if i%2 else x,y,H+T),.07,.07,'zinc')
        for z in(H,H+T):
            s.bar((x,-D/2,z),(x,D/2,z),.06,.06,'zinc')
            if i<n: s.bar((x,-D/2 if i%2 else D/2,z),(x+SPAN/n,D/2 if i%2 else -D/2,z),.05,.05,'zinc')
    # the walkway behind the signs, its grating and its rail
    s.box(M((0,D/2+.42,H-.02)),(SPAN-.6,.62,.045),'zinc',.004,1,1.5)
    for z in(.55,1.08): s.box(M((0,D/2+.72,H+z)),(SPAN-.6,.045,.045),'zinc',.01,1,2)
    for i in range(9): x=-SPAN/2+.4+(SPAN-.8)*i/8;s.bar((x,D/2+.72,H),(x,D/2+.72,H+1.1),.045,.045,'zinc');s.bar((x,D/2,H-.08),(x,D/2+.74,H-.05),.08,.08,'zinc')
    return s.done()
def signal():
    # the signal over each lane: a black box with a grid of lamps under its peak and an amber lamp in each corner, looked at from -y
    s=Shape('lane');w,h,d=1.52,1.52,.34;s.box(M((0,d/2,0)),(w,d,h),'black',.03,3);s.box(M((0,-.004,0)),(w-.10,.02,h-.10),'black',.006)
    s.box(M((0,-.20,h/2+.01)),(w+.02,.42,.022),'black',.006)
    for g in(-1,1): s.box(M((g*(w/2+.005),-.13,h*.18)),(.022,.27,h*.64),'black',.006)
    for g in(-1,1):
        for k in(-1,1): s.turn(M((g*.62,-.012,k*.62))@Rot(90,'X'),[(.085,0),(.085,.035),(.075,.035),(.072,.012)],'black',24);s.turn(M((g*.62,-.018,k*.62))@Rot(90,'X'),[(.072,0),(.055,.010),(.03,.016),(0,.018)],'lens',24)
    s.sign('lit60',0,0,-.016,'lit',1.10)
    for z in(-.45,.45): s.box(M((0,d+.05,z)),(1.1,.10,.09),'zinc',.008)
    for g in(-1,1): s.box(M((g*.42,d+.05,0)),(.09,.10,1.25),'zinc',.008)
    return s.done()
def marker():
    # the marker post of the hard shoulder, every hundred metres: white, its black band, the telephone and the arrow on its face, a red stud to those who drive up
    s=Shape('marker');s.box(M((0,0,.50)),(.125,.030,1.06),'white',.012,3,.3);s.box(M((0,0,.93)),(.127,.032,.10),'red',.003);s.box(M((0,-.002,.40)),(.127,.032,.012),'black',.001)
    return s.done()
def phone():
    # the emergency telephone: an orange box on a post, its hood and its door, turned to those who walk up facing the traffic
    s=Shape('phone');s.turn(M((0,0,0)),[(.07,-.3),(.07,1.0)],'zinc',20);s.box(M((0,0,.02)),(.36,.36,.06),'concrete',.01)
    s.box(M((0,0,1.33)),(.42,.36,.72),'orange',.03,4);s.box(M((0,-.03,1.715)),(.47,.47,.05),'orange',.016,3);s.box(M((0,-.183,1.34)),(.34,.012,.56),'black',.008);s.box(M((0,-.190,1.47)),(.30,.010,.22),'white',.004)
    s.box(M((.13,-.200,1.25)),(.030,.030,.13),'zinc',.008);s.box(M((-.03,-.195,1.20)),(.14,.016,.14),'zinc',.006)
    for i in range(5): s.box(M((-.03,-.205,1.155+i*.022)),(.10,.004,.007),'black',0)
    return s.done()
def rail():
    # the steel crash rail of the verge: a pressed beam on a post every three metres, its face to the road at -y
    s=Shape('rail');e=.0035;f=[(0,-.155),(-.012,-.150),(-.062,-.118),(-.082,-.098),(-.082,-.066),(-.022,-.030),(-.010,0),(-.022,.030),(-.082,.066),(-.082,.098),(-.062,.118),(-.012,.150),(0,.155)]
    s.run([(y,z+.61) for y,z in f]+[(y+e*2,z+.61) for y,z in f[::-1]],-1.5,1.5,'zinc',1.5,True)
    # the lap where the next one is bolted on
    s.run([(y-e,z+.61) for y,z in f]+[(y+e,z+.61) for y,z in f[::-1]],-.17,.17,'zinc',.34,True)
    for x in(-.11,.11):
        for z in(-.082,.082): s.bolt(M((x,-.084,.61+z))@Rot(90,'X'),.012,.010)
    for y,w in((.10,.006),(.20,.006)): s.box(M((0,y,.29)),(.11,w,.94),'zinc',.001,1,.5)
    s.box(M((.0,.15,.29)),(.006,.10,.94),'zinc',.001,1,.5);s.box(M((0,.05,.61)),(.12,.10,.20),'zinc',.006);return s.done()
def column():
    # a light column of the central reserve: twelve metres, two arms, a flat lantern on each; it stands in a block of the barrier
    s=Shape('column');H=12
    h=[(.36,0),(.36,.04),(.345,.25),(.32,.90),(.29,.96)];s.run(h+[(-y,z) for y,z in h[::-1]],-.85,.85,'concrete',.4)
    s.box(M((0,0,.975)),(.44,.44,.03),'zinc',.004)
    for a in(-.17,.17):
        for b in(-.17,.17): s.bolt(M((a,b,.99)),.018,.05)
    s.turn(M((0,0,0)),[(.11,.98),(.11,2.5),(.085,2.62),(.045,H-.1),(.045,H+.12),(0,H+.14)],'zinc',20);s.box(M((.108,0,1.75)),(.012,.11,.55),'zinc',.004)
    for g in(-1,1):
        P=[(0,H-.05),(.35,H+.05),(1.1,H+.17),(1.75,H+.22)]
        for a,b in zip(P,P[1:]): s.turn(Matrix.Translation((0,g*a[0],a[1]))@(Vector((0,g*(b[0]-a[0]),b[1]-a[1])).to_track_quat('Z','X').to_matrix().to_4x4()),[(.03,0),(.03,math.dist(a,b)+.01)],'zinc',12)
        s.box(M((0,g*2.02,H+.235)),(.27,.66,.085),'zinc',.03,3);s.box(M((0,g*2.06,H+.188)),(.20,.46,.014),'white',.003)
    return s.done()
BEAM=7.95 # where the boards stand on the gantry
def board(n,sign,post=True):
    # a blue panel on its pale backboard, its foot at 0, held by ribs behind
    s=Shape(n);w,h=s.sign(sign,0,.14+SIGNS[sign][5]/2,-.034);s.box(M((0,0,(h+.28)/2)),(w+.30,.05,h+.28),'board',.004,1)
    for z in(.22,h+.05): s.box(M((0,.06,z)),(w+.2,.07,.06),'zinc',.004,1)
    k=max(2,round(w/1.6))
    for i in range(k): x=(i-(k-1)/2)*(w/k);s.box(M((x,.13,(h+.28)/2-.10)),(.09,.10,h+.30),'zinc',.006,1);s.bar((x,.16,h*.8),(x,.62,-.05),.05,.05,'zinc')
    return s.done()
def plate(n,sign,up=0):
    # a small sign: on the gantry's beam (up 0, its middle at 0), or on posts of its own
    s=Shape(n);w,h=SIGNS[sign][4:];z=up+h/2 if up else 0;s.sign(sign,0,z,-.022);s.box(M((0,0,z)),(w-.006,.04,h-.006),'board',.004,1)
    for g in(-.3,.3): s.box(M((0,.035,z+g*h)),(w*.9,.04,.05),'zinc',.004,1)
    for g in((-.3,.3) if up else ()): s.turn(M((g*w,.09,-.3)),[(.038,0),(.038,z+h/2+.25),(0,z+h/2+.26)],'zinc',14)
    return s.done()
O=[barrier(),bay(),pier(),seat(),gantry(),signal(),marker(),phone(),rail(),column()]+[board(n,n) for n in('north','south','exit0','exit1')]+[plate('j%d'%i,'j%d'%i) for i in range(6)]+[plate('camera','camera')]+[plate('count%d'%i,'count%d'%i,.9) for i in(1,2,3)]+[plate('start','start',1.6),plate('end','end',1.6)]
# ---- the shade of the corners, in the points
def shade(o,samples=48,far=1.2):
    from mathutils.bvhtree import BVHTree
    import random
    random.seed(5);me=o.data;dg=bpy.context.evaluated_depsgraph_get();t=BVHTree.FromObject(o,dg);D=[]
    while len(D)<samples:
        v=Vector((random.gauss(0,1),random.gauss(0,1),random.gauss(0,1)))
        if v.length>.01: D.append(v.normalized())
    ca=me.color_attributes.new('shade','FLOAT_COLOR','CORNER');known={}
    for p in me.polygons:
        for i in p.loop_indices:
            v=me.vertices[me.loops[i].vertex_index].co;n=me.corner_normals[i].vector;key=(tuple(round(c,3) for c in v),tuple(round(c,1) for c in n))
            if key not in known:
                hit=0;q=v+n*.012
                for d in D:
                    e=(d+n).normalized();h=t.ray_cast(q,e,far)
                    if h[0] is not None: hit+=1-h[3]/far*.6
                known[key]=1-.85*hit/samples
            a=known[key];ca.data[i].color=(a,a,a,1)
    say('shade',o.name,len(known))
if WHAT!='fast':
    for o in O: shade(o,48 if len(o.data.polygons)<6000 else 32)
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/motorway.blend')
# ---- into the game: what each face is made of goes beside the shade, so that all of it is one surface; thinner ones for further off
if WHAT=='game':
    one=bpy.data.materials.new('works');all_=[]
    thin=dict(barrier=(.30,.07),bay=(.22,.05),pier=(.18,.05),seat=(.16,.05),gantry=(.30,.10),lane=(.25,.05),marker=(.3,.1),phone=(.3,.08),rail=(.45,.12),column=(.35,.10))
    for o in O:
        me=o.data;ca=me.color_attributes['shade'].data;names=[m.name for m in me.materials]
        for p in me.polygons:
            k=(MATS.index(names[p.material_index])+.5)/16
            for i in p.loop_indices: ca[i].color=(ca[i].color[0],k,0,1)
        me.materials.clear();me.materials.append(one);me.polygons.foreach_set('material_index',[0]*len(me.polygons));n=o.name;o.name=n+'_0';all_.append(o)
        for k,share in enumerate(thin.get(n,(1,1)),1):
            q=o.copy();q.data=me.copy();q.name=f'{n}_{k}';sc.collection.objects.link(q);
            if share==1: all_.append(q);continue
            m=q.modifiers.new('d','DECIMATE');m.ratio=share;m.use_collapse_triangulate=True
            bpy.ops.object.select_all(action='DESELECT');q.select_set(True);bpy.context.view_layer.objects.active=q;bpy.ops.object.modifier_apply(modifier='d');all_.append(q);say(q.name,len(q.data.polygons))
    bpy.ops.object.select_all(action='DESELECT')
    for o in all_: o.select_set(True)
    G=HERE+'/../unity/Assets/Game/'
    bpy.ops.export_scene.fbx(filepath=G+'Models/motorway.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',colors_type='LINEAR',path_mode='STRIP')
    import subprocess
    for a,b in(('diff','diff'),('nor_gl','nor'),('rough','rough')): subprocess.run(['ffmpeg','-v','error','-y','-i',SRC+f'concrete_wall_008_{a}.jpg','-vf','scale=1024:1024:flags=area','-q:v','2',G+f'Textures/concrete_{b}.jpg'],check=True)
say('done')
