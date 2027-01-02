# The mall, part by part: the open middle (mid) and eleven shops, each in its own pictures (mall_atlas.py), what it lacked put in (mall_fill.py), its light worked out (ware_bake.py).
#   MALL=<key> blender.sh -b --factory-startup --python mall.py -- samples [picture x y z tx ty tz]...
# -> source/mall/build/Models/ml_<key>.fbx, _loose, _solid. The mall's own axes, the middle of its yard the origin: x across, y to the back, z up, the ground floor at 0.
import bpy,math,json,sys,random,os,time
import numpy as np
from mathutils import Matrix,Vector
R='/root/projects/axe-native/';sys.path.insert(0,R+'blender');S=R+'source/mall/';G=S+'build/';KEY=os.environ['MALL'];KIND=json.load(open(G+KEY+'.json'));CELL={k:v.get('at') for k,v in KIND.items()};PAGE={k:v['page'] for k,v in KIND.items()};SIGN=CELL;A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);rnd=random.Random(5)
import mall_read as MR
from mall_fill import *
NAME='ml_'+KEY;T_='../../../../unity/Assets/Game/Textures/';FILE=dict(glass=T_+'ware_glass.png',clear=T_+'ware_glass.png',window=T_+'ware_glass.png');FILE.update({v['page']:'mlt_'+v['page'][2:]+'.jpg' for v in KIND.values() if v['kind']=='own'});MID=KEY=='mid'
os.makedirs(G+'Models',exist_ok=True);exec(open(R+'blender/kit.py').read());exec(open(R+'blender/mall_emit.py').read())
SIZE=int(os.environ.get('PIC_SIZE',2048));SPP2=int(os.environ.get('PIC_SPP',64));PIC=('in','out');O_=np.array([0.,63.,0.]);W=lambda x,y,z:(x-O_[0],y-O_[1],z)
def both(lo,hi): lo,hi=W(*lo),W(*hi);solid(lo,hi);block(lo,hi)
SHOW=[]      # what light is hung under: the visible ceilings
LOOSE=[];LOW={'foot':'shoe','moon':'phone'}
BAG=('milos_d_bag01','milos_d_bag02','milos_d_bag03','milos_d_bag04');FREE=dict(MilosPhoneProp='phone',**{f'MilosFootlockershoe{i}':'shoe' for i in(1,2,3,4)},**{b:'purse' for b in BAG})
SOFAS=('ss_v_biopalette9','te214512','gz_v_sofa')   # (cushions: round, so lit by their corners)
seen_={};n_=0;VIS=[]
STREET=bool(os.environ.get('STREET'))
if STREET: exec(open(R+'blender/street_shop.py').read())
own=lambda s:s in('MilosMallYMAP','MallProps') if MID else True
for s,n,k,tx,b,T,u in MR.pieces(only=None if MID else PART[KEY]):
    if not own(s) or n=='MilosMallDoor' and T[:,:,1].min()<50: continue
    t=tx[0].lower()
    if t.startswith(GONE) or KEY=='gm' and t=='red' and n=='miloshmmalldeta3': continue      # (the old name in raised letters)
    for lo,hi in OLD.get(KEY,()):
        c=T.mean(1);i=((c>lo)&(c<hi)).all(1)
        if i.sum()>20: T,u=T[~i],u[~i]
    if STREET:
        i=stripped(T)
        if n in FREE and i.any(): i[:]=True
        T,u=T[~i],u[~i]
    if not len(T): continue
    if n in FREE:
        if k==0: n_=seen_[n]=seen_.get(n,0)+1;LOOSE.append([None,None,FREE[n],[]])
        LOOSE[-1][3].append((t,T,u));continue
    a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1)/2;VIS.append((n,t,T))
    big=a.sum()>3 and a.mean()>.02 and t not in SOFAS
    if MID and n=='MilosMallDoor': continue      # (leaves of our own, mall_rooms.py)
    if MID: T,u=visible(T,u)
    if t=='rsn_os_escalator_001':
        for j,i in enumerate((T[:,:,0].mean(1)<.14,T[:,:,0].mean(1)>=.14)): emit(f'stairs_{0 if T[:,:,1].min()<60 else 1}_{j}',t,T[i],u[i])
        continue
    emit('out' if MID and big else 'in' if big else 'fit',t,T,u,0 if big or len(T)>600 else 1.2)
for g in LOOSE: q=np.concatenate([x[1].reshape(-1,3) for x in g[3]]);g[0],g[1]=q.min(0),q.max(0)
print('P loose that came with it',len(LOOSE),{k:sum(g[2]==k for g in LOOSE) for k in{g[2] for g in LOOSE}},flush=True)
# ---- what is solid: the mall's own shape for feet and shots, both sides of it
Z=np.load(S+'solid.npz')[KEY if not MID else 'mall'].astype(float)
if MID:
    # the moving stairs are a slope to walk on, not steps
    on=(abs(Z[:,:,0])<1.62).all(1)&(((Z[:,:,1]>52.3)&(Z[:,:,1]<62.4))|((Z[:,:,1]>70.3)&(Z[:,:,1]<80.6))).all(1)&(Z[:,:,2]>-.05).all(1)&(Z[:,:,2].max(1)<5.75);c=np.cross(Z[:,1]-Z[:,0],Z[:,2]-Z[:,0]);tread=on&((abs(c[:,2])>.5*np.linalg.norm(c,axis=1))|(np.ptp(Z[:,:,2],axis=1)<.45));print('P steps taken off the stairs',tread.sum(),flush=True);Z=Z[~tread]
if STREET: Z=np.concatenate([Z[~stripped(Z)],front()])
def tri(T):
    """both sides of it, the far side 2 mm behind: two faces on the same corners would count as one"""
    P=T-O_;n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);l=np.linalg.norm(n,axis=1);k=l>1e-9;P,n=P[k],n[k]/l[k,None]
    for L in(SOLID,BLOCK): L+=[[tuple(p) for p in q] for q in P.tolist()]+[[tuple(p) for p in q] for q in (P-n[:,None]*.002)[:,::-1].tolist()]
tri(Z);HIT=tree(np.concatenate([Z]+([t for n,_,t in VIS if 'Exterior'==n[-8:]] if MID else [])))
def ground(x,y,z): h=HIT.ray_cast(Vector((x,y,z+.45)),Vector((0,0,-1)),1.4);return h[0].z if h[0] else z
# ---- what it lacked
KZ=np.load(R+'source/donut/kit.npz');kit=lambda n:(KZ[n+'_T'].astype(float),KZ[n+'_u'].astype(float),KZ[n+'_t'])
def turned(T,deg,at,k=1): c,s=math.cos(math.radians(deg)),math.sin(math.radians(deg));return T@np.array([[c,s,0],[-s,c,0],[0,0,1]])*k+np.array(at,float)
def stand(n,at,deg,k=1,hard=True,swap={}):
    T,u,t=kit(n);T=turned(T,deg,at,k);[emit('fit',swap.get(str(x),str(x)),T[t==x],u[t==x]) for x in np.unique(t)]
    if hard: q=T.reshape(-1,3);both(q.min(0),q.max(0))
def bx(lo,hi,cell,at,deg,loose=None,top=None,r=0):
    """a box in a thing's own axes"""
    P=corners(lo,hi);T=[];c={}
    for f,p in P.items():
        q=turned(np.array(p,float),deg,at);[c.setdefault((top or {}).get(f,cell),[[],[]])[i].extend(v) for i,v in enumerate(([q[[0,1,2]],q[[0,2,3]]],[np.array([(0,1),(1,1),(1,0)],float),np.array([(0,1),(1,0),(0,0)],float)]))]
    L=[(t,np.array(a),np.array(b)) for t,(a,b) in c.items()]
    if loose is None: [emit('fit',*x) for x in L]
    return L
def pot(prof,cell,at,n=10,loose=False,cap=None):
    C=[(math.cos(2*math.pi*i/n),math.sin(2*math.pi*i/n)) for i in range(n)];T=[];U=[];zs=[z for r,z in prof];lo,hi=min(zs),max(zs)
    for (r0,z0),(r1,z1) in zip(prof,prof[1:]):
        for i in range(n):
            (a,b),(c,d)=C[i],C[(i+1)%n];q=np.array([(a*r0,b*r0,z0),(c*r0,d*r0,z0),(c*r1,d*r1,z1),(a*r1,b*r1,z1)])+np.array(at);v=lambda z:1-(z-lo)/(hi-lo+1e-9);w=np.array([(i/n,v(z0)),((i+1)/n,v(z0)),((i+1)/n,v(z1)),(i/n,v(z1))]);T+=[q[[0,1,2]],q[[0,2,3]]];U+=[w[[0,1,2]],w[[0,2,3]]]
    L=[(cell,np.array(T),np.array(U))]
    if not loose: [emit('fit',*x) for x in L]
    return L
def thing(kind,parts): q=np.concatenate([p[1].reshape(-1,3) for p in parts]);LOOSE.append([q.min(0),q.max(0),kind,parts])
MARK={'bags':'starbucks-3','ape':'xj_v_bsbox01','sfc':'RED','dip':'PINK'}.get(KEY,'WHITE');MARK=MARK if MARK in KIND else 'WHITE';BOXART='footlocker21' if 'footlocker21' in KIND else 'RED'
cnt={}
def fill(n,x,y,z,a,c):
    if n=='chair': stand('chair',(x,y,ground(x,y,z)),a,swap={k:('SEAT' if KEY in('ape','sfc','dip') else 'SEAT2') for k in np.unique(KZ['chair_t']) if sum(MK.get(k,(0,0,0)))>600})
    elif n in('till','till2','napkins'): stand(n.strip('2'),(x,y,top(x,y,z)),a+(180 if n=='till' else 0),hard=False)
    elif n in('coffee1','coffee2'): stand(n,(x,y,top(x,y,z)),a,hard=False)
    elif n in('urinal','toilet','booth'): stand(n,(x,y,ground(x,y,z)),a)
    elif n in('stove','fridge1','fridge2'): stand(n,(x,y,ground(x,y,z)),a,k=.95)
    elif n in('tree','bush','plant'):
        g=z if MID else ground(x,y,z);T,u,t=kit('plant'+'123'[c%3]);h=np.ptp(T[:,:,2]);big={'tree':4.6,'bush':2.1}.get(n,1.5);k=big/h;T=turned(T,c*77,(x,y,g+(.28 if n=='plant' else -.33*big)),k);[emit('fit',str(q),T[t==q],u[t==q]) for q in np.unique(t)]
        if n=='plant': pot([(.15,0),(.2,.34),(.17,.34),(.16,.28)],'WHITE',(x,y,g));both((x-.17,y-.17,g),(x+.17,y+.17,g+.36))
    elif n=='bench':
        g=ground(x,y,z)
        for i in range(4): bx((-.9,-.24+i*.125,.42),(.9,-.14+i*.125,.46),'WOODY',(x,y,g),a)
        for i in range(3): bx((-.9,.26+i*.03,.56+i*.13),(.9,.29+i*.03,.66+i*.13),'WOODY',(x,y,g),a)
        for s in(-.75,.75): bx((s-.03,-.24,0),(s+.03,.30,.42),'DARK',(x,y,g),a);bx((s-.03,.28,.42),(s+.03,.34,.9),'DARK',(x,y,g),a)
        q=turned(np.array([(-.9,-.26,0),(.9,.3,.46)],float),a,(x,y,g));both(q.min(0),q.max(0))
    elif n=='bin': g=ground(x,y,z);pot([(.0,0),(.17,0),(.2,.62),(.2,.68),(.12,.72),(0,.72)],'DARK',(x,y,g),12);both((x-.18,y-.18,g),(x+.18,y+.18,g+.72))
    elif n=='cabinet': g=ground(x,y,z);bx((-.29,-.3,.0),(.29,.3,1.02),'STEEL',(x,y,g),a);bx((-.27,-.315,.1),(.27,-.3,.94),'SEAT2',(x,y,g),a);bx((-.30,-.32,1.02),(.30,.31,1.06),'CHROME',(x,y,g),a);q=turned(np.array([(-.3,-.32,0),(.3,.31,1.06)],float),a,(x,y,g));both(q.min(0),q.max(0))
    elif n=='counter': g=ground(x,y,z);bx((-1.22,-.34,.86),(1.22,.34,.9),'CHROME',(x,y,g),a);bx((-1.18,-.3,.28),(1.18,.3,.31),'STEEL',(x,y,g),a);[bx((i*1.17-.025,j*.29-.025,0),(i*1.17+.025,j*.29+.025,.86),'STEEL',(x,y,g),a) for i in(-1,0,1) for j in(-1,1)];q=turned(np.array([(-1.22,-.34,0),(1.22,.34,.9)],float),a,(x,y,g));both(q.min(0),q.max(0))
    elif n=='pouf': g=ground(x,y,z);pot([(0,0),(.28,0),(.31,.06),(.31,.34),(.27,.4),(0,.42)],'CREAM',(x,y,g),14);both((x-.28,y-.28,g),(x+.28,y+.28,g+.42))
    elif n=='carton': g=ground(x,y,z);bx((-.24,-.19,0),(.24,.19,.34),'CARTON',(x,y,g),a+c*9);both((x-.24,y-.2,g),(x+.24,y+.2,g+.34))
    elif n=='leaf': g=ground(x,y,z-1.1);bx((0,-.02,.02),(.96,.02,2.1),'SEAT2',(x,y,g),a+80);bx((.84,-.05,1.0),(.9,.05,1.04),'CHROME',(x,y,g),a+80);q=turned(np.array([(0,-.03,0),(.96,.03,2.1)],float),a+80,(x,y,g));both(q.min(0),q.max(0))
    elif n=='shoebox': thing('box',bx((-.17,-.11,0),(.17,.11,.12),'RED',(x,y,top(x,y,z)),a,1,{'-y':BOXART,'+y':BOXART,'+z':'WHITE'}))
    elif n=='tray': thing('tray',bx((-.20,-.14,0),(.20,.14,.025),'SEAT2',(x,y,top(x,y,z)),a,1,{'+z':'BROWN'}))
    elif n=='bag': thing('pack',bx((-.09,-.06,0),(.09,.06,.24),'CREAM',(x,y,top(x,y,z)),a,1,{'-y':MARK,'+y':MARK}))
    elif n in('cup','drink'): thing('tub',pot([(0,0),(.03,0),(.04,.12),(.043,.12),(.043,.135),(0,.138)],'WHITE' if KEY!='bags' else 'GREEN',(x,y,top(x,y,z)),10,True))
    elif n in('bottle','bottle2'): thing('jar',pot([(0,0),(.032,0),(.032,.10),(.012,.12),(.012,.15),(0,.15)],('GOLD','PINK','CREAM')[c%3] if n=='bottle' else 'INK',(x,y,top(x,y,z)),10,True))
def top(x,y,z):
    """the top it stands on, of what is seen"""
    h=SEEN.ray_cast(Vector((x,y,z+.14)),Vector((0,0,-1)),.6);return (h[0].z if h[0] else z)+.0006
SEEN=tree(np.concatenate([t for n,_,t in VIS]+[x[1] for g in LOOSE for x in g[3]]));MK=json.load(open(R+'source/donut/colours.json'))
for s,n,RM,t,_ in MR.places(False):
    if (s=='MallProps')!=MID or not MID and s!=PART[KEY] or n not in FILL: continue
    k=FILL[n];c=cnt[k]=cnt.get(k,-1)+1;d=RM@np.array((0,-1,0));fill(k,*map(float,t),math.degrees(math.atan2(d[1],d[0]))+90,c)
print('P put in',cnt,flush=True)
exec(open(R+'blender/mall_rooms.py').read())
for text,cell,f,at,deg,size in NEW.get(KEY,()): print('P name',text,round(letters('names',text,cell,at,deg,size,FONT(f),.05),2),flush=True)
# (Starbags was lit before its goods were put clear: as long as it is not lit again they stay where they are)
ASLIT=KEY=='bags' and os.environ.get('ONLY')=='solid'
# ---- the loose things: on trays of at most 14, each on something that carries it
def inside(S3,lo,hi):
    """the corners of what of these faces lies in the box"""
    cut=[]
    for t in S3[((S3.min(1)<hi-.002)&(S3.max(1)>lo+.002)).all(1)]:
        P=list(t)
        for ax in range(3):
            for s,w in((1,hi[ax]-.002),(-1,-lo[ax]-.002)):
                Q=[]
                for a,b in zip(P,P[1:]+P[:1]):
                    da,db=s*a[ax]-w,s*b[ax]-w
                    if da<=0: Q.append(a)
                    if da*db<0: Q.append(a+(b-a)*(da/(da-db)))
                P=Q
                if not P: break
            if not P: break
        cut+=P
    return np.array(cut).reshape(-1,3)
def clear(g):
    """out of what it reaches into, the shortest way: up onto it (12 cm at most), or aside (20 cm)"""
    lo,hi=g[0].copy(),g[1].copy();gone=np.zeros(3);S3=STOPS[((STOPS.min(1)<hi+.25)&(STOPS.max(1)>lo-.25)).all(1)]
    for _ in range(6):
        C=inside(S3,lo,hi)
        if not len(C): return gone,True
        up=inside(S3,lo,hi+(0,0,.15))[:,2].max()-lo[2];way=([(up,(0,0,1.))] if up<.12 else [])+[x for a in(0,1) for x in((C[:,a].max()-lo[a],tuple(float(i==a) for i in range(3))),(hi[a]-C[:,a].min(),tuple(-float(i==a) for i in range(3))))]
        d,w=min(way,key=lambda x:x[0]);m=np.array(w)*(d+.001);lo+=m;hi+=m;gone+=m
    return gone,False
STOPS=np.array([q for q in SOLID if len(q)==3],float) if any(len(q)==3 for q in SOLID) else np.zeros((0,3,3));STOPS=STOPS+O_
for g in LOOSE[:]:
    if g[2]=='phone' or ASLIT: continue      # (ASLIT: a shop that was lit before this was here keeps its goods where they are)
    m,ok=clear(g);q=(g[0]+g[1])/2+m;low=g[0][2]+m[2]
    if ok and abs(m[:2]).max()>.03: h=SEEN.ray_cast(Vector((q[0],q[1],low+.01)),Vector((0,0,-1)),.06)[0];ok=h is not None      # (aside, it has to lie on something still)
    if not ok or abs(m).max()>.2:
        print('P left out, no room for it',g[2],g[0].round(2),m.round(3),flush=True);LOOSE[:]=[x for x in LOOSE if x is not g or g[2] not in('box','pack','tray','tub','jar')];continue
    if abs(m).max()>0: g[0],g[1]=g[0]+m,g[1]+m;g[3]=[(t,T+m,u) for t,T,u in g[3]];print('P put clear',g[2],g[0].round(2),m.round(3),flush=True)
LOOSE.sort(key=lambda g:(round(g[0][2]/.18),round(g[0][1]/.9),round(g[0][0]/.9)));tray=-1;last=None;many=0
for k,g in enumerate(LOOSE):
    key=(round(g[0][2]/.18),round(g[0][1]/.9),round(g[0][0]/.9))
    if key!=last or many==14: tray+=1;last=key;many=0
    many+=1;l,h=g[0],g[1]
    for t,T,u in g[3]: emit(f'i{k:03}_{tray:02}_{g[2]}',t,T,u)
    if not any(x is not g and x[1][2]>l[2]-.004 and x[1][2]<l[2]+.004 and (np.minimum(x[1],h)-np.maximum(x[0],l))[:2].min()>.02 for x in LOOSE): _i=(h-l)*globals().get('LIP',0);solid(W(l[0]+_i[0],l[1]+_i[1],l[2]-.008),W(h[0]-_i[0],h[1]-_i[1],l[2]-.0005))
# what stays where it is though something unseen goes through it (a phone's desk, a shelf through a purse, the table tops of a shop that was lit before
# things were put clear): those faces go, it lies on a plate of its own, and walk() puts the table back as high as it is seen
def axes(g):
    P=np.concatenate([T.reshape(-1,3) for _,T,_ in g[3]]);c=(P.min(0)+P.max(0))/2
    if g[2]=='phone': _,_,a=np.linalg.svd(P-P.mean(0),full_matrices=False);a=np.stack([a[1],a[0],a[2] if a[2][2]<0 else -a[2]])
    else: a=np.eye(3)
    q=(P-c)@a.T;return c-O_,a,q.min(0),q.max(0)
_t=[s for s in SOLID if len(s)==3];_T=np.array(_t,float).reshape(-1,3,3);_go=np.zeros(len(_t),bool)
for g in LOOSE:
    if g[2] not in('phone','purse') and not ASLIT: continue
    c,a,l,h=axes(g);r=np.linalg.norm(h-l)/2
    for j in np.where(((_T.min(1)<c+r)&(_T.max(1)>c-r)).all(1)&~_go)[0]:
        if max(np.linalg.norm(_T[j]-np.roll(_T[j],1,0),axis=1))<5.5 and len(inside(((_T[j]-c)@a.T)[None],l-.0015,h+.0015)): _go[j]=True
if _go.any(): _n=iter(_go.tolist());SOLID[:]=[s for s in SOLID if len(s)!=3 or not next(_n)];print('P unseen faces through what is for sale, gone:',int(_go.sum()),flush=True)
# a phone leans on its stand, and nothing of that is solid: a plate at its back, just as it leans
for g in LOOSE:
    if g[2]!='phone': continue
    c,a,l,h=axes(g);X=Matrix.Identity(4)
    for k in range(3): X[k][0],X[k][1],X[k][2],X[k][3]=a[0][k],a[1][k],a[2][k],c[k]
    solid((l[0]+.002,l[1]+.002,h[2]+.0006),(h[0]-.002,h[1]-.002,h[2]+.0086),X)
if not MID:
    import re
    exec(open(R+'blender/mall_walk.py').read());_r=re.search(r'R\("'+KEY+r'",(.*)\)',open(R+'blender/mall_staff.txt').read())[1].replace('f','');_n=[x.strip() for x in _r.split('P(')[0].split(',')]
    walk(5.64 if KEY in('ape','dip','sfc','bags') else 0.,[d[1:5] for d in DOORS if d[0]==KEY],[t for n,_,t in VIS if 'DoorFrame' not in str(n)],[(float(x),float(y),float(_n[-3]),float(_n[-2])) for x,y in re.findall(r'P\(([-\d.]+), ([-\d.]+)\)',_r)])
CUT=('sign',);SOFT=lambda z,k:1.0 if z=='fit' or z[0]=='i' and z[1].isdigit() else False
print('P',NAME,sum(len(f) for v,f,t in D.values()),'faces',{str(k):len(f) for k,(v,f,t) in D.items() if k[0][0]!='i' or k[0][1]=='n'},'loose',len(LOOSE),'on',tray+1,'solid',len(SOLID),flush=True)
_b=open(R+'blender/ware_bake.py').read()
if os.environ.get('ONLY')=='solid':      # its light and looks are done: just what is solid in it
    bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;exec(_b[_b.index('def fbx('):_b.index('parts=[];things')]);exec(_b[_b.index('def shapes('):_b.index('for x in parts+so')]);print('P done solids',flush=True);sys.exit()
exec(_b)
