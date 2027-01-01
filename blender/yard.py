# The yard round the Zabubus warehouse: tarmac with a concrete strip before the roller doors, a lane in past the guard's hut and a lane out, bays
# for the vans, containers, pallets, a fence of wire with barbed wire on top, lamps and cameras on masts.
#   python3 -I yard_art.py; blender.sh -b --python yard.py -- samples [picture x y z tx ty tz]...
# -> Models/yard.fbx, Models/yard_solid.fbx. x to the east, y to the north (to where he starts), z up; the middle of the plot is the origin, and
# the warehouse stands on it with its middle at (11.9, 1.5), its doors to the north (Land.Grounds).
import bpy,math,json,sys,random,time
import numpy as np
from mathutils import Matrix,Vector
R='/root/projects/axe-native/';G=R+'unity/Assets/Game/';J=json.load(open(R+'source/yard/cells.json'));CELL=J['cells'];SIGN=J['sign'];A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);rnd=random.Random(12)
NAME='yard';FILE=dict(floor='ware_floor.jpg',tar='road_diff.jpg',lamp='ware_lamp.png',glass='ware_glass.png',mesh='yard_mesh.png',wire='yard_wire.png',sign='yard_sign.png',clad='ware_clad.jpg')
exec(open(R+'blender/kit.py').read())
E,N=22.5,28.0                          # half the plot
WX0,WX1,WY0,WY1=4.74,19.06,-9.16,12.30 # where the warehouse and its own step lie
INY=(-22.2,-14.8);OUTY=(20.6,26.4);PED=(11.0,13.6);EDGE=22.2;HIGH=2.5
def both(lo,hi): solid(lo,hi);block(lo,hi)
def flat(zone,mat,x0,x1,y0,y1,z,k,step,up=True):
    p=[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)];quad(zone,mat,p,tiles(p,(0,0),k,(0,1)),step)
# ---- the ground. Under the warehouse there is none
APR=(1.2,19.06,12.30,23.2)             # concrete where vans are loaded
xs=[-E,APR[0],WX0,WX1,E];ys=[-N,WY0,WY1,APR[3],N]
for a,b in zip(xs,xs[1:]):
    for c,d in zip(ys,ys[1:]):
        if a>=WX0 and b<=WX1 and c>=WY0 and d<=WY1: continue
        con=a>=APR[0] and b<=APR[1] and c>=APR[2] and d<=APR[3];flat('ground','floor' if con else 'tar',a,b,c,d,0,4.5 if con else 6,.9)
both((-E,-N,-.5),(E,WY0,0));both((-E,WY0,-.5),(WX0,WY1,0));both((WX1,WY0,-.5),(E,WY1,0));both((-E,WY1,-.5),(E,N,0))
for f,at,a0,a1 in(('-y',-N,-E,E),('+y',N,-E,E),('-x',-E,-N,N),('+x',E,-N,N)): wall(f,at,a0,a1,-.5,0,mat='floor',step=1.5,k=4,zone='ground')
# the ways on to the road, let down to it
for y0,y1,x1 in((*INY,25.3),(*OUTY,24.6)):
    y0-=.5;y1+=.5;n=4;z=lambda x:-.135*((x-E)/(x1-E))**1.2 if x>E else 0
    for i in range(n):
        a,b=[E+(x1-E)*k/n for k in(i,i+1)];p=[(a,y0,z(a)),(b,y0,z(b)),(b,y1,z(b)),(a,y1,z(a))];quad('ground','tar',p,tiles(p,(0,0),6,(0,1)),.9);q=[(a,y0,-.5),(b,y0,-.5),(b,y1,-.5),(a,y1,-.5)]
        for to in(SOLID,BLOCK): to.append([*p,q[3],q[2],q[1],q[0],q[0],q[1],p[1],p[0],q[1],q[2],p[2],p[1],q[2],q[3],p[3],p[2],q[3],q[0],p[0],p[3]])
# ---- paint
def line(x0,y0,x1,y1,c='white',z=.008): quad('paint','props',[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],rect(c),1.5)
def ground(cell,x,y,wide,a=0,flip=False):
    # lying flat, its top towards +y turned by a
    c=SIGN[cell];h=wide*((c[3]-c[1])*1024)/((c[2]-c[0])*2048);X=M((x,y,.010))@turn(a);quad('paint','sign',[X@Vector(p) for p in((-wide/2,-h/2,0),(wide/2,-h/2,0),(wide/2,h/2,0),(-wide/2,h/2,0))],rect((c[2],c[1],c[0],c[3]) if flip else c))
W_=.11
BAY,ROW=3.75,(-4.5,18.0);n=round((ROW[1]-ROW[0])/BAY)        # the vans' bays along the western fence
for k in range(n+1): y=ROW[0]+k*BAY;line(-21.3,y-W_/2,-11.4,y+W_/2)
for k in range(n): y=ROW[0]+(k+.5)*BAY;ground(str(k+1),-12.5,y,.72,90);box('kerbs',(-20.9,y-1.05,0),(-20.72,y+1.05,.14),'yellow',hard=True);block((-20.9,y-1.05,0),(-20.72,y+1.05,.14))
OUT,IN=8.7,15.9                        # the two roller doors
for x in(OUT,IN):
    for s in(-1,1): line(x+s*1.85-W_/2,12.34,x+s*1.85+W_/2,22.6,'yellow')
    line(x-1.85,22.5,x+1.85,22.6,'yellow');ground('load',x,21.6,2.7,0)
    for s in(-1,1): X=M((x+s*1.62,12.5,.16))@turn(-90,'X');lathe('kerbs',X,((0,0),(.085,0),(.085,2.1),(0,2.1)),'yellow',8);block((x+s*1.62-.1,12.5,0),(x+s*1.62+.1,14.6,.24))
# the walkway from the little gate to the doors
for x in(11.35,13.15): line(x-W_/2,12.34,x+W_/2,27.6,'white')
for k in range(12): y=20.75+k*.52;line(11.5,y,13.0,y+.28) if y<26.4 else None
ground('walker',12.25,18.4,.75);ground('walker',12.25,14.6,.75)
# lanes: in by the south, round the west, out by the north
ground('ahead',19.4,-18.5,.62,90);ground('ahead',2.0,-18.5,.62,90);ground('stop',13.9,-18.5,2.3,90);ground('left',-5.6,-18.3,1.1,90,True);ground('ahead',-5.0,-6,.62,0);ground('ahead',-5.0,8,.62,0);ground('ahead',-2.0,23.6,.62,-90);ground('ahead',21.0,23.5,.62,-90)
ground('five_',6.6,-18.5,1.0,90);ground('mph',5.35,-18.5,1.35,90);ground('keep',-5,26.5,3.6,0);line(14.9,-22.0,15.12,-15.0)
for k in range(7): p=-27.3+k*.9;quad('paint','props',[(5.2+k*0,p,.008),(13.6,p,.008),(13.6,p+.16,.008),(5.2,p+.16,.008)],rect('yellow'),2) if p<-23.4 else None
# a drain across the yard before the concrete
for k in range(22): quad('paint','props',[(1.2+k*.81,23.24,.006),(1.2+(k+1)*.81,23.24,.006),(1.2+(k+1)*.81,23.56,.006),(1.2+k*.81,23.56,.006)],rect('grate'),0)
# ---- the fence: posts each 2.6 m, mesh bent into ribs between them, three strands of barbed wire leaning out
FOLD=((0,0),(.42,0),(.47,.045),(.52,0),(1.22,0),(1.27,.045),(1.32,0),(1.98,0),(2.03,.045),(2.08,0),(HIGH,0))
def panel(a,b,out,zone='fence',high=HIGH,wire=True,solid_=True):
    a,b=Vector((*a,0)),Vector((*b,0));L=(b-a).length;o=Vector((*out,0))
    for (z0,d0),(z1,d1) in zip(FOLD,FOLD[1:]): put(zone,'mesh',[a+o*d0+Vector((0,0,z0+.06)),b+o*d0+Vector((0,0,z0+.06)),b+o*d1+Vector((0,0,z1+.06)),a+o*d1+Vector((0,0,z1+.06))],[(0,z0/.27),(L/.32,z0/.27),(L/.32,z1/.27),(0,z1/.27)])
    if wire:
        for k in range(3): z=high+.13+k*.13;q=.05+k*.085;put(zone,'wire',[a+o*q+Vector((0,0,z-.035)),b+o*q+Vector((0,0,z-.035)),b+o*q+Vector((0,0,z+.035)),a+o*q+Vector((0,0,z+.035))],[(0,0),(L/.28,0),(L/.28,1),(0,1)])
    if solid_: m=.06;lo,hi=[(min(a[i],b[i])-m if f else max(a[i],b[i])+m) for f in(1,0) for i in(0,1)][:2],[max(a[i],b[i])+m for i in(0,1)];solid((*lo,0),(*hi,high+.1));block((lo[0]-.1,lo[1]-.1,0),(hi[0]+.1,hi[1]+.1,high+.1))
def post(p,out,arm=True,w=.05,h=HIGH+.14,c='dark'):
    x,y=p;box('posts',(x-w,y-w,0),(x+w,y+w,h),c,hard=False);box('posts',(x-w-.05,y-w-.05,0),(x+w+.05,y+w+.05,.025),'dark',hard=False)
    if arm: X=M((x,y,h))@Matrix.Rotation(math.atan2(out[1],out[0]),4,'Z')@Matrix.Rotation(math.radians(33),4,'Y');box('posts',(-.018,-.018,-.02),(.018,.018,.42),c,X,hard=False)
def run(a,b,out):
    a,b=Vector(a),Vector(b);L=(b-a).length;n=max(1,round(L/2.6))
    for k in range(n): panel(a.lerp(b,k/n),a.lerp(b,(k+1)/n),out)
    for k in range(n+1): post(a.lerp(b,k/n),out)
Y=N-.3
run((-EDGE,-Y),(EDGE,-Y),(0,-1));run((-EDGE,-Y),(-EDGE,Y),(-1,0));run((-EDGE,Y),(PED[0],Y),(0,1));run((PED[1],Y),(EDGE,Y),(0,1));run((EDGE,-Y),(EDGE,INY[0]),(1,0));run((EDGE,INY[1]),(EDGE,OUTY[0]),(1,0));run((EDGE,OUTY[1]),(EDGE,Y),(1,0))
# the gates: heavy posts, and the sliding gates rolled back behind the fence
for y0,y1 in(INY,OUTY):
    for y in(y0,y1): box('posts',(EDGE-.13,y-.13,0),(EDGE+.13,y+.13,HIGH+.25),'dark',skip='');both((EDGE-.13,y-.13,0),(EDGE+.13,y+.13,HIGH+.25));box('posts',(EDGE-.135,y-.135,HIGH-.25),(EDGE+.135,y+.135,HIGH+.0),'hazard',hard=False)
    L=y1-y0;s=1 if y0<0 else -1;a=(y1+.25 if s>0 else y0-.25-L);x=EDGE-.34
    for lo,hi in(((x-.05,a,.10),(x+.05,a+L,.30)),((x-.04,a,HIGH-.10),(x+.04,a+L,HIGH)),((x-.04,a,.10),(x+.04,a+.1,HIGH)),((x-.04,a+L-.1,.10),(x+.04,a+L,HIGH)),((x-.03,a+L/2-.04,.3),(x+.03,a+L/2+.04,HIGH))): box('posts',lo,hi,'blue',skip='',hard=False)
    for k in range(round(L/.24)): q=a+.1+(k+.5)*(L-.2)/round(L/.24);box('posts',(x-.012,q-.012,.3),(x+.012,q+.012,HIGH-.1),'blue',skip='-z +z',hard=False)
    both((x-.06,a,0),(x+.06,a+L,HIGH));line(EDGE-.42,y0,EDGE-.26,y1,'dark',.007)
# the little gate for who walks: a frame with the name over it, its leaf open
for x in PED: box('posts',(x-.06,Y-.06,0),(x+.06,Y+.06,2.75),'blue',skip='');both((x-.08,Y-.08,0),(x+.08,Y+.08,2.75))
box('posts',(PED[0]-.06,Y-.05,2.75),(PED[1]+.06,Y+.05,3.33),'blue',skip='');both((PED[0]-.06,Y-.05,2.75),(PED[1]+.06,Y+.05,3.33));sign('signs','box_sign',((PED[0]+PED[1])/2,Y+.05,3.04),1.08,'+y','props',.01);sign('signs','box_sign',((PED[0]+PED[1])/2,Y-.05,3.04),1.08,'-y','props',.01)
# ---- the guard's hut beside the lane in
HX,HY,HW,HD,HH=(9.3,-12.6,3.9,2.5,2.75);x0,x1,y0,y1=HX-HW/2,HX+HW/2,HY-HD/2,HY+HD/2
both((x0-.25,y0-.25,0),(x1+.25,y1+.25,.15));box('hut',(x0-.25,y0-.25,0),(x1+.25,y1+.25,.15),'light',hard=False,step=.5)
flat('hut','floor',x0,x1,y0,y1,.155,4,.4)
SILL,LINTEL=1.1,2.3;t=.09
DOORX=(x0+.25,x0+1.2)                  # its door looks to the warehouse
for lo,hi in(((x0,y0,.15),(x1,y0+t,SILL)),((x1-t,y0,.15),(x1,y1,SILL)),((x0,y0,.15),(x0+t,y1,SILL)),((DOORX[1],y1-t,.15),(x1,y1,SILL)),((x0,y1-t,.15),(DOORX[0],y1,HH))): box('hut',lo,hi,'blue',skip='',step=.5,hard=False);both(lo,hi)
box('hut',(x0,y0,LINTEL),(x1,y1,HH),{'*':'blue','-z':'white'},skip='',step=.5,hard=False);both((x0,y0,LINTEL),(x1,y1,HH+.16));box('hut',(x0-.28,y0-.28,HH),(x1+.28,y1+.28,HH+.16),{'*':'dark','-z':'white'},skip='',step=.6,hard=False)
for x,y in((x0,y0),(x1-t,y0),(x0,y1-t),(x1-t,y1-t),((x0+x1)/2,y0),(DOORX[1],y1-t),(x1-1.3,y1-t)): box('hut',(x,y,SILL),(x+t,y+t,LINTEL),'dark',skip='-z +z',hard=False)
for a,b in(((x0,y0),(x1,y0)),((x1,y0),(x1,y1)),((x0,y1),(x0,y0)),((DOORX[1],y1),(x1,y1))):
    dx,dy=(0,.045 if a[1]==y0 else -.045) if a[1]==b[1] else ((.045 if a[0]==x0 else -.045),0);put('hut','glass',[(a[0]+dx,a[1]+dy,SILL),(b[0]+dx,b[1]+dy,SILL),(b[0]+dx,b[1]+dy,LINTEL),(a[0]+dx,a[1]+dy,LINTEL)],[(0,0),(1,0),(1,1),(0,1)]);lo,hi=(min(a[0],b[0]),min(a[1],b[1])),(max(a[0],b[0]),max(a[1],b[1]));both((lo[0]-.03+dx,lo[1]-.03+dy,SILL),(hi[0]+.03+dx,hi[1]+.03+dy,LINTEL))
# what stands in it: a desk along the window to the lane, screens of the cameras, a chair, a lamp
box('hut',(x0+1.3,y0+t,.82),(x1-t,y0+.72,.87),'desk',skip='');both((x0+1.3,y0+t,.155),(x1-t,y0+.72,.87));box('hut',(x0+1.3,y0+.66,.155),(x0+1.34,y0+.70,.82),'dark',hard=False);box('hut',(x1-t-.5,y0+t,.155),(x1-t,y0+.68,.82),'grey',hard=False)
for k,x in enumerate((x0+1.85,x0+2.62)):
    X=M((x,y0+.28,.87))@turn(-8+k*16);box('hut',(-.10,-.07,0),(.10,.07,.015),'black',X,hard=False);box('hut',(-.02,-.02,0),(.02,.02,.16),'black',X,hard=False);box('hut',(-.33,-.02,.13),(.33,.02,.53),{'*':'black','+y':'cams'},X,skip='',hard=False)
box('hut',(x0+1.95,y0+.46,.872),(x0+2.45,y0+.62,.888),{'*':'black','+z':'keys'} if 'keys' in CELL else 'black',hard=False);box('hut',(x1-.62,y0+.3,.872),(x1-.40,y0+.52,.90),'white',hard=False);lathe('hut',M((x0+1.52,y0+.5,.87)),((.036,0),(.04,.10)),'blue',10,'black',hard=False)
X=M((x0+2.15,y0+1.15,.155))@turn(12);lathe('hut',X,((.26,0),(.26,.04),(.03,.07),(.03,.42)),'black',12,hard=False);box('hut',(-.24,-.23,.42),(.24,.23,.50),'black',X,skip='');box('hut',(-.22,.19,.56),(.22,.25,1.06),'black',X,skip='',hard=False);box('hut',(-.03,.20,.44),(.03,.26,.6),'dark',X,hard=False)
box('hut',(HX-.5,HY-.07,HH-.10),(HX+.5,HY+.07,HH-.0),'light',hard=False);p=[(HX-.48,HY+.06,LINTEL-.012),(HX+.48,HY+.06,LINTEL-.012),(HX+.48,HY-.06,LINTEL-.012),(HX-.48,HY-.06,LINTEL-.012)];put('hut','lamp',p,[(0,0),(1,0),(1,1),(0,1)])
sign('signs','guard',(HX+.35,y0,2.53),1.5,'-y','props',.02);sign('signs','guard',(x1,HY,2.53),1.35,'+x','props',.02);sign('signs','visit',(HX+.9,y0,.66),1.9,'-y','props',.02)
box('hut',(x0+.28,y1-.05,2.28),(x0+1.17,y1-.01,2.32),'dark',hard=False)
# an island of kerb about the hut, its bollards, the lifting arm's box (the arm itself is set up in Unity)
for lo,hi in(((x0-1.1,y0-.95,0),(x1+1.3,y0-.25,.13)),((x1+.25,y0-.25,0),(x1+1.3,y1+.3,.13))): box('kerbs',lo,hi,'light',hard=False,step=.6);both(lo,hi)
for x,y in((x1+1.0,y0-.62),(x1+1.0,y1),(x0-.8,y0-.62)): lathe('kerbs',M((x,y,.13)),((.085,0),(.085,.92),(.05,.98)),'yellow',12,'yellow');block((x-.09,y-.09,0),(x+.09,y+.09,1.1))
ARMS=((11.95,y0-.58,-1),(18.9,OUTY[0]-.55,1))     # in, and out; which way the arm points
for x,y,s in ARMS:
    box('kerbs',(x-.32,y-.3,0),(x+.32,y+.3,.13),'light',hard=False);box('posts',(x-.17,y-.14,.13),(x+.17,y+.14,1.12),{'*':'blue','+x':'hazard','-x':'hazard'},skip='-z');both((x-.17,y-.14,0),(x+.17,y+.14,1.12));e=y+s*(7.25 if s<0 else 5.95);box('posts',(x-.05,e-.05,0),(x+.05,e+.05,.92),'yellow',hard=False);both((x-.05,e-.05,0),(x+.05,e+.05,.92))
    zn='arm_in' if s<0 else 'arm_out';L=abs(e-y)+.12
    for k in range(12): a,b=sorted((y+s*(.14+(L-.14)*k/12),y+s*(.14+(L-.14)*(k+1)/12)));box(zn,(x-.022,a,.94),(x+.022,b,1.06),'red' if k%2 else 'white',skip='' if k in(0,11) else '-y +y',hard=False)
    a,b=sorted((y-s*.62,y+s*.14));box(zn,(x-.03,a,.93),(x+.03,b,1.07),'dark',skip='',hard=False);a,b=sorted((y-s*.62,y-s*.30));box(zn,(x-.11,a,.84),(x+.11,b,1.12),'dark',skip='',hard=False)
# ---- masts: a lamp of two heads and a camera each
def mast(x,y,a,cam=True,h=7.4):
    X=M((x,y,0))@turn(a);box('kerbs',(x-.28,y-.28,0),(x+.28,y+.28,.32),'light');block((x-.28,y-.28,0),(x+.28,y+.28,.32));lathe('masts',X,((.085,.3),(.085,1.5),(.06,1.6),(.045,h)),'steel',10,hard=False);solid((x-.09,y-.09,.3),(x+.09,y+.09,h));block((x-.14,y-.14,.3),(x+.14,y+.14,h))
    for s in(-1,1):
        box('masts',(s*.02 if s>0 else -.72,-.03,h-.06),(.72 if s>0 else -.02,.03,h),'steel',X,skip='',hard=False);Y=X@M((s*.62,.12,h-.02))@Matrix.Rotation(math.radians(-14),4,'X');box('masts',(-.24,-.16,-.05),(.24,.30,.05),'dark',Y,skip='',hard=False);put('masts','lamp',[Y@Vector(p) for p in((-.2,.26,-.053),(.2,.26,-.053),(.2,-.12,-.053),(-.2,-.12,-.053))],[(0,0),(1,0),(1,1),(0,1)])
    if cam:
        Y=X@M((0,.10,4.6))@Matrix.Rotation(math.radians(-20),4,'X');box('masts',(-.03,-.1,-.03),(.03,.16,.03),'white',Y,skip='',hard=False);box('masts',(-.06,.10,-.16),(.06,.46,-.04),{'*':'white','+y':'black'},Y,skip='',hard=False);box('masts',(-.075,.08,-.045),(.075,.52,-.03),'white',Y,skip='',hard=False);LAMPS.append((X@Vector((0,1.2,h)))[:])
LAMPS=[]
mast(-21.5,-27.0,-45);mast(-21.5,26.9,-135);mast(21.5,-27.0,45,True);mast(20.4,19.4,120);mast(-3.0,-12.0,0);mast(-21.6,6.75,-90)
# cameras on the warehouse's own corners are on its model; signs on the fence by both gates
def board(cell,x,y,z,w,face): 
    h=sign('signs',cell,(x,y,z),w,face,'props',.027);n={'+x':(1,0),'-x':(-1,0),'+y':(0,1),'-y':(0,-1)}[face];t=.02;c=(x-n[0]*.0,y-n[1]*.0)
    lo=(x-.02-(0 if n[0] else w/2),y-.02-(0 if n[1] else w/2),z-h/2);hi=(x+.02+(0 if n[0] else w/2),y+.02+(0 if n[1] else w/2),z+h/2);box('signs',lo,hi,'grey',skip='',hard=False)
fx=EDGE+.10
board('goods',fx,-12.9,2.0,2.2,'+x');board('cctv',fx,-13.5,1.05,.75,'+x');board('five',fx,-12.4,1.05,.75,'+x');board('safety',fx,-23.6,1.55,.95,'+x');board('noentry',fx,19.6,1.6,.9,'+x');board('wayout',20.2,26.95,2.35,1.9,'-y');board('cctv',fx,16.6,1.6,.75,'+x');board('cctv',-EDGE-.1,2,1.6,.75,'-x');board('cctv',8.2,Y+.1,1.5,.75,'+y');board('safety',15.0,Y+.1,1.5,.95,'+y');board('halt',13.45,y0-.62,1.75,.62,'+x');box('posts',(13.40,y0-.65,.0),(13.45,y0-.59,2.05),'grey',hard=False)
# the name by the road, on a block of its own beside the way in
TX,TY=23.35,-11.2
box('totem',(TX-.16,TY-1.75,-.3),(TX+.16,TY+1.75,.45),'dark',skip='',step=.6);box('totem',(TX-.12,TY-1.65,.45),(TX+.12,TY+1.65,2.62),'blue',skip='',step=.6);both((TX-.16,TY-1.75,-.3),(TX+.16,TY+1.75,2.62))
for f,s in(('+x',1),('-x',-1)): sign('totem','crate',(TX+s*.12,TY,1.78),3.1,f,'props',.012);sign('totem','house',(TX+s*.12,TY,.72),1.9,f,'props',.012)
# ---- containers: steel bent into ribs, a door of bars at one end
def container(x,y,z,a,c,zone,name_='wordw'):
    L,W,H=7.6,3.0,3.2;X=M((x,y,z))@turn(a);e=.07;side=[]
    for lo,hi in(((-L/2,-W/2,0),(L/2,-W/2+.16,.2)),((-L/2,W/2-.16,0),(L/2,W/2,.2)),((-L/2,-W/2,H-.14),(L/2,-W/2+.1,H)),((-L/2,W/2-.1,H-.14),(L/2,W/2,H)),*[((s*L/2-(.16 if s>0 else 0),t*W/2-(.16 if t>0 else 0),0),(s*L/2+(.16 if s<0 else 0),t*W/2+(.16 if t<0 else 0),H)) for s in(-1,1) for t in(-1,1)],((L/2-.12,-W/2,H-.18),(L/2,W/2,H)),((-L/2,-W/2,H-.18),(-L/2+.12,W/2,H)),((-L/2,-W/2,0),(-L/2+.12,W/2,.2)),((L/2-.12,-W/2,0),(L/2,W/2,.2))): box(zone,lo,hi,c,X,skip='',hard=False)
    for s in(-1,1):
        n=18;u=(L-.32)/n
        for k in range(n):
            q=-L/2+.16+k*u;p=[(q,0),(q+u*.28,0),(q+u*.42,e),(q+u*.86,e),(q+u,0)]
            for (a0,d0),(a1,d1) in zip(p,p[1:]): Q=[(a0,s*(W/2-.03-d0),.2),(a1,s*(W/2-.03-d1),.2),(a1,s*(W/2-.03-d1),H-.14),(a0,s*(W/2-.03-d0),H-.14)];Q=Q if s<0 else [Q[1],Q[0],Q[3],Q[2]];quad(zone,'props',[X@Vector(v) for v in Q],rect(c),1.5)
        w=4.2 if name_=='wordw' else 2.0;cc=SIGN[name_];h=w*((cc[3]-cc[1])*1024)/((cc[2]-cc[0])*2048);m=Vector((0,s*(W/2-.022),1.72));r_=Vector((-s*w/2*-1 if s<0 else -w/2,0,0));r_=Vector((w/2 if s<0 else -w/2,0,0));uu=Vector((0,0,h/2));quad(zone,'sign',[X@(m-r_-uu),X@(m+r_-uu),X@(m+r_+uu),X@(m-r_+uu)],rect(cc))
    n=12
    for k in range(n):
        q0,q1=-L/2+.12+(L-.24)*k/n,-L/2+.12+(L-.24)*(k+1)/n;h=.03*(k%2);quad(zone,'props',[X@Vector(v) for v in((q0,-W/2+.1,H-.06+h),(q1,-W/2+.1,H-.06+h),(q1,W/2-.1,H-.06+h),(q0,W/2-.1,H-.06+h))],rect(c),1.5)
    quad(zone,'props',[X@Vector(v) for v in((-L/2+.05,W/2-.16,.2),(-L/2+.05,-W/2+.16,.2),(-L/2+.05,-W/2+.16,H-.18),(-L/2+.05,W/2-.16,H-.18))],rect(c),1)
    for s in(-1,1):
        b,d=sorted((s*.01,s*(W/2-.16)));box(zone,(L/2-.09,b,.2),(L/2-.04,d,H-.18),c,X,skip='',hard=False,step=1)
        for q in(.30,1.02): yq=s*q;lathe(zone,X@M((L/2-.005,yq,.12)),((.02,0),(.02,H-.24)),'light',6,hard=False);box(zone,(L/2-.01,min(yq,yq+s*.42),1.22),(L/2+.035,max(yq,yq+s*.42),1.27),'light',X,skip='',hard=False);[box(zone,(L/2-.04,yq-.05,zz),(L/2+.03,yq+.05,zz+.08),'light',X,skip='',hard=False) for zz in(.14,.9,2.1,H-.3)]
        for zz in(.5,1.2,1.9,2.6): box(zone,(L/2-.05,s*(W/2-.20)-.05,zz),(L/2+.02,s*(W/2-.20)+.05,zz+.14),'grey',X,skip='',hard=False)
    for s in(1,): quad(zone,'props',[X@Vector(v) for v in((L/2-.03,.38,2.0),(L/2-.03,.98,2.0),(L/2-.03,.98,2.6),(L/2-.03,.38,2.6))],rect('crate_no'))
    solid((-L/2,-W/2,0),(L/2,W/2,H),X);solid((-L/2,-W/2,0),(L/2,W/2,H),X,BLOCK)
container(-16.9,-25.2,0,0,'blue','crates');container(-16.9,-25.2,3.2,0,'white','crates','iconw') if False else container(-16.9,-25.2,3.2,0,'navy','crates');container(-16.6,-21.4,0,0,'light','crates','iconw');container(-8.4,-25.3,0,0,'turq','crates')
# ---- pallets, crates of goods under wrap, a skip, bins along the back of the building
def pallet(x,y,z,a,s=.72):
    X=M((x,y,z))@turn(a)
    for k in range(5): q=-s+k*(2*s-.14)/4;box('stock',(q,-s*.83,.115),(q+.14,s*.83,.14),'wood',X,skip='',hard=False)
    for k in(-1,0,1): box('stock',(-s,k*(s*.83-.06)-.05,.02),(s,k*(s*.83-.06)+.05,.115),'wood',X,skip='',hard=False)
def stack(x,y,a,n):
    for k in range(n): pallet(x+rnd.uniform(-.02,.02),y+rnd.uniform(-.02,.02),k*.142,a+rnd.uniform(-2,2))
    X=M((x,y,0))@turn(a);solid((-.72,-.6,0),(.72,.6,n*.142),X);solid((-.72,-.6,0),(.72,.6,n*.142),X,BLOCK)
def load(x,y,a,high,wrap='box_word'):
    pallet(x,y,0,a);X=M((x,y,.142))@turn(a);g=.47
    for h in range(high):
        for i in range(3):
            for j in range(2): u,v=-.705+i*g,-.57+j*.57;box('stock',(u+.004,v+.004,h*.42),(u+g-.004,v+.566,h*.42+.415),{'*':'box_plain','+z':'box_top','-y':wrap,'+y':wrap,'+x':'box_icon','-x':'box_icon'},X,skip='-z',hard=False)
    solid((-.72,-.6,-.142),(.72,.6,high*.42),X);solid((-.72,-.6,-.142),(.72,.6,high*.42),X,BLOCK)
for k,(n,a) in enumerate(((9,0),(12,2),(6,-1))): stack(5.9+k*1.7,-10.2,a,n)
for x,y,a,h in((1.9,8.6,90,3),(3.5,8.8,88,2),(1.9,6.8,91,3),(1.9,4.4,90,2)): load(x,y,a,h)
# the skip, and bins for paper
SX,SY=15.6,-11.2;p=lambda x,z:(x,z);T_=[(-1.9,1.25),(1.9,1.25),(1.35,.12),(-1.35,.12)]
for s in(-1,1): q=[(SX+a,SY+s*.95,b) for a,b in T_];quad('stock','props',q[::-1] if s>0 and False else ([q[3],q[2],q[1],q[0]] if s<0 else [q[2],q[3],q[0],q[1]]),rect('yellow'),.8);q=[(SX+a*.97,SY+s*.90,b) for a,b in T_];quad('stock','props',[q[2],q[3],q[0],q[1]] if s<0 else [q[3],q[2],q[1],q[0]],rect('grey'),.8);[box('stock',(SX+w-.04,min(SY+s*.95,SY+s*1.02),.2),(SX+w+.04,max(SY+s*.95,SY+s*1.02),1.25),'yellow',hard=False) for w in(-.9,0,.9)]
for s in(-1,1): q=[(SX+s*1.9,SY-.95,1.25),(SX+s*1.9,SY+.95,1.25),(SX+s*1.35,SY+.95,.12),(SX+s*1.35,SY-.95,.12)];quad('stock','props',[q[3],q[2],q[1],q[0]] if s>0 else [q[2],q[3],q[0],q[1]],rect('yellow'),.8);q=[(a-s*.05,b,c) for a,b,c in q];quad('stock','props',[q[2],q[3],q[0],q[1]] if s>0 else [q[3],q[2],q[1],q[0]],rect('grey'),.8)
quad('stock','props',[(SX-1.45,SY-.9,.3),(SX+1.45,SY-.9,.3),(SX+1.45,SY+.9,.3),(SX-1.45,SY+.9,.3)],rect('brown'),.8)
for lo,hi in(((SX-1.95,SY-1.0,1.2),(SX+1.95,SY-.9,1.3)),((SX-1.95,SY+.9,1.2),(SX+1.95,SY+1.0,1.3)),((SX-1.95,SY-1,1.2),(SX-1.85,SY+1,1.3)),((SX+1.85,SY-1,1.2),(SX+1.95,SY+1,1.3))): box('stock',lo,hi,'yellow',skip='',hard=False)
for k in range(7): X=M((SX-1.0+k*.33,SY+rnd.uniform(-.5,.5),.45+rnd.uniform(0,.25)))@turn(rnd.uniform(0,90))@turn(rnd.uniform(-35,35),'X');s=rnd.uniform(.2,.34);box('stock',(-s,-s*.8,-.14),(s,s*.8,.14),'box_plain' if k%3 else 'box_icon',X,skip='',hard=False)
both((SX-1.9,SY-1,0),(SX+1.9,SY+1,1.25))
for k in range(4):
    x=-.9+k*1.15;y=-10.6 if False else 0
    X=M((-3.4+k*.95,-26.9,0));c=('blue','dark','blue','green')[k];box('stock',(-.36,-.36,.08),(.36,.36,1.1),c,X,skip='-z',hard=False);box('stock',(-.40,-.42,1.1),(.40,.40,1.19),c,X,skip='',hard=False);sign('stock','box_sign' if c=='blue' else 'tech' if c=='dark' else 'plate',(-3.4+k*.95,-26.54,.7),.44,'+y','props',.01);[lathe('stock',X@M((s*.30,-.3,.09))@turn(90,'Y')@M((0,0,-.03)),((0,0),(.09,0),(.09,.06),(0,.06)),'black',10,hard=False) for s in(-1,1)];both((-3.4+k*.95-.4,-27.3,0),(-3.4+k*.95+.4,-26.5,1.19))
# rails that keep the vans off the fence and off the building, cones
def rail(x0,y0,x1,y1):
    a,b=Vector((x0,y0,0)),Vector((x1,y1,0));d=(b-a).normalized();o=Vector((-d.y,d.x,0));L=(b-a).length;n=max(1,round(L/2))
    prof=[(.34,.0),(.38,.05),(.44,.05),(.49,0),(.53,0),(.58,.05),(.64,.05),(.68,0)]
    for (z0,d0),(z1,d1) in zip(prof,prof[1:]):
        for s in(1,-1): q=[a+o*d0+Vector((0,0,z0)),b+o*d0+Vector((0,0,z0)),b+o*d1+Vector((0,0,z1)),a+o*d1+Vector((0,0,z1))];q=q if s<0 else [q[1],q[0],q[3],q[2]];quad('kerbs','props',q,rect('steel'),2)
    for k in range(n+1): p=a.lerp(b,k/n)-o*.06;box('kerbs',(p.x-.05,p.y-.05,0),(p.x+.05,p.y+.05,.66),'steel',hard=False)
    lo=(min(x0,x1)-.1,min(y0,y1)-.1,0);hi=(max(x0,x1)+.1,max(y0,y1)+.1,.68);both(lo,hi)
rail(-21.75,-4.2,-21.75,17.7);rail(4.2,-8.6,4.2,2.8)
def cone(x,y): X=M((x,y,0));box('stock',(x-.19,y-.19,0),(x+.19,y+.19,.03),'black',hard=False);lathe('stock',X,((.14,.03),(.095,.26)),'orange',12,hard=False);lathe('stock',X,((.095,.26),(.065,.42)),'white',12,hard=False);lathe('stock',X,((.065,.42),(.028,.66)),'orange',12,'orange',hard=False)
for x,y in((17.6,-10.4),(13.1,-10.3),(13.0,-12.3),(18.1,-12.3),(4.1,12.0)): cone(x,y)
SCREENS=(('cams',1.9),);CUT=('sign','mesh','wire')
def LIGHTS():
    # outdoors: the light of a whole sky, and the lamp in the hut
    lamp('hut','AREA',(HX,HY,LINTEL-.03),26,(1,.97,.91),shape='RECTANGLE',size=.9,size_y=.12)
D_=D;print('P yard',sum(len(f) for v,f,t in D.values()),'faces',{k:len(f) for k,(v,f,t) in D.items()},flush=True)
exec(open(R+'blender/ware_bake.py').read())
