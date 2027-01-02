# The mall's own solids (.ybn), in its axes, part by part -> source/mall/solid.npz {part}: (n,3,3); a part is a shop, or 'mall' for what is between them.
#   ~/tools/py/bin/python -I mall_col.py
import os,sys;sys.path.insert(0,'/root/projects/axe-native/blender')
import numpy as np,mall_read as m
from rsc import R
D=m.S+'open/x64/replacement.rpf/'
PART=dict(MilosChickFilAMall='ape',MilosFootlockerMall='foot',MilosHMMall='gm',MilosIceBoxMall='ice',MilosMallDiorStore='dyor',MilosMallDunkin='dip',MilosMallKFCCol='sfc',MilosMallNailSaloon='nail',MilosPhoneStoreMall='moon',MilosStarbucks='bags',MilosVictoriaSecret='sat',MilosMallYMAP='mall',MallProps='mall',LogosMall='mall')
def box(c,e):
    lo,hi=np.minimum(c,e),np.maximum(c,e);x=[lo,hi];p=lambda a,b,d:(x[a][0],x[b][1],x[d][2]);Q=[(p(0,0,0),p(1,0,0),p(1,0,1),p(0,0,1)),(p(1,1,0),p(0,1,0),p(0,1,1),p(1,1,1)),(p(0,1,0),p(0,0,0),p(0,0,1),p(0,1,1)),(p(1,0,0),p(1,1,0),p(1,1,1),p(1,0,1)),(p(0,0,1),p(1,0,1),p(1,1,1),p(0,1,1)),(p(0,1,0),p(1,1,0),p(1,0,0),p(0,0,0))]
    return [t for a,b,c,d in Q for t in((a,b,c),(a,c,d))]
def read(f):
    T=[];odd={}
    for g in R(D+f).bound(0):
        V=np.array(g['V'],float)
        if g['tri']: T.append(V[np.array(g['tri'])])
        for o in g['other']:
            odd[o[0]]=odd.get(o[0],0)+1
            if o[0]=='box':      # four corners that do not share an edge
                a,b,c,d=V[np.array(o[1])&0x7fff];mid=(a+b+c+d)/4;x,y,z=(a+b)/2-mid,(a+c)/2-mid,(a+d)/2-mid;M=np.stack([x,y,z]);T.append(np.array(box((-1,-1,-1),(1,1,1)))@M+mid)
    return np.concatenate(T),odd
if __name__=='__main__':
    out={}
    for f,p in PART.items():
        y='MilosMallExteriorCol' if f=='MilosMallYMAP' else m.SHOP.get(f,f)+('' if f.endswith('Col') or f=='MilosHMMall' else 'Col')
        if f in('MallProps','LogosMall'): continue
        T,odd=read(y+'.ybn')
        if p!='mall': R_,t=m.ROOMS[m.SHOP.get(f,f)];T=(T@R_.T+t-m._t)@m._R
        else: T=(T-m._t)@m._R
        out[p]=T.astype('f4');print(p,len(T),'triangles',odd,T.min((0,1)).round(1),T.max((0,1)).round(1))
    np.savez_compressed(m.S+'solid.npz',**out)
