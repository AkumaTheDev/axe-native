# The Zabubus warehouse, small: goods come in by the left roller door, stand on racks along two aisles, are packed at three tables, and leave on
# the belt by the right door; an office in the back corner. All of it made here.   blender.sh -b --python ware.py -- samples [picture x y z tx ty tz]...
# -> Models/ware.fbx (one mesh a material and part, its light in the corners' colours), Models/ware_solid.fbx (what stops things; "block": what 00's
# movement is told). x to the right as one walks in, y inwards, z up; the middle of the plot is the origin; pictures by ware_art.py.
import bpy,math,json,sys,random,time
import numpy as np
from mathutils import Matrix,Vector
R='/root/projects/axe-native/';G=R+'unity/Assets/Game/';J=json.load(open(R+'source/ware/cells.json'));CELL=J['cells'];SIGN=J['sign'];A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);rnd=random.Random(4)
W,F,B,EAVE,TOP,DOOR,WIDE=7.0,-7.5,10.5,4.6,5.7,3.0,3.2;IN,OUT=-4.0,3.2      # half its width, front, back, eaves, ridge, the doors' height and width, their middles
D={};SOLID=[];BLOCK=[];I4=Matrix.Identity(4);M=Matrix.Translation;turn=lambda a,ax='Z':Matrix.Rotation(math.radians(a),4,ax)
def put(zone,mat,P,uv):
    v,f,t=D.setdefault((zone,mat),([],[],[]));n=len(v);v+=[tuple(p) for p in P];f.append(tuple(range(n,n+len(P))));t+=uv
def quad(zone,mat,p,uv,step=0):
    # p: lower left, lower right, upper right, upper left, as seen; cut up finely where light falls on it
    p=[Vector(q) for q in p];a=max(1,round((p[1]-p[0]).length/step)) if step else 1;b=max(1,round((p[3]-p[0]).length/step)) if step else 1
    at=lambda q,u,w:(q[0]*(1-u)+q[1]*u)*(1-w)+(q[3]*(1-u)+q[2]*u)*w;t=[Vector(q) for q in uv]
    for j in range(b):
        for i in range(a): c=[(i/a,j/b),((i+1)/a,j/b),((i+1)/a,(j+1)/b),(i/a,(j+1)/b)];put(zone,mat,[at(p,*q) for q in c],[tuple(at(t,*q)) for q in c])
def rect(c): x0,y0,x1,y1=CELL[c] if isinstance(c,str) else c;return [(x0,1-y1),(x1,1-y1),(x1,1-y0),(x0,1-y0)]
def corners(lo,hi):
    (x0,y0,z0),(x1,y1,z1)=lo,hi
    return {'-x':[(x0,y1,z0),(x0,y0,z0),(x0,y0,z1),(x0,y1,z1)],'+x':[(x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)],'-y':[(x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1)],
            '+y':[(x1,y1,z0),(x0,y1,z0),(x0,y1,z1),(x1,y1,z1)],'+z':[(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],'-z':[(x0,y1,z0),(x1,y1,z0),(x1,y0,z0),(x0,y0,z0)]}
def solid(lo,hi,X=I4,to=None): (SOLID if to is None else to).append([tuple(X@Vector(p)) for k,s in corners(lo,hi).items() for p in s])
def block(lo,hi): solid(lo,hi,to=BLOCK)
def box(zone,lo,hi,cells='white',X=I4,skip='-z',hard=True,step=0):
    c=cells if isinstance(cells,dict) else {'*':cells}
    for k,p in corners(lo,hi).items():
        if k not in skip.split(): quad(zone,'props',[X@Vector(q) for q in p],rect(c.get(k,c.get('*'))),step)
    if hard: solid(lo,hi,X)
def lathe(zone,X,prof,cell,n=12,cap=None,rep=1,hard=True):
    x0,y0,x1,y1=CELL[cell];zs=[z for r,z in prof];zl,zh=min(zs),max(zs);C=[(math.cos(2*math.pi*i/n),math.sin(2*math.pi*i/n)) for i in range(n+1)]
    for (r0,z0),(r1,z1) in zip(prof,prof[1:]):
        for i in range(n):
            u=lambda k:x0+(x1-x0)*((k*rep/n)-math.floor(i*rep/n+1e-6));v=lambda z:1-(y1+(y0-y1)*(z-zl)/(zh-zl+1e-9));(a,b),(c,d)=C[i],C[i+1]
            put(zone,'props',[X@Vector(p) for p in((a*r0,b*r0,z0),(c*r0,d*r0,z0),(c*r1,d*r1,z1),(a*r1,b*r1,z1))],[(u(i),v(z0)),(u(i+1),v(z0)),(u(i+1),v(z1)),(u(i),v(z1))])
    if cap: x0,y0,x1,y1=CELL[cap];r,z=prof[-1];put(zone,'props',[X@Vector((a*r,b*r,z)) for a,b in C[:-1]],[((x0+x1)/2+(x1-x0)*.48*a,1-(y0+y1)/2+(y1-y0)*.48*b) for a,b in C[:-1]])
    r=max(r for r,z in prof)*.92
    if hard: solid((-r,-r,zl),(r,r,zh),X)
def sign(zone,cell,mid,wide,face,mat='sign',off=.014,cells=None):
    # a name or a board flat on a wall that looks to `face`
    x0,y0,x1,y1=(SIGN if mat=='sign' else CELL)[cell];a=(y1-y0)*(512 if mat=='sign' else 2048)/((x1-x0)*(1024 if mat=='sign' else 2048));h=wide*a;m=Vector(mid);n={'-y':(0,-1,0),'+y':(0,1,0),'+x':(1,0,0),'-x':(-1,0,0)}[face];n=Vector(n);r=Vector((0,0,1)).cross(n);m+=n*off;u=Vector((0,0,h/2));r=r*(wide/2)
    quad('flat' if mat=='props' else zone,mat,[m-r-u,m+r-u,m+r+u,m-r+u],rect((x0,y0,x1,y1)),.5 if wide>1.5 else 0);return h
NEXT=0
def th(tray,kind):
    # a thing of its own, that can be shot and struck off its place (Loose.cs); what lies on one table or shelf wakes together
    global NEXT;NEXT+=1;return f'i{NEXT:03}_{tray:02}_{kind}'
def tiles(p,o,k,ax): return [((q[ax[0]]-o[0])/k,(q[ax[1]]-o[1])/k) for q in p]
def wall(face,at,a0,a1,z0,z1,holes=(),mat='wall',step=.45,k=2,zone='shell'):
    # an upright sheet looking to `face` with openings (a0,a1,z0,z1) left out
    As=sorted({a0,a1,*[h[i] for h in holes for i in(0,1)]});Zs=sorted({z0,z1,*[h[i] for h in holes for i in(2,3)]});ax=0 if face[1]=='y' else 1
    for l,r in zip(As,As[1:]):
        for d,u in zip(Zs,Zs[1:]):
            if any(h[0]<=l and r<=h[1] and h[2]<=d and u<=h[3] for h in holes): continue
            P=lambda a,z:(a,at,z) if ax==0 else (at,a,z);p=[P(l,d),P(r,d),P(r,u),P(l,u)]
            if face in('+y','-x'): p=[p[1],p[0],p[3],p[2]]
            quad(zone,mat,p,tiles(p,(0,0),k,(ax,2)),step)
# ---- the shell
T=.16;gaps=[(d-WIDE/2,d+WIDE/2,0,DOOR) for d in(IN,OUT)];WIN=[(y,y+1.8,3.35,4.15) for y in(-6.2,-2.6,1.0,4.6)]
def flat(zone,mat,x0,x1,y0,y1,z,k,step,up=True):
    p=[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)];p=p if up else p[::-1];quad(zone,mat,p,tiles(p,(0,0),k,(0,1)),step)
flat('shell','floor',-W,W,F,B,0,4,.2);flat('shell','floor',-W-T,W+T,F-3.3,F,0,4,.4)
for f,at,a0,a1 in(('-y',F-3.3,-W-T,W+T),('-x',-W-T,F-3.3,F),('+x',W+T,F-3.3,F)): wall(f,at,a0,a1,-.45,0,mat='floor',step=.6,k=4)
solid((-W-T,F-3.3,-.45),(W+T,B+T,0));block((-W-T,F-3.3,-.45),(W+T,B+T,0))
wall('+y',F,-W,W,0,EAVE,gaps);wall('-y',B,-W,W,0,EAVE);wall('+x',-W,F,B,0,EAVE,WIN);wall('-x',W,F,B,0,EAVE,WIN)
wall('-y',F-T,-W-T,W+T,-.05,EAVE,gaps,'clad');wall('+y',B+T,-W-T,W+T,-.45,EAVE,(),'clad',.9);wall('-x',-W-T,F-T,B+T,-.45,EAVE,WIN,'clad',.9);wall('+x',W+T,F-T,B+T,-.45,EAVE,WIN,'clad',.9)
def gable(y,face,mat,w):
    n=14
    for i in range(n):
        a,b=-w+2*w*i/n,-w+2*w*(i+1)/n;h=lambda x:EAVE+(TOP-EAVE)*(1-abs(x)/w);p=[(a,y,EAVE),(b,y,EAVE),(b,y,h(b)),(a,y,h(a))]
        if face=='+y': p=[p[1],p[0],p[3],p[2]]
        p=[q for k,q in enumerate(p) if k<2 or q[2]>EAVE+1e-6];put('shell',mat,p,tiles(p,(0,0),2,(0,2)))
gable(F,'+y','wall',W);gable(B,'-y','wall',W);gable(F-T,'-y','clad',W+T);gable(B+T,'+y','clad',W+T)
L=.35;S=(TOP-EAVE)/W
for s in(-1,1):
    e=W+T+L;z=lambda x:TOP-S*abs(x);P=lambda x,y,up:(s*x,y,z(x)+up);p=[P(e,F-T-L,.14),P(0,F-T-L,.14),P(0,B+T+L,.14),P(e,B+T+L,.14)];p=p if s<0 else p[::-1]
    t=lambda p:[(q[1]/2,abs(q[0])/2) for q in p];quad('roof','deck',p,t(p),1.1);p=[P(W,F,0),P(0,F,0),P(0,B,0),P(W,B,0)];p=p[::-1] if s<0 else p;quad('roof','deck',p,t(p),.7)
    p=[P(e,F-T-L,0),P(0,F-T-L,0),P(0,F-T-L,.14),P(e,F-T-L,.14)];p=p if s<0 else [p[1],p[0],p[3],p[2]];put('roof','props',p,rect('blue'));p=[P(e,F-T-L,0),P(W,F-T-L,0),P(W,F-T,0),P(e,F-T,0)]
    p=[P(e,F-T-L,0),P(0,F-T-L,0),P(0,F-T,0),P(e,F-T,0)];put('roof','props',p if s>0 else p[::-1],rect('light'));p=[P(e,B+T+L,0),P(e,F-T-L,0),P(e,F-T-L,.14),P(e,B+T+L,.14)];put('roof','props',p if s<0 else [p[1],p[0],p[3],p[2]],rect('blue'))
    p=[P(e,F-T-L,0),P(e,B+T+L,0),P(W+T,B+T+L,0),P(W+T,F-T-L,0)];put('roof','props',p if s<0 else p[::-1],rect('light'))
    a=[P(0,F-T-L,.14),P(e,F-T-L,.14),P(e,B+T+L,.14),P(0,B+T+L,.14)];lo=[(x,y,q-.14) for x,y,q in a]
    for to in(SOLID,BLOCK): q=[a[0],a[1],a[2],a[3],lo[3],lo[2],lo[1],lo[0],a[0],a[3],lo[3],lo[0],a[1],a[0],lo[0],lo[1],a[2],a[1],lo[1],lo[2],a[3],a[2],lo[2],lo[3]];to.append(q if s>0 else [q[i+3-j] for i in range(0,24,4) for j in range(4)])
def both(lo,hi): solid(lo,hi);block(lo,hi)
for x0,x1 in((-W-T,IN-WIDE/2),(IN+WIDE/2,OUT-WIDE/2),(OUT+WIDE/2,W+T)): both((x0,F-T,-.1),(x1,F,EAVE))
for d in(IN,OUT): both((d-WIDE/2,F-T,DOOR),(d+WIDE/2,F,EAVE))
both((-W-T,B,-.1),(W+T,B+T,EAVE));both((-W-T,F-T,-.1),(-W,B+T,EAVE));both((W,F-T,-.1),(W+T,B+T,EAVE))
for y in(F,B):
    for i in range(7): x=i-3.5;h=EAVE+S*(W-max(abs(x*2),abs(x*2+2)));both((x*2,y-T if y<0 else y,EAVE),(x*2+2,y if y<0 else y+T,h)) if h>EAVE+.05 else None
# window frames and panes
for s in(-1,1):
    for y0,y1,z0,z1 in WIN:
        a,b=sorted((s*W,s*(W+T)));e=.05
        for lo,hi in(((a,y0,z0),(b,y1,z0+e)),((a,y0,z1-e),(b,y1,z1)),((a,y0,z0),(b,y0+e,z1)),((a,y1-e,z0),(b,y1,z1)),((a+.05,(y0+y1)/2-.02,z0),(b-.05,(y0+y1)/2+.02,z1))): box('shell',lo,hi,'white',skip='',hard=False)
        x=s*(W+T/2);p=[(x,y0,z0),(x,y1,z0),(x,y1,z1),(x,y0,z1)];put('shell','glass',p if s>0 else [p[1],p[0],p[3],p[2]],[(0,0),(1,0),(1,1),(0,1)])
hx,hy,hX,hY=CELL['hazard']
def stripes(a,b):
    z=0
    while z<DOOR: u=min(z+.5,DOOR);c=(hx,hY-(hY-hy)*(u-z)*2,hx+(hX-hx)*.2,hY);d=(hx,hY-(hY-hy)*(u-z)*2,hx+(hX-hx)*.56,hY);box('shell',(a,F-T-.03,z),(b,F+.10,u),{'-y':c,'+y':c,'*':d},hard=False,skip='-z +z');z=u
# door frames, the boxes the curtains roll into, bollards, numbers
for d,n,c in((IN,'sign_1','INBOUND'),(OUT,'sign_2','OUTBOUND')):
    for s in(-1,1):
        x=d+s*WIDE/2;stripes(min(x,x+s*.1),max(x,x+s*.1));X=M((d+s*(WIDE/2+.32),F-.75,0));lathe('front',X,((.085,0),(.085,.85),(.06,.90)),'yellow',10,'yellow');block((X.translation.x-.09,F-.84,0),(X.translation.x+.09,F-.66,.9))
        quad('shell','props',[(x,F-T,0),(x,F,0),(x,F,DOOR),(x,F-T,DOOR)] if s<0 else [(x,F,0),(x,F-T,0),(x,F-T,DOOR),(x,F,DOOR)],rect('steel'))
    box('shell',(d-WIDE/2-.1,F-T-.03,DOOR),(d+WIDE/2+.1,F+.02,DOOR+.1),'yellow',skip='',hard=False);box('shell',(d-WIDE/2-.12,F+.02,DOOR+.02),(d+WIDE/2+.12,F+.44,DOOR+.46),'steel',skip='');sign('shell',n,(d,F-T,DOOR+.28),1.0,'-y','props',.02);h=sign('hung','sign_'+c,(d,F+.44,DOOR+.24),1.5,'+y','props',.012)
    box('front',(d-.35,F-T-.22,DOOR+.52),(d+.35,F-T,DOOR+.60),'dark',skip='',hard=False)
sign('shell','wordw',(0,F-T,4.05),3.5,'-y',off=.02)
for s in(-1,1): box('shell',(s*(W+T)-.05,F-T-.02,-.05),(s*(W+T)+.05,F-T+.10,EAVE),'blue',hard=False)
# steel frames, the duct, the lamps
for y in(-4.5,-1.5,1.5,4.5,7.5):
    for s in(-1,1):
        box('roof',(min(s*W,s*(W-.16)),y-.09,0),(max(s*W,s*(W-.16)),y+.09,EAVE),'light',step=.6);X=M((0,y,TOP-.13))@Matrix.Rotation(s*math.atan(S),4,'Y');box('roof',(0 if s>0 else -W*1.012,-.07,-.13),(W*1.012 if s>0 else 0,.07,.12),'light',X,skip='+z',hard=False,step=.7)
n=14
for i in range(n):
    a,b=[2*math.pi*k/n for k in(i,i+1)];P=lambda t,y:(.65+.24*math.sin(t),y,4.35+.24*math.cos(t))
    for y in range(9): y0,y1=F+.1+y*1.98,F+.1+(y+1)*1.98;put('roof','props',[P(a,y0),P(b,y0),P(b,y1),P(a,y1)],rect('steel'))
LAMPS=[(x,y,4.12) for x in(-5.1,-1.55,3.4) for y in(-5.6,-2.4,.8,4.0)]+[(-5.1,7.4,4.12),(-1.55,8.6,4.12)]
for x,y,z in LAMPS:
    box('roof',(x-.09,y-.65,z),(x+.09,y+.65,z+.07),'dark',skip='-z',hard=False);p=[(x-.08,y+.63,z),(x+.08,y+.63,z),(x+.08,y-.63,z),(x-.08,y-.63,z)];put('roof','lamp',p,[(0,0),(1,0),(1,1),(0,1)])
    for e in(-.5,.5): box('roof',(x-.006,y+e-.006,z+.07),(x+.006,y+e+.006,TOP-S*abs(x)),'dark',hard=False,skip='-z +z')
# ---- lines on the floor
def line(x0,y0,x1,y1,c='yellow'): quad('lines','props',[(x0,y0,.006),(x1,y0,.006),(x1,y1,.006),(x0,y1,.006)],rect(c),.4)
def bay(x0,y0,x1,y1,c='yellow',w=.07): line(x0,y0,x1,y0+w,c);line(x0,y1-w,x1,y1,c);line(x0,y0+w,x0+w,y1-w,c);line(x1-w,y0+w,x1,y1-w,c)
bay(-6.92,-7.1,-5.62,-2.3);bay(-2.36,-7.1,-.9,-2.3);bay(.95,-7.1,1.55,-4.5);bay(4.95,-7.1,6.92,-4.3)
for x in(-5.98,-4.28): line(x,-1.9,x+.07,10.1)
for x in(-2.38,-.79): line(x,-1.9,x+.07,7.7)
for k in range(8): line(-3.9+k*.42,-2.25,-3.66+k*.42,-1.98,'white') if k<4 else None
line(3.62,-4.3,3.69,5.0);line(.12,-4.0,.19,5.8);[quad('lines','props',[(d-1.5+k*.3,F+.13,.006),(d-1.2+k*.3,F+.13,.006),(d-1.2+k*.3,F+.43,.006),(d-1.5+k*.3,F+.43,.006)],rect('hazard')) for d in(IN,OUT) for k in range(10)]
# ---- goods
KR=lambda f,top='box_top',side='box_plain':{f:rnd.choice(('box_word','box_word','box_icon')),{'-x':'+x','+x':'-x','-y':'+y','+y':'-y'}[f]:'box_icon','+z':top,'*':side}
def carton(zone,x,y,z,w,d,h,face,a=0,label=False,hard=True):
    X=M((x,y,z))@turn(a);box(zone,(-w/2,-d/2,0),(w/2,d/2,h),KR(face),X,hard=hard)
    if label: q=[X@Vector(p) for p in((-w*.32,-d*.3,h+.002),(w*.12,-d*.3,h+.002),(w*.12,d*.3,h+.002),(-w*.32,d*.3,h+.002))];put(zone,'props',q,rect('label'))
def pallet(zone,x,y,a=0,s=.56):
    X=M((x,y,0))@turn(a);box(zone,(-s,-s,.10),(s,s,.135),'wood',X,skip='',step=.4)
    for k in(-1,0,1): box(zone,(k*(s-.05)-.05,-s,0),(k*(s-.05)+.05,s,.10),'brown',X,skip='-z +z')
    return X
def loaded(zone,x,y,a,high,face,s=.56):
    pallet(zone,x,y,a,s)
    for k in range(high):
        for i in(-1,1):
            for j in(-1,1):
                if k==high-1 and i==1 and j==1 and high>2: continue
                q=turn(a)@Vector((i*.275,j*.275,0));carton(zone,x+q.x,y+q.y,.135+k*.43,.54,.54,.42,face,a+rnd.uniform(-1.5,1.5),k==high-1 and i<0)
    r=s*(abs(math.cos(math.radians(a)))+abs(math.sin(math.radians(a))));block((x-r,y-r,0),(x+r,y+r,.135+high*.43))
def rack(zone,x0,x1,y0,bays,faces,seed):
    global rnd
    rnd=random.Random(seed);H=3.12;L=2.4
    for b in range(bays+1):
        for x in(x0,x1-.07): box(zone,(x,y0+b*L-.035,0),(x+.07,y0+b*L+.035,H),'blue',step=1)
        box(zone,(x0+.07,y0+b*L-.012,.35),(x1-.07,y0+b*L+.012,.40),'blue',skip='',hard=False);box(zone,(x0+.07,y0+b*L-.012,1.5),(x1-.07,y0+b*L+.012,1.55),'blue',skip='',hard=False)
    for b in range(bays):
        a,e=y0+b*L+.035,y0+(b+1)*L-.035
        for l,z in enumerate((.10,1.14,2.18)):
            for x in(x0+.005,x1-.055): box(zone,(x,a,z-.10),(x+.05,e,z),'orange',skip='',step=1.2)
            quad(zone,'props',[(x0+.055,a,z-.004),(x1-.055,a,z-.004),(x1-.055,e,z-.004),(x0+.055,e,z-.004)],rect('wood'),.8);quad(zone,'props',[(x0+.055,e,z-.03),(x1-.055,e,z-.03),(x1-.055,a,z-.03),(x0+.055,a,z-.03)],rect('wood'));solid((x0+.055,a,z-.03),(x1-.055,e,z-.004))
            for f in faces:
                m=(a+e)/2;p=[(m-.13,z-.09),(m+.13,z-.09),(m+.13,z-.012),(m-.13,z-.012)];x=x1-.002 if f=='+x' else x0+.002;p=p if f=='+x' else [p[1],p[0],p[3],p[2]];put(zone,'props',[(x,u,w) for u,w in p],rect('bay'))
            f=faces[0];kind=rnd.random();dep=x1-x0-.10;cx=(x0+x1)/2
            if kind<.2:   # blue plastic crates
                for i in range(3):
                    for k in range(2): c=a+(i+.5)*(e-a)/3;box(zone,(cx-dep/2+.04,c-.35,z+k*.40),(cx+dep/2-.04,c+.35,z+.38+k*.40),{'-x':'crate','+x':'crate','*':'blue'})
            else:
                n=4 if kind<.8 else 3;w=(e-a)/n
                for i in range(n):
                    hi=.42 if n==4 else .56;top=(2 if n==4 else 1) if rnd.random()>.12 else 1
                    if rnd.random()<.05: continue
                    for k in range(top): carton(zone,cx+rnd.uniform(-.012,.012),a+(i+.5)*w,z+k*(hi+.005),dep-.03,w-.035,hi,f,rnd.uniform(-1,1))
    block((x0,y0-.035,0),(x1,y0+bays*L+.035,H))
rack('left',-6.95,-6.05,-1.9,5,('+x',),1);rack('mid',-4.15,-3.32,-1.9,4,('-x',),2);rack('mid',-3.28,-2.45,-1.9,4,('+x',),3)
for x,c in((-5.1,'sign_AISLE1'),(-1.55,'sign_AISLE2')):
    y=-1.98;z=3.55;box('hung',(x-.75,y-.02,z-.19),(x+.75,y+.02,z+.19),{'-y':c,'+y':c,'*':'dark'},skip='');[box('hung',(x+k-.006,y-.006,z+.19),(x+k+.006,y+.006,TOP-S*abs(x+k)),'dark',hard=False,skip='-z +z') for k in(-.6,.6)]
# metal shelves: tubs, bags and the devices with the face
rnd=random.Random(9)
def tub(zone,x,y,z,s=1): lathe(th(zone,'tub') if isinstance(zone,int) else zone,M((x,y,z))@turn(rnd.uniform(0,360))@Matrix.Scale(s,4),((.118,0),(.125,.235),(.133,.238),(.133,.272),(.12,.28)),'tub',12,'tublid',2,not isinstance(zone,int))
for u in range(4):
    y0=-1.9+u*2.4;y1=y0+2.36;x0,x1=-.65,-.05
    for x in(x0,x1-.04):
        for y in(y0,y1-.04): box('mid',(x,y,0),(x+.04,y+.04,2.32),'steel',step=1)
    for l,z in enumerate((.12,.66,1.20,1.74,2.28)):
        box('mid',(x0,y0,z-.035),(x1,y1,z),'light',skip='',step=.6)
        if l==4:
            if u in(0,3): [box('mid',(x0+.03,y0+.1+i*.75,z),(x1-.03,y0+.75+i*.75,z+.30),{'-x':'crate','+x':'crate','*':'blue'}) for i in range(3)]
            continue
        if u in(1,2):
            for i in range(8):
                for s in(-.15,.15): tub(20+u*4+l,(x0+x1)/2+s*.92,y0+.17+i*.288,z,1.0) if rnd.random()>.06 else None
        else:
            for i in range(7):
                for s,f in((-1,'-x'),(1,'+x')):
                    if rnd.random()<.06: continue
                    c=('phonebox' if (l+u)%2 else 'tabletbox');q='white' if c=='phonebox' else 'black';h=.34 if l%2 else .30;cx=(x0+x1)/2+s*.145;cy=y0+.2+i*.325;box(th(20+u*4+l,'pack'),(cx-.125,cy-.14,z),(cx+.125,cy+.14,z+h),{f:c,'+z':c,'*':q},hard=False)
    block((x0,y0,0),(x1,y1,2.32 if u in(1,2) else 2.58))
sign('mid','tech',(-.35,-1.9,2.40),.5,'-y','props',.012);x=-.35
box('hung',(.05,-1.0,2.72),(.09,.6,3.12),{'+x':'sign_DEVICES','-x':'sign_DEVICES','*':'dark'},skip='');[box('hung',(.064,y,3.12),(.076,y+.012,TOP-.05),'dark',hard=False,skip='-z +z') for y in(-.8,.4)]
# ---- goods in
rnd=random.Random(12);loaded('front',-6.25,-6.4,0,3,'+x');loaded('front',-6.25,-5.1,2,2,'+x');loaded('front',-6.25,-3.05,-2,3,'+x');loaded('front',-1.62,-6.35,1,2,'-x');loaded('front',-1.62,-3.1,0,3,'-x');pallet('front',-6.25,-3.95+.0,0,.0) if 0 else None
for k in range(4): X=M((-1.62,-4.7,k*.137));box('front',(-.56,-.56,.10),(.56,.56,.135),'wood',X@turn(rnd.uniform(-3,3)),skip='');[box('front',(j*.5-.05,-.55,0),(j*.5+.05,.55,.10),'brown',X,skip='-z +z') for j in(-1,0,1)]
block((-2.2,-5.28,0),(-1.04,-4.12,.55))
# a pallet truck
X=M((-6.25,-4.05,0));[box('front',(x-.08,-.5,.05),(x+.08,.35,.10),'orange',X,skip='') for x in(-.17,.17)];box('front',(-.27,.35,.05),(.27,.52,.45),'orange',X,skip='');Y=X@M((0,.45,.42))@turn(-14,'X');box('front',(-.025,-.025,0),(.025,.025,.62),'dark',Y,skip='');box('front',(-.17,-.03,.60),(.17,.03,.66),'black',Y,skip='');block((-6.55,-4.55,0),(-5.95,-3.5,.5))
# ---- the packing tables, the belt between them and the door
TABLE=[(-1.6,.5),(1.1,3.2),(3.8,5.9)];X0,X1=1.35,2.2
for k,(y0,y1) in enumerate(TABLE):
    box('pack',(X0,y0,.72),(X1,y1,.77),{'+z':'desk','*':'blue'},skip='',step=.3)
    for x in(X0+.03,X1-.09):
        for y in(y0+.03,y1-.09): box('pack',(x,y,0),(x+.06,y+.06,.72),'steel')
    box('pack',(X0+.05,y0+.05,.16),(X1-.05,y1-.05,.19),'light',skip='')
    for i in range(4): carton('pack',(X0+X1)/2,y0+.32+i*.48,.19,.62,.42,.34,'-x',rnd.uniform(-2,2))
    # a rail with tools over it, a printer with the face, its labels, tape, scales, bags, an open box
    for y in(y0+.05,y1-.09): box('pack',(X1-.06,y,.77),(X1-.02,y+.04,1.62),'steel')
    box('pack',(X1-.26,y0+.05,1.32),(X1-.02,y1-.05,1.35),'light',skip='');box('pack',(X1-.05,y0+.05,1.52),(X1-.02,y1-.05,1.66),{'-x':'sign_PACKING','+x':'dark','*':'dark'} if 0 else 'blue',skip='')
    for i in range(5): c=rnd.choice(('tub','front','front'));y=y0+.22+i*.30;(tub(k*2+1,X1-.14,y,1.35,.72) if c=='tub' else box(th(k*2+1,'pack'),(X1-.20,y-.10,1.35),(X1-.10,y+.10,1.55),{'-x':'front','+x':'front','*':'blue'},hard=False))
    a=th(k*2,'tech');box(a,(X1-.34,y0+.10,.77),(X1-.08,y0+.36,.97),{'-x':'lid','+z':'lid','*':'dark'},hard=False);put(a,'props',[(X1-.50,y0+.32,.774),(X1-.50,y0+.15,.774),(X1-.34,y0+.15,.80),(X1-.34,y0+.32,.80)],rect('label'))
    lathe(th(k*2,'roll'),M((X1-.18,y0+.52,.77)),((.055,0),(.055,.05)),'brown',12,'cream',hard=False);X=M((X0+.25,y0+.33,.771))@turn(-78);box(th(k*2,'phone'),(-.038,-.078,0),(.038,.078,.010),{'+z':'phone','*':'black'},X,hard=False)
    cy=y1-.36;w=.36;z=.77;X=M((X1-.50,cy,z))@turn((-4,5,2)[k]);t=.006;a=th(k*2,'open')
    for lo,hi,f in(((-w/2,-w/2,0),(w/2,-w/2+t,.26),'-y'),((-w/2,w/2-t,0),(w/2,w/2,.26),'+y'),((-w/2,-w/2,0),(-w/2+t,w/2,.26),'-x'),((w/2-t,-w/2,0),(w/2,w/2,.26),'+x')): box(a,lo,hi,KR(f),X,hard=False)
    box(a,(-w/2,-w/2,0),(w/2,w/2,.10),{'+z':'crate','*':'box_plain'},X,skip='-z -x +x -y +y',hard=False)
    for s,f in((-1,0),(1,180)): Y=X@turn(f)@M((0,-w/2,.26))@turn(-38,'X');quad(a,'props',[Y@Vector(p) for p in((-w/2,-.17,0),(w/2,-.17,0),(w/2,0,0),(-w/2,0,0))],rect('box_plain'));quad(a,'props',[Y@Vector(p) for p in((w/2,-.17,0),(-w/2,-.17,0),(-w/2,0,0),(w/2,0,0))],rect('box_plain'))
    block((X0,y0,0),(X1,y1,.77));block((X1-.35,y0,.77),(X1,y1,1.66))
z=3.3;box('hung',(1.75,1.35,z-.2),(1.79,2.95,z+.2),{'+x':'sign_PACKING','-x':'sign_PACKING','*':'dark'},skip='');[box('hung',(1.764,y,z+.2),(1.776,y+.012,TOP-S*1.77),'dark',hard=False,skip='-z +z') for y in(1.55,2.75)]
bx0,bx1,by0,by1=2.62,3.40,-4.1,5.0
for x in(bx0,bx1-.05): box('pack',(x,by0,.50),(x+.05,by1,.68),'blue',skip='',step=1)
for k in range(10):
    y=by0+k*(by1-by0)/10;quad('pack','props',[(bx0+.05,y,.64),(bx1-.05,y,.64),(bx1-.05,y+(by1-by0)/10,.64),(bx0+.05,y+(by1-by0)/10,.64)],[rect('belt')[i] for i in(1,2,3,0)],.4)
    if k%3==0: [box('pack',(x,y+.05,0),(x+.05,y+.12,.5),'steel') for x in(bx0,bx1-.05)];box('pack',(bx0+.05,y+.07,.2),(bx1-.05,y+.10,.24),'steel',skip='',hard=False)
for y in(by0,by1): lathe('pack',M(((bx0+.05),y,.585))@turn(90,'Y'),((.055,0),(.055,bx1-bx0-.10)),'belt',12,hard=False)
solid((bx0,by0-.05,.50),(bx1,by1+.05,.64));block((bx0,by0-.05,0),(bx1,by1+.05,.68))
for y,s in((-3.4,.44),(-2.2,.50),(-.7,.40),(.6,.46),(2.1,.50),(3.4,.42)): carton(th(6+int(y*10)%7,'parcel') if 0 else th({-3.4:6,-2.2:7,-.7:8,.6:9,2.1:10,3.4:11}[y],'parcel'),(bx0+bx1)/2+rnd.uniform(-.05,.05),y,.641,s,s,s*.72,rnd.choice(('-x','+x')),rnd.uniform(-9,9),True,False)
box('pack',(bx1+.02,by0+.4,.50),(bx1+.12,by0+.62,.80),{'+x':'red','*':'yellow'},hard=False)
# goods out: parcels with their labels
loaded('pack',5.62,-6.35,0,3,'-x');loaded('pack',5.62,-5.05,1,2,'-x');sign('front','poster4',(6.99,-3.1,1.65),.62,'-x','props')
# ---- the machines along the right wall
x1=6.84
box('pack',(5.95,-.2,0),(x1,1.0,.92),'light',step=.45);sign('pack','plate',(6.40,-.2,.56),.76,'-y','props',.008);box('pack',(6.10,-.05,.92),(x1-.08,.70,1.25),'steel',skip='')
X=M((6.44,.32,1.25))
for a,b in(((.12,0),(.33,.42)),): lathe('pack',X,(a,(.33,.42),(.34,.46)),'steel',16)
box('pack',(6.30,.72,.92),(6.36,.78,1.42),'dark');Y=M((6.25,.75,1.55))@turn(-90)@turn(-12,'X');box('pack',(-.17,-.012,-.11),(.17,.012,.11),{'-y':'board','*':'black'},Y,skip='');box('pack',(5.72,.18,.62),(5.95,.50,.66),'steel',skip='');box('pack',(5.60,.14,0),(5.90,.54,.44),{'-x':'crate','+x':'crate','*':'blue'});block((5.60,-.2,0),(x1,1.0,1.7))
for i in range(4): box('pack',(5.70,.19+i*.08,.44),(5.80,.25+i*.08,.56),{'-x':'front','*':'blue'},hard=False)
box('pack',(6.05,1.6,0),(x1,2.75,.86),{'-x':'white','*':'white'},step=.45);sign('pack','plate',(6.05,2.18,.46),.7,'-x','props',.008);box('pack',(6.12,1.68,.86),(x1-.08,2.67,.92),'steel',skip='')
for i in range(5):
    for j in range(9): lathe('pack',M((6.22+i*.10,1.78+j*.10,.92)),((.012,0),(.022,.09)),'cream',6,'leaf2',hard=False)
box('pack',(x1-.09,1.68,.92),(x1-.05,2.67,1.45),{'-x':'black','*':'steel'},skip='');sign('pack','melt_sign',(x1-.09,2.18,1.20),.60,'-x','props',.004);block((6.05,1.6,0),(x1,2.75,1.45))
# the weighing table
box('pack',(6.0,-3.0+.6,.74),(x1,-.65,.79),{'+z':'desk','*':'blue'},skip='',step=.35);[box('pack',(x,y,0),(x+.06,y+.06,.74),'steel') for x in(6.03,x1-.09) for y in(-2.37,-.74)];box('pack',(6.05,-2.35,.2),(x1-.05,-.70,.23),'light',skip='')
[tub(13,6.25+i%2*.3,-2.15+i//2*.32,.23) for i in range(10)];lathe(th(12,'tub'),M((6.4,-2.05,.79)),((.18,0),(.19,.25),(.17,.25),(.165,.17)),'tub',16,'leaf2',2,False);tub(12,6.62,-1.62,.79,.8)
for k,(x,y) in enumerate(((6.35,-1.22),)): a=th(12,'tech');box(a,(x-.13,y-.15,.79),(x+.13,y+.15,.84),{'-x':'black','*':'light'},hard=False);box(a,(x-.10,y-.11,.84),(x+.10,y+.11,.85),'steel',hard=False);[lathe(th(12,'weed'),M((x+rnd.uniform(-.06,.06),y+rnd.uniform(-.07,.07),.85)),((.026,0),(.036,.02),(.02,.045)),rnd.choice(('leaf','leaf2')),7,'leaf2',hard=False) for _ in range(6)]
for i in range(5): box(th(12,'pack'),(6.62,-1.36+i*.11,.79),(6.72,-1.29+i*.11,.95),{'-x':'front','*':'blue'},hard=False)
block((6.0,-2.4,0),(x1,-.65,.79))
sign('hung','melt_sign',(W,.9,2.62),2.0,'-x','props',.03);sign('front','poster2',(6.99,-3.85,1.65),.62,'-x','props')
# the wall screen by the tables, posters, fire bottle, big names
sign('hung','poster1',(-W,-4.4,2.35),.7,'+x','props');sign('hung','poster2',(-W,-3.55,2.35),.7,'+x','props');sign('shell','word',(-4.6,B,3.95),3.6,'-y');sign('shell','icon',(-1.55,B,2.2),1.5,'-y')
for x,y,f in((-.35,F+.02,'+y'),): X=M((x,F+.13,.45));lathe('front',X,((.075,0),(.08,.03),(.08,.42),(.03,.50),(.03,.55)),'red',12,'black');sign('front','fire',(x,F,1.45),.36,'+y','props',.012)
# ---- the office
ox,oy,oh=2.4,6.4,2.55;t=.1;DO=(4.35,5.25,0,2.08);GW=[(5.55,6.75,.95,2.0),(2.65,4.0,.95,2.0)];GL=[(7.2,9.6,.95,2.0)]
wall('-y',oy,ox,W,0,oh,[DO]+GW,'wall',.4,2,'office');wall('+y',oy+t,ox+t,W,0,oh,[DO]+GW,'wall',.4,2,'office');wall('-x',ox,oy,B,0,oh,GL,'wall',.4,2,'office');wall('+x',ox+t,oy+t,B,0,oh,GL,'wall',.4,2,'office')
flat('office','wall',ox+t,W,oy+t,B,oh-.1,2,.4,False);flat('office','wall',ox,W,oy,B,oh,2,.6);both((ox,oy,oh-.1),(W,B,oh))
for lo,hi in(((ox,oy,0),(DO[0],oy+t,oh)),((DO[1],oy,0),(W,oy+t,oh)),((DO[0],oy,DO[3]),(DO[1],oy+t,oh)),((ox,oy,0),(ox+t,B,oh))): both(lo,hi)
def frame(ax,a0,a1,z0,z1,at,c='blue',e=.05,glass=True):
    for lo,hi in(((a0,z0),(a1,z0+e)),((a0,z1-e),(a1,z1)),((a0,z0),(a0+e,z1)),((a1-e,z0),(a1,z1))):
        l,h=((lo[0],at-.015,lo[1]),(hi[0],at+t+.015,hi[1])) if ax==0 else ((at-.015,lo[0],lo[1]),(at+t+.015,hi[0],hi[1]));box('office',l,h,c,skip='',hard=False)
    if glass: P=lambda a,z:(a,at+t/2,z) if ax==0 else (at+t/2,a,z);p=[P(a0,z0),P(a1,z0),P(a1,z1),P(a0,z1)];put('office','glass',p,[(0,0),(1,0),(1,1),(0,1)])
for a0,a1,z0,z1 in GW: frame(0,a0,a1,z0,z1,oy)
for a0,a1,z0,z1 in GL: frame(1,a0,a1,z0,z1,ox)
frame(0,DO[0]-.05,DO[1]+.05,0,DO[3]+.05,oy,glass=False) if 0 else [box('office',(x,oy-.015,0),(x+.05,oy+t+.015,DO[3]),'blue',hard=False) for x in(DO[0]-.0,DO[1]-.05)]
box('office',(DO[0],oy-.015,DO[3]-.05),(DO[1],oy+t+.015,DO[3]),'blue',skip='',hard=False);sign('office','sign_OFFICE',(4.8,oy,2.31),1.3,'-y','props',.012)
for i in range(5): carton('office',2.95+i*.62,9.9-(i%2)*.12,oh,.52,.52,.42,'-y',rnd.uniform(-6,6));block((2.68+i*.62,9.5,oh),(3.23+i*.62,10.2,oh+.42))
# desk with drawers, the things on it; the shelf of folders, the safe, screens, plant, lamp, posters
dy0,dy1,dx0,dx1=8.55,9.25,4.35,6.05
box('office',(dx0,dy0,.70),(dx1,dy1,.75),{'+z':'white','*':'turq'},skip='',step=.25);[box('office',(x,dy0+.04,0),(x+.42,dy1-.04,.70),{'*':'white'}) for x in(dx0+.03,dx1-.45)];box('office',(dx0+.45,dy0+.03,.15),(dx1-.45,dy0+.06,.70),{'-y':'front','*':'white'},skip='',hard=False);solid((dx0+.45,dy0+.03,.15),(dx1-.45,dy0+.06,.70));block((dx0,dy0,0),(dx1,dy1,.75))
for k in range(3): [box('office',(x+.02,dy1-.045,.06+k*.21),(x+.40,dy1-.02,.24+k*.21),'light',skip='-z +y' if 0 else '-z',hard=False) for x in(dx0+.03,dx1-.45)]
Y=M((5.70,dy0+.25,.75))@turn(196);a=th(14,'tech');box(a,(-.09,-.06,0),(.09,.06,.012),'dark',Y,hard=False);box(a,(-.015,-.012,.01),(.015,.012,.16),'dark',Y,hard=False);box(a,(-.27,-.012,.12),(.27,.012,.44),{'-y':'board','+y':'lid','*':'black'},Y,skip='',hard=False)
box(th(14,'tech'),(4.46,dy0+.10,.75),(4.70,dy0+.30,.81),'dark',hard=False);X=M((4.62,dy1-.18,.751))@turn(172);box(th(14,'phone'),(-.036,-.074,0),(.036,.074,.009),{'+z':'phone','*':'black'},X,hard=False);X=M((4.90,dy0+.13,.751))@turn(20);box(th(14,'phone'),(-.036,-.074,0),(.036,.074,.009),{'+z':'phoneback','*':'black'},X,hard=False)
box('office',(6.45,oy+.35,0),(W-.02,8.0,1.95),{'*':'white'},skip='-z -x',step=.6)
for k in range(4):
    z=.08+k*.48;box('office',(6.47,oy+.37,z-.02),(W-.04,7.98,z),'light',skip='',hard=False)
    for i in range(3): y=oy+.40+i*.52;c='folders' if (i+k)%4 else 'crate';box('office',(6.52,y,z),(W-.05,y+.49,z+.30),{'-x':c,'*':'light' if c=='folders' else 'blue'},hard=False)
block((6.45,oy+.35,0),(W,8.0,1.95));quad('office','props',[(6.88,8.0,.02),(6.88,oy+.35,.02),(6.88,oy+.35,1.95),(6.88,8.0,1.95)],rect('light'))
sign('office','cams',(4.0,B,1.72),1.25,'-y','props',.05);sign('office','poster3',(5.6,B,1.65),.55,'-y','props');sign('office','poster1',(6.4,B,1.65),.55,'-y','props');box('flat',(3.35,B-.045,1.38),(4.65,B,2.06),'black',skip='',hard=False)
box('office',(3.3,B-.42,0),(4.7,B-.02,.55),{'-y':'white','*':'white'});box(th(15,'tech'),(3.45,B-.36,.55),(3.8,B-.10,.63),'dark',hard=False);box(th(15,'tech'),(4.0,B-.38,.55),(4.45,B-.08,.80),{'-y':'lid','+z':'lid','*':'dark'},hard=False);block((3.3,B-.42,0),(4.7,B,.55))
lathe('office',M((6.62,10.08,0)),((.15,0),(.20,.34),(.18,.34),(.17,.30)),'turq',14,'soil');block((6.42,9.88,0),(6.82,B,.9));lathe('office',M((6.62,10.08,.3)),((.02,0),(.014,.5)),'brown',6,hard=False)
for k in range(17):   # broad leaves on bent stalks
    a=k*137.5;h=.55+.045*k;r=.36-.010*k;X=M((6.62,10.08,h))@turn(a);w=.10;pts=[(0,0,-.12),(r*.45,0,.05),(r*.8,0,.06),(r*1.15,0,-.02),(r*1.35,0,-.13)];ws=[.004,.05,w,w*.8,.008]
    for i in range(4):
        q=[Vector((pts[i][0],-ws[i],pts[i][2])),Vector((pts[i+1][0],-ws[i+1],pts[i+1][2])),Vector((pts[i+1][0],ws[i+1],pts[i+1][2])),Vector((pts[i][0],ws[i],pts[i][2]))];q=[X@p for p in q]
        for p in q: p.x=min(p.x,6.95);p.y=min(p.y,10.46)
        quad('office','props',q,rect('leaf' if k%3 else 'leaf2'));quad('office','props',[p+Vector((0,0,-.002)) for p in q[::-1]],rect('leaf'))
X=M((2.85,10.15,0));lathe('office',X,((.14,0),(.14,.02)),'dark',14,'dark');lathe('office',X@M((0,0,.02)),((.012,0),(.012,1.45)),'dark',6,hard=False);lathe('office',X@M((0,0,1.42)),((.17,0),(.11,.24)),'cream',16,'cream',hard=False);block((2.70,10.0,0),(3.0,10.3,1.66))
p=[(4.2,7.6,oh-.106),(5.6,7.6,oh-.106),(5.6,7.35,oh-.106),(4.2,7.35,oh-.106)];put('office','lamp',p,[(0,0),(1,0),(1,1),(0,1)])
# ---- the two curtains, a slat a row; rolled up by Roller.cs
x0,y0,x1,y1=CELL['door']
for n,d in(('curtain_in',IN),('curtain_out',OUT)):
    for k in range(30):
        z=k*.1;i=k-13;h=(y1-y0)/16;a=y1-i*h if 0<=i<16 else y0+h;v,v2=1-a,1-(a-h)
        for s,y in((1,F-.085),(-1,F-.075)):
            p=[(d-WIDE/2,y,z),(d+WIDE/2,y,z),(d+WIDE/2,y,z+.1),(d-WIDE/2,y,z+.1)];t=[(x0,v),(x1,v),(x1,v2),(x0,v2)]
            if s<0: p=[p[1],p[0],p[3],p[2]]
            put(n,'props',p,t)
exec(open(R+'blender/ware_bake.py').read())
