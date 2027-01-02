# The high street: eleven British buildings of their own times, one for each shop. blender.sh -b --factory-startup --python blender/street.py -- <samples> <picture> [x y z tx ty tz lens]...
import bpy,sys,os,math,numpy as np
from mathutils import Vector,Matrix
R='/root/projects/axe-native/';exec(open(R+'blender/street_parts.py').read())
A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);OUT=A[1];V=[[float(x) for x in A[2+i*7:9+i*7]] for i in range((len(A)-2)//7)];ONLY=os.environ.get('ONLY')
D=13.
def shell(w,z,m='stock'):
    """its back and its two sides, which the neighbours mostly hide"""
    poly(m,[(w,D,0),(0,D,0),(0,D,z),(w,D,z)]);poly(m,[(0,D,0),(0,0,0),(0,0,z),(0,D,z)]);poly(m,[(w,0,0),(w,D,0),(w,D,z),(w,0,z)])
def spread(w,n,side=.9): g=(w-2*side)/n;return[side+g*(i+.5) for i in range(n)]
# 1 a Georgian house of stock brick, about 1790: tall sashes with small panes under flat arches of red rubbed brick
def georgian(w,name,sign='navy',c='navy',font='serif'):
    z=3.9;top=11.6;X=spread(w,round(w/2.5),.5);H=[];shell(w,top)
    for x in X: H+=[(x-.55,x+.55,z+.95,z+3.05,0),(x-.55,x+.55,z+3.95,z+5.65,0),(x-.55,x+.55,z+6.35,z+7.35,0)] if 1 else []
    wall('stock',0,w,z-.35,top,H,deep=.12)
    for i,(a,b,p,q,_) in enumerate(H): flat_arch('red',a,b,q,.32);sill('stone',a,b,p);sash(a,b,p,q,3,2 if q-p>1.2 else 1,lit=i==4)
    band('stone',0,w,z+3.35,.16,.04);cornice('stone',0,w,top-.1,.34,.4,'dentil');parapet('stock','stone',0,w,top+.3,.75)
    mansard(0,w,.45,D,top+.4,2.2,.75);[dormer(x,top+.95,1.0,1.25,.62,.34,'white','flat',3,2) for x in X[::2] or X[:1]]
    for x in(.35,w-.35): chimney(x,4.2,top,top+4.4,'stock',.7,2.2,5)
    box('stock',0,.3,.3,D,top,top+2.75);box('stock',w-.3,w,.3,D,top,top+2.75);pipe(.22,z-.2,top);shopfront(.05,w-.05,c,name,sign,z,4,stall='panel',trim='gold',font=font)
# 2 Regency stucco, about 1825: painted render, a balcony of cast iron, pediments, balusters along the roof
def regency(w,name,sign='cream',c='black',font='serif',tint='cream'):
    z=4.;top=11.9;n=round(w/2.7)|1;X=spread(w,n,.7);shell(w,top,'render');H=[]
    for x in X: H+=[(x-.6,x+.6,z+.28,z+3.0,0),(x-.52,x+.52,z+4.2,z+6.1,0),(x-.48,x+.48,z+6.75,z+7.5,0)]
    wall('render:'+tint,0,w,z-.35,top,H,deep=.14)
    for i,(a,b,p,q,_) in enumerate(H):
        k=i%3;sash(a,b,p,q,2 if k else 3,(3,2,1)[k],lit=i in(3,10))
        if k==0: architrave('stucco',a,b,p,q,.17,.05);cap('stucco',a-.3,b+.3,q+.3,'point' if (i//3)%2==0 else 'round',.2,.38)
        elif k==1: architrave('stucco',a,b,p,q,.15,.045);sill('stucco',a-.1,b+.1,p);cap('stucco',a-.22,b+.22,q+.18,'flat',.14)
        else: architrave('stucco',a,b,p,q,.1,.035)
    box('stucco',.3,w-.3,-.85,0,z+.06,z+.2);[run('stucco',x-.12,x+.12,[(0,z-.28),(.2,z-.22),(.5,z-.05),(.7,z+.06)]) for x in np.linspace(.7,w-.7,n+1)];railing(.35,w-.35,z+.2)
    for x in(.35,w-.35): box('iron',x-.02,x+.02,-.77,0,z+1.1,z+1.15)
    band('stucco',0,w,z+3.85,.16,.06);quoins('stucco',0,z+.3,top-.1,-1,.36);quoins('stucco',w,z+.3,top-.1,1,.36)
    cornice('stucco',0,w,top-.15,.5,.6,'block');box('render:'+tint,0,w,0,.3,top,top+.55);balusters('stucco',0,w,top+.55,.95);pitched(0,w,.8,D,top+.1,1.9,'slate','render');[chimney(x,6.,top,top+3.8,'render:'+tint,.7,2.,4) for x in(.4,w-.4)]
    shopfront(.05,w-.05,c,name,sign,z,4,stall='granite',trim='gold',font=font)
# 3 a Victorian parade, about 1880: red brick with bands of stone, bay windows, gables with carved boards, steep slates
def victorian(w,name,sign='burgundy',c='burgundy',font='serif',bays=2,brick='red'):
    z=3.9;top=10.9;shell(w,top,brick);g=w/bays;H=[];X=[g*(i+.5) for i in range(bays)]
    for x in X:
        for s in(-1,1): H+=[(x+s*g*.38-.42,x+s*g*.38+.42,z+.95,z+2.95,.16),(x+s*g*.38-.42,x+s*g*.38+.42,z+4.15,z+5.95,.16)]
        H+=[(x-1.15,x+1.15,z+.5,z+6.2,0)]
    wall(brick,0,w,z-.35,top,H,deep=.12)
    for a,b,p,q,r in H:
        if r: ring('redold',a,b,q-r,r,.24,.012);key('stone',(a+b)/2,q-.03,.3,.17,.05);sill('stone',a,b,p);sash(a,b,p,q,1,1,sides=.07);box(brick,a,b,.1,.3,q-.02,q+.3)
    for zz in(z+.62,z+2.2,z+3.45,z+5.3): [band('stone',a,b,zz,.13,.018) for a,b in gaps(0,w,[h for h in H if h[2]<zz+.13 and h[3]>zz])]
    for x in X:
        # the bay: three sides, two floors, its own small roof
        W,o,i_=1.3,.72,.72
        for f,(p,q) in enumerate(((z+.95,z+2.95),(z+4.15,z+5.95))):
            lo=z+.35 if f==0 else z+3.25;hi=z+3.25 if f==0 else z+6.3
            for (ax,ay),(bx_,by) in(((-W,0),(-i_,-o)),((-i_,-o),(i_,-o)),((i_,-o),(W,0))):
                l=math.hypot(bx_-ax,by-ay);s=_M[0].copy(),_M[1].copy();an=math.atan2(by-ay,bx_-ax);r=np.array([[math.cos(an),-math.sin(an),0],[math.sin(an),math.cos(an),0],[0,0,1]]);_M[1]=s[1]+s[0]@np.array((x+ax,ay,0.));_M[0]=s[0]@r
                m=.13;wall('stone',0,l,lo,hi,[(m,l-m,p,q,0)] if l<1.2 else [(m,l/2-.05,p,q,0),(l/2+.05,l-m,p,q,0)],deep=.08)
                for u,v in(((m,l-m),) if l<1.2 else ((m,l/2-.05),(l/2+.05,l-m))): sash(u,v,p,q,1,1,y=.08,sides=.05)
                band('stone',-.03,l+.03,p-.14,.12,.07);band('stone',-.03,l+.03,q+.08,.1,.05)
                n=3 if l>1.2 else 2
                if f==0: [box('stone',u+.05,u+(l-.1)/n-.05,-.03,0,lo+.1,p-.2,'b') for u in np.arange(n)*(l-.1)/n+.05]
                _M[0],_M[1]=s
        T=[(-W-.1,0),(-i_-.05,-o-.12),(i_+.05,-o-.12),(W+.1,0)]
        poly('stone',[(x+u,v,z+.35) for u,v in T[::-1]])
        for (a,b),(u,v) in zip(T,T[1:]): poly('stone',[(x+a,b,z+6.3),(x+u,v,z+6.3),(x+u,v,z+6.48),(x+a,b,z+6.48)]);poly('lead',[(x+a,b,z+6.48),(x+u,v,z+6.48),(x+u*.3,0,z+7.15),(x+a*.3,0,z+7.15)])
        # its gable, with a pair of windows and a date stone
        gw,gh=min(g*.44,2.6),3.4;e=.3;a,b=x-gw,x+gw;ap=top+gh
        h=[(x-.75,x-.06,top+.45,top+1.75,0),(x+.06,x+.75,top+.45,top+1.75,0)];wall(brick,a,b,top,top+1.95,h,y=-.02)
        for u,v,p,q,_ in h: sash(u,v,p,q,1,1,y=.1,sides=.055)
        flat_arch('stone',x-.8,x+.8,top+1.75,.24,.02,-.02);box('stone',x-.9,x+.9,-.1,.05,top+.35,top+.45)
        s0=(top+1.95-top)/gh;poly(brick,[(a,-.02,top+1.95),(b,-.02,top+1.95),(x,-.02,top+1.95+gh*.72)])
        for s in(-1,1):
            p0,p1=(x+s*(gw+e),top+1.62),(x,top+1.95+gh*.72+.2);n=9
            q=[(p0[0],-.32,p0[1]),(p1[0],-.32,p1[1]),(p1[0],D*.5,p1[1]),(p0[0],D*.5,p0[1])];poly('slate',q if s>0 else q[::-1]);q=[(u,v,k-.03) for u,v,k in q];poly('white',q[::-1] if s>0 else q)
            for k in range(n):
                f0,f1=k/n,(k+1)/n;P=lambda f,d:(p0[0]+(p1[0]-p0[0])*f,-.34,p0[1]+(p1[1]-p0[1])*f-d);q=[P(f0,.34),P((f0+f1)/2,.24),P(f1,.34),P(f1,0),P(f0,0)];poly('white',q if s<0 else q[::-1])
        turned_('white',x,-.3,top+1.95+gh*.72,[(.03,-.5),(.06,-.2),(.03,0),(.09,.2),(.03,.45),(0,.75)],8)
        for s in(-1,1): u=x+s*gw;poly(brick,[(u,-.02,top),(u,1.9,top),(u,1.9,top+1.95),(u,-.02,top+1.95)][::s])
    cornice('stone',0,w,top-.42,.3,.4,'block');pitched(0,w,0,D,top,5.,'slate',brick,.3)
    for i in range(bays+1): x=min(max(g*i,.3),w-.3);chimney(x,D/2,top+3.4,top+7.4,brick,.75,2.4,6);pipe(min(max(g*i+(.12 if i==0 else -.12 if i==bays else 0),.12),w-.12),z-.1,top-.4)
    for i in range(bays): pass
    shopfront(.05,w-.05,c,name,sign,z,5,wide=1.9,stall='tile',trim='gold',font=font)
def gaps(a,b,H):
    o=[];x=a
    for h in sorted(H): 
        if h[0]>x+.01: o.append((x,h[0]))
        x=max(x,h[1])
    if b>x+.01: o.append((x,b))
    return o
# 4 an Edwardian store, about 1905: red brick and white stone in stripes, a giant order, round windows, a copper dome on the corner
def edwardian(w,name,sign='green',c='green',font='serif'):
    z=4.2;top=12.4;shell(w,top,'red');n=max(3,round((w-5)/3.4));g=(w-5.)/n;X=[g*(i+.5) for i in range(n)];H=[]
    for x in X: H+=[(x-1.05,x+1.05,z+.75,z+3.15,0),(x-.95,x+.95,z+4.1,z+7.1,.95)]
    t=w-2.5;H+=[(t-.8,t+.8,z+.75,z+3.15,0),(t-.7,t+.7,z+4.1,z+6.9,.7)];wall('red',0,w,z-.35,top,H,deep=.2,rev='stone')
    for k in np.arange(z+.35,top-.5,.62): [band('stone',a,b,k,.24,.03) for a,b in gaps(0,w,[(h[0]-.16,h[1]+.16) for h in H if h[2]<k+.24 and h[3]>k])]
    for a,b,p,q,r in H:
        if r: ring('stone',a,b,q-r,r,.3,.07,n=14);key('stone',(a+b)/2,q-.05,.55,.3,.13);[box('stone',u,u+.16,-.06,0,p,q-r,'b') for u in(a-.16,b)]
        else: architrave('stone',a,b,p,q,.16,.06);cap('stone',a-.25,b+.25,q+.2,'round' if b-a>1.7 else 'flat',.2,.35)
        sill('stone',a,b,p,.12,.14);k=3 if b-a>1.7 else 2;s=(b-a)/k;[sash(a+i*s,a+(i+1)*s,p,q,2,2,y=.18,lower=1,lit=(a<4 and i==1 and not r)) for i in range(k)]
    for x in [g*i for i in range(1,n)]+[g*n+.0]: pilaster('stone',x if x>.3 else .3,z+.1,top-.5,.56,.17)
    pilaster('stone',.3,z+.1,top-.5,.56,.17);pilaster('stone',w-.3,z+.1,top-.5,.56,.17);cornice('stone',0,w,top-.5,.62,.75,'block');parapet('red','stone',0,g*n,top+.25,.7)
    # the big round gable over the middle, with its clock
    m=X[n//2];A_=arc(m-1.9,m+1.9,top+1.1,1.5,16);wall('red',m-1.9,m+1.9,top+.25,top+1.1,y=-.04)
    for (a,b),(u,v) in zip(A_,A_[1:]): poly('red',[(a,-.04,top+1.1),(u,-.04,top+1.1),(u,-.04,v),(a,-.04,b)]);poly('stone',[(a,-.3,b),(u,-.3,v),(u,-.3,v+.2),(a,-.3,b+.2)]);poly('stone',[(a,-.3,b+.2),(u,-.3,v+.2),(u,.3,v+.2),(a,.3,b+.2)]);poly('stone',[(a,0,b),(u,0,v),(u,-.3,v),(a,-.3,b)])
    disc('stone',m,top+1.35,.78,-.1);disc('white',m,top+1.35,.64,-.13);hands(m,top+1.35,.6,-.15);[box('stone',m+s*1.95-.25,m+s*1.95+.25,-.2,.3,top+.25,top+1.5) or turned_('stone',m+s*1.95,.05,top+1.5,[(.1,0),(.24,.18),(.28,.34),(.16,.52),(.06,.6),(.05,.75),(0,.8)],10) for s in(-1,1)]
    mansard(0,g*n,.6,D,top+.3,2.5,.9);[dormer(x,top+1.15,1.2,1.35,.85,.36,'white','round',2,2) for x in X if abs(x-m)>2.2]
    # the corner: an eight-sided lantern of stone and a copper dome
    box('stone',w-5,w,0,4.9,top+.2,top+1.1);r0=2.1;cy=2.45
    for i in range(8):
        a,b=math.pi*(i/4+1/8),math.pi*((i+1)/4+1/8);p,q=(t+r0*math.cos(a),cy+r0*math.sin(a)),(t+r0*math.cos(b),cy+r0*math.sin(b));l=math.dist(p,q);s=_M[0].copy(),_M[1].copy();an=math.atan2(q[1]-p[1],q[0]-p[0]);_M[1]=s[1]+s[0]@np.array((*p,0.));_M[0]=s[0]@np.array([[math.cos(an),-math.sin(an),0],[math.sin(an),math.cos(an),0],[0,0,1]])
        h=(l/2-.4,l/2+.4,top+1.6,top+3.5,.4);wall('stone',0,l,top+1.1,top+4.,[h],deep=.15);sash(h[0],h[1],h[2],h[3],2,2,y=.14);ring('stone',h[0],h[1],h[3]-.4,.4,.16,.04,n=8);pilaster('stone',0.,top+1.1,top+4.,.3,.1);run('stone',-.1,l+.1,[(0,top+4.),(.1,top+4.05),(.28,top+4.25),(.28,top+4.4),(0,top+4.45)]);_M[0],_M[1]=s
    turned_('copper',t,cy,top+4.4,[(2.2,0),(2.12,.3),(1.95,.8),(1.62,1.35),(1.15,1.8),(.6,2.1),(.42,2.2)],24);turned_('stone',t,cy,top+6.55,[(.45,0),(.45,.15),(.32,.2),(.32,.9),(.5,.98),(.5,1.06)],8);turned_('copper',t,cy,top+7.6,[(.48,0),(.4,.3),(.15,.55),(.05,.7),(.04,1.5),(0,1.55)],12)
    for a in np.arange(8)*math.pi/4+math.pi/8: pass
    shopfront(.05,w-.05,c,name,sign,z,7,stall='granite',trim='brass',font=font,size=.5)
def disc(m,x,z,r,y,n=28): poly(m,[(x+r*math.cos(t),y,z+r*math.sin(t)) for t in np.linspace(0,2*math.pi,n+1)[:-1]])
def hands(x,z,r,y):
    for a,l,w in((62,.55,.05),(-58,.85,.035)):
        u=np.array((math.sin(math.radians(a)),math.cos(math.radians(a))));v=np.array((u[1],-u[0]))*w*r*1.6;p=[-u*.12*r-v,-u*.12*r+v,u*l*r+v*.4,u*l*r-v*.4];poly('black',[(x+q[0],y,z+q[1]) for q in p][::-1])
    for i in range(12): a=math.pi*i/6;u=np.array((math.sin(a),math.cos(a)));v=np.array((u[1],-u[0]))*.02;p=[u*r*.82-v,u*r*.82+v,u*r*.96+v,u*r*.96-v];poly('black',[(x+q[0],y+.004,z+q[1]) for q in p][::-1])
# 5 a bank of Bath stone, about 1865: four great columns, a frieze, a pediment over all of it
def bank(w,name,sign='stone',c='black',font='serif'):
    z=4.3;top=11.4;shell(w,top,'bath');n=5;g=(w-1.6)/n;X=[.8+g*(i+.5) for i in range(n)];H=[]
    for x in X: H+=[(x-.58,x+.58,z+.7,z+3.0,0),(x-.52,x+.52,z+3.95,z+5.6,.52)]
    wall('bath',0,w,z-.35,top,H,deep=.24)
    for i,(a,b,p,q,r) in enumerate(H):
        if r: ring('stone',a,b,q-r,r,.17,.04);key('stone',(a+b)/2,q-.03,.28,.16,.08)
        else: architrave('stone',a,b,p,q,.14,.05);cap('stone',a-.2,b+.2,q+.17,'point' if (i//2)%2==0 else 'round',.2,.34)
        sill('stone',a,b,p,.1,.12);sash(a,b,p,q,2,2,y=.22,lit=i==6)
    box('stone',0,w,-.62,0,z-.02,z+.3);[column('stone',.8+g*i,-.3,z+.3,top-.95,.27) for i in range(n+1)];[box('stone',.8+g*i-.3,.8+g*i+.3,-.06,0,z+.3,top-.95,'b') for i in range(n+1)]
    box('stone',0,w,-.58,0,top-.95,top-.2,'b');run('stone',0,w,[(.58,top-.95),(.64,top-.95),(.64,top-.72),(.58,top-.7)]);cornice('stone',0,w,top-.2,.98,.5,None);k=round(w/.24);[box('stone',(i+.25)*w/k,(i+.75)*w/k,-.74,-.55,top-.17,top-.02,'b') for i in range(k)]
    gh=w*.17;poly('stone',[(.3,-.5,top+.3),(w-.3,-.5,top+.3),(w/2,-.5,top+.3+gh)])
    for s in(-1,1):
        p0,p1=(w/2+s*(w/2+.0),top+.3),(w/2,top+.3+gh+.1)
        for o,d0,d1 in((.98,.12,.34),(.72,-.06,.12)): q=[(p0[0],-o,p0[1]+d0),(p1[0],-o,p1[1]+d0),(p1[0],-o,p1[1]+d1),(p0[0],-o,p0[1]+d1)];poly('stone',q if s<0 else q[::-1]);q=[(p0[0],-o,p0[1]+d0),(p0[0],-.4,p0[1]+d0),(p1[0],-.4,p1[1]+d0),(p1[0],-o,p1[1]+d0)];poly('stone',q if s<0 else q[::-1])
        q=[(p0[0],-.98,p0[1]+.34),(p1[0],-.98,p1[1]+.34),(p1[0],D,p1[1]+.34),(p0[0],D,p0[1]+.34)];poly('slate',q if s<0 else q[::-1])
    disc('stone',w/2,top+.3+gh*.42,.62,-.56);disc('bath',w/2,top+.3+gh*.42,.48,-.58);turned_('stone',w/2,-.5,top+gh+.7,[(.25,0),(.2,.2),(.34,.5),(.12,.95),(0,1.1)],8)
    shopfront(.05,w-.05,c,name,sign,z,4,stall='granite',trim='brass',font=font,cons=False)
# 6 the nineteen-thirties: cream faience, fins, metal windows round the corner, a stepped top
def deco(w,name,sign='black',c='black',font='deco'):
    z=4.1;top=11.2;shell(w,top,'faience');n=max(2,round((w-3.6)/5));m=w/2;g=(w-3.6)/2/max(1,n//2);H=[];L=[x for x in np.arange(g/2,(w-3.6)/2,g)];X=L+[w-x for x in L]
    for x in X: H+=[(x-g*.38,x+g*.38,z+.9,z+2.7,0),(x-g*.38,x+g*.38,z+3.95,z+5.75,0)]
    H+=[(m-.9,m+.9,z+.6,z+6.3,0)];wall('faience',0,w,z-.35,top,H,deep=.16)
    for a,b,p,q,_ in H:
        if q-p>3: casement(a,b,p,q,2,4,'green',bars=(2,2));continue
        casement(a,b,p,q,max(2,round((b-a)/.9)),1,'green',bars=(1,4));box('faience',a-.12,b+.12,-.1,.05,p-.1,p);box('faience',a-.12,b+.12,-.32,.05,q,q+.1)
        [box('teal',a-.12,b+.12,-.03,0,k,k+.07,'b') for k in(p-.34,p-.5,p-.66)]
    for s in(-1,1):
        for i,(o,h) in enumerate(((1.08,2.9),(1.42,2.1),(1.76,1.3))): x=m+s*o;box('faience',x-.13,x+.13,-.42+.1*i,0,z+.1,top+h);box('teal',x-.04,x+.04,-.45+.1*i,-.4,z+.3,top+h-.25,'b')
    wall('faience',m-1.0,m+1.0,top,top+2.5,y=-.1);box('faience',m-1.,m+1.,-.1,.5,top,top+2.5,'f');[box('teal',m-.9+.1*i,m+.9-.1*i,-.14,-.1,top+.3+.3*i,top+.42+.3*i,'b') for i in range(5)]
    for i,(a,h) in enumerate(((0,.5),(w*.14,.85),(w*.27,1.25))): wall('faience',a,w-a,top,top+h,y=-.02*i);box('faience',a,w-a,-.06-.02*i,.35,top+h,top+h+.1)
    [box('teal',0,m-1.9,-.03,0,k,k+.09,'b') or box('teal',m+1.9,w,-.03,0,k,k+.09,'b') for k in(top-.35,top-.55)];poly('lead',[(0,.3,top+.2),(w,.3,top+.2),(w,D,top+.2),(0,D,top+.2)])
    box('black',m-3.2 if w>16 else .1,m+3.2 if w>16 else w-.1,-1.5,0,z+.02,z+.34);box('chrome',m-3.22 if w>16 else .08,m+3.22 if w>16 else w-.08,-1.53,0,z+.14,z+.2);shopfront(.05,w-.05,c,name,sign,z,5,stall='black',trim='chrome',font=font,cons=False,lights=False,size=.5)
# 7 between the wars in the old manner: oak frames, herringbone brick and white render, floors jutting out, leaded lights, clay tiles
def tudor(w,name,sign='oak',c='oak',font='old'):
    z=3.8;z2=z+2.9;top=z+5.7;shell(w,top,'red');n=max(2,round(w/6.2));g=w/n;rng=np.random.default_rng(3)
    for f,(lo,hi,o) in enumerate(((z-.1,z2,.32),(z2,top,.62))):
        s=_M[1].copy();_M[1]=s+_M[0]@np.array((0,-o,0.));H=[(g*(i+.5)-g*.25,g*(i+.5)+g*.25,lo+.95,lo+2.35,0) for i in range(n)];wall('render:white',0,w,lo,hi,H,deep=.1)
        box('oak',0,w,-.09,.1,lo-.12,lo+.12);box('oak',0,w,-.05,.02,hi-.3,hi-.12);poly('oak',[(0,o+.02,lo-.12),(w,o+.02,lo-.12),(w,-.09,lo-.12),(0,-.09,lo-.12)]);[box('oak',x-.07,x+.07,-.02,.3,lo-.3,lo-.1) for x in np.arange(.3,w,.62)]
        for a,b,p,q,_ in H: casement(a,b,p,q,4,1,'oak',bars=(3,5),bar=.012,y=.02);box('oak',a-.12,b+.12,-.1,.02,p-.14,p);box('oak',a-.12,b+.12,-.07,.02,q,q+.14);box('oak',a-.14,a,-.05,.02,lo+.12,hi-.3,'b');box('oak',b,b+.14,-.05,.02,lo+.12,hi-.3,'b')
        for i in range(n+1):
            x=min(max(g*i,.1),w-.1);box('oak',x-.1,x+.1,-.06,.02,lo+.12,hi-.3,'b')
        for i in range(n):
            for a,b in((g*i+.1,g*(i+.5)-g*.25-.14),(g*(i+.5)+g*.25+.14,g*(i+1)-.1)):
                if b-a<.3: continue
                if f==0: m_=(a+b)/2;box('oak',m_-.06,m_+.06,-.045,.01,lo+.12,hi-.3,'b');box('oak',a,b,-.045,.01,lo+1.4,lo+1.52,'b')
                else: strut('oak',a,lo+.12,b,hi-.3,.13);strut('oak',b,lo+.12,a,hi-.3,.13)
            a,b=g*(i+.5)-g*.25,g*(i+.5)+g*.25;[box('oak',u-.05,u+.05,-.045,.01,lo+.12,lo+.81,'b') for u in np.linspace(a+.2,b-.2,5)]
        _M[1]=s
    for i in range(n):
        x=g*(i+.5);gw=g*.5-.1;h=gw*1.05;y=-.62;poly('render:white',[(x-gw,y,top),(x+gw,y,top),(x,y,top+h)]);box('oak',x-gw,x+gw,y-.08,y+.02,top-.14,top+.1)
        for u in np.linspace(-.72,.72,5)*gw: k=h*(1-abs(u)/gw);box('oak',x+u-.07,x+u+.07,y-.04,y+.01,top+.1,top+max(.12,k-.1),'b')
        box('oak',x-gw*.55,x+gw*.55,y-.05,y+.01,top+h*.42,top+h*.42+.12,'b')
        for s in(-1,1):
            p0,p1=(x+s*(gw+.3),top-.32),(x,top+h+.02);q=[(p0[0],y-.4,p0[1]+.1),(p1[0],y-.4,p1[1]+.12),(p1[0],D*.5,p1[1]+.12),(p0[0],D*.5,p0[1]+.1)];poly('clay',q if s>0 else q[::-1]);poly('oak',q[::-1] if s>0 else q);q=[(p0[0],y-.42,p0[1]-.2),(p1[0],y-.42,p1[1]-.22),(p1[0],y-.42,p1[1]+.12),(p0[0],y-.42,p0[1]+.1)];poly('oak',q if s<0 else q[::-1])
    pitched(0,w,0,D,top,gw*1.05+.1,'clay','red',.3);chimney(g*(n//2),D*.42,top+1.5,top+6.,'redold',1.,2.,4);[chimney(x,D*.6,top+1,top+5.2,'redold',.8,1.6,3) for x in(w-.5,)]
    shopfront(.05,w-.05,c,name,sign,z-.1,5,stall='panel',font=font,cons=True)
def strut(m,x0,z0,x1,z1,w,out=.04):
    d=np.array((x1-x0,z1-z0));d=d/np.linalg.norm(d);k=np.array((-d[1],d[0]))*w/2;P=[(x0-k[0],z0-k[1]),(x1-k[0],z1-k[1]),(x1+k[0],z1+k[1]),(x0+k[0],z0+k[1])]
    poly(m,[(a,-out,b) for a,b in P]);[poly(m,[(a[0],0,a[1]),(b[0],0,b[1]),(b[0],-out,b[1]),(a[0],-out,a[1])]) for a,b in zip(P,P[1:]+P[:1])]
# 8 Queen Anne come again, about 1890: orange brick, white windows with small panes, shaped gables
def queenanne(w,name,sign='cream',c='white',font='serif'):
    z=3.9;top=11.;shell(w,top,'redold');n=max(1,round(w/7));g=w/n;H=[]
    for i in range(n):
        x=g*(i+.5)
        for f,(p,q) in enumerate(((z+.8,z+2.9),(z+3.95,z+5.9))): H+=[(x-1.5,x-.55,p,q,0),(x-.48,x+.48,p,q+.25,.25),(x+.55,x+1.5,p,q,0)]+([(x+s*(g/2-.95)-.42,x+s*(g/2-.95)+.42,p,q,0) for s in(-1,1)] if g>6 else [])
    wall('redold',0,w,z-.35,top,H,deep=.06)
    for a,b,p,q,r in H: sash(a,b,p,q,3,3,y=.05,bar=.03,lower=2);(ring('red',a,b,q-r,r,.25,.02) if r else flat_arch('red',a,b,q,.3,.02));sill('white',a,b,p,.06,.08)
    for k in(z+.3,z+3.35,z+6.55): run('stone',0,w,[(0,k),(.08,k+.04),(.08,k+.14),(.13,k+.18),(.13,k+.24),(0,k+.28)])
    for i in range(n+1): x=min(max(g*i,.3),w-.3);box('redold',x-.24,x+.24,-.12,0,z+.1,top+.2,'b');[box('stone',x-.25,x+.25,-.135,0,k,k+.14,'b') for k in np.arange(z+.9,top-.2,.95)];turned_('stone',x,.0,top+.2,[(.3,0),(.3,.12),(.14,.2),(.24,.45),(.2,.62),(0,.8)],10)
    for i in range(n):
        x=g*(i+.5);k=g*.36
        P=[(k,0),(k,.6),(k*.86,.6)]+[(k*.86-k*.3*math.sin(t),.6+1.0*(1-math.cos(t))) for t in np.linspace(.15,math.pi/2,7)]+[(k*.56,1.9),(k*.46,1.9)]+[(k*.46*math.cos(t),1.9+k*.5*math.sin(t)) for t in np.linspace(.1,math.pi/2,8)]
        for (a,b),(u,v) in zip(P,P[1:]):
            if b!=v or True:
                poly('redold',[(x-a,-.03,top+b),(x+a,-.03,top+b),(x+u,-.03,top+v),(x-u,-.03,top+v)]);poly('redold',[(x+a,.3,top+b),(x-a,.3,top+b),(x-u,.3,top+v),(x+u,.3,top+v)])
            for s in(1,-1): q=[(x+s*a,-.12,top+b),(x+s*a,.36,top+b),(x+s*u,.36,top+v),(x+s*u,-.12,top+v)];poly('stone',q[::s]);d=.09;q=[(x+s*a,-.12,top+b),(x+s*u,-.12,top+v),(x+s*max(0,u-d),-.12,top+v-d),(x+s*max(0,a-d),-.12,top+b-d)];poly('stone',q if s>0 else q[::-1])
        h=(x-.5,x+.5,top+.5,top+1.9);architrave('white',x-.5,x+.5,top+.5,top+1.9,.1,.09);box('dark',h[0],h[1],-.045,-.035,h[2],h[3],'b');s=_M[1].copy();_M[1]=s+_M[0]@np.array((0,-.16,0.));sash(x-.5,x+.5,top+.5,top+1.9,3,3,y=.07,lit=False);_M[1]=s;run('stone',x-.3,x+.3,[(0,top+2.2),(.1,top+2.25),(.1,top+2.32),(0,top+2.36)])
    pitched(0,w,.3,D,top,4.6,'clay','redold',0);[chimney(min(max(g*i,.5),w-.5),D*.45,top+3,top+7.4,'redold',.85,2.6,6) for i in range(n+1)];shopfront(.05,w-.05,c,name,sign,z,5,stall='tile',trim='gold',font=font,awning='awn')
# 9 our own time, set between the old ones: piers of long thin brick, deep bronze windows, a top floor of glass set back
def modern(w,name,sign='bronze',c='bronze',font='sans'):
    z=3.9;top=11.;shell(w,top,'factory');n=max(3,round(w/2.9));g=w/n;H=[(g*i+.36,g*(i+1)-.36,lo,hi,0) for i in range(n) for lo,hi in((z+.25,z+3.1),(z+3.75,z+6.5))];wall('factory',0,w,z-.35,top,H,deep=.42)
    for k,(a,b,p,q,_) in enumerate(H):
        box('bronze',a,b,.28,.42,p,p+.06,'b');box('bronze',a,b,.28,.42,q-.06,q,'b');[box('bronze',u,u+.06,.28,.42,p+.06,q-.06,'btu') for u in(a,b-.06,a+(b-a)*.36)];box('bronze',a,b,.1,.34,p+.95,p+1.0);poly('glass',[(a,.36,p),(b,.36,p),(b,.36,q),(a,.36,q)]);room(a,b,p,q,.42,k%5==1)
        [box('bronze',u-.01,u+.01,.1,.12,p,p+.98,'tu') for u in np.arange(a+.08,b,.1)]
    box('stone',0,w,-.06,.3,z+3.28,z+3.55);box('stone',0,w,-.06,.4,top,top+.16);poly('lead',[(0,.3,top+.1),(w,.3,top+.1),(w,D,top+.1),(0,D,top+.1)])
    y=2.1;box('bronze',.5,w-.5,y-.5,D-1,top+2.75,top+2.95);poly('glass',[(.6,y,top+.15),(w-.6,y,top+.15),(w-.6,y,top+2.75),(.6,y,top+2.75)]);room(.6,w-.6,top+.15,top+2.75,y+.1,False);[box('bronze',u-.03,u+.03,y-.06,y+.06,top+.15,top+2.75,'tu') for u in np.linspace(.6,w-.6,n*2+1)];box('dark',.6,w-.6,y+1.3,D-1,top,top+2.75);poly('glass',[(.1,.25,top+.16),(w-.1,.25,top+.16),(w-.1,.25,top+1.2),(.1,.25,top+1.2)])
    shopfront(.05,w-.05,c,name,sign,z,3,stall='stone',font=font,cons=False,lights=False,size=.46)
# each as wide as the shop behind it (measured square to its own walls); G&M first in its row and SFC in the other, Dippin' Donuts last: those reach out behind
W=[('gm',edwardian,34,'G&M',dict(sign='black')),('ice',georgian,14,'DIAMOND HANDS',dict(sign='black')),('sat',regency,14,"SATOSHI'S SECRET",dict(sign='black')),('bags',victorian,22.2,'STARBAGS',dict(c='darkgreen',sign='black',bays=3,brick='yellow')),('dip',regency,13.8,"DIPPIN' DONUTS",dict(c='pink',sign='black',tint='rose'))]
E_=[('ape',tudor,20.8,'Chick-fil-Ape',dict(sign='black')),('nail',victorian,24.8,'NAILED IT',dict(c='plum',sign='black',bays=3)),('moon',modern,13.6,'MOON MOBILE',dict(sign='black')),('foot',deco,20.4,'FOOT HODLER',dict(sign='black')),('dyor',bank,14.2,'DYOR',dict(sign='black')),('sfc',queenanne,18,'SFC',dict(c='sfcred',sign='black'))]
WIDE=15.
LONG=sum(l[2] for l in E_)
def lamp(x,y,s):
    """a cast-iron street lamp with two lanterns"""
    turned_('iron',x,y,0,[(.2,0),(.2,.12),(.15,.18),(.17,.5),(.1,.62),(.11,.9),(.065,1.),(.05,2.2),(.06,2.25),(.045,2.3),(.04,4.3),(.07,4.36),(.03,4.5),(.05,4.62),(0,4.8)],12)
    box('iron',x-.02,x+.02,y-.72,y+.72,4.2,4.25)
    for f in(-1,1):
        u=y+f*.7;turned_('iron',x,u,3.55,[(.05,0),(.11,.06),(.11,.1)],6);turned_('lampglass',x,u,3.65,[(.1,0),(.17,.42)],6);turned_('iron',x,u,4.07,[(.2,0),(.19,.04),(.1,.18),(.05,.22),(.02,.34),(0,.36)],6)
        for k in range(6): a=f*(k+.5)*.2;box('iron',x-.012,x+.012,min(y+f*.05,y+f*.6),max(y+f*.05,y+f*.6),3.98+.0*a,4.0) if k==0 else None
def bench(x,y,s):
    for i in range(5): box('oakseat',x-.95,x+.95,y+s*(-.22+.1*i)-.04,y+s*(-.22+.1*i)+.04,.44,.475)
    for i in range(4): box('oakseat',x-.95,x+.95,y+s*(.27+.025*i)-.015,y+s*(.27+.025*i)+.015,.54+.115*i,.63+.115*i)
    for u in(-.85,0,.85): box('iron',x+u-.025,x+u+.025,y-.24,y+.3,.38,.44);box('iron',x+u-.025,x+u+.025,y+s*.3-.025,y+s*.3+.025,.0,.98);box('iron',x+u-.025,x+u+.025,y-s*.22-.025,y-s*.22+.025,0,.44);box('iron',x+u-.03,x+u+.03,y-.24,y+.3,.64,.67) if u else None
def planter(x,y): box('stone',x-.75,x+.75,y-.75,y+.75,0,.5,'t');box('stone',x-.82,x+.82,y-.82,y+.82,.5,.58,'t');[box('stone',x+a,x+b,y+c,y+d,.5,.58) for a,b,c,d in((-.82,-.66,-.82,.82),(.66,.82,-.82,.82),(-.66,.66,-.82,-.66),(-.66,.66,.66,.82))];poly('soil',[(x-.66,y-.66,.52),(x+.66,y-.66,.52),(x+.66,y+.66,.52),(x-.66,y+.66,.52)]);TREES.append((x,y))
def litterbin(x,y): turned_('iron',x,y,0,[(.24,0),(.24,.08),(.21,.1),(.24,.8),(.27,.84),(.27,.9),(.2,.96),(.2,1.0),(.27,1.1),(.22,1.22),(.05,1.3),(0,1.38)],14);turned_('gold',x,y,0,[(.245,.7),(.246,.73)],14)
def bollard(x,y): turned_('iron',x,y,0,[(.1,0),(.1,.1),(.075,.14),(.065,.75),(.085,.78),(.085,.82),(.06,.86),(.075,.95),(.04,1.02),(0,1.04)],10);turned_('white',x,y,0,[(.068,.66),(.067,.73)],10)
def pillarbox(x,y): turned_('postred',x,y,0,[(.25,0),(.25,.14),(.22,.16),(.22,1.32),(.26,1.34),(.27,1.42),(.24,1.47),(.12,1.54),(0,1.56)],20);turned_('black',x,y,0,[(.255,0),(.255,.13)],20);box('black',x-.09,x+.09,y-.235,y-.2,1.2,1.24);box('white',x-.07,x+.07,y-.228,y-.2,.9,1.1)
def phonebox(x,y):
    h=2.3;w=.45
    for a in(-1,1):
        for b in(-1,1): box('postred',x+a*w-.045,x+a*w+.045,y+b*w-.045,y+b*w+.045,0,h)
    box('postred',x-.5,x+.5,y-.5,y+.5,0,.12);box('postred',x-.5,x+.5,y-.5,y+.5,h-.3,h);box('postred',x-.42,x+.42,y-.52,y+.52,h-.02,h+.02)
    for b in(-1,1): box('white',x-.36,x+.36,y+b*.505-.005,y+b*.505+.005,h-.24,h-.08);box('white',x+b*.505-.005,x+b*.505+.005,y-.36,y+.36,h-.24,h-.08)
    turned_('postred',x,y,h,[(.68,0),(.66,.05),(.5,.16),(.25,.24),(0,.27)],4)
    for b in(-1,1):
        for i in range(1,3): u=-w+2*w*i/3;box('postred',x+u-.012,x+u+.012,y+b*w-.02,y+b*w+.02,.12,h-.3,'tu');box('postred',x+b*w-.02,x+b*w+.02,y+u-.012,y+u+.012,.12,h-.3,'tu')
        for i in range(1,8): z=.12+(h-.42)*i/8;box('postred',x-w,x+w,y+b*w-.02,y+b*w+.02,z-.012,z+.012,'lr');box('postred',x+b*w-.02,x+b*w+.02,y-w,y+w,z-.012,z+.012,'fb')
        poly('glass',[(x-w,y+b*w,.12),(x+w,y+b*w,.12),(x+w,y+b*w,h-.3),(x-w,y+b*w,h-.3)]);poly('glass',[(x+b*w,y-w,.12),(x+b*w,y+w,.12),(x+b*w,y+w,h-.3),(x+b*w,y-w,h-.3)])
TREES=[]
def furniture():
    place(0,(0,0,0));K=3.1
    for s in(-1,1):
        box('kerb',-8,LONG+6,min(s*K,s*(K+.15)),max(s*K,s*(K+.15)),-.05,.012);box('granite',-8,LONG+6,min(s*(K-.45),s*K),max(s*(K-.45),s*K),-.05,-.012)
        for i,x in enumerate(np.arange(5,LONG,17.)): lamp(x,s*(K+.75),s)
        for i,x in enumerate(np.arange(13.5,LONG-4,17.)): planter(x,s*(K+1.3));bench(x-2.3,s*(K+1.3),-s);bench(x+2.3,s*(K+1.3),-s)
        for x in np.arange(9.2,LONG,34.): litterbin(x,s*(K+.9))
        for x in(-2,LONG+1): [bollard(x,s*y) for y in(.75,2.2,3.9,5.5)]
    pillarbox(27,-(K+1.));phonebox(61,K+1.2);phonebox(62.3,K+1.2)
def trees():
    from types import SimpleNamespace
    rng=np.random.default_rng(4)
    for x,y in TREES:
        # (a young plane tree for the drawing: the game grows its own)
        turned_('bark',x,y,.5,[(.09,0),(.07,1.6),(.05,3.)],8)
        for k in range(900): d=rng.normal(size=3);d/=np.linalg.norm(d);c=np.array((x,y,4.1))+d*np.array((1.35,1.35,1.6))*rng.random()**.35;u=rng.normal(size=3);u/=np.linalg.norm(u);v=np.cross(u,d);v/=max(1e-6,np.linalg.norm(v));q=.11;poly('leaf',[c-u*q,c+v*q*.6,c+u*q,c-v*q*.6],[(0,0),(1,0),(1,1),(0,1)])
def build():
    for L,deg,x0,y0 in((W,0,0.,WIDE/2),(E_,180,0.,-WIDE/2)):
        x=0
        for k,f,w,name,kw in L:
            if not ONLY or k in ONLY.split(','): place(deg,(x,y0,0) if deg==0 else (x+w,y0,0));f(w,name,**kw);print('S',k,f.__name__,round(x,1),round(x+w,1),flush=True)
            x+=w
build()
COL=dict(stone=(.62,.56,.46),stucco=(.80,.76,.66),white=(.82,.81,.77),cream=(.78,.70,.52),faience=(.76,.70,.56),navy=(.02,.035,.085),black=(.012,.012,.014),burgundy=(.13,.012,.022),green=(.018,.07,.045),darkgreen=(.01,.055,.03),plum=(.10,.02,.09),pink=(.75,.09,.33),sfcred=(.45,.015,.02),teal=(.03,.28,.27),oak=(.055,.032,.018),gold=(.62,.40,.10),brass=(.62,.42,.15),chrome=(.6,.6,.62),bronze=(.06,.042,.028),iron=(.014,.014,.016),lead=(.16,.17,.185),copper=(.17,.36,.30),pot=(.48,.17,.075),granite=(.10,.10,.11),tile=(.02,.075,.055),dark=(.006,.006,.007),room=(.16,.14,.11),lit=(.9,.55,.22),blind=(.60,.55,.43),curtain=(.55,.50,.43),canvas=(.75,.72,.64),awn=(.45,.03,.03),lobby=(.35,.33,.3),glass=None,shopglass=None,postred=(.42,.012,.012),oakseat=(.16,.08,.035),soil=(.05,.035,.022),lampglass=(.95,.9,.75),innerwall=(.62,.58,.52),innerfloor=(.33,.27,.21),tube=(1,1,1),kerb=(.42,.41,.39),bark=(.12,.09,.065),leaf=(.10,.20,.045))
PH=dict(red='red_brick',redold='red_bricks_04',stock='brick_wall_003',yellow='brown_brick_02',factory='factory_brick',bath='sandstone_blocks_08',slate='roof_slates_03',render='painted_plaster_wall',setts='square_cobblestone',clay='roof_slates_03')
TINT={'render:cream':(1.02,.95,.78),'render:rose':(1.08,.80,.76),'yellow':(1.0,.95,.82),'render:white':(1.05,1.03,.97),'render':(1,.95,.85),'clay':(1.9,.72,.45),'stock':(1.15,1.05,.84),'red':(1.05,.95,.92)};ROUGH=dict(gold=.3,brass=.25,chrome=.15,bronze=.35,iron=.4,lead=.5,tile=.12,granite=.25,navy=.25,black=.2,burgundy=.25,green=.25,darkgreen=.25,plum=.25,pink=.3,sfcred=.3,faience=.28);METAL={'gold','brass','chrome','bronze'}
def material(k):
    m=bpy.data.materials.new(k);m.use_nodes=True;t=m.node_tree;N=t.nodes;b=N['Principled BSDF'];base=k.split(':')[0]
    if k in('glass','shopglass'): b.inputs['Base Color'].default_value=(.03,.035,.04,1) if k=='glass' else (.9,.95,.95,1);b.inputs['Roughness'].default_value=.02;b.inputs['Alpha'].default_value=.38 if k=='glass' else .16;b.inputs['Specular IOR Level'].default_value=1.;return m
    if base in PH:
        im=lambda s,c:(lambda n:(setattr(n,'image',bpy.data.images.load(R+f'source/street/tex/{PH[base]}_{s}.jpg',check_existing=True)),setattr(n.image.colorspace_settings,'name',c),n)[2])(N.new('ShaderNodeTexImage'))
        d=im('Diffuse','sRGB');x=N.new('ShaderNodeVectorMath');x.operation='MULTIPLY';x.inputs[1].default_value=TINT.get(k,(1,1,1));t.links.new(d.outputs[0],x.inputs[0]);t.links.new(x.outputs[0],b.inputs['Base Color']);n=N.new('ShaderNodeNormalMap');t.links.new(im('nor_gl','Non-Color').outputs[0],n.inputs['Color']);t.links.new(n.outputs[0],b.inputs['Normal']);t.links.new(im('Rough','Non-Color').outputs[0],b.inputs['Roughness']);return m
    c=COL[base];b.inputs['Base Color'].default_value=(*c,1);b.inputs['Roughness'].default_value=ROUGH.get(base,.65);b.inputs['Metallic'].default_value=1. if base in METAL else 0.
    if base=='tube': b.inputs['Emission Color'].default_value=(1,.9,.75,1);b.inputs['Emission Strength'].default_value=9.
    if base=='lit': b.inputs['Emission Color'].default_value=(1,.68,.4,1);b.inputs['Emission Strength'].default_value=.55
    return m
def mesh(k,P,U):
    v=np.concatenate(P);n=np.array([len(p) for p in P]);me=bpy.data.meshes.new(k);me.vertices.add(len(v));me.vertices.foreach_set('co',v.astype('f4').ravel());me.loops.add(len(v));me.loops.foreach_set('vertex_index',np.arange(len(v),dtype='i4'));me.polygons.add(len(n));me.polygons.foreach_set('loop_start',np.concatenate([[0],np.cumsum(n)[:-1]]).astype('i4'));me.polygons.foreach_set('loop_total',n.astype('i4'));l=me.uv_layers.new();l.data.foreach_set('uv',np.concatenate(U).astype('f4').ravel());me.update(calc_edges=True);me.validate();o=bpy.data.objects.new(k,me);bpy.context.scene.collection.objects.link(o);me.materials.append(material(k));return o
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True);end=sum(l[2] for l in W)
    # the street between them: flags to both sides, a strip of setts
    place(0,(0,0,0));L_=LONG+6
    for y0,y1,m,z in((-WIDE/2-.01,-3.2,'flags',0.),(3.2,WIDE/2+1.3,'flags',0.),(-3.2,3.2,'setts',-.02)): poly(m,[(-8,y0 if y0>-5 else y0-1.3,z),(L_,y0 if y0>-5 else y0-1.3,z),(L_,y1,z),(-8,y1,z)])
    SIZE['flags']=3.;PH['flags']='sandstone_blocks_08';TINT['flags']=(.75,.78,.82);G['flags'][1]=[u/3. for u in G['flags'][1]]
    furniture();trees()
    for L,deg,y0 in((W,0,WIDE/2),(E_,180,-WIDE/2)):
        x=0
        for k,f,w,*_ in L:
            place(deg,(x,y0,0) if deg==0 else (x+w,y0,0));a,b=.1,w-.1
            poly('innerwall',[(a,9,0),(b,9,0),(b,9,4.1),(a,9,4.1)]);poly('innerwall',[(a,0.2,0),(a,9,0),(a,9,4.1),(a,.2,4.1)]);poly('innerwall',[(b,9,0),(b,.2,0),(b,.2,4.1),(b,9,4.1)]);poly('innerfloor',[(a,.1,.005),(b,.1,.005),(b,9,.005),(a,9,.005)]);poly('innerwall',[(a,9,3.7),(b,9,3.7),(b,.15,3.7),(a,.15,3.7)]);[box('tube',u-.6,u+.6,v-.08,v+.08,3.6,3.66) for u in np.arange(a+1.3,b-.7,2.4) for v in(2.2,5.)];x+=w
    place(0,(0,0,0))
    tri=sum(sum(len(p)-2 for p in v[0]) for v in G.values());print('S triangles',tri,{k:sum(len(p)-2 for p in v[0]) for k,v in sorted(G.items(),key=lambda q:-len(q[1][0]))[:10]},flush=True)
    for k,(P,U) in G.items(): mesh(k,P,U)
    FT={k:'source/street/font/'+v for k,v in dict(serif='AbrilFatface-Regular.ttf',roman='Cinzel.ttf',sans='Montserrat.ttf',deco='Limelight-Regular.ttf',old='IMFeENsc28P.ttf').items()}
    for name,at,size,font,tilt,most,col,(m0,m1) in LETTERS:
        if not name: continue
        c=bpy.data.curves.new(name,'FONT');c.body=name;c.size=size;c.extrude=.02;c.align_x='CENTER';c.align_y='CENTER';f=R+FT[font]
        if os.path.exists(f): c.font=bpy.data.fonts.load(f,check_existing=True)
        o=bpy.data.objects.new(name,c);bpy.context.scene.collection.objects.link(o);bpy.context.view_layer.update();k=min(1.5,most*.72/max(.1,o.dimensions.x));c.materials.append(bpy.data.materials.get(col) or material(col));M=Matrix([[*m0[i],m1[i]] for i in range(3)]+[[0,0,0,1]]);o.matrix_world=M@Matrix.Translation(Vector(at))@Matrix.Rotation(math.radians(90+tilt*0-0),4,'X')@Matrix.Scale(k,4)
    s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=SPP;s.cycles.use_denoising=True;s.cycles.max_bounces=5;RES=int(os.environ.get('RES','1280'));s.render.resolution_x=RES;s.render.resolution_y=RES*9//16;s.cycles.use_adaptive_sampling=True
    try: s.cycles.denoiser='OPENIMAGEDENOISE'
    except Exception: s.cycles.use_denoising=False
    w=bpy.data.worlds.new('w');s.world=w;w.use_nodes=True;n=w.node_tree.nodes.new('ShaderNodeTexEnvironment');H_=[f for f in os.listdir(R+'source/ph/hdri') if f.endswith('.hdr')];n.image=bpy.data.images.load(R+'source/ph/hdri/'+sorted(H_)[-1]);w.node_tree.links.new(n.outputs[0],w.node_tree.nodes['Background'].inputs[0]);w.node_tree.nodes['Background'].inputs[1].default_value=.8
    l=bpy.data.lights.new('sun','SUN');l.energy=3.2;l.angle=.03;l.color=(1,.93,.82);o=bpy.data.objects.new('sun',l);o.rotation_euler=(math.radians(52),math.radians(0),math.radians(35));s.collection.objects.link(o)
    s.view_settings.view_transform='AgX' if 'AgX' in [i.identifier for i in s.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'
    for i,(x,y,z,tx,ty,tz,lens) in enumerate(V):
        c=bpy.data.cameras.new('c');c.lens=lens;c.clip_end=400;o=bpy.data.objects.new('c',c);s.collection.objects.link(o);o.location=(x,y,z);o.rotation_euler=(Vector((tx,ty,tz))-Vector((x,y,z))).to_track_quat('-Z','Y').to_euler();s.camera=o;s.render.filepath=f'{OUT}{i}.png';bpy.ops.render.render(write_still=True);print('S picture',i,flush=True)
