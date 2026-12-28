# 00's paintball marker, part for part from things/gun/items/paintball.ron (metres; x right, y up, -z muzzle), rounded and smoothed for close views.
# One mesh, colour in the vertices (alpha = how shiny). Also the paint splats and the ball.
import bpy,bmesh,os,math,sys
from mathutils import Vector,Matrix
R=os.path.expanduser('~/projects/axe-native/');M=R+'unity/Assets/Game/Models/'
C={'body':('2b2f36',.62,1),'dark':('111316',.3,0),'grip':('1c1f24',.28,0),'steel':('3b4048',.75,1),'pod':('2f5fb3',.86,0),'band':('14161a',.4,0),'tank':('a9b0b8',.8,1),'trigger':('9aa1a8',.85,1)}
def lin(h): f=lambda v:v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4;return [f(int(h[i:i+2],16)/255) for i in(0,2,4)]
# three.js space to Blender so that Unity shows x right, y up, z = muzzle
def B(x,y,z): return Vector((-x,z,y))
def kit():
    bm=bmesh.new();col=bm.loops.layers.float_color.new('Col')
    def paint(fs,k,smooth):
        h,s,m=C[k];c=lin(h)
        for f in fs:
            f.smooth=smooth
            for l in f.loops: l[col]=(*c,s if not m else s*.5+.5)
    def box(k,c,s,roll=0,bev=None):
        t=bmesh.new();bmesh.ops.create_cube(t,size=1);bmesh.ops.scale(t,verts=t.verts,vec=s);b=bev if bev is not None else min(s)*.22
        if b>.0004: bmesh.ops.bevel(t,geom=t.edges[:],offset=b,segments=2 if min(s)>.02 else 1,profile=.6,affect='EDGES')
        # roll is about x in three.js
        cr,sr=math.cos(roll),math.sin(roll);n0=len(bm.verts);vs=[]
        for v in t.verts: x,y,z=v.co;y,z=y*cr-z*sr,y*sr+z*cr;vs.append(bm.verts.new(B(x+c[0],y+c[1],z+c[2])))
        fs=[bm.faces.new([vs[v.index] for v in f.verts]) for f in t.faces];paint(fs,k,True);t.free()
    def lathe(k,c,ax,at,n=28,cap=True):
        rs=[]
        for a,r in at:
            q=[]
            for i in range(n):
                u,v=math.cos(i/n*math.tau)*r,math.sin(i/n*math.tau)*r;p={'x':(a,u,v),'y':(u,a,v),'z':(u,v,a)}[ax];q.append(bm.verts.new(B(*(p[j]+c[j] for j in range(3)))))
            rs.append(q)
        fs=[bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for a,b in zip(rs,rs[1:]) for i in range(n)]
        paint(fs,k,True)
        if cap: paint([bm.faces.new(rs[0]),bm.faces.new(rs[-1])],k,False)
    def rnd(k,c,ax,h,r,n=24): e=min(h*.12,r*.16);lathe(k,c,ax,[(-h/2,r-e),(-h/2+e,r),(h/2-e,r),(h/2,r-e)],n)
    def smooth(at,k=4):
        o=[]
        for i in range(len(at)-1):
            p=[at[max(0,i-1)],at[i],at[i+1],at[min(len(at)-1,i+2)]]
            for j in range(k):
                t=j/k;o.append(tuple(.5*(2*p[1][q]+(p[2][q]-p[0][q])*t+(2*p[0][q]-5*p[1][q]+4*p[2][q]-p[3][q])*t*t+(3*p[1][q]-p[0][q]-3*p[2][q]+p[3][q])*t**3) for q in(0,1)))
        return o+[at[-1]]
    return bm,box,lathe,rnd,smooth
def build():
    bm,box,lathe,rnd,smooth=kit()
    box('body',(0,.03,0),(.044,.07,.3));rnd('body',(0,.06,0),'z',.3,.022);rnd('body',(0,.03,.15),'x',.044,.035)
    for s in(-1,1):
        box('dark',(s*.0225,.035,-.04),(.004,.014,.14));box('dark',(s*.0225,.008,0),(.004,.006,.26))
        for i in range(5): box('steel',(s*.0232,.035,-.095+i*.027),(.004,.018,.004))
    rnd('steel',(0,.045,-.165),'z',.03,.02);rnd('grip',(0,.045,-.36),'z',.36,.013)
    for i in range(6): rnd('dark',(0,.045,-.40-i*.02),'z',.006,.0136,16)
    # the open tip: a ring with a dark bore
    lathe('steel',(0,.045,-.535),'z',[(-.004,.008),(-.01,.0095),(-.01,.0145),(-.008,.016),(.008,.016),(.01,.0145)],24,False);lathe('dark',(0,.045,-.535),'z',[(-.004,.008),(.03,.0078)],16)
    rnd('body',(0,.095,0),'y',.03,.014);lathe('pod',(0,.17,.06),'z',smooth([(-.15,.025),(-.13,.05),(-.1,.068),(-.05,.075),(.03,.075),(.08,.068),(.11,.05),(.13,.025)]),32)
    rnd('band',(0,.17,.04),'z',.014,.079,32);rnd('band',(0,.17,-.05),'z',.006,.0768,32);rnd('steel',(0,.17,.215),'z',.05,.016);rnd('steel',(0,.17,.245),'y',.03,.016)
    lathe('grip',(0,.07,.245),'y',smooth([(-.1+i*.02,.012 if i%2==0 else .016) for i in range(11)],3),16)
    box('body',(0,-.02,.19),(.03,.03,.06));box('body',(0,-.035,.245),(.05,.05,.07));lathe('tank',(0,-.035,.28),'z',smooth([(0,.022),(.015,.03),(.03,.034),(.2,.034),(.225,.028),(.24,.016)]),28);rnd('steel',(0,-.035,.29),'z',.012,.036,28)
    box('grip',(0,-.075,.1),(.036,.13,.046),-.22,.012);box('body',(0,-.145,.118),(.04,.014,.056),-.22)
    for i in range(4):
        for s in(-1,1): box('dark',(s*.0175,-.05-i*.018,.095+i*.004),(.004,.006,.03),-.22)
    box('grip',(0,-.05,.035),(.01,.008,.08));box('grip',(0,-.028,-.003),(.01,.044,.008));box('trigger',(0,-.028,.04),(.006,.046,.008),-.3)
    lathe('grip',(0,-.06,-.1),'y',smooth([(-.055,.019),(-.04,.022),(-.03,.019),(-.02,.022),(-.01,.019),(0,.022),(.01,.019),(.02,.022),(.03,.019),(.055,.02)],3),24)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);me=bpy.data.meshes.new('gun');bm.to_mesh(me);bm.free()
    me.set_sharp_from_angle(angle=math.radians(38))
    o=bpy.data.objects.new('gun__gun',me);bpy.context.scene.collection.objects.link(o);return o
def out(name,o):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=M+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',colors_type='LINEAR',path_mode='STRIP')
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True);o=build();o.data.calc_loop_triangles();print('P gun',len(o.data.loop_triangles),[round(x,3) for x in o.dimensions]);out('gun',o)
