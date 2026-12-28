# Step 1 look test: Schizo character in a misty pine forest at sunrise. Everything from code.
#   blender.sh -b --python forest.py -- <out.png> <width> <samples>
import bpy,os,sys,math,random
from mathutils import Vector,Matrix,Euler,noise
R=os.path.expanduser('~/projects/axe-native/');PH=R+'source/ph/'
a=sys.argv[sys.argv.index('--')+1:];OUT,W,SPP=a[0],int(a[1]),int(a[2]);OPT=a[3:]
random.seed(11);bpy.ops.wm.read_factory_settings(use_empty=True);S=bpy.context.scene;C=S.collection
def load(name,ext='gltf'):
    old=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=PH+f'{name}/{name}.{ext}');return [o for o in bpy.data.objects if o not in old]
def lib(name):
    r={}
    for o in load(name):
        if o.type=='MESH':
            o.data.transform(o.matrix_world);b=[Vector(c) for c in o.data.vertices[0:1] and [v.co for v in o.data.vertices]]
            x=(min(v.x for v in b)+max(v.x for v in b))/2;y=(min(v.y for v in b)+max(v.y for v in b))/2
            o.data.transform(Matrix.Translation((-x,-y,0)));r[o.name]=o.data
        bpy.data.objects.remove(o)
    return r
def h(x,y):
    r=math.hypot(x,y);p=Vector((x*.13,y*.13,3.1))
    return noise.noise(p)*1.1*min(1,max(0,(r-1.2)/6))+noise.noise(p*5)*.07*min(1,r/2)+max(0,(-y-7))*.10
def put(me,x,y,s=1,rz=None,tilt=0,sink=0,mat=None):
    o=bpy.data.objects.new(me.name,me);o.location=(x,y,h(x,y)-sink);o.scale=(s,)*3
    o.rotation_euler=(random.uniform(-tilt,tilt),random.uniform(-tilt,tilt),random.uniform(0,6.28) if rz is None else rz);C.objects.link(o);return o
def pbr(name,t,scale,disp=0,rough=1,tint=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;N=m.node_tree.nodes;L=m.node_tree.links;b=N['Principled BSDF']
    tc=N.new('ShaderNodeTexCoord');mp=N.new('ShaderNodeMapping');mp.inputs['Scale'].default_value=scale;L.new(tc.outputs['UV'],mp.inputs[0])
    def img(k,nc):
        n=N.new('ShaderNodeTexImage');n.image=bpy.data.images.load(PH+f'tex/{t}_{k}.jpg');n.image.colorspace_settings.name='Non-Color' if nc else 'sRGB';L.new(mp.outputs[0],n.inputs[0]);return n
    d=img('Diffuse',0);out=d.outputs[0]
    if tint:
        mx=N.new('ShaderNodeMix');mx.data_type='RGBA';mx.blend_type='MULTIPLY';mx.inputs[0].default_value=1;L.new(out,mx.inputs[6]);mx.inputs[7].default_value=(*tint,1);out=mx.outputs[2]
    L.new(out,b.inputs['Base Color']);L.new(img('Rough',1).outputs[0],b.inputs['Roughness'])
    nm=N.new('ShaderNodeNormalMap');nm.inputs[0].default_value=1.3;L.new(img('nor_gl',1).outputs[0],nm.inputs[1]);L.new(nm.outputs[0],b.inputs['Normal']);return m
# ground
G=150;SZ=44;v=[];f=[];uv=[]
gi=bpy.data.images.load(PH+'tex/forrest_ground_01_Displacement.jpg')
for j in range(G+1):
    for i in range(G+1):
        x=(i/G-.5)*SZ;y=(j/G-.5)*SZ;x*=abs(x/SZ*2)**.6;y*=abs(y/SZ*2)**.6;v.append((x,y,h(x,y)))
for j in range(G):
    for i in range(G): k=j*(G+1)+i;f.append((k,k+1,k+G+2,k+G+1))
me=bpy.data.meshes.new('ground');me.from_pydata(v,[],f);u=me.uv_layers.new()
for p in me.polygons:
    p.use_smooth=True
    for l in p.loop_indices: c=me.vertices[me.loops[l].vertex_index].co;u.data[l].uv=(c.x/2.6,c.y/2.6)
me.materials.append(pbr('ground','forrest_ground_01',(1,1,1),tint=(.42,.50,.26)));C.objects.link(bpy.data.objects.new('ground',me))
# trunks
bark=pbr('bark','pine_bark',(1,1,1),tint=(.75,.72,.70))
def trunk(x,y,r,H):
    vs=[];fs=[];n=28;m=60;sx,sy=random.uniform(-.35,.35),random.uniform(-.35,.35);sd=random.uniform(0,99)
    for j in range(m+1):
        t=(j/m)**1.7;z=t*H;rr=r*(1-.55*t)*(1+.9*math.exp(-z*3.2))
        for i in range(n):
            A=i/n*math.tau;q=rr*(1+.10*noise.noise(Vector((math.cos(A)*2,math.sin(A)*2,z*.8+sd)))+.16*math.exp(-z*3)*math.sin(A*5+sd));vs.append((math.cos(A)*q+sx*t,math.sin(A)*q+sy*t,z-.25))
    for j in range(m):
        for i in range(n): fs.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
    me=bpy.data.meshes.new('trunk');me.from_pydata(vs,[],fs);u=me.uv_layers.new();rep=max(1,round(math.tau*r/1.1))
    for p in me.polygons:
        p.use_smooth=True;i0=p.index%n
        for k,l in enumerate(p.loop_indices): z=vs[me.loops[l].vertex_index][2];u.data[l].uv=((i0+(1 if k in(1,2) else 0))/n*rep,z/1.1)
    me.materials.append(bark);o=bpy.data.objects.new('trunk',me);o.location=(x,y,h(x,y));C.objects.link(o)
fir=list(lib('fir_sapling').values());spots=[(-2.6,-2.6,.30),(2.9,-3.6,.36),(-4.8,-5.2,.33),(.9,-7.4,.30),(5.4,-6.8,.38),(-1.7,-9.2,.34),(-7.5,-8.4,.4),(3.2,-11,.33),(-4.4,-12.5,.36),(7.8,-11.5,.36),(-10,-12,.4),(.6,-14.5,.36)]
for x,y,r in spots: trunk(x,y,r,15)
far=[]
while len(far)<46:
    y=-random.uniform(13,21.5);x=random.uniform(-1,1)*(3-y*.72)
    if all(math.hypot(x-p,y-q)>1.0 for p,q in far) and not(-1.6<x-.05*y<.5): far.append((x,y))
for x,y in far: trunk(x,y,random.uniform(.16,.34),15)
for i in range(60):
    y=-random.uniform(12,21);put(random.choice(fir),random.uniform(-1,1)*(3-y*.72),y,random.uniform(3,6.5),tilt=.05,sink=.1)
for i in range(46):
    y=-random.uniform(5,19);x=random.uniform(-1,1)*(5-y*.75)
    if all(math.hypot(x-a,y-b)>1.1 for a,b,_ in spots) and not(abs(x+.4)<1.3 and y>-9): put(random.choice(fir),x,y,random.uniform(1.2,2.2) if y>-9 else random.uniform(2.2,5),tilt=.05,sink=.05)
# rocks, stump, roots, logs
rk=lib('rock_moss_set_01');r2=lib('rock_moss_set_02');k1=list(rk.values());k2=list(r2.values())
put(k1[0],-3.0,-.9,.72,rz=.6,sink=.05);put(k1[4],3.1,-1.4,.75,rz=2.1,sink=.05);put(k2[4],1.9,-2.5,.7,rz=1,sink=.05);put(k2[0],-1.7,.9,.42,rz=2.2,sink=.04)
for i in range(22):
    x,y=random.uniform(-8,8),random.uniform(-11,2.2)
    if math.hypot(x,y)>2.0: put(random.choice(k2),x,y,random.uniform(.12,.5),tilt=.2,sink=.06)
put(list(lib('tree_stump_01').values())[0],1.15,-.55,.62,rz=.8,sink=-.02);put(list(lib('dead_tree_trunk').values())[0],-1.9,-2.0,1.25,rz=.45,sink=.05);put(list(lib('root_cluster_01').values())[0],2.9,-3.3,.6,rz=.4,sink=.12)
fern=list(lib('fern_02').values());net=[m for k,m in lib('nettle_plant').items() if 'small' not in k];sor=list(lib('shrub_sorrel_01').values())
for i in range(330):
    x,y=random.gauss(0,4.8),random.uniform(-12,2.6);r=math.hypot(x,y)
    if r<1.0 or (y>.8 and -1.9<x<1.1) or noise.noise(Vector((x*.45,y*.45,7)))<-.08: continue
    put(random.choice(fern),x,y,random.uniform(.5,1.15),tilt=.15,sink=.01)
for i in range(260):
    x,y=random.gauss(0,3),random.uniform(-6,1.9)
    if math.hypot(x,y)>.55 and not(y>.9 and -1.6<x<.9): put(random.choice(net),x,y,random.uniform(1.3,2.6),tilt=.15)
for i in range(1500):
    x,y=random.gauss(0,1.9),random.gauss(.4,1.7)
    if math.hypot(x,y)>.22 and y<3: put(random.choice(sor),x,y,random.uniform(1.2,2.4),tilt=.2)
# character
old=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=R+'source/schizo.glb');new=[o for o in bpy.data.objects if o not in old]
arm=next(o for o in new if o.type=='ARMATURE')
for o in new:
    if o.type=='MESH' and not o.data.materials: o.hide_render=True
    elif o.type=='MESH':
        for p in o.data.polygons: p.use_smooth=True
        s=o.modifiers.new('sub','SUBSURF');s.render_levels=2
def surf(m,rough,sss=0,bump=0,bs=0,tint=1):
    N=m.node_tree.nodes;L=m.node_tree.links;t=next(n for n in N if n.type=='TEX_IMAGE');b=next((n for n in N if n.type=='BSDF_PRINCIPLED'),None)
    if not b: b=N.new('ShaderNodeBsdfPrincipled');L.new(b.outputs[0],next(n for n in N if n.type=='OUTPUT_MATERIAL').inputs[0])
    L.new(t.outputs[0],b.inputs['Base Color']);b.inputs['Roughness'].default_value=rough;b.inputs['Metallic'].default_value=0
    if sss: b.inputs['Subsurface Weight'].default_value=sss;b.inputs['Subsurface Scale'].default_value=.02;b.inputs['Subsurface Radius'].default_value=(1,.35,.2)
    if bump:
        n=N.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=bs;n.inputs['Detail'].default_value=6;tc=N.new('ShaderNodeTexCoord');L.new(tc.outputs['Object'],n.inputs['Vector']);bp=N.new('ShaderNodeBump');bp.inputs['Strength'].default_value=bump;bp.inputs['Distance'].default_value=.004;L.new(n.outputs[0],bp.inputs['Height']);L.new(bp.outputs[0],b.inputs['Normal'])
M=bpy.data.materials;surf(M['m_skin'],.48,.25,.25,220);surf(M['m_clownface'],.45,.2,.15,220);surf(M['m_clothes1'],.88,0,.8,420);surf(M['m_hair0'],.38,0,.3,90)
arm.rotation_mode='XYZ';arm.rotation_euler=(0,0,math.radians(8));bpy.context.view_layer.update()
CH={'arm_stretch':'forearm_stretch','forearm_stretch':'hand','hand':'middle1_base'}
def aim(name,d):
    pb=arm.pose.bones.get(name);ch=arm.pose.bones.get(CH.get(name[:-2],'?')+name[-2:])
    if not pb: print('no bone',name);return
    bpy.context.view_layer.update();cur=((ch.head if ch else pb.tail)-pb.head).normalized();q=cur.rotation_difference(Vector(d).normalized())
    pb.matrix=Matrix.Translation(pb.head)@q.to_matrix().to_4x4()@Matrix.Translation(-pb.head)@pb.matrix;bpy.context.view_layer.update()
sgn=1 if arm.pose.bones['hand.r'].head.x>0 else -1
aim('arm_stretch.r',(sgn*1.0,.10,-.75));aim('forearm_stretch.r',(sgn*.80,.60,.35));aim('hand.r',(sgn*.65,.75,.25))
aim('arm_stretch.l',(-sgn*.55,-.05,-1));aim('forearm_stretch.l',(-sgn*.35,.25,-1));None
# close the right fist round the axe: turn the hand thumb-up, then curl every finger joint toward the palm
def turn(pb,axis,ang):
    pb.matrix=Matrix.Translation(pb.head)@Matrix.Rotation(ang,4,axis)@Matrix.Translation(-pb.head)@pb.matrix;bpy.context.view_layer.update()
PB=arm.pose.bones;hd=lambda n:PB[n].head.copy();hand=PB['hand.r']
FG=[n for n in('index','middle','ring','pinky') if n+'1.r' in PB]
def axes():
    f=(hd('middle1.r')-hd('hand.r')).normalized();k=hd(FG[0]+'1.r')-hd(FG[-1]+'1.r');k=(k-f*k.dot(f)).normalized();return f,k,k.cross(f).normalized()
want=Vector((sgn*.42,.05,1)).normalized();f,k,_=axes();w=(want-f*want.dot(f)).normalized();turn(hand,f,math.atan2(f.dot(k.cross(w)),k.dot(w)))
f,k,palm=axes();L1=(hd('middle3.r')-hd('middle1.r')).length;base=sum((hd(n+'1.r') for n in FG),Vector())/len(FG)
print('HAND fingers',FG,'dir',[round(q,2) for q in f],'thumb side',[round(q,2) for q in k],'palm',[round(q,2) for q in palm],'finger len',round(L1,3))
cx=f.cross(palm).normalized()
for n in FG:
    for q,deg in(('1',70),('2',95),('3',70)):
        if n+q+'.r' in PB: turn(PB[n+q+'.r'],cx,math.radians(deg))
if 'thumb1.r' in PB:
    tip=(PB['thumb3.r'].tail-hd('thumb1.r')).normalized();goal=(f*.75+palm*.65).normalized();ta=tip.cross(goal)
    if ta.length>1e-3: turn(PB['thumb1.r'],ta.normalized(),min(tip.angle(goal),.9))
grip=arm.matrix_world@(base+palm*(.42*L1)+f*.22*L1);R3=arm.matrix_world.to_3x3();up=(R3@k).normalized();fw=(R3@f).normalized()
ax=next(o for o in load('wooden_axe_03') if o.type=='MESH');ax.parent=None
# slim the handle to fit the hand; the blade keeps its size
ax.data=ax.data.copy();V=ax.data.vertices;AS=1.25;zs=[v.co.z for v in V];z0,z1=min(zs),max(zs)
sl=[v.co for v in V if -.12<v.co.z<-.08] or [v.co for v in V if v.co.z<0];hx,hy=[(min(c[i] for c in sl)+max(c[i] for c in sl))/2 for i in(0,1)];rad=max(max(abs(c.x-hx),abs(c.y-hy)) for c in sl)*AS
slim=min(1,.30*L1/rad);print('AXE z',round(z0,2),round(z1,2),'handle radius',round(rad,4),'slimmed to',round(rad*slim,4))
for v in V:
    t=min(1,max(0,(v.co.z-(z1-.20))/.07));q=slim+(1-slim)*t;v.co.x=hx+(v.co.x-hx)*q;v.co.y=hy+(v.co.y-hy)*q
yy=-(fw-up*fw.dot(up)).normalized();sd=yy.cross(up)
rot=Matrix((sd,yy,up)).transposed().to_4x4();ax.matrix_world=Matrix.Translation(grip)@rot@Matrix.Scale(AS,4)@Matrix.Translation((-hx,-hy,.10))
# lantern on the stump
la=[o for o in load('wooden_lantern_01') if o.type=='MESH'];bpy.context.view_layer.update();_h=S.ray_cast(bpy.context.evaluated_depsgraph_get(),Vector((1.12,-.52,1.2)),Vector((0,0,-1)));zt=_h[1].z+.005;print('LANTERN on',_h[4].name,round(zt,2))
for o in la: o.matrix_world=Matrix.Translation((1.12,-.52,zt))@Matrix.Rotation(2.6,4,'Z')@Matrix.Scale(.8,4)@o.matrix_world
p=bpy.data.objects.new('flame',bpy.data.lights.new('flame','POINT'));p.data.energy=26;p.data.color=(1,.50,.18)
bpy.ops.mesh.primitive_uv_sphere_add(radius=.022,location=(1.12,-.52,zt+.13));fl=bpy.context.object;fl.scale=(1,1,2.1);fl.visible_shadow=False;em=bpy.data.materials.new('fire');em.use_nodes=True;eb=em.node_tree.nodes['Principled BSDF'];eb.inputs['Emission Color'].default_value=(1,.42,.10,1);eb.inputs['Emission Strength'].default_value=45;fl.data.materials.append(em)
p.visible_camera=False;p.data.shadow_soft_size=.03;p.location=(1.12,-.52,zt+.15);C.objects.link(p)
# light: real forest sky + low sun + mist
w=bpy.data.worlds.new('w');S.world=w;w.use_nodes=True;N=w.node_tree.nodes;L=w.node_tree.links;e=N.new('ShaderNodeTexEnvironment');e.image=bpy.data.images.load(PH+'hdri/misty_pines.hdr');mp=N.new('ShaderNodeMapping');tc=N.new('ShaderNodeTexCoord');L.new(tc.outputs['Generated'],mp.inputs[0]);mp.inputs['Rotation'].default_value[2]=2.2;L.new(mp.outputs[0],e.inputs[0]);L.new(e.outputs[0],N['Background'].inputs[0]);N['Background'].inputs[1].default_value=.22
s=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN'));s.data.energy=26;s.data.angle=.012;s.data.color=(1,.70,.42);s.rotation_euler=Vector((-.55,-1,.52)).to_track_quat('Z','Y').to_euler();C.objects.link(s)
k=bpy.data.objects.new('key',bpy.data.lights.new('key','AREA'));k.data.shape='DISK';k.data.size=1.6;k.data.energy=60;k.data.color=(1,.80,.60);k.location=(2.3,2.9,2.3);k.rotation_euler=(k.location-Vector((0,0,1))).to_track_quat('Z','Y').to_euler();C.objects.link(k)
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,-8,4));fg=bpy.context.object;fg.scale=(40,28,9);fm=bpy.data.materials.new('mist');fm.use_nodes=True;fn=fm.node_tree;fn.nodes.clear();ou=fn.nodes.new('ShaderNodeOutputMaterial');vs=fn.nodes.new('ShaderNodeVolumeScatter');vs.inputs['Density'].default_value=.0065;vs.inputs['Anisotropy'].default_value=.62;vs.inputs['Color'].default_value=(.92,.95,1,1);fn.links.new(vs.outputs[0],ou.inputs['Volume']);fg.data.materials.append(fm);fg.hide_render='nofog' in OPT
c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));C.objects.link(c);S.camera=c;c.data.lens=50;t=Vector((.16,0,.80));c.location=(-1.05,4.15,.62);c.rotation_euler=(t-c.location).to_track_quat('-Z','Y').to_euler();c.data.dof.use_dof=True;c.data.dof.focus_distance=(t-c.location).length;c.data.dof.aperture_fstop=2.4
S.render.engine='CYCLES';y=S.cycles;y.samples=SPP;y.use_adaptive_sampling=True;y.adaptive_threshold=.02;y.max_bounces=6;y.volume_bounces=1;y.transparent_max_bounces=12;y.sample_clamp_indirect=4;y.volume_step_rate=4
S.view_settings.view_transform='AgX';S.view_settings.look='AgX - High Contrast';S.view_settings.exposure=.45
S.render.resolution_x=W;S.render.resolution_y=W*9//16;
if any(z in OPT for z in('hand','face','fist')):
    q=grip if 'hand' in OPT else grip if 'fist' in OPT else Vector((0,0,1.15));c.data.lens=130 if 'hand' in OPT else 420 if 'fist' in OPT else 95;c.data.dof.use_dof=False;c.rotation_euler=(q-c.location).to_track_quat('-Z','Y').to_euler();S.render.resolution_y=W
sys.path.insert(0,R+'blender')
if 'raw' in OPT: S.cycles.use_denoising=False;S.render.filepath=OUT;bpy.ops.render.render(write_still=True)
else:
    import finish;finish.render(OUT)
