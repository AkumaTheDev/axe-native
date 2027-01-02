# The second Zabubus shop, a corner house by the crossroads far up the road: what two_cut.py left of it, in the pictures of two_art.py, its
# own names standing out as letters, panes and doors of its own, paving all round; then its light (ware_bake.py).
#   blender.sh -b --python two.py -- samples [picture x y z tx ty tz]...
# -> Models/two.fbx, two_solid.fbx. x to the east, y to the north, z up; the floor at 0, the middle of the house the origin; its corner with
# the doors looks south-west.
import bpy,math,json,sys,random,time
import numpy as np
from mathutils import Matrix,Vector
R='/root/projects/axe-native/';S=R+'source/store2/';G=S+'out/';CELL={k:v.get('at') for k,v in json.load(open(S+'cells.json')).items()};KIND={k:v for k,v in json.load(open(S+'cells.json')).items()};SIGN={};A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);rnd=random.Random(5)
NAME='two';FILE=dict(floor='two_floor.jpg',pave='../../../unity/Assets/Game/Textures/pave_diff.jpg',glass='../../../unity/Assets/Game/Textures/ware_glass.png',clad='../../../unity/Assets/Game/Textures/drip_clad.jpg',clear='../../../unity/Assets/Game/Textures/ware_glass.png')
import os
for d in('Textures','Models'): os.makedirs(G+d,exist_ok=True)
for f in os.listdir(G):
    if f.startswith('two_') and f.endswith('.jpg'): os.path.exists(G+'Textures/'+f) or os.symlink('../'+f,G+'Textures/'+f)
FILE={k:('../'+v if v.startswith('../') else v) for k,v in FILE.items()}
exec(open(R+'blender/kit.py').read())
SIZE=int(os.environ.get("PIC_SIZE",2048));SPP2=int(os.environ.get("PIC_SPP",96));PIC=('in','front','out');K=.85;OX,OY=-2.5,-.45;EAST=13.55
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
ROUND=('weedbudtexture','km_v_barglass1km_v_barglass1_a','white','123456789987','dustygrey');count={};ROOF=[]
# What is small and stands about for sale is a thing of its own (Loose.cs): a piece may hold many of them, and a jar is made of several pieces, so
# first each is taken apart into what hangs together, then what stands in one another is one thing again; things near one another wake together.
GOODS=('gp','georgiapie','labsm','mushroom','kokonugz','packwoods','backwood','ediblesm','weedbud','km_v_barglass1','dustygrey','lihtblue','orange','red','greenen','walmart3','forwalmart','ak_dlc_solidolive','km_v_pharmdrug1')
def apart(T):
    k=np.round(T.reshape(-1,3)*1000).astype(np.int64);_,ix=np.unique(k,axis=0,return_inverse=True);f=ix.reshape(-1,3);L=np.arange(f.max()+1)
    while 1:
        m=L[f].min(1);N=L.copy();np.minimum.at(N,f.ravel(),np.repeat(m,3));N=N[N]
        if (N==L).all(): return L[f[:,0]]
        L=N
def things():
    B=[]
    for i in range(len(at)-1):
        n,t=str(z['name'][i]),str(z['tex'][i]);T=z['T'][at[i]:at[i+1]].astype(float)
        if n in('vb_24_bld1','CookieDesp','MilosCookies','MilosCookieDesk') or n=='MilosCookiesOffice' and t!='km_v_pharmdrug1' or not len(T) or KIND[t]['kind']=='drop' or not t.startswith(GOODS): continue
        whole=np.ptp(T.reshape(-1,3),axis=0).max()<.62 and not t.startswith(('gp','georgiapie','mushroom'));own=np.zeros(len(T),int) if whole else apart(T)
        for o in np.unique(own):
            m=own==o;p=T[m].reshape(-1,3);lo,hi=p.min(0),p.max(0)
            if (hi-lo).max()<.62: B.append([i,np.nonzero(m)[0],lo,hi,t])
    U=list(range(len(B)))
    def f(a):
        while U[a]!=a: a=U[a]
        return a
    lo=np.array([b[2] for b in B]);hi=np.array([b[3] for b in B]);size=np.maximum(hi-lo,1e-4)
    for a in range(len(B)):
        o=np.minimum(hi[a],hi[:a])-np.maximum(lo[a],lo[:a]);flat=np.clip(o[:,:2],0,None).prod(1)
        for b in np.nonzero((o[:,2]>-.002)&(flat>.5*np.minimum(size[a,:2].prod(),size[:a,:2].prod(1)))&(o[:,:2]>0).all(1))[0]: U[f(a)]=f(int(b))
    # packs one behind the other on a hook: four hang, and fall, together
    hang=sorted((a for a in range(len(B)) if lo[a,2]>1.5 and B[a][0]>=0 and f(a)==a),key=lambda a:(round(lo[a,2]/.1),round((lo[a,1]+hi[a,1])/2/.07),lo[a,0]));k0=None;m_=0
    for a in hang:
        k_=(round(lo[a,2]/.1),round((lo[a,1]+hi[a,1])/2/.07))
        if k_!=k0 or m_==4: k0=k_;m_=1;first_=a
        else: U[f(a)]=f(first_);m_+=1
    G={}
    for a in range(len(B)): G.setdefault(f(a),[]).append(a)
    L=[dict(lo=lo[g].min(0),hi=hi[g].max(0),of=g,jar=any(B[a][4].startswith(('km_v_barglass1','packwoods','kokonugz')) for a in g)) for g in G.values()];L=[g for g in L if len(g['of'])>1 or sum(len(B[a][1]) for a in g['of'])>3]
    # which wake together: on one level, within reach of one another, at most fourteen
    L.sort(key=lambda g:(round(g['lo'][2]/.18),round(g['lo'][1]/.9),round(g['lo'][0]/.9)));tray=-1;last=None;many=0;own={}
    for k,g in enumerate(L):
        key=(round(g['lo'][2]/.18),round(g['lo'][1]/.9),round(g['lo'][0]/.9))
        if key!=last or many==14: tray+=1;last=key;many=0
        many+=1;g['tray']=tray
        for a in g['of']:
            for r in B[a][1]: own[B[a][0],int(r)]=f"i{k:03}_{tray:02}_{'hung' if g['lo'][2]>1.5 else 'jar' if g['jar'] else 'pack'}"
    print('P things',len(L),'on',tray+1,'places',flush=True);return L,own
THINGS_,OWN=things()
for i in range(len(at)-1):
    n,t,T,u=str(z['name'][i]),str(z['tex'][i]),z['T'][at[i]:at[i+1]].astype(float),z['u'][at[i]:at[i+1]].astype(float);c=KIND[t];kd=c['kind'];pc=int(z['k'][i])
    if kd=='drop' or not len(T): continue
    if n=='MilosCookies' and pc in(4,5,28): continue          # the windows: panes of our own below
    if n=='CookieDesp' and kd=='glass' or (n,pc) in(('MilosCookies',51),('MilosCookieMirror',1)): continue     # (the doors' glass is our own; the cloudy dome under the sign on the ceiling)
    shell=n=='vb_24_bld1';size=np.linalg.norm(T.reshape(-1,3).max(0)-T.reshape(-1,3).min(0))
    if shell: T,u=clip(T,u,0,EAST,True);T,u=clip(T,u,2,-.45,False)
    if not len(T): continue
    if not shell: T[:,:,2]=np.minimum(T[:,:,2],7.1)            # (nothing of the rooms comes up through the roof)
    mine=np.array([OWN.get((i,r),'') for r in range(len(T))]) if not shell else np.full(len(T),'')
    a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1);T,u,mine=T[a>1e-7],u[a>1e-7],mine[a>1e-7]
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
    if shell and kd=='plain': n_=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);r_=(n_[:,2]>.9*np.linalg.norm(n_,axis=1))&(T[:,:,2].min(1)>6.9);c_=CELL['dark'];ROOF.append(T[r_]);T,uv,mine=T[~r_],uv[~r_],mine[~r_]     # the roof: a real one, below
    if size>1.5 and kd!='glass' and zone not in PIC and not (mine!='').any(): T,uv=fine(T,uv,2.6 if shell else 1.6);mine=np.full(len(T),'')
    count[zone,mat]=count.get((zone,mat),0)+len(T);P=(T-np.array([OX,OY,0]))*K
    for p,q,o_ in zip(P.tolist(),uv.tolist(),mine.tolist()): put(o_ or zone,mat,p,[tuple(v) for v in q])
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
    o=bpy.data.objects.new('l',cu);bpy.context.scene.collection.objects.link(o);e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();e.calc_loop_triangles();x0,y0,x1,y1=CELL[cell];uv=((x0+x1)/2,1-(y0+y1)/2);n=0;c=CELL['glow_blue' if cell=='glow_white' else cell];side=((c[0]+c[2])/2,1-(c[1]+c[3])/2)
    for f in e.loop_triangles:
        v=[e.vertices[i].co+Vector((0,0,off+deep/2)) for i in f.vertices]
        if f.normal.z<-.9: continue                       # (the side to the wall)
        put(zone,'props',[X@p for p in v],[uv if f.normal.z>.5 else side]*3);n+=1
    bpy.data.objects.remove(o);v,f,t=D[zone,'props'];o=len(f)-n;tri=np.array([[v[i] for i in q] for q in f[o:]]);w=np.array(t[-3*n:]).reshape(-1,3,2);del f[o:];del t[-3*n:];del v[-3*n:];tri,w=fine(tri,w,.55)
    for p,q in zip(tri.tolist(),w.tolist()): put(zone,'props',p,[tuple(c) for c in q])
    print('P letters',zone,mark,n,flush=True)
def halo(zone,mark,X,wide):
    m=MK[mark].shape;b=HALO[mark];w=wide/2*b['w'];h=wide*m[0]/m[1]/2*b['h'];x0,y0,x1,y1=b['at'];put(zone,'halo',[X@Vector(p) for p in((-w,-h,.012),(w,-h,.012),(w,h,.012),(-w,h,.012))],[(x0,y0),(x1,y0),(x1,y1),(x0,y1)])
def soft():
    # the glow: each mark blurred close and far, side by side in one picture
    A_=np.zeros((512,1536,4),np.float32);A_[...,:3]=(.16,.78,1);H={}
    for k,x0,wd in(('word',0,1024),('icon',1024,512)):
        m=(MK[k]>127).astype(np.float32);sc_=min(wd*.68/m.shape[1],512*.60/m.shape[0]);h,w=max(1,round(m.shape[0]*sc_)),max(1,round(m.shape[1]*sc_));yy=((np.arange(h)+.5)/sc_).astype(int).clip(0,m.shape[0]-1);xx=((np.arange(w)+.5)/sc_).astype(int).clip(0,m.shape[1]-1);B=np.zeros((512,wd),np.float32);a=(512-h)//2;b=(wd-w)//2;B[a:a+h,b:b+w]=m[yy][:,xx]
        def blur(B,s):
            r=int(s*3);g=np.exp(-np.arange(-r,r+1)**2/(2*s*s));g/=g.sum();return np.apply_along_axis(np.convolve,0,np.apply_along_axis(np.convolve,1,B,g,'same'),g,'same')
        y_,x_=np.mgrid[0:512,0:wd];edge=np.minimum(np.minimum(x_,wd-1-x_),np.minimum(y_,511-y_))/40.;G_=np.clip(blur(B,9)*.55+blur(B,34)*.75,0,1)*np.clip(edge,0,1);A_[:,x0:x0+wd,3]=G_[::-1];H[k]=dict(at=(x0/1536,0,(x0+wd)/1536,1),w=wd/w,h=512/h)
    i=bpy.data.images.new('halo',1536,512,alpha=True);i.colorspace_settings.name='Non-Color';i.alpha_mode='CHANNEL_PACKED';i.pixels.foreach_set(A_.ravel());i.filepath_raw=G+'two_halo.png';i.file_format='PNG';i.save();return H
HALO=soft()
def neon(zone,mark,X,wide,deep=.07,off=.05): halo(zone,mark,X,wide);letters(zone,mark,X,wide,'glow_white',deep,off)
def face(x,y,h,ang): return M(W(x,y,h))@turn(ang)@turn(90,'X')     # ang 0: looks to -y; the words run to +x
halo('names_in','word',face(3.70,-6.05,2.58,-90),3.5*K);letters('names_in_till','word',face(3.70,-6.05,2.58,-90),3.5*K,'glow_blue',.07,.05);      # (blue: white is lost on that white wall)
neon('names_in','word',face(.84,6.5,2.5,-90),3.5*K)
neon('names_in','icon',face(-5.03,9.20,1.78,0),1.62*K);neon('names_in','icon',face(-1.66,1.6,3.42,-90),1.14*K,.05,.03)
neon('names','word',face(6.9,-11.83,3.25,0),6.4*K,.10,.06);a=math.degrees(math.atan2(-2.05,1.75));neon('names','word',face(-16.17,-8.82,4.72,a),3.9*K,.12,.07)
# the sign on the ceiling: on a dark round of its own, in a ring of light
c_=CELL['walmart_pharmacyblue'];ink_=((c_[0]+c_[2])/2,1-(c_[1]+c_[3])/2);MID=(-6.32,-3.06);ring=lambda r,h,k:W(MID[0]+r*math.cos(2*math.pi*k/64),MID[1]+r*math.sin(2*math.pi*k/64),h)
for k in range(64): put('in','props',[ring(0,4.05,0),ring(1.86,4.05,k+1),ring(1.86,4.05,k)],[ink_]*3);put('in','props',[ring(1.86,4.05,k),ring(1.86,4.05,k+1),ring(1.86,4.14,k+1),ring(1.86,4.14,k)],[ink_]*4)
c_=CELL['glow_white'];hot=((c_[0]+c_[2])/2,1-(c_[1]+c_[3])/2)
for k in range(64):
    for (r0,h0),(r1,h1) in zip(((1.70,4.05),(1.705,4.01),(1.74,3.995)),((1.705,4.01),(1.74,3.995),(1.78,4.01))): put('names_in','props',[ring(r0,h0,k),ring(r0,h0,k+1),ring(r1,h1,k+1),ring(r1,h1,k)],[hot]*4)
    put('names_in','props',[ring(1.78,4.01,k),ring(1.78,4.01,k+1),ring(1.785,4.05,k+1),ring(1.785,4.05,k)],[hot]*4)
neon('names_in','icon',M(W(-6.32,-3.06,4.045))@turn(180,'X')@turn(52),2.7*K,.03,.03)
# ---- the roof: cladding in a low wall with a coping all round, as the clothes store has it, and what stands on a shop's roof; all of it carries him
X0,X1,Y0,YM,Y1,XM=-18.05,EAST,-11.75,-5.13,11.0,-11.5;TOP=7.30;RIMH=TOP+.42;WIDE=.30
for x0,x1,y0,y1 in((X0,X1,YM,Y1),(XM,X1,Y0,YM)):
    p=[W(x0,y0,TOP),W(x1,y0,TOP),W(x1,y1,TOP),W(x0,y1,TOP)];quad('roof','clad',p,tiles(p,(0,0),2.8,(0,1)),1.4);both((x0,y0,6.9),(x1,y1,TOP))
for lo,hi in(((X0,Y1-WIDE),(X1,Y1)),((X1-WIDE,Y0),(X1,Y1)),((XM,Y0),(X1,Y0+WIDE)),((XM,Y0),(XM+WIDE,YM+WIDE)),((X0,YM),(XM+WIDE,YM+WIDE)),((X0,YM),(X0+WIDE,Y1))):
    a_,b_=(*lo,TOP-.14),(*hi,RIMH);box('roof',W(*a_),W(*b_),'lihtblue',hard=False,step=1.5);box('roof',W(lo[0]-.05,lo[1]-.05,RIMH),W(hi[0]+.05,hi[1]+.05,RIMH+.07),'dark',skip='',hard=False,step=1.5);both(a_,(*hi,RIMH+.07))
def plant(x,y,w,d,h,fans=1):
    lo,hi=(x-w/2,y-d/2,TOP+.14),(x+w/2,y+d/2,TOP+.14+h);box('roof',W(*lo),W(*hi),'name_side',skip='',hard=False,step=.5);both((lo[0],lo[1],TOP),hi)
    for s_ in(-1,1): box('roof',W(x-w/2,y+s_*d*.36-.05,TOP),W(x+w/2,y+s_*d*.36+.05,TOP+.14),'dark',hard=False)
    for k in range(7): z_=TOP+.14+h*(.16+.11*k);box('roof',W(x-w/2-.02,y-d*.42,z_),W(x-w/2,y+d*.42,z_+.05),'dark',skip='+x',hard=False)
    for k in range(fans): lathe('roof',M(W(x+(k-(fans-1)/2)*w/fans,y,TOP+.14+h)),((.36*K,0),(.36*K,.05),(.30*K,.05),(.28*K,.01),(.07*K,.01),(.07*K,.06)),'dark',20,'dark',hard=False)
plant(4.5,5.5,2.4,1.3,1.05,2);plant(8.3,5.5,2.4,1.3,1.05,2);plant(-8.5,7.2,1.5,1.2,.9);box('roof',W(-3.1,1.9,TOP),W(-1.7,3.3,TOP+.34),'name_side',hard=False,step=.5);box('roof',W(-3.18,1.82,TOP+.34),W(-1.62,3.38,TOP+.42),'dark',skip='',hard=False);both((-3.18,1.82,TOP),(-1.62,3.38,TOP+.42))
for x,y in((-13.5,8.6),(1.5,8.8),(10.5,-8.5)): lathe('roof',M(W(x,y,TOP)),((.16*K,0),(.16*K,.5*K),(.24*K,.5*K),(.24*K,.62*K)),'name_side',14,'dark',hard=False);both((x-.16,y-.16,TOP),(x+.16,y+.16,TOP+.6))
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
# ---- the goods stand on something, and in nothing: where a block for walls and shelves was drawn round them it is opened to the room, for what
# flies only (he himself is stopped by it as before), and under those that stood in the air goes a shelf
def boxes():
    o=[]
    for i,s in enumerate(SOLID):
        p=np.array(s);lo,hi=p.min(0),p.max(0)
        if (np.minimum(abs(p-lo),abs(p-hi)).max()<1e-4): o.append((i,lo,hi))
    return o
TH=[]
for g in THINGS_: lo,hi=np.array(W(*g['lo'])),np.array(W(*g['hi']));TH.append((lo,hi,g['tray'],g['lo'][2]>1.5))
gone=set();opened=0
for i,lo,hi in boxes():
    r_=.1 if (hi-lo)[:2].min()<.04 else 0       # (the door of a fridge in front of them: open there too)
    in_=[t for t in TH if (np.minimum(t[1]+(r_,r_,0),hi)-np.maximum(t[0]-(r_,r_,0),lo)>(.012,.012,.006)).all()]
    if not in_: continue
    # level by level, so that the shelves between them stay
    gone.add(i);opened+=1;left=[(lo,hi)];niche=[]
    for t in {t[2]:0 for t in in_}:
        q=[x for x in in_ if x[2]==t];a=np.min([x[0] for x in q],0)-(.012,.012,.0);b=np.max([x[1] for x in q],0)+(.012,.012,.03);side=np.array([abs(a[0]-lo[0]),abs(hi[0]-b[0]),abs(a[1]-lo[1]),abs(hi[1]-b[1])]);to=np.array([-4,-2])-(a+b)[:2]/2;to/=np.linalg.norm(to)
        k=int(np.argmin(side+9*(np.array([-to[0],to[0],-to[1],to[1]])<.3)))      # the nearest side of those that look to the room
        if k==0: a[0]=lo[0]-.01
        elif k==1: b[0]=hi[0]+.01
        elif k==2: a[1]=lo[1]-.01
        else: b[1]=hi[1]+.01
        if hi[2]-b[2]<.2: b[2]=hi[2]+.01       # (under the glass of a counter: open upwards too)
        niche.append((a,b))
    for a,b in niche:
        new=[]
        for l,h in left:
            if (np.minimum(h,b)-np.maximum(l,a)<=1e-4).any(): new.append((l,h));continue
            l,h=l.copy(),h.copy()
            for ax in(2,0,1):
                if a[ax]>l[ax]+1e-4: h2=h.copy();h2[ax]=a[ax];new.append((l.copy(),h2));l[ax]=a[ax]
                if b[ax]<h[ax]-1e-4: l2=l.copy();l2[ax]=b[ax];new.append((l2,h.copy()));h[ax]=b[ax]
        left=new
    for l,h in left:
        if (h-l>.004).all(): solid(tuple(l),tuple(h))
SOLID[:]=[s for i,s in enumerate(SOLID) if i not in gone];BX=boxes();shelf=0
# (what is solid and stands turned, as the round tables do, carries too)
TOPS=[]
for s in SOLID:
    p=np.array(s);h=p[:,2].max();q=np.unique(p[p[:,2]>h-1e-4][:,:2].round(4),axis=0)
    if len(q)<3: continue
    c_=q.mean(0);q=q[np.argsort(np.arctan2(q[:,1]-c_[1],q[:,0]-c_[0]))];TOPS.append((h,q))
def carried(m,z): return any(-.004<z-h<.009 and all((b[0]-a[0])*(m[1]-a[1])-(b[1]-a[1])*(m[0]-a[0])>=-1e-6 for a,b in zip(q,np.roll(q,-1,0))) for h,q in TOPS)
for t in range(1+max(x[2] for x in TH)):
    q=[x for x in TH if x[2]==t and not x[3]];miss=[]
    for lo,hi,_,_h in q:
        m=(lo+hi)/2
        if any(x[1][2]>lo[2]-.012 and x[1][2]<lo[2]+.012 and (np.minimum(x[1],hi)-np.maximum(x[0],lo))[:2].min()>.01 for x in TH if x[0] is not lo): continue       # (it stands on another)
        if not carried(m,lo[2]): miss.append((lo,hi))
    # each level of them its own
    lev=[]
    for m in sorted(miss,key=lambda m:m[0][2]):
        if lev and m[0][2]-lev[-1][-1][0][2]<.012: lev[-1].append(m)
        else: lev.append([m])
    # (one shelf for all of a level, or, where something else stands through it, one under each)
    def through(r):
        a=np.min([x[0] for x in r],0);b=np.max([x[1] for x in r],0);return any((np.minimum(x[1],(b[0]+.02,b[1]+.02,a[2]-.001))-np.maximum(x[0],(a[0]-.02,a[1]-.02,a[2]-.007))>.0005).all() for x in TH)
    for r in [q_ for l_ in lev for q_ in ([l_] if not through(l_) else [[m] for m in l_])]:
        a=np.min([x[0] for x in r],0);b=np.max([x[1] for x in r],0)
        under=a[2]-.0005;rest=[x for x in TH if not x[3] and x[0][2]<under-.02 and (np.minimum(x[1],(b[0]+.02,b[1]+.02,under))-np.maximum(x[0],(a[0]-.02,a[1]-.02,under-.03))>.001).all()]
        thick=.03 if not rest else .006
        e_=.02 if not through(r) else -.004;solid((a[0]-e_,a[1]-e_,under-thick),(b[0]+e_,b[1]+e_,under));shelf+=1
print('P goods: blocks opened',opened,'shelves laid',shelf,flush=True)
# ---- light
SCREENS=(('123456789987',2.0),('glow_white',(2.3,3.7,4.)),('glow_blue',(.9,2.9,3.7)),('km_v_fbicomputer1',1.2),('glow_blue',(.1,.85,1.9),'names_in_till'));CUT=('sign','halo');FILE['halo']='../two_halo.png';SOFT=lambda z,k:True if z=='round' else .6 if z in('goods','in','front','names','names_in','names_in_till') and k in('props','goods','clear') else False
def LIGHTS():
    L=[(-14,-2,1),(-9.3,-2.8,1),(-5.8,1,1),(-2.2,-3,1),(-8.7,6.5,1),(-3,6.5,1),(-9,-8,1),(-4.5,-7.5,1),(1.9,-3.2,.8),(1.9,-7.4,.9),(-10.5,1.2,.8),(-8.7,8.2,.7),(-1.5,8.2,.7),(-5.2,7.4,.8),(4.3,2.8,1)]
    for i,(x,y,p) in enumerate(L): X=W(x,y,3.72 if i==14 else 4.0);lamp(f'l{i}','AREA',X,118*p,(1,.965,.92),shape='RECTANGLE',size=1.5,size_y=1.5)
    q=bpy.data.meshes.new('g');q.from_pydata(ground_[0],[],ground_[1]);m=bpy.data.materials.new('g');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs[0].default_value=(.20,.19,.18,1);q.materials.append(m);bpy.context.scene.collection.objects.link(bpy.data.objects.new('g',q))
    for i,(x,y,h_,rz,w_,pw) in enumerate(((3.45,-6.05,2.58,90,3.3,26),(.60,6.5,2.5,90,3.3,26),(-5.03,8.95,1.78,0,1.5,12),(-1.9,1.6,3.42,90,1.0,7),(6.9,-12.1,3.25,0,6.0,60))): lamp(f'n{i}','AREA',W(x,y,h_),pw,(.12,.72,1),rot=(math.radians(90),0,math.radians(-rz)),shape='RECTANGLE',size=w_*K,size_y=.7)
    lamp('ring','AREA',W(-6.32,-3.06,3.9),40,(.3,.8,1),shape='DISK',size=2.6)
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
