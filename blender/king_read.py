# Schizo King's pieces in the rooms' own axes: the burger place, and what the second file lays over it.
#   pieces() -> model, which of its kind, number, pictures, glass or not, corners (n,3,3), their places in the picture (n,3,2; v down)
import numpy as np,json,os
S='/root/projects/axe-native/source/king/';P=json.load(open(S+'places.json'))
def turn(q): x,y,z,w=q;return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
back=lambda q:turn((-q[0],-q[1],-q[2],q[3]))
# the map says where the rooms are; their own things are told from there
_h=next(p for p in P if p['name']=='bs_burgershot');HR=turn(_h['rot']);HT=np.array(_h['pos'])
def places():
    """name, turn, place, size, from the second file or not"""
    for p in P:
        if p['name']=='bs_burgershot': continue
        R,t=back(p['rot']),np.array(p['pos']);over=p['file'].endswith('.ymap')
        if over: R,t=HR.T@R,HR.T@(t-HT)
        yield p['name'],R,t,p['scale'],over
_m={}
def model(n):
    if n not in _m:
        d=next((S+f'out/{k}/{n}' for k in('bk','shot') if os.path.exists(S+f'out/{k}/{n}.json')),None);_m[n]=d and (dict(np.load(d+'.npz')),json.load(open(d+'.json')))
    return _m[n]
def pieces():
    c={}
    for n,R,t,s,over in places():
        m=model(n)
        if not m: continue
        z,J=m;c[n]=c.get(n,-1)+1
        for k in range(J['n']):
            f=z[f'{k}_f']
            if not len(f): continue
            p=(z[f'{k}_pos'][:,:3].astype(float)*(s[0],s[0],s[1]))@R.T+t;sh=J['shaders'][z[f'{k}_s'][0]];uv=z[f'{k}_uv0'].astype(float) if f'{k}_uv0' in z else np.zeros((len(p),2));yield n,c[n],k,sh['tex'] or ['-'],sh['bucket'],p[f],uv[f]
# the house it is in came as part of a bigger block (vb_03_bld2): what of that stands round these rooms, and is not the old shop's name
SHELL=dict(os_mlbyj_wall_0002='wall',im_wall12='wall',sc01_rnad_wall_0002='wall',os_ml_ssroof_0001='roof',cm_wood_01='trim',sc1_13_rsn_am_burger_roof='tiles',vb_03_bldtxd_win_d='trim',vb_03_bld2_win_doors_d='doors',rsn_am_hedge_03='hedge')
def outside():
    z,J=model('vb_03_bld2');at=np.array([-1175.293,-907.211,14.749]);lo,hi=np.array([-1.3,-26.2,-.3]),np.array([18,.6,10])
    for k in range(J['n']):
        sh=J['shaders'][z[f'{k}_s'][0]];t=(sh['tex'] or ['-'])[0]
        if t not in SHELL: continue
        P=(z[f'{k}_pos'][:,:3].astype(float)+at-HT)@HR;f=z[f'{k}_f'];T,u=P[f],z[f'{k}_uv0'].astype(float)[f]
        # cut to the plot, face by face
        for ax in(0,1):
            for s,w in((1,hi[ax]),(-1,-lo[ax])):
                o=[];v=[];d=s*T[:,:,ax]-w;inn=(d<=1e-6).all(1);o.append(T[inn]);v.append(u[inn]);a=[];b=[]
                for q,r,e in zip(T[~inn],u[~inn],d[~inn]):
                    if (e>0).all(): continue
                    X=[]
                    for i in range(3):
                        j=(i+1)%3
                        if e[i]<=0: X.append((q[i],r[i]))
                        if e[i]*e[j]<0: m=e[i]/(e[i]-e[j]);X.append((q[i]+(q[j]-q[i])*m,r[i]+(r[j]-r[i])*m))
                    for i in range(1,len(X)-1): a.append([X[0][0],X[i][0],X[i+1][0]]);b.append([X[0][1],X[i][1],X[i+1][1]])
                T=np.concatenate(o+[np.array(a).reshape(-1,3,3)]);u=np.concatenate(v+[np.array(b).reshape(-1,3,2)])
        if len(T): yield 'vb_03_bld2',0,k,[t],0,T,u
_all=None
def picture(n,t):
    """the file of a model's picture: its own before any other of that name"""
    global _all
    if _all is None: _all={f.lower()[:-4]:S+f'out/{d}/tex/{f}' for d in('shot','bk') for f in os.listdir(S+f'out/{d}/tex')}
    d=S+f'out/own/{n.lower()}/tex/';own={f.lower()[:-4]:d+f for f in os.listdir(d)} if os.path.isdir(d) else {}
    for L in(own,_all):
        q=L.get(t) or next((L[h] for h in L if h==t+t+'_a' or h.startswith(t) and h.endswith('_a')),None)
        if q: return q
