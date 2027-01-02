# What a British high street is built of: walls with openings, sash windows, arches, cornices, shopfronts, roofs, chimneys (street.py puts them
# together). Each building is made in its own axes: x along the street from 0, y into the house (the pavement is at y < 0), z up; metres.
import math,numpy as np
from collections import defaultdict
SIZE=dict(red=1.5,redold=2.85,stock=1.2,yellow=.78,factory=1.2,bath=3.,slate=3.,render=2.,setts=2.);G=defaultdict(lambda:[[],[]]);_M=[np.eye(3),np.zeros(3)]
def place(deg,at): a=math.radians(deg);_M[0]=np.array([[math.cos(a),-math.sin(a),0],[math.sin(a),math.cos(a),0],[0,0,1]]);_M[1]=np.array(at,float)
def poly(m,P,uv=None):
    """a flat face, its corners against the clock as seen; its picture lies on it in metres"""
    P=np.array(P,float)
    if uv is None:
        n=np.zeros(3)
        for i in range(1,len(P)-1): n+=np.cross(P[i]-P[0],P[i+1]-P[0])
        l=np.linalg.norm(n)
        if l<1e-9: return
        n/=l;t=np.cross((0,0,1),n);t=np.array((1.,0,0)) if np.linalg.norm(t)<1e-3 else t/np.linalg.norm(t);v=np.cross(n,t);s=SIZE.get(m.split(':')[0],1.);uv=np.stack([P@t,P@v],1)/s
    G[m][0].append(P@_M[0].T+_M[1]);G[m][1].append(np.array(uv,float))
def box(m,x0,x1,y0,y1,z0,z1,no=''):
    if x1<=x0 or y1<=y0 or z1<=z0: return
    a,b,c,d,e,f,g,h=(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0),(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)
    for k,q in dict(f=(a,b,f,e),b=(c,d,h,g),l=(d,a,e,h),r=(b,c,g,f),t=(e,f,g,h),u=(d,c,b,a)).items():
        if k not in no: poly(m,q)
def run(m,x0,x1,prof,y=0.,caps=True):
    """a moulding along the front: its profile as (how far out, how high) from the foot up"""
    for (o0,z0),(o1,z1) in zip(prof,prof[1:]): poly(m,[(x0,y-o0,z0),(x1,y-o0,z0),(x1,y-o1,z1),(x0,y-o1,z1)])
    if caps:
        L=[(x0,y-o,z) for o,z in prof];R=[(x1,y-o,z) for o,z in prof];ys=y+.02
        for (a,b) in zip(L,L[1:]): poly(m,[(x0,ys,a[2]),a,b,(x0,ys,b[2])])
        for (a,b) in zip(R,R[1:]): poly(m,[a,(x1,ys,a[2]),(x1,ys,b[2]),b])
def arc(x0,x1,z,rise,n=12):
    """the underside of an arch from x0 to x1, springing at z"""
    if rise<=0: return [(x0,z),(x1,z)]
    w=(x1-x0)/2;r=(w*w+rise*rise)/(2*rise);c=(x0+x1)/2;a=math.asin(min(1,w/r));a=math.pi-a if rise>w+1e-6 else a
    return [(c+r*math.sin(t),z+rise-r+r*math.cos(t)) for t in np.linspace(-a,a,n+1)]
def wall(m,x0,x1,z0,z1,holes=(),y=0.,deep=.13,rev=None):
    """a wall with openings (x0,x1,z0,z1,rise of the arch in it)"""
    X=sorted({x0,x1,*[h[0] for h in holes],*[h[1] for h in holes]});Z=sorted({z0,z1,*[h[2] for h in holes],*[h[3] for h in holes]})
    for i in range(len(X)-1):
        j=0
        while j<len(Z)-1:
            inn=lambda j:any(h[0]-1e-6<(X[i]+X[i+1])/2<h[1]+1e-6 and h[2]<(Z[j]+Z[j+1])/2<h[3] for h in holes)
            if inn(j): j+=1;continue
            k=j
            while k+1<len(Z)-1 and not inn(k+1): k+=1
            poly(m,[(X[i],y,Z[j]),(X[i+1],y,Z[j]),(X[i+1],y,Z[k+1]),(X[i],y,Z[k+1])]);j=k+1
    r=rev or m
    for a,b,c,d,rise in holes:
        s=d-rise;A=arc(a,b,s,rise)
        poly(r,[(a,y,c),(a,y+deep,c),(a,y+deep,s),(a,y,s)]);poly(r,[(b,y+deep,c),(b,y,c),(b,y,s),(b,y+deep,s)]);poly(r,[(a,y,c),(b,y,c),(b,y+deep,c),(a,y+deep,c)])
        for (p,q),(u,v) in zip(A,A[1:]):
            poly(r,[(p,y+deep,q),(u,y+deep,v),(u,y,v),(p,y,q)])
            if rise>0: poly(m,[(p,y,q),(u,y,v),(u,y,d),(p,y,d)])
def ring(m,x0,x1,z,rise,w,out=.015,y=0.,n=12):
    """the arch itself, its bricks or stones standing on end"""
    A=arc(x0,x1,z,rise,n);c=((x0+x1)/2,z+rise-((x1-x0)**2/4+rise*rise)/(2*rise));O=[]
    for p,q in A: d=math.hypot(p-c[0],q-c[1]);O.append((c[0]+(p-c[0])*(d+w)/d,c[1]+(q-c[1])*(d+w)/d))
    s=0
    for i in range(n):
        l=math.dist(A[i],A[i+1]);S=SIZE.get(m.split(':')[0],1.);poly(m,[(*A[i][:1],y-out,A[i][1]),(A[i+1][0],y-out,A[i+1][1]),(O[i+1][0],y-out,O[i+1][1]),(O[i][0],y-out,O[i][1])],[(0,s/S),(0,(s+l)/S),(w/S,(s+l)/S),(w/S,s/S)]);s+=l
        poly(m,[(O[i][0],y-out,O[i][1]),(O[i+1][0],y-out,O[i+1][1]),(O[i+1][0],y,O[i+1][1]),(O[i][0],y,O[i][1])]);poly(m,[(A[i][0],y,A[i][1]),(A[i+1][0],y,A[i+1][1]),(A[i+1][0],y-out,A[i+1][1]),(A[i][0],y-out,A[i][1])])
def key(m,x,z,h,w=.2,out=.05,y=0.): poly(m,[(x-w*.38,y-out,z),(x+w*.38,y-out,z),(x+w*.55,y-out,z+h),(x-w*.55,y-out,z+h)]);poly(m,[(x-w*.55,y-out,z+h),(x+w*.55,y-out,z+h),(x+w*.55,y,z+h),(x-w*.55,y,z+h)]);poly(m,[(x-w*.38,y,z),(x-w*.38,y-out,z),(x-w*.55,y-out,z+h),(x-w*.55,y,z+h)]);poly(m,[(x+w*.38,y-out,z),(x+w*.38,y,z),(x+w*.55,y,z+h),(x+w*.55,y-out,z+h)])
def flat_arch(m,x0,x1,z,h,out=.008,y=0.): s=h*.32;S=SIZE.get(m.split(':')[0],1.);poly(m,[(x0,y-out,z),(x1,y-out,z),(x1+s,y-out,z+h),(x0-s,y-out,z+h)],[(0,0),(0,(x1-x0)/S),(h/S,(x1-x0)/S),(h/S,0)])
_R=np.random.default_rng(7)
def room(x0,x1,z0,z1,y,lit=None):
    """behind the glass of an upper floor: curtains or a blind, and a dark room"""
    k=_R.integers(0,6);d=y+.16;w=x1-x0;h=z1-z0;m='lit' if (lit if lit is not None else _R.random()<.16) else 'dark'
    poly(m,[(x0-.1,y+1.1,z0-.1),(x1+.1,y+1.1,z0-.1),(x1+.1,y+1.1,z1+.1),(x0-.1,y+1.1,z1+.1)])
    for a in(x0-.1,x1+.1): q=[(a,y,z0-.1),(a,y+1.1,z0-.1),(a,y+1.1,z1+.1),(a,y,z1+.1)];poly('room',q if a<x0 else q[::-1])
    if k<2: f=.35+.3*_R.random();poly('blind',[(x0,d,z1-h*f),(x1,d,z1-h*f),(x1,d,z1),(x0,d,z1)])
    elif k<5:
        for a,b in((x0,x0+w*.24),(x1-w*.24,x1)):
            n=6
            for i in range(n): u,v=a+(b-a)*i/n,a+(b-a)*(i+1)/n;e=d+(.05 if i%2 else 0);f=d+(0 if i%2 else .05);poly('curtain',[(u,e,z0),(v,f,z0),(v,f,z1),(u,e,z1)])
def sash(x0,x1,z0,z1,nx=3,ny=2,c='white',y=.13,bar=.022,meet=True,sides=.075,lit=None,lower=None):
    """a sliding sash window: its box, the upper sash before the lower one, glazing bars, glass"""
    f=sides;box(c,x0,x0+f,y-.02,y+.1,z0,z1,'bu');box(c,x1-f,x1,y-.02,y+.1,z0,z1,'bu');box(c,x0+f,x1-f,y-.02,y+.1,z1-f,z1,'b');box(c,x0+f,x1-f,y-.05,y+.1,z0,z0+.05,'b')
    a,b,c0,c1=x0+f,x1-f,z0+.05,z1-f;m=(c0+c1)/2
    for z,w,yy,n in((m,c1,y,ny),(c0,m,y+.045,lower if lower is not None else ny)) if meet else ((c0,c1,y,ny),):
        s=.045;box(c,a,a+s,yy,yy+.04,z,w,'b');box(c,b-s,b,yy,yy+.04,z,w,'b');box(c,a+s,b-s,yy,yy+.04,z,z+(s if z>c0 else .08),'b');box(c,a+s,b-s,yy,yy+.04,w-s,w,'b')
        g0,g1=z+(s if z>c0 else .08),w-s
        for i in range(1,nx): u=a+s+(b-a-2*s)*i/nx;box(c,u-bar/2,u+bar/2,yy+.006,yy+.034,g0,g1,'btu')
        for i in range(1,n): u=g0+(g1-g0)*i/n;box(c,a+s,b-s,yy+.008,yy+.034,u-bar/2,u+bar/2,'blr')
        poly('glass',[(a+s,yy+.02,g0),(b-s,yy+.02,g0),(b-s,yy+.02,g1),(a+s,yy+.02,g1)])
    room(x0,x1,z0,z1,y+.1,lit)
def casement(x0,x1,z0,z1,nx,ny,c,y=.1,f=.05,bar=.03,lit=None,bars=(2,3)):
    """metal or oak casements side by side with small panes"""
    box(c,x0,x1,y,y+.06,z0,z0+f,'b');box(c,x0,x1,y,y+.06,z1-f,z1,'b')
    for i in range(nx+1): u=x0+(x1-x0-f)*i/nx;box(c,u,u+f,y,y+.06,z0+f,z1-f,'btu')
    for i in range(1,ny): u=z0+(z1-z0)*i/ny;box(c,x0+f,x1-f,y+.004,y+.056,u-f/2,u+f/2,'blr')
    for i in range(nx):
        a,b=x0+(x1-x0-f)*i/nx+f,x0+(x1-x0-f)*(i+1)/nx
        for j in range(1,bars[0]): u=a+(b-a)*j/bars[0];box(c,u-bar/2,u+bar/2,y+.016,y+.046,z0+f,z1-f,'btu')
    for j in range(1,bars[1]*ny):
        if j%bars[1]: u=z0+(z1-z0)*j/(bars[1]*ny);box(c,x0+f,x1-f,y+.018,y+.044,u-bar/2,u+bar/2,'blr')
    poly('glass',[(x0+f,y+.03,z0+f),(x1-f,y+.03,z0+f),(x1-f,y+.03,z1-f),(x0+f,y+.03,z1-f)]);room(x0,x1,z0,z1,y+.08,lit)
def sill(m,x0,x1,z,out=.07,h=.09,over=.06): box(m,x0-over,x1+over,-out,.1,z-h,z)
def architrave(m,x0,x1,z0,z1,w=.16,out=.05,ears=False):
    for o,e in((w,out),(w*.55,out*1.5)): box(m,x0-o,x0,-e,0,z0,z1+o,'b');box(m,x1,x1+o,-e,0,z0,z1+o,'b');box(m,x0,x1,-e,0,z1,z1+o,'blr')
def cap(m,x0,x1,z,kind='flat',out=.16,h=.5):
    """over a window: a small cornice, and a pediment on it, pointed or round"""
    run(m,x0,x1,[(0,z),(.05,z),(.05,z+.05),(out*.7,z+.09),(out,z+.1),(out,z+.16),(0,z+.19)])
    if kind=='flat': return
    c=(x0+x1)/2;P=[(x0,z+.16),(c,z+.16+h),(x1,z+.16)] if kind=='point' else arc(x0,x1,z+.16,h,14)
    for (a,b),(u,v) in zip(P,P[1:]):
        poly(m,[(a,-.03,z+.16),(u,-.03,z+.16),(u,-.03,v),(a,-.03,b)])
        poly(m,[(a,-out,b),(u,-out,v),(u,-out,v+.09),(a,-out,b+.09)]);poly(m,[(a,-out,b+.09),(u,-out,v+.09),(u,0,v+.11),(a,0,b+.11)]);poly(m,[(a,0,b),(u,0,v),(u,-out,v),(a,-out,b)])
def cornice(m,x0,x1,z,out=.42,h=.5,teeth='dentil'):
    run(m,x0,x1,[(0,z),(.04,z),(.04,z+h*.2),(.1,z+h*.3),(.1,z+h*.52),(out*.8,z+h*.58),(out*.82,z+h*.78),(out,z+h*.95),(out,z+h),(0,z+h+.05)])
    if teeth=='dentil': n=int((x1-x0)/.17);[box(m,x0+(i+.25)*(x1-x0)/n,x0+(i+.75)*(x1-x0)/n,-.1-.07,-.09,z+h*.32,z+h*.5,'bt') for i in range(n)]
    if teeth=='block': n=max(2,round((x1-x0)/.62));[box(m,x0+(i+.5)*(x1-x0)/n-.09,x0+(i+.5)*(x1-x0)/n+.09,-out*.74,-.09,z+h*.3,z+h*.575,'bt') for i in range(n)]
def band(m,x0,x1,z,h=.2,out=.05): box(m,x0,x1,-out,0,z,z+h,'b')
def quoins(m,x,z0,z1,side,h=.3,out=.04):
    n=max(1,round((z1-z0)/h));k=(z1-z0)/n
    for i in range(n): w=.44 if i%2 else .28;a,b=(x,x+w) if side<0 else (x-w,x);box(m,a,b,-out,0,z0+i*k+.008,z0+(i+1)*k-.008,'b')
def parapet(m,top,x0,x1,z,h,d=.3): wall(m,x0,x1,z,z+h);poly(m,[(x1,d,z),(x0,d,z),(x0,d,z+h),(x1,d,z+h)]);box(top,x0-.03,x1+.03,-.06,d+.06,z+h,z+h+.09)
def turned_(m,x,y,z0,prof,n=10):
    C=[(math.cos(2*math.pi*(i+.5)/n),math.sin(2*math.pi*(i+.5)/n)) for i in range(n+1)]
    for (r0,a),(r1,b) in zip(prof,prof[1:]):
        for (c,s),(c2,s2) in zip(C,C[1:]):
            if r0<1e-4 and r1<1e-4: continue
            q=[(x+c*r0,y+s*r0,z0+a),(x+c2*r0,y+s2*r0,z0+a),(x+c2*r1,y+s2*r1,z0+b),(x+c*r1,y+s*r1,z0+b)]
            poly(m,q[1:] if r0<1e-4 else q[:3] if r1<1e-4 else q)
def balusters(m,x0,x1,z,h=.85,y=.12):
    box(m,x0,x1,y-.14,y+.14,z,z+.12);box(m,x0,x1,y-.16,y+.16,z+h-.12,z+h);n=max(1,round((x1-x0)/2.4))
    for i in range(n+1): u=x0+(x1-x0-.4)*i/n;box(m,u,u+.4,y-.15,y+.15,z+.12,z+h-.12,'tu')
    for i in range(n):
        a,b=x0+(x1-x0-.4)*i/n+.4,x0+(x1-x0-.4)*(i+1)/n;k=max(1,int((b-a)/.24))
        for j in range(k): turned_(m,a+(j+.5)*(b-a)/k,y,z+.12,[(.07,0),(.07,.05),(.04,.09),(.085,.24),(.04,h-.42),(.07,h-.3),(.07,h-.24)],6)
def column(m,x,y,z0,z1,r=.3,order='ionic',n=18):
    """a column with its base and capital, a little slimmer at the top"""
    box(m,x-r*1.35,x+r*1.35,y-r*1.35,y+r*1.35,z0,z0+.16);h=z1-z0;t=r*.84
    turned_(m,x,y,z0,[(r*1.3,.16),(r*1.34,.22),(r*1.15,.3),(r*1.2,.36),(r,.42),(r*.99,h*.4),(t,h-.5),(t*1.08,h-.47),(t,h-.44),(t,h-.36),(t*1.25,h-.28),(t*1.3,h-.16)],n);box(m,x-r*1.25,x+r*1.25,y-r*1.25,y+r*1.25,z1-.16,z1)
    if order=='ionic':
        for s in(-1,1):
            for f in(-1,1): ty=y+f*r*.95;C=[(x+s*r*1.02+.17*r/.3*math.cos(a),z1-.3+.17*r/.3*math.sin(a)) for a in np.linspace(0,2*math.pi,15)[:-1]];P=[(u,ty,v) for u,v in C];poly(m,P if f<0 else P[::-1])
            for a in np.linspace(0,2*math.pi,15)[:-1]:
                b=a+2*math.pi/14;k=.17*r/.3;poly(m,[(x+s*r*1.02+k*math.cos(a),y+r*.95,z1-.3+k*math.sin(a)),(x+s*r*1.02+k*math.cos(a),y-r*.95,z1-.3+k*math.sin(a)),(x+s*r*1.02+k*math.cos(b),y-r*.95,z1-.3+k*math.sin(b)),(x+s*r*1.02+k*math.cos(b),y+r*.95,z1-.3+k*math.sin(b))][::-1])
def pilaster(m,x,z0,z1,w=.5,out=.12,order=True):
    box(m,x-w/2-.05,x+w/2+.05,-out-.05,0,z0,z0+.3,'b');box(m,x-w/2,x+w/2,-out,0,z0+.3,z1-.35,'btu')
    run(m,x-w/2-.07,x+w/2+.07,[(out*.9,z1-.35),(out+.03,z1-.33),(out+.03,z1-.27),(out,z1-.25),(out+.05,z1-.13),(out+.09,z1-.12),(out+.09,z1),(0,z1)])
# ---- roofs
def chimney(x,y,z0,z1,m='stock',w=.7,l=1.9,pots=4,band_='stone'):
    box(m,x-w/2,x+w/2,y-l/2,y+l/2,z0,z1-.34,'tu');box(m,x-w/2-.05,x+w/2+.05,y-l/2-.05,y+l/2+.05,z1-.34,z1-.22);box(m,x-w/2-.1,x+w/2+.1,y-l/2-.1,y+l/2+.1,z1-.22,z1-.08);box(band_,x-w/2-.04,x+w/2+.04,y-l/2-.04,y+l/2+.04,z1-.08,z1)
    for i in range(pots): v=y-l/2+(i+.5)*l/pots;turned_('pot',x,v,z1,[(.16,0),(.16,.06),(.125,.1),(.115,.5),(.15,.54),(.15,.6),(.11,.6),(.1,.3)],10)
def pitched(x0,x1,y0,y1,z,rise,m='slate',gable='stock',over=.25):
    """two slopes with the ridge along the street, gable ends on the party walls"""
    c=(y0+y1)/2;s=rise/(c-y0);a=(y0-over,z-over*s);poly(m,[(x0,*a),(x1,*a),(x1,c,z+rise),(x0,c,z+rise)]);poly(m,[(x1,y1,z),(x0,y1,z),(x0,c,z+rise),(x1,c,z+rise)])
    for x,f in((x0,1),(x1,-1)): q=[(x,y1,z),(x,y0,z),(x,c,z+rise)];poly(gable,q[::f])
    box('lead',x0,x1,c-.11,c+.11,z+rise-.05,z+rise+.06,'u');return s
def coped(x,y0,y1,z,rise,m,w=.32,over=.25):
    """a party wall standing over the roofs, with its coping"""
    c=(y0+y1)/2;h=.34
    for s in(-1,1):
        u=x+s*w/2;q=[(u,y0-over,z-.4),(u,c,z+rise+h),(u,y1,z+.1)];poly(m,[(u,y0,z-1),(u,y1,z-1),(u,y1,z+h),(u,c,z+rise+h),(u,y0,z+h)][::s])
    for a,b in(((y0,z+h),(c,z+rise+h)),((c,z+rise+h),(y1,z+h))): poly('stone',[(x-w/2-.04,a[0],a[1]),(x+w/2+.04,a[0],a[1]),(x+w/2+.04,b[0],b[1]),(x-w/2-.04,b[0],b[1])])
    poly(m,[(x-w/2,y0,z-1),(x+w/2,y0,z-1),(x+w/2,y0,z+h),(x-w/2,y0,z+h)])
def mansard(x0,x1,y0,y1,z,h=2.3,back=.9,m='slate',top=1.1):
    y=y0+back;c=(y0+y1)/2;poly(m,[(x0,y0,z),(x1,y0,z),(x1,y,z+h),(x0,y,z+h)]);poly(m,[(x0,y,z+h),(x1,y,z+h),(x1,c,z+h+top),(x0,c,z+h+top)]);poly(m,[(x1,y1,z+h),(x0,y1,z+h),(x0,c,z+h+top),(x1,c,z+h+top)]);poly(m,[(x1,y1,z),(x0,y1,z),(x0,y1,z+h),(x1,y1,z+h)]);box('lead',x0,x1,y-.06,y+.05,z+h-.05,z+h+.07)
def dormer(x,z,w,h,y,slope,c='white',style='flat',nx=3,ny=2):
    """a window in the roof: slope is how far back the roof goes for each metre up"""
    x0,x1=x-w/2,x+w/2;d=y+h*slope+.5
    for a,f in((x0-.1,1),(x1+.1,-1)): poly('lead',[(a,d,z+h+.1),(a,y-.02,z+h+.1),(a,y-.02,z-.15),(a,d,z-.15)][::-f])
    box(c,x0-.1,x0,y-.03,y+.1,z,z+h,'b');box(c,x1,x1+.1,y-.03,y+.1,z,z+h,'b');box(c,x0-.14,x1+.14,y-.1,y+.1,z-.08,z);box(c,x0-.1,x1+.1,y-.03,y+.1,z+h,z+h+.12)
    _M[1]=_M[1]+_M[0]@np.array((0,y-.1,0.));sash(x0,x1,z,z+h,nx,ny,c);_M[1]=_M[1]-_M[0]@np.array((0,y-.1,0.))
    if style=='flat': box('lead',x0-.2,x1+.2,y-.16,d,z+h+.12,z+h+.2)
    elif style=='round':
        A=arc(x0-.18,x1+.18,z+h+.12,w*.2,8)
        for (a,b),(u,v) in zip(A,A[1:]): poly('lead',[(a,y-.16,b),(u,y-.16,v),(u,d,v),(a,d,b)][::1]);poly(c,[(a,y-.12,z+h+.12),(u,y-.12,z+h+.12),(u,y-.12,v),(a,y-.12,b)])
    else:
        r=w*.45
        for s in(-1,1): q=[(x+s*(w/2+.24),y-.2,z+h+.08),(x+s*(w/2+.24),d+r,z+h+.08),(x,d+r,z+h+.12+r),(x,y-.2,z+h+.12+r)];poly('slate',q[::s])
        poly(c,[(x0-.1,y-.1,z+h+.12),(x1+.1,y-.1,z+h+.12),(x,y-.1,z+h+.1+r)])
def pipe(x,z0,z1,c='iron',hopper=True):
    turned_(c,x,-.09,z0,[(.045,0),(.045,z1-z0)],8)
    for z in np.arange(z0+.1,z1,1.8): turned_(c,x,-.09,z,[(.06,0),(.06,.08)],8);box(c,x-.1,x+.1,-.04,0,z+.01,z+.07)
    if hopper: poly_=[(.06,0),(.14,.2),(.14,.3)];turned_(c,x,-.11,z1-.05,poly_,4)
# ---- the front of a shop
def shopfront(x0,x1,c,name,sign,z=3.75,bays=3,door=None,wide=1.9,stall='panel',lights=True,pil=.42,trim=None,deep=1.15,stallh=.55,toplights=5,font='serif',size=.5,cons=True,awning=None):
    """a real shopfront: pilasters with brackets, the fascia leaning out with its name, a cornice; stallrisers, thin mullions, small lights over a
    transom, and the door set back in a lobby with glass on both its sides"""
    t=trim or c;zf0,zf1=z-.95,z-.3;zt=zf0-.62
    for x in(x0,x1-pil):
        box(c,x-.02,x+pil+.02,-.16,.1,0,.42,'b');box(c,x,x+pil,-.12,.1,.42,zf0,'btu');box(t,x+.07,x+pil-.07,-.135,-.12,.55,zf0-.15,'b')
        if cons: run(c,x+.03,x+pil-.03,[(.12,zf0-.05),(.16,zf0+.05),(.18,zf0+.16),(.3,zf0+.4),(.36,zf0+.52),(.36,zf1),(0,zf1)]);box(c,x-.02,x+pil+.02,-.4,0,zf1,zf1+.08)
        else: box(c,x,x+pil,-.16,0,zf0,zf1)
    a,b=x0+pil,x1-pil
    poly(sign,[(a,-.1,zf0),(b,-.1,zf0),(b,-.22,zf1),(a,-.22,zf1)]);poly(c,[(a,.1,zf0),(b,.1,zf0),(b,-.1,zf0),(a,-.1,zf0)]);run(t,a,b,[(.1,zf0),(.14,zf0),(.14,zf0+.05),(.11,zf0+.06)])
    run(c,x0-.02,x1+.02,[(.22,zf1),(.26,zf1+.03),(.34,zf1+.12),(.46,zf1+.16),(.46,zf1+.24),(0,zf1+.3)]);LETTERS.append((name,((a+b)/2,-.175,(zf0+zf1)/2),size,font,math.degrees(math.atan2(.12,zf1-zf0)),b-a-.5,t if t!=c else 'gold',[_M[0].copy(),_M[1].copy()]))
    d=(a+b)/2 if door is None else door;lo,hi=d-wide/2-.45,d+wide/2+.45;L=[]
    if lo-a>.5: L.append((a,lo))
    if b-hi>.5: L.append((hi,b))
    tot=sum(q-p for p,q in L)
    def glaze(p,q,y=0.,n=1):
        if stall=='panel':
            box(c,p,q,y-.04,y+.1,0,stallh,'b');box(t,p,q,y-.07,y+.1,stallh,stallh+.06,'b');k=max(1,round((q-p)/.9));[box(c,p+(i+.12)*(q-p)/k,p+(i+.88)*(q-p)/k,y-.06,y-.04,.14,stallh-.1,'b') for i in range(k)]
        else: box(stall,p,q,y-.03,y+.1,0,stallh,'b');box(t,p,q,y-.07,y+.1,stallh,stallh+.06,'b')
        box(c,p,q,y-.02,y+.07,zf0-.08,zf0,'b');box(c,p,q,y-.03,y+.07,zt-.04,zt+.04,'b')
        for i in range(n+1): u=p+(q-p-.07)*i/n;box(c,u,u+.07,y-.03,y+.07,stallh+.06,zf0-.08,'btu')
        k=max(1,round((q-p)/.42)) if lights else 0
        for i in range(1,k): u=p+(q-p)*i/k;box(c,u-.014,u+.014,y+.0,y+.05,zt+.04,zf0-.08,'btu')
        poly('shopglass',[(p,y+.03,stallh+.06),(q,y+.03,stallh+.06),(q,y+.03,zt-.04),(p,y+.03,zt-.04)]);poly('shopglass',[(p,y+.03,zt+.04),(q,y+.03,zt+.04),(q,y+.03,zf0-.08),(p,y+.03,zf0-.08)])
    for p,q in L: glaze(p,q,0.,max(1,round(bays*(q-p)/tot)))
    # the lobby: its floor of small tiles, glass going back on both sides, two leaves and a light over them
    k=.45
    for s,(u,v) in((1,(lo,d-wide/2)),(-1,(hi,d+wide/2))):
        P=[(u,0.),(v,deep)]
        def face(m,z0,z1,o=0.): q=[(P[0][0]+o*s,P[0][1],z0),(P[1][0]+o*s,P[1][1],z0),(P[1][0]+o*s,P[1][1],z1),(P[0][0]+o*s,P[0][1],z1)];poly(m,q[::s])
        face(c if stall=='panel' else stall,0,stallh);face(c,stallh,stallh+.06,.02);face('shopglass',stallh+.06,zf0-.08);face(c,zf0-.08,zf0,.01);face(c,zt-.03,zt+.03,.012)
    poly('lobby',[(lo,0,.012),(hi,0,.012),(d+wide/2,deep,.012),(d-wide/2,deep,.012)]);poly(c,[(d-wide/2,deep,zf0),(d+wide/2,deep,zf0),(hi,0,zf0),(lo,0,zf0)])
    w0,w1=d-wide/2,d+wide/2;box(c,w0,w0+.07,deep,deep+.1,0,zf0,'bu');box(c,w1-.07,w1,deep,deep+.1,0,zf0,'bu');box(c,w0,w1,deep,deep+.1,2.3,2.38,'b');poly('shopglass',[(w0,deep+.05,2.38),(w1,deep+.05,2.38),(w1,deep+.05,zf0),(w0,deep+.05,zf0)])
    for i in range(2):
        p,q=w0+.07+i*(wide-.14)/2,w0+.07+(i+1)*(wide-.14)/2
        box(c,p,p+.1,deep+.02,deep+.07,.01,2.3,'b');box(c,q-.1,q,deep+.02,deep+.07,.01,2.3,'b');box(c,p+.1,q-.1,deep+.02,deep+.07,.01,.5,'b');box(c,p+.1,q-.1,deep+.02,deep+.07,2.18,2.3,'b');poly('shopglass',[(p+.1,deep+.045,.5),(q-.1,deep+.045,.5),(q-.1,deep+.045,2.18),(p+.1,deep+.045,2.18)]);h=q-.05 if i==0 else p+.05;box('brass',h-.012,h+.012,deep-.03,deep+.02,.95,1.35)
    if awning:
        o,zz=1.5,zf0+.02;n=max(4,round((b-a)/.32))
        for i in range(n): u,v=a+(b-a)*i/n,a+(b-a)*(i+1)/n;m=awning if i%2 else 'canvas';poly(m,[(u,-o,zz-.45),(v,-o,zz-.45),(v,-.2,zz+.12),(u,-.2,zz+.12)]);poly(m,[(u,-o,zz-.66),(v,-o,zz-.66),(v,-o,zz-.45),(u,-o,zz-.45)]);poly('canvas',[(u,-.2,zz+.11),(v,-.2,zz+.11),(v,-o,zz-.46),(u,-o,zz-.46)])
        for x in(a+.05,b-.05): box('iron',x-.015,x+.015,-o,-.05,zz-.47,zz-.44)
    return d,deep
LETTERS=[]
def railing(x0,x1,z,h=.95,y=-.75,c='iron'):
    """a cast-iron balcony rail: thin bars with rings between them"""
    box(c,x0,x1,y-.02,y+.02,z+h-.04,z+h);box(c,x0,x1,y-.012,y+.012,z+.1,z+.125);box(c,x0,x1,y-.012,y+.012,z+h-.24,z+h-.22);n=max(2,round((x1-x0)/.13))
    for i in range(n+1): u=x0+(x1-x0)*i/n;box(c,u-.008,u+.008,y-.008,y+.008,z,z+h-.04,'tu')
    for i in range(0,n-1,2):
        u=x0+(x1-x0)*(i+1)/n;r=.085
        for k in range(8): a,b=math.pi*k/4,math.pi*(k+1)/4;poly(c,[(u+r*math.cos(a),y-.01,z+h-.13+r*math.sin(a)),(u+r*math.cos(b),y-.01,z+h-.13+r*math.sin(b)),(u+(r-.018)*math.cos(b),y-.01,z+h-.13+(r-.018)*math.sin(b)),(u+(r-.018)*math.cos(a),y-.01,z+h-.13+(r-.018)*math.sin(a))][::-1])
