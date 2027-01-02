# The high street as the game has it (street.py draws it): its faces in sheets, the backs and flat roofs its deep shops stand under, what is solid, and
# its light (ware_bake.py). blender.sh -b --factory-startup --python blender/street_game.py -- <samples> <picture> [x y z tx ty tz]...
# -> source/street/build: Models/ml_street.fbx, _solid, Textures. Origin: the middle of the street; x along it, y over to the G&M side, z up.
import sys,os,random,time,re
R='/root/projects/axe-native/';_s=open(R+'blender/street.py').read()
_p=open(R+'blender/street_parts.py').read();_a="    for i in range(2):\n        p,q=w0+.07";assert _p.count(_a)==1
_s=_s.replace("exec(open(R+'blender/street_parts.py').read())","exec(_p.replace(_a,_a.replace('range(2)','range(0)')))")      # (the leaves of the doors are the shops' own)
_i=_s.index("build()\nCOL=");_j=_s.index("if __name__=='__main__':");exec(_s[:_i])
UP=5.85
def shell(w,z,m='stock'):
    poly(m,[(w,D,UP),(0,D,UP),(0,D,z),(w,D,z)]);poly(m,[(0,D,0),(0,0,0),(0,0,z),(0,D,z)]);poly(m,[(w,0,0),(w,D,0),(w,D,z),(w,0,z)]);BACKS.append((w,z,[_M[0].copy(),_M[1].copy()]))
BACKS=[];exec(_s[_i:_j])
LIFE=[]
def _seen(f,r,h):
    def g(x,y,*a): LIFE.append((x,y,r,h));return f(x,y,*a)
    return g
lamp=_seen(lamp,.14,4.6);bench_=bench
def bench(x,y,s): LIFE.append((x,y,(.98,.36),.95));bench_(x,y,s)
litterbin=_seen(litterbin,.25,1.2);bollard=_seen(bollard,.09,1.0);pillarbox=_seen(pillarbox,.25,1.5);phonebox=_seen(phonebox,.5,2.45);planter=_seen(planter,.8,.58)
L_=LONG+10
place(0,(0,0,0))
for y0,y1,m,z in((-WIDE/2-1.31,-3.2,'flags',0.),(3.2,WIDE/2+1.3,'flags',0.),(-3.2,3.2,'setts',-.02)): poly(m,[(-8,y0,z),(L_,y0,z),(L_,y1,z),(-8,y1,z)])
for a,b in((-44.,-WIDE/2-1.25),(WIDE/2+1.25,44.)): poly('yard',[(-8,a,-.03),(L_,a,-.03),(L_,b,-.03),(-8,b,-.03)])
for P in(((-8,-44),(L_,-44)),((L_,-44),(L_,44)),((L_,44),(-8,44)),((-8,44),(-8,-44))): (a,b),(c,d)=P;poly('stone',[(a,b,-.35),(c,d,-.35),(c,d,-.021),(a,b,-.021)])
SIZE['yard']=3.;PH['yard']='painted_plaster_wall';TINT['yard']=(.15,.155,.165);SIZE['flags']=3.;PH['flags']='sandstone_blocks_08';TINT['flags']=(.75,.78,.82);G['flags'][1]=[u/3. for u in G['flags'][1]]
furniture();trees()
for j in(0,1): G['leaf'][j][:]=G['leaf'][j][::2]
# ---- what the shops reach back under: low wings of brick with flat roofs, from the house's back to theirs (half widths and depths: measured)
DEPTH=dict(gm=24.4,ice=35.2,sat=34.4,bags=30.1,dip=30.3,ape=30.2,nail=24.3,moon=22.7,foot=36.,dyor=34.7,sfc=28.)
ALSO=dict(gm=(-23.9,-16.9,5.2,24.4),sfc=(-17.9,-8.9,10.4,31.5),dip=(6.8,11.1,21.6,28.3));FRONT=[];_r=random.Random(3)
def wing(x0,x1,y0,y1,m,left=True,right=True,front=False):
    for a,b,on in(((x1,y1),(x0,y1),1),((x0,y1),(x0,y0),left),((x1,y0),(x1,y1),right),((x0,y0),(x1,y0),front)):
        if on: poly(m,[(*a,-.05),(*b,-.05),(*b,UP+.35),(*a,UP+.35)])
    poly('lead',[(x0,y0,UP),(x1,y0,UP),(x1,y1,UP),(x0,y1,UP)]);t=.22
    for a,b,c,d in((x0,x1,y1-t,y1),(x0,x0+t,y0,y1-t),(x1-t,x1,y0,y1-t)): box('stone',a-.03,b+.03,c,d+.03,UP+.35,UP+.43);box(m,a,b,c,d,UP,UP+.35,'lrfb')
for L,deg,y0,s in((W,0,WIDE/2,1),(E_,180,-WIDE/2,-1)):
    x=0
    for k,f,w,name,kw in L:
        place(deg,(x+w/2,y0,0));FRONT.append((k,x+w/2,y0,deg,w));m='redold' if k in('sfc','nail','ape','gm') else 'stock';d=DEPTH[k];wing(-w/2,w/2,D,d,m)
        if k in ALSO: a,b,c,e=ALSO[k];wing(a,b,c,e,m,a<0,a>0,True)
        # a way out at the back with its lamp, a pipe, and on the roof lights and cold-air boxes
        u=-w/2+1.6;box('darkgreen',u,u+1.0,d,d+.05,0,2.1,'');box('stone',u-.12,u+1.12,d,d+.07,2.1,2.25);box('iron',u+.35,u+.65,d,d+.2,2.45,2.6);box('iron',w/2-.5,w/2-.4,d,d+.1,0,UP+.2)
        for i in range(max(1,int((d-D)/8))):
            v=D+3.2+i*7.5
            if v+1.6<d: box('white',-1.1,1.1,v,v+1.5,UP,UP+.28);poly('glass',[(-1.,v+.1,UP+.29),(1.,v+.1,UP+.29),(1.,v+1.4,UP+.29),(-1.,v+1.4,UP+.29)]);
            if v+1.2<d and i%2==0: q=w/2-2.4;box('canvas',q,q+1.1,v,v+.5,UP+.12,UP+.95);box('iron',q+.1,q+1.,v+.06,v+.44,UP,UP+.12)
        x+=w
# windows in the backs of the houses
for w,z,M_ in BACKS:
    B=M_[0]@np.diag((-1.,-1.,1.));_M[0]=B;_M[1]=M_[0]@np.array((w,D,0))+M_[1];n=max(2,round(w/3.4))
    for z0 in np.arange(UP+1.1,z-1.9,3.2):
        for i in range(n): c=w*(i+.5)/n;box('stone',c-.62,c+.62,-.1,0,z0-.1,z0);poly('dark',[(c-.5,-.012,z0),(c+.5,-.012,z0),(c+.5,-.012,z0+1.6),(c-.5,-.012,z0+1.6)]);sash(c-.5,c+.5,z0,z0+1.6,2,1,y=-.09)
# ---- names: each shop's own sign, as it was over its door in the mall (mall_fill.py LOOK): its letters, its colour, and its light
bpy.ops.wm.read_factory_settings(use_empty=True);place(0,(0,0,0));WORDS=[]
GLOW_=dict(GLOWR=((255,40,50),(1.9,.5,.5)),GLOWG=((30,220,120),(.5,1.8,.9)),GLOWB=((60,190,255),(.7,1.5,2)),GLOWP=((255,60,160),(1.9,.7,1.3)),GLOWO=((255,130,30),(1.9,.95,.5)),GLOWW=((255,250,238),(3.,3.,3.)),GLOWY=((255,200,70),(1.9,1.5,.7)))
SIGN_={'FOOT HODLER':('GLOWR','TitanOne-Regular',.86),'G&M':('GLOWR','Chango-Regular',.95),'DYOR':('GLOWY','Unbounded',.8),"SATOSHI'S SECRET":('GLOWP','Unbounded',.62),'STARBAGS':('GLOWG','Unbounded',.74),'SFC':('GLOWR','Chango-Regular',.95),'Chick-fil-Ape':('GLOWR','Baloo2',.95),'DIAMOND HANDS':('GLOWB','Unbounded',.64),'MOON MOBILE':('GLOWW','Unbounded',.64),'NAILED IT':('GLOWP','TitanOne-Regular',.86),"DIPPIN' DONUTS":('GLOWO','TitanOne-Regular',.86)}
COL.update({k:tuple((c/255/12.92 if c<11 else ((c/255+.055)/1.055)**2.4) for c in v[0]) for k,v in GLOW_.items()})
_GOT=[]
def emit(zone,t,T,u,*a): _GOT.append(np.array(T,float).reshape(-1,3,3))
solid=both=lambda *a,**k: None
_e=open(R+'blender/mall_emit.py').read();_i0=_e.index('def letters(');_k=re.search(r'\n(?=\S)',_e[_i0+10:]);exec(_e[_i0:_i0+10+_k.start()] if _k else _e[_i0:])
for name,at,size,font,tilt,most,col,(m0,m1) in LETTERS:
    col,f,size=SIGN_[name];_GOT.clear();wide=letters('names',name,col,np.array((0.,0.,0.)),0,size,R+('source/street/font/unbounded-900.woff2' if f=='Unbounded' else f'source/donut/font/{f}.ttf'),.07);T=np.concatenate(_GOT);lo,hi=T.reshape(-1,3).min(0),T.reshape(-1,3).max(0)
    k=min(1.,.60/(hi[2]-lo[2]),most*.9/(hi[0]-lo[0]));T=(T-((lo[0]+hi[0])/2,hi[1],(lo[2]+hi[2])/2))*(k,1,k);a=math.radians(tilt);T=T@np.array(((1,0,0),(0,math.cos(a),-math.sin(a)),(0,math.sin(a),math.cos(a)))).T+np.array(at)+(0,.004,0)
    WORDS.append((col,T@m0.T+m1));print('S sign',name,col,round((hi[0]-lo[0])*k,2),'m wide',round((hi[2]-lo[2])*k,2),'high',len(T),flush=True)
# ---- into sheets
G_=R+'source/street/build/';os.makedirs(G_+'Models',exist_ok=True);os.makedirs(G_+'Textures',exist_ok=True);NAME='ml_street';T_='../../../../unity/Assets/Game/Textures/';FILE=dict(clear=T_+'ware_glass.png',glass=T_+'ware_glass.png')
if not os.path.exists(R+'unity/Assets/Game/Textures/ware_glass.png'): raise Exception('no glass')
from mathutils.geometry import tessellate_polygon
_d=open(R+'blender/dn.py').read();exec(_d[_d.index('def fine('):_d.index('def emit(')])
D={};SOLID=[];BLOCK=[];O_=np.array([(L_-8)/2,0.,0.]);CELL={};PAGE={};GLOSS={'navy','black','burgundy','green','darkgreen','plum','pink','sfcred','faience','tile','granite','gold','brass','chrome','bronze','postred','lampglass','awn'}|set(GLOW_)
COL.update(leaf2=(.075,.16,.035),leaf3=(.15,.25,.06),words=(.80,.56,.16));NAMES=[k for k in COL if COL[k]];N=8
for p in('props','paint'):
    L_k=[k for k in NAMES if (k in GLOSS or k=='words')==(p=='paint')];im=bpy.data.images.new(p,512,512);px=np.ones((512,512,4),np.float32)
    for i,k in enumerate(L_k): a,b=i%N*64,i//N*64;px[511-b-63:512-b,a:a+64,:3]=np.where((c:=np.array(COL[k]))<=.0031308,c*12.92,1.055*np.maximum(c,1e-6)**(1/2.4)-.055);CELL[k]=(a/512,b/512,(a+64)/512,(b+64)/512);PAGE[k]=p
    im.pixels.foreach_set(px.ravel());im.filepath_raw=G_+f'Textures/{NAME}_{p}.png';im.file_format='PNG';im.save();FILE[p]=f'{NAME}_{p}.png'
def sheet(k):
    """a picture that goes on and on, its colour already as it is here"""
    q='t_'+k.replace(':','_')
    if q in FILE: return q
    b=k.split(':')[0];im=bpy.data.images.load(R+f'source/street/tex/{PH[b]}_Diffuse.jpg');im.scale(1024,1024);px=np.empty(1024*1024*4,np.float32);im.pixels.foreach_get(px);px=px.reshape(-1,4);l=np.where(px[:,:3]<=.04045,px[:,:3]/12.92,((px[:,:3]+.055)/1.055)**2.4)*np.array(TINT.get(k,(1,1,1)));l=np.clip(l,0,1);px[:,:3]=np.where(l<=.0031308,l*12.92,1.055*np.maximum(l,1e-6)**(1/2.4)-.055)
    o=bpy.data.images.new(q,1024,1024);o.pixels.foreach_set(px.ravel());o.filepath_raw=G_+f'Textures/{NAME}_{q}.jpg';o.file_format='JPEG';o.save();FILE[q]=f'{NAME}_{q}.jpg'
    n=bpy.data.images.load(R+f'source/street/tex/{PH[b]}_nor_gl.jpg');n.colorspace_settings.name='Non-Color';n.scale(1024,1024);n.filepath_raw=G_+f'Textures/st_{PH[b]}_n.jpg';n.file_format='JPEG';n.save();return q
def put_(zone,key,T,u):
    """-> out_0 .. out_4 along the street, and fine_0 .. for what is small"""
    sec=np.clip(((T[:,:,0].mean(1)-O_[0]+64.9)//25.96).astype(int),0,4);a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1)/2;small=(a<.03)&(zone=='out')
    for i in range(5):
        for z,m in((zone,~small),('fine',small)):
            m=m&(sec==i)
            if m.any(): put1(f'{z}_{i}',key,T[m],u[m])
def put1(zone,key,T,u):
    v,f,q=D.setdefault((zone,key),([],[],[]));n=len(v);v+=[tuple(p) for p in (T-O_).reshape(-1,3).tolist()];f+=[(n+3*i,n+3*i+1,n+3*i+2) for i in range(len(T))];q+=[tuple(p) for p in u.reshape(-1,2).tolist()]
SOFTLY={'curtain','blind','room','lit','dark','leaf','glass'};HARD=[]
for m,(P,U) in G.items():
    T=[];u=[]
    for p,q in zip(P,U):
        if len(p)<5: I=[(0,i,i+1) for i in range(1,len(p)-1)]
        else:
            I=tessellate_polygon([[Vector(a) for a in p]]);n=sum((np.cross(p[i]-p[0],p[i+1]-p[0]) for i in range(1,len(p)-1)),np.zeros(3));I=[t if np.cross(p[t[1]]-p[t[0]],p[t[2]]-p[t[0]])@n>0 else t[::-1] for t in I]
        for t in I: T.append(p[list(t)]);u.append(q[list(t)])
    T=np.array(T);u=np.array(u);a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1)/2;T,u,a=T[a>1e-7],u[a>1e-7],a[a>1e-7];b=m.split(':')[0]
    if b not in SOFTLY: HARD.append(T[a>.12])
    if b in('glass','shopglass'): put_('front' if b=='shopglass' else 'up','clear',T,u*0+.5);continue
    if b in PH or m in PH:
        w=a>.5;t,q=fine(T[w],u[w],2.1) if w.any() else (T[:0],u[:0]);T,u=np.concatenate([T[~w],t]),np.concatenate([u[~w],q]);put_('out',sheet(m),T,u);continue
    if b=='leaf':
        r=np.random.default_rng(1).integers(0,3,len(T)//2).repeat(2)
        for i,k in enumerate(('leaf','leaf2','leaf3')): x0,y0,x1,y1=CELL[k];g=T[r==i];put_('tree','props',np.concatenate([g,g[:,::-1]]),np.broadcast_to([(x0+x1)/2,1-(y0+y1)/2],(2*len(g),3,2)))
        continue
    x0,y0,x1,y1=CELL[b];w=a>.9;T=np.concatenate([T[~w],fine(T[w],u[w],2.4)[0]]) if w.any() else T;z=T.reshape(-1,3);put_('inside' if b in('curtain','blind','room','lit','dark') else 'out',PAGE[b],T,np.broadcast_to([(x0+x1)/2,1-(y0+y1)/2],(len(T),3,2)))
for k,T in WORDS: x0,y0,x1,y1=CELL[k];put_('names',PAGE[k],T,np.broadcast_to([(x0+x1)/2,1-(y0+y1)/2],(len(T),3,2)))
# ---- solid: every face of some size from both sides, and what stands about as boxes
H=np.concatenate(HARD)-O_;n=np.cross(H[:,1]-H[:,0],H[:,2]-H[:,0]);n/=np.linalg.norm(n,axis=1)[:,None]
for L in(SOLID,BLOCK): L+=[[tuple(p) for p in q] for q in H.tolist()]+[[tuple(p) for p in q] for q in (H-n[:,None]*.002)[:,::-1].tolist()]
def bar(lo,hi):
    (a,b,c),(d,e,f)=lo,hi;q=[(a,b,c),(d,b,c),(d,e,c),(a,e,c),(a,b,f),(d,b,f),(d,e,f),(a,e,f)]
    for L in(SOLID,BLOCK): L.extend([[q[i] for i in t] for a_,b_,c_,d_ in((0,1,5,4),(2,3,7,6),(3,0,4,7),(1,2,6,5),(4,5,6,7),(3,2,1,0)) for t in((a_,b_,c_),(a_,c_,d_))])
for x,y,r,h in LIFE: rx,ry=r if isinstance(r,tuple) else (r,r);bar((x-rx-O_[0],y-ry,0),(x+rx-O_[0],y+ry,h))
import json;json.dump(dict(front={k:(round(x-O_[0],4),y,deg,w) for k,x,y,deg,w in FRONT},half=[O_[0]+8+.0,0],long=L_),open(G_+'street.json','w'))
print('S',len(H),'solid faces,',sum(len(f) for v,f,t in D.values()),'triangles',sorted(((len(f),)+k for k,(v,f,t) in D.items()),reverse=True)[:12],flush=True)
LEAST=np.array((.20,.21,.22));CUT=();SCREENS=[(k,v[1]) for k,v in GLOW_.items()]+[('lit',(1.5,1.05,.6)),('lampglass',(2.0,1.8,1.4))];SOFT=lambda z,k:z.startswith('tree')
def LIGHTS():
    for i,(k,T) in enumerate(WORDS): c=T.reshape(-1,3).mean(0);lamp_('n%d'%i,(c[0]-O_[0],c[1]-math.copysign(.7,c[1]),c[2]-.1),26,tuple(v/max(GLOW_[k][1]) for v in GLOW_[k][1]))
    for k,x,y,deg,w in FRONT:
        for i in range(max(2,round(w/5))): a=w*((i+.5)/max(2,round(w/5))-.5);lamp_('s%s%d'%(k,i),(x+a-O_[0],y+(1.5 if y>0 else -1.5),2.9),55)
def lamp_(n,at,p,c=(1,.88,.7)): l=bpy.data.lights.new(n,'AREA');l.energy=p;l.color=c;l.size=1.2;x=bpy.data.objects.new(n,l);x.location=at;bpy.context.scene.collection.objects.link(x)
G=G_;_b=open(R+'blender/ware_bake.py').read();exec(_b)
