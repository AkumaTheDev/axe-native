# What the buildings are put together with (ware.py, drip.py): sheets, boxes, turned things and signs, gathered by part and picture.
# Wants CELL, SIGN and rnd; read in with exec.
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
