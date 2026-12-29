# The warehouse's pictures, all made here: one sheet of 8 x 8 cells for everything that stands in it, the floor, the walls, the cladding, the
# roof, and the names cut out for the walls.   python3 ware_art.py     -> unity/Assets/Game/Textures/ware_*.{jpg,png}, source/ware/cells.json
import json,os
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
R='/root/projects/axe-native/';T=R+'unity/Assets/Game/Textures/';B=R+'source/brand/';F='/usr/share/fonts/liberation/LiberationSans-Bold.ttf';r=np.random.default_rng(23)
N=2048;C=256;sheet=Image.new('RGB',(N,N),(120,120,120));CELL={}
BLUE,DEEP,TURQ,INK=(20,150,214),(10,74,128),(22,190,206),(24,27,33)
def font(s): return ImageFont.truetype(F,s)
def mask(p,inv=True):
    a=np.asarray(Image.open(p).convert('RGB')).astype(float)[...,0]/255;m=np.clip((1-a)/.94,0,1);return m
def trim(m): y,x=np.where(m>.5);return m[max(y.min()-2,0):y.max()+3,max(x.min()-2,0):x.max()+3]
w=mask(B+'word.png');w[:490,952:]=0;WORD=Image.fromarray((trim(w)*255).astype('uint8'));ICON=Image.fromarray((trim(mask(B+'icon.png'))*255).astype('uint8'))
a=np.asarray(Image.open('/root/projects/melting-face-promo/promo/assets/melt-logo.webp').convert('RGBA'))[...,3]/255;MELT=Image.fromarray((trim(a)*255).astype('uint8'))
def lay(im,m,cx,cy,wide=None,high=None,col=(255,255,255)):
    k=wide/m.width if wide else high/m.height;m=m.resize((max(1,round(m.width*k)),max(1,round(m.height*k))),Image.LANCZOS);im.paste(Image.new('RGB',m.size,col),(round(cx-m.width/2),round(cy-m.height/2)),m)
def grain(im,k=5,soft=0):
    a=np.asarray(im).astype(float);n=r.standard_normal(a.shape[:2])
    if soft: n=np.asarray(Image.fromarray((n*40+128).clip(0,255).astype('uint8')).filter(ImageFilter.GaussianBlur(soft))).astype(float)-128;n/=max(n.std(),1e-3)
    return Image.fromarray((a+(n*k)[...,None]).clip(0,255).astype('uint8'))
def put(name,im,x,y): sheet.paste(im,(round(x*C),round(y*C)));e=2;CELL[name]=[(x*C+e)/N,(y*C+e)/N,(x*C+im.width-e)/N,(y*C+im.height-e)/N]
def new(w,h,c): return Image.new('RGB',(round(w*C),round(h*C)),c)
def text(im,s,cx,cy,size,col,wide=None):
    d=ImageDraw.Draw(im);f=font(size)
    while wide and d.textlength(s,font=f)>wide: size-=2;f=font(size)
    d.text((cx,cy),s,font=f,fill=col,anchor='mm')
# row 0: the boxes (as the ones he delivers), the tub, wood, rubber
c=Image.open(T+'carton_diff.jpg').convert('RGB');h=c.width//2
for n,(i,j) in dict(top=(0,0),word=(1,0),icon=(0,1),plain=(1,1)).items():
    q=c.crop((i*h,j*h,i*h+h,j*h+h)).resize((C,C),Image.LANCZOS);put('box_'+n,Image.fromarray((np.asarray(q)*np.array([1.14,1.18,1.24])).clip(0,255).astype('uint8')),dict(top=0,word=1,icon=2,plain=3)[n],0)
t=new(1,1,(58,56,58))
for j in range(-1,5):
    for i in range(-1,5): lay(t,ICON,i*74+(j%2)*37+20,j*62+26,wide=52,col=(34,156,214))
put('tub',grain(t,3),4,0);t=new(1,1,(28,146,206));d=ImageDraw.Draw(t);d.rounded_rectangle((26,40,230,216),14,outline=(20,118,176),width=6);lay(t,ICON,128,128,wide=92,col=(16,104,160));put('tublid',grain(t,3),5,0)
y,x=np.mgrid[0:C,0:C];g=r.standard_normal((C,C));g=np.asarray(Image.fromarray((g*30+128).clip(0,255).astype('uint8')).resize((C*8,C)).crop((0,0,C,C)).filter(ImageFilter.GaussianBlur(2))).astype(float)-128
put('wood',Image.fromarray((np.array([176,138,92])*(1+g[...,None]*.006)*(1-.55*(np.abs((y%64)-1)<2)[...,None])).clip(0,255).astype('uint8')),6,0)
b=np.full((C,C,3),36.);b[(x%32)<2]*=.72;put('belt',grain(Image.fromarray(b.astype('uint8')),4),7,0)
# row 1: plain colours, 16 a line
S=dict(blue=BLUE,deep=DEEP,turq=TURQ,orange=(236,106,28),yellow=(246,196,24),red=(196,32,28),white=(226,230,233),light=(178,184,190),grey=(118,124,130),dark=(62,66,72),black=(26,27,30),green=(40,150,82),brown=(150,112,74),leaf=(46,104,46),leaf2=(66,130,58),soil=(52,40,32),
  desk=(206,184,152),steel=(150,156,162),screen=(12,16,22),cream=(216,208,190),pink=(224,92,150),lime=(150,205,60),navy=(20,34,58),clay=(196,190,182))
for k,(n,v) in enumerate(S.items()): im=grain(Image.new('RGB',(120,120),v),2.5,1.2);X,Y=k%16*.5,1+k//16*.5;sheet.paste(im.resize((128,128)),(round(X*C),round(Y*C)));CELL[n]=[(X*C+20)/N,(Y*C+20)/N,(X*C+108)/N,(Y*C+108)/N]
# row 2: stripes, labels, things to work with
t=Image.fromarray(np.where((((x+y)//32)%2==0)[...,None],np.array([246,196,24]),np.array([26,26,28])).astype('uint8'));put('hazard',grain(t,4),0,2)
def bars(d,x0,y0,x1,y1,seed=1):
    q=np.random.default_rng(seed);p=x0
    while p<x1: k=int(q.integers(1,5));d.rectangle((p,y0,min(p+k,x1)-1,y1),fill=(12,12,12));p+=k+int(q.integers(1,5))
t=new(1,1,(246,247,248));d=ImageDraw.Draw(t);lay(t,WORD,84,34,wide=132,col=BLUE);d.line((10,62,246,62),fill=(20,20,20),width=3);text(t,'STANDARD',74,84,24,(20,20,20));text(t,'Z1',206,92,46,(20,20,20));d.line((10,118,246,118),fill=(20,20,20),width=3);bars(d,24,134,232,206,3);d.line((10,220,246,220),fill=(20,20,20),width=2);lay(t,ICON,34,238,wide=22,col=INK);bars(d,70,230,230,246,8);put('label',t,1,2)
t=new(1,1,(62,65,71));d=ImageDraw.Draw(t);d.rounded_rectangle((10,14,246,158),8,fill=(24,25,28))
for j in range(5):
    k=13 if j<4 else 7
    for i in range(k): d.rounded_rectangle((16+i*226/k,20+j*27,16+(i+1)*226/k-4,42+j*27),3,fill=(74,77,84))
d.rounded_rectangle((84,170,172,244),6,fill=(50,53,58));put('keys',t,2,2)
t=new(1,1,(66,69,75));lay(t,MELT,128,128,high=118,col=(246,248,250));put('lid',grain(t,1.5),3,2)
def ui(t,head,seed):
    W,H=t.size;d=ImageDraw.Draw(t);d.rectangle((0,0,W,H),fill=(14,20,30));d.rectangle((0,0,W,H*.15),fill=(20,150,176));lay(t,MELT,H*.09,H*.075,high=H*.115);text(t,head,W*.52,H*.078,int(H*.085),(255,255,255),W*.7);q=np.random.default_rng(seed)
    for k in range(5): y0=H*(.21+k*.15);d.rounded_rectangle((W*.04,y0,W*.36,y0+H*.11),4,fill=(28,40,56));d.rectangle((W*.06,y0+H*.035,W*(.06+.26*q.random()),y0+H*.075),fill=(38,196,206))
    for k in range(9): v=q.random();x0=W*(.42+k*.06);d.rectangle((x0,H*(.86-.5*v),x0+W*.042,H*.86),fill=(38,196,206) if k%3 else (246,196,24))
    d.line((W*.41,H*.87,W*.97,H*.87),fill=(90,104,120),width=2);return t
put('laptop',ui(new(1,1,INK),'PACKING',5),4,2)
t=new(.5,1,(12,16,24));d=ImageDraw.Draw(t);d.rounded_rectangle((4,4,123,251),16,fill=(16,24,36));lay(t,MELT,64,84,high=74);text(t,'SCAN',64,154,24,(38,210,214));d.rounded_rectangle((24,176,104,216),10,fill=(38,196,206));bars(d,36,184,94,208,4);put('phone',t,5,2)
t=new(.5,1,(34,36,41));d=ImageDraw.Draw(t);d.rounded_rectangle((14,14,54,54),10,fill=(18,19,22));d.ellipse((22,22,44,44),fill=(60,70,90));lay(t,MELT,64,140,high=70,col=(236,240,244));put('phoneback',t,5.5,2)
t=new(1,1,(240,243,245));lay(t,MELT,128,104,high=128,col=(22,24,28));text(t,'SCANNER',128,206,26,(22,24,28));put('phonebox',t,6,2);t=new(1,1,(24,26,30));lay(t,MELT,128,104,high=128,col=(244,246,248));text(t,'TABLET',128,206,26,(244,246,248));put('tabletbox',t,7,2)
# row 3: names of the places
for k,(s,bg,fg) in enumerate((('INBOUND',BLUE,(255,255,255)),('OUTBOUND',(246,196,24),INK),('PACKING',INK,(255,255,255)),('DEVICES',INK,(38,210,214)),('AISLE 1',DEEP,(255,255,255)),('AISLE 2',DEEP,(255,255,255)),('OFFICE',BLUE,(255,255,255)),('1',INK,(255,255,255)))):
    t=new(2,.5,bg);d=ImageDraw.Draw(t);d.rectangle((6,6,505,121),outline=fg,width=4);m=MELT if s=='DEVICES' else ICON;lay(t,m,58,64,high=78,col=fg);text(t,s,300,66,82,fg,360);put('sign_'+s.replace(' ',''),t,k%4*2,3+k//4*.5)
# rows 4 and 5: screens and posters
t=ui(new(2,1,INK),'ZABUBUS  WAREHOUSE',11);put('board',t,0,4)
t=new(2,1,(10,12,16));d=ImageDraw.Draw(t)
for k in range(4):
    X,Y=k%2*256+4,k//2*128+4;q=np.random.default_rng(k+2);d.rectangle((X,Y,X+247,Y+119),fill=(58,66,72));d.polygon(((X,Y+119),(X+90,Y+48),(X+160,Y+48),(X+247,Y+119)),fill=(92,98,102))
    for i in range(5): a=X+8+i*48;s=int(q.integers(18,40));d.rectangle((a,Y+100-s,a+30,Y+100),fill=(132,106,74) if i%2 else (30,120,170))
    text(t,f'CAM {k+1}',X+38,Y+12,16,(255,255,255));d.ellipse((X+228,Y+6,X+238,Y+16),fill=(220,40,36))
lay(t,MELT,482,240,high=18);put('cams',t,2,4)
t=new(1,1.5,(244,247,249));lay(t,ICON,128,150,wide=170,col=(16,18,22));lay(t,WORD,128,306,wide=190,col=(16,18,22));put('poster1',t,4,4)
t=new(1,1.5,(20,150,206));lay(t,ICON,128,150,wide=180,col=(255,255,255));lay(t,WORD,128,310,wide=200,col=(255,255,255));put('poster2',t,5,4)
t=new(1,1.5,(16,18,22));lay(t,MELT,128,176,high=214,col=(240,244,247));put('poster3',t,6,4)
t=new(1,1.5,(250,250,248));d=ImageDraw.Draw(t);d.rectangle((0,0,256,70),fill=(28,140,74));text(t,'SAFETY FIRST',128,36,30,(255,255,255),230)
for k,s in enumerate(('LIFT WITH YOUR LEGS','KEEP AISLES CLEAR','STAY IN THE LINES','WATCH THE BELT')): d.ellipse((16,96+k*66,52,132+k*66),fill=(246,196,24));text(t,str(k+1),34,114+k*66,24,INK);d.text((64,103+k*66),s,font=font(16),fill=INK)
put('poster4',t,7,4)
t=new(1,.5,(178,184,190));lay(t,WORD,128,64,wide=190,col=DEEP);put('plate',t,0,5);t=new(1,.5,(196,32,28));text(t,'FIRE',128,64,64,(255,255,255));put('fire',t,1,5);t=new(1,.5,(238,240,242));bars(ImageDraw.Draw(t),16,14,240,86,9);text(t,'A - 01 - 03',128,106,24,INK);put('bay',t,2,5);t=new(1,.5,BLUE);lay(t,WORD,128,64,wide=214);put('front',t,3,5)
t=new(1,.5,(228,232,235));d=ImageDraw.Draw(t)
for k in range(7): d.rectangle((8+k*35,6,36+k*35,122),fill=[BLUE,INK,TURQ][k%3]);d.rectangle((14+k*35,24,30+k*35,60),fill=(240,243,245))
put('folders',t,0,5.5);t=new(1,.5,(24,26,30));lay(t,MELT,64,64,high=84);text(t,'TECH',166,66,46,(255,255,255));put('tech',t,1,5.5);t=new(2,.5,INK);text(t,'2',300,66,92,(255,255,255));lay(t,ICON,58,64,high=78);put('sign_2',t,2,5.5)
# rows 6 and 7: the roller door, and the tape for the parcels
t=new(4,2,(206,212,217));a=np.asarray(t).astype(float);yy=np.mgrid[0:512,0:1024][0]%32;a*=(1.03-.0045*np.abs(yy-15.5))[...,None];a[yy<2]*=.66;t=Image.fromarray(a.clip(0,255).astype('uint8'));q=Image.new('RGB',t.size);q.paste(t)
lay(q,WORD,512,262,wide=760,col=BLUE);a2=np.asarray(q).astype(float);a2[yy<2]*=.72;put('door',grain(Image.fromarray(a2.clip(0,255).astype('uint8')),2),0,6)
t=new(2,1,(250,251,252));lay(t,WORD,256,132,wide=440,col=BLUE);put('box_sign',t,4,6);t=new(2,1,(12,14,18));lay(t,MELT,256,128,high=206);put('melt_sign',t,6,6)
t=new(2,1,(34,150,206));lay(t,ICON,128,128,high=190);lay(t,WORD,360,132,wide=250);put('crate',grain(t,2),4,7)
sheet.save(T+'ware_props.jpg',quality=93);json.dump(CELL,open(R+'source/ware/cells.json','w'))
# ---- what goes on and on: the floor, the walls, the cladding, the roof; heights to bumps
def soft(n,s): 
    k=np.fft.fftfreq(n)[:,None]**2+np.fft.fftfreq(n)[None]**2;m=np.fft.ifft2(np.fft.fft2(r.standard_normal((n,n)))*np.exp(-k*(s*np.pi)**2*2)).real;return m/m.std()
def save(n,a): Image.fromarray((np.clip(a,0,1)*255).astype('uint8')).save(T+n+'.jpg',quality=92)
def bump(n,h,k): dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k/2;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*k/2;v=np.stack([-dx,dy,np.ones_like(h)],2);save(n,v/np.linalg.norm(v,axis=2,keepdims=True)*.5+.5)
M=1024;y,x=np.mgrid[0:M,0:M];cl=.030*soft(M,70)+.018*soft(M,16)+.012*soft(M,3)+.014*r.standard_normal((M,M));j=np.minimum(np.minimum(x%512,512-x%512),np.minimum(y%512,512-y%512));cut=np.clip(1-j/2.2,0,1);sp=(soft(M,2.2)>3.0)
save('ware_floor',(.50+cl-.05*sp)[...,None]*(1-.5*cut[...,None])*np.array([.985,1,1.01]));save('ware_floor_s',np.repeat((.80+.10*soft(M,30)-.55*cut-.10*np.abs(soft(M,5)))[...,None],3,2))
M=512;y,x=np.mgrid[0:M,0:M];p=np.minimum(x%256,256-x%256);rib=.5+.5*np.cos(x*2*np.pi/32);save('ware_wall',(.86-.10*np.clip(1-p/3,0,1)+.012*rib+.008*soft(M,30)+.006*r.standard_normal((M,M)))[...,None]*np.array([.985,.995,1]));bump('ware_wall_n',rib*.5-3*np.clip(1-p/4,0,1),1)
v=np.abs((x%64)-32)/32;h=np.clip((v-.3)/.25,0,1);h=h*h*(3-2*h);save('ware_clad',(.90+.10*h+.02*soft(M,40)-.05*np.clip(soft(M,24)-1,0,1))[...,None]*np.array([.16,.235,.32]));bump('ware_clad_n',h*9,1)
save('ware_deck',(.86+.14*h+.012*soft(M,30))[...,None]*np.array([.66,.68,.70]));bump('ware_deck_n',h*9,1)
# names and faces cut out, for the walls
s=np.zeros((512,1024,4),'uint8')
def cut(m,x0,y0,wide,col): m=m.resize((wide,round(m.height*wide/m.width)),Image.LANCZOS);a=np.asarray(m);h,w=a.shape;q=s[y0:y0+h,x0:x0+w];q[...,:3]=col;q[...,3]=a;return [x0/1024,y0/512,(x0+w)/1024,(y0+h)/512]
s[...,:3]=BLUE;at=dict(word=cut(WORD,12,12,700,BLUE),icon=cut(ICON,740,12,250,(20,24,30)),melt=cut(MELT,740,280,176,(20,24,30)),meltw=cut(MELT,540,290,176,(245,248,250)),wordw=cut(WORD,12,330,440,(245,248,250)))
Image.fromarray(s).save(T+'ware_sign.png');json.dump(dict(cells=CELL,sign=at),open(R+'source/ware/cells.json','w'))
for n,c in(('ware_lamp',(255,252,244)),('ware_glass',(200,225,232))): Image.new('RGB',(8,8),c).save(T+n+'.png')
print({k:[round(q,3) for q in v] for k,v in at.items()},len(CELL))
