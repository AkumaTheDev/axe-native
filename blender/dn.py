# Dippin' Donuts: the shop as it came (dn_read.py) in its own pictures (dn_atlas.py), what it lacked from NVIDIA's free things (dn_kit.py), letters,
# panes, doors and a roof of its own; then its light (ware_bake.py).
#   blender.sh -b --python dn.py -- samples [picture x y z tx ty tz]...      (places for pictures in the game's axes: the middle of the plot the origin)
# -> Models/dn.fbx, dn_loose.fbx, dn_solid.fbx. x along the front, y to the street (the doors look to +y), z up; the floor at 0.
import bpy,math,json,sys,random,time,os
import numpy as np
from mathutils import Matrix,Vector
R='/root/projects/axe-native/';sys.path.insert(0,R+'blender');S=R+'source/donut/';G=S+'out/';KIND=json.load(open(S+'cells.json'));CELL={k:v.get('at') for k,v in KIND.items()};PAGE={k:v['page'] for k,v in KIND.items()};SIGN=CELL;A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);rnd=random.Random(5)
from dn_read import pieces,places,lent
from slim import slim
NAME='dn';T_='../../../../unity/Assets/Game/Textures/';FILE=dict(glass=T_+'ware_glass.png',clear=T_+'ware_glass.png')
for d in('Textures','Models'): os.makedirs(G+d,exist_ok=True)
for f in os.listdir(G):
    if f.startswith('dn_') and f.endswith(('.jpg','.png')) and 'light' not in f: os.path.lexists(G+'Textures/'+f) or os.symlink('../'+f,G+'Textures/'+f)
exec(open(R+'blender/kit.py').read())
SIZE=int(os.environ.get('PIC_SIZE',2048));SPP2=int(os.environ.get('PIC_SPP',96));PIC=('in','out');OX,OY=.9,-11.0
W=lambda x,y,z:(x-OX,y-OY,z);O_=np.array([OX,OY,0])
def both(lo,hi): lo,hi=W(*lo),W(*hi);solid(lo,hi);block(lo,hi)
def split(T,u):
    """a picture that goes on and on, cut where it starts again: every piece lies in one of them"""
    for ax in(0,1):
        for _ in range(12):
            lo=np.floor(u[:,:,ax].min(1)+1e-3);big=u[:,:,ax].max(1)>lo+1+1e-3
            if not big.any(): break
            o,q=[T[~big]],[u[~big]];a,b=[],[]
            for t,w,l in zip(T[big],u[big],lo[big]+1):
                for s in(1,-1):
                    d=(w[:,ax]-l)*s;P=[]
                    for i in range(3):
                        j=(i+1)%3
                        if d[i]<=0: P.append((t[i],w[i]))
                        if d[i]*d[j]<0: k=d[i]/(d[i]-d[j]);P.append((t[i]+(t[j]-t[i])*k,w[i]+(w[j]-w[i])*k))
                    for i in range(1,len(P)-1): a.append([P[0][0],P[i][0],P[i+1][0]]);b.append([P[0][1],P[i][1],P[i+1][1]])
            T=np.concatenate(o+[np.array(a).reshape(-1,3,3)]);u=np.concatenate(q+[np.array(b).reshape(-1,3,2)])
    return T,u-np.floor(u.min(1,keepdims=True)+1e-3)
def fine(T,u,s):
    for _ in range(14):
        e=np.linalg.norm(T-T[:,[1,2,0]],axis=2);k=e.argmax(1);big=e.max(1)>s
        if not big.any(): break
        A_,B_=T[big],u[big];r=np.arange(len(A_));i=k[big];j=(i+1)%3;l=(i+2)%3;m=(A_[r,i]+A_[r,j])/2;n=(B_[r,i]+B_[r,j])/2
        T=np.concatenate([T[~big],np.stack([A_[r,i],m,A_[r,l]],1),np.stack([m,A_[r,j],A_[r,l]],1)]);u=np.concatenate([u[~big],np.stack([B_[r,i],n,B_[r,l]],1),np.stack([n,B_[r,j],B_[r,l]],1)])
    return T,u
def emit(zone,t,T,u,seg=0):
    """triangles in the shop's axes with picture t"""
    a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1);T,u=T[a>1e-8],u[a>1e-8]
    if not len(T): return
    if t=='GLASS' or t=='v_glass_d': mat='clear';uv=np.zeros((len(T),3,2))+.5
    else:
        c=KIND[t];mat=c['page']
        if c['kind']=='own': uv=np.stack([u[:,:,0],1-u[:,:,1]],2)
        else:
            x0,y0,x1,y1=c['at']
            if c['kind']=='plain': uv=np.broadcast_to([(x0+x1)/2,1-(y0+y1)/2],u.shape).copy()
            else: T,u=split(T,u);u=np.clip(u,0,1);uv=np.stack([x0+(x1-x0)*u[:,:,0],1-(y0+(y1-y0)*u[:,:,1])],2)
    if seg: T,uv=fine(T,uv,seg)
    P=T-O_;v,f,q=D.setdefault((zone,mat),([],[],[]));n=len(v);v+=[tuple(p) for p in P.reshape(-1,3).tolist()];f+=[(n+3*i,n+3*i+1,n+3*i+2) for i in range(len(P))];q+=[tuple(p) for p in uv.reshape(-1,2).tolist()]
# ---- the shop itself
TOP=4.34;KEPT={};LOOSE=[]
# what is small and for sale is a thing of its own (Loose.cs)
def apart(T):
    k=np.round(T.reshape(-1,3)*2000).astype(np.int64);_,ix=np.unique(k,axis=0,return_inverse=True);f=ix.reshape(-1,3);L=np.arange(f.max()+1)
    while 1:
        m=L[f].min(1);N=L.copy();np.minimum.at(N,f.ravel(),np.repeat(m,3));N=N[N]
        if (N==L).all(): return L[f[:,0]]
        L=N
PARTS=[]
# what has more triangles than it can show: the taps and pipes of the toilets, the kitchen's pipes and cupboards
LESS={('MilosDonutBathroom','metal_chrome_02_dm'):1500,('MilosDonutBathroom','metal_chrome_sm'):700,('MilosDonutBathroom','p_mi_stlbat_cb_dm'):700,('MilosDonutBathroom','granite_07_dm'):500}
for n,i,k,t,b,T,u in pieces():
    if n=='MilosDunkinDonutsExterior' and k in(36,37,38,41,49,50): continue        # (the old name's letters, and its signs cut to the old outline: our own below)
    if n in('MilosDunkinDonuts','MilosDonutWindow') and t=='v_glass_d': continue      # (panes of our own)
    if n in('MilosDonutsOne','MilosDonutsTwo') and ('donut' in t or t.endswith('222242422')) or n in('MilosDunkinCup','MilosPlate'): PARTS.append((n,i,t,T,u));continue
    if (n,t) in LESS and len(T)>LESS[n,t]: T,u,_=slim(T,u,LESS[n,t])
    if t in('graffitiskate40','graffitiskate41','graffitiskate42'):           # a poster stands a hair off its wall, whole, and takes its light in many places
        T,u=fine(T,u,.35);c_=np.cross(T[0,1]-T[0,0],T[0,2]-T[0,0]);T=T+c_/np.linalg.norm(c_)*.03
    out=n=='MilosDunkinDonutsExterior';size=np.linalg.norm(np.ptp(T.reshape(-1,3),axis=0));big=n=='MilosDunkinDonuts' or (size>.9 and len(T)<700 and n!='MilosDunkinLights')
    emit('out' if out else 'in' if big else 'fit',t,T,u,0 if out or big else .6)
# cups with their lids, trays and each donut: taken apart into what hangs together; what stands in one another is one thing again
B=[]
for j,(n,i,t,T,u) in enumerate(PARTS):
    own=np.zeros(len(T),int) if n=='MilosPlate' else apart(T)
    for o in np.unique(own): m=own==o;p=T[m].reshape(-1,3);B.append((j,m,p.min(0),p.max(0)))
U=list(range(len(B)))
def root(a):
    while U[a]!=a: a=U[a]
    return a
lo=np.array([b[2] for b in B]);hi=np.array([b[3] for b in B]);kind_=np.array([PARTS[b[0]][0]=='MilosPlate' for b in B])
for a in range(len(B)):
    o=np.minimum(hi[a],hi[:a])-np.maximum(lo[a],lo[:a]);s=np.minimum(np.prod((hi[a]-lo[a])[:2]),np.prod((hi[:a]-lo[:a])[:,:2],axis=1))
    for c in np.nonzero((o[:,:2]>0).all(1)&(o[:,2]>-.001)&(np.clip(o[:,:2],0,None).prod(1)>.45*s)&~kind_[:a])[0]:
        if not kind_[a]: U[root(a)]=root(int(c))
GR={}
for a in range(len(B)): GR.setdefault(root(a),[]).append(a)
for g in GR.values():
    l,h=lo[g].min(0),hi[g].max(0);LOOSE.append([l,h,'tray' if kind_[g[0]] else 'pack',[(PARTS[B[a][0]][2],PARTS[B[a][0]][3][B[a][1]],PARTS[B[a][0]][4][B[a][1]]) for a in g]])
print('P loose that came with it',len(LOOSE),[np.round(x[1]-x[0],2).tolist() for x in LOOSE[:6]],flush=True)
# ---- what it lacked
KZ=np.load(S+'kit.npz');kit=lambda n:(KZ[n+'_T'].astype(float),KZ[n+'_u'].astype(float),KZ[n+'_t'])
def turned(T,deg,at,k=1): c,s=math.cos(math.radians(deg)),math.sin(math.radians(deg));return T@np.array([[c,s,0],[-s,c,0],[0,0,1]])*k+np.array(at,float)
def stand(n,at,deg,zone='fit',k=1,hard=True,swap={}):
    T,u,t=kit(n);T=turned(T,deg,at,k);[emit(zone,swap.get(str(x),str(x)),T[t==x],u[t==x]) for x in np.unique(t)]
    if hard: q=T.reshape(-1,3);both(q.min(0),q.max(0))
def lay(n,at,deg,k=1,kind='pack',swap={}):
    T,u,t=kit(n);T=turned(T,deg,at,k);q=T.reshape(-1,3);LOOSE.append([q.min(0),q.max(0),kind,[(swap.get(str(x),str(x)),T[t==x],u[t==x]) for x in np.unique(t)]])
def look(RM): d=RM@np.array((0,-1,0));return math.degrees(math.atan2(d[1],d[0]))+90
TABLE=.90
def steel(n,at,deg):
    q=[]
    for t,b,T,u in lent(n): T=turned(T,deg,at);emit('fit',t,T,u,.6);q.append(T.reshape(-1,3))
    q=np.concatenate(q);both((q[:,0].min(),q[:,1].min(),0),(q[:,0].max(),q[:,1].max(),TABLE))
def stall(x,y,RM):
    # a cubicle's door, a little open, on its hinge
    X=M(W(x,y,0))@turn(math.degrees(math.atan2(RM[1,0],RM[0,0]))+24);box('fit',(0,-.014,.16),(.82,.014,1.85),'ORANGE',X,skip='',hard=False);box('fit',(.72,-.03,.95),(.76,.03,1.05),'CHROME',X,skip='',hard=False);solid((0,-.02,.16),(.82,.02,1.85),X);solid((0,-.02,.16),(.82,.02,1.85),X,BLOCK)
n_={}
for n,RM,t in places():
    c=n_[n]=n_.get(n,-1)+1;x,y,z_=t;a=look(RM)
    if n=='chair': stand('chair',(x,y,0),a,swap={k:('SEAT' if c%2 else 'SEAT2') for k in np.unique(KZ['chair_t']) if sum(CELL and json.load(open(S+'colours.json')).get(k,(0,0,0)))>600})
    elif n=='till': stand('till',(x,y,.95),a+180,hard=False)
    elif n=='toilet': stand('toilet',(x,y,0),a)
    elif n=='counter': steel('bs_bm_ff_table1' if c%2 else 'bs_bm_ff_table02',(x,y,0),a)
    elif n in('coffee1','coffee2'): stand(n,(x-(.12 if n=='coffee2' else -.12),y,TABLE),a,hard=False)
    elif n=='cooker': stand('stove',(x,y,0),a)
    elif n=='pan': lay('pan',(x,y,.875),a,kind='pan')
    elif n=='stall': stall(x,y,RM)
    elif n=='?1': stand('napkins',(x,y,.95),0,hard=False)
    elif n=='donut1': lay(('donut_sugar','donut_choc')[(c//3)%2],(x,y,z_),c*37)
    elif n=='donut2': lay(('donut_choc','donut_jam','donut_sugar')[(c//3)%3],(x,y,z_),c*53)
    elif n=='bag': KEPT.setdefault('bag',[]).append((x,y,.98))
    elif n=='fridge': stand(('fridge1','fridge2')[c%2],(x,y,0),a,k=.92)
# ---- the files
def boards(zone,cell,lo,hi): box(zone,W(*lo),W(*hi),cell,hard=False)
solid(W(-6.2,-23.6,-.3),W(8.4,.05,0));block(W(-6.2,-23.6,-.3),W(8.4,.05,0))
both((-6.3,-23.66,3.56),(8.36,.06,TOP))
quad('roof','props',[W(-6.25,-23.6,TOP+.015),W(8.3,-23.6,TOP+.015),W(8.3,0,TOP+.015),W(-6.25,0,TOP+.015)],rect([CELL['ROOF'][0]]*1+[CELL['ROOF'][1],CELL['ROOF'][2],CELL['ROOF'][3]]),1.2)
LOOSE.sort(key=lambda g:(round(g[0][2]/.18),round(g[0][1]/.9),round(g[0][0]/.9)));tray=-1;last=None;many=0
for k,g in enumerate(LOOSE):
    key=(round(g[0][2]/.18),round(g[0][1]/.9),round(g[0][0]/.9))
    if key!=last or many==14: tray+=1;last=key;many=0
    many+=1
    for t,T,u in g[3]: emit(f'i{k:03}_{tray:02}_{g[2]}',t,T,u)
# the name over the doors, in letters that stand out and shine, and the signs on the tower and by the window
def letters(text,cell,x0,size,y=.09,z=3.30,deep=.07):
    cu=bpy.data.curves.new('l','FONT');cu.body=text;cu.font=bpy.data.fonts.load(S+'font/'+[f for f in os.listdir(S+'font') if f.endswith('.ttf')][0]);cu.size=size;cu.extrude=deep/2;cu.bevel_depth=.008;cu.resolution_u=4;cu.offset=.012
    o=bpy.data.objects.new('l',cu);bpy.context.scene.collection.objects.link(o);e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();e.calc_loop_triangles();v=np.array([p.co[:] for p in e.vertices]);f=np.array([t.vertices[:] for t in e.loop_triangles]);bpy.data.objects.remove(o,do_unlink=True)
    wide=np.ptp(v[:,0]);l=v[:,0].min();T=np.stack([x0-(v[:,0]-l),y+deep/2+v[:,2],z+v[:,1]],1)[f];emit('names',cell,T,np.zeros((len(T),3,2)));return wide
w_=letters("DIPPIN'",'GLOWO',5.15,.98);w2=letters('DONUTS','GLOWP',5.15-w_-.28,.98);print('P letters',round(w_,2),round(w2,2),'end at',round(5.15-w_-.28-w2,2),flush=True)
def board(cell,mid,wide,face,tall):
    x0,y0,x1,y1=CELL[cell];x,y,z=mid
    if face=='y': P=[(x+wide/2,y,z-tall/2),(x-wide/2,y,z-tall/2),(x-wide/2,y,z+tall/2),(x+wide/2,y,z+tall/2)]
    else: P=[(x,y-wide/2,z-tall/2),(x,y+wide/2,z-tall/2),(x,y+wide/2,z+tall/2),(x,y-wide/2,z+tall/2)]
    quad('names','sign',[W(*p) for p in P],rect((x0,y0,x1,y1)),.4)
board('graffitiskate39',(-4.75,.13,5.2),3.1,'y',1.55);board('graffitiskate39',(8.385,-11.3,4.1),2.2,'x',1.1)
# the screen by the door
box('fit',W(-4.25,-.2,1.42),W(-3.05,-.13,2.1),'DARK',skip='',hard=False);x0,y0,x1,y1=CELL['445donutmenu2l'];quad('in','goods',[W(-3.08,-.205,1.45),W(-4.22,-.205,1.45),W(-4.22,-.205,2.07),W(-3.08,-.205,2.07)],rect((x0,y0,x1,y1)))
# panes: each its own sheet
def pane(a,b,z0,z1,ax,at):
    n=max(1,round((b-a)/1.35))
    for i in range(n):
        p,q=a+(b-a)*i/n,a+(b-a)*(i+1)/n;c=[(p,z0),(q,z0),(q,z1),(p,z1)];quad('panes','glass',[W(x,at,z) if ax=='x' else W(at,x,z) for x,z in c],[(0,0),(1,0),(1,1),(0,1)])
pane(4.33,7.03,.06,2.27,'x',0);pane(-1.03,1.63,.06,2.27,'x',0);pane(-6.96,-1.14,.85,2.27,'y',-6.085);pane(-6.49,-.46,.85,2.27,'y',7.43);pane(-11.67,-10.91,.86,1.58,'y',8.3)
SCREENS=(('GLOWW',3.2),('GLOWO',(3.0,1.1,.25)),('GLOWP',(2.6,.35,1.5)),('donutmenul',1.9),('donutmenu2l',1.9),('444donutmenu2l',1.9),('445donutmenu2l',1.9),('prop_base_white_full',3.2));CUT=('sign',)
SOFT=lambda z,k:.6 if z in('fit',) or z[0]=='i' and z[1].isdigit() else False
def LIGHTS():
    for x in(-2.87,.09,3.12,6.11):
        for y in(-2.25,-6.24,-10.24): lamp(f'l{x}{y}','AREA',W(x,y,3.4),70,(1,.93,.84),shape='RECTANGLE',size=.9,size_y=1.9)
    for x,y in((-2,-14.9),(2,-14.9),(6,-14.9),(-3.5,-20),(0,-20),(5.5,-20)): lamp(f'k{x}{y}','AREA',W(x,y,3.0),60,(1,.96,.92),shape='RECTANGLE',size=.9,size_y=1.9)
print('P dn',sum(len(f) for v,f,t in D.values()),'faces',{str(k):len(f) for k,(v,f,t) in D.items() if k[0][0]!='i' or k[0][1]=='n'},'loose',len(LOOSE),'on',tray+1,flush=True)
exec(open(R+'blender/ware_bake.py').read())
