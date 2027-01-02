# A shop of the old mall behind a straight front in the high street (mall.py reads this in when STREET is set): turned square to the street, its old
# front wall goes, and its floor, its ceiling and its two side walls run on, in their own pictures, to where the new front stands.
# X: to the right as one looks in from the street, Y: inwards; both from the middle of its old doorway
DEEP=1.15;LEAF=1.76;SHOW_=1.9   # how deep the old shop windows were: what stood in them goes with them
ST={'foot':(1,.0,None),'gm':(26.5,0,(-8.9,24.5)),'ice':(0,0,None),'dyor':(0,0,None),'sat':(89.5,0,None),'moon':(89.5,0,None),'nail':(89.5,0,None),'dip':(0,0,(-10.3,2.7)),'sfc':(0,0,(-10.6,6.9)),'bags':(0,0,None),'ape':(89.5,0,None)}[KEY]
_d=next(d for d in DOORS if d[0]==KEY);_at=np.array(_d[1:3]);FL=_d[5];_mid=dict(foot=(-35,80),gm=(35,88),ice=(37,36),dyor=(11,106),sat=(-11,106),moon=(-30,36),nail=(-30,18),dip=(-39,38),sfc=(-36,80),bags=(11,108),ape=(39,33))[KEY]
_n=np.array((-math.sin(math.radians(_d[3])),math.cos(math.radians(_d[3]))));_n=_n if _n@(np.array(_mid)-_at)>0 else -_n
def frame(a):
    o=[]
    for q in range(4): t=math.radians(a+90*q);u=np.array((math.cos(t),math.sin(t)));o.append((np.array((-u[1],u[0]))@_n,a+90*q,u,np.array((-u[1],u[0]))))
    return max(o,key=lambda z:z[0])[1:]
# (its walls stand on whole degrees of the mall's own axes, or half a degree off)
def squared():
    L=[];w=[]
    for s,n,k,tx,b,T,u in MR.pieces(only=PART[KEY]):
        N=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);A=np.linalg.norm(N,axis=1)/2;ok=(A>2)&(abs(N[:,2])<.1*A);L+=(np.degrees(np.arctan2(N[ok,1],N[ok,0]))%90).tolist();w+=A[ok].tolist()
    L,w=np.array(L),np.array(w);best=max(np.arange(0,90,.1),key=lambda a:w[(abs((L-a+45)%90-45)<.4)].sum()+1e-3*w[(abs((L-a+45)%90-45)<.1)].sum())
    return float(best) if KEY!='gm' else float(max(np.arange(20,32,.1),key=lambda a:w[(abs((L-a+45)%90-45)<.4)].sum()))
TURN,U_,W_=frame(squared())
XY=lambda P:np.stack([(np.asarray(P)[...,:2]-_at)@U_,(np.asarray(P)[...,:2]-_at)@W_],-1)
AT=lambda X,Y,z:np.array((*(_at+U_*X+W_*Y),z))
REF={}
# what else of the old windows goes: plinths, partitions (x0, x1, and up to which Y)
CUTS=dict(dyor=[(5.4,9.6,-1.7),(-4.7,-1.75,3.1)],foot=[(4.0,6.33,-2.85)],gm=[(14.6,18.5,6.5)]).get(KEY,[])
# where the floor was theirs too: x0, x1, y0, y1
# walls that were missing: x0, x1, y
CLOSE=dict(gm=[(-12.2,-4.3,21.85)]).get(KEY,[])
PATCH=dict(dyor=[(-4.3,-1.75,1.0,3.3)]).get(KEY,[])
def _look():
    """its floor, ceiling and walls: the pictures they have, how those lie, and where the floor ends to the front"""
    F={};lo,hi=99,-99;fr={}
    for s,n,k,tx,b,T,u in MR.pieces(only=PART[KEY]):
        t=tx[0].lower()
        if t.startswith(GONE) or t not in KIND: continue
        N=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);A=np.linalg.norm(N,axis=1)/2;n_=N/np.maximum(2*A,1e-9)[:,None];z=T[:,:,2].mean(1)-FL
        for kind,m in(('floor',(n_[:,2]>.95)&(abs(z)<.12)),('ceiling',(n_[:,2]<-.95)&(z>3.6)),('wall',(abs(n_[:,2])<.1)&(z>1.)&(np.ptp(T[:,:,2],axis=1)>1.5))):
            m=m&(A>.02)
            if m.any(): e=F.setdefault(kind,{}).setdefault(t,[]);e+=[(float(a),T[i],u[i]) for a,i in zip(A[m],np.where(m)[0])]
    for t,e in F['floor'].items():
        for a,T,u in e:
            q=XY(T)
            for x in np.arange(math.ceil(q[:,0].min()/.1)*.1,q[:,0].max()+1e-6,.1):
                y=[q[i,1]+(q[j,1]-q[i,1])*(x-q[i,0])/(q[j,0]-q[i,0]) for i,j in((0,1),(1,2),(2,0)) if (q[i,0]-x)*(q[j,0]-x)<=0 and abs(q[i,0]-q[j,0])>1e-6]
                if y: k=round(x*10);fr[k]=min(fr.get(k,99),min(y))
    return F,fr
_F_,_FR=_look();_X=np.array(sorted(_FR))*.1;_Y=np.array([_FR[k] for k in sorted(_FR)]);_lim=ST[2] or (_X.min(),_X.max());LO,HI=float(max(_lim[0],_X.min())),float(min(_lim[1],_X.max()));_in=(_X>=LO-.01)&(_X<=HI+.01);_X,_Y=_X[_in],_Y[_in]
# (at the two edges a sliver of floor further back is all there is: the front runs on there as it ran beside it)
_med=np.array([np.median(_Y[max(0,i-12):i+13]) for i in range(len(_Y))]);_ok=abs(_Y-_med)<2.5;_X,_Y=_X[_ok],_Y[_ok]
def _on(x,i,j): k=(_Y[i]-_Y[j])/(_X[i]-_X[j]) if abs(_X[i]-_X[j])>.3 else 0;return _Y[i]+k*(x-_X[i])
_Y=np.concatenate([[_on(LO,0,min(10,len(_X)-1))],_Y,[_on(HI,-1,max(-11,-len(_X)))]]);_X=np.concatenate([[LO-.001],_X,[HI+.001]])
FY=lambda x:np.interp(x,_X,_Y)
Y0=float(_Y.min())-(.12 if np.ptp(_Y)>3 else DEEP+.25);LIMIT=ST[2] or (LO,HI);MIDX=(LIMIT[0]+LIMIT[1])/2
for kind,d in _F_.items():
    near=lambda e:[x for x in e if XY(x[1])[:,1].min()<FY(XY(x[1])[:,0].mean())+7];best=max(d,key=lambda t:sum(x[0] for x in near(d[t])));REF[kind]=(best,max(near(d[best]) or d[best],key=lambda x:x[0]))
CEIL=float(REF['ceiling'][1][1][:,2].mean());print('P front',KEY,'turned',round(TURN,1),'X',round(LO,2),round(HI,2),'its old front',round(float(_Y.min()),2),round(float(_Y.max()),2),'new',round(Y0,2),'ceiling',round(CEIL-FL,2),{k:v[0] for k,v in REF.items()},flush=True)
def stripped(T):
    """which faces belong to the old front wall"""
    q=XY(T);N=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);l=np.linalg.norm(N,axis=1);flat=abs(N[:,2])>.9*l;x=np.clip(q[:,:,0],LO,HI)
    low=flat&(abs(T[:,:,2]-FL)<.03).all(1)|flat&(T[:,:,2]>FL+3.6).all(1);cut=np.zeros(len(T),bool)
    for a,b,y in CUTS: cut|=((q[:,:,0]>a)&(q[:,:,0]<b)&(q[:,:,1]<y)).all(1)&~low
    return cut|(q[:,:,1]<FY(x)+(SHOW_ if np.ptp(_Y)>3 else .42)).all(1)&((q[:,:,0]>LO-.5)&(q[:,:,0]<HI+.5)).all(1)&~(flat&((abs(T[:,:,2]-FL)<.12).all(1)|(T[:,:,2]>FL+3.6).all(1)))
# where its own side walls begin, behind what went: the new ones run up to there
START={}
def _walls():
    for s,x in((1,LO),(-1,HI)):
        ys=np.arange(FY(x)-.5,FY(x)+9,.1);full=np.zeros(len(ys),bool)
        for _,n,k,tx,b,T,u in MR.pieces(only=PART[KEY]):
            if n in FREE or tx[0].lower().startswith(GONE): continue
            T=T[~stripped(T)];q=XY(T);N=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);l=np.linalg.norm(N,axis=1);side=abs(N[:,:2]@U_)>.9*np.maximum(l,1e-9)
            for t,z in zip(q[side&(abs(q[:,:,0]-x)<.6).all(1)],T[side&(abs(q[:,:,0]-x)<.6).all(1)][:,:,2]):
                if z.min()<FL+1.6<z.max(): full|=(ys>=t[:,1].min()-.02)&(ys<=t[:,1].max()+.02)
        run=[i for i in range(len(ys)-8) if full[i:i+8].all()];START[s]=float(ys[run[0]])+.4 if run else float(FY(x))+SHOW_
    print('P side walls start',{k:round(v,2) for k,v in START.items()},'front there',round(float(FY(LO)),2),round(float(FY(HI)),2),flush=True)
def affine(T,u,ax):
    """how a picture lies on a face: from two of its directions to the picture"""
    M=np.stack([T[:,ax[0]],T[:,ax[1]],np.ones(3)],1);return np.linalg.solve(M,u)
def lay(kind,P,zone='in'):
    """a face that goes on in the picture of the old floor, ceiling or wall; P against the clock as seen"""
    t,(a,T,u)=REF[kind];P=np.asarray(P,float);T3=P[[[0,1,2],[0,2,3]]] if len(P)==4 else P[None]
    if kind=='wall':
        # (along the wall, whichever way that one ran)
        d=T[:,:2]-T[0,:2];i=np.argmax(np.linalg.norm(d,axis=1));e=d[i]/np.linalg.norm(d[i]);s=np.stack([(T[:,:2]-T[0,:2])@e,T[:,2]],1);v=P[:,:2]-P[0,:2];j=np.argmax(np.linalg.norm(v,axis=1));g=v[j]/np.linalg.norm(v[j]);S_=np.stack([(T3[:,:,:2]-P[0,:2])@g,T3[:,:,2]],-1);M=affine(s,u,(0,1));uv=S_@M[:2]+M[2]
    else: M=affine(T,u,(0,1));uv=T3[:,:,:2]@M[:2]+M[2]
    emit(zone,t,T3,uv);VIS.append(('front',t,T3));return T3
_walls()
def front():
    """-> the faces that are solid"""
    S_=[];n=max(4,round((HI-LO)/.5));z=float(REF['floor'][1][1][:,2].mean());X=np.linspace(LO,HI,n+1)
    # (the first steps behind the window have a lower ceiling: over it are the rooms upstairs)
    lo_,y1=FL+3.3,Y0+1.6
    for a,b in zip(X,X[1:]):
        S_.append(lay('floor',[AT(a,Y0,z),AT(b,Y0,z),AT(b,FY(b)+.02,z),AT(a,FY(a)+.02,z)]));S_.append(lay('ceiling',[AT(b,Y0,lo_),AT(a,Y0,lo_),AT(a,y1,lo_),AT(b,y1,lo_)]))
        if max(FY(a),FY(b))>y1: S_.append(lay('ceiling',[AT(b,y1,CEIL),AT(a,y1,CEIL),AT(a,max(y1,FY(a)+.02),CEIL),AT(b,max(y1,FY(b)+.02),CEIL)]))
    for a,b,y,y_ in PATCH: S_.append(lay('floor',[AT(a,y,z),AT(b,y,z),AT(b,y_,z),AT(a,y_,z)]))
    for x,s in((LO,1),(HI,-1)):
        y=START[s];q=[AT(x,y,FL),AT(x,Y0,FL),AT(x,Y0,CEIL),AT(x,y,CEIL)];S_.append(lay('wall',q[::-1] if s>0 else q))
    q=[AT(HI,y1,lo_),AT(LO,y1,lo_),AT(LO,y1,CEIL),AT(HI,y1,CEIL)];S_.append(lay('wall',q))
    for a,b,y in CLOSE: S_.append(lay('wall',[AT(a,y,FL),AT(b,y,FL),AT(b,y,CEIL),AT(a,y,CEIL)]))
    return np.concatenate(S_)
# its own axes in the files: x to the right as one comes in, from the middle of the front, y inwards from the front, the floor at 0
def _own():
    m=Matrix.Identity(4);o=AT(MIDX,Y0,FL)-O_
    for r_,v in enumerate((U_,W_)): m[r_][0],m[r_][1],m[r_][3]=float(v[0]),float(v[1]),-float(v@o[:2])
    m[2][3]=-float(o[2]);return m
FRAME=None if 'PLAN' in os.environ else _own
_dx=AT(MIDX,Y0+DEEP+.045,FL);DOORS[:]=[(KEY,float(_dx[0]),float(_dx[1]),TURN,LEAF,FL) if d[0]==KEY else d for d in DOORS]
if os.environ.get('VIEWS'):      # to look at: from the street, and from the back of the shop to its front
    _b=max(6,min(16,float(max(XY(T)[:,1].max() for a,T,u in _F_['floor'][REF['floor'][0]]))-2))
    for a,b in(((MIDX,Y0-7.5,1.7),(MIDX,Y0+6,1.7)),((MIDX,Y0+_b,2.3),(MIDX,Y0,1.5))):
        for q in(a,b): v=AT(q[0],q[1],FL+q[2]);A.extend(str(float(x)) for x in(v[0],v[1]-63,v[2]))
