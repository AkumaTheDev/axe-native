# The dispensary's outside, built new after its own look: blue panels all round, a rounded canopy with the neon name over the door,
# a parapet and a flat roof. Places are metres in the building's own straight axes, its door at the middle.
import json,math,os
import numpy as np
from mathutils import Vector,Matrix
SW,SE,JOG,NE,NW,WS,IN=(.80,-5.55),(14.45,-5.55),(14.45,1.35),(14.85,17.3),(-5.85,17.3),(-5.85,.70),(.80,.70)
LINE=[SW,SE,JOG,(14.85,1.35),NE,NW,WS,IN];LOW,TOP,ROOF=-.6,6.35,6.10;PANEL=1.64
def textures(S):
    # two by two panels: a flat blue with bevelled joints, and their normals; roof felt; plain white and black
    from numpy.random import default_rng
    import bpy
    r=default_rng(3);N=1024;y,x=np.mgrid[0:N,0:N];h=np.ones((N,N));e=np.minimum(np.minimum(x%512,511-x%512),np.minimum(y%512,511-y%512)).astype(float)
    h=np.clip(e/7,0,1);h=h*h*(3-2*h)
    def soft(n,k):
        a=r.standard_normal((n,n));a=np.kron(a,np.ones((N//n,N//n)))
        for _ in range(3):
            for ax in(0,1): c=np.cumsum(np.concatenate([a.take(range(N-k,N),ax),a,a.take(range(k),ax)],ax),ax);a=(c.take(range(2*k,N+2*k),ax)-c.take(range(0,N),ax))/(2*k)
        return a/a.std()
    cloud=soft(16,40)*.018+soft(128,5)*.012+r.standard_normal((N,N))*.008;tone=np.kron(np.array([[.012,-.01],[-.014,.01]]),np.ones((512,512)))
    c=np.array([.118,.525,.79])[None,None]*(1+cloud+tone)[...,None]*(.42+.58*h)[...,None]
    def save(n,A,data=False):
        im=bpy.data.images.new(n,A.shape[1],A.shape[0],alpha=False);p=np.ones((*A.shape[:2],4),np.float32);p[...,:3]=np.clip(A,0,1);im.pixels.foreach_set(p.ravel());im.filepath_raw=S+'tex/'+n+'.png';im.file_format='PNG';im.save();bpy.data.images.remove(im)
    save('out_blue',c);H=h*5+cloud*14;dx=np.roll(H,-1,1)-np.roll(H,1,1);dy=np.roll(H,-1,0)-np.roll(H,1,0);n=np.stack([-dx*.5,-dy*.5,np.ones_like(H)*1.6],2);n/=np.linalg.norm(n,axis=2,keepdims=True);save('out_blue_n',n*.5+.5)
    save('out_roof',(.36+soft(32,18)*.03+soft(256,3)*.03+r.standard_normal((N,N))*.02)[...,None]*np.array([1,1,1.02])[None,None])
    save('out_white',(.80+soft(16,40)*.015+r.standard_normal((N,N))*.006)[...,None]*np.array([1,1,1])[None,None]);save('out_black',np.full((8,8,3),.018))
class Out:
    def __init__(s): s.q={}
    def quad(s,tex,p,flip=False,smooth=None):
        p=[Vector(a) for a in p];n=(p[1]-p[0]).cross(p[2]-p[0]).normalized()
        if flip: p.reverse();n=-n
        g=s.q.setdefault(tex,dict(tex=tex,v=[],n=[],uv=[],idx=[]));o=len(g['v'])
        side=max(range(3),key=lambda i:abs(n[i]));along=Vector((-n.y,n.x,0)).normalized() if side<2 else None
        for i,a in enumerate(p):
            g['v'].append(tuple(a));g['n'].append(tuple(smooth[i] if smooth else n))
            u=(a.dot(along),a.z) if along else (a.x,a.y);g['uv'].append((u[0]/PANEL,1-u[1]/PANEL))
        for i in range(1,len(p)-1): g['idx']+=[o,o+i,o+i+1]
    def level(s,tex,p,z,up):
        # any flat outline, its corners shared by its triangles
        from mathutils.geometry import tessellate_polygon
        g=s.q.setdefault(tex,dict(tex=tex,v=[],n=[],uv=[],idx=[]));o=len(g['v'])
        for a in p: g['v'].append((*a,z));g['n'].append((0,0,1 if up else -1));g['uv'].append((a[0]/PANEL,1-a[1]/PANEL))
        for t in tessellate_polygon([[Vector((*a,0)) for a in p]]):
            a,b,c=[p[i] for i in t];cross=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]);g['idx']+=[o+i for i in (t if (cross>0)==up else t[::-1])]
    def box(s,tex,a,b):
        for i in range(3):
            j,k=(i+1)%3,(i+2)%3
            for e in(a,b):
                p=[]
                for u,w in((a,a),(b,a),(b,b),(a,b)): c=[0,0,0];c[i]=e[i];c[j]=u[j];c[k]=w[k];p.append(c)
                s.quad(tex,p,e is a)
    def wall(s,a,b,holes=(),deep=.4):
        a,b=Vector((*a,0)),Vector((*b,0));L=(b-a).length;d=(b-a)/L;back=Vector((-d.y,d.x,0))*deep
        U=sorted({0,L,*[u for h in holes for u in h[:2]]});Z=sorted({LOW,TOP,*[z for h in holes for z in h[2:]]})
        full=lambda i,j:0<=i<len(U)-1 and 0<=j<len(Z)-1 and not any(h[0]<=(U[i]+U[i+1])/2<=h[1] and h[2]<=(Z[j]+Z[j+1])/2<=h[3] for h in holes)
        P=lambda u,z,k=0:a+d*u+Vector((0,0,z))+back*k
        for i in range(len(U)-1):
            for j in range(len(Z)-1):
                if not full(i,j): continue
                u,U1,z,Z1=U[i],U[i+1],Z[j],Z[j+1];s.quad('out_blue',[P(u,z),P(U1,z),P(U1,Z1),P(u,Z1)])
                # the depth of the openings, in white
                if i and not full(i-1,j): s.quad('out_white',[P(u,z,1),P(u,z),P(u,Z1),P(u,Z1,1)])
                if i<len(U)-2 and not full(i+1,j): s.quad('out_white',[P(U1,z),P(U1,z,1),P(U1,Z1,1),P(U1,Z1)])
                if j and not full(i,j-1): s.quad('out_white',[P(u,z,1),P(U1,z,1),P(U1,z),P(u,z)])
                if j<len(Z)-2 and not full(i,j+1): s.quad('out_white',[P(u,Z1),P(U1,Z1),P(U1,Z1,1),P(u,Z1,1)])
def moved(line,by):
    # the outline pushed outwards
    out=[];n=len(line)
    for i in range(n):
        p,q,r=[Vector(line[(i+k)%n]) for k in(-1,0,1)];a,b=(q-p).normalized(),(r-q).normalized();m,o=Vector((a.y,-a.x)),Vector((b.y,-b.x));out.append(tuple(q+(m+o)/(1+m.dot(o))*by))
    return out
def build():
    o=Out();hi=3.88;SILL=.40
    o.wall(SW,SE,[(.35,4.92,SILL,hi),(4.92,6.15,-.02,hi),(6.98,12.85,SILL,hi)],.38);o.wall(SE,JOG,[(.69,6.69,SILL,hi)],.40);o.wall(JOG,(14.85,1.35));o.wall((14.85,1.35),NE);o.wall(NE,NW);o.wall(NW,WS)
    o.wall(WS,IN,[(.90,5.11,SILL,hi),(5.50,6.65,-.02,3.94)],.38);o.wall(IN,SW,[(0,1.08,-.02,3.94),(1.56,5.63,SILL,hi)],.32)
    # over the door
    a,b=Vector((-.71,.95,0)),Vector((1.06,-.82,0));k=Vector((.055,.055,0));l,h=Vector((0,0,2.44)),Vector((0,0,3.9))
    o.quad('out_blue',[a+l,b+l,b+h,a+h]);o.quad('out_white',[b+k+l,a+k+l,a+k+h,b+k+h]);o.quad('out_white',[a+k+l,b+k+l,b+l,a+l])
    # the posts the doors hang on, their backs, and a dark frame round the opening
    o.quad('out_white',[(-.35,1.08,-.02),(-.37,1.08,-.02),(-.37,1.08,hi),(-.35,1.08,hi)]);o.quad('out_white',[(1.12,-.40,-.02),(1.12,-.38,-.02),(1.12,-.38,hi),(1.12,-.40,hi)])
    o.box('out_black',(-.47,.63,-.02),(-.35,.75,2.44));o.box('out_black',(.61,-.50,-.02),(.82,-.38,2.44))
    t=[(-.52,.73),(.71,.73),(.71,-.52)];o.quad('out_black',[(*p,2.386) for p in t]);o.quad('out_black',[(*p,2.44) for p in t],True)
    for p,q in zip(t,t[1:]+t[:1]): o.quad('out_black',[(*q,2.386),(*p,2.386),(*p,2.44),(*q,2.44)])
    # canopy
    A,B,R=3.90,4.62,4.12;arc=[]
    for i in range(29): t=i/28*math.pi/2;c,q=math.cos(t),math.sin(t);arc.append((-1.6-R*c**.8,-1.3-R*q**.8,Vector((-c**1.2,-q**1.2,0)).normalized()))
    arc=[(-5.72,.70,Vector((-1,0,0)))]+arc+[(.80,-5.42,Vector((0,-1,0)))];run=0
    for p,q in zip(arc,arc[1:]):
        n=[p[2],q[2],q[2],p[2]];o.quad('out_blue',[(*p[:2],A),(*q[:2],A),(*q[:2],B),(*p[:2],B)],smooth=n);g=o.q['out_blue'];L=math.dist(p[:2],q[:2])
        g['uv'][-4:]=[((run+(L if e else 0))/PANEL,1-z/PANEL) for e,z in((0,A),(1,A),(1,B),(0,B))];run+=L
    rim=[p[:2] for p in arc]
    o.quad('out_white',[(.80,.70,A)]+[(*p,A) for p in rim[::-1]]);o.quad('out_roof',[(.80,.70,B)]+[(*p,B) for p in rim])
    # parapet cap and roof
    e,i=moved(LINE,.10),moved(LINE,-.42);C=TOP+.13;n=len(LINE)
    for j in range(n):
        p,q,r,t,u,w=e[j],e[(j+1)%n],i[(j+1)%n],i[j],LINE[j],LINE[(j+1)%n]
        o.quad('out_blue',[(*p,TOP),(*q,TOP),(*q,C),(*p,C)]);o.quad('out_blue',[(*p,C),(*q,C),(*r,C),(*t,C)]);o.quad('out_blue',[(*r,ROOF),(*t,ROOF),(*t,C),(*r,C)]);o.quad('out_blue',[(*u,TOP),(*w,TOP),(*q,TOP),(*p,TOP)])
    for x0,x1,y0,y1 in((-5.6,.9,.95,17.1),(.9,14.2,-5.3,17.1),(14.2,14.6,1.6,17.1)): o.quad('out_roof',[(x0,y0,ROOF),(x1,y0,ROOF),(x1,y1,ROOF),(x0,y1,ROOF)])
    return list(o.q.values())
# every window: where its wall starts, the way along it, the way in, how deep the glass sits, the opening, and where its bars stand
WINDOWS=[((-5.85,.70),(1,0),(0,1),.40,(.90,5.11),(1.98,3.04,4.09)),((.80,.70),(0,-1),(1,0),.34,(1.56,5.63),(2.60,3.625,4.64)),
    ((.80,-5.55),(1,0),(0,1),.41,(.35,4.92),(1.44,2.625,3.81)),((.80,-5.55),(1,0),(0,1),.41,(6.98,12.85),(8.19,9.37,10.55,11.725)),
    ((14.45,-5.55),(0,1),(-1,0),.43,(.69,6.69),(1.95,3.135,4.32,5.495))]
CEIL,HI=3.932,3.88
def inside():
    # what came one-sided, twice over or in loose triangles, built new in its own place: frames, glass, pillars, the wall over the door,
    # the ceiling and the counter. Gives what is seen, what of it is solid too, and a thick block for every pane.
    o,s=Out(),Out();panes=[]
    def block(w,u0,u1,d0,d1,z0,z1):
        (x,y),t,n=w[:3];p=[(x+t[0]*u+n[0]*d,y+t[1]*u+n[1]*d) for u,d in((u0,d0),(u1,d1))]
        return tuple(min(q[i] for q in p) for i in(0,1))+(z0,),tuple(max(q[i] for q in p) for i in(0,1))+(z1,)
    def glass(w,u0,u1,z0,z1,d):
        a,b=block(w,u0,u1,d,d,z0,z1);o.quad('shell_win',[(a[0],a[1],z0),(b[0],b[1],z0),(b[0],b[1],z1),(a[0],a[1],z1)])
    for w in WINDOWS:
        g,(u0,u1),bars=w[3:];f=lambda *a:o.box('shell_metal',*block(w,a[0],a[1],g-.07,g+.05,a[2],a[3]))
        rows=((.33,.50),(2.15,2.21),(3.82,HI))
        for z in rows: f(u0,u1,*z)
        edge=[(u0,u0+.06)]+[(b-.03,b+.03) for b in bars]+[(u1-.06,u1)]
        for z0,z1 in((.50,2.15),(2.21,3.82)):
            for e in edge: f(*e,z0,z1)
            for p,q in zip(edge,edge[1:]): glass(w,p[1],q[0],z0,z1,g)
        panes.append(block(w,u0,u1,.01,g+.05,.46,3.80))
    # over the side door
    w=WINDOWS[2];f=lambda *a:o.box('shell_metal',*block(w,a[0],a[1],.34,.46,a[2],a[3]))
    f(4.92,6.15,2.385,2.46);f(4.92,6.15,3.82,HI);f(4.92,4.98,2.46,3.82);f(6.09,6.15,2.46,3.82);glass(w,4.98,6.09,2.46,3.82,.41)
    panes.append(block(w,4.92,6.15,.01,.46,2.42,3.80))
    # what it shuts against, and the pillar beside it out to both openings
    for a,b in(((5.70,-5.17,-.02),(5.765,-5.116,2.39)),((6.905,-5.17,-.02),(6.965,-5.116,2.39)),((5.765,-5.17,2.335),(6.905,-5.116,2.39))): o.box('shell_metal',a,b)
    for q in(o,s): q.box('shell_wall',(6.956,-5.175,-.02),(7.785,-5.02,CEIL))
    # white all round the windows inside, up to their frames
    for i,(w,sides) in enumerate(zip(WINDOWS,((1,0),(0,1),(1,0),(0,1),(1,1)))):
        g,(u0,u1)=w[3:5];f=lambda *a:o.box('shell_wall',*block(w,a[0],a[1],g-.05,g+.045,a[2],a[3]))
        if sides[0]: f(u0-.12,u0,.30,CEIL)
        if sides[1]: f(u1,u1+.12,.30,CEIL)
        f(u0,u1,HI,CEIL)
    # the side door: it hangs at its right edge and swings in (Sites.cs), so it has pictures of its own to be told by
    X0,X1,YO,YI=5.724,6.946,-5.11,-5.03
    for a,b in(((X0,YO,.03),(X0+.11,YI,2.38)),((X1-.11,YO,.03),(X1,YI,2.38)),((X0+.11,YO,.03),(X1-.11,YI,.29)),((X0+.11,YO,2.27),(X1-.11,YI,2.38))): o.box('side_metal',a,b)
    o.quad('side_glass',[(X0+.11,-5.07,.29),(X1-.11,-5.07,.29),(X1-.11,-5.07,2.27),(X0+.11,-5.07,2.27)])
    for k in(-1,1):
        near,mid,far=(YO,YO-.035,YO-.055) if k<0 else(YI,YI+.035,YI+.055)
        for z0,z1,e in((.98,1.0,near),(1.20,1.22,near),(1.0,1.20,mid)): o.box('side_black',(X0+.045,min(e,far),z0),(X0+.065,max(e,far),z1))
    for q in(o,s): q.box('shell_wall',(-.74,1.08,-.02),(-.37,1.37,CEIL));q.box('shell_wall',(1.12,-.86,-.02),(1.41,-.40,CEIL))
    # the curved wall over the door, its lower edge flared, and what is seen of it from below
    c=[(1.35,-.40),(1.37,-.30),(1.29,.27),(1.0,.77),(.53,1.11),(-.03,1.25),(-.37,1.20)];n=[]
    for i in range(len(c)):
        p,q=c[max(i-1,0)],c[min(i+1,len(c)-1)];v=Vector((q[1]-p[1],p[0]-q[0],0));n.append(v.normalized())
    low=[(p[0]+m.x*.033,p[1]+m.y*.033) for p,m in zip(c,n)]
    for i in range(len(c)-1):
        N=[n[i],n[i+1],n[i+1],n[i]]
        o.quad('shell_wall',[(*c[i],2.55),(*c[i+1],2.55),(*c[i+1],CEIL),(*c[i],CEIL)],smooth=N);o.quad('shell_wall',[(*low[i],2.41),(*low[i+1],2.41),(*c[i+1],2.55),(*c[i],2.55)],smooth=N)
    o.quad('shell_wall',[(.70,.72,2.41),(-.37,.72,2.41)]+[(*p,2.41) for p in low[::-1]]+[(.70,-.40,2.41)])
    # one ceiling, up to where the lower one begins
    o.level('shell_wall',[(14.45,4.6),(-5.3,4.6),(-5.3,.80),(-.72,.80),(-.72,1.35),(-.385,1.35)]+[(-.385,1.17),(.50,1.05),(.95,.72),(1.27,-.415),(1.39,-.415),(1.39,-.84),(.84,-.84),(.84,-5.4),(14.45,-5.4)],CEIL,False)
    # the lamp beside the side door
    for a,b in(((7.31,-5.77,1.15),(7.49,-5.55,1.35)),((7.33,-5.75,1.35),(7.48,-5.55,2.21)),((7.31,-5.77,2.21),(7.49,-5.55,2.40))): o.box('shell_wall',a,b)
    # the counter: one top, a lit edge all round, closed fronts with their posts
    def way(p,z0,z1,tex):
        for a,b in zip(p,p[1:]+p[:1]): o.quad(tex,[(*a,z0),(*b,z0),(*b,z1),(*a,z1)])
    x,X,y,Y,ix,iy=1.04,5.73,12.05,14.07,1.93,12.94;ell=lambda e:[(ix-e,iy-e),(ix-e,Y-e),(x+e,Y-e),(x+e,y+e),(X-e,y+e),(X-e,iy-e)]
    T=ell(0);o.level('shell_t3',T,.75,True);way(T,.70,.75,'shell_neon');o.level('shell_km_v_offtable',T,.70,False);way(ell(.04),.0,.70,'shell_t1')
    for a,b in((1.05,1.14),(1.84,1.93),(3.68,3.84),(5.60,5.69)): o.box('shell_t2',(a,12.062,0),(b,12.10,.70))
    return list(o.q.values()),list(s.q.values()),panes
def leaf(G,at,second,long):
    # a door straightened, its hinge at the edge of its post, made as long as its opening; its pictures keep their shape
    L=1.312;e=.14;k=(long-2*e)/(L-2*e);out=[]
    def S(x): return x if x<e else long-(L-x) if x>L-e else e+(x-e)*k
    turn=(lambda x,y:(y,-x)) if second else (lambda x,y:(-x,-y))
    for g in G:
        V=[];P=[((.01-x)*.8,y*.8,z*.8+1.09) for x,y,z in g['v']]
        if g['tex']=='door_bud':
            cut=(min(p[2] for p in P)+max(p[2] for p in P))/2;mid=[]
            for up in(0,1): z=[p[2] for p in P if (p[2]>cut)==up];mid.append((min(z)+max(z))/2)
            P=[(long/2+(a-L/2)*k,w,mid[z>cut]+(z-mid[z>cut])*k) for a,w,z in P]
        else: P=[(S(a),w,z) for a,w,z in P]
        for a,w,z in P: V.append((at[0]+w-.032,at[1]+a,z) if second else (at[0]+a,at[1]-w-.032,z))
        out.append(dict(g,v=V,n=[(*turn(n[0],n[1]),n[2]) for n in g['n']]))
    return out
def fit(ang): return Matrix.Rotation(math.radians(ang),4,'Z')
