# What stands on the shop's tables, each thing for itself so that it can be knocked off: trays, jars, boxes and the weed.
# The weed, which came as one flat picture a tray, gets a body of its own.
import math
from collections import defaultdict
def pieces(g,q=500):
    key=[tuple(round(c*q) for c in p) for p in g['v']];L={}
    def r(k):
        while L.setdefault(k,k)!=k: k=L[k]
        return k
    T=[g['idx'][a:a+3] for a in range(0,len(g['idx']),3)];P=defaultdict(list)
    for t in T:
        for i in t[1:]: L[r(key[i])]=r(key[t[0]])
    for t in T:
        if len({key[i] for i in t})==3: P[r(key[t[0]])].append(t)
    return list(P.values())
def part(g,T):
    at={};o=dict(tex=g['tex'],v=[],n=[],uv=[],idx=[])
    for t in T:
        for i in t:
            if i not in at: at[i]=len(o['v']);o['v'].append(tuple(g['v'][i]));o['n'].append(tuple(g['n'][i]));o['uv'].append(tuple(g['uv'][i]))
            o['idx'].append(at[i])
    return o
def span(L): p=[v for g in L for v in g['v']];return [min(c[i] for c in p) for i in range(3)],[max(c[i] for c in p) for i in range(3)]
def buds(sheets,png,floor):
    # the four in the picture: their outline from the middle, a swelling body, its own picture above and below
    import numpy as np
    import bpy
    im=bpy.data.images.load(png);im.scale(256,256);A=np.array(im.pixels[:]).reshape(256,256,4)[::-1]*255;bpy.data.images.remove(im);M=A[...,3]>128;L=A[...,:3].mean(2);N=15;S=[]
    for X,Y in((0,0),(1,0),(0,1),(1,1)):
        m=np.zeros_like(M);m[Y*128:Y*128+128,X*128:X*128+128]=M[Y*128:Y*128+128,X*128:X*128+128];yy,xx=np.nonzero(m);c=(xx.mean(),yy.mean());R=[]
        for k in range(N):
            a=2*math.pi*k/N;r=0
            while r<120:
                x,y=int(c[0]+math.cos(a)*(r+1)),int(c[1]+math.sin(a)*(r+1))
                if not(0<=x<256 and 0<=y<256 and m[y,x]): break
                r+=1
            R.append(r*.95)
        S.append((c,R,m))
    out=[];had=[]
    for g in sheets:
        # where the sheet lies: point = o + u*U + v*V
        Q=np.array([[1,u,v] for u,v in g['uv']]);B=np.linalg.lstsq(Q,np.array(g['v'])[:,:2],rcond=None)[0]
        for (c,R,m) in S:
            to=lambda x,y:B[0]+B[1]*(x/256)+B[2]*(y/256-1)
            mid=to(*c);size=np.linalg.norm(B[1])/256*np.mean(R)*.84
            if any(np.linalg.norm(mid-h)<(size+s)*.93 for h,s in had) or abs(mid[0])+size>.235 or abs(mid[1])+size>.165: continue
            had.append((mid,size));o=dict(tex=g['tex'],v=[],n=[],uv=[],idx=[]);tall=size*.62
            for side in(1,-1):
                base=len(o['v'])
                for f in(0,.45,.8,1):
                    for k in range(1 if f==0 else N):
                        a=2*math.pi*k/N;x,y=c[0]+math.cos(a)*R[k]*f,c[1]+math.sin(a)*R[k]*f;p=mid+(to(x,y)-mid)*.84
                        rough=(L[min(255,int(y)),min(255,int(x))]-110)/255*.5;h=math.sqrt(1-f*f)*(1+rough if f else 1)*tall*(1 if side>0 else .55)
                        o['v'].append((float(p[0]),float(p[1]),floor+tall*.6+side*h));o['uv'].append((x/256,y/256-1))
                ring=lambda r,k:base+1+(r-1)*N+k%N;T=[]
                for k in range(N):
                    T.append((base,ring(1,k),ring(1,k+1)))
                    for r in(1,2): T+=[(ring(r,k),ring(r+1,k),ring(r+1,k+1)),(ring(r,k),ring(r+1,k+1),ring(r,k+1))]
                V=np.array(o['v']);up=np.cross(V[T[0][1]]-V[T[0][0]],V[T[0][2]]-V[T[0][0]])[2]>0
                o['idx']+=[i for t in T for i in (t if up==(side>0) else t[::-1])]
            V=np.array(o['v']);n=np.zeros_like(V)
            for a in range(0,len(o['idx']),3): t=o['idx'][a:a+3];w=np.cross(V[t[1]]-V[t[0]],V[t[2]]-V[t[0]]);n[t]+=w
            # the two halves meet at the edge
            edge=[i for i in range(len(V)) if (i%(1+3*N))>=1+2*N]
            for i in edge[:N]: j=i+1+3*N;n[i]=n[j]=n[i]+n[j]
            o['n']=[tuple(x) for x in (n/np.maximum(np.linalg.norm(n,axis=1),1e-12)[:,None]).tolist()];out.append([o])
    return out
def things(G,tex):
    # one plate's list of things: (kind, its parts), the tray first
    tray=[g for g in G if 'ookies' in g['tex'].lower()];weed=[g for g in G if g['tex'].endswith('c16')];rest=[g for g in G if g not in tray and g not in weed]
    P=[part(g,T) for g in rest for T in pieces(g)];by=list(range(len(P)))
    def r(i):
        while by[i]!=i: i=by[i]
        return i
    B=[span([p]) for p in P]
    for i in range(len(P)):
        for j in range(i):
            if all(B[i][0][c]<B[j][1][c]+.0008 and B[j][0][c]<B[i][1][c]+.0008 for c in range(3)): by[r(i)]=r(j)
    C=defaultdict(list)
    for i,p in enumerate(P): C[r(i)].append(p)
    out=[('tray',[part(g,T) for g in tray for T in pieces(g)])]
    for c in C.values():
        lo,hi=span(c);out.append(('box' if sum(len(p['idx']) for p in c)<60 else 'jar' if hi[0]-lo[0]>.1 else 'tub',c))
    if weed: out+=[('weed',b) for b in buds([part(g,T) for g in weed for T in pieces(g)],tex+weed[0]['tex']+'.png',.004)]
    return out
