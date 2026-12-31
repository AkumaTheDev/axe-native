# The clothes store's pictures, all made here: one sheet of 8 x 8 cells, the walls and the front's panels, and the names cut out for the walls. The
# letters are Schizodio's own (Unbounded), the face its melting one.   python3 -I drip_art.py   -> Textures/drip_*.{jpg,png}, source/drip/cells.json
import json,os
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
R='/root/projects/axe-native/';T=R+'unity/Assets/Game/Textures/';P='/root/projects/melting-face-promo/promo/assets/';r=np.random.default_rng(7)
N=2048;C=256;sheet=Image.new('RGB',(N,N),(30,32,35));CELL={}
CYAN,DEEP,INK,WHITE=(38,196,226),(16,120,150),(17,18,21),(244,247,249)
font=lambda s,w=900: ImageFont.truetype(P+f'unbounded-{w}.woff2',s)
a=np.asarray(Image.open(P+'melt-logo.webp').convert('RGBA'))[...,3];y,x=np.where(a>8);MELT=Image.fromarray(a[y.min():y.max()+1,x.min():x.max()+1])
def lay(im,cx,cy,high,col): k=high/MELT.height;m=MELT.resize((max(1,round(MELT.width*k)),round(high)),Image.LANCZOS);im.paste(Image.new('RGB',m.size,col),(round(cx-m.width/2),round(cy-m.height/2)),m)
def grain(im,k=2.5): a=np.asarray(im).astype(float);return Image.fromarray((a+(r.standard_normal(a.shape[:2])*k)[...,None]).clip(0,255).astype('uint8'))
def put(name,im,x,y): sheet.paste(im,(round(x*C),round(y*C)));e=2;CELL[name]=[(x*C+e)/N,(y*C+e)/N,(x*C+im.width-e)/N,(y*C+im.height-e)/N]
new=lambda w,h,c: Image.new('RGB',(round(w*C),round(h*C)),c)
def text(im,s,cx,cy,size,col,wide=None):
    d=ImageDraw.Draw(im);f=font(size)
    while wide and d.textlength(s,font=f)>wide: size-=1;f=font(size)
    d.text((cx,cy),s,font=f,fill=col,anchor='mm')
# row 0: plain colours, 16 a line
S=dict(black=(20,21,23),ink=INK,coal=(38,40,44),dark=(58,61,66),grey=(112,117,123),light=(176,182,188),white=(228,232,235),cream=(214,206,190),steel=(150,156,162),cyan=CYAN,deep=DEEP,glow=(70,222,250),lamp=(250,252,255),wood=(168,128,86),red=(190,34,30),yellow=(244,196,24),
  lime=(134,200,60),pink=(226,96,156),navy=(22,34,62),sole=(238,240,240),mirror=(150,164,172),brown=(96,66,44))
for k,(n,v) in enumerate(S.items()): im=grain(Image.new('RGB',(128,128),v),2);X,Y=k%16*.5,k//16*.5;sheet.paste(im,(round(X*C),round(Y*C)));CELL[n]=[(X*C+20)/N,(Y*C+20)/N,(X*C+108)/N,(Y*C+108)/N]
# row 1: a shoe box's end in two colours, a carrier bag, the till, the card reader, a bench's cover, two labels
t=new(1,.5,WHITE);lay(t,44,64,84,INK);text(t,'SCHIZODIO',168,64,28,INK,150);put('box_white',t,0,1);t=new(1,.5,CYAN);lay(t,44,64,84,WHITE);text(t,'SCHIZODIO',168,64,28,WHITE,150);put('box_cyan',t,0,1.5)
t=new(1,.5,INK);lay(t,44,64,84,WHITE);text(t,'SCHIZODIO',168,64,28,WHITE,150);put('box_black',t,1,1)
t=new(1,1,CYAN);lay(t,128,118,170,WHITE);text(t,'SCHIZODIO',128,228,24,WHITE,200);put('bag',t,2,1)
t=new(1,1,(12,14,18));lay(t,128,108,150,WHITE);text(t,'SCHIZODIO',128,218,24,CYAN,200);put('till',t,3,1)
y,x=np.mgrid[0:C,0:C];w=((x//8+y//8)%2)*6.;put('cloth',Image.fromarray((np.array([44,47,52])+w[...,None]+r.standard_normal((C,C,1))*3).clip(0,255).astype('uint8')),4,1)
g=np.linspace(0,1,C)[:,None,None];put('curtain',Image.fromarray(((np.array(DEEP)*(.72+.28*np.cos(x/C*2*np.pi*9)[...,None]))*(1-.15*g)).clip(0,255).astype('uint8')),5,1)
# rows 2 and 3: names over the walls, two cells wide
for k,s in enumerate(('TRAINERS','CLOTHING','CAPS','FITTING ROOM','PAY HERE')): t=new(2,.5,INK);text(t,s,256,64,56,WHITE,440);put('sign_'+s.replace(' ',''),t,k%4*2,2+k//4*.5)
# rows 3 to 6: what the screens and posters show: the face, large, and the name
t=new(4,2,CYAN)
for (cx,cy,h) in ((250,290,560),(760,210,620)): lay(t,cx,cy,h,(58,206,234))
lay(t,512,196,250,WHITE);text(t,'SCHIZODIO',512,412,92,WHITE,820);put('wide',t,0,3)
t=new(1.5,3,CYAN);lay(t,120,560,700,(58,206,234));lay(t,192,300,250,WHITE);text(t,'SCHIZODIO',192,520,50,WHITE,330);put('tall',t,4,3)
t=new(1.5,3,INK);lay(t,270,180,620,(28,30,35));lay(t,192,330,270,WHITE);text(t,'SCHIZODIO',192,560,50,CYAN,330);put('tall2',t,5.5,3)
# the pillars' screens: the name, running up
t=new(3,.5,INK);text(t,'SCHIZODIO',430,66,80,WHITE,560);lay(t,70,64,100,CYAN);t=t.rotate(90,expand=True);put('pillar',t,7,3);t=new(2,2,(250,251,252));lay(t,256,256,400,INK);put('mat',t,0,5)
t=new(2,2,INK);lay(t,256,230,330,WHITE);text(t,'SCHIZODIO',256,450,52,WHITE,420);put('counter',t,2,5)
sheet.save(T+'drip_props.jpg',quality=93)
def soft(n,s):
    k=np.fft.fftfreq(n)[:,None]**2+np.fft.fftfreq(n)[None]**2;m=np.fft.ifft2(np.fft.fft2(r.standard_normal((n,n)))*np.exp(-k*(s*np.pi)**2*2)).real;return m/m.std()
save=lambda n,a: Image.fromarray((np.clip(a,0,1)*255).astype('uint8')).save(T+n+'.jpg',quality=92)
def bump(n,h,k): dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k/2;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*k/2;v=np.stack([-dx,dy,np.ones_like(h)],2);save(n,v/np.linalg.norm(v,axis=2,keepdims=True)*.5+.5)
# inside dark concrete panels, outside black metal ones with a fine groove between them
M=512;y,x=np.mgrid[0:M,0:M];j=np.minimum(np.minimum(x%256,256-x%256),np.minimum(y%512,512-y%512));cut=np.clip(1-j/2.,0,1);v=.032*soft(M,40)+.02*soft(M,9)+.012*soft(M,2)+.008*r.standard_normal((M,M))
save('drip_wall',((.19+.6*v)*(1-.6*cut))[...,None]*np.array([.98,1,1.05]));bump('drip_wall_n',-cut*2.4+v*8,1)
j=np.minimum(np.minimum(x,M-x),np.minimum(y%256,256-y%256));cut=np.clip(1-j/3.,0,1);save('drip_clad',((.105+.010*soft(M,60)+.004*r.standard_normal((M,M)))*(1-.7*cut))[...,None]*np.array([.98,1,1.06]));bump('drip_clad_n',-cut*3,1)
# the names and the face cut out
s=np.zeros((512,1024,4),'uint8');s[...,:3]=WHITE
def word(t,size,x0,y0): f=font(size);b=f.getbbox(t);m=Image.new('L',(b[2]-b[0],b[3]-b[1]),0);ImageDraw.Draw(m).text((-b[0],-b[1]),t,font=f,fill=255);m=np.asarray(m);h,w=m.shape;s[y0:y0+h,x0:x0+w,3]=m;return [x0/1024,y0/512,(x0+w)/1024,(y0+h)/512]
k=MELT.resize((round(MELT.width*330/MELT.height),330),Image.LANCZOS);k=np.asarray(k);s[170:500,12:12+k.shape[1],3]=k
at=dict(name=word('SCHIZODIO',136,14,14),company=word('COMPANY',60,360,200),melt=[12/1024,170/512,(12+k.shape[1])/1024,500/512])
Image.fromarray(s).save(T+'drip_sign.png');json.dump(dict(cells=CELL,sign=at),open(R+'source/drip/cells.json','w'));print(at,len(CELL))
# sixteen of the wardrobe's own shirts on one sheet, for the rails
import glob
W=R+'unity/Assets/Game/Resources/wear/top_';TEES=['schizodio-company-blue-tshirt','schizodio-company-brown-tshirt','im-with-schizodio-tshirt','schizo-red-tshirt','schizo-hut-tshirt','schizo-duck-tshirt','schizo-frog-tshirt','schizo-king-sweater','schizo-game-tshirt','pixelated-mushroom-tshirt','zabubus_tshirt','starknet-tshirt','ekubo-tshirt','puff-tshirt','pink-puffer','stoney-puffer']
t=Image.new('RGB',(2048,2048))
for i,n in enumerate(TEES): t.paste(Image.open(W+n+'.jpg').convert('RGB').resize((512,512)),(i%4*512,i//4*512))
t.save(T+'drip_tees.jpg',quality=90)
