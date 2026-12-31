# The Schizodio store across the road from the dispensary, after the big trainer shops: a wide black front with a glowing band about it and its lit
# name above, open in the middle; inside dark walls, long lines of light under an open black ceiling, trainers on lit shelves to the left, clothes on
# rails to the right, dressed figures on a stage and in the windows, caps, the till under a wide screen, and the fitting room with its mirror.
#   python3 -I drip_art.py; blender.sh -b --python drip_goods.py; blender.sh -b --python drip.py -- samples [picture x y z tx ty tz]...
# -> Models/drip.fbx, Models/drip_solid.fbx. x to the right as one walks in, y inwards, z up; the middle of the plot is the origin (see ware.py).
import bpy,math,json,sys,random,time
import numpy as np
from mathutils import Matrix,Vector
R='/root/projects/axe-native/';G=R+'unity/Assets/Game/';J=json.load(open(R+'source/drip/cells.json'));CELL=J['cells'];SIGN=J['sign'];A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);rnd=random.Random(9)
NAME='drip';FILE=dict(floor='ware_floor.jpg',slab='pave_diff.jpg',wear='wear_sheet.png',own='body.png',lamp='ware_lamp.png',glass='ware_glass.png')
W,F,B,HIGH,CEIL,T=7.5,-6.0,6.0,5.6,4.5,.16;OPEN,HEAD=1.9,3.5;PANE=(2.45,6.55)
exec(open(R+'blender/kit.py').read())
GOODS=dict(np.load(R+'source/drip/goods.npz'))
def both(lo,hi): solid(lo,hi);block(lo,hi)
def flat(zone,mat,x0,x1,y0,y1,z,k,step,up=True): p=[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)];p=p if up else p[::-1];quad(zone,mat,p,tiles(p,(0,0),k,(0,1)),step)
def good(zone,k,X,mat='wear',tile=None,cell=None):
    # a piece of the stock, stood by X
    M4=np.array(X);a=GOODS[k];P=a[:,:,:3]@M4[:3,:3].T+M4[:3,3];uv=a[:,:,3:]
    if tile is not None: uv=(np.clip(uv,.004,.996)+[tile%4,3-tile//4])/4
    if cell: x0,y0,x1,y1=CELL[cell];uv=np.broadcast_to([(x0+x1)/2,1-(y0+y1)/2],uv.shape)
    for t in range(len(a)): put(zone,mat,P[t],[tuple(q) for q in uv[t]])
S=lambda k:Matrix.Scale(k,4)
# ---- the shell
flat('shell','floor',-W,W,F,B,0,4,.3);flat('front','slab',-W-T,W+T,F-1.45,F,0,3.3,.45)
for f,at,a0,a1 in(('-y',F-1.45,-W-T,W+T),('-x',-W-T,F-1.45,F),('+x',W+T,F-1.45,F)): wall(f,at,a0,a1,-.45,0,mat='slab',step=.8,k=3.3,zone='front')
both((-W-T,F-1.45,-.45),(W+T,B+T,0))
holes=[(-OPEN,OPEN,0,HEAD),(-PANE[1],-PANE[0],.12,HEAD),(PANE[0],PANE[1],.12,HEAD)]
wall('-y',F-T,-W-T,W+T,-.05,HIGH,holes,'clad',.6,2.8,'front');wall('+y',B+T,-W-T,W+T,-.45,HIGH,(),'clad',1.1,2.8,'front');wall('-x',-W-T,F-T,B+T,-.45,HIGH,(),'clad',1.1,2.8,'front');wall('+x',W+T,F-T,B+T,-.45,HIGH,(),'clad',1.1,2.8,'front')
wall('+y',F,-W,W,0,CEIL,holes,step=.45);wall('-y',B,-W,W,0,CEIL,step=.45);wall('+x',-W,F,B,0,CEIL,step=.45);wall('-x',W,F,B,0,CEIL,step=.45)
flat('roof','clad',-W-T,W+T,F-T,B+T,HIGH-.25,2.8,1.4);p=[(-W,F,CEIL),(W,F,CEIL),(W,B,CEIL),(-W,B,CEIL)];quad('roof','props',p[::-1],rect('black'),.9)
for f,at,a0,a1 in(('+y',F,-W,W),('-y',B,-W,W),('+x',-W,F,B),('-x',W,F,B)): wall(f,at,a0,a1,HIGH-.25,HIGH,mat='clad',step=1.2,k=2.8,zone='roof')
for lo,hi in(((-W-T,F-T,HIGH),(W+T,F+.02,HIGH+.05)),((-W-T,B-.02,HIGH),(W+T,B+T,HIGH+.05)),((-W-T,F,HIGH),(-W+.02,B,HIGH+.05)),((W-.02,F,HIGH),(W+T,B,HIGH+.05))): box('roof',lo,hi,'ink',skip='',hard=False)
both((-W-T,F-T,CEIL),(W+T,B+T,HIGH-.25))
for x0,x1 in((-W-T,-PANE[1]),(-PANE[0],-OPEN),(OPEN,PANE[0]),(PANE[1],W+T)): both((x0,F-T,-.1),(x1,F,CEIL))
for s in(-1,1): a,b=sorted((s*PANE[0],s*PANE[1]));both((a,F-T,-.1),(b,F,.12))
both((-PANE[1],F-T,HEAD),(PANE[1],F,CEIL));both((-W-T,B,-.1),(W+T,B+T,CEIL));both((-W-T,F-T,-.1),(-W,B+T,CEIL));both((W,F-T,-.1),(W+T,B+T,CEIL))
# the ways through the front: their sides, the panes in thin frames
for x in(-PANE[1],-PANE[0],-OPEN,OPEN,PANE[0],PANE[1]):
    into=x in(-PANE[1],-OPEN,PANE[0]);p=[(x,F,0),(x,F-T,0),(x,F-T,HEAD),(x,F,HEAD)] if not into else [(x,F-T,0),(x,F,0),(x,F,HEAD),(x,F-T,HEAD)];quad('front','props',p if not into else p,rect('ink'))
for a,b in((-PANE[1],-PANE[0]),(-OPEN,OPEN),(PANE[0],PANE[1])): quad('front','props',[(a,F,HEAD),(b,F,HEAD),(b,F-T,HEAD),(a,F-T,HEAD)],rect('ink'))
for s in(-1,1):
    a,b=sorted((s*PANE[0],s*PANE[1]));m=(a+b)/2;quad('front','props',[(a,F-T,.12),(b,F-T,.12),(b,F,.12),(a,F,.12)],rect('ink'))
    for x0,x1 in((a,m),(m,b)):
        for z0,z1 in((.15,2.20),(2.26,HEAD-.03)): put('panes','glass',[(x0+.03,F-T/2,z0),(x1-.03,F-T/2,z0),(x1-.03,F-T/2,z1),(x0+.03,F-T/2,z1)],[(0,0),(1,0),(1,1),(0,1)])
    for lo,hi in(((a,F-T/2-.03,.12),(b,F-T/2+.03,.15)),((a,F-T/2-.03,HEAD-.03),(b,F-T/2+.03,HEAD)),((a,F-T/2-.03,.12),(a+.03,F-T/2+.03,HEAD)),((b-.03,F-T/2-.03,.12),(b,F-T/2+.03,HEAD)),((m-.03,F-T/2-.03,.12),(m+.03,F-T/2+.03,HEAD)),((a,F-T/2-.03,2.20),(b,F-T/2+.03,2.26))): box('front',lo,hi,'dark',skip='',hard=False)
# the band of light about the front, the screens on its pillars, the name
E_=PANE[1]+.12;y0,y1=F-T-.09,F-T+.01
for lo,hi in(((-E_-.2,y0,0),(-E_,y1,HEAD+.36)),((E_,y0,0),(E_+.2,y1,HEAD+.36)),((-E_,y0,HEAD+.16),(E_,y1,HEAD+.36))): box('front',lo,hi,'glow',skip='+y',hard=False,step=.6)
for s in(-1,1):
    m=s*(OPEN+PANE[0])/2;box('front',(m-.235,F-T-.07,.32),(m+.235,F-T,HEAD-.16),'ink',skip='+y',hard=False);sign('front','pillar',(m,F-T-.07,1.83),.42,'-y','props',.006)
name=6.1;sign('front','name',(.62,F-T,4.88),name,'-y',off=.05);sign('front','melt',(.62-name/2-.62,F-T,4.80),.92,'-y',off=.05);sign('front','company',(.62,F-T,4.27),1.75,'-y',off=.05)
# ---- the ceiling: ducts, trays, long lines of light
n=12
for x in(-3.1,3.3):
    for i in range(n):
        a,b=[2*math.pi*k/n for k in(i,i+1)];P=lambda t,y:(x+.21*math.sin(t),y,4.2+.21*math.cos(t))
        for y in range(6): y0,y1=F+.05+y*1.98,F+.05+(y+1)*1.98;put('roof','props',[P(a,y0),P(b,y0),P(b,y1),P(a,y1)],rect('dark'))
for x in(-6.1,0,6.0): box('roof',(x-.14,F+.02,4.22),(x+.14,B-.02,4.27),'dark',skip='',hard=False)
LAMPS=[]
def tube(x0,y0,x1,y1,z=3.72,power=1):
    lx,ly=abs(x1-x0)/2,abs(y1-y0)/2;mx,my=(x0+x1)/2,(y0+y1)/2;hx,hy=(lx,.03) if lx>ly else (.03,ly)
    box('roof',(mx-hx-.012,my-hy-.012,z),(mx+hx+.012,my+hy+.012,z+.06),'ink',skip='-z',hard=False);put('roof','lamp',[(mx-hx,my+hy,z),(mx+hx,my+hy,z),(mx+hx,my-hy,z),(mx-hx,my-hy,z)],[(0,0),(1,0),(1,1),(0,1)])
    for e in(-.8,.8): c=(mx+(e*lx if lx>ly else 0),my+(e*ly if ly>=lx else 0));box('roof',(c[0]-.005,c[1]-.005,z+.06),(c[0]+.005,c[1]+.005,CEIL),'dark',hard=False,skip='-z +z')
    LAMPS.append((mx,my,z,lx*2 if lx>ly else .06,.06 if lx>ly else ly*2,power))
for x in(-6.0,-2.1,2.1,6.0): tube(x,-5.4,x,-.4);tube(x,.3,x,3.3)
tube(-5.6,4.4,-1.9,4.4);tube(1.6,4.1,3.0,4.1);tube(-1.7,-4.9,1.7,-4.9)
# ---- trainers, on lit shelves along the left wall
y0,y1=-5.3,2.5;box('left',(-W,y0,0),(-W+.10,y1,2.86),'coal',step=.5);box('left',(-W,y0,0),(-W+.36,y1,.30),'ink',step=.6);LIT=[]
for j in range(6):
    z=.62+j*.40;box('left',(-W+.10,y0+.03,z-.03),(-W+.38,y1-.03,z),'dark',skip='-x',hard=False,step=.5);q=[(-W+.376,y1-.05,z-.031),(-W+.376,y0+.05,z-.031),(-W+.33,y0+.05,z-.031),(-W+.33,y1-.05,z-.031)];put('left','lamp',q[::-1],[(0,0),(1,0),(1,1),(0,1)]);LIT.append((-W+.30,(y0+y1)/2,z-.045,y1-y0-.2))
    for i in range(24):
        y=y0+.20+i*.322
        if j==2 and i%8==3 or j==4 and i%9==6: box('left',(-W+.12,y-.13,z),(-W+.33,y+.13,z+.12),{'+x':rnd.choice(('box_white','box_cyan','box_black')),'*':'white'},hard=False);good('left','shoe',M((-W+.235,y,z+.12))@turn(rnd.choice((96,84)))@S(1.18)@M((-.083,0,0)),'own');continue
        good('left','shoe',M((-W+.24,y,z))@turn(90+rnd.uniform(-5,5)+(180 if (i+j)%7==0 else 0))@S(1.18)@M((-.083,0,0)),'own')
both((-W,y0,0),(-W+.38,y1,2.9))
sign('left','sign_TRAINERS',(-W,(y0+y1)/2,3.28),2.5,'+x','props')
for x,y in((-4.35,-2.9),(-4.35,.2)):
    box('mid',(x-.24,y-.85,.36),(x+.24,y+.85,.46),'cloth',skip='',step=.4)
    for e in(-.7,.7): box('mid',(x-.20,y+e-.03,0),(x+.20,y+e+.03,.36),'steel',skip='-z +z')
    block((x-.24,y-.85,0),(x+.24,y+.85,.46))
# ---- clothes: shown face on above, hanging close together below
y0,y1=-5.3,1.9;box('right',(W-.06,y0,0),(W,y1,2.86),'coal',step=.5);both((W-.06,y0,0),(W,y1,2.9))
def rail(x,ya,yb,z): box('right',(x-.014,ya,z-.014),(x+.014,yb,z+.014),'steel',skip='',hard=False)
def hanger(X,wide=.13): 
    for s in(-1,1): p=[(0,-.006,.90),(s*wide,-.006,.845),(s*wide,.006,.845),(0,.006,.90)];p=[X@Vector(q) for q in p];put('right','props',p,rect('steel'));put('right','props',p[::-1],rect('steel'))
    p=[X@Vector(q) for q in((-.004,0,.89),(.004,0,.89),(.004,0,.955),(-.004,0,.955))];put('right','props',p,rect('steel'));put('right','props',p[::-1],rect('steel'))
TOPS=[('top_long',t) for t in range(16)]+[('top_short',t) for t in(0,1,2,3,8,10,11,12)]
for k,(ya,yb) in enumerate(((-5.2,-2.95),(-2.75,-.5),(-.3,1.8))):
    # two brackets and the rail; two dozen on each, by kinds
    x=W-.34;z=1.32;rail(x,ya,yb,z)
    for y in(ya+.05,yb-.05): box('right',(x,y-.012,z-.012),(W-.06,y+.012,z+.012),'steel',skip='',hard=False)
    n=int((yb-ya-.2)/.115);kind=[]
    while len(kind)<n: kind+=[('puffer',0)]*4+[('track',0)]*4 if len(kind)==8 and k!=1 else [rnd.choice(TOPS)]*rnd.choice((3,4))
    for i in range(n):
        g,t=kind[i];X=M((x,ya+.13+i*.115,z-.955))@turn(180+rnd.uniform(-6,6));hanger(X)
        if g in('puffer','track'): good('right','top_'+g,X@Matrix.Diagonal((1,.72,1,1)))
        else: good('right',g,X@Matrix.Diagonal((1,.62,1,1)),'tees',t)
    block((W-.62,ya,0),(W,yb,1.36));solid((W-.55,ya,.35),(W-.1,yb,1.36))
    # above them three face on
    for i in range(3):
        y=ya+(yb-ya)*(i+.5)/3;X=M((W-.17,y,1.55-.955+.55+.06))@turn(90);g=[('puffer',0),('long',0),('track',0),('long',1),('short',2),('long',4),('long',5),('long',14),('long',7)][k*3+i];hanger(X)
        good('right','top_'+g[0],X,*(('wear',None) if g[0] in('puffer','track') else ('tees',g[1])))
        box('right',(W-.17,y-.01,2.09),(W-.06,y+.01,2.11),'steel',skip='',hard=False)
sign('right','sign_CLOTHING',(W,(y0+y1)/2,3.28),2.5,'-x','props')
# ---- dressed figures: on the stage behind the way in, and in the windows
SOFT=lambda z,k:k in('wear','own','tees') or z=='dolls'
def figure(zone,x,y,z,a,top,legs,hat=None,tile=None,eyes=False,shoes=True):
    X=M((x,y,z))@turn(180+a)@S(1.12);good('dolls','body',X,'props',cell='light');good(zone,legs,X);good(zone,top,X,*(('tees',tile) if tile is not None else ('wear',None)))
    if hat: good(zone,hat,X)
    if eyes: good(zone,'eyes_scanner',X)
    if shoes:
        good(zone,'shoe',X,'own');a_=GOODS['shoe'];q=a_.copy();q[:,:,0]*=-1;GOODS['shoe2']=q[:,::-1];good(zone,'shoe2',X,'own')
    lathe(zone,M((x,y,z)),((.24,0),(.24,.012)),'steel',16,'steel',hard=False);solid((x-.2,y-.16,z),(x+.2,y+.16,z+1.65));block((x-.24,y-.2,0),(x+.24,y+.2,z+1.7))
box('mid',(-1.25,-2.75,0),(1.25,-1.25,.24),{'+z':'ink','*':'glow'},step=.4);block((-1.25,-2.75,0),(1.25,-1.25,.24));box('mid',(-1.21,-2.71,.24),(1.21,-1.29,.27),'ink',step=.4)
figure('mid',-.74,-2.0,.27,14,'top_track','legs_track','hat_stwo');figure('mid',0,-2.15,.27,0,'top_puffer','legs_jeans',eyes=True);figure('mid',.74,-2.0,.27,-14,'top_long','legs_puffer','hat_hodl',0)
for s in(-1,1):
    a,b=sorted((s*2.5,s*6.5));box('win',(a,F+.05,0),(b,F+1.05,.12),'ink',step=.45);block((a,F,0),(b,F+1.05,.12))
figure('win',-5.5,F+.55,.12,8,'top_short','legs_jeans','hat_hodl',2);figure('win',-3.5,F+.55,.12,-8,'top_puffer','legs_puffer');figure('win',3.5,F+.55,.12,8,'top_long','legs_track','hat_stwo',7);figure('win',5.5,F+.55,.12,-8,'top_track','legs_track',eyes=True)
# a table of folded shirts
x,y=3.7,-1.6;box('mid',(x-.55,y-.9,.70),(x+.55,y+.9,.75),'wood',skip='',step=.4)
for a in(-.5,.5):
    for b in(-.85,.85): box('mid',(x+a-.03,y+b-.03,0),(x+a+.03,y+b+.03,.70),'ink',skip='-z +z')
block((x-.55,y-.9,0),(x+.55,y+.9,.76))
for i in range(3):
    for j in range(5):
        for k in range(rnd.choice((3,4,5))): c=('cyan','white','coal','pink','lime','navy','red','cream')[(i*5+j+ (k//3))%8];u=rnd.uniform(-.008,.008);box('mid',(x-.36+i*.36-.13+u,y-.68+j*.34-.12,.75+k*.028),(x-.36+i*.36+.13+u,y-.68+j*.34+.12,.775+k*.028),c,hard=False)
# ---- the back: caps, the till under its screen, the fitting room
box('back',(-7.0,B-.06,.9),(-3.0,B,2.75),'coal',step=.5)
for i in range(5):
    for j in range(3):
        cx,cz=-6.6+i*.80,1.22+j*.56;box('back',(cx-.01,B-.24,cz-.01),(cx+.01,B-.06,cz+.01),'steel',skip='',hard=False);good('back',('hat_hodl','hat_stwo')[(i+j)%2],M((cx,B-.30,cz-.02))@turn(180)@S(.62)@M((0,0,-1.36)))
sign('back','sign_CAPS',(-5.0,B,3.2),1.9,'-y','props');box('back',(-7.0,B-.5,0),(-3.0,B,.55),'ink',step=.5);block((-7.0,B-.62,0),(-3.0,B,2.8))
for i in range(9): c=rnd.choice(('box_white','box_cyan','box_black'));x=-6.75+i*.42;[box('back',(x-.17,B-.42,.55+k*.125),(x+.17,B-.12,.55+k*.125+.12),{'-y':c,'*':'white' if c=='box_white' else 'cyan' if c=='box_cyan' else 'ink'},hard=False) for k in range(rnd.choice((1,2)))] if i%3!=1 else None
sign('back','wide',(0,B,2.55),4.4,'-y','props',.05);box('back',(-2.24,B-.045,1.41),(2.24,B,3.69),'ink',skip='+y',hard=False)
box('back',(-1.7,3.55,0),(1.7,4.15,.98),'ink',step=.4);box('back',(-1.76,3.49,.98),(1.76,4.2,1.02),'white',step=.4);sign('back','counter',(0,3.55,.49),.92,'-y','props',.006);block((-1.76,3.49,0),(1.76,4.2,1.02))
for lo,hi in(((-1.76,3.535,.02),(1.76,3.55,.05)),): box('back',lo,hi,'glow',skip='+y',hard=False)
X=M((-.9,3.84,1.02));box('back',(-.09,-.09,0),(.09,.09,.02),'ink',X,hard=False);box('back',(-.015,-.015,.02),(.015,.015,.16),'ink',X,hard=False);box('back',(-.17,-.015,.14),(.17,.015,.38),{'-y':'till','+y':'till','*':'ink'},X,hard=False)
X=M((-.35,3.72,1.02))@turn(-12);box('back',(-.045,-.08,0),(.045,.08,.035),'coal',X,hard=False)
for i,x in enumerate((.65,1.05)): X=M((x,3.85,1.02))@turn(6-i*14);box('back',(-.15,-.06,0),(.15,.06,.34),{'-y':'bag','+y':'bag','*':'cyan'},X,hard=False)
for a in(-.7,.7): box('back',(a-.006,3.80,3.15),(a+.006,3.812,CEIL),'dark',hard=False,skip='-z +z')
box('back',(-.95,3.79,2.75),(.95,3.83,3.19),'ink',skip='',hard=False);sign('back','sign_PAYHERE',(0,3.79,2.97),1.76,'-y','props',.004)
# the fitting room: a dark block in the corner, a tall mirror in a frame of light, a curtain to each side of it
x0,x1,y=3.1,W,3.2;box('fit',(x0,y,0),(x1,B,2.9),{'*':'coal','+z':'ink'},step=.45);both((x0,y,0),(x1,B,2.92))
m=(x0+x1)/2;box('fit',(m-.62,y-.05,.10),(m+.62,y,2.30),{'-y':'lamp','*':'glow'},hard=False);box('mirror',(m-.56,y-.062,.16),(m+.56,y-.05,2.24),{'-y':'mirror','*':'ink'},hard=False)
for s in(-1,1):
    c=m+s*1.36;box('fit',(c-.52,y-.03,0),(c+.52,y,2.22),'ink',hard=False);box('fit',(c-.55,y-.09,2.18),(c+.55,y-.02,2.24),'steel',skip='',hard=False)
    for i in range(8):
        a,b=c-.47+i*.1175,c-.47+(i+1)*.1175;d=lambda k:.045+.028*math.cos(k*math.pi);u0,v0,u1,v1=CELL['curtain'];U=lambda k:u0+(u1-u0)*k/8;quad('fit','props',[(a,y-d(i),.03),(b,y-d(i+1),.03),(b,y-d(i+1),2.18),(a,y-d(i),2.18)],[(U(i),1-v1),(U(i+1),1-v1),(U(i+1),1-v0),(U(i),1-v0)],.6)
sign('fit','sign_FITTINGROOM',(m,y,2.62),2.0,'-y','props')
# posters where the walls are bare, the mat inside the door
sign('left','tall',(-W,4.0,1.75),1.05,'+x','props',.03);quad('lines','props',[(-1.0,F+.35,.006),(1.0,F+.35,.006),(1.0,F+2.35,.006),(-1.0,F+2.35,.006)],rect('counter'),.5)
SCREENS=(('glow',2.6),('pillar',1.9),('wide',2.1),('tall',1.6),('till',1.7),('lamp',2.6),('sign_TRAINERS',1.5),('sign_CLOTHING',1.5),('sign_CAPS',1.5),('sign_FITTINGROOM',1.5),('sign_PAYHERE',1.5))
def LIGHTS():
    for i,(x,y,z,lx,ly,p) in enumerate(LAMPS): lamp(f'l{i}','AREA',(x,y,z-.02),62*p*max(lx,ly)/3,(1,.985,.96),shape='RECTANGLE',size=lx,size_y=ly)
    for i,(x,y,z,l) in enumerate(LIT): lamp(f's{i}','AREA',(x,y,z),13,(1,.98,.95),(0,math.radians(18),0),shape='RECTANGLE',size=.05,size_y=l)
    for i,(x,p) in enumerate(((-5.5,1),(-3.5,1),(3.5,1),(5.5,1))): lamp(f'w{i}','SPOT',(x,F+.25,3.4),70,(1,.97,.92),(math.radians(8),0,0),spot_size=1.1,spot_blend=.8)
    for x in(-.74,0,.74): lamp(f't{x}','SPOT',(x,-3.6,3.9),110,(1,.97,.92),(math.radians(33),0,0),spot_size=.62,spot_blend=.8)
    lamp('band','AREA',(0,F-T-.12,HEAD+.2),46,(.30,.86,1),(math.radians(20),0,0),shape='RECTANGLE',size=13,size_y=.1);lamp('screen','AREA',(0,B-.12,2.55),36,(.35,.85,1),(math.radians(-90),0,0),shape='RECTANGLE',size=4.2,size_y=2);lamp('mirror','AREA',(m,3.05,1.3),16,(1,.98,.95),(math.radians(90),0,0),shape='RECTANGLE',size=1.1,size_y=2)
print('P goods and shop',sum(len(f) for v,f,t in D.values()),'faces',flush=True)
exec(open(R+'blender/ware_bake.py').read())
