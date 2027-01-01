# Takes the shadow of the old house number out of the shop's picture of light (shop_light.png): under each number the wall's light is drawn
# anew from what lies round it. Run once, after shop.py and number.py.
import bpy,numpy as np
from mathutils import Vector
G='/root/projects/axe-native/unity/Assets/Game/';bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=G+'Models/shop.fbx')
im=bpy.data.images.load(G+'Textures/shop_light.png');im.colorspace_settings.name='Non-Color';W,H=im.size;P=np.empty(W*H*4,np.float32);im.pixels.foreach_get(P);P=P.reshape(H,W,4);was=P.copy()
BOX=[((-5.44,3.17,4.83),(-5.03,5.15,5.52)),((1.29,-6.21,5.04),(2.86,-5.87,5.60))];M=.16
o=bpy.data.objects['shop__shop_out_blue'];m=o.data;L=m.uv_layers['Light'].data;X=o.matrix_world
mask=np.zeros((H,W),bool)
for a,b in BOX:
    a,b=Vector(a),Vector(b);c=(a+b)/2
    for p in m.polygons:
        q=[X@m.vertices[i].co for i in p.vertices];n=(q[1]-q[0]).cross(q[2]-q[0])
        if n.length<1e-6: continue
        n.normalize()
        # the wall it hangs on: upright, close behind it
        if abs(n.z)>.2 or abs(n.dot(c-q[0]))>.35: continue
        uv=[Vector((*L[i].uv,0)) for i in p.loop_indices];A,B,C=uv[:3]
        D=np.array([[B.x-A.x,C.x-A.x],[B.y-A.y,C.y-A.y]])*[[W],[W]];
        if abs(np.linalg.det(D))<1: continue
        x0,x1=min(u.x for u in uv)*W,max(u.x for u in uv)*W;y0,y1=min(u.y for u in uv)*H,max(u.y for u in uv)*H
        ys,xs=np.mgrid[max(0,int(y0)-1):min(H,int(y1)+2),max(0,int(x0)-1):min(W,int(x1)+2)]
        if not xs.size: continue
        k=np.linalg.solve(D,np.stack([(xs+.5-A.x*W).ravel(),(ys+.5-A.y*H).ravel()]));s,t=k.reshape(2,*xs.shape);E,F=q[1]-q[0],q[2]-q[0]
        w=[q[0][i]+s*E[i]+t*F[i] for i in range(3)];hang=1e9
        d=[w[i]-c[i] for i in range(3)];side=Vector((-n.y,n.x,0));r=abs((b-a).x*side.x)+abs((b-a).y*side.y) if 1 else 0
        r=max(abs((b-a).x),abs((b-a).y))
        ins=(s>-.02)&(t>-.02)&(s+t<1.02)&(abs(d[0]*side.x+d[1]*side.y)<r/2+M)&(abs(d[2])<(b.z-a.z)/2+M)
        if ins.any(): mask[ys[ins],xs[ins]]=True;print('LIGHT wall',[round(v,2) for v in n],'points',int(ins.sum()),'uv',int(x0),int(x1),int(y0),int(y1))
print('LIGHT mask',int(mask.sum()),'of',W,H)
assert 200<mask.sum()<200000
ys,xs=np.where(mask);done=np.zeros_like(mask)
# each piece by itself: a smooth skin over what lies round it
from collections import deque
for y,x in zip(ys,xs):
    if done[y,x]: continue
    q=deque([(y,x)]);done[y,x]=True;T=[]
    while q:
        a=q.popleft();T.append(a)
        for dy,dx in((1,0),(-1,0),(0,1),(0,-1)):
            b=(a[0]+dy,a[1]+dx)
            if 0<=b[0]<H and 0<=b[1]<W and mask[b] and not done[b]: done[b]=True;q.append(b)
    T=np.array(T);y0,x0=T.min(0)-1;y1,x1=T.max(0)+2;y0=max(y0,0);x0=max(x0,0);Z=P[y0:y1,x0:x1,:3];K=mask[y0:y1,x0:x1];Z[K]=Z[~K].mean(0) if (~K).any() else Z.mean((0,1))
    for i in range(2500):
        N=np.pad(Z,((1,1),(1,1),(0,0)),'edge');A=(N[2:,1:-1]+N[:-2,1:-1]+N[1:-1,2:]+N[1:-1,:-2])/4;Z[K]=A[K]
    print('LIGHT healed',K.shape,int(K.sum()),'most changed',round(float(abs(P[y0:y1,x0:x1,:3]-was[y0:y1,x0:x1,:3]).max()),3),'at the rim',[round(float(v),3) for v in Z[~K].std(0)] if (~K).any() else '')
im.pixels.foreach_set(P.ravel());im.filepath_raw=G+'Textures/shop_light.png';im.file_format='PNG';im.save()
