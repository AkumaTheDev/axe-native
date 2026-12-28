# Makes a tree-felling swing for his proportions: the recorded one was for a normal-sized head and put the axe through his face.
# In: hero.blend  Out: hero_game.blend (swing replaced; hit lands on frame HIT). Options: check, sheet=<png>
import bpy,os,sys,math,functools
from mathutils import Matrix,Vector,Quaternion
from mathutils.bvhtree import BVHTree
print=functools.partial(print,flush=True);OPT=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
R=os.path.expanduser('~/projects/axe-native/source/');bpy.ops.wm.open_mainfile(filepath=R+'hero.blend')
S=bpy.context.scene;A=next(o for o in bpy.data.objects if o.type=='ARMATURE');ax=bpy.data.objects['AXE'];P=A.pose.bones;up=lambda:bpy.context.view_layer.update()
for t in A.animation_data.nla_tracks: t.mute=True
A.animation_data.action=bpy.data.actions['idle'];S.frame_set(1);rest={p.name:p.matrix_basis.copy() for p in P};A.animation_data.action=None
HIT,END=14,34
V=[v.co for v in ax.data.vertices];sl=[c for c in V if c.z<0];hy=(min(c.y for c in sl)+max(c.y for c in sl))/2;BL=1 if max(c.y for c in V)-hy>hy-min(c.y for c in V) else -1
d=lambda r,f,u:Vector((r,f,u)).normalized()   # right, forward, up
pos=lambda n:(A.matrix_world@P[n].matrix).translation
def wrot(n,q):
    p=P[n];m=A.matrix_world@p.matrix;h=m.translation.copy();p.matrix=A.matrix_world.inverted()@Matrix.Translation(h)@q.to_matrix().to_4x4()@Matrix.Translation(-h)@m;up()
def aim(n,c,t): wrot(n,pos(c).__sub__(pos(n)).normalized().rotation_difference(t))
def axes(): m=ax.matrix_world.to_3x3();return (m@Vector((0,0,1))).normalized(),(m@Vector((0,BL,0))).normalized()
def base():
    for p in P: p.matrix_basis=rest[p.name]
    up()
base();ua0=(pos('lower_arm.R')-pos('upper_arm.R')).normalized();fa0=(pos('hand.R')-pos('lower_arm.R')).normalized();h0,b0=axes()
print('FIX right hand x',round(pos('hand.R').x,2),'toes ahead y',round((pos('toes.L')-pos('foot.L')).y,2) if 'foot.L' in P else '','chin z',round(pos('neck').z,2),'shoulder z',round(pos('upper_arm.R').z,2),'blade side',BL)
K=[(1,0,ua0,fa0,h0,b0),(10,-42,d(.8,-.45,-.25),d(.75,.05,.1),d(.55,-.75,.12),d(.7,.5,-.1)),(HIT,12,d(.5,.75,-.4),d(.1,1,-.05),d(.05,1,0),d(-1,.05,0)),(18,36,d(.05,.85,-.4),d(-.55,.8,-.05),d(-.75,.65,0),d(-.65,-.75,0)),(END,0,ua0,fa0,h0,b0)]
ease=[lambda t:t*t*(3-2*t),lambda t:t**1.8,lambda t:1-(1-t)**2,lambda t:t*t*(3-2*t)]
act=bpy.data.actions['swing'];act.name='swing_old';act=bpy.data.actions.new('swing');act.use_fake_user=True;last={};rows=[]
for fr in range(1,END+1):
    i=next(i for i in range(len(K)-1) if K[i][0]<=fr<=K[i+1][0]);t=ease[i]((fr-K[i][0])/(K[i+1][0]-K[i][0]));a,b=K[i],K[i+1];mix=lambda j:a[j].slerp(b[j],t)
    yaw=math.radians(a[1]+(b[1]-a[1])*t);base();z=Vector((0,0,1))
    for n in('spine','chest','upper_chest'): wrot(n,Quaternion(z,yaw/3))
    wrot('head',Quaternion(z,-yaw*.8));aim('upper_arm.R','lower_arm.R',mix(2));aim('lower_arm.R','hand.R',mix(3))
    h,_=axes();H=mix(4);wrot('hand.R',h.rotation_difference(H));h,bl=axes();B=mix(5);B=(B-h*B.dot(h)).normalized();ang=math.atan2(bl.cross(B).dot(h),bl.dot(B));wrot('hand.R',Quaternion(h,ang))
    for p in P:
        p.rotation_mode='QUATERNION';q=p.rotation_quaternion.copy()
        if p.name in last and last[p.name].dot(q)<0: q.negate()
        last[p.name]=q
        if not p.name.startswith('hair'): rows.append((p.name,fr,tuple(q),tuple(p.location)))
C={}
def key(path,i,g,fr,v):
    k=(path,i)
    if k not in C: C[k]=act.fcurves.new(path,index=i,action_group=g)
    C[k].keyframe_points.insert(fr,v,options={'FAST'})
for n,fr,q,l in rows:
    for i in range(4): key(f'pose.bones["{n}"].rotation_quaternion',i,n,fr,q[i])
    if n=='hips':
        for i in range(3): key(f'pose.bones["{n}"].location',i,n,fr,l[i])
for c in C.values(): c.update()
bpy.data.actions.remove(bpy.data.actions['swing_old'])
for t in list(A.animation_data.nla_tracks):
    if t.name=='swing': A.animation_data.nla_tracks.remove(t)
t=A.animation_data.nla_tracks.new();t.name='swing';t.strips.new('swing',1,act);t.mute=True
# run: the recorded one is a drunk run that waves the axe through his head; use the walk's axe arm in time with it
rn,wk=bpy.data.actions['run'],bpy.data.actions['walk']
for n in('shoulder.R','upper_arm.R','lower_arm.R','hand.R'):
    pa=f'pose.bones["{n}"].rotation_quaternion'
    src=[wk.fcurves.find(pa,index=i) for i in range(4)]
    if None in src: print('FIX run: no walk curve for',n);continue
    for i in range(4):
        c=rn.fcurves.find(pa,index=i)
        if c: rn.fcurves.remove(c)
        c=rn.fcurves.new(pa,index=i,action_group=n)
        for f in range(1,57): c.keyframe_points.insert(f,src[i].evaluate(1+((f-1)*62/55)%31),options={'FAST'})
        c.update()
A.animation_data.action=act;bpy.ops.wm.save_as_mainfile(filepath=R+'hero_game.blend');print('FIX saved')
def mesh(o,zmin):
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=e.to_mesh();v=[e.matrix_world@x.co for x in m.vertices];m.calc_loop_triangles();f=[tuple(t.vertices) for t in m.loop_triangles if min(v[i].z for i in t.vertices)>zmin];e.to_mesh_clear();return BVHTree.FromPolygons(v,f)
for name,fs in(('swing',range(1,END+1,1)),('walk',range(1,33,4)),('run',range(1,57,7)),('idle',range(1,230,40))):
    A.animation_data.action=bpy.data.actions[name];r={}
    for fr in fs:
        S.frame_set(fr);z=pos('neck').z;n=sum(len(mesh(ax,-9).overlap(mesh(bpy.data.objects[o],z))) for o in('Body','HAIR'))
        if n: r[fr]=n
    print('FIX axe-in-head frames',name,r)
sh=next((o[6:] for o in OPT if o.startswith('sheet=')),None)
if sh:
    A.animation_data.action=act;c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));S.collection.objects.link(c);S.camera=c;c.data.type='ORTHO';c.data.ortho_scale=2.7
    l=bpy.data.objects.new('l',bpy.data.lights.new('l','SUN'));l.data.energy=4;l.rotation_euler=(.6,.5,2.6);S.collection.objects.link(l);w=bpy.data.worlds.new('w');w.color=(.5,.5,.5);S.world=w
    S.render.engine='CYCLES';S.cycles.samples=6;S.cycles.use_denoising=False;S.cycles.max_bounces=1;S.render.resolution_x=S.render.resolution_y=260;S.render.use_persistent_data=True
    for v,loc in(('front',Vector((1.6,4,1.7))),('top',Vector((2.5,-1.5,4)))):
        c.location=loc;c.rotation_euler=(loc-Vector((0,.25,.75))).to_track_quat('Z','Y').to_euler()
        for fr in(1,6,10,12,14,16,18,26): S.frame_set(fr);S.render.filepath=f'{sh}/{v}_{fr:02d}.png';bpy.ops.render.render(write_still=True)
    print('FIX sheet')
