# The pictures of the wardrobe, made from the owner's own artwork (Schizo Bro Baker's layers) and the pictures of the Schizodio file.
# python (numpy, pillow): art.py <layers> <source> <Resources/wear> [faces] [mouths] [tops] [caps]
# Faces are drawn as seen straight from the front (FX, FZ below) and lie on a piece of the head itself, so nothing can come through them.
import sys,os,glob,json,numpy as np
from PIL import Image
L,SRC,OUT=[a.rstrip('/')+'/' for a in sys.argv[1:4]];ONLY=[a[1:] for a in sys.argv[4:] if a[0]=='+'];WHAT=[a for a in sys.argv[4:] if a[0]!='+'] or ['faces','tops','caps']
Z=np.load(SRC+'face.npz');G=np.load(SRC+'eyehom.npy')
# ---- small tools; colours are multiplied by their alpha unless said otherwise
def pre(a): a=a.copy();a[...,:3]*=a[...,3:];return a
def straight(a): r=a.copy();r[...,:3]/=np.maximum(a[...,3:],1e-4);return np.clip(r,0,1)
def read(p,size=None):
    i=Image.open(p).convert('RGBA');i=i if size is None or i.size==size else i.resize(size,Image.LANCZOS);return np.array(i,'f4')/255
def layer(n): return read(L+n+'.png',(1024,1024))
def around(m): q=np.pad(m,1);return [q[1+y:q.shape[0]-1+y,1+x:q.shape[1]-1+x] for y in(-1,0,1) for x in(-1,0,1)]
def grow(m,n):
    for _ in range(n): m=np.any(around(m),0)
    return m
def shrink(m,n): return ~grow(~m,n)
def clean(a,deep=3):
    'the rim of a cut-out keeps the paper it was cut from: its colour is taken from further inside'
    al=a[...,3];inner=al>.99
    for _ in range(deep-1): inner=np.all(around(inner),0)
    r=a[...,:3].copy();have=inner.copy()
    for _ in range(deep+9):
        s=np.zeros_like(r);n=np.zeros(al.shape)
        for dy in(-1,0,1):
            for dx in(-1,0,1):
                if dx or dy: h=np.roll(have,(dy,dx),(0,1));s+=np.roll(r,(dy,dx),(0,1))*h[...,None];n+=h
        new=~have&(n>0);r[new]=(s/np.maximum(n,1)[...,None])[new];have|=new
    o=a.copy();m=have&~inner;o[...,:3][m]=r[m];return o
def samp(a,u,v):
    h,w=a.shape[:2];x0=np.floor(u).astype(int);y0=np.floor(v).astype(int);fx=(u-x0)[...,None];fy=(v-y0)[...,None];r=0
    for dx,dy,q in((0,0,(1-fx)*(1-fy)),(1,0,fx*(1-fy)),(0,1,(1-fx)*fy),(1,1,fx*fy)):
        x=x0+dx;y=y0+dy;ok=((x>=0)&(x<w)&(y>=0)&(y<h))[...,None];r=r+q*ok*a[np.clip(y,0,h-1),np.clip(x,0,w-1)]
    return r
def raster(P,Q,w,h):
    out=np.full((h,w,Q.shape[-1]),np.nan)
    for p,q in zip(P,Q):
        x0,y0=np.maximum(np.floor(p.min(0)).astype(int),0);x1,y1=np.minimum(np.ceil(p.max(0)).astype(int)+1,[w,h])
        if x1<=x0 or y1<=y0: continue
        d=(p[1,0]-p[0,0])*(p[2,1]-p[0,1])-(p[2,0]-p[0,0])*(p[1,1]-p[0,1])
        if abs(d)<1e-9: continue
        yy,xx=np.mgrid[y0:y1,x0:x1]+.5;b=((xx-p[0,0])*(p[2,1]-p[0,1])-(p[2,0]-p[0,0])*(yy-p[0,1]))/d;c=((p[1,0]-p[0,0])*(yy-p[0,1])-(xx-p[0,0])*(p[1,1]-p[0,1]))/d;m=(b>=-1e-3)&(c>=-1e-3)&(b+c<=1.001)
        out[y0:y1,x0:x1][m]=(q[0]+b[...,None]*(q[1]-q[0])+c[...,None]*(q[2]-q[0]))[m]
    return out
def hom(h,x,y): d=h[6]*x+h[7]*y+1;return (h[0]*x+h[1]*y+h[2])/d,(h[3]*x+h[4]*y+h[5])/d
def fit4(src,dst):
    A=[];b=[]
    for (x,y),(X,Y) in zip(src,dst): A+=[[x,y,1,0,0,0,-x*X,-y*X],[0,0,0,x,y,1,-x*Y,-y*Y]];b+=[X,Y]
    return np.linalg.lstsq(np.array(A,float),np.array(b,float),rcond=None)[0]
def fill(a):
    'whatever is empty takes the colour next to it (a pyramid: down, then up)'
    a=a.copy()
    if min(a.shape[:2])<2 or a[...,3].min()>.99: r=straight(a);r[...,3]=1;return r
    h,w=a.shape[:2];p=np.pad(a,((0,h%2),(0,w%2),(0,0)),mode='edge');s=p.reshape(p.shape[0]//2,2,p.shape[1]//2,2,4).sum((1,3));n=s[...,3:];s=np.where(n>0,s/np.maximum(n,1e-6)*np.minimum(n,1),0);low=fill(s)
    y,x=np.mgrid[0:h,0:w];up=samp(np.pad(low,((1,1),(1,1),(0,0)),mode='edge'),(x-.5)/2+1,(y-.5)/2+1);r=a+up*(1-a[...,3:]);r[...,3]=1;return r
def blur(a,n):
    for _ in range(2):
        for ax in(0,1):
            q=np.pad(a,[(n,n) if i==ax else (0,0) for i in range(a.ndim)],mode='edge');c=np.cumsum(np.concatenate([np.zeros_like(np.take(q,[0],ax)),q],ax),ax);k=a.shape[ax];a=(np.take(c,range(2*n+1,2*n+1+k),ax)-np.take(c,range(k),ax))/(2*n+1)
    return a
def store(a,name,jpg=False):
    a=(np.clip(a,0,1)*255).round().astype('u1');Image.fromarray(a[...,:3] if jpg else a).save(OUT+name+('.jpg' if jpg else '.png'),**({'quality':90} if jpg else {'optimize':True}))
def title(k): return ' '.join(w.capitalize() if len(w)>2 or w in('mi',) else w.upper() if w in('af','og','u','v','w') else w for w in k.replace('_','-').split('-')).replace('Tshirt','T-Shirt').replace('Btc','BTC').replace('Eth ','ETH ').replace('Slm','Schizo Lives Matter').replace('Hodl','HODL')
LIST=json.load(open(OUT+'list.json')) if os.path.exists(OUT+'list.json') else {}

# ---- faces
K=1600
FX,FZ=.32,(.95,1.27)                       # eyes: 1024 x 512
def front(v,z1): return np.stack([(FX-v[...,0])*K,(z1-v[...,2])*K],-1)
def flat(k,z0,z1,shift=0):
    'a piece of the file with its picture, seen from the front'
    v,f,u,m,n=[Z[k+'|'+c] for c in 'vfumn'];w,h=int(round(2*FX*K)),int(round((z1-z0)*K));r=np.zeros((h,w,4),'f4')
    for i,name in enumerate(n):
        if not name or not (m==i).any(): continue
        p=SRC+'facepics/'+str(name)+'.png';a=pre(clean(read(p)));uv=raster(front(v[f[m==i]],z1),u[m==i],w,h);ok=~np.isnan(uv[...,0]);uv=np.nan_to_num(uv);far=shift if 'TATT' not in str(name) else 0
        q=samp(a,(uv[...,0]+far)*a.shape[1]-.5,(1-uv[...,1])*a.shape[0]-.5)*ok[...,None];r=q+r*(1-q[...,3:])
    return r
def squeeze(a,w,h):
    'smaller, with the mean of what is covered; straight colours, and colour under the empty part too'
    i=np.dstack([np.array(Image.fromarray(a[...,c].astype('f4')).resize((w,h),Image.BOX if a.shape[1]%w==0 else Image.LANCZOS)) for c in range(4)]);i=np.clip(i,0,1);r=fill(np.where(i[...,3:]>.02,i,0));r[...,3]=i[...,3];return r
ZF=1.30                                     # G was measured with its upper edge here and .92 below
def bring(a,z0,z1,maps):
    'the artwork on to the face; maps: for each half of it a homography'
    w,h=int(round(2*FX*K)),int(round((z1-z0)*K));yy,xx=np.mgrid[0:h,0:w].astype(float);yy=yy+(ZF-z1)*K;r=np.zeros((h,w,4),'f4')
    for s,g in enumerate(maps):
        b=a.copy();mid=590
        if s==0: b[:,mid:]=0
        else: b[:,:mid]=0
        X,Y=hom(g,xx,yy);m=(xx<w//2) if s==0 else (xx>=w//2);r+=samp(b,X,Y)*m[...,None]
    return r
def faces():
    # the eyes that exist in 3D are the artist's own; the others come from the artwork (the reptilian ones too: in 3D they are another drawing)
    own={'BloodShot#25':'blood-shot','Confusion#20':'confusion','Crying#20':'crying','DeadSplash#20':'dead-splash','Dead#20':'dead','FireDevil#20':'fire-devil','FourSpots#20':'four-spots','GreenPilled#20':'green-pilled','Hazelnut#20':'hazelnut','MiladyBlue#20':'milady-blue','MiladyGreen#20':'milady-green','MiladySchizoTattoo#20':'milady-schizo-tattoo','PurpleUrkleEye#20':'purple-urkle','RemilioLightGreen#20':'remilio-light-green','SchizoGreen#20':'schizo-green','SchizoLightBlue#20':'schizo-light-blue','SchizoOGWhite#20':'schizo-og-white','SchizoPurple#20':'schizo-purple','SchizoRed#20':'schizo-red','SchizoTattooEyes#20':'schizo-tattoo-eyes','SchizoYellow#20':'schizo-yellow','Whirlpool#20':'whirlpool'}
    own={v:k for k,v in own.items()};two={'btc','eth-dollar','odd-one','stoned-kano','dead-confused','schizo-og-crying-red','schizo-og-crying-white','tornado-cash','kanos-bionic-eyes','ekubo-bionic-eyes','stoned-red'};row=[]
    for p in sorted(glob.glob(L+'eyes/*.png')):
        k=os.path.basename(p)[:-4]
        if k in own: a=flat('EYEs|'+own[k],*FZ)
        else:
            a=bring(pre(clean(layer('eyes/'+k),2)),*FZ,G)
            if k not in two: a[:,a.shape[1]//2:]=a[:,:a.shape[1]//2][:,::-1]
        store(squeeze(a,512,256),'eyes_'+k);row.append([k,title(k)])
    for n,k in(('shut','SchizoRed#20'),('shut_round','MiladyBlue#20')): store(squeeze(flat('EYEs|'+k,*FZ,.5),512,256),'eyes_'+n)
    LIST['eyes']=row;print('eyes',len(row))
    # brows: the artwork's plain ones are laid exactly on the 3D ones, and all the others go the same way
    z0,z1=1.15,1.29;w,h=int(2*FX*K),int(round((z1-z0)*K));v,f=Z['EYEBROWs|Standard#20|v'],Z['EYEBROWs|Standard#20|f'];shape=~np.isnan(raster(front(v[f],ZF),np.zeros((len(f),3,1)),w,int(.38*K))[...,0]);art=layer('eyebrows/standard')[...,3]>.5
    def line(m):
        'its two ends along its middle'
        y,x=np.where(m);lo,hi=x.min(),x.max();e=max(3,(hi-lo)//12);return [(a,y[(x>=a-e)&(x<=a+e)].mean()) for a in(lo+e,hi-e)]
    def lay(m,n):
        'turned and made larger until one line lies on the other, as thick as it is long'
        (a,b),(c,d)=line(m),line(n);p=complex(*a);q=complex(*c);f=(complex(*d)-q)/(complex(*b)-p);g=q-f*p;return np.array([f.real,-f.imag,g.real,f.imag,f.real,g.imag,0,0])
    maps=[]
    for s in(0,1):
        m=shape.copy();n=art.copy()
        if s==0: m[:,w//2:]=0;n[:,590:]=0
        else: m[:,:w//2]=0;n[:,:590]=0
        maps.append(lay(m,n))
    row=[]
    for p in sorted(glob.glob(L+'eyebrows/*.png')):
        k=os.path.basename(p)[:-4];a=bring(pre(clean(layer('eyebrows/'+k),2)),z0,z1,maps);store(squeeze(a,512,112),'brows_'+k);row.append([k,title(k)])
    LIST['brows']=row;print('brows',len(row))
def seat(a,k):
    'every mouth lies across his own, a slit under the nose, as the W he comes with does: its middle there, and larger than it was drawn'
    q=a[...,3]>.4
    if k=='drooling-dog': q=q&(a[...,2]<.4*a[...,3])
    y,x=np.where(q);s=1 if k in('w','w-red') else 1.3;h,w=a.shape[:2];yy,xx=np.mgrid[0:h,0:w].astype(float)
    return samp(a,(xx-w/2+.0025*K)/s+(x.min()+x.max())/2,(yy-(1.06-SLIT)*K)/s+(y.min()+y.max())/2)
SLIT=.9915
def mouths():
    global K
    # twice as fine as the rest of the face. The 3D ones are the file's own; the others are as large as the artwork's W is on the 3D W
    old,K=K,3200
    mown={'Happy#30':'happy','Neutral#30':'neutral','Open#25':'open','Rectangle#20':'rectangle','Smiley#25':'smiley','Squiggle#20':'squiggle','SquigglyBlue#15':'squiggly-blue','Squiggly#20':'squiggly','UBlue#10':'u-blue','U#15':'u','VBlue#10':'v-blue','V#15':'v','WRed#10':'w-red','W#15':'w'};mown={v:k for k,v in mown.items()}
    z0,z1=.90,1.06;pts=[];q=[]
    for k,o in mown.items():
        a=flat('MOUTH|'+o,.92,ZF)[...,3]>.5;b=layer('mouth/'+k)[...,3]>.5;(y,x),(Y,X)=np.where(a),np.where(b);pts.append([(x.min()+x.max())/2,(y.min()+y.max())/2,(X.min()+X.max())/2,(Y.min()+Y.max())/2]);q.append([(X.max()-X.min())/(x.max()-x.min()),(Y.max()-Y.min())/max(1,(y.max()-y.min()))])
    m=np.median(pts,0);sx,sy=np.median(q,0);print('mouth scale',sx,sy);sx=sy=(sx+sy)/2;g=np.array([sx,0,m[2]-sx*m[0],0,sy,m[3]-sy*m[1],0,0]);row=[]
    for p in sorted(glob.glob(L+'mouth/*.png')):
        k=os.path.basename(p)[:-4]
        if k in mown: a=flat('MOUTH|'+mown[k],z0,z1)
        else:
            w,h=int(2*FX*K),int(round((z1-z0)*K));yy,xx=np.mgrid[0:h,0:w].astype(float);X,Y=hom(g,xx,yy+(ZF-z1)*K);a=samp(pre(clean(layer('mouth/'+k),2)),X,Y)
        a=seat(a,k);c=a.shape[1]//2;a=a[:,c-384:c+384];store(squeeze(a,768,512),'mouth_'+k);row.append([k,title(k)])
    LIST['mouth']=row;K=old;print('mouths',len(row))

# ---- clothes: the front as drawn, a back without the print, and a sleeve; how the meshes use it is in wardrobe.py (cloth)
SC=850.;TOP=735;Z1=.915;HX=.17              # points of the artwork to the metre, where the shoulder lies, the upper edge and half the width of the front
def cloth(k):
    a=pre(layer('clothing/'+k));al=a[...,3];short=al[990:1010,300:360].mean()<.45;vest=al[800:830,335:380].mean()<.5
    W=int(2*HX*SC);x0=512-W//2
    # the collar of his shirts lies higher than the drawn one, and the print with it; a vest and a whole jacket fit as drawn
    y0=int((TOP if vest or k in GARMENT else TOP+32)-(Z1-.902)*SC);f=a[y0:1022,x0:x0+W]
    part=fill(np.where(shrink(f[...,3]>.98,2)[...,None],f,0) if (f[...,3]>.98).mean()>.3 else f)
    need=int((Z1-.445)*SC)-len(part)
    # the sleeve: along the arm from the shoulder, its upper edge on top
    q=[(385,748),(388,905),(300,885)] if short else [(385,748),(368,1018),(302,1018)]
    n,mm=256,96;yy,xx=np.mgrid[0:mm,0:n]/np.array([mm-1,n-1]).reshape(2,1,1);A=np.array(q[0],float);E=np.array(q[1],float);O=np.array(q[2],float);In=np.array([402,800.]) if short else np.array([402,835.]);up=A+(O-A)*xx[...,None];lo=In+(E-In)*xx[...,None];p=up+(lo-up)*yy[...,None]
    s=fill(np.where(shrink(al>.98,3)[...,None],a,0)) if not vest else part[:mm,:1].repeat(n,1);S=samp(s,p[...,0],p[...,1]) if not vest else s;S[...,3]=1
    base=np.median(np.concatenate([S[:,:,:3].reshape(-1,3),part[:200,:28,:3].reshape(-1,3),part[:200,-28:,:3].reshape(-1,3)]),0)
    F=part;soft=blur(F[...,:3],3);d=np.abs(soft-base).max(-1);ds=np.abs(blur(S[...,:3],3)-base).max(-1);allover=(ds>.17).mean()>.22 and k not in('bum-tshirt','feminem-tshirt')
    if allover: e=F[:,:int(W*.21)];B=np.hstack([e[:,::-1] if i%2 else e for i in range(6)])[:,:W]
    else:
        pr=grow(d>.10,5);pr[:,:4]&=False;b=np.where(pr[...,None],0,F);b[...,3]=~pr;B=fill(b);keep=~grow(d>.10,8);g=(F[...,:3]-soft)*keep[...,None];amt=g[keep].std() if keep.sum()>500 else .02;rng=np.random.default_rng(1);B[...,:3]+=rng.normal(0,min(amt,.05),B.shape[:2])[...,None]*pr[...,None]
    # below the picture: what only runs downwards runs on (a zip); a print that has ended leaves plain cloth; one that was cut off is drawn longer
    end=blur(F[-30:,20:-20,:3],2);on=end.std(0).max(-1)
    more=lambda q:np.vstack([q]+[q[-26:-2][::-1] if i%2==0 else q[-26:-2] for i in range(-(-need//24))])[:len(q)+need]
    ends='on' if np.quantile(on,.97)<.05 and k!='peaky-blind-tshirt' else 'over' if allover else 'long' if k in GARMENT else 'plain'
    if ends=='plain':
        # a print stays where it was drawn; under it plain cloth, faded into
        fade=np.linspace(1,0,10)[:,None,None];F=F.copy();F[-10:]=F[-10:]*fade+B[-10:]*(1-fade);F=np.vstack([F,more(B)[len(F):]])
    elif ends=='long':
        # what is cut and not print (lapels, quilting, a whole figure) runs on to the hem; the chest stays as it is
        keep=int(len(F)*.55);n=len(F)-keep;t=np.linspace(0,1,n+need);y=keep+(n-1)*t;g=np.arange(F.shape[1])[None].repeat(len(y),0).astype(float);F=np.vstack([F[:keep],samp(F,g,np.minimum(y,len(F)-1.001)[:,None].repeat(F.shape[1],1))])
    elif ends=='on': F=more(F)
    elif ends=='over': F=np.vstack([F,F[-need-1:-1][::-1]])
    B=more(B) if not allover else np.vstack([B,B[-need-1:-1][::-1]])
    if np.abs(np.median(S[...,:3],(0,1))-np.median(part[60:200,:28,:3],(0,1))).max()>.45: S=np.resize(part[60:60+mm,2:26],(mm,24,4))[:,np.abs((np.arange(n)%46)-23)]
    P=np.ones((512,512,4),'f4')
    for img,x in((F,0),(B,256)): P[:400,x:x+256]=np.dstack([np.array(Image.fromarray(np.clip(img[...,c],0,1).astype('f4')).resize((256,400),Image.LANCZOS)) for c in range(4)])
    P[408:504,0:256]=S;P[408:504,256:512]=S[:,::-1];P[400:408]=P[408:409];P[504:]=P[503:504]
    kind='vest' if vest else 'short' if short else 'long';cut=False
    if vest:
        # what is bare in the drawing stays bare; the back is closed up to a little under the neck
        m=np.pad(f[...,3],((0,need),(0,0)),mode='edge');bk=m.copy()
        if not vest: bk[:]=1
        for img,x in((m,0),(bk,256)): P[:400,x:x+256,3]=np.array(Image.fromarray(img.astype('f4')).resize((256,400),Image.LANCZOS))
        P[400:,:,3]=0 if vest else 1;cut=True
    return P,kind,cut,allover,base,ends
ENDS={}
GARMENT={'kurta-jeet','purple-tuxedo','turquoise-tuxedo','tuxedo','blue-puffer','pink-puffer','stoney-puffer','black-jacket','golden-boy-tracksuit','goochi-track-jacket','guru-suit','mushroom-jacket','vesu-jacket','spider-tshirt','venom-suit','bob-sponge-tshirt','mokujin-vest'}
def tops():
    row=[]
    for p in sorted(glob.glob(L+'clothing/*.png')):
        k=os.path.basename(p)[:-4]
        if ONLY and k not in ONLY: continue
        P,kind,cut,allover,base,ends=cloth(k);store(P,'top_'+k,not cut)
        for old in(OUT+f'top_{k}.'+('jpg' if cut else 'png'),):
            if os.path.exists(old): os.remove(old)
        ENDS[k]=ends;row.append([k,title(k),kind,cut,bool(allover),[round(float(c),3) for c in base]])
    LIST['top']=row;print('tops',len(row),{q:sum(r[2]==q for r in row) for q in('short','long','vest')},'all over:',[r[0] for r in row if r[4]],'drawn longer:',[k for k,e in ENDS.items() if e=='long'],'runs on:',[k for k,e in ENDS.items() if e=='on'])
def bare():
    'his own skin without the eyebrows painted on it, for when he wears others'
    H=np.load(SRC+'hero.npz');v,f,u=[H['Body|'+c] for c in 'vfu'];T=OUT+'../../Textures/body.png';a=read(T);h,w=a.shape[:2];t=v[f];m=(u.mean(1)[:,0]>.69)&(t[...,2].max(1)>1.15)&(t[...,2].min(1)<1.30)&(t[...,1].min(1)>.04)
    q=raster(np.stack([u[m][...,0]*w,(1-u[m][...,1])*h],-1),t[m],w,h);on=~np.isnan(q[...,0])&(q[...,2]>1.15)&(q[...,2]<1.30);skin=np.median(a[on][:,:3],0);b=on&(np.abs(a[...,:3]-skin).max(-1)>.12);b=grow(b,3)&grow(on,2);y,x=np.where(b);s=np.s_[max(0,y.min()-40):y.max()+40,max(0,x.min()-40):x.max()+40];c=a[s].copy();c[b[s]]=0;a[s]=fill(c);store(a,'body_bare',True);print('bare',b.sum(),'points of',on.sum(),skin.round(2))
if __name__=='__main__':
    if 'bare' in WHAT: bare()
    if 'faces' in WHAT: faces()
    if 'faces' in WHAT or 'mouths' in WHAT: mouths()
    if 'tops' in WHAT: tops()
    json.dump(LIST,open(OUT+'list.json','w'),indent=0)
