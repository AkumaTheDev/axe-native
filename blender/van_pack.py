# The van's four finenesses (van_game.py) with the light of day that reaches each corner, packed as the game reads it, and its pictures.
#   blender.sh -b --python van_pack.py [-- picture.jpg]    -> source/van/out/{van.bytes,van_wide.png,van_fine.png}
import bpy,json,struct,sys,math,time
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R='/root/projects/axe-native/';S=R+'source/van/';O=S+'out/';sys.path.insert(0,R+'blender');import rims
T0=time.time();z=np.load(O+'van_lods.npz');w=np.load(O+'van.npz');BONE=json.loads(str(w['bones']));KEY,M,KIND=(json.loads(str(z[k])) for k in('keys','mats','kind'))
WHEEL='wheel_lf';at=lambda p:np.array(BONE[WHEEL if p=='wheel' else p]) if p!='body' else np.zeros(3)
done=[dict(p=str(z[f'{i}_p']),L=int(z[f'{i}_l']),v=z[f'{i}_v'],n=z[f'{i}_n'],u=z[f'{i}_u'],k=z[f'{i}_k'],f=z[f'{i}_f'],fk=z[f'{i}_fk']) for i in range(int(z['n']))]
# ---- how the paint leans. The model's own corners lean as its rounded rims do; on the large triangles of a panel that ran in teeth from every edge
# (round the wheel arches, along the doors). So each corner is worked out anew: every face that meets there and goes on smoothly counts by its size, so
# that the panel decides and only the thin rim bends.
PAINT=np.array([k in('cookiesblue','23sprinter_sign_1') for k in KEY]);SMOOTH=[math.cos(math.radians(x)) for x in(38,38,27,27)]   # (the coarse ones, seen from afar, have large faces right up to their bends)
def meet(d):
    """of the painted faces: their numbers, their own facing and size, and every pair (corner, face that goes on smoothly from it) with its weight"""
    w_=np.nonzero(PAINT[d['fk']//10])[0];f=d['f'][w_]
    if not len(w_): return None
    T=d['v'][f].astype(float);g=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);a=np.linalg.norm(g,axis=1);g/=np.maximum(a,1e-12)[:,None];g*=np.sign((g*d['n'][f].sum(1)).sum(1)+1e-9)[:,None]
    e=[T[:,(i+1)%3]-T[:,i] for i in range(3)];e=[x/np.maximum(np.linalg.norm(x,axis=1),1e-12)[:,None] for x in e];an=np.stack([np.arccos(np.clip(-(e[i]*e[i-1]).sum(1),-1,1)) for i in range(3)],1).ravel()
    _,at_=np.unique(np.round(T.reshape(-1,3)/2e-4).astype(np.int64),axis=0,return_inverse=True);at_=at_.ravel();o=np.argsort(at_,kind='stable');so=at_[o];lo=np.searchsorted(so,at_);hi=np.searchsorted(so,at_,'right');m=hi-lo
    i=np.repeat(np.arange(len(at_)),m);j=o[np.repeat(lo-np.r_[0,np.cumsum(m)[:-1]],m)+np.arange(m.sum())];ok=(g[i//3]*g[j//3]).sum(1)>SMOOTH[d['L']];i,j=i[ok],j[ok];return w_,g,a/2,i,j//3,(a[j//3]/2+1e-10)*an[j]
for d in done:
    q=meet(d)
    if q is None: continue
    w_,g,a_,i,j,wt=q;n_=np.stack([np.bincount(i,g[j][:,c]*wt,minlength=3*len(w_)) for c in range(3)],1);n_/=np.maximum(np.linalg.norm(n_,axis=1),1e-12)[:,None];f=d['f'][w_].ravel()
    u_,ix=np.unique(np.concatenate([f[:,None],np.round(n_*100).astype(int)],1),axis=0,return_inverse=True);ix=ix.ravel();was=len(d['v']);first=np.zeros(len(u_),int);first[ix]=np.arange(len(ix));d['f']=d['f'].copy();d['f'][w_]=(was+ix).reshape(-1,3)
    for k_ in('v','u','k'): d[k_]=np.concatenate([d[k_],d[k_][u_[:,0]]])
    d['n']=np.concatenate([d['n'],n_[first]]);keep,back=np.unique(d['f'],return_inverse=True);d['f']=back.reshape(-1,3)
    for k_ in('v','n','u','k'): d[k_]=d[k_][keep]
glass=np.array([k==3 for k in KIND]);HUBS=('wheel_lf','wheel_rf','wheel_lr','wheel_rr')
# ---- how much of the sky each corner sees, through glass but not through metal: 40 ways out over its half of the sky
V=[];F=[];o=0
for d in done:
    if d['L']!=1: continue
    f=d['f'][~glass[d['fk']//10]]
    for h in (HUBS if d['p']=='wheel' else (None,)):
        v=d['v']*((-1,-1,1) if h in('wheel_rf','wheel_rr') else 1)+(np.array(BONE[h]) if h else at(d['p']));V.append(v);F.append(f+o);o+=len(v)
V=np.vstack(V);F=np.vstack(F);tree=BVHTree.FromPolygons(V.tolist(),F.tolist())
n=40;i=np.arange(n)+.5;phi=i*math.pi*(3-5**.5);up=1-i/n;WAYS=np.stack([np.cos(phi)*np.sqrt(1-up*up),np.sin(phi)*np.sqrt(1-up*up),up],1)
def sky(P,N):
    # points near one another that face alike see the same
    key=np.concatenate([np.round(P/.03),np.round(N*2)],1);_,first,ix=np.unique(key,axis=0,return_index=True,return_inverse=True);ix=ix.ravel();got=np.zeros(len(first));cast=tree.ray_cast
    for j,q in enumerate(first):
        m=N[q];a=P[q]+m*.012;s=0;t=0
        for c in WAYS:
            # the ways of its own half: mirrored into it, those from above worth most
            d=c-2*m*min(0.,float(c@m))if c@m<0 else c;k=max(0.,float(d@m))*(.35+.65*max(0.,d[2]));t+=k
            if k>0 and cast(Vector(a),Vector(d),6.)[0] is None: s+=k
        got[j]=s/max(t,1e-6)
    return got[ix]
for d in done:
    d['ao']=np.clip(.10+.95*sky(d['v']+at(d['p']),d['n']),0,1)
# (the paint's likewise: what its faces see in their middles, by their size; a corner in a gap sees little, and that too ran in teeth)
for d in done:
    q=meet(d)
    if q is None: continue
    w_,g,a_,i,j,wt=q;f=d['f'][w_];see=np.clip(.10+.95*sky(d['v'][f].mean(1)+at(d['p']),g),0,1);d['ao'][f.ravel()]=np.bincount(i,see[j]*wt,minlength=3*len(w_))/np.bincount(i,wt,minlength=3*len(w_))
print('P sky',round(time.time()-T0),'s',flush=True)
# ---- and whether it may mirror (rims.py)
for L in range(4):
    for alone in(True,False):
        l=[d for d in done if d['L']==L and (d['p']=='wheel')==alone];first=np.r_[0,np.cumsum([len(d['v']) for d in l])];P=np.concatenate([d['v']+at(d['p']) for d in l]);N=np.concatenate([d['n'] for d in l]);Fa=np.concatenate([d['f']+o for d,o in zip(l,first)])
        who=sorted({d['p'] for d in l});own=np.concatenate([np.full(len(d['v']),who.index(d['p'])) for d in l]);hold={};m=rims.mirrors(P,N,Fa,own,.004 if L<2 else .006,hold=hold)
        for d,o in zip(l,first): d['rim']=m[o:o+len(d['v'])]
        # A panel of a few large triangles has corners on its rim only, where nothing mirrors, and that ran in wedges over the whole of it. So a
        # painted triangle is also asked in its middle: if that lies open in a wide panel, all three of its corners mirror, and the step is where the rim is.
        if alone: continue
        paint=np.array([k in('cookiesblue','23sprinter_sign_1') for k in KEY])
        for d in l:
            f=d['f'];T=d['v'][f];long=np.linalg.norm(T-T[:,[1,2,0]],axis=2).max(1);ask=np.nonzero(paint[d['fk']//10]&(long>.03))[0]
            if not len(ask): continue
            n=d['n'][f[ask]].sum(1);n/=np.maximum(np.linalg.norm(n,axis=1),1e-9)[:,None];r=rims.mirrors(P,N,Fa,own,.004 if L<2 else .006,at=(T[ask].mean(1)+at(d['p']),n,np.full(len(ask),who.index(d['p']))),hold=hold)
            want=np.maximum(d['rim'][f[ask]],r[:,None]);more=want-d['rim'][f[ask]]>.04;i_,c_=np.nonzero(more)
            if not len(i_): continue
            # corners that now differ part; those that are alike stay one
            key=np.stack([f[ask][i_,c_],np.round(want[i_,c_]*20).astype(int)],1);u_,ix=np.unique(key,axis=0,return_inverse=True);ix=ix.ravel();was=len(d['v']);d['f']=f.copy();d['f'][ask[i_],c_]=was+ix
            for k_ in('v','n','u','k','ao'): d[k_]=np.concatenate([d[k_],d[k_][u_[:,0]]])
            d['rim']=np.r_[d['rim'],u_[:,1]/20]
            print('P mirrors',d['p'],L,was,'->',len(d['v']),'corners',round(time.time()-T0),'s',flush=True)
print('P rims',round(time.time()-T0),'s',flush=True)
# ---- pictures: one sheet for the small ones, one for the name on its sides
import subprocess;print(subprocess.run(['python3','-I',R+'blender/van_pics.py'],capture_output=True,text=True,check=True).stdout)   # (Blender has no picture library of its own)
# ---- out: x right, y up, z ahead, as Unity has it
sub=lambda m:'glass' if KIND[m]==3 else ('fine' if KEY[m].startswith('23') else 'wide')+('holes' if KIND[m]==2 else '')
Q=w
def rim_of():
    """the steering wheel's own facing and how round it is"""
    d=next(d for d in done if d['p']=='steeringwheel' and d['L']==0);a=d['v'];c=(a.max(0)+a.min(0))/2;s=np.linalg.svd(a-a.mean(0),full_matrices=False)[2][2];s=s*(-1 if s[1]>0 else 1);return s,c,float(np.linalg.norm(a-c,axis=1).max())
# (the middle of its length to the origin, and its wheels on the ground where the car's are)
MOVE=np.array([0,.31,.418]);BONE={n:(np.array(p)+MOVE).tolist() for n,p in BONE.items()}
for d in done:
    if d['p']=='body': d['v']=d['v']+MOVE
s,c,r=rim_of();out=bytearray();tot=[0]*4
head=dict(mats=M,kind=KIND,grid=[3,1,1],layers=[9,1,1],bones={n:[p[0],p[2],p[1]] for n,p in BONE.items()},rim=[float(s[0]),float(s[2]),float(s[1]),float(c[0]),float(c[2]),float(c[1]),r],parts=[])
for d in done:
    for q in sorted({sub(int(m)) for m in np.unique(d['fk']//10)}):
        pick=np.array([sub(int(m))==q for m in d['fk']//10]);u,ix=np.unique(d['f'][pick],return_inverse=True);a=np.zeros((len(u),12),'<f4');a[:,0:3]=d['v'][u][:,[0,2,1]];a[:,3:6]=d['n'][u][:,[0,2,1]];a[:,6]=d['u'][u,0];a[:,7]=1-d['u'][u,1];a[:,8]=d['k'][u]//10;a[:,9]=d['k'][u]%10
        # its lamps burn only where the picture is lit
        a[:,10]=d['ao'][u];a[:,11]=d['rim'][u];f=ix.reshape(-1,3)[:,[0,2,1]].astype('<i4');tot[d['L']]+=len(f)*(4 if d['p']=='wheel' else 1);head['parts'].append(dict(name=d['p'],lod=d['L'],sub=q,verts=len(a),faces=len(f),at=len(out)));out+=a.tobytes()+f.tobytes()
h=json.dumps(head).encode();h+=b' '*(-len(h)%4);open(O+'van.bytes','wb').write(struct.pack('<4sI',b'CAR1',len(h))+h+out)
print('P van',tot,'triangles at its four finenesses',len(out),'bytes',len(M),'materials; steering wheel faces',s.round(3),'middle',c.round(3),'round',round(r,3),round(time.time()-T0),'s')
