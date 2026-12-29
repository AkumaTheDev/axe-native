# 00's rifle and RPG-7 for the game: every part is read from 00's own items (things/gun/items/*.ron, metres; x right, y up, -z muzzle)
# and rounded for close views; what moves (bolt, magazine, warhead) is a mesh of its own. Colour in the vertices, alpha = shine
# (over a half: metal), and the first picture coordinate says what it is made of: 0 plain, 1 wood, 2 worn steel.
import bpy,bmesh,re,os,math,sys
from mathutils import Vector
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import gun
ITEMS=os.path.expanduser('~/projects/00/things/gun/items/')
# shine, metal, stuff
STUFF={'565e66':(.62,1,2),'17191c':(.30,0,0),'22262b':(.52,1,2),'9aa1a8':(.80,1,2),'7a4a2c':(.40,0,1),'8f4f2a':(.44,0,1),
 '5f6660':(.5,1,0),'8e9a86':(.36,0,0),'4c5249':(.4,1,0),'2c2f33':(.52,1,2),'1b1d20':(.36,0,0),'8a5a2e':(.40,0,1),'4e3218':(.34,0,1),'25282c':(.46,1,2),'3a3d42':(.55,1,2),'7a4c24':(.40,0,1)}
def parts(name):
    s=re.sub(r'//.*','',open(ITEMS+name+'.ron').read());s=s[s.index('parts:'):];s=s[s.index('[')+1:]
    out=[];i=0
    while True:
        m=re.compile(r'\s*,?\s*(Box|Cyl|Round|Lathe|Profile)\(').match(s,i)
        if not m: return out
        j=m.end();d=1
        while d: d+={'(':1,')':-1}.get(s[j],0);j+=1
        b=s[m.end():j-1];g={'kind':m[1]}
        for k,v in re.findall(r'(\w+):\s*(\[.*?\]|\([^()]*\)|"[^"]*"|[-\d.]+)',b,re.S):
            g[k]=v.strip('"') if v[0]=='"' else eval(v)
        out.append(g);i=j
class Kit:
    def __init__(k):
        k.bm=bmesh.new();k.col=k.bm.loops.layers.float_color.new('Col');k.uv=k.bm.loops.layers.uv.new('UVMap')
    def paint(k,fs,rgb,smooth=True):
        s,m,w=STUFF[rgb];c=gun.lin(rgb)
        for f in fs:
            f.smooth=smooth
            for l in f.loops: l[k.col]=(*c,s*.5+.5 if m else s*.98*.5);l[k.uv].uv=(w,0)
    def solid(k,t,rgb,f):
        vs=[k.bm.verts.new(gun.B(*f(v.co))) for v in t.verts];t.verts.index_update()
        k.paint([k.bm.faces.new([vs[v.index] for v in q.verts]) for q in t.faces],rgb);t.free()
    def box(k,c,size,roll,rgb,bev=None):
        t=bmesh.new();bmesh.ops.create_cube(t,size=1);bmesh.ops.scale(t,verts=t.verts,vec=size);b=bev or min(min(size)*.24,.006)
        if b>.0004: bmesh.ops.bevel(t,geom=t.edges[:],offset=b,segments=2 if min(size)>.012 else 1,profile=.6,affect='EDGES')
        a,b=math.cos(roll),math.sin(roll);k.solid(t,rgb,lambda p:(p.x+c[0],p.y*a-p.z*b+c[1],p.y*b+p.z*a+c[2]))
    def lathe(k,c,ax,at,rgb,n=28,cap=True):
        rs=[]
        for a,r in at:
            q=[]
            for i in range(n):
                u,v=math.cos(i/n*math.tau)*r,math.sin(i/n*math.tau)*r;p={'x':(a,u,v),'y':(u,a,v),'z':(u,v,a)}[ax];q.append(k.bm.verts.new(gun.B(*(p[j]+c[j] for j in range(3)))))
            rs.append(q)
        k.paint([k.bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for a,b in zip(rs,rs[1:]) for i in range(n)],rgb)
        if cap: k.paint([k.bm.faces.new(rs[0]),k.bm.faces.new(rs[-1])],rgb,False)
    def round(k,c,ax,h,r,rgb,n=24): e=min(h*.12,r*.16);k.lathe(c,ax,[(-h/2,r-e),(-h/2+e,r),(h/2-e,r),(h/2,r-e)],rgb,n)
    # an outline in (z,y) with its corners rounded, w thick, its rims rounded over
    def profile(k,at,w,rgb,corner=.012,rim=.3):
        pts=[Vector(p) for p in at];o=[];n=len(pts)
        for i,p in enumerate(pts):
            a,b=pts[i-1]-p,pts[(i+1)%n]-p;e=min(corner,a.length*.4,b.length*.4);p0,p1=p+a.normalized()*e,p+b.normalized()*e
            for j in range(4): t=j/3;o.append(p0*(1-t)**2+p*2*t*(1-t)+p1*t*t)
        t=bmesh.new();vs=[t.verts.new((-w/2,q.y,q.x)) for q in o];f=t.faces.new(vs);bmesh.ops.recalc_face_normals(t,faces=[f])
        r=bmesh.ops.extrude_face_region(t,geom=[f]);bmesh.ops.translate(t,verts=[v for v in r['geom'] if isinstance(v,bmesh.types.BMVert)],vec=(w,0,0))
        bmesh.ops.recalc_face_normals(t,faces=t.faces);es=[e for e in t.edges if abs(e.verts[0].co.x-e.verts[1].co.x)<1e-6]
        b=min(w*rim,.008)
        if b>.0006: bmesh.ops.bevel(t,geom=es,offset=b,segments=3 if w>.02 else 1,profile=.5,affect='EDGES',clamp_overlap=True)
        k.solid(t,rgb,lambda p:(p.x,p.y,p.z))
    def part(k,g):
        rgb=g['rgb'].lstrip('#');q=g['kind']
        if q=='Box': k.box(g['c'],g['size'],g.get('roll',0),rgb)
        elif q in('Cyl','Round'): k.round(g['c'],g['along'],g['h'],g['r'],rgb,28 if g['r']>.02 else 18)
        elif q=='Lathe': at=g['at'];k.lathe(g['c'],g['along'],gun.kit()[4](at,3),rgb,32)
        else: k.profile(g['at'],g['w'],rgb)
    def out(k,name):
        bmesh.ops.recalc_face_normals(k.bm,faces=k.bm.faces);me=bpy.data.meshes.new(name);k.bm.to_mesh(me);k.bm.free();me.set_sharp_from_angle(angle=math.radians(38))
        o=bpy.data.objects.new(name+'__gun',me);bpy.context.scene.collection.objects.link(o);me.calc_loop_triangles();print('P',name,len(me.loop_triangles),[round(x,3) for x in o.dimensions]);return o
def rifle():
    P=parts('rifle');bolt,mag=[17,18],[20];assert len(P)==29,len(P)
    b=Kit()
    # the hollow muzzle: a ring round a dark bore instead of a disc
    for i,g in enumerate(P):
        if i in bolt+mag+[2]: continue
        b.part(g)
    b.lathe((0,.03,-.476),'z',[(-.002,.0062),(.03,.006)],'17191c',16)
    # what the real one also has: ribs pressed into the cover, rivets, grooves in the handguards, the buttplate's screws
    for i in range(6): b.round((0,.04,-.075+i*.027),'z',.006,.0262,'22262b',28)
    for s in(-1,1):
        for z,y in((-.085,.0),(.085,.024),(.09,-.006),(-.06,.026)): b.round((s*.0252,y,z),'x',.003,.004,'565e66',12)
        for i in range(3): b.box((s*.0228,.018-i*.012,-.2),(.003,.0035,.13),0,'4e3218',.0008)
    for y in(.012,-.05): b.round((0,y,.43),'z',.003,.0045,'565e66',12)
    # the light under it hangs from the gas block
    b.box((0,-.018,-.302),(.012,.026,.016),0,'17191c',.002);b.box((0,-.036,-.302),(.031,.031,.012),0,'17191c',.004)
    os_=[b.out('body')]
    k=Kit()
    for i in bolt: k.part(P[i])
    os_.append(k.out('bolt'))
    # the magazine: 00's outline bent into one curve, with its pressed ribs and floor plate
    k=Kit();n=9;rgb=P[20]['rgb'].lstrip('#')
    top=[(.018,-.012),(-.058,-.012)];end=[(-.052-.036,-.21),(-.124,-.195)]
    fr=lambda t:(.018*(1-t)**2+2*t*(1-t)*.0-.066*t*t,-.012-.186*t);bk=lambda t:(-.058*(1-t)**2-2*t*(1-t)*.074-.128*t*t,-.012-.172*t)
    F=[fr(i/n) for i in range(n+1)];K=[bk(i/n) for i in range(n+1)]
    k.profile([F[0]]+F[1:]+K[::-1],P[20]['w']*.9,rgb,.004,.28)
    for s in(-1,1):
        for u in(.25,.5,.75):
            for i in range(1,n-1):
                a=Vector(F[i]).lerp(Vector(K[i]),u);c=Vector(F[i+1]).lerp(Vector(K[i+1]),u);m=(a+c)/2;d=c-a
                k.box((s*.0138,m.y,m.x),(.0032,d.length*1.12,.006),math.atan2(d.x,d.y),rgb,.001)
    a,c=Vector(F[-1]),Vector(K[-1]);m=(a+c)/2;d=c-a;k.box((0,m.y,m.x),(.032,.008,d.length*1.1),math.atan2(d.y,-d.x),'22262b',.002)
    os_.append(k.out('mag'));return os_
def rpg():
    P=parts('rpg');b=Kit()
    for i,g in enumerate(P):
        if i in(0,1,2) or g['kind']=='Lathe' and g['at'][0]==(.22,.03): continue
        b.part(g)
    # the venturi is hollow; so is the tube when the warhead has gone
    b.lathe((0,0,0),'z',gun.kit()[4]([(.22,.03),(.27,.033),(.31,.04),(.345,.05),(.37,.06),(.39,.07),(.4,.074)],3)+[(.402,.072),(.392,.066),(.36,.052),(.31,.034),(.24,.024)],'25282c',36,False)
    b.round((0,0,.236),'z',.01,.026,'17191c');b.round((0,0,-.6305),'z',.002,.0262,'17191c',28)
    for s in(-1,1):
        for z in(-.15,-.09,-.03,.1,.14): b.box((s*.0372,0,z),(.004,.012,.004),0,'4e3218',.001)
    o=[b.out('body')];k=Kit()
    for g in P[:3]: k.part(g)
    k.round((0,0,-.80),'z',.006,.0466,'4c5249',32);k.round((0,0,-.70),'z',.008,.0462,'4c5249',32)
    # its fins, folded along the tail
    for i in range(4):
        a=i*math.pi/2+.785;k.box((math.cos(a)*.0215,math.sin(a)*.0215,-.655),(.006,.006,.04),0,'4c5249',.001)
    # the motor behind, seen when it flies
    k.lathe((0,0,0),'z',[(-.64,.018),(-.30,.018),(-.292,.014)],'4c5249',18)
    o.append(k.out('round'));return o
def out(name,os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=gun.M+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',colors_type='LINEAR',path_mode='STRIP')
def look(os_,path,wide,at):
    s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=12;s.cycles.use_denoising=False;s.render.resolution_x,s.render.resolution_y=1100,520;s.view_settings.view_transform='Standard'
    w=bpy.data.worlds.new('w');s.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.5,.55,.6,1)
    m=bpy.data.materials.new('m');m.use_nodes=True;q=m.node_tree;v=q.nodes.new('ShaderNodeVertexColor');v.layer_name='Col';p=q.nodes['Principled BSDF'];q.links.new(v.outputs[0],p.inputs['Base Color']);p.inputs['Roughness'].default_value=.45
    for o in os_: o.data.materials.append(m)
    l=bpy.data.lights.new('l','SUN');l.energy=3;l.angle=.2;o=bpy.data.objects.new('l',l);s.collection.objects.link(o);o.rotation_euler=(math.radians(40),0,math.radians(-60))
    c=bpy.data.cameras.new('c');c.type='ORTHO';c.ortho_scale=wide;o=bpy.data.objects.new('c',c);s.collection.objects.link(o);s.camera=o
    for i,d in enumerate((Vector((-1,.0,.0)),Vector((-.8,-.55,.45)))):
        o.location=Vector(at)+d*3;o.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();s.render.filepath=f'{path}{i}.png';bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    to=sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else None
    for name,f,wide,at in(('rifle',rifle,1.02,(0,-.03,-.06)),('rpg',rpg,1.45,(0,-.27,-.03))):
        bpy.ops.wm.read_factory_settings(use_empty=True);o=f();out(name,o)
        if to: look(o,to+name,wide,at)
