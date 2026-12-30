# Full fir trees for the game: tapered trunks in two pieces (stump and falling part), dead lower branches, and crowns of real fir boughs (boughs.py).
# tree{k}_base, tree{k}_top (with crown), tree{k}_far (one light piece for the distance), fir_a/b (young trees), fir_a_far
import bpy,os,math,random,sys,shutil
from mathutils import Vector,noise,Matrix
R=os.path.expanduser('~/projects/axe-native/');G=R+'unity/Assets/Game/';random.seed(8);CUT=.52;H=14.5
PREVIEW='--preview' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
def radius(z,r,H):
    t=max(0,min(1,z/H));return r*max(.012,(1-t)**.85*min(1,(1-t)*2.6+.12))*(1+.9*math.exp(-max(z,0)*3.2))
def mid(z,H,sx,sy): t=z/H;return Vector((sx*t,sy*t,z))
def ring(r,sd,z,sx,sy,H,n):
    c=mid(z,H,sx,sy);q=radius(z,r,H);o=[]
    for i in range(n):
        a=i/n*math.tau;k=q*(1+.10*noise.noise(Vector((math.cos(a)*2,math.sin(a)*2,z*.8+sd)))+.16*math.exp(-max(z,0)*3)*math.sin(a*5+sd));o.append(c+Vector((math.cos(a)*k,math.sin(a)*k,0)))
    return o
class Part:
    def __init__(s): s.v=[];s.f=[];s.uv=[];s.n=[];s.c=[]
    def quad(s,f,uv): s.f.append(f);s.uv+=uv
    def make(s,name,smooth=True):
        me=bpy.data.meshes.new(name);me.from_pydata(s.v,[],s.f);u=me.uv_layers.new()
        for i,x in enumerate(s.uv): u.data[i].uv=x
        for q in me.polygons: q.use_smooth=smooth
        if s.c:
            a=me.color_attributes.new('Col','FLOAT_COLOR','POINT')
            for i,x in enumerate(s.c): a.data[i].color=x
        if s.n: me.normals_split_custom_set_from_vertices([x.normalized() for x in s.n])
        o=bpy.data.objects.new(name,me);sc.collection.objects.link(o);return o
def trunk(p,zs,r,sd,sx,sy,H,n,rep=None):
    rep=rep or max(1,round(math.tau*r/1.1));m=n+1;b=len(p.v)
    for z in zs: q=ring(r,sd,z,sx,sy,H,n);p.v+=q+[q[0]]
    for j in range(len(zs)-1):
        for i in range(n): p.quad((b+j*m+i,b+j*m+i+1,b+(j+1)*m+i+1,b+(j+1)*m+i),[(i/n*rep,zs[j]/1.1),((i+1)/n*rep,zs[j]/1.1),((i+1)/n*rep,zs[j+1]/1.1),(i/n*rep,zs[j+1]/1.1)])
def cut(name,z,flip,r,sd,sx,sy,H,n):
    q=ring(r,sd,z,sx,sy,H,n);c=sum(q,Vector())/n;p=Part();p.v=q+[c]
    for i in range(n):
        f=(n,(i+1)%n,i) if flip else (n,i,(i+1)%n);p.quad(f,[(.5+(p.v[k]-c).x/r*.32,.5+(p.v[k]-c).y/r*.32) for k in f])
    return p.make(name+'__wood',False)
def stick(p,at,d,L,w):
    d=d.normalized();s=d.cross(Vector((0,0,1))).normalized();u=s.cross(d);b=len(p.v);k=at+d*L*.55+Vector((0,0,-.05*L))
    for c,q in((at,w),(k,w*.6),(at+d*L+Vector((0,0,-.02*L)),w*.12)):
        for i in range(4): a=min(i,3)/3*math.tau;p.v.append(c+(s*math.cos(a)+u*math.sin(a))*q)
    for j in(0,1):
        for i in range(3): p.quad((b+j*4+i,b+j*4+i+1,b+j*4+i+5,b+j*4+i+4),[(i/9,j*.4),((i+1)/9,j*.4),((i+1)/9,j*.4+.4),(i/9,j*.4+.4)])
# one bough: a bent leaf sheet, its middle raised like a roof, drooping and then lifting at the tip
def bough(p,at,yaw,pitch,L,W,seg,wide,k,roll=0,deep=1,axis=None):
    out=Vector((math.cos(yaw),math.sin(yaw),0));side=Vector((-out.y,out.x,0));up=Vector((0,0,1));b=len(p.v);u0,v0=(k%2)*.5,(k//2)*.5;xs=[-1,0,1] if wide else [-1,1];m=len(xs);pos=at.copy();ang=pitch
    s2=side*math.cos(roll)+up*math.sin(roll)
    for j in range(seg+1):
        t=j/seg;d=out*math.cos(ang)+up*math.sin(ang);nn=(up*math.cos(ang)-out*math.sin(ang))
        for x in xs:
            q=pos+s2*x*W/2+nn*(0 if x==0 else -.13*W*(1 if wide else .4));p.v.append(q)
            p.n.append(out*(.35+.5*t)+up*.75+s2*x*.35);ao=(.3+.7*min(1,t*1.5))*deep;p.c.append((ao,t*t*L/2.6,random.random()*0+k/4,1))
        pos=pos+d*L/seg;ang+=(-.34 if t<.45 else .42)*(2/seg)*.5
    for j in range(seg):
        for i in range(m-1):
            a0,a1=(xs[i]+1)/2,(xs[i+1]+1)/2;t0,t1=.012+j/seg*.976,.012+(j+1)/seg*.976;U=lambda a:u0+.5*(.02+.96*a);V=lambda t:v0+.5*t
            p.quad((b+j*m+i,b+j*m+i+1,b+(j+1)*m+i+1,b+(j+1)*m+i),[(U(a0),V(t0)),(U(a1),V(t0)),(U(a1),V(t1)),(U(a0),V(t1))])
# told: every bough as it was laid, so that the light tree can have the very same ones
def crown(p,z0,H,r,sx,sy,step,per,Lmax,seg,wide,fat=1,told=None):
    z=z0;a=random.random()*6
    while z<H-.10*Lmax:
        t=(z-z0)/(H-z0);L=Lmax*((1-t)**.72*.93+.1)*min(1,.62+t*4);n=per
        for i in range(n):
            a+=math.tau/n+random.uniform(-.25,.25);zz=z+random.uniform(-.5,.5)*step;l=L*random.uniform(.78,1.15)
            at=mid(zz,H,sx,sy)+Vector((math.cos(a),math.sin(a),0))*radius(zz,r,H)*.6
            how=(at,a,-.30+.85*t+random.uniform(-.14,.14),l,l*random.uniform(.74,.92)*fat,random.randrange(4),random.uniform(-.45,.45),.62+.38*t)
            if told is not None: told.append(how)
            bough(p,*how[:5],seg,wide,*how[5:])
        a+=.7;z+=step*(1-.62*t)
    top=mid(H-.22*Lmax,H,sx,sy)
    for i in range(2):
        bough(p,top,i*1.57+a,1.5,.42*Lmax,.13*Lmax,2,False,i,0,1)
        if told is not None: told.append((top,i*1.57+a,1.5,.42*Lmax,.13*Lmax,i,0,1))
def tris(o): o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def out(name,obs):
    if PREVIEW: return
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+name+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',colors_type='LINEAR',path_mode='STRIP')
all_=[]
for k in range(4):
    r=(.27,.33,.38,.30)[k];sd=k*17.3;sx,sy=random.uniform(-.35,.35),random.uniform(-.35,.35);a=(r,sd,sx,sy,H)
    b=Part();trunk(b,[-.35,-.1,0,.1,.22,.36,CUT],*a,18);base=[b.make(f'tree{k}_base__bark'),cut(f'tree{k}_basecut',CUT,0,*a,18)]
    b=Part();trunk(b,[CUT,.7,.95,1.3,1.8,2.5,3.4,4.6,6.2,8.2,10.4,12.6,H],*a,18)
    for i in range(13):
        z=random.uniform(1.5,4.2);y=random.random()*math.tau;d=Vector((math.cos(y),math.sin(y),random.uniform(-.35,.1)));stick(b,mid(z,H,sx,sy)+Vector((math.cos(y),math.sin(y),0))*radius(z,r,H)*.8,d,random.uniform(.3,1.0),random.uniform(.012,.022))
    told=[];c=Part();crown(c,3.3+k*.25,H,r,sx,sy,.44,5,2.5+.15*k,4,True,1,told);top=[b.make(f'tree{k}_top__bark'),cut(f'tree{k}_topcut',CUT,1,*a,18),c.make(f'tree{k}_crown__fir')]
    b=Part();trunk(b,[-.35,.05,.3,1.2,4,8,12,H],*a,8);
    # (thrown away; it keeps the chances of the trees after it as they were)
    crown(Part(),3.3+k*.25,H,r,sx,sy,.6,5,2.7+.15*k,2,False,1.4)
    c=Part();luck=random.getstate()
    for at,yaw,pitch,l,w,q,roll,deep in told: bough(c,at,yaw,pitch,l,w,2,False,q,roll,deep)
    random.setstate(luck)
    far=[b.make(f'tree{k}_far__bark'),c.make(f'tree{k}_farcrown__fir')]
    for n,o in((f'tree{k}_base',base),(f'tree{k}_top',top),(f'tree{k}_far',far)): out(n,o);print('P',n,[tris(x) for x in o])
    all_.append((base+top,far))
for n,h,L in(('fir_a',2.6,.95),('fir_b',1.7,.75)):
    b=Part();trunk(b,[-.1,0,.3,1,h],.026*h/2,3,.05,.04,h,6,1);c=Part();crown(c,.12,h,.03,.05,.04,.13*h/2,6,L,3,True,1.15);o=[b.make(n+'__bark'),c.make(n+'crown__fir')]
    out(n,o);print('P',n,[tris(x) for x in o]);all_.append((o,[]))
if not PREVIEW:
    for q in('diff','nor'): shutil.copy(R+f'source/cards/fir_{q}.png',G+f'Textures/fir_{q}.png')
else:
    def mat(n,f,alpha):
        m=bpy.data.materials.new(n);m.use_nodes=True;t=m.node_tree;p=t.nodes['Principled BSDF'];i=t.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(f);p.inputs['Roughness'].default_value=.9
        c=i.outputs[0]
        if alpha:
            v=t.nodes.new('ShaderNodeVertexColor');v.layer_name='Col';s=t.nodes.new('ShaderNodeSeparateColor');x=t.nodes.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1;t.links.new(v.outputs[0],s.inputs[0]);t.links.new(c,x.inputs[6]);t.links.new(s.outputs[0],x.inputs[7]);c=x.outputs[2];t.links.new(i.outputs[1],p.inputs['Alpha'])
        t.links.new(c,p.inputs[0]);return m
    bark=mat('bark',R+'source/ph/tex/pine_bark_Diffuse.jpg',0);fir=mat('fir',R+'source/cards/fir_diff.png',1);wood=bpy.data.materials.new('wood');wood.diffuse_color=(.6,.4,.2,1)
    for o in bpy.data.objects: o.data.materials.append({'bark':bark,'wood':wood,'fir':fir}[o.name.split('__')[1]])
    spots=[(0,0),(-4,5),(4.5,7),(1.6,11)]
    for (near,far),(x,y) in zip(all_[:4],spots):
        for o in near: o.location=(x,y,0)
        for o in far: o.location=(x*2+7*(1 if x>0 else -1),y+9,0)
    for i,(o,_) in enumerate(all_[4:]):
        for q in o: q.location=(-1.9+i*3.6,-2.2,0)
    bpy.ops.mesh.primitive_plane_add(size=80);g=bpy.data.materials.new('g');g.use_nodes=True;g.node_tree.nodes['Principled BSDF'].inputs[0].default_value=(.10,.09,.04,1);bpy.context.object.data.materials.append(g)
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.72,.74,.72,1);w.node_tree.nodes['Background'].inputs[1].default_value=.9
    s=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN'));s.data.energy=3.5;s.data.color=(1,.86,.66);s.rotation_euler=(.95,.2,.6);sc.collection.objects.link(s)
    c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(c);sc.camera=c;c.data.lens=24;c.location=(0,-11,1.6);c.rotation_euler=(1.5708+.42,0,0)
    sc.render.engine='CYCLES';sc.cycles.samples=14;sc.cycles.use_denoising=False;sc.cycles.max_bounces=3;sc.cycles.transparent_max_bounces=24;sc.render.resolution_x=900;sc.render.resolution_y=640;sc.view_settings.view_transform='Standard';sc.render.threads_mode='FIXED';sc.render.threads=5;sc.render.filepath=sys.argv[-1];bpy.ops.render.render(write_still=True)
