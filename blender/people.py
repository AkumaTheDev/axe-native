# The three people the user made (source/people/character-1..3.glb, rigged at Mixamo): their bones get the names the hero's have, both sides are
# made even (the automatic rig put some hips and knees crooked), and each is sized to stand beside him. T shape, facing -y here (Unity's +z).
import bpy,sys,os,math
from mathutils import Vector
R=os.path.expanduser('~/projects/axe-native/');G=R+'unity/Assets/Game/'
TALL=1.50
NAME={'Hips':'hips','Spine':'spine','Spine1':'chest','Spine2':'upper_chest','Neck':'neck','Head':'head'}
for s,l in(('Left','L'),('Right','R')):
    NAME|={s+'Shoulder':'shoulder.'+l,s+'Arm':'upper_arm.'+l,s+'ForeArm':'lower_arm.'+l,s+'Hand':'hand.l' if l=='L' else 'hand.R',s+'UpLeg':'upper_leg.'+l,s+'Leg':'lower_leg.'+l,s+'Foot':'foot.'+l,s+'ToeBase':'toes.'+l,
     s+'HandMiddle1':'middle_proximal.'+l,s+'HandMiddle2':'middle_intermediate.'+l,s+'HandMiddle3':'middle_distal.'+l,s+'HandThumb1':'thumb_proximal.'+l,s+'HandThumb2':'thumb_intermediate.'+l,s+'HandThumb3':'thumb_distal.'+l}
def one(i):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=f'{R}source/people/character-{i}.glb')
    arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];me=[o for o in bpy.data.objects if o.type=='MESH' and o.parent==arm and len(o.data.vertices)>200][0]
    for o in list(bpy.data.objects):
        if o not in(arm,me): bpy.data.objects.remove(o)
    for b in arm.data.bones:
        n=b.name.replace('mixamorig:','')
        if n in NAME: b.name=NAME[n]
    pts=[me.matrix_world@v.co for v in me.data.vertices];low=min(p.z for p in pts);k=TALL/(max(p.z for p in pts)-low);mid=(min(p.x for p in pts)+max(p.x for p in pts))/2
    # the feet's middle under the hips
    feet=[p for p in pts if p.z<low+.25];fy=(min(p.y for p in feet)+max(p.y for p in feet))/2
    # rest pose: even sides
    bpy.context.view_layer.objects.active=arm;bpy.ops.object.mode_set(mode='EDIT');E=arm.data.edit_bones
    for b in E: b.use_connect=False
    M=arm.matrix_world;I=M.inverted()
    def even(n,z=None,x=None,y=None):
        a,b=E[n+('.L' if n!='hand' else '.l')],E[n+'.R'];p,q=M@a.head,M@b.head
        v=Vector(((p.x-mid+mid-q.x)/2 if x is None else x,(p.y+q.y)/2 if y is None else y,(p.z+q.z)/2 if z is None else z))
        for e,s in((a,1),(b,-1)): t=e.tail-e.head;e.head=I@Vector((mid+s*v.x,v.y,v.z));e.tail=e.head+t
        return v
    hz=(M@E['hips'].head).z
    for n in('upper_arm','lower_arm','hand','middle_proximal'): even(n)
    hy=(M@E['spine'].head).y
    kn=even('lower_leg',x=.125,y=hy-.012,z=.47);an=even('foot',x=.125,y=hy+.02,z=.17);up=even('upper_leg',x=.115,y=hy,z=.80);even('toes',x=.125,z=.05,y=hy-.16)
    for n in('hips','spine','chest','upper_chest','neck','head'): b=E[n];t=b.tail-b.head;h=M@b.head;h.x=mid;h.y=hy if n!='head' else h.y;b.head=I@h;b.tail=b.head+t
    b=E['hips'];t=b.tail-b.head;b.head=I@Vector((mid,hy,.88));b.tail=b.head+t
    print('P',i,'thigh',tuple(round(v,3) for v in up),'knee',tuple(round(v,3) for v in kn),'ankle',tuple(round(v,3) for v in an),'neck',[round(v,3) for v in M@E['neck'].head],'arm',[round(v,3) for v in M@E['upper_arm.L'].head],[round(v,3) for v in M@E['lower_arm.L'].head],[round(v,3) for v in M@E['hand.l'].head])
    bpy.ops.object.mode_set(mode='OBJECT')
    # skin that hangs on the wrong side of the middle, or on nothing
    g={v.index:v.name for v in me.vertex_groups};left=[n for n in g.values() if n.endswith(('.L','.l'))];wrong=0
    for v in me.data.vertices:
        x=(me.matrix_world@v.co).x-mid
        for q in v.groups:
            n=g[q.group]
            if q.weight>.02 and ((n.endswith(('.L','.l')) and x<-.05) or (n.endswith('.R') and x>.05)): wrong+=1
    none=sum(1 for v in me.data.vertices if sum(q.weight for q in v.groups)<.5)
    # life size, feet's middle at the origin
    for o in(arm,me):
        if o.parent is None: o.scale=[k]*3;o.location=(-mid*k,-fy*k,-low*k)
    bpy.context.view_layer.update();bpy.ops.object.select_all(action='SELECT');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    im=[x.image for x in me.data.materials[0].node_tree.nodes if x.type=='TEX_IMAGE'][0];im.scale(1024,1024);im.filepath_raw=f'{G}Textures/person_{i}_diff.jpg';im.file_format='JPEG';im.save(quality=92)
    me.name=f'body__person_{i}';me.data.name=me.name;arm.name=f'person_{i}'
    pts=[me.matrix_world@v.co for v in me.data.vertices]
    print('P',i,'scale',round(k,3),'low',round(min(p.z for p in pts),3),'high',round(max(p.z for p in pts),3),'front',round(min(p.y for p in pts),3),'back',round(max(p.y for p in pts),3),'weights on the wrong side',wrong,'on nothing',none)
    bpy.ops.export_scene.fbx(filepath=f'{G}Models/person_{i}.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',path_mode='STRIP',use_armature_deform_only=False)
for i in(1,2,3): one(i)
