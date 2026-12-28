# Adds the axe to SchizoAxe's right fist in every clip. In: schizoaxe_anim.blend  Out: hero.blend + hero.glb
import bpy,os,math
from mathutils import Matrix,Vector
R=os.path.expanduser('~/projects/axe-native/');bpy.ops.wm.open_mainfile(filepath=R+'source/schizoaxe_anim.blend')
A=next(o for o in bpy.data.objects if o.type=='ARMATURE');PB=A.pose.bones;A.animation_data.action=None
for t in A.animation_data.nla_tracks: t.mute=True
for p in PB: p.matrix_basis=Matrix()
up=lambda:bpy.context.view_layer.update();up();hd=lambda n:PB[n].head.copy()
FG=['index','middle','ring','little'];kn=[hd(n+'_proximal.R') for n in FG]
f=(hd('middle_proximal.R')-hd('hand.R')).normalized();k=kn[0]-kn[-1];k=(k-f*k.dot(f)).normalized();palm=k.cross(f).normalized();L=(hd('middle_distal.R')-hd('middle_proximal.R')).length
print('AX rest palm',[round(v,2) for v in palm],'(should point down)','finger',round(L,3))
def turn(p,ax,a): p.matrix=Matrix.Translation(p.head)@Matrix.Rotation(a,4,ax)@Matrix.Translation(-p.head)@p.matrix;up()
cx=f.cross(palm).normalized();fist=[]
for n in FG:
    for q,d in(('proximal',70),('intermediate',95),('distal',70)): turn(PB[f'{n}_{q}.R'],cx,math.radians(d));fist.append(f'{n}_{q}.R')
th=PB['thumb_proximal.R'];tip=(PB['thumb_distal.R'].tail-th.head).normalized();goal=(f*.75+palm*.65).normalized();turn(th,tip.cross(goal).normalized(),min(tip.angle(goal),.9));fist+=['thumb_proximal.R','thumb_intermediate.R','thumb_distal.R']
rot={n:PB[n].rotation_quaternion.copy() for n in fist}
for a in bpy.data.actions:
    for fc in list(a.fcurves):
        if any(f'["{n}"]' in fc.data_path for n in fist): a.fcurves.remove(fc)
    for n in fist:
        for i in range(4): a.fcurves.new(f'pose.bones["{n}"].rotation_quaternion',index=i,action_group=n).keyframe_points.insert(1,rot[n][i])
old=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=R+'source/ph/wooden_axe_03/wooden_axe_03.gltf');ax=next(o for o in bpy.data.objects if o not in old and o.type=='MESH');ax.name='AXE'
V=ax.data.vertices;AS=1.25;z1=max(v.co.z for v in V);sl=[v.co for v in V if v.co.z<0];hx,hy=[(min(c[i] for c in sl)+max(c[i] for c in sl))/2 for i in(0,1)]
rad=max(max(abs(c.x-hx),abs(c.y-hy)) for c in sl)*AS;slim=min(1,.30*L/rad)
for v in V:
    t=min(1,max(0,(v.co.z-(z1-.20))/.07));q=slim+(1-slim)*t;v.co.x=hx+(v.co.x-hx)*q;v.co.y=hy+(v.co.y-hy)*q
grip=sum(kn,Vector())/4+palm*(.42*L)+f*.22*L;yy=-f;sd=yy.cross(k)
W=A.matrix_world@Matrix.Translation(grip)@Matrix((sd,yy,k)).transposed().to_4x4()@Matrix.Scale(AS,4)@Matrix.Translation((-hx,-hy,.10))
for p in PB: p.matrix_basis=Matrix()
up();ax.parent=A;ax.parent_type='BONE';ax.parent_bone='hand.R';up();ax.matrix_world=W;up()
bpy.ops.wm.save_as_mainfile(filepath=R+'source/hero.blend');bpy.ops.export_scene.gltf(filepath=R+'source/hero.glb',export_animation_mode='NLA_TRACKS');print('AX saved',os.path.getsize(R+'source/hero.glb')>>10,'KB')
