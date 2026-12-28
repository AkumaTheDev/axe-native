# Puts Mixamo clips on SchizoAxe and saves source/schizoaxe_anim.blend + .glb with one action per clip.
import bpy,os,math
from mathutils import Matrix,Quaternion,Vector
R=os.path.expanduser('~/projects/axe-native/')
CLIPS={'idle':'Breathing Idle','walk':'Walking','run':'Drunk Run Forward (2)','swing':'Sword And Shield Slash'}
M={'hips':'Hips','spine':'Spine','chest':'Spine1','upper_chest':'Spine2','neck':'Neck','head':'Head'}
for s,S in(('L','Left'),('R','Right')):
    M.update({f'shoulder.{s}':S+'Shoulder',f'upper_arm.{s}':S+'Arm',f'lower_arm.{s}':S+'ForeArm',('hand.l' if s=='L' else 'hand.R'):S+'Hand',f'upper_leg.{s}':S+'UpLeg',f'lower_leg.{s}':S+'Leg',f'foot.{s}':S+'Foot',f'toes.{s}':S+'ToeBase'})
    for t,T in(('thumb','Thumb'),('index','Index'),('middle','Middle'),('ring','Ring'),('little','Pinky')):
        for i,p in enumerate(('proximal','intermediate','distal')): M[f'{t}_{p}.{s}']=f'{S}Hand{T}{i+1}'
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.preferences.addon_enable(module='io_scene_fbx');S=bpy.context.scene;S.render.fps=30
bpy.ops.import_scene.gltf(filepath=R+'source/SchizoAxe.glb');A=next(o for o in bpy.data.objects if o.type=='ARMATURE')
for o in list(bpy.data.objects):
    if o.type=='MESH' and not o.data.materials: bpy.data.objects.remove(o)
AW=A.matrix_world.to_quaternion();trest={b.name:AW@b.matrix_local.to_quaternion() for b in A.data.bones};order=[b.name for b in A.data.bones if b.name in M]
Z=Quaternion((0,0,1),math.pi) # Mixamo faces -Y, SchizoAxe faces +Y
hipz=(A.matrix_world@A.data.bones['hips'].head_local).z;A.animation_data_create()
for q in A.pose.bones: q.rotation_mode='QUATERNION'
for clip,f in CLIPS.items():
    old=set(bpy.data.objects);acts=set(bpy.data.actions);bpy.ops.import_scene.fbx(filepath=R+f'source/anim/{f}.fbx');new=[o for o in bpy.data.objects if o not in old];src=next(o for o in new if o.type=='ARMATURE')
    pre=next(b.name for b in src.data.bones if b.name.split(':')[-1]=='Hips')[:-4];act=src.animation_data.action;a,b=[int(round(v)) for v in act.frame_range]
    SW=src.matrix_world.to_quaternion();srest={n:SW@src.data.bones[pre+m].matrix_local.to_quaternion() for n,m in M.items() if pre+m in src.data.bones}
    miss=[m for m in M.values() if pre+m not in src.data.bones];shz=(src.matrix_world@src.data.bones[pre+'Hips'].head_local).z;k=hipz/shz
    na=bpy.data.actions.new(clip);na.use_fake_user=True;A.animation_data.action=na;h0=None;last={}
    for fr in range(a,b+1):
        S.frame_set(fr);want={}
        for n in order:
            if n in srest:
                d=(SW@src.pose.bones[pre+M[n]].matrix.to_quaternion())@srest[n].inverted();want[n]=(Z@d@Z.inverted())@trest[n]
        h=Z@((src.matrix_world@src.pose.bones[pre+'Hips'].head));h0=h0 or h.copy();out=fr-a+1
        world={}
        for bn in A.data.bones: # every bone in order, so untracked ones follow their parent
            par=bn.parent;pw=world[par.name] if par else None;follow=(pw@trest[par.name].inverted()@trest[bn.name]) if par else trest[bn.name]
            w=want.get(bn.name,follow);world[bn.name]=w
            if bn.name in want:
                q=(follow.inverted()@w).normalized();p=A.pose.bones[bn.name]
                if bn.name in last and q.dot(last[bn.name])<0: q.negate()
                last[bn.name]=q.copy();p.rotation_quaternion=q;p.keyframe_insert('rotation_quaternion',frame=out)
        # in place: keep the bounce and sway, drop forward travel
        pb=A.pose.bones['hips'];dz=(h.z-shz)*k;dx=(h.x-h0.x)*k;pb.location=trest['hips'].inverted()@Vector((dx,0,dz));pb.keyframe_insert('location',frame=out)
    print('CLIP',clip,'frames',b-a+1,'missing',miss[:6],'travel',[round(v*k,2) for v in(h-h0)])
    for o in new: bpy.data.objects.remove(o)
    for x in set(bpy.data.actions)-acts-{na}: bpy.data.actions.remove(x)
A.animation_data.action=None
for clip in CLIPS:
    t=A.animation_data.nla_tracks.new();t.name=clip;t.strips.new(clip,1,bpy.data.actions[clip]);t.mute=True
bpy.ops.wm.save_as_mainfile(filepath=R+'source/schizoaxe_anim.blend');bpy.ops.export_scene.gltf(filepath=R+'source/schizoaxe_anim.glb',export_animation_mode='NLA_TRACKS');print('SAVED',os.path.getsize(R+'source/schizoaxe_anim.glb')>>10,'KB')
