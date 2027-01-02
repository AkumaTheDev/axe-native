# Schizo King, the burger place: its rooms and what is in them (king_read.py) in its own pictures (king_atlas.py, king_art.py), the house round it, its food
# made light (king_kit.py), then its light (ware_bake.py).
#   blender.sh -b --factory-startup --python king.py -- samples [picture x y z tx ty tz]...
# -> source/king/build/Models/ml_king.fbx, _loose, _solid. The rooms' own axes less O_: x along the front, the doors to -y, z up, the floor at 0.
import bpy,math,json,sys,random,os,time
import numpy as np
from mathutils import Matrix,Vector
R='/root/projects/axe-native/';sys.path.insert(0,R+'blender');S=R+'source/king/';G=S+'build/';KIND=json.load(open(S+'cells.json'));CELL={k:v.get('at') for k,v in KIND.items()};PAGE={k:v['page'] for k,v in KIND.items()};SIGN=CELL;A=sys.argv[sys.argv.index('--')+1:];SPP=int(A[0]);rnd=random.Random(5)
import king_read as K
from king_atlas import DIRT
NAME='ml_king';T_='../../../../unity/Assets/Game/Textures/';FILE=dict(glass=T_+'ware_glass.png',clear=T_+'ware_glass.png');FONT=lambda f:R+f'source/donut/font/{f}.ttf'
os.makedirs(G+'Models',exist_ok=True);exec(open(R+'blender/kit.py').read());exec(open(R+'blender/mall_emit.py').read());_m=open(R+'blender/mall.py').read()
SIZE=int(os.environ.get('PIC_SIZE',2048));SPP2=int(os.environ.get('PIC_SPP',64));PIC=('in','out');O_=np.array([7.9,-16.,0.]);W=lambda x,y,z:(x-O_[0],y-O_[1],z)
def both(lo,hi): lo,hi=W(*lo),W(*hi);solid(lo,hi);block(lo,hi)
exec(_m[_m.index('def tri(T):'):_m.index('tri(Z);')]);exec(_m[_m.index('def turned('):_m.index('def stand(')]);exec(_m[_m.index('def bx('):_m.index('MARK=')]);exec(_m[_m.index('def inside('):_m.index('STOPS=np.array')])
LOOSE=[];VIS=[];LAMP=[];BOXES=[]
# ---- its food, cut down to what the phone can show
KT=np.load(S+'kit.npz') if os.path.exists(S+'kit.npz') else {};SLIM={k.rsplit('_',2)[0] for k in KT};NP=dict(soft=('sesame','towerwhopp','doublewhopp','whopp','whoppbeef','prop_food_bs_burg3'))
def all_():
    c={}
    for n,RM,t,s,over in K.places():
        if n not in SLIM: continue
        m=K.model(n);c[n]=c.get(n,-1)+1
        for k in range(m[1]['n']):
            if f'{n}_{k}_T' in KT: yield n,c[n],k,m[1]['shaders'][m[0][f'{k}_s'][0]]['tex'] or ['-'],0,(KT[f'{n}_{k}_T'].astype(float)*(s[0],s[0],s[1]))@RM.T+t,KT[f'{n}_{k}_U'].astype(float)
    for q in K.pieces():
        if q[0] not in SLIM: yield q
ONE={'prop_food_bs_burg3':'pack','prop_food_bs_chips':'pack','prop_cs_bs_cup':'tub','prop_food_bs_coffee':'tub','prop_food_bs_bag_01':'pack','prop_food_bs_bag_02':'pack',**{n:'pack' for n in('sesame','towerwhopp','doublewhopp','whopp','whoppbeef')}}
HARD=('bs_ab_dinertable','bs_ab_dinerchair','bs_bm_flappy_bin','bs_bm_ff_table1','bs_bm_ff_table4','bs_bm_ff_sink1','bs_gz_burger_cook1','bs_ind_1_bsfridge','bs_bm_burger_shelf2','wallbin','bs_bm_soda_dispence2','bs_bm_frozen_dispence','prop_till_bk','prop_till_vendking','bs_bm_soda_dispense1')
FAR=('brandburgerking_advert_emisiv','burgerking_since_1954','bgking_cwood','fake_king_light12hour');AWAY={'burgerkingletters','floor_glue','bs_burger_occlusion','bs_burger_occ2','bs_burger_occ3','transpa'}
LEAF={('bs_cj_int_door_24',0):85,('bs_cj_int_door_24',2):-85,('bk_toiletdoor_a',0):70,('bk_toiletdoor_b',0):70};GONE=[('bs_cj_int_door_24',1),('burgerking_sign_reflective',5),('burgerking_sign1',1)]+[('crown',i) for i in range(3,8)]      # (the crowns on the tills stay; those by the old road would hang in the air)
AT={};c_={}
for n,RM,t,s,o in K.places(): c_[n]=c_.get(n,-1)+1;AT[n,c_[n]]=t
FOOD={};PL={};BB={}
for n,i,k,tx,b,T,u in all_():
    t=f'{n}/{tx[0]}'
    if n in AWAY or DIRT(tx[0],b) or (n,i) in GONE or t not in KIND: continue
    # (chrome laid hundreds of times over one triangle: once is what one sees, and it is not cut into a million)
    if 'chrome' in t: u=u/max(1.,float(np.ptp(u,axis=1).max()))
    if n=='prop_aircon_l_03': T=T+(1.5,-5.,.27);e=BOXES;e+=[T.reshape(-1,3).min(0),T.reshape(-1,3).max(0)]      # (it hung over the back of the house: onto its flat roof)
    if n=='bk_brand_emissive_logo': o=np.linalg.norm(T.mean(1)-np.median(T.mean(1),0),axis=1)<5;T,u=T[o],u[o]      # (single faces far off)
    m=T.reshape(-1,3).mean(0)
    # its sign on a pole stood by another road: it stands by this one, in front at the right; the rest of that road's boards stay away
    if m[1]<-27 or m[0]<-6 or m[0]>21:
        if not(11<m[0]<18 and -47<m[1]<-38): continue
        T=T+(3.5,11.8,0.)
    if (n,i) in LEAF: T=turned(T-AT[n,i],LEAF[n,i],AT[n,i])
    if n in ONE: FOOD.setdefault((n,i),[]).append((t,T,u));continue
    if n in('bs_cj_bs_door_l','bs_cj_bs_door_r') and KIND[t]['kind']=='glass': continue      # (a sticker that is nothing but clear)
    if n in('bs_cj_bs_door_l','bs_cj_bs_door_r'): emit(f'door_{i}_{"a" if n[-1]=="l" else "b"}',t,T,u);continue
    if b==1 and KIND[t]['kind']=='glass' and 'win' in n and 'toilet' not in n:
        q=T.reshape(-1,3);BB.setdefault((n,i),[q.min(0),q.max(0)]);continue      # (panes of our own)
    q=T.reshape(-1,3);a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1)/2;VIS.append(T);big=a.sum()>3 and a.mean()>.02;out=m[1]<-23.28 or m[2]>4.25 or m[0]>15.85 or m[0]<-.02
    if n in HARD: e=PL.setdefault((n,i),[q.min(0),q.max(0)]);e[0]=np.minimum(e[0],q.min(0));e[1]=np.maximum(e[1],q.max(0))
    if 'halllight' in n or n=='toiletlights': LAMP.append((n,(q.min(0)+q.max(0))/2))
    emit('out' if out and big else 'in' if big else 'fit',t,T,u,0 if big or len(T)>600 else 1.2)
for g in FOOD.values(): thing(ONE[next(k for k,v in FOOD.items() if v is g)[0]],g)
# a bun, its meat and the next bun in one another are one burger
k=0
while k<len(LOOSE):
    a=LOOSE[k];j=next((j for j in range(k+1,len(LOOSE)) if (np.minimum(a[1],LOOSE[j][1])-np.maximum(a[0],LOOSE[j][0]))[:2].min()>.07 and (min(a[1][2],LOOSE[j][1][2])-max(a[0][2],LOOSE[j][0][2]))>-.004 and {a[2],LOOSE[j][2]}=={'pack'} and max(np.ptp(np.array(a[:2])[:,0]),np.ptp(np.array(LOOSE[j][:2])[:,0]))<.18 and any('sesame' in p[0] or 'whopp' in p[0] for p in a[3])),None)
    if j is None: k+=1;continue
    b=LOOSE.pop(j);a[0],a[1]=np.minimum(a[0],b[0]),np.maximum(a[1],b[1]);a[3]=a[3]+b[3]
# and what the files have standing in one another (two boxes pushed together, a centimetre deep) is one thing too: they would spring apart
def yawed(g):
    P=np.concatenate([x[1].reshape(-1,3) for x in g[3]]);b=None
    for a in np.radians(np.arange(0,90,1.)):
        R=np.array([[np.cos(a),np.sin(a)],[-np.sin(a),np.cos(a)]]);q=P[:,:2]@R.T;l,h=q.min(0),q.max(0);e=float(np.prod(h-l))
        if b is None or e<b[0]: b=(e,a,np.array([(x,y) for x in(l[0],h[0]) for y in(l[1],h[1])])@R)
    return b[1],b[2],P[:,2].min(),P[:,2].max()
def deep(a,b):
    d=min(a[3],b[3])-max(a[2],b[2])
    for g in(a[0],a[0]+np.pi/2,b[0],b[0]+np.pi/2): w=np.array([np.cos(g),np.sin(g)]);p,q=a[1]@w,b[1]@w;d=min(d,min(p.max(),q.max())-max(p.min(),q.min()))
    return d
Y=[yawed(g) for g in LOOSE];k=0
while k<len(LOOSE):
    j=next((j for j in range(k+1,len(LOOSE)) if deep(Y[k],Y[j])>.0025),None)
    if j is None: k+=1;continue
    a,b=LOOSE[k],LOOSE.pop(j);Y.pop(j);a[0],a[1]=np.minimum(a[0],b[0]),np.maximum(a[1],b[1]);a[3]=a[3]+b[3];Y[k]=yawed(a)
print('P loose',len(LOOSE),flush=True)
# ---- the house round it
SH=[]
for n,i,k,tx,b,T,u in K.outside():
    t=f'{n}/{tx[0]}'
    if t not in KIND: continue
    emit('out',t,T,u);SH.append(T);VIS.append(T)
def slab(zone,cell,P,uv=None): P=np.array(P,float);emit(zone,cell,P[[[0,1,2],[0,2,3]]],(np.zeros((4,2)) if uv is None else np.array(uv,float))[[[0,1,2],[0,2,3]]])
WA='vb_03_bld2/os_mlbyj_wall_0002';RO='vb_03_bld2/os_ml_ssroof_0001'
# (the block it came from had only its front and its right side: here are its back and its left, up to a parapet round the roof, with what such walls have)
TOP=6.1
def wall(a,b,z0,z1,n):
    a,b=np.array(a,float),np.array(b,float)
    for i in range(n): p,q=a+(b-a)*i/n,a+(b-a)*(i+1)/n;slab('out',WA,[(*p,z0),(*q,z0),(*q,z1),(*p,z1)],[(0,1),(1,1),(1,0),(0,0)])
def obx(lo,hi,cell):
    for t,T,u in bx((0,0,0),np.subtract(hi,lo),cell,lo,0,loose=1): emit('out',t,T,u)
    both(lo,hi)
# (along the dining room a passage runs on its left, with a drinks machine in it: there the wall stands outside that)
IN,OUT,TURN,FR=-1.32,-2.2,-7.9,-23.45      # (as far out as its roof goes)
wall((15.9,.64),(IN,.64),-.1,TOP,6);wall((IN,.64),(IN,TURN),-.1,TOP,3);wall((IN,TURN),(OUT,TURN),-.1,TOP,1);wall((OUT,TURN),(OUT,FR),-.1,TOP,6);wall((OUT,FR),(-.1,FR),-.1,TOP,1)
for a,b in(((IN,TURN,-.1),(0.,.7,TOP)),((OUT,TURN-.1,-.1),(IN,TURN,TOP)),((OUT,FR,-.1),(OUT+.1,TURN,TOP)),((OUT,FR,-.1),(-.1,FR+.1,TOP))): both(a,b)
slab('out',RO,[(OUT,FR,5.99),(-1.25,FR,5.99),(-1.25,TURN,5.99),(OUT,TURN,5.99)])
# its plinth, its piers, the coping on top
obx((IN-.06,TURN,-.1),(IN,.7,.45),'DARK');obx((OUT,TURN,-.1),(IN,TURN+.06,.45),'DARK');obx((OUT-.06,FR,-.1),(OUT,TURN+.06,.45),'DARK');obx((-.2,.64,-.1),(15.95,.7,.45),'DARK')
for x,y in((OUT,-19.4),(OUT,-15.6),(OUT,-11.8),(OUT,-8.12),(IN,-4.6),(IN,-.9)): obx((x-.1,y-.22,.45),(x,y+.22,TOP),WA)
for x in(2.2,6.6,13.4): obx((x-.22,.64,.45),(x+.22,.74,TOP),WA)
obx((IN-.18,TURN-.2,TOP),(IN+.24,.82,TOP+.12),'WHITE');obx((OUT-.18,TURN-.24,TOP),(IN-.18,TURN+.18,TOP+.12),'WHITE');obx((OUT-.18,FR,TOP),(OUT+.24,TURN-.24,TOP+.12),'WHITE');obx((-.32,.4,TOP),(16.,.82,TOP+.12),'WHITE')
# the door the deliveries come to, the kitchen's vents, rainwater pipes
obx((9.35,.64,-.02),(10.65,.72,2.28),'STEEL');obx((9.44,.72,.02),(10.56,.75,2.2),'DARK');obx((10.36,.75,1.),(10.44,.81,1.16),'STEEL')
for x in(3.6,4.9): obx((x-.35,.64,2.6),(x+.35,.72,3.1),'STEEL');[obx((x-.31,.72,2.66+.1*k),(x+.31,.735,2.7+.1*k),'DARK') for k in range(4)]
for x,y in((OUT-.13,-17.5),(IN-.13,-2.8)): obx((x-.05,y-.05,.0),(x+.05,y+.05,TOP),'DARK')
obx((11.9,.7,0.),(12.,.8,TOP),'DARK')
# the sign at its left corner stands on a pier, as its like on the right stands on the roof
for a,b in(((OUT,-21.24),(-4.36,-21.24)),((-4.36,-21.24),(-4.36,-24.22)),((-4.36,-24.22),(OUT,-24.22)),((OUT,-24.22),(OUT,FR))): wall(a,b,-.1,4.5,1)
slab('out',WA,[(OUT,-24.3,4.44),(OUT,-21.2,4.44),(-1.1,-21.2,4.44),(-1.1,-24.3,4.44)])
both((-4.36,-24.22,-.1),(OUT,-21.24,4.5));obx((-4.42,-24.28,-.1),(OUT,-21.18,.45),'DARK')
slab('out',RO,[(-.06,-23.4,4.42),(15.8,-23.4,4.42),(15.8,.06,4.42),(-.06,.06,4.42)])
# (the paving round it is the game's: Paving.cs)
# ---- what it lacked: two toilets, the basins under the mirrors, boxes in the cold room, plants by the doors
KZ=np.load(R+'source/donut/kit.npz');kit=lambda n:(KZ[n+'_T'].astype(float),KZ[n+'_u'].astype(float),KZ[n+'_t'])
def stand(n,at,deg,k=1,hard=True):
    T,u,t=kit(n);T=turned(T,deg,at,k);[emit('fit',str(x),T[t==x],u[t==x]) for x in np.unique(t) if str(x) in KIND]
    if hard: q=T.reshape(-1,3);both(q.min(0),q.max(0))
for x,y in((15.25,-7.77),(15.25,-6.55)): stand('toilet',(x,y,0),-90)
for x,y in((14.16,-7.33),(14.13,-9.55)): s_=-1 if y>-8 else 1;bx((-.55,-.24,.8),(.55,.24,.86),'WHITE',(x,y,0),0);bx((-.26,-.16,.72),(.26,.16,.862),'STEEL',(x,y,0),0,top={'+z':'STEEL2'});both((x-.55,y-.24,.7),(x+.55,y+.24,.86))
for i,(x,y,z) in enumerate(((11.1,-.5,.0),(11.95,-.5,.0),(11.1,-.5,.42),(11.1,-.5,.84),(11.95,-.5,.42),(13.1,-.5,0),(13.1,-.5,.42))): bx((-.3,-.22,0),(.3,.22,.4),'GOLD',(x,y,z),(i*7)%9-4);both((x-.3,y-.24,z),(x+.3,y+.24,z+.4))
# ---- light over the counter and the kitchen, which came with none: flat panels under the ceiling
PANEL=[(3.2,-7.75),(9.0,-7.75),(1.6,-5),(4.8,-5),(8,-5),(1.6,-1.6),(4.8,-1.6),(8,-1.6)]
for x,y in PANEL: bx((-.3,-.3,3.965),(.3,.3,3.995),'WHITE',(x,y,0),0,top={'-z':'GLOWW'})
bx((-.17,-.17,-.2),(.17,.17,11.3),'DARK',(17.65,-31.25,0),0);both((17.48,-31.42,-.2),(17.82,-31.08,11.3))      # (what its sign stands on was the old road's)
# ---- its name: over the counter, and on the board over the doors
print('P name',round(letters('names','HOME OF THE SCHIZO','GLOWR',(6.69,-9.50,3.16),0,.56,FONT('Chango-Regular'),.05),2),round(letters('names','SCHIZO KING','GLOWW',(3.79,-23.97,5.95),0,1.25,FONT('Chango-Regular'),.1),2),flush=True)
# ---- its windows, each pane its own sheet
for (n,i),(l,h) in BB.items():
    c=(l+h)/2
    if h[0]-l[0]<h[1]-l[1]: p=[(c[0],l[1],l[2]),(c[0],h[1],l[2]),(c[0],h[1],h[2]),(c[0],l[1],h[2])]
    else: p=[(l[0],c[1],l[2]),(h[0],c[1],l[2]),(h[0],c[1],h[2]),(l[0],c[1],h[2])]
    quad('panes','glass',[W(*q) for q in p],[(0,0),(1,0),(1,1),(0,1)])
# (and the doors', one in each leaf)
for a,b,x0,x1 in((0,'a',6.411,7.711),(0,'b',7.918,9.218)): quad(f'door_{a}_{b}','glass',[W(*q) for q in((x0,-23.2,.198),(x1,-23.2,.198),(x1,-23.2,2.333),(x0,-23.2,2.333))],[(0,0),(1,0),(1,1),(0,1)])
for a,b,y0,y1 in((1,'a',-13.34,-12.04),(1,'b',-11.833,-10.533)): quad(f'door_{a}_{b}','glass',[W(*q) for q in((15.745,y0,.199),(15.745,y1,.199),(15.745,y1,2.335),(15.745,y0,2.335))],[(0,0),(1,0),(1,1),(0,1)])
print('P panes',len(BB),flush=True)
# ---- what is solid
Z=np.load(S+'solid.npz')['T'].astype(float);tri(Z)
for T in SH:
    a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1)/2
    if (a>.03).any(): tri(T[a>.03])
for (n,i),(l,h) in PL.items():
    # (a shelf with food in it is no block: walk() makes what is seen of it solid)
    if any((np.minimum(h,g[1])-np.maximum(l,g[0])).min()>.003 for g in LOOSE): print('P no block',n,i,flush=True);continue
    both(l,h)
both((-.1,-23.4,-.3),(15.8,.06,-.004));both((-.1,-.02,0),(15.75,.1,4.4));both((-.12,-8.3,0),(0,.1,4.4));both((-.1,-23.4,4.14),(15.8,.06,4.4));both((15.6,-10,0),(15.76,.06,4.4))
SEEN=tree(np.concatenate(VIS));STOPS=np.array([q for q in SOLID if len(q)==3],float)+O_
for s in SOLID:
    if len(s)!=3: q=np.array(s).reshape(-1,4,3)+O_;STOPS=np.concatenate([STOPS,q[:,[0,1,2]],q[:,[0,2,3]]])
if BOXES: both(np.min(BOXES,0),np.max(BOXES,0))
LIP=.22;ASLIT=True      # (what lies close together must not reach each other's plates)
# (the food stays just where the files have it: what goes through it unseen goes)
exec(_m[_m.index('for g in LOOSE[:]:'):_m.index('if not MID:\n    import re')])
exec(open(R+'blender/mall_walk.py').read());walk(0.,[(7.815,-23.2,0,3.0),(15.73,-11.935,90,3.0)],VIS,[(x,-8.45,0,-1) for x in(4.6,6.9,9.2)])
CUT=('sign',);SOFT=lambda z,k:1.0 if z=='fit' or z[0]=='i' and z[1].isdigit() else False
GL=('cj_bs_pos','compscrn','ah_metroscroll','fake_king','logo','color_','bm_fastfood_soda','bm_juicemachine');SCREENS=[('GLOWW',3.2),('GLOWR',(3.2,.5,.4)),('GLOWC',(.5,2.2,3.0)),('SCREEN',1.6)]+[(c,2.0) for c,v in KIND.items() if v['kind']!='glass' and v.get('at') and any(w in c for w in GL)]+[(c,3.0) for c,v in KIND.items() if v.get('at') and ('halllight' in c or 'toiletlights' in c or 'burgerlights' in c)]
SCREENS=[s for s in SCREENS if s[0] in CELL]
def LIGHTS():
    for i,(n,p) in enumerate(LAMP): lamp(f'l{i}','AREA',W(p[0],p[1],p[2]-.06),19 if n!='toiletlights' else 11,(1,.93,.84) if p[1]<-10 else (1,.97,.93),shape='SQUARE',size=.42)
    for i,(x,y) in enumerate(((9.93,-18.03),(5.5,-18.03),(5.53,-13.44),(9.95,-13.44))): lamp(f'p{i}','POINT',W(x,y,2.4),15,(1,.78,.5),shadow_soft_size=.08)
    for i,(x,y) in enumerate(PANEL): lamp(f'k{i}','AREA',W(x,y,3.94),32,(1,.97,.93),shape='SQUARE',size=.55)
    lamp('cold','AREA',W(13.2,-2.1,3.8),80,(.9,.96,1),shape='SQUARE',size=1.2)
print('P',NAME,sum(len(f) for v,f,t in D.values()),'faces',{str(k):len(f) for k,(v,f,t) in D.items() if k[0][0]!='i' or k[0][1]=='n'},'loose',len(LOOSE),'on',tray+1,'solid',len(SOLID),'lamps',len(LAMP),flush=True)
exec(open(R+'blender/ware_bake.py').read())
