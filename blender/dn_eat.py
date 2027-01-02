# One of our own characters eating a donut, on nothing, for a poster.   blender.sh -b --python dn_eat.py -- <model.glb> <out.png> <samples> [size of the donut, share of the head] [forward] [out] [up]
import bpy,sys,math,random,re
import numpy as np
from mathutils import Vector,Matrix
a=sys.argv[sys.argv.index('--')+1:];src,out,spp=a[0],a[1],int(a[2]);big,fw,ox,uz=[float(v) for v in a[3:7]]+[.20,.0,.06,.0][len(a[3:7]):]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=src);sc=bpy.context.scene
arm=next(o for o in sc.objects if o.type=='ARMATURE');B=arm.pose.bones
if arm.animation_data: arm.animation_data.action=None
for b in B: b.matrix_basis=Matrix()
def bone(*k):
    for w in k:
        for b in B:
            if re.sub(r'[^a-z]','',b.name.lower()).endswith(re.sub(r'[^a-z]','',w.lower())): return b
skin=[o for o in sc.objects if o.type=='MESH' and (o.find_armature() or o.parent is arm)]
for o in [o for o in sc.objects if o.type=='MESH' and o not in skin]: o.hide_render=True
bpy.context.view_layer.update()
def pts(o):
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=e.to_mesh();p=np.empty(len(m.vertices)*3,np.float32);m.vertices.foreach_get('co',p);e.to_mesh_clear();M=np.array(o.matrix_world);return p.reshape(-1,3)@M[:3,:3].T+M[:3,3]
V=np.concatenate([pts(o) for o in skin]);X=arm.matrix_world;at=lambda b,t=False:X@(b.tail if t else b.head)
head=bone('head');up=bone('RightArm','upperarmR');lo=bone('RightForeArm','lowerarmR');hand=bone('RightHand','handR');lup=bone('LeftArm','upperarmL');h=at(head);top=V[:,2].max();H=top-h.z;side=1 if at(up).x>0 else -1
near=V[(V[:,2]>h.z)&(abs(V[:,0]-h.x)<H*.12)&(V[:,2]<h.z+H*.45)];hf=next((b for b in B if b.name=='headfront'),None);ey=next((o for o in skin if 'EYES' in o.name.upper()),None);front=1 if (at(hf).y if hf else pts(ey)[:,1].mean())>h.y else -1
face=near[:,1].min() if front<0 else near[:,1].max();print('P',src.split('/')[-1],[b.name for b in(head,up,lo,hand)],'head',tuple(round(v,3) for v in h),'H',round(H,3),'front',front,'face',round(float(face),3),'size',(V.max(0)-V.min(0)).round(2).tolist())
mouth=Vector((h.x,face,h.z+H*(.16+uz)));R=H*big;c=mouth+Vector((side*H*ox,front*(H*fw+R*.28),-R*.78))
# the arms: the left one down, the right one bent until the wrist is under the donut
def swing(b,d,to=None):
    X_=X.to_3x3();v=(at(to)-at(b) if to else X_@(b.tail-b.head)).normalized();q=v.rotation_difference(d.normalized()).to_matrix().to_3x3();M=(X_.inverted()@q@X_@b.matrix.to_3x3()).to_4x4();M.translation=b.head;b.matrix=M;bpy.context.view_layer.update()
swing(lup,Vector((-side*.38,front*.06,-1)),bone('LeftForeArm','lowerarmL'))
want=c+Vector((side*R*.55,front*R*.25,-R*1.05));S=at(up);need=(want-S).length;have=(at(lo)-S).length+(at(hand)-at(lo)).length;k=min(max(need/have*1.06,1),1.7);M=up.matrix@Matrix.Scale(k,4);M.translation=up.head;up.matrix=M;bpy.context.view_layer.update();S=at(up);l1=(at(lo)-S).length;l2=(at(hand)-at(lo)).length;d=want-S;L=min(d.length,(l1+l2)*.995);n=d.normalized();x=(l1*l1-l2*l2+L*L)/(2*L);y=math.sqrt(max(l1*l1-x*x,0));pole=Vector((side*.75,front*.25,-1));pole=(pole-n*pole.dot(n)).normalized();el=S+n*x+pole*y
swing(up,el-S,lo);swing(lo,S+n*L-at(lo),hand);swing(hand,(c-at(hand)) if (c-at(hand)).length>1e-4 else Vector((0,0,1)));got=at(hand);print('P wrist off by',round((got-want).length/H,2),'of a head, arm',round(l1+l2,3),'needs',round(d.length,3))
if (got-want).length>.05*H: c+=(got-want)*.9 if (got-want).length<.45*H else Vector()
def mat(n,c_,r=.45,s=0): m=bpy.data.materials.new(n);m.use_nodes=True;b=m.node_tree.nodes['Principled BSDF'];b.inputs['Base Color'].default_value=(*c_,1);b.inputs['Roughness'].default_value=r;return m
def ring(r,t,z,cut,m,name,wob=0,bite=0):
    v=[];f=[];U,W=72,28
    for i in range(U):
        for j in range(W):
            p=2*math.pi*i/U;q=2*math.pi*j/W;k=t
            v.append(((r+k*math.cos(q))*math.cos(p),(r+k*math.cos(q))*math.sin(p),z+k*.82*math.sin(q)))
    for i in range(U):
        for j in range(W):
            q=2*math.pi*(j+.5)/W;low=math.sin(q);p=2*math.pi*i/U
            if cut is not None and low<cut+wob*(math.sin(5*p)+.7*math.sin(9*p+1)): continue
            b_=[((v[i*W+j][0]-x_)**2+(v[i*W+j][1]-y_)**2)**.5<r_-bite for x_,y_,r_ in((-.12,.98,.24),(.16,1.0,.22),(.02,.80,.2))]
            if any(b_): continue
            f.append((i*W+j,((i+1)%U)*W+j,((i+1)%U)*W+(j+1)%W,i*W+(j+1)%W))
    me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.materials.append(m);me.polygons.foreach_set('use_smooth',[True]*len(f));o=bpy.data.objects.new(name,me);sc.collection.objects.link(o);return o
g=bpy.data.objects.new('donut',None);sc.collection.objects.link(g);P=[ring(.66,.30,0,None,mat('crumb',(.93,.66,.30),.8),'crumb',bite=.07),ring(.66,.34,0,None,mat('dough',(.62,.29,.08),.6),'dough'),ring(.66,.355,.012,.10,mat('ice',(.86,.03,.26),.22),'ice',.16)];rn=random.Random(4);cols=[mat('s%d'%i,k,.35) for i,k in enumerate(((1,1,1),(1,.62,.03),(.04,.42,1),(.2,.75,.1),(1,.2,.02)))]
for _ in range(90):
    p=rn.random()*6.283;q=.5+rn.random()*2.1
    if 1.02<p<2.12: continue
    r=.66+.365*math.cos(q);me=bpy.data.meshes.new('k');w,l=.018,.06;me.from_pydata([(x,y,z) for x in(-l,l) for y in(-w,w) for z in(-w,w)],[],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]);me.materials.append(rn.choice(cols));o=bpy.data.objects.new('k',me);sc.collection.objects.link(o);nrm=Vector((math.cos(q)*math.cos(p),math.cos(q)*math.sin(p),math.sin(q)));o.matrix_world=Matrix.Translation((r*math.cos(p),r*math.sin(p),.012+.365*.82*math.sin(q)))@nrm.to_track_quat('Z','Y').to_matrix().to_4x4()@Matrix.Rotation(rn.random()*3.14,4,'Z');P.append(o)
for o in P: m_=o.matrix_world.copy();o.parent=g;o.matrix_world=m_
g.matrix_world=Matrix.Translation(c)@Matrix.Rotation(math.radians(62 if front<0 else -62),4,'X')@Matrix.Rotation(0 if front<0 else math.pi,4,'Z')@Matrix.Rotation(.2*side,4,'Y')@Matrix.Scale(R,4)
# the picture: from a little to the side, head and chest
cd=bpy.data.cameras.new('c');cd.lens=70;cam=bpy.data.objects.new('c',cd);sc.collection.objects.link(cam);sc.camera=cam;aim=Vector((h.x+side*H*.04,h.y,h.z+H*.34));wide=max(H*1.75,1.18*float(np.ptp(V[V[:,2]>h.z][:,0])));dist=wide/2/math.tan(cd.angle/2);cam.location=aim+Vector((side*.30,front,.06)).normalized()*dist;cam.rotation_euler=(aim-cam.location).to_track_quat('-Z','Y').to_euler();cd.clip_start=.001;cd.clip_end=1e4
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(1,.97,.94,1);w.node_tree.nodes['Background'].inputs[1].default_value=.75
for v,e,s in((Vector((side*.9,front,.9)),3.2,.3),(Vector((-side,-front*.8,.8)),2.6,.2)): l=bpy.data.lights.new('s','SUN');l.energy=e;l.angle=s;o=bpy.data.objects.new('s',l);o.rotation_euler=v.to_track_quat('Z','Y').to_euler();sc.collection.objects.link(o)
sc.render.engine='CYCLES';sc.cycles.samples=spp;sc.cycles.use_denoising=False;sc.cycles.max_bounces=4;sc.render.film_transparent=True;sc.view_settings.view_transform='Standard';sc.render.resolution_x=sc.render.resolution_y=1024 if spp>20 else 448;sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA';sc.render.filepath=out;bpy.ops.render.render(write_still=True);print('P done')
