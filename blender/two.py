# The second Zabubus shop, a corner house by the crossroads far up the road: what two_cut.py left of it, in the pictures of two_art.py, its
# own names standing out as letters, panes and doors of its own, paving all round; then its light (ware_bake.py).
#   blender.sh -b --python two.py -- samples [picture x y z tx ty tz]...
# -> Models/two.fbx, two_solid.fbx. x to the east, y to the north, z up; the floor at 0, the middle of the house the origin; its corner with
# the doors looks south-west.
import bpy,math,json,sys,random,time
import numpy as np
from mathutils import Matrix,Vector
R='/root/projects/axe-native/';S=R+'source/store2/';G=S+'out/';CELL={k:v.get('at') for k,v in json.load(open(S+'cells.json')).items()};KIND={k:v for k,v in json.load(open(S+'cells.json')).items()};SIGN={};A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);rnd=random.Random(5)
NAME='two';FILE=dict(floor='two_floor.jpg',pave='../../../unity/Assets/Game/Textures/pave_diff.jpg',glass='../../../unity/Assets/Game/Textures/ware_glass.png',clear='../../../unity/Assets/Game/Textures/ware_glass.png')
import os
for d in('Textures','Models'): os.makedirs(G+d,exist_ok=True)
for f in os.listdir(G):
    if f.startswith('two_') and f.endswith('.jpg'): os.path.exists(G+'Textures/'+f) or os.symlink('../'+f,G+'Textures/'+f)
FILE={k:('../'+v if v.startswith('../') else v) for k,v in FILE.items()}
exec(open(R+'blender/kit.py').read())
K=.85;OX,OY=-2.5,-.45;EAST=13.55
W=lambda x,y,z:((x-OX)*K,(y-OY)*K,z*K)
def both(lo,hi,X=I4): lo,hi=W(*lo),W(*hi);solid(lo,hi,X);solid(lo,hi,X,BLOCK)
# ---- what came with it
z=np.load(S+'cut.npz');at=z['at']
def clip(T,u,ax,lim,below):
    """triangles cut off at a plane"""
    o,q=[],[]
    for t,w in zip(T,u):
        d=(t[:,ax]-lim)*(1 if below else -1);P=[]
        for i in range(3):
            j=(i+1)%3
            if d[i]<=0: P.append((t[i],w[i]))
            if (d[i]<=0)!=(d[j]<=0): k=d[i]/(d[i]-d[j]);P.append((t[i]+(t[j]-t[i])*k,w[i]+(w[j]-w[i])*k))
        for i in range(1,len(P)-1): o.append([P[0][0],P[i][0],P[i+1][0]]);q.append([P[0][1],P[i][1],P[i+1][1]])
    return np.array(o).reshape(-1,3,3),np.array(q).reshape(-1,3,2)
def fine(T,u,s):
    """long edges halved until none is longer than s: the same way on both sides of an edge, so nothing gapes"""
    for _ in range(14):
        e=np.linalg.norm(T-T[:,[1,2,0]],axis=2);k=e.argmax(1);big=e.max(1)>s
        if not big.any(): break
        A_,B_=T[big],u[big];r=np.arange(len(A_));i=k[big];j=(i+1)%3;l=(i+2)%3;m=(A_[r,i]+A_[r,j])/2;n=(B_[r,i]+B_[r,j])/2
        T=np.concatenate([T[~big],np.stack([A_[r,i],m,A_[r,l]],1),np.stack([m,A_[r,j],A_[r,l]],1)]);u=np.concatenate([u[~big],np.stack([B_[r,i],n,B_[r,l]],1),np.stack([n,B_[r,j],B_[r,l]],1)])
    return T,u
ROUND=('weedbudtexture','km_v_barglass1km_v_barglass1_a','white','123456789987','dustygrey');count={}
for i in range(len(at)-1):
    n,t,T,u=str(z['name'][i]),str(z['tex'][i]),z['T'][at[i]:at[i+1]].astype(float),z['u'][at[i]:at[i+1]].astype(float);c=KIND[t];kd=c['kind'];pc=int(z['k'][i])
    if kd=='drop' or not len(T): continue
    if n=='MilosCookies' and pc in(4,5,28): continue          # the windows: panes of our own below
    if n=='CookieDesp' and kd=='glass': continue
    shell=n=='vb_24_bld1';size=np.linalg.norm(T.reshape(-1,3).max(0)-T.reshape(-1,3).min(0))
    if shell: T,u=clip(T,u,0,EAST,True);T,u=clip(T,u,2,-.45,False)
    if not len(T): continue
    if not shell: T[:,:,2]=np.minimum(T[:,:,2],7.1)            # (nothing of the rooms comes up through the roof)
    a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1);T,u=T[a>1e-7],u[a>1e-7]
    zone='out' if shell else 'in' if size>1.0 else 'goods'
    if t in ROUND and size<4.7: zone='round'
    if n=='MilosCookies' and pc in(0,6): zone='front'           # (the wall and the bars the windows sit in)
    if n=='CookieDesp': zone='door_a' if T[:,:,1].mean()>-6.965 else 'door_b'
    if kd=='glass': mat='clear';uv=u
    elif kd in('floor','wood','ceil'): mat=kd;uv=np.stack([u[:,:,0],1-u[:,:,1]],2)
    else:
        mat=c['page'];x0,y0,x1,y1=c['at']
        if kd=='plain': uv=np.broadcast_to([(x0+x1)/2,1-(y0+y1)/2],u.shape).copy()
        else: u=u-np.floor(u.min(1,keepdims=True)+.02);f=np.maximum(u.max(1,keepdims=True),1);u=np.clip(u/f,0,1);uv=np.stack([x0+(x1-x0)*u[:,:,0],1-(y0+(y1-y0)*u[:,:,1])],2)
    if shell and kd=='plain': n_=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);r_=(n_[:,2]>.9*np.linalg.norm(n_,axis=1))&(T[:,:,2].min(1)>6.9);c_=CELL['dark'];uv[r_]=[(c_[0]+c_[2])/2,1-(c_[1]+c_[3])/2]     # the roof
    if size>1.5 and kd!='glass': T,uv=fine(T,uv,2.6 if shell else .8 if n=='MilosCookies' else 1.15)
    count[zone,mat]=count.get((zone,mat),0)+len(T);P=(T-np.array([OX,OY,0]))*K
    for p,q in zip(P.tolist(),uv.tolist()): put(zone,mat,p,[tuple(v) for v in q])
print('P came',count,flush=True)
# ---- what closes it: the cut wall to the east, the way down to the cellar, the wall in the office
def sheet(zone,mat,face,at_,a0,a1,z0,z1,cell='wall',step=.7):
    ax=0 if face[1]=='y' else 1;P=lambda a,h:W(a,at_,h) if ax==0 else W(at_,a,h);p=[P(a0,z0),P(a1,z0),P(a1,z1),P(a0,z1)]
    if face in('+y','-x'): p=[p[1],p[0],p[3],p[2]]
    quad(zone,mat,p,rect(cell) if mat=='props' else tiles(p,(0,0),1.6,(ax,2)),step)
sheet('out','props','+x',EAST,-11.95,10.8,-.45,7.28,'lihtblue',1.5);sheet('in','props','+y',-.6,4.7,6.4,0,4.0)
# ---- panes between the bars, each a quad; doors
def pane(face,at_,a0,a1,z0,z1,zone='panes',mat='glass'):
    ax=0 if face[1]=='y' else 1;P=lambda a,h:W(a,at_,h) if ax==0 else W(at_,a,h);p=[P(a0,z0),P(a1,z0),P(a1,z1),P(a0,z1)]
    if face in('+y','-x'): p=[p[1],p[0],p[3],p[2]]
    put(zone,mat,p,[(0,0),(1,0),(1,1),(0,1)])
PANES=[('-y',-5.14,-16.79,-15.71),('-y',-5.14,-15.59,-14.47),('-y',-5.14,-14.35,-13.25),('-y',-5.14,-13.13,-12.05),('-x',-11.505,-11.02,-9.90),('-x',-11.505,-9.80,-8.77),('-y',-11.4,-10.6,-8.98),('-y',-11.4,-8.84,-7.1),('-y',-11.4,-6.96,-5.26),('-y',-11.4,-5.12,-3.42)]
for f,a,b,c in PANES: pane(f,a,b,c,.12 if f!='-y' or a>-6 else .22,3.26 if f!='-y' or a>-6 else 3.08)
pane('-x',-11.53,-6.86,-5.99,.02,2.10,'door_a');pane('-x',-11.53,-7.95,-7.08,.02,2.10,'door_b')
# ---- its names, as letters that stand out from the wall
MK=np.load(S+'marks.npz')
def outline(m):
    """the edges of a mask as closed lines"""
    g=(np.pad(m,1)>127);H,Wd=g.shape;nx={}
    for (dy,dx),(a,b) in {(0,-1):((0,0),(1,0)),(1,0):((1,0),(1,1)),(0,1):((1,1),(0,1)),(-1,0):((0,1),(0,0))}.items():
        y,x=np.where(g&~np.roll(g,(-dy,-dx),(0,1)))
        for r,c in zip(y.tolist(),x.tolist()): nx.setdefault((r+a[0],c+a[1]),[]).append((r+b[0],c+b[1]))
    L=[]
    while nx:
        s=next(iter(nx));l=[s];q=nx[s].pop();nx[s] or nx.pop(s)
        while q!=s: l.append(q);n=nx[q].pop();nx[q] or nx.pop(q);q=n
        l=np.array(l,float)
        if len(l)<24: continue
        for _ in range(3): l=(np.roll(l,1,0)+2*l+np.roll(l,-1,0))/4
        keep=[0,len(l)//2]
        def cut(a,b):
            if b-a<2: return
            p,q=l[a],l[b%len(l)];s_=l[a+1:b];d=q-p;e=np.abs((s_[:,0]-p[0])*d[1]-(s_[:,1]-p[1])*d[0])/(np.hypot(*d)+1e-9);k=e.argmax()
            if e[k]>.55: keep.append(a+1+k);cut(a,a+1+k);cut(a+1+k,b)
        cut(0,len(l)//2);cut(len(l)//2,len(l));L.append(l[sorted(set(keep))]-1)
    return L
def letters(zone,mark,X,wide,cell,deep=.06,off=.03):
    """X: its middle, x along the words, y up, z out of the wall"""
    m=MK[mark];k=wide/m.shape[1];cu=bpy.data.curves.new('l','CURVE');cu.dimensions='2D';cu.fill_mode='BOTH';cu.extrude=deep/2
    for l in outline(m):
        s=cu.splines.new('POLY');s.points.add(len(l)-1);s.use_cyclic_u=True
        for p,(r,c) in zip(s.points,l): p.co=((c-m.shape[1]/2)*k,(m.shape[0]/2-r)*k,0,1)
    o=bpy.data.objects.new('l',cu);bpy.context.scene.collection.objects.link(o);e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();e.calc_loop_triangles();x0,y0,x1,y1=CELL[cell];uv=((x0+x1)/2,1-(y0+y1)/2);n=0;c=CELL['name_side' if cell=='glow_white' else cell];side=((c[0]+c[2])/2,1-(c[1]+c[3])/2)
    for f in e.loop_triangles:
        v=[e.vertices[i].co+Vector((0,0,off+deep/2)) for i in f.vertices]
        if f.normal.z<-.9: continue                       # (the side to the wall)
        put(zone,'props',[X@p for p in v],[uv if f.normal.z>.5 else side]*3);n+=1
    bpy.data.objects.remove(o);v,f,t=D[zone,'props'];o=len(f)-n;tri=np.array([[v[i] for i in q] for q in f[o:]]);w=np.array(t[-3*n:]).reshape(-1,3,2);del f[o:];del t[-3*n:];del v[-3*n:];tri,w=fine(tri,w,.55)
    for p,q in zip(tri.tolist(),w.tolist()): put(zone,'props',p,[tuple(c) for c in q])
    print('P letters',zone,mark,n,flush=True)
def face(x,y,h,ang): return M(W(x,y,h))@turn(ang)@turn(90,'X')     # ang 0: looks to -y; the words run to +x
letters('names_in','word',face(3.70,-6.05,2.58,-90),3.5*K,'name_blue');letters('names_in','word',face(.84,6.5,2.5,-90),3.5*K,'glow_white',.05,.02)
letters('names_in','icon',face(-5.03,9.20,1.78,0),1.62*K,'name_blue');letters('names_in','icon',face(-1.66,1.6,3.42,-90),1.14*K,'name_blue',.04,.02)
letters('names','word',face(6.9,-11.83,3.25,0),6.4*K,'glow_white',.09,.03);a=math.degrees(math.atan2(-2.05,1.75));letters('names','word',face(-16.17,-8.82,4.72,a),3.9*K,'name_ink',.12,.05)
letters('names_in','icon',M(W(-6.32,-3.06,4.02))@turn(180,'X')@turn(52),2.9*K,'glow_white',.02,.0)
p=[W(-10.4,4.0,0),W(1.06,4.0,0),W(1.06,9.45,0),W(-10.4,9.45,0)];quad('in','floor',p,tiles(p,(0,0),2.2,(0,1)),.75)
# ---- paving round it, level with the floor to within a step one does not feel
PX,PY=(-18.54,EAST),(-12.0,11.15);RIM=3.4;LOW=-.03/K
xs=[PX[0]-RIM,-18.05,-16.85,-11.5,EAST,EAST+RIM];ys=[PY[0]-RIM,-11.75,-11.42,-5.13,11.0,PY[1]+RIM]
for a,b in zip(xs,xs[1:]):
    for c,d in zip(ys,ys[1:]):
        if a>=-18.05 and b<=EAST and c>=-5.13 and d<=11 or a>=-11.5 and b<=EAST and c>=-11.75 and d<=-5.13: continue
        p=[W(a,c,LOW),W(b,c,LOW),W(b,d,LOW),W(a,d,LOW)];quad('ground','pave',p,tiles(p,(0,0),3,(0,1)),.8)
ground_=D.pop(('ground','pave'))      # (it only throws light: the slabs themselves are laid by the game, as all its pavements are: Paving.cs)
both((xs[0],ys[0],-.5),(xs[-1],ys[-1],LOW))
# ---- what is solid
both((-17,-5.15,LOW),(4,11,0));both((-11.5,-11.5,LOW),(4,-5.1,0));both((1.3,-.7,LOW),(7.2,6.2,0))
H=7.28;C=4.12
for lo,hi in(((-18.1,-5.2,0),(-16.86,11.1,H)),((-18.1,9.24,0),(EAST,11.05,H)),((-17,3.86,0),(-10.32,9.3,C)),((-10.4,3.86,0),(-8.38,4.22,C)),((.84,-.7,0),(1.38,11,C)),((-2.2,3.96,0),(1.3,4.16,C)),((1.3,6.1,0),(EAST,11,H)),((7.15,-.7,0),(EAST,6.2,H)),((2.98,-.72,0),(EAST,-.52,C)),((1.3,-.72,0),(1.68,-.52,C)),((1.68,-.72,2.55),(2.98,-.52,C)),((3.70,-11.85,0),(EAST,-.6,H)),
    ((-11.6,-11.6,0),(-10.62,-11.02,C)),((-3.42,-11.7,0),(3.75,-10.05,C)),((-10.62,-11.6,0),(-3.42,-11.35,.2)),((-12.02,-5.25,0),(-11.45,-5.88,C)),((-11.62,-8.75,0),(-11.45,-8.04,C)),((-11.62,-9.9,0),(-11.45,-9.8,C)),
    ((-17,-5.2,3.3),(-11.45,-5.05,H)),((-11.62,-11.6,3.3),(-11.45,-5.1,H)),((-11.6,-11.7,3.1),(-3.3,-11.3,H)),((-3.4,-11.75,C),(3.75,-11.4,H)),
    ((-17,-5.2,4.08),(4,11,4.36)),((-11.5,-11.5,4.08),(4,-5.1,4.36)),((1.3,-.7,3.86),(7.2,6.2,4.1)),
    ((-17.9,-6.6,3.45),(-11.5,-5.1,5.7)),((-17.2,-8.1,3.45),(-11.5,-6.6,5.7)),((-15.8,-9.5,3.45),(-11.5,-8.1,5.7)),((-14.2,-10.7,3.45),(-11.5,-9.5,5.7)),
    ((.57,-8.48,0),(1.49,-6.82,.81)),((.6,-6.86,0),(1.27,-2.93,.92)),((3.0,-9.68,0),(3.7,-2.8,.74)),((-10.6,-9.3,0),(-9.2,-8.45,1.15)),((-10.0,-8.95,0),(-7.5,-7.9,1.15)),((-8.3,-9.3,0),(-6.85,-8.45,1.15)),((-10.92,-9.56,0),(-9.9,-8.9,1.15)),((-7.6,-9.56,0),(-6.54,-8.9,1.15)),
    ((-8.45,8.72,0),(-7.1,9.3,1.2)),((-3.45,8.72,0),(-1.3,9.45,1.2)),((3.25,2.25,0),(4.35,5.6,.8)),((6.1,2.7,0),(7.1,3.35,.8)),((6.1,4.45,0),(7.1,5.1,.8)),((6.65,.4,0),(7.1,2.8,1.3)),((6.5,3.35,0),(7.1,4.5,.8)),((4.3,5.55,0),(7.15,6.1,2.2)),((-17.1,.4,0),(-16.4,3.9,C)),((-16.6,2.7,0),(-15.4,3.9,C)),((-1.64,-.74,2.75),(1.3,4.06,4.3))):
    lo,hi=[min(a,b) for a,b in zip(lo,hi)],[max(a,b) for a,b in zip(lo,hi)];both(lo,hi)
# over the doors: as it is seen for what flies, and higher for him, who would not get his head under it with the step up from the slabs
solid(W(-11.62,-8.1,2.32),W(-11.45,-5.85,C));solid(W(-11.62,-8.1,2.72),W(-11.45,-5.85,C),I4,BLOCK)
for x,y in((-8.70,6.52),(-1.70,6.52),(-5.78,.95),(-14.0,-.85),(-9.38,-2.83)):
    for a in(0,22.5,45,67.5):
        X=M(W(x,y,0))@turn(a)
        for s in(1,-1): w_,h_=(.835*K,.17*K) if s>0 else (.17*K,.835*K);solid((-w_,-h_,0),(w_,h_,.89*K),X)
    for a in(0,45): solid((-.70*K,-.70*K,0),(.70*K,.70*K,.89*K),M(W(x,y,0))@turn(a),BLOCK)
for a,b in(((1.1,-.1),(.85,-1.15)),((.85,-1.15),(.3,-2.3))):
    p,q=Vector(W(*a,0)),Vector(W(*b,0));d=q-p;X=M((p+q)/2)@turn(math.degrees(math.atan2(d.y,d.x)))
    for to in(SOLID,BLOCK): solid((-d.length/2-.05,-.14,0),(d.length/2+.05,.14,C*K),X,to)
# ---- light
SCREENS=(('123456789987',2.0),('glow_white',1.15),('glow_blue',1.6),('km_v_fbicomputer1',1.2));CUT=('sign',);SOFT=lambda z,k:True if z=='round' else .6 if z in('goods','in','front','names','names_in') and k in('props','goods','clear') else False
def LIGHTS():
    L=[(-14,-2,1),(-9.3,-2.8,1),(-5.8,1,1),(-2.2,-3,1),(-8.7,6.5,1),(-3,6.5,1),(-9,-8,1),(-4.5,-7.5,1),(1.9,-3.2,.8),(1.9,-7.4,.9),(-10.5,1.2,.8),(-8.7,8.2,.7),(-1.5,8.2,.7),(-5.2,7.4,.8),(4.3,2.8,1)]
    for i,(x,y,p) in enumerate(L): X=W(x,y,3.72 if i==14 else 4.0);lamp(f'l{i}','AREA',X,118*p,(1,.965,.92),shape='RECTANGLE',size=1.5,size_y=1.5)
    q=bpy.data.meshes.new('g');q.from_pydata(ground_[0],[],ground_[1]);m=bpy.data.materials.new('g');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs[0].default_value=(.20,.19,.18,1);q.materials.append(m);bpy.context.scene.collection.objects.link(bpy.data.objects.new('g',q))
    lamp('door','AREA',W(-14,-7.6,3.5),60,(1,.95,.88),shape='RECTANGLE',size=2,size_y=2)
E_=globals().get('E_');print('P two',sum(len(f) for v,f,t in D.values()),'faces',{k:len(f) for k,(v,f,t) in D.items()},len(SOLID),flush=True)
if SPP==0:
    # only what is solid: looked over against what is seen, and written
    q=np.array([c for (z_,k),(v,f,t) in D.items() if z_ in('in','front','goods','round','names_in') for g in f for p in [[v[i] for i in g]] for c in [*p,[sum(a)/len(p) for a in zip(*p)]]]);q=q[(q[:,2]>.18)&(q[:,2]<1.55)];hit=np.zeros(len(q),bool)
    for s in SOLID:
        s=np.array(s).reshape(6,4,3);n=np.cross(s[:,1]-s[:,0],s[:,2]-s[:,0]);n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-12;hit|=(((q[:,None,:]-s[None,:,0,:])*n[None]).sum(2)<.07).all(1)
    c=np.round(q[~hit]/np.array([.5,.5,2])).astype(int);u_,i_,m_=np.unique(c[:,:2],axis=0,return_index=True,return_counts=True);print('P loose of any solid',(~hit).sum(),'of',len(q))
    for a_,m in sorted(zip(u_.tolist(),m_.tolist()),key=lambda x:-x[1])[:22]: w_=q[~hit][(c[:,:2]==a_).all(1)];print('P at',w_.min(0).round(2).tolist(),w_.max(0).round(2).tolist(),m)
    for n,S_ in(('stops',SOLID),('block',BLOCK)):
        q=bpy.data.meshes.new(n);v=[p for s in S_ for p in s];q.from_pydata(v,[],[(i,i+1,i+2,i+3) for i in range(0,len(v),4)]);o=bpy.data.objects.new(n,q);bpy.context.scene.collection.objects.link(o);o.select_set(True)
    for o in bpy.context.scene.collection.objects: o.select_set(o.name in('stops','block'))
    bpy.ops.export_scene.fbx(filepath=G+'Models/two_solid.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF',path_mode='STRIP');print('P solids',len(SOLID),len(BLOCK));sys.exit()
exec(open(R+'blender/ware_bake.py').read())
