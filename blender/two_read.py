# The second shop's pieces in the rooms' own straight axes (x, y, z up, the floor at 0), without what lies under it and without its grow room.
import numpy as np,json,math
S='/root/projects/axe-native/source/store2/';P=json.load(open(S+'places.json'));_m=next(p for p in P if p['name']=='MilosCookiesCol')
def turn(q): x,y,z,w=q;return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
_a=2*math.asin(_m['rot'][2]);_R=np.array([[math.cos(_a),-math.sin(_a),0],[math.sin(_a),math.cos(_a),0],[0,0,1]]);_t=np.array(_m['pos'])-np.array((-935.6,-1174.4,9.58))
def pieces():
    """name, number, picture, kind of glass or not, corners (n,3,3), their places in the picture (n,3,2)"""
    L=[(p['name'],turn((-p['rot'][0],-p['rot'][1],-p['rot'][2],p['rot'][3])),np.array(p['pos'])) for p in P if not p['name'].startswith('0x') and p['name'] not in('MilosCookiesCol','CookiesBackRoom')]
    for n,R,t in L+[('vb_24_bld1',None,None)]:
        z=np.load(S+n+'.npz');J=json.load(open(S+n+'.json'))
        for k in range(J['n']):
            p=z[f'{k}_pos'][:,:3].astype(float);f=z[f'{k}_f'];p=(p-_t)@_R if R is None else p@R.T+t
            if n=='MilosCookies': f=f[p[f][:,:,2].max(1)>-.35]
            if not len(f): continue
            sh=J['shaders'][z[f'{k}_s'][0]];uv=z[f'{k}_uv0'].astype(float) if f'{k}_uv0' in z.files else np.zeros((len(p),2));yield n,k,(sh['tex'] or ['-'])[0],sh['bucket'],p[f],uv[f]
def section(T,z):
    """where a level plane cuts triangles: lines (m,2,2)"""
    d=T[:,:,2]-z;o=[]
    for a,b,c in((0,1,2),(1,2,0),(2,0,1)):
        m=(d[:,a]>0)&(d[:,b]<=0)&(d[:,c]<=0)|(d[:,a]<=0)&(d[:,b]>0)&(d[:,c]>0);A,B,C=T[m,a],T[m,b],T[m,c];da,db,dc=d[m,a][:,None],d[m,b][:,None],d[m,c][:,None];o.append(np.stack([A+(B-A)*da/(da-db),A+(C-A)*da/(da-dc)],1)[:,:,:2])
    return np.concatenate(o)
