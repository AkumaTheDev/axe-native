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
PARTS=[];WHAT=[]
# what has more triangles than it can show: the taps and pipes of the toilets, the kitchen's pipes and cupboards
LESS={('MilosDonutBathroom','metal_chrome_02_dm'):500,('MilosDonutBathroom','metal_chrome_sm'):300,('MilosDonutBathroom','p_mi_stlbat_cb_dm'):700,('MilosDonutBathroom','granite_07_dm'):500}
for n,i,k,t,b,T,u in pieces():
    if n=='MilosDunkinDonutsExterior' and k in(36,37,38,41,49,50): continue        # (the old name's letters, and its signs cut to the old outline: our own below)
    if n in('MilosDunkinDonuts','MilosDonutWindow') and t=='v_glass_d': continue      # (panes of our own)
    if n in('MilosDonutsOne','MilosDonutsTwo') and ('onut' in t or t.endswith('222242422')) or n in('MilosDunkinCup','MilosPlate'): PARTS.append((n,i,t,T,u));continue
    if (n,t) in LESS and len(T)>LESS[n,t]: T,u,_=slim(T,u,LESS[n,t])
    if t=='graffitiskate40' and not n.endswith('Exterior'): continue              # (hung across the side door: his own board, over it)
    if t in('graffitiskate41','graffitiskate42'):           # a poster stands a hair off its wall, whole, and takes its light in many places
        T,u=fine(T,u,.35);c_=np.cross(T[0,1]-T[0,0],T[0,2]-T[0,0]);T=T+c_/np.linalg.norm(c_)*.03
    out=n=='MilosDunkinDonutsExterior';size=np.linalg.norm(np.ptp(T.reshape(-1,3),axis=0));big=n=='MilosDunkinDonuts' or (size>.9 and len(T)<700 and n!='MilosDunkinLights')
    emit('out' if out else 'in' if big else 'fit',t,T,u,0 if out or big or n=='MilosDunkinLights' or len(T)>600 else 1.3)
    WHAT.append(('shell' if n in('MilosDunkinDonuts','MilosDunkinDonutsExterior','MilosDonutBathroom','MilosDonutMirror') else 'stuff',n,t,T))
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
TABLE=.90;STOVE=float(next(z_ for z_ in [np.percentile(kit('stove')[0][:,:,2][(kit('stove')[0][:,:,1]<.15).all(1)],99.7)]))
def leaf_in(x,y,RM):
    # the doors to the toilets stand open against the wall
    X=M(W(x,y,0))@turn(math.degrees(math.atan2(RM[1,0],RM[0,0]))+82);box('fit',(0,-.02,.02),(1.12,.02,2.18),'SEAT2',X,skip='',hard=False);box('fit',(1.0,-.05,.98),(1.05,.05,1.1),'CHROME',X,skip='',hard=False);solid((0,-.02,.02),(1.12,.02,2.18),X);solid((0,-.02,.02),(1.12,.02,2.18),X,BLOCK)
def steel(n,at,deg):
    q=[]
    for t,b,T,u in lent(n): T=turned(T,deg,at);emit('fit',t,T,u,1.3);q.append(T.reshape(-1,3))
    q=np.concatenate(q);both((q[:,0].min(),q[:,1].min(),0),(q[:,0].max(),q[:,1].max(),TABLE))
def stall(x,y,RM):
    # a cubicle's door, a little open, on its hinge
    X=M(W(x,y,0))@turn(math.degrees(math.atan2(RM[1,0],RM[0,0]))+24);box('fit',(0,-.014,.16),(.82,.014,1.85),'ORANGE',X,skip='',hard=False);box('fit',(.72,-.03,.95),(.76,.03,1.05),'CHROME',X,skip='',hard=False);solid((0,-.02,.16),(.82,.02,1.85),X);solid((0,-.02,.16),(.82,.02,1.85),X,BLOCK)
n_={}
for n,RM,t in places():
    c=n_[n]=n_.get(n,-1)+1;x,y,z_=t;a=look(RM)
    if n=='chair': stand('chair',(x,y,0),a,swap={k:('SEAT' if c%2 else 'SEAT2') for k in np.unique(KZ['chair_t']) if sum(CELL and json.load(open(S+'colours.json')).get(k,(0,0,0)))>600})
    elif n=='chair2': stand('stool',(x,y,0),a)
    elif n=='till': stand('till',(x,y,.95),a+180,hard=False)
    elif n=='toilet': stand('toilet',(x,y,0),a)
    elif n=='counter': steel('bs_bm_ff_table1' if c%2 else 'bs_bm_ff_table02',(x,y,0),a)
    elif n in('coffee1','coffee2'): stand(n,(x-(.12 if n=='coffee2' else -.12),y,TABLE),a,hard=False)
    elif n=='cooker': stand('stove',(x,y,0),a)
    elif n=='pan': lay('pan',(-.66 if c==0 else -1.12,-16.42 if c==0 else -16.62,STOVE),a,kind='pan')
    elif n=='door': leaf_in(x,y,RM)
    elif n=='stall': stall(x,y,RM)
    elif n=='?1': stand('napkins',(x,y,.95),0,hard=False)
    elif n=='donut1': lay(('donut_sugar','donut_choc')[(c//3)%2],(x,y,z_),c*37)
    elif n=='donut2': lay(('donut_choc','donut_jam','donut_sugar')[(c//3)%3],(x,y,z_),c*53)
    elif n=='bag': KEPT.setdefault('bag',[]).append((x,y,.98))
    elif n=='fridge': stand(('fridge1','fridge2')[c%2],(x,y,0),a,k=.92)
# ---- the files
def boards(zone,cell,lo,hi): box(zone,W(*lo),W(*hi),cell,hard=False)
# its doors: two leaves at the front, one at the side, glass in dark frames (Dn.cs hangs them)
def leaf(zone,a,b,at,ax,z1=2.24,t=.05):
    w=lambda p,q,z0,z2,c,d=t/2: box(zone,W(*((p,at-d,z0) if ax=='x' else (at-d,p,z0))),W(*((q,at+d,z2) if ax=='x' else (at+d,q,z2))),c,skip='',hard=False)
    w(a,a+.07,.02,z1,'DARK');w(b-.07,b,.02,z1,'DARK');w(a+.07,b-.07,.02,.24,'DARK');w(a+.07,b-.07,z1-.09,z1,'DARK');w(a+.07,b-.07,.98,1.05,'DARK')
    for s_ in(-1,1): w(*((a+.16,b-.16)),1.0,1.03,'CHROME',d=.06) if s_>0 else None
    for z0,z2 in((.24,.98),(1.05,z1-.09)): p=[(a+.07,z0),(b-.07,z0),(b-.07,z2),(a+.07,z2)];quad(zone,'clear',[W(*((x,at,z) if ax=='x' else (at,x,z))) for x,z in p],[(0,0),(1,0),(1,1),(0,1)])
leaf('door_a',1.77,3.015,-.03,'x');leaf('door_b',3.025,4.27,-.03,'x');leaf('door_c',-9.38,-8.22,7.46,'y')
# ---- what is solid. The walls: where anything stands, height by height, on a grid of 5 cm, put together to as few blocks as may be
def dots(T,s=.03):
    c=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);a=np.linalg.norm(c,axis=1)/2;n=np.maximum(3,np.ceil(a/s**2*1.6)).astype(int);i=np.repeat(np.arange(len(T)),n);r=np.random.default_rng(3).random((len(i),2));m=r.sum(1)>1;r[m]=1-r[m];return T[i,0]+(T[i,1]-T[i,0])*r[:,:1]+(T[i,2]-T[i,0])*r[:,1:]
GX,GY,CS=-7.4,-24.0,.05;NX,NY=340,520
def rects(g):
    g=g.copy();o=[]
    for j in range(g.shape[1]):
        i=0
        while i<g.shape[0]:
            if not g[i,j]: i+=1;continue
            k=i
            while k<g.shape[0] and g[k,j]: k+=1
            l=j+1
            while l<g.shape[1] and g[i:k,l].all(): l+=1
            g[i:k,j:l]=False;o.append((GX+i*CS,GY+j*CS,GX+k*CS,GY+l*CS));i=k
    return o
Q=np.concatenate([dots(T[abs(c_[:,2])<.75*np.linalg.norm(c_,axis=1)]) for z_,n,t,T in WHAT if z_=='shell' and t not in('im_grass02','im_grass03') for c_ in [np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0])] if (abs(c_[:,2])<.75*np.linalg.norm(c_,axis=1)).any()]);n_s=0
for z0,z1 in((.06,.5),(.5,.84),(.84,1.5),(1.5,2.26),(2.28,3.56),(TOP+.02,5.4),(5.4,6.8)):
    q=Q[(Q[:,2]>z0+.03)&(Q[:,2]<z1-.03)];g=np.zeros((NX,NY),int);np.add.at(g,(((q[:,0]-GX)/CS).astype(int).clip(0,NX-1),((q[:,1]-GY)/CS).astype(int).clip(0,NY-1)),1)
    for a,b,c,d in rects(g>1): both((a,b,0 if z0<.1 else z0),(c,d,z1));n_s+=1
# the tower is filled up to its top, so that one stands on it
# the furniture: as high as it goes up from the floor without a gap, each height its own
Q=np.concatenate([dots(T) for z_,n,t,T in WHAT if z_=='stuff' and n in('MilosDonut_Deta','MilosDunkinDonuts-Kitchendeta')]);Q=Q[Q[:,2]<2.2];I=((Q[:,0]-GX)/CS).astype(int).clip(0,NX-1)*NY+((Q[:,1]-GY)/CS).astype(int).clip(0,NY-1);o=np.lexsort((Q[:,2],I));I,Z_=I[o],Q[o,2];H=np.zeros(NX*NY)
st=np.r_[0,np.nonzero(np.diff(I))[0]+1];en=np.r_[st[1:],len(I)]
for a,b in zip(st,en):
    z=np.r_[0,Z_[a:b]];k=np.nonzero(np.diff(z)>.62)[0];H[I[a]]=z[k[0]] if len(k) else z[-1]
H=H.reshape(NX,NY);KEY=np.round(H/.03).astype(int)
for h in np.unique(KEY[H>.1]):
    for a,b,c,d in rects(KEY==h):
        i0,i1,j0,j1=[round(v) for v in((a-GX)/CS,(c-GX)/CS,(b-GY)/CS,(d-GY)/CS)];top=float(H[i0:i1,j0:j1].max())
        for l,h_,_,_ in LOOSE:
            if h_[0]>a+.002 and l[0]<c-.002 and h_[1]>b+.002 and l[1]<d-.002 and l[2]<top<h_[2]+.3 and l[2]>.3: top=min(top,float(l[2])-.0005)
        both((a,b,0),(c,d,top));n_s+=1
# and under everything loose something that carries it exactly
TOPS=[(max(p[2] for p in s),min(p[0] for p in s),max(p[0] for p in s),min(p[1] for p in s),max(p[1] for p in s)) for s in SOLID];laid=0
for l,h,_,_ in LOOSE:
    x,y=((l+h)/2)[:2]-(OX,OY);hx,hy=(h-l)[:2]*.3
    if any(-.003<l[2]-z<.0008+.003 and a<=x-hx and x+hx<=b and c<=y-hy and y+hy<=d for z,a,b,c,d in TOPS): continue
    if any(m[1][2]>l[2]-.004 and m[1][2]<l[2]+.004 and m[0] is not l and (np.minimum(m[1],h)-np.maximum(m[0],l))[:2].min()>.02 for m in LOOSE): continue      # (it stands on another)
    solid(W(l[0],l[1],l[2]-.006),W(h[0],h[1],l[2]-.0004));laid+=1
print('P solid: blocks',n_s,'laid under things',laid,flush=True)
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
x0,y0,x1,y1=CELL['graffitiskate40'];quad('in','sign',[W(7.40,-6.25,2.38),W(7.40,-8.35,2.38),W(7.40,-8.35,3.43),W(7.40,-6.25,3.43)],rect((x0,y0,x1,y1)),.35)
# the screen by the door
box('fit',W(-4.25,-.2,1.42),W(-3.05,-.13,2.1),'DARK',skip='',hard=False);x0,y0,x1,y1=CELL['445donutmenu2l'];quad('in','goods',[W(-3.08,-.205,1.45),W(-4.22,-.205,1.45),W(-4.22,-.205,2.07),W(-3.08,-.205,2.07)],rect((x0,y0,x1,y1)))
# panes: each its own sheet
def pane(a,b,z0,z1,ax,at):
    n=max(1,round((b-a)/1.35))
    for i in range(n):
        p,q=a+(b-a)*i/n,a+(b-a)*(i+1)/n;c=[(p,z0),(q,z0),(q,z1),(p,z1)];quad('panes','glass',[W(x,at,z) if ax=='x' else W(at,x,z) for x,z in c],[(0,0),(1,0),(1,1),(0,1)])
pane(4.33,7.03,.06,2.27,'x',0);pane(-1.03,1.63,.06,2.27,'x',0);pane(-6.96,-1.14,.85,2.27,'y',-6.085);pane(-6.49,-.46,.85,2.27,'y',7.43);pane(-11.67,-10.91,.86,1.58,'y',8.3)
SCREENS=(('GLOWW',3.2),('GLOWO',(1.9,.95,.5)),('GLOWP',(1.8,.7,1.2)),('donutmenul',1.9),('donutmenu2l',1.9),('444donutmenu2l',1.9),('445donutmenu2l',1.9),('prop_base_white_full',3.2));CUT=('sign',)
SOFT=lambda z,k:.6 if z in('fit',) or z[0]=='i' and z[1].isdigit() else False
def LIGHTS():
    for x in(-2.87,.09,3.12,6.11):
        for y in(-2.25,-6.24,-10.24): lamp(f'l{x}{y}','AREA',W(x,y,3.4),70,(1,.93,.84),shape='RECTANGLE',size=.9,size_y=1.9)
    for x,y in((-2,-14.9),(2,-14.9),(6,-14.9),(-3.5,-20),(0,-20),(5.5,-20)): lamp(f'k{x}{y}','AREA',W(x,y,3.0),95,(1,.96,.92),shape='RECTANGLE',size=.9,size_y=1.9)
print('P dn',sum(len(f) for v,f,t in D.values()),'faces',{str(k):len(f) for k,(v,f,t) in D.items() if k[0][0]!='i' or k[0][1]=='n'},'loose',len(LOOSE),'on',tray+1,flush=True)
exec(open(R+'blender/ware_bake.py').read())
