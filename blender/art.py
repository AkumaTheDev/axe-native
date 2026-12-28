# Draws the button art (hud.png, 4 x 4 pictures of 256) and the paint splats (splat.png, 4 round and 4 streaked) from pure shapes, so every edge is clean.
import bpy,os,math,random,sys
import numpy as np
T=os.path.expanduser('~/projects/axe-native/unity/Assets/Game/Textures/')
def save(n,x):
    h,w=x.shape[:2];i=bpy.data.images.new(n,w,h,alpha=True);i.colorspace_settings.name='Non-Color';i.alpha_mode='CHANNEL_PACKED';i.pixels=np.clip(x,0,1).astype(np.float32).ravel();i.filepath_raw=T+n+'.png';i.file_format='PNG';i.save()
S=256;Y,X=np.mgrid[0:S,0:S];X=(X+.5)/S*2-1;Y=(Y+.5)/S*2-1;px=2/S;R=np.hypot(X,Y)   # y up
aa=lambda d,s=1.2:np.clip(.5-d/(px*s),0,1);sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
INK=(.949,.965,.973);DIM=(.659,.714,.741);NIGHT=(.031,.047,.067)
class Pic:
    def __init__(s): s.c=np.zeros((S,S,3));s.a=np.zeros((S,S))
    def put(s,k,a):
        k=np.broadcast_to(np.asarray(k,float),(S,S,3));o=a+s.a*(1-a);s.c=np.where(o[...,None]>1e-5,(k*a[...,None]+s.c*(s.a*(1-a))[...,None])/np.maximum(o,1e-5)[...,None],k);s.a=o;return s
    def out(s): return np.dstack([s.c,s.a])
seg=lambda ax,ay,bx,by:(lambda t:np.hypot(X-ax-t*(bx-ax),Y-ay-t*(by-ay)))(np.clip(((X-ax)*(bx-ax)+(Y-ay)*(by-ay))/((bx-ax)**2+(by-ay)**2),0,1))
def rbox(cx,cy,w,h,r): q=np.abs(X-cx)-w+r;v=np.abs(Y-cy)-h+r;return np.hypot(np.maximum(q,0),np.maximum(v,0))+np.minimum(np.maximum(q,v),0)-r
glyph={'A':lambda:np.minimum(np.minimum(seg(-.27,-.36,0,.38),seg(.27,-.36,0,.38)),seg(-.17,-.12,.17,-.12)),
 'X':lambda:np.minimum(seg(-.25,-.36,.25,.36),seg(-.25,.36,.25,-.36)),'Y':lambda:np.minimum(np.minimum(seg(-.26,.37,0,.02),seg(.26,.37,0,.02)),seg(0,.02,0,-.37)),
 'B':lambda:np.minimum(np.where(X>-.2,np.minimum(np.abs(rbox(-.09,.185,.30,.185,.17)),np.abs(rbox(-.06,-.185,.31,.185,.18))),9),seg(-.2,-.37,-.2,.37))}
def shadow(p,r): return p.put(NIGHT,.42*(1-sm(r-.05,min(1,r+.2),R)))
# a glass button: smoked body lit from above, a bright bevelled rim and a thin inner line
def glass(r,held,rim=.045):
    p=shadow(Pic(),r);lit=sm(-1,1,Y/r)
    body=np.stack([(.10+.13*lit)*k for k in(.86,.98,1.1)],-1) if not held else np.stack([(.62+.34*lit)*k for k in(.97,.99,1)],-1);p.put(body,aa(R-r)*(.52 if not held else .92))
    p.put((1,1,1),aa(R-r)*np.clip(1-np.hypot(X/(r*.95),(Y-r*.55)/(r*.55)),0,1)**1.3*(.30 if not held else .5));p.put((0,0,0),aa(R-r)*sm(r*.72,r,R)*.22)
    d=np.abs(R-r+rim/2)-rim/2;p.put(np.stack([(.60+.40*lit)*k for k in INK],-1),aa(d));p.put(INK,aa(np.abs(R-r+rim+.035)-.004)*.35);return p
def ringpic(held):
    p=glass(.90,held,.05);k=NIGHT if held else INK
    p.put(k,aa(np.abs(R-.40)-.022));p.put(k,aa(R-.075))
    for i in range(4): a=i*math.pi/2;c,s=math.cos(a),math.sin(a);p.put(k,aa(seg(c*.40,s*.40,c*.60,s*.60)-.022))
    return p
def fire(held):
    p=shadow(Pic(),.86);lit=sm(-1,1,Y/.86);b=(.80 if held else .60)
    p.put(np.stack([(b*.72+b*.42*lit)*k for k in INK],-1),aa(R-.86));p.put((0,0,0),aa(R-.86)*sm(.55,.86,R)*.25);p.put((1,1,1),aa(R-.86)*np.clip(1-np.hypot(X/.75,(Y-.45)/.42),0,1)**1.4*.55)
    p.put(np.stack([(.70+.30*lit)*k for k in(1,1,1)],-1),aa(np.abs(R-.835)-.028));p.put(NIGHT,aa(np.abs(R-.76)-.006)*.35);return p
def poly(P,x,y):
    d=np.full(x.shape,9.);w=np.ones(x.shape);n=len(P)
    for i in range(n):
        ax,ay=P[i];bx,by=P[i-1];ex,ey=bx-ax,by-ay;t=np.clip(((x-ax)*ex+(y-ay)*ey)/(ex*ex+ey*ey),0,1);d=np.minimum(d,np.hypot(x-ax-ex*t,y-ay-ey*t))
        c1,c2,c3=y>=ay,y<by,ex*(y-ay)>ey*(x-ax);w=np.where((c1&c2&c3)|(~c1&~c2&~c3),-w,w)
    return d*w
def axe():
    c,s=math.cos(.6),math.sin(.6);x=X*c+Y*s-.12;y=-X*s+Y*c
    edge=[(-.56+.13*(1-((k-4)/4)**2)*-1,.68-.62*k/8) for k in range(9)]
    head=poly([(.13,.50),(-.16,.47)]+edge+[(-.16,.24),(.13,.21)],x,y)-.02
    return np.minimum(head,np.hypot(x,np.maximum(np.abs(y)-.62,0))-.055)
def drop(): 
    d=R-.30
    for a,r,q in((.3,.42,.13),(1.25,.40,.16),(2.3,.44,.12),(3.3,.40,.17),(4.3,.43,.13),(5.3,.42,.15)): e=np.hypot(X-math.cos(a)*r,Y-math.sin(a)*r)-q;k=.14;h=np.clip(.5+.5*(e-d)/k,0,1);d=e*(1-h)+d*h-k*h*(1-h)
    for a,r,q in((.8,.70,.055),(2.0,.72,.045),(3.9,.73,.06),(5.8,.70,.045)): d=np.minimum(d,np.hypot(X-math.cos(a)*r,Y-math.sin(a)*r)-q)
    return d
flat=lambda d:Pic().put((1,1,1),aa(d))
base=shadow(Pic(),.90);base.put(NIGHT,aa(R-.9)*.26);base.put(NIGHT,aa(R-.9)*sm(.45,.9,R)*.22);base.put(np.stack([(.62+.38*sm(-1,1,Y))*k for k in INK],-1),aa(np.abs(R-.88)-.018)*.9)
for i in range(4): a=i*math.pi/2;c,s=math.cos(a),math.sin(a);base.put(INK,aa(np.abs((X*c+Y*s)-.74+np.abs(-X*s+Y*c)*.55)-.016)*((np.abs(-X*s+Y*c)<.08)&(X*c+Y*s>0))*.65)
nub=glass(.90,False,.06);nub.put(INK,aa(np.abs(R-.34)-.02)*.5)
cells=[glass(.9,False),glass(.9,True),ringpic(False),ringpic(True),fire(False),fire(True),base,nub]+[flat(glyph[g]()-.062) for g in 'ABXY']+[flat(axe()),flat(drop()),Pic().put(NIGHT,(1-sm(0,1,R))),Pic().put((1,1,1),(1-sm(.2,1,R))**2)]
A=np.zeros((4*S,4*S,4))
for i,p in enumerate(cells): r,c=3-i//4,i%4;A[r*S:(r+1)*S,c*S:(c+1)*S]=p.out()
save('hud',A)
# splats: 00's recipe (blot, lobes on the rim, droplets; glancing ones a run of discs with droplets thrown ahead)
S=512;Y,X=np.mgrid[0:S,0:S];X=(X+.5)/S*2-1;Y=(Y+.5)/S*2-1;px=2/S;P=np.zeros((2*S,4*S,4))
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1);return b*(1-h)+a*h-k*h*(1-h)
for i in range(8):
    q=random.Random(20+i);smear=1 if i<4 else 2.8;half=2.9 if i<4 else 4.4;off=0 if i<4 else -2.4;x=X*half-off;y=Y*half;d=np.full((S,S),9.)
    links=1+round((smear-1)*3.5);yy=0
    for l in range(links): t=l/max(links,2);r=(1-.6*t)*q.uniform(.92,1.08);yy=max(-.2,min(.2,yy+q.uniform(-.08,.08)));d=smin(d,np.hypot(x-.4*l,y-yy)-r,.18)
    for _ in range(q.randint(5,8)): a=q.uniform(0,6.283);r=q.uniform(.22,.42);d=smin(d,np.hypot(x-math.cos(a)*.84*(smear**.5 if math.cos(a)>0 else 1),y-math.sin(a)*.84)-r,.22)
    # a torn, uneven rim: many small lobes, so no blot looks like a block
    for _ in range(26):
        a=q.uniform(0,6.283);out=np.hypot(np.arange(60)*.05*math.cos(a),0)*0+np.arange(60)*.05;ix=np.clip(((out*math.cos(a)+off)/half+1)/2*S,0,S-1).astype(int);iy=np.clip((out*math.sin(a)/half+1)/2*S,0,S-1).astype(int);rim=out[np.argmax(d[iy,ix]>0)];r=q.uniform(.05,.17);k=rim+q.uniform(-.06,.10);d=smin(d,np.hypot(x-math.cos(a)*k,y-math.sin(a)*k)-r,.09)
    for _ in range(q.randint(3,5)):
        a=q.uniform(-math.pi/smear,math.pi/smear);L=q.uniform(1.25,1.9);x1,y1=math.cos(a)*L*(1+(smear-1)*.45),math.sin(a)*L;t=np.clip((x*x1+y*y1)/(x1*x1+y1*y1),0,1);d=smin(d,np.hypot(x-t*x1,y-t*y1)-(.16*(1-t)+.03),.12);d=smin(d,np.hypot(x-x1,y-y1)-q.uniform(.07,.13),.08)
    for _ in range(q.randint(7,12)): a=q.uniform(-math.pi/smear,math.pi/smear);L=q.uniform(1.3,2.6);k=1+(smear-1)*.6;d=np.minimum(d,np.hypot((x-math.cos(a)*L*k)/(1.35 if smear>1 else 1),y-math.sin(a)*L)-q.uniform(.05,.19)*(1.6/(L**.6))*.62)
    h=np.sqrt(np.clip(-d/.34,0,1))*(.92+.08*np.sin(x*5+i)*np.cos(y*4));edge=np.minimum(1-np.abs(X),1-np.abs(Y));d=np.maximum(d,(.03-edge)*half)
    gy,gx=np.gradient(h*.30,2*half/S);n=np.stack([-gx,-gy,np.ones_like(gx)],-1);n/=np.linalg.norm(n,axis=-1,keepdims=True);r,c=1-i//4,i%4
    P[r*S:(r+1)*S,c*S:(c+1)*S]=np.dstack([n[...,0]*.5+.5,n[...,1]*.5+.5,h,np.clip(.5-d/.16,0,1)])
save('splat',P);print('P art ok')
