# The second half of ware.py: its light, worked out for every corner and evened out where faces meet; the files; pictures to look at it.
NAME=globals().get('NAME','ware');FILE=globals().get('FILE',{});CUT=globals().get('CUT',('sign',));SCREENS=globals().get('SCREENS',(('board',1.7),('cams',1.9),('phone',1.7),('melt_sign',1.3)))
path=lambda k:G+'Textures/'+FILE.get(k,NAME+'_'+k+('.png' if k in('sign','lamp','glass') else '.jpg'))
t0=time.time();bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;MAT={}
def mat(k):
    if k in MAT: return MAT[k]
    m=MAT[k]=bpy.data.materials.new(k);m.use_nodes=True;n=m.node_tree;im=n.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(path(k));im.image.alpha_mode='CHANNEL_PACKED';b=n.nodes['Principled BSDF'];n.links.new(im.outputs[0],b.inputs['Base Color']);b.inputs['Roughness'].default_value=.8
    if k in CUT: n.links.new(im.outputs[1],b.inputs['Alpha'])
    return m
V=[];Fs=[];UV=[];MI=[];own=[];keys=list(D);names=[]
for (z,k),(v,f,t) in D.items():
    if k not in names: names.append(k)
    n=len(V);V+=v;Fs+=[tuple(n+i for i in q) for q in f];UV+=t;MI+=[names.index(k)]*len(f);own+=[keys.index((z,k))]*len(f)
me=bpy.data.meshes.new('ware');me.from_pydata(V,[],Fs)
for k in names: me.materials.append(mat(k))
me.polygons.foreach_set('material_index',MI);me.uv_layers.new(name='UVMap').data.foreach_set('uv',[c for p in UV for c in p]);lit=me.color_attributes.new(name='Lit',type='FLOAT_COLOR',domain='CORNER');me.color_attributes.active_color=lit;me.update()
o=bpy.data.objects.new('ware',me);sc.collection.objects.link(o);print('P quads',len(Fs),'corners',len(me.loops),'triangles',sum(len(f)-2 for f in Fs),'parts',len(keys),flush=True)
loose=lambda z:z[0]=='i' and z[1].isdigit()
# cloth, shoes and dressed figures are round: no edges between their faces, neither in the light nor in the shape
SOFT=globals().get('SOFT',lambda z,k:False)
# as light goes: panes let it through, the curtains are up while he is there
glass=[k in('glass','clear') or k in CUT or z=='flat' or loose(z) or z.startswith('curtain') for z,k in keys]
import bmesh
def without(test,name):
    bm=bmesh.new();bm.from_mesh(me);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[f for f in bm.faces if test(own[f.index])],context='FACES');q=me.copy();bm.to_mesh(q);bm.free();x=bpy.data.objects.new(name,q);sc.collection.objects.link(x);return x
def lamp(name,kind,loc,power,col,rot=(0,0,0),**k):
    l=bpy.data.lights.new(name,kind);l.energy=power;l.color=col
    for a,b in k.items(): setattr(l,a,b)
    x=bpy.data.objects.new(name,l);x.location=loc;x.rotation_euler=rot;sc.collection.objects.link(x);return x
if 'LIGHTS' in globals(): LIGHTS()
else:
    for i,(x,y,z) in enumerate(LAMPS): lamp(f'l{i}','AREA',(x,y,z-.03),150,(1,.97,.91),shape='RECTANGLE',size=.3,size_y=1.3)
    lamp('office','AREA',(4.9,7.6,oh-.14),105,(1,.95,.86),shape='RECTANGLE',size=1.4,size_y=.3);lamp('floor','POINT',(2.85,10.15,1.52),7,(1,.80,.55),shadow_soft_size=.1)
    for d in(IN,OUT): lamp('d%f'%d,'SPOT',(d,F-T-.2,DOOR+.48),90,(1,.95,.86),spot_size=2.4,spot_blend=1)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.62,.70,.74,1);w.node_tree.nodes['Background'].inputs[1].default_value=.9
sc.render.engine='CYCLES';sc.cycles.samples=SPP;sc.cycles.use_denoising=False;sc.cycles.max_bounces=5;sc.cycles.diffuse_bounces=4;sc.cycles.sample_clamp_indirect=6;sc.render.bake.target='VERTEX_COLORS'
n=len(me.loops);co=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('co',co);co=co.reshape(-1,3);li=np.empty(n,np.int32);me.loops.foreach_get('vertex_index',li);nor=np.empty(len(me.polygons)*3,np.float32);me.polygons.foreach_get('normal',nor);nor=nor.reshape(-1,3)
ls=np.array([p.loop_total for p in me.polygons]);pi=np.repeat(np.arange(len(ls)),ls);ar=np.array([p.area for p in me.polygons]);own=np.array(own);L=np.zeros((n,3),np.float32);first=None
if 'sign' in MAT: SA=MAT['sign'].node_tree;q=SA.nodes['Principled BSDF'].inputs['Alpha'];SL=q.links[0].from_socket;SA.links.remove(q.links[0]);q.default_value=1
for turn_,skip in(('all',lambda i:glass[i]),('rest',lambda i:not glass[i])):
    # corners are taken a hair inside their own face, or half of them would lie in the seam with the next
    x=without(skip,turn_);q=x.data;bpy.ops.object.select_all(action='DESELECT');x.select_set(True);bpy.context.view_layer.objects.active=x;o.hide_render=True
    for y in sc.collection.objects:
        if y.type=='MESH' and y.name!='g': y.hide_render=y is not x and y is not first
    q.color_attributes.active_color=q.color_attributes['Lit'];c=np.empty(len(q.vertices)*3,np.float32);q.vertices.foreach_get('co',c);c=c.reshape(-1,3);vi=np.empty(len(q.loops),np.int32);q.loops.foreach_get('vertex_index',vi)
    st=np.array([p.loop_start for p in q.polygons]);tt=np.array([p.loop_total for p in q.polygons]);mid=np.add.reduceat(c[vi],st)/tt[:,None];fi=np.repeat(np.arange(len(st)),tt);d=mid[fi]-c[vi];e=np.linalg.norm(d,axis=1,keepdims=True);new=c.copy();new[vi]=c[vi]+d/np.maximum(e,1e-6)*np.minimum(.012,e*.3);q.vertices.foreach_set('co',new.ravel());q.update()
    bpy.ops.object.bake(type='DIFFUSE',pass_filter={'DIRECT','INDIRECT'},use_clear=True,target='VERTEX_COLORS');z=np.empty(len(q.loops)*4,np.float32);q.color_attributes['Lit'].data.foreach_get('color',z);L[~np.array([skip(i) for i in own])[pi]]=z.reshape(-1,4)[:,:3];first=first or x
bpy.data.objects.remove(first);bpy.data.objects.remove(x)
if 'sign' in MAT: SA.links.new(SL,SA.nodes['Principled BSDF'].inputs['Alpha'])
print('P light in',round(time.time()-t0),'s',flush=True)
# one light for one place on one plane
soft=np.array([SOFT(z,k) is True for z,k in keys])[own];nor[soft]=0
key=np.concatenate([np.round(co[li]*250).astype(np.int64),np.round(nor[pi]*4).astype(np.int64)],1);_,ix=np.unique(key,axis=0,return_inverse=True);ix=ix.ravel();wt=ar[pi]+1e-6;den=np.bincount(ix,wt);L=np.stack([np.bincount(ix,L[:,c]*wt)/den for c in range(3)],1)[ix]
fl=np.array([k=='floor' for z,k in keys])[own][pi];wa=np.array([k=='wall' for z,k in keys])[own][pi];print('P light: floor',L[fl].mean(0).round(2),'walls',L[wa].mean(0).round(2),'most',np.percentile(L,99.5).round(2),flush=True)
# screens give their own light
u=np.array(UV)
for c,m in SCREENS:
    x0,y0,x1,y1=CELL[c];e=1e-4;h=(u[:,0]>=x0-e)&(u[:,0]<=x1+e)&(1-u[:,1]>=y0-e)&(1-u[:,1]<=y1+e)&np.array([k=='props' for z,k in keys])[own][pi];L[h]=np.maximum(L[h],m)
E=np.ones((n,4),np.float32);E[:,:3]=np.sqrt(np.clip(L/4,.0006,1));lit.data.foreach_set('color',E.ravel());o.hide_render=False
# ---- the files
def fbx(n,L):
    bpy.ops.object.select_all(action='DESELECT')
    for x in L: x.select_set(True)
    bpy.ops.export_scene.fbx(filepath=G+'Models/'+n+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',colors_type='LINEAR',path_mode='STRIP')
parts=[];things=[];at=0
def weld(q,sharp=True):
    b=bmesh.new();b.from_mesh(q);n=len(b.faces);bmesh.ops.remove_doubles(b,verts=b.verts,dist=2e-5);print('P smooth',q.name,n,'->',len(b.faces),flush=True);b.to_mesh(q);b.free();q.polygons.foreach_set('use_smooth',[True]*len(q.polygons));sharp is True or q.set_sharp_from_angle(angle=sharp);q.update()
for (z,k),(v,f,t) in D.items():
    name=f'{z}__{NAME}_{k}';q=bpy.data.meshes.new(name);q.from_pydata(v,[],f);q.uv_layers.new(name='UVMap').data.foreach_set('uv',[c for p in t for c in p])
    if loose(z): q.uv_layers.new(name='Light').data.foreach_set('uv',[0]*len(t)*2);q.uv_layers.active=q.uv_layers['UVMap']
    q.color_attributes.new(name='Lit',type='FLOAT_COLOR',domain='CORNER').data.foreach_set('color',E[at:at+len(t)].ravel());at+=len(t);q.materials.append(mat(k));SOFT(z,k) and weld(q,SOFT(z,k));x=bpy.data.objects.new(name,q);sc.collection.objects.link(x);(things if loose(z) else parts).append(x)
assert at==n;fbx(NAME,parts);things and fbx(NAME+'_loose',things);print('P parts',len(parts),'loose',len(things),'on',len({x.name.split('_')[1] for x in things}),flush=True)
def shapes(n,S):
    q=bpy.data.meshes.new(n);v=[p for s in S for p in s];q.from_pydata(v,[],[(i,i+1,i+2,i+3) for i in range(0,len(v),4)]);x=bpy.data.objects.new(n,q);sc.collection.objects.link(x);return x
so=[shapes('stops',SOLID),shapes('block',BLOCK)]+([shapes('pane',PANE)] if 'PANE' in globals() else []);fbx(NAME+'_solid',so);print('P solid',len(SOLID),'blocks',len(BLOCK),flush=True)
for x in parts+so+things: x.hide_render=True
# ---- pictures: just what the game draws, its colours under this light
if len(A)>1:
    for k,m in MAT.items():
        n=m.node_tree;im=[x for x in n.nodes if x.type=='TEX_IMAGE'][0];c=n.nodes.new('ShaderNodeVertexColor');c.layer_name='Lit';s1=n.nodes.new('ShaderNodeVectorMath');s1.operation='MULTIPLY';n.links.new(c.outputs[0],s1.inputs[0]);n.links.new(c.outputs[0],s1.inputs[1]);s2=n.nodes.new('ShaderNodeVectorMath');s2.operation='MULTIPLY';n.links.new(s1.outputs[0],s2.inputs[0]);n.links.new(im.outputs[0],s2.inputs[1])
        e=n.nodes.new('ShaderNodeEmission');e.inputs[1].default_value=4;n.links.new(s2.outputs[0],e.inputs[0]);out=[x for x in n.nodes if x.type=='OUTPUT_MATERIAL'][0];sh=e.outputs[0]
        if k=='lamp': e.inputs[1].default_value=3;n.links.remove(e.inputs[0].links[0]);e.inputs[0].default_value=(1,1,.96,1)
        if k in('glass','clear') or k in CUT:
            mx=n.nodes.new('ShaderNodeMixShader');tr=n.nodes.new('ShaderNodeBsdfTransparent');n.links.new(tr.outputs[0],mx.inputs[1]);n.links.new(sh,mx.inputs[2]);sh=mx.outputs[0]
            if k in CUT: n.links.new(im.outputs[1],mx.inputs[0])
            else: mx.inputs[0].default_value=.12
        n.links.new(sh,out.inputs['Surface'])
    for y in list(sc.collection.objects):
        if y.type=='LIGHT': bpy.data.objects.remove(y)
    vis=without(lambda i:keys[i][0].startswith('curtain') and '--shut' not in sys.argv,'vis');o.hide_render=True;P=[a for a in A[2:] if a!='--shut'];sc.cycles.samples=10;sc.cycles.max_bounces=2;sc.cycles.transparent_max_bounces=8;sc.view_settings.view_transform='AgX';sc.render.resolution_x=1100;sc.render.resolution_y=560
    for i in range(0,len(P),6):
        a=Vector(map(float,P[i:i+3]));b=Vector(map(float,P[i+3:i+6]));cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));cam.data.lens=20;cam.data.clip_start=.05;cam.location=a;cam.rotation_euler=(b-a).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(cam);sc.camera=cam;sc.render.filepath=f'{A[1]}{i//6}.png';bpy.ops.render.render(write_still=True)
print('P done',round(time.time()-t0),'s',flush=True)
