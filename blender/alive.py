# Blinking eyes, moving hair pattern and swinging hair, with the numbers from SchizoAxe's own VRM file.
import bpy,math
from mathutils import Matrix,Vector
SCROLL,SPIN,STIFF,DRAG=.0618,.03,1.0,.4      # uv/s, turns/s, spring stiffness, spring drag
def mapped(m):
    N=m.node_tree.nodes;L=m.node_tree.links;t=next(n for n in N if n.type=='TEX_IMAGE')
    for l in list(t.inputs[0].links): L.remove(l)
    c=N.new('ShaderNodeTexCoord');p=N.new('ShaderNodeMapping');L.new(c.outputs['UV'],p.inputs[0]);L.new(p.outputs[0],t.inputs[0]);t.extension='REPEAT';return p
class Alive:
    def __init__(s,arm,stage,end,blinks,fps=30):
        mat=lambda k:next(m for m in bpy.data.materials if m.name.startswith(k));s.eye=mapped(mat('m_eyes_schizo'));s.hair=mapped(mat('m_hair0'));s.arm=arm;s.fps=fps;s.blinks=blinks;s.pose={}
        B=arm.data.bones;order=[]
        def walk(b):
            if b.name.startswith('hair'): order.append(b)
            for c in b.children: walk(c)
        for b in B:
            if not b.parent: walk(b)
        tip=lambda b:b.matrix_local.inverted()@(b.children[0].head_local if b.children and (b.children[0].head_local-b.head_local).length>1e-3 else b.tail_local)
        loc={b.name:b.parent.matrix_local.inverted()@b.matrix_local for b in order};tips={b.name:tip(b) for b in order};cur={};prev={}
        for fr in [1]*20+list(range(1,end+1)):          # settle first, then play
            stage(fr);W={};out={};dt=1/fps
            for b in order:
                pm=W.get(b.parent.name) or arm.matrix_world@arm.pose.bones[b.parent.name].matrix;m=pm@loc[b.name];h=m.translation;want=m@tips[b.name];ln=(want-h).length
                c=cur.get(b.name,want);p=prev.get(b.name,want);n=c+(c-p)*(1-DRAG)+(want-h).normalized()*STIFF*dt;n=h+(n-h).normalized()*ln;prev[b.name],cur[b.name]=c,n
                q=(want-h).rotation_difference(n-h);m2=Matrix.Translation(h)@q.to_matrix().to_4x4()@Matrix.Translation(-h)@m;W[b.name]=m2;out[b.name]=(m.inverted()@m2).to_quaternion()
            s.pose[fr]=out
    def apply(s,fr):
        t=fr/s.fps;s.eye.inputs['Location'].default_value=(.5 if any(b<=fr<b+5 for b in s.blinks) else 0,0,0)
        a=SPIN*math.tau*t;v=Vector((SCROLL*t-.5,-SCROLL*t-.5));c,n=math.cos(a),math.sin(a)
        s.hair.inputs['Rotation'].default_value=(0,0,a);s.hair.inputs['Location'].default_value=(.5+c*v.x-n*v.y,.5+n*v.x+c*v.y,0)
        for k,q in s.pose[fr].items(): p=s.arm.pose.bones[k];p.rotation_mode='QUATERNION';p.rotation_quaternion=q
        bpy.context.view_layer.update()
