# How the mall's triangles go onto its sheets (mall.py reads this in): cut where a picture starts again, cut small where light is kept in corners.
from mathutils.bvhtree import BVHTree
_d=open(R+'blender/dn.py').read();exec(_d[_d.index('def split('):_d.index('def emit(')])
def emit(zone,t,T,u,seg=0):
    a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1);T,u=T[a>1e-8],u[a>1e-8]
    if not len(T): return
    if t=='GLASS': mat='clear';uv=np.zeros((len(T),3,2))+.5
    else:
        c=KIND[t];mat=c['page']
        if c['kind']=='glass': uv=np.zeros((len(T),3,2))+.5
        elif c['kind']=='own': uv=np.stack([u[:,:,0],1-u[:,:,1]],2)
        else:
            x0,y0,x1,y1=c['at']
            if c['kind']=='plain': uv=np.broadcast_to([(x0+x1)/2,1-(y0+y1)/2],(len(T),3,2)).copy()
            else: T,u=split(T,u);u=np.clip(u,0,1);uv=np.stack([x0+(x1-x0)*u[:,:,0],1-(y0+(y1-y0)*u[:,:,1])],2)
    if seg and mat!='clear': T,uv=fine(T,uv,seg)
    v,f,q=D.setdefault((zone,mat),([],[],[]));n=len(v);v+=[tuple(p) for p in (T-O_).reshape(-1,3).tolist()];f+=[(n+3*i,n+3*i+1,n+3*i+2) for i in range(len(T))];q+=[tuple(p) for p in uv.reshape(-1,2).tolist()]
def tree(T): return BVHTree.FromPolygons(T.reshape(-1,3).tolist(),[(3*i,3*i+1,3*i+2) for i in range(len(T))],all_triangles=True)
_all=None
def visible(T,u):
    """only what some open place can see: walls between the shops' shells, and floors under floors, are never drawn"""
    global _all
    if _all is None: _all=tree(np.concatenate([t for s,n,k,tx,b,t,_ in MR.pieces(only='MilosMallYMAP')]));r=np.random.default_rng(2).normal(size=(40,3));_all=(_all,[Vector(v/np.linalg.norm(v)) for v in r])
    T,u=fine(T,u,9) if len(T)<400 else (T,u);K=np.zeros(len(T),bool);tr,rays=_all
    for i,t in enumerate(T):
        n=np.cross(t[1]-t[0],t[2]-t[0]);l=np.linalg.norm(n)
        if l<1e-9: continue
        n=Vector(n/l)
        for w in((1/3,1/3,1/3),(.8,.1,.1),(.1,.8,.1),(.1,.1,.8)):
            c=Vector(w@t)
            if abs(c.x)<4.6 and c.y>94 and c.z<5.5: K[i]=True;break
            for r in rays:
                d=r if r.dot(n)>0 else -r
                if d.z>-.25 and tr.ray_cast(c+n*.02,d,300)[0] is None: K[i]=True;break
            if K[i]: break
    return T[K],u[K]
def letters(zone,text,cell,at,deg,size,font,deep=.08,mid=True):
    """letters that stand out from a wall: `at` the middle of their foot, looking along deg (0: to -y)"""
    from mathutils.geometry import delaunay_2d_cdt
    cu=bpy.data.curves.new('l','FONT');cu.body=text;cu.size=size;cu.space_character=1.07;cu.font=bpy.data.fonts.load(font,check_existing=True);o=bpy.data.objects.new('l',cu);bpy.context.scene.collection.objects.link(o);C=[]
    # the strokes of a letter lie over each other, where Blender would cut a hole: they are made one
    for sp in o.to_curve(bpy.context.evaluated_depsgraph_get()).splines:
        b=sp.bezier_points;L=[]
        for p,q in zip(b,list(b[1:])+[b[0]]):
            a,c,d,e=(np.array(v[:2]) for v in(p.co,p.handle_right,q.handle_left,q.co));l=e-a;n=4 if max(abs(np.cross(l,c-a)),abs(np.cross(l,d-a)))>1e-4*size*max(np.linalg.norm(l),1e-9) else 1;L+=[(1-t)**3*a+3*(1-t)**2*t*c+3*(1-t)*t*t*d+t**3*e for t in np.arange(n)/n]
        L=[v for k,v in enumerate(L) if np.linalg.norm(v-L[k-1])>1e-5]
        if len(L)>2: C.append(np.array(L))
    o.to_curve_clear();bpy.data.objects.remove(o,do_unlink=True);V=np.concatenate(C);E=[];n=0
    for c in C: E+=[(n+k,n+(k+1)%len(c)) for k in range(len(c))];n+=len(c)
    v,_,f,*_=delaunay_2d_cdt([Vector(p) for p in V],E,[],0,1e-5*size);v=np.array([tuple(p) for p in v]);f=np.array(f);m=v[f].mean(1);turns=np.zeros(len(f),int)
    for c in C: a,b=c,np.roll(c,-1,0);up=(a[None,:,1]<=m[:,None,1])&(b[None,:,1]>m[:,None,1]);dn=(a[None,:,1]>m[:,None,1])&(b[None,:,1]<=m[:,None,1]);left=(b[:,0]-a[:,0])*(m[:,None,1]-a[:,1])-(m[:,None,0]-a[:,0])*(b[:,1]-a[:,1]);turns+=(up&(left>0)).sum(1)-(dn&(left<0)).sum(1)
    f=f[turns!=0];q=v[f];a,b=q[:,1]-q[:,0],q[:,2]-q[:,0];back=a[:,0]*b[:,1]-a[:,1]*b[:,0]<0;f[back]=f[back][:,::-1];wide=np.ptp(V[:,0]);x0=V[:,0].min()+wide/2;at3=lambda k,y:(v[k][0]-x0,y,v[k][1]);T=[tuple(at3(k,-deep) for k in t) for t in f];edge={(t[k],t[(k+1)%3]) for t in f.tolist() for k in range(3)}
    for a,b in edge:
        if (b,a) not in edge: T+=[(at3(a,-deep),at3(a,0),at3(b,0)),(at3(a,-deep),at3(b,0),at3(b,-deep))]
    P=np.array(T);c,s=math.cos(math.radians(deg)),math.sin(math.radians(deg));P=P@np.array([[c,s,0],[-s,c,0],[0,0,1]])+np.array(at,float);emit(zone,cell,P,np.zeros((len(P),3,2)));return wide
