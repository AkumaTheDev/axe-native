# The jetpack every player wears in 00 and dead (dead's content/gear/jetpack/view.ts: its sizes and colours, x across, y up, z out of the back), with round tanks, pipes, bolts and seams for close views.
import bpy,bmesh,sys,math,os
sys.path.insert(0,os.path.expanduser('~/projects/axe-native/blender'));import gun
gun.C.update(shell=('b4552a',.55,0),can=('9aa1a8',.72,1),brass=('a8813c',.75,1),scorch=('2a2b2d',.4,1),strap=('3c3a35',.12,0),bolt=('c9c2b4',.8,1),hole=('0b0a09',.05,0))
def smooth3(P,k=6):
    o=[]
    for i in range(len(P)-1):
        p=[P[max(0,i-1)],P[i],P[i+1],P[min(len(P)-1,i+2)]]
        for j in range(k): t=j/k;o.append(tuple(.5*(2*p[1][q]+(p[2][q]-p[0][q])*t+(2*p[0][q]-5*p[1][q]+4*p[2][q]-p[3][q])*t*t+(3*p[1][q]-p[0][q]-3*p[2][q]+p[3][q])*t**3) for q in range(3)))
    return o+[P[-1]]
def tube(bm,c,P,r,n=10):
    from mathutils import Vector
    col=bm.loops.layers.float_color['Col'];h,s,m=c;rgb=gun.lin(h);P=[gun.B(*p) for p in P];rs=[]
    for i,p in enumerate(P):
        d=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized();u=d.cross(Vector((0,1,0))).normalized();v=d.cross(u);rs.append([bm.verts.new(p+u*math.cos(a)*r+v*math.sin(a)*r) for a in[k/n*math.tau for k in range(n)]])
    for a,b in zip(rs,rs[1:]):
        for i in range(n):
            f=bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i]));f.smooth=True
            for l in f.loops: l[col]=(*rgb,s*.5+.5)
def build():
    bm,box,lathe,rnd,smooth=gun.kit();S=.082
    box('shell',(0,0,-.045),(.29,.36,.055),0,.02);box('shell',(0,.075,.03),(.235,.05,.15),0,.014)
    for s in(-1,1):
        box('strap',(s*.1,0,-.085),(.042,.33,.028),0,.008);box('bolt',(s*.1,.10,-.10),(.05,.026,.008),0,.003)
        for y in(-.15,.15): rnd('bolt',(s*.125,y,-.014),'z',.012,.009,12)
        prof=[(-.09,.050),(-.085,.062),(-.07,.068),(.17,.068)]+[(.17+.068*math.sin(a),.068*math.cos(a)) for a in[i/7*math.pi/2 for i in range(1,8)]];prof[-1]=(prof[-1][0],.004)
        lathe('can',(s*S,0,.035),'y',prof,36)
        for y in(-.045,.135): lathe('scorch',(s*S,y,.035),'y',[(-.006,.0685),(-.005,.071),(.005,.071),(.006,.0685)],36)
        lathe('brass',(s*S,-.125,.035),'y',smooth([(-.0225,.052),(-.012,.060),(.01,.060),(.0225,.066)],3),32)
        lathe('scorch',(s*S,-.19,.035),'y',smooth([(.0425,.034),(.02,.036),(-.01,.043),(-.0425,.050)],4),32,False);lathe('hole',(s*S,-.19,.035),'y',[(-.0425,.047),(-.01,.040),(.03,.030)],32)
        lathe('brass',(s*S,.245,.035),'y',[(-.012,.016),(.004,.016),(.008,.011),(.018,.011),(.02,.008)],20)
        # fuel pipe from the cap down to the middle
        P=[(s*S,.262,.035),(s*S*.6,.285,.035),(s*S*.18,.262,.04),(s*.012,.20,.05),(s*.012,.10,.062)]
        tube(bm,gun.C['brass'],smooth3(P),.0075)
    rnd('scorch',(0,.085,.108),'z',.02,.03,28);rnd('bolt',(0,.085,.119),'z',.006,.022,28);box('trigger',(0,.09,.123),(.004,.022,.003),-.0)
    me=bpy.data.meshes.new('jetpack__gun');bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free();me.set_sharp_from_angle(angle=math.radians(38));o=bpy.data.objects.new('jetpack__gun',me);bpy.context.scene.collection.objects.link(o);return o
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True);o=build();o.data.calc_loop_triangles();print('P jetpack',len(o.data.loop_triangles),[round(x,3) for x in o.dimensions]);gun.out('jetpack',o)
    sc=bpy.context.scene;w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.77,.8,1)
    mt=bpy.data.materials.new('g');mt.use_nodes=True;t=mt.node_tree;p=t.nodes['Principled BSDF'];v=t.nodes.new('ShaderNodeVertexColor');v.layer_name='Col';t.links.new(v.outputs[0],p.inputs[0]);p.inputs['Roughness'].default_value=.35;o.data.materials.append(mt)
    l=bpy.data.objects.new('l',bpy.data.lights.new('l','SUN'));l.data.energy=3;l.rotation_euler=(.8,.5,0);sc.collection.objects.link(l);c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(c);sc.camera=c
    from mathutils import Vector
    c.location=(.45,.95,.35);c.rotation_euler=(-Vector(c.location)+Vector((0,0,.03))).to_track_quat('-Z','Y').to_euler();sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=False;sc.render.resolution_x=sc.render.resolution_y=420;sc.render.filepath='/tmp/claude-0/s/088478064063/scratchpad/g/jet.png';bpy.ops.render.render(write_still=True)
    bpy.ops.wm.open_mainfile(filepath='/root/projects/axe-native/source/hero_game.blend');B=bpy.data.objects['Body'];q=[B.matrix_world@v.co for v in B.data.vertices]
    for z in(.55,.6,.65,.7,.75,.8): b=[x.y for x in q if abs(x.z-z)<.03 and abs(x.x)<.09];print('P body depth at',z,round(min(b),3),round(max(b),3))
