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
    cu=bpy.data.curves.new('l','FONT');cu.body=text;cu.size=size;cu.extrude=deep/2;cu.bevel_depth=.006;cu.resolution_u=3;cu.font=bpy.data.fonts.load(font);o=bpy.data.objects.new('l',cu);bpy.context.scene.collection.objects.link(o);e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();e.calc_loop_triangles();v=np.array([p.co[:] for p in e.vertices]);f=np.array([t.vertices[:] for t in e.loop_triangles]);bpy.data.objects.remove(o,do_unlink=True)
    wide=np.ptp(v[:,0]);P=np.stack([v[:,0]-v[:,0].min()-wide/2,-deep/2-v[:,2],v[:,1]],1)[f];c,s=math.cos(math.radians(deg)),math.sin(math.radians(deg));P=P@np.array([[c,s,0],[-s,c,0],[0,0,1]])+np.array(at,float);emit(zone,cell,P,np.zeros((len(P),3,2)));return wide
