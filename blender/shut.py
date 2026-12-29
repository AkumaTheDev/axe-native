# The three people with their eyes shut, for blinking: skin over the painted eye and one lash line, as the hero's own shut eyes are drawn.
# Painted on the head seen straight on (face.py), then put where each spot of the texture lies on it.   ~/tools/py/bin/python shut.py
#   -> unity/Assets/Game/Textures/person_N_shut.jpg
from face import *
from PIL import ImageDraw,ImageFilter
S=1800;K=S/900;G=P+'unity/Assets/Game/Textures/'
# what the eye covers (the lid's crease with it, never the brow, the tattoo over the first one's eye or the cross beside the third's), in a head 900 across
EYE={1:([(180,592),(180,545),(196,517),(211,497),(226,478),(250,466),(275,457),(305,457),(338,464),(346,480),(360,500),(374,540),(377,585),(368,625),(347,664),(238,666),(212,632),(196,602)],
 [(518,503),(533,485),(543,462),(575,451),(610,450),(650,464),(674,490),(692,515),(707,560),(705,594),(691,622),(660,666),(553,666),(527,632),(514,590),(514,540)]),
2:([(193,603),(193,570),(205,540),(224,510),(229,490),(262,474),(300,472),(335,477),(352,492),(367,520),(378,570),(378,607),(364,642),(342,668),(238,668),(210,632),(199,612)],
 [(523,612),(523,560),(530,520),(548,486),(575,473),(605,470),(640,479),(674,500),(692,530),(707,590),(702,614),(687,637),(657,668),(558,668),(532,642)]),
3:([(203,592),(203,550),(211,510),(221,480),(250,458),(300,443),(340,450),(367,468),(380,505),(389,550),(383,597),(362,634),(330,652),(265,650),(228,626),(209,602)],
 [(507,560),(513,510),(533,468),(560,450),(605,443),(650,454),(677,480),(690,530),(693,582),(684,612),(662,634),(640,652),(570,652),(533,629),(512,597)])}
# no skin to take the lid's colour from: the first one's brow and tattoo
INK={1:[(120,380),(372,380),(372,478),(260,494),(222,524),(200,558),(165,562),(120,530)]}
# the lash line from the outer corner in: the flick, down, along
def lash(b,right):
    xs=[q[0] for q in b];lo,hi=min(xs),max(xs);ys=[q[1] for q in b];h=max(ys)-min(ys);y=max(ys)-h*.33;w=hi-lo
    c=[(.05,-.17),(.16,-.045),(.34,.045),(.56,.065),(.76,.03),(.93,-.035)]
    return [((hi-u*w) if right else (lo+u*w),y+v*h) for u,v in c]
def smooth(p,n=160):
    p=np.array(p,float);q=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]);o=[]
    for t in np.linspace(0,len(p)-1-1e-6,n):
        i=int(t);f=t-i;a,b,c,d=q[i:i+4];o.append(.5*(2*b+(c-a)*f+(2*a-5*b+4*c-d)*f*f+(3*b-a-3*c+d)*f**3))
    return np.array(o)
def fill(I,m):
    """skin carried in from all round the hole, coarse first"""
    if min(m.shape)<12: 
        w=(~m)[...,None];I=np.where(m[...,None],(I*w).sum((0,1))/w.sum(),I)
    else:
        h,w=[v//2*2 for v in m.shape];g=(~m[:h,:w]).astype(float);a=(I[:h,:w]*g[...,None]).reshape(h//2,2,w//2,2,3).sum((1,3));n=g.reshape(h//2,2,w//2,2).sum((1,3))
        small=fill(a/np.maximum(n,1)[...,None],n==0);up=np.repeat(np.repeat(small,2,0),2,1);up=np.pad(up,((0,m.shape[0]-h),(0,m.shape[1]-w),(0,0)),'edge');I=np.where(m[...,None],up,I)
    for _ in range(60):
        p=np.pad(I,((1,1),(1,1),(0,0)),'edge');I=np.where(m[...,None],(p[:-2,1:-1]+p[2:,1:-1]+p[1:-1,:-2]+p[1:-1,2:])/4,I)
    return I
if __name__=='__main__':
    import sys
    for i in map(int,sys.argv[1:] or '123'):
        tex=Image.open(f'{G}person_{i}_diff.jpg').convert('RGB');im,(s,x0,top)=front(i,tex,S);F=np.asarray(im).astype(float)
        hole=Image.new('L',(S,S));d=ImageDraw.Draw(hole)
        for b in EYE[i]: d.polygon([(x*K,y*K) for x,y in b],fill=255)
        m=np.asarray(hole.filter(ImageFilter.MaxFilter(7)))>0;y,x=np.where(m);a,b,c,e=y.min()-40,y.max()+40,x.min()-40,x.max()+40;ink=Image.new('L',(S,S));ImageDraw.Draw(ink).polygon([(x*K,y*K) for x,y in INK.get(i,[(0,0),(1,0),(0,1)])],fill=255);n=m|(np.asarray(ink)>0);F[a:b,c:e]=fill(F[a:b,c:e],n[a:b,c:e])
        line=Image.new('L',(S*2,S*2));d=ImageDraw.Draw(line)
        for n,q in enumerate(EYE[i]):
            for j,(X,Y) in enumerate(smooth(lash(q,n==1))):
                t=j/159;r=(1.4+7.6*min(1,t/.22)**.8*min(1,(1-t)/.55)**.6)*K;d.ellipse((X*K*2-r,Y*K*2-r,X*K*2+r,Y*K*2+r),fill=255)
        l=np.asarray(line.resize((S,S),Image.LANCZOS)).astype(float)[...,None]/255;F=F*(1-l)+np.array([20,13,12])*l
        soft=np.asarray(hole.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(2))).astype(float)/255;soft=np.maximum(soft,l[...,0])
        # every spot of the texture that is seen from the front
        p,uv,tr=load(i);T=np.asarray(tex).astype(float);H,W=T.shape[:2];pos=raster(uv[tr]*[W,H],np.concatenate([p[tr],np.zeros((len(tr),3,1))],-1),W,H);C=np.stack([(p[tr][...,0]-x0)*s,(top-p[tr][...,1])*s],-1);deep=raster(C,np.concatenate([p[tr][...,:2],p[tr][...,2:]],-1),S,S,True)[...,-1]
        on=~np.isnan(pos[...,0]);q=np.nan_to_num(pos);u,v=(q[...,0]-x0)*s-.5,(top-q[...,1])*s-.5;ok=on&(u>1)&(v>1)&(u<S-2)&(v<S-2);ui,vi=np.clip(u,1,S-3),np.clip(v,1,S-3);a,b=ui.astype(int),vi.astype(int);fu,fv=ui-a,vi-b
        near=np.nan_to_num(deep,nan=-9)[np.clip(np.rint(vi).astype(int),0,S-1),np.clip(np.rint(ui).astype(int),0,S-1)];ok&=q[...,2]>near-.03
        def at(M): M=M if M.ndim==3 else M[...,None];return M[b,a]*((1-fu)*(1-fv))[...,None]+M[b,a+1]*(fu*(1-fv))[...,None]+M[b+1,a]*((1-fu)*fv)[...,None]+M[b+1,a+1]*(fu*fv)[...,None]
        w=at(soft)*ok[...,None];N=T*(1-w)+at(F)*w
        # the margin round each piece follows its edge, or a dark line would show at the seam
        have=on.copy();ch=(w[...,0]>.01)
        for _ in range(4):
            sm=np.zeros_like(N);cn=np.zeros((H,W));cc=np.zeros((H,W),bool)
            for dy,dx in((0,1),(0,-1),(1,0),(-1,0)): r=lambda M:np.roll(M,(dy,dx),(0,1));sm+=r(N)*r(have)[...,None];cn+=r(have);cc|=r(ch)
            new=~have&cc&(cn>0);N[new]=sm[new]/cn[new][:,None];have|=new;ch|=new
        Image.fromarray(N.clip(0,255).astype(np.uint8)).save(f'{G}person_{i}_shut.jpg',quality=95);print(i,'spots painted',int((w>.5).sum()))
