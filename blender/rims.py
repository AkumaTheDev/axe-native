# How wide the surface is about each corner of the car (metres): the area about it that lies the same way, over the length of what was looked
# at. The panels end in rounded rims a few millimetres wide; from the side those mirror the sky, and being thinner than a point of the
# picture they came and went as rows of white dots. And the walls in the gaps between two panels mirror each other, not the sky. Knowing
# both, Car.shader lets only what is wide enough to be seen, and open, mirror so.
import numpy as np
REACH=.02

def widths(P,N,F,part,grain=.004,alike=35.,seed=5,at=None,hold=None):
    """part: which door or lid a corner belongs to; what lies the same way counts only on the same one, what stands before it on any.
    at: (places, normals, parts) to be asked about, if not the corners themselves. hold: a dict that keeps what was scattered over the
    surface, for asking about the same surface again."""
    if hold: return _ask(*hold["it"],*at,grain,alike)
    a,b,c=P[F[:,0]],P[F[:,1]],P[F[:,2]];x=np.cross(b-a,c-a);l=np.linalg.norm(x,axis=1);area=l/2;fn=x/np.maximum(l,1e-14)[:,None]
    # the faces lie as their corners' normals do
    fn*=np.sign((fn*(N[F[:,0]]+N[F[:,1]]+N[F[:,2]])).sum(1)+1e-9)[:,None]
    rnd=np.random.default_rng(seed);much=area/grain**2;many=np.floor(much+rnd.random(len(F))).astype(int);t=np.repeat(np.arange(len(F)),many)
    u=rnd.random((len(t),2));u[u.sum(1)>1]=1-u[u.sum(1)>1];q=a[t]+(b-a)[t]*u[:,:1]+(c-a)[t]*u[:,1:]
    lo=P.min(0)-2*REACH;size=((P.max(0)-lo)/REACH).astype(int)+3
    code=lambda g:(g[:,0]*size[1]+g[:,1])*size[2]+g[:,2]
    k=code(((q-lo)/REACH).astype(int));o=np.argsort(k);k,q,fq=k[o],q[o].astype('f4'),fn[t][o].astype('f4');qp=part[F[t,0]][o]
    if at is not None: P,N,part=at
    if hold is not None: hold['it']=(k,q,fq,qp,lo,size)
    return _ask(k,q,fq,qp,lo,size,P,N,part,grain,alike)

def _ask(k,q,fq,qp,lo,size,P,N,part,grain,alike):
    code=lambda g:(g[:,0]*size[1]+g[:,1])*size[2]+g[:,2]
    got=np.zeros(len(P));shut=np.zeros(len(P));g=((P-lo)/REACH).astype(int);lim=np.cos(np.radians(alike));Pf,Nf=P.astype('f4'),N.astype('f4')
    for d in np.ndindex(3,3,3):
        h=code(g+np.array(d)-1);s,e=np.searchsorted(k,h),np.searchsorted(k,h,'right');n=e-s;w=np.nonzero(n)[0]
        for some in np.array_split(w,max(1,int(n.sum()//4e6)+1)):
            m=n[some];i=np.repeat(some,m);j=np.repeat(s[some]-np.r_[0,np.cumsum(m)[:-1]],m)+np.arange(m.sum())
            v=q[j]-Pf[i];d2=(v*v).sum(1);near=d2<REACH**2;i,j,v,d2=i[near],j[near],v[near],d2[near];nf=Nf[i]
            ok=((fq[j]*nf).sum(1)>lim)&(qp[j]==part[i]);got+=np.bincount(i[ok],minlength=len(P))
            r=np.sqrt(np.maximum(d2,1e-12));up=(v*nf).sum(1)/r;w_=np.where(up>.12,up*np.abs((v*fq[j]).sum(1))/r/np.maximum(d2,grain**2),0);shut+=np.bincount(i,w_,minlength=len(P))
    shut=np.minimum(shut*grain**2/np.pi,1)
    return got*grain**2/(2*REACH),shut

def mirrors(P,N,F,part,grain=.004,at=None,hold=None):
    """0: too thin or too shut in to mirror the sky, 1: a panel."""
    w,shut=widths(P,N,F,part,grain,at=at,hold=hold);return np.minimum(np.clip((w-.01)/.008,0,1),np.clip((.2-shut)/.15,0,1))
