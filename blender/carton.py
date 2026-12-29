# The delivery box, all our own: a taped cardboard box 34 cm along each edge, the Zabubus name printed on two sides and the bitten Z on
# the other two.   blender -b --python carton.py            -> unity/Assets/Game/Models/carton_0.fbx, Textures/carton_*.jpg, a picture
import bpy,bmesh,math,os
import numpy as np
from mathutils import Vector
R='/root/projects/axe-native/';G=R+'unity/Assets/Game/'
exec(open(R+'blender/brand.py').read().split('def cut_word')[0])
EDGE=.34;S=512;r=np.random.default_rng(7)
def cloud(n,s): m=soft(r.standard_normal((n,n)),s);return (m-m.mean())/m.std()
def card():
    y,x=np.mgrid[0:S,0:S]/S;big=cloud(S,38);mid=cloud(S,7);fine=r.standard_normal((S,S));fibre=soft(r.standard_normal((S,S)),1.0);fibre/=fibre.std()
    flute=np.sin(x*S*2*np.pi/7.3);edge=np.minimum(np.minimum(x,1-x),np.minimum(y,1-y))*S;worn=np.exp(-edge/5)*(.6+.4*np.clip(cloud(S,9),-1,1));soot=np.exp(-edge/46)
    k=1+.035*big+.022*mid+.018*fibre+.010*fine+.007*flute-.07*soot;c=np.stack([.655*k+.09*worn,.480*k+.08*worn,.315*k+.07*worn],2)
    h=.10*flute+.16*mid+.10*fibre;rough=.86+.03*mid
    return c,h,rough
def tape(c,h,ro,y0,y1,x0=0,x1=S):
    # clear brown tape, its edge a little raised, gone wavy along the way
    y,x=np.mgrid[0:S,0:S]+.5;w=.7*np.sin(x/23)+.5*np.sin(x/7.7);v=np.clip((y-y0-w)/1.2,0,1)*np.clip((y1+w-y)/1.2,0,1);u=np.clip((x-x0)/1.2,0,1)*np.clip((x1-x+1.6*np.sin(y*1.9))/1.2,0,1);m=v*u;shine=soft(r.standard_normal((S,S)),3);shine/=shine.std();wr=np.clip(soft(r.standard_normal((S,S)),1.6)*3-.9,0,1)
    t=np.array((.60,.415,.235));a=m*.62;c[:]=c*(1-a[...,None])+(t*(1+.05*shine[...,None])+.05*wr[...,None])*a[...,None];rim=m*(1-soft(m,1.6))*2;c[:]*=1-.10*rim[...,None];h[:]=h*(1-.7*m)+m*(.9+.10*shine);ro[:]=ro*(1-m)+(.34+.05*shine)*m
def ink(c,mark,box,tone):
    m=place((S,S),mark,*box);m=m*np.clip(.93+.05*cloud(S,1.2)-.25*(cloud(S,2.2)>2.3),0,1);c[:]=c*(1-m[...,None])+c*np.array(tone)*m[...,None]*1.0
BLUEINK=(.06,.98,2.30)
faces=[]
c,h,ro=card();y=np.mgrid[0:S,0:S][0]+.5;seam=np.exp(-((y-S/2)/1.5)**2);c*=1-.75*seam[...,None];h-=2.2*seam;tape(c,h,ro,S/2-44,S/2+44);faces.append((c,h,ro))
c,h,ro=card();ww=390;hh=ww*WORD.shape[0]/WORD.shape[1];ink(c,WORD,(S/2-ww/2,S/2-hh/2,S/2+ww/2,S/2+hh/2),BLUEINK);faces.append((c,h,ro))
c,h,ro=card();iw=236;ih=iw*ICON.shape[0]/ICON.shape[1];ink(c,ICON,(S/2-iw/2,302-ih/2,S/2+iw/2,302+ih/2),BLUEINK);c2,h2,r2=[np.rot90(q) .copy() for q in(c,h,ro)];tape(c2,h2,r2,S/2-44,S/2+44,0,104);faces.append(tuple(np.rot90(q,-1).copy() for q in(c2,h2,r2)))
c,h,ro=card();faces.append((c,h,ro))
def sheet(k): a,b,c,d=[f[k] for f in faces];return np.concatenate([np.concatenate([a,b],1),np.concatenate([c,d],1)],0)
C,H,RO=sheet(0),sheet(1),sheet(2);dx=(np.roll(H,-1,1)-np.roll(H,1,1))/2;dy=(np.roll(H,-1,0)-np.roll(H,1,0))/2;N=np.stack([-dx*.55,dy*.55,np.ones_like(H)],2);N/=np.linalg.norm(N,axis=2,keepdims=True)
def jpg(n,a):
    im=bpy.data.images.new(n,a.shape[1],a.shape[0]);im.colorspace_settings.name='Non-Color';q=np.ones((*a.shape[:2],4),np.float32);q[...,:3]=np.clip(a,0,1);im.pixels.foreach_set(q[::-1].ravel());im.filepath_raw=G+'Textures/'+n+'.jpg';im.file_format='JPEG';bpy.context.scene.render.image_settings.quality=93;im.save();return im
bpy.ops.wm.read_factory_settings(use_empty=True)
I=[jpg('carton_diff',C),jpg('carton_nor',N*.5+.5),jpg('carton_rough',np.repeat(RO[...,None],3,2))]
b=bmesh.new();bmesh.ops.create_cube(b,size=EDGE);bmesh.ops.bevel(b,geom=b.edges[:],offset=.0045,segments=2,profile=.6,affect='EDGES');uv=b.loops.layers.uv.new('UVMap')
for f in b.faces:
    f.smooth=True;n=f.normal;a=max(range(3),key=lambda i:abs(n[i])+(.01 if i==2 else 0));w=Vector((0,0,0));w[a]=math.copysign(1,n[a])
    cell,right,up=((0,Vector((1,0,0)),Vector((0,1,0))) if a==2 else (1,Vector((0,0,1)).cross(w),Vector((0,0,1))) if a==1 else (2,Vector((0,0,1)).cross(w),Vector((0,0,1))))
    if a==2 and w.z<0: right=-right
    for l in f.loops:
        p=l.vert.co;u=min(max(p.dot(right)/EDGE+.5,.004),.996);v=min(max(p.dot(up)/EDGE+.5,.004),.996);l[uv].uv=((cell%2+u)/2,(1-cell//2+v)/2)
me=bpy.data.meshes.new('carton_0');b.to_mesh(me);o=bpy.data.objects.new('carton_0',me);sc=bpy.context.scene;sc.collection.objects.link(o)
md=o.modifiers.new('n','WEIGHTED_NORMAL');md.keep_sharp=True;bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.modifier_apply(modifier='n')
print('K tris',sum(len(p.vertices)-2 for p in me.polygons),'size',[round(x,3) for x in o.dimensions])
bpy.ops.export_scene.fbx(filepath=G+'Models/carton_0.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP')
# a look at it
m=bpy.data.materials.new('m');m.use_nodes=True;t=m.node_tree;q=t.nodes['Principled BSDF'];T=[]
for i,im in enumerate(I): x=t.nodes.new('ShaderNodeTexImage');x.image=im;im.colorspace_settings.name='sRGB' if i==0 else 'Non-Color';T.append(x)
t.links.new(T[0].outputs[0],q.inputs['Base Color']);t.links.new(T[2].outputs[0],q.inputs['Roughness']);nm=t.nodes.new('ShaderNodeNormalMap');t.links.new(T[1].outputs[0],nm.inputs[1]);t.links.new(nm.outputs[0],q.inputs['Normal']);me.materials.append(m)
o.rotation_euler=(0,0,math.radians(32));o.location=(-.26,0,EDGE/2);p=o.copy();p.rotation_euler=(0,0,math.radians(118));p.location=(.27,.05,EDGE/2);sc.collection.objects.link(p)
bpy.ops.mesh.primitive_plane_add(size=9);cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam;cam.location=(0,-1.5,.78);cam.rotation_euler=(Vector((0,0,.16))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.lens=46
l=bpy.data.objects.new('l',bpy.data.lights.new('l','AREA'));l.data.energy=32;l.data.size=1.2;l.location=(-1.1,-1.2,1.7);l.rotation_euler=(Vector((0,0,.1))-l.location).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(l);w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.88,1,1);w.node_tree.nodes['Background'].inputs[1].default_value=.55
sc.render.engine='CYCLES';sc.cycles.samples=40;sc.cycles.use_denoising=False;sc.cycles.max_bounces=3;sc.view_settings.view_transform='Standard';sc.render.resolution_x=1100;sc.render.resolution_y=560;sc.render.filepath='/tmp/claude-0/s/139510621464/scratchpad/carton.png';bpy.ops.render.render(write_still=True)
