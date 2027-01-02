# The mall's pictures: every old name and every real person taken off, our own names and characters set in their place.
#   ~/tools/py/bin/python -I mall_art.py   -> source/mall/new/*.png (the rest stays as it came, in source/mall/out/tex)
import os,math,json,glob
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
S='/root/projects/axe-native/source/mall/';T=S+'out/tex/';O=S+'new/';F='/root/projects/axe-native/source/donut/font/';U_='/root/projects/melting-face-promo/promo/assets/unbounded-900.woff2';os.makedirs(O,exist_ok=True)
WHITE,INK,RED,GREEN,GOLD,BLUE,PINK,CREAM,ORANGE,CYAN=(250,250,248),(16,17,20),(226,28,44),(0,106,64),(246,186,40),(26,92,210),(240,40,140),(246,238,216),(247,147,26),(38,196,226)
ALL={os.path.basename(p)[:-4]:p for p in glob.glob(T+'*.png')};seen=set()
full=lambda n:next(k for k in sorted(ALL,key=len) if k.startswith(n));old=lambda n:Image.open(ALL[full(n)]).convert('RGBA')
def put(n,i): n=full(n);i=i.resize(Image.open(ALL[n]).size if n in KEEP else i.size,Image.LANCZOS);i.save(O+n+'.png');seen.add(n)
KEEP=set()
font=lambda s,k='U':ImageFont.truetype(dict(U=U_,T=F+'TitanOne-Regular.ttf',B=F+'Baloo2.ttf',C=F+'Chango-Regular.ttf',L='/usr/share/fonts/liberation/LiberationSans-Regular.ttf',LB='/usr/share/fonts/liberation/LiberationSans-Bold.ttf')[k],s)
def word(t,col=WHITE,k='U',edge=None,fat=.05,size=220):
    f=font(size,k);b=f.getbbox(t);e=int(size*fat) if edge else 0;i=Image.new('RGBA',(b[2]-b[0]+2*e+8,b[3]-b[1]+2*e+8),(0,0,0,0));d=ImageDraw.Draw(i)
    if edge: d.text((e+4-b[0],e+4-b[1]),t,font=f,fill=edge+(255,),stroke_width=e,stroke_fill=edge+(255,))
    d.text((e+4-b[0],e+4-b[1]),t,font=f,fill=col+(255,));return i
def fit(i,w,x0,y0,x1,y1,turn=0,ax=.5,ay=.5):
    """into a box given in shares of the picture"""
    if turn: w=w.rotate(turn,Image.BICUBIC,expand=True)
    X0,Y0,X1,Y1=x0*i.width,y0*i.height,x1*i.width,y1*i.height;k=min((X1-X0)/w.width,(Y1-Y0)/w.height);w=w.resize((max(1,round(w.width*k)),max(1,round(w.height*k))),Image.LANCZOS);x,y=round(X0+(X1-X0-w.width)*ax),round(Y0+(Y1-Y0-w.height)*ay)
    c=Image.new('RGBA',i.size,(0,0,0,0));c.paste(w,(x,y));i.alpha_composite(c);return i
def ground(W,H,a,b,rays=0,seed=1,turn=.35):
    y,x=np.mgrid[0:H,0:W].astype('f4');t=np.clip(y/H*(1-turn)+x/W*turn,0,1)[...,None];c=np.array(a)*(1-t)+np.array(b)*t
    if rays: an=np.arctan2(y-H*.62,x-W*.5);c=c*(1+.10*(np.sin(an*rays)>0)[...,None])
    c+=np.random.default_rng(seed).normal(0,1.6,(H,W,1));return Image.fromarray(np.dstack([c.clip(0,255),np.full((H,W),255)]).astype('uint8'))
who={k:Image.open(p) for k,p in dict(cap='character-1',sailor='character-2',ref='character-3',axe='SchizoAxe').items() for p in [S+f'made/{p}_bust.png'] if os.path.exists(p)};body={k:Image.open(p) for k,p in dict(cap='character-1',sailor='character-2',ref='character-3',axe='SchizoAxe').items() for p in [S+f'made/{p}_full.png'] if os.path.exists(p)}
def crop(i): return i.crop(i.getbbox())
who={k:crop(v) for k,v in who.items()};body={k:crop(v) for k,v in body.items()};frog=crop(Image.open('/root/projects/axe-native/source/donut/new/frog.png').convert('RGBA'))
def sticker(i,w=8,col=WHITE):
    p=Image.new('RGBA',(i.width+4*w,i.height+4*w),(0,0,0,0));p.paste(i,(2*w,2*w));m=p.getchannel('A').filter(ImageFilter.MaxFilter(2*w+1)).filter(ImageFilter.GaussianBlur(1));q=Image.new('RGBA',p.size,col+(0,));q.putalpha(m);q.alpha_composite(p);return q
def gray(i): a=np.asarray(i).copy();a[...,:3]=a[...,:3].mean(2,keepdims=True)*.95;return Image.fromarray(a)
def poster(n,W,H,a,b,lines,man=None,at=(.45,.05,1,1),txt=(.05,.10,.55,.9),k='U',rays=0,mono=False,edge=None,turn=0):
    i=ground(W,H,a,b,rays)
    if man is not None: fit(i,sticker(gray(man) if mono else man,7) if edge=='st' else gray(man) if mono else man,*at,ay=1)
    h=(txt[3]-txt[1])/sum(l[2] if len(l)>2 else 1 for l in lines);y=txt[1]
    for l in lines: q=h*(l[2] if len(l)>2 else 1);fit(i,word(l[0],l[1],k),txt[0],y+q*.08,txt[2],y+q*.92,turn,ax=0 if txt[0]<.3 and txt[2]<.8 else .5);y+=q
    put(n,i);return i
# ---- marks of the shops
def badge(D=600,rim=GREEN):
    # Starbags: a full bag with a star on it
    i=Image.new('RGBA',(D,D),(0,0,0,0));d=ImageDraw.Draw(i);d.ellipse((0,0,D-1,D-1),fill=WHITE+(255,));d.ellipse((D*.03,D*.03,D*.97,D*.97),fill=rim+(255,));d.ellipse((D*.20,D*.36,D*.80,D*.90),fill=WHITE+(255,));d.polygon([(D*.40,D*.40),(D*.60,D*.40),(D*.68,D*.20),(D*.58,D*.25),(D*.50,D*.17),(D*.42,D*.25),(D*.32,D*.20)],fill=WHITE+(255,));d.rounded_rectangle((D*.36,D*.355,D*.64,D*.405),D*.02,fill=rim+(255,))
    c,r=(D*.5,D*.63),D*.17;d.polygon([(c[0]+r*(1 if j%2==0 else .42)*math.sin(j*math.pi/5),c[1]-r*(1 if j%2==0 else .42)*math.cos(j*math.pi/5)) for j in range(10)],fill=rim+(255,));return i
def ape(D=600,col=RED,inner=CREAM):
    i=Image.new('RGBA',(D,D),(0,0,0,0));d=ImageDraw.Draw(i);e=lambda x,y,a,b,c:d.ellipse(((x-a)*D,(y-b)*D,(x+a)*D,(y+b)*D),fill=c+(255,))
    for x in(.13,.87): e(x,.50,.12,.14,col);e(x,.50,.065,.08,inner)
    e(.5,.47,.35,.40,col);e(.37,.43,.15,.17,inner);e(.63,.43,.15,.17,inner);e(.5,.68,.28,.21,inner)
    for x in(.38,.62): e(x,.43,.050,.062,INK);e(x+.016,.41,.016,.018,WHITE)
    for x in(.455,.545): e(x,.60,.020,.015,INK)
    d.arc((D*.34,D*.58,D*.66,D*.80),20,160,fill=INK+(255,),width=round(D*.022))
    for x in(-.10,0,.10): d.polygon([((.5+x-.05)*D,.12*D),((.5+x+.05)*D,.12*D),((.5+x*1.5)*D,.0*D)],fill=col+(255,))
    return i
def coin(D=500): i=Image.new('RGBA',(D,D),(0,0,0,0));d=ImageDraw.Draw(i);d.ellipse((0,0,D-1,D-1),fill=(200,110,10,255));d.ellipse((D*.05,D*.05,D*.95,D*.95),fill=ORANGE+(255,));f=font(int(D*.66),'LB');b=d.textbbox((0,0),'B',font=f);x,y=(D-b[2]-b[0])/2,(D-b[3]-b[1])/2;d.text((x,y),'B',font=f,fill=WHITE+(255,));[d.rectangle((D*q,D*r,D*(q+.05),D*(r+.12)),fill=WHITE+(255,)) for q in(.42,.53) for r in(.17,.71)];return i.rotate(-13,Image.BICUBIC)
def heal(n,L):
    # the old maker's marks grown over by the leather round them: polygons in a picture of 600 x 600, twice, 300 apart
    i=old(n).convert('RGB').resize((1024,1024),Image.LANCZOS);a=np.asarray(i).astype('f4');M=np.zeros((1024,1024),bool);k=1024/600;lum=a.mean(2)
    for how,P in L:
        for o in(0,300):
            m=Image.new('L',(1024,1024),0);ImageDraw.Draw(m).polygon([((x+o)*k,y*k) for x,y in P],fill=255);q=np.asarray(m)>0
            if how=='dark': q&=(a[...,0]<92)&(a[...,1]<80)
            M|=q
    M=np.asarray(Image.fromarray((M*255).astype('uint8')).filter(ImageFilter.MaxFilter(5)))>0;g=(~M).astype('f4');c=a*g[...,None]
    while (g==0).any():
        s=np.zeros_like(c);w=np.zeros_like(g)
        for dy,dx in((0,1),(0,-1),(1,0),(-1,0)): s+=np.roll(c,(dy,dx),(0,1));w+=np.roll(g,(dy,dx),(0,1))
        n_=(g==0)&(w>0);c[n_]=s[n_]/w[n_][:,None];g[n_]=1
    b=np.asarray(Image.fromarray(c.clip(0,255).astype('uint8')).filter(ImageFilter.GaussianBlur(1))).astype('f4')+np.random.default_rng(3).normal(0,3,(1024,1024,1));c=np.where(M[...,None],b,a);put(n,Image.fromarray(c.clip(0,255).astype('uint8')).convert('RGBA'))
if __name__=='__main__':
    heal('y4231421uri',[('dark',[(28,172),(28,150),(120,100),(150,92),(166,120),(150,172),(118,166),(96,150),(50,166)]),('dark',[(210,520),(214,300),(250,284),(262,330),(250,420),(238,520)]),('dark',[(71,169),(98,169),(115,197),(114,228),(88,224)]),('all',[(118,302),(146,290),(166,334),(138,352)])])
    heal('sfd241ni',[('all',[(120,250),(164,250),(164,312),(120,312)]),('all',[(22,440),(42,440),(42,470),(22,470)]),('all',[(7,92),(28,92),(28,138),(7,138)]),('all',[(212,556),(246,556),(246,598),(212,598)])]);heal('yu557474ri',[('all',[(3,116),(28,116),(28,174),(3,174)]),('all',[(210,556),(244,556),(244,598),(210,598)]),('all',[(112,286),(156,330),(146,360),(108,316)])]);heal('sfduuuu241ni',[('all',[(38,470),(58,470),(58,504),(38,504)])])
    # ---- Foot Hodler
    i=Image.new('RGBA',(512,512),RED+(255,));put('footlocker21',fit(i,sticker(body['ref'].crop((0,0,body['ref'].width,int(body['ref'].height*.66))),7),.12,.10,.88,.92))
    def hod(W,H,g,c): i=Image.new('RGBA',(W,H),g+(255,));fit(i,sticker(body['ref'].crop((0,0,body['ref'].width,int(body['ref'].height*.66))),6,INK),.2,.04,.8,.70);fit(i,word('Foot Hodler',c,'T'),.06,.73,.94,.93);return i
    put('untitle2414142sssd',hod(1024,1024,WHITE,RED))
    shoe=crop(Image.open(S+'made/shoe1.png')) if os.path.exists(S+'made/shoe1.png') else None;shoe2=crop(Image.open(S+'made/shoe2.png')) if os.path.exists(S+'made/shoe2.png') else None;shoe3=crop(Image.open(S+'made/shoe3.png')) if os.path.exists(S+'made/shoe3.png') else None
    K=(26,28,32)
    for n,W,H,a,b,L,m,at,tx,mono in(('airfor4566665112',1024,512,(70,72,78),INK,[('HODL',WHITE,1.3),('YOUR FEET',(190,192,196),.6)],body['ref'],(.58,.04,.98,1.25),(.06,.18,.56,.84),True),
        ('lgg1212nike',1024,512,(92,128,214),(34,50,120),[('BEST KICKS',WHITE),('BEFORE THE HALVING',WHITE,.5)],shoe,(.48,.30,.97,.95),(.05,.18,.62,.66),False),('512x221x1112',1024,1024,K,INK,[('BE',WHITE),('SCHIZO.',WHITE)],None,None,(.08,.30,.92,.68),False),
        ('textu24122rescom_con',1024,512,(104,88,190),(40,30,100),[('30',WHITE,1.4),('PAIRS I NEVER SOLD',WHITE,.5)],shoe2,(.46,.16,.97,.95),(.06,.14,.50,.86),False),('512x2211112',1024,512,K,INK,[('#WAGMI',WHITE)],who['ref'],(.60,.05,.98,1),(.05,.30,.60,.70),True),
        ('airfor4512',1024,512,(150,156,166),(60,64,74),[('ALL IN',WHITE,1),('ONE SHOE',WHITE,.6)],shoe3,(.40,.20,.98,.95),(.05,.16,.55,.82),True),('512x22112',512,512,K,INK,[('WALK THE',WHITE,.7),('CHAIN',WHITE)],None,None,(.12,.34,.88,.66),False),('512x2222112',1024,1024,K,INK,[('FH',WHITE)],None,None,(.34,.38,.66,.62),False),
        ('airforr112',1024,512,WHITE,(232,232,230),[('HODL.',INK)],None,None,(.08,.16,.92,.84),False),('t142extu24122rescom',1024,512,(120,186,236),(30,90,180),[('NEW DROP',WHITE),('BUY THE DIP',INK,.6)],shoe2,(.45,.12,.98,.92),(.05,.16,.56,.84),False),('lgg1262nike',1024,512,(60,62,66),INK,[('OG',WHITE)],shoe,(.34,.12,.97,.95),(.05,.28,.32,.72),True),
        ('textu24122resc124om',1024,512,(46,110,140),(18,54,78),[('DIAMOND',WHITE,.7),('FEET',WHITE)],shoe3,(.44,.12,.98,.95),(.05,.16,.50,.82),False),('airfor23',512,1024,(120,124,132),K,[('NO',WHITE),('SELL',WHITE)],shoe,(.04,.48,.98,.96),(.10,.08,.90,.42),True),('lgg12nike',1024,512,K,INK,[('KICKS & CANDLES',WHITE)],shoe2,(.20,.40,.80,.98),(.06,.10,.94,.42),False),
        ('airfor1',512,1024,K,(120,124,132),[('UP',WHITE),('ONLY',WHITE)],shoe3,(.04,.48,.98,.96),(.10,.08,.90,.42),True),('12lgg126212nike',1024,1024,(64,68,76),INK,[('GM',WHITE)],shoe,(.06,.34,.96,.95),(.28,.08,.72,.32),True)): poster(n,W,H,a,b,L,m,at or (0,0,1,1),tx,mono=mono)
    for n,g,c in(('241215milo245111ss21',WHITE,INK),('241215miloss21221111',INK,WHITE)): put(n,fit(Image.new('RGBA',(512,512),g+(255,)),word('FH',c),.16,.24,.84,.76))
    i=old('xx21frank06').resize((1024,1024),Image.LANCZOS);d=ImageDraw.Draw(i);a=np.asarray(i)
    for (x,y),t,c in zip([(x,y) for y in(0,1) for x in range(4)],('HODL','GM','WAGMI','NGMI','SCHIZO','AXE','HODL','FH'),(WHITE,RED,BLUE,INK,INK,WHITE,WHITE,RED)):
        q=a[y*335+300:y*335+325,x*256+40:x*256+216,:3].reshape(-1,3);g=tuple(int(v) for v in np.median(q,0));m=Image.new('L',i.size,0);ImageDraw.Draw(m).rounded_rectangle((x*256+14,y*335+66,x*256+242,y*335+292),30,fill=255);i.paste(Image.new('RGBA',i.size,g+(255,)),(0,0),m.filter(ImageFilter.GaussianBlur(5)));fit(i,word(t,c),(x*256+36)/1024,(y*335+110)/1024,(x*256+220)/1024,(y*335+190)/1024)
    put('xx21frank06',i)
    # ---- G&M
    gm=lambda c:word('G&M',c,'C')
    for n,W,H,m,a,b in(('neeww2125411424122sd',1024,1024,body['sailor'],(150,214,236),(240,222,180)),('neeww211424122sdac22',512,1024,body['cap'],WHITE,(226,222,216))): i=ground(W,H,a,b);fit(i,m,.14,.05,.86,1.0,ay=1);put(n,fit(i,gm(RED),.62,.84,.95,.95))
    i=Image.new('RGBA',(1024,512));
    for j,(k,a) in enumerate((('cap',(210,60,60)),('sailor',(40,40,44)),('ref',(232,224,210)),('axe' if 'axe' in who else 'cap',(150,30,40)))): i.paste(fit(ground(512,256,a,tuple(int(v*.7) for v in a)),who[k],.28,.04,.86,1,ay=1).convert('RGB'),(j%2*512,j//2*256))
    for x in(.03,.53): [fit(i,gm(WHITE),x,y,x+.10,y+.12) for y in(.05,.55)]
    put('neeww11211424122sdac',i)
    # ---- Chick-fil-Ape: the burger of the old picture, without what stood round it
    b=old('242522ffgg1sda');k=b.width/296;q=b.crop((int(193*k),int(132*k),int(250*k),int(272*k))).convert('RGB');a=np.asarray(q);a=np.concatenate([a[:,::-1],a],1);q=Image.fromarray(a);a=a.astype('f4');w=(a.max(2)-a.min(2)<26)&(a.min(2)>70);o=np.zeros_like(w);o[0]=o[-1]=o[:,0]=o[:,-1]=True;o&=w
    while 1:      # (from the edge inward: white, and the grey of its shadow)
        n=o.copy();n[1:]|=o[:-1];n[:-1]|=o[1:];n[:,1:]|=o[:,:-1];n[:,:-1]|=o[:,1:];n&=w
        if (n==o).all(): break
        o=n
    m=Image.fromarray(np.where(o,0,255).astype('uint8')).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.8));burger=q.convert('RGBA');burger.putalpha(m);burger=crop(burger);burger.save(S+'made/burger.png')
    cfa=word('Chick-fil-Ape',RED,'B')
    for n,W,H,t in(('242522ffgg1sda',1024,1024,'the real one'),('2421sda',1024,1024,'eat more apes? no.'),('2421sd24a',1024,512,'fresh all cycle')): i=ground(W,H,WHITE,CREAM);w_=H==512;fit(i,burger,*((.52,.10,.96,.92) if w_ else (.14,.34,.86,.94)));fit(i,cfa,*((.05,.20,.50,.48) if w_ else (.10,.05,.90,.24)));fit(i,word(t,INK,'B'),*((.05,.52,.46,.68) if w_ else (.22,.24,.78,.33)));put(n,i)
    for n,W,H,t in(('chickfil3',1024,1024,('EST. 2021','the first stand')),('chickfila2',1024,1024,('APES','TOGETHER STRONG')),('chickfilapicture',1024,512,('WHERE IT','ALL BEGAN'))): i=gray(ground(W,H,(214,214,210),(120,120,118)));fit(i,gray(ape()),*((.04,.1,.46,.9) if H==512 else (.2,.06,.8,.64)));[fit(i,word(x,INK if H==1024 else WHITE,'LB'),*((.5,.22+.3*j,.95,.46+.3*j) if H==512 else (.14,.68+.12*j,.86,.78+.12*j))) for j,x in enumerate(t)];put(n,i)
    def menu(n,W,H,g,c,head,items,pic=None,name=None,acc=None,cols=1):
        i=Image.new('RGBA',(W,H),g+(255,));d=ImageDraw.Draw(i);acc=acc or c;fit(i,name,.06,.025,.94,.13) if name else None;fit(i,word(head,acc,'B'),.08,.14,.92,.20);top=.22;bot=.96 if pic is None else .70;n_=math.ceil(len(items)/cols);f=font(int(min(H*(bot-top)/n_*.50,W/cols*.062)),'LB')
        for j,(t,p) in enumerate(items): x=j//n_;y=H*(top+(bot-top)*(j%n_+.5)/n_);x0=W*(.07+x*.88/cols);x1=W*(.07+(x+1)*.88/cols-.03);d.text((x0,y),t,font=f,fill=c+(255,),anchor='lm');d.text((x1,y),p,font=f,fill=acc+(255,),anchor='rm')
        if pic is not None: fit(i,pic,.08,.72,.92,.97)
        put(n,i)
    A1=[('Ape Sandwich','420'),('Spicy Ape','469'),('Ape Deluxe','555'),('Nuggets x8','380'),('Nuggets x12','512'),('Banana Strips','404'),('Waffle Fries','210'),('Side Salad','199')];A2=[('Lemonade','99'),('Iced Tea','88'),('Banana Shake','321'),('Cookies & Cope','333'),('Frosted Tears','240'),('Coffee','111'),('Water','free'),('Kids Meal','404')]
    for n,t,L in(('xj_bsad01','MEALS',A1+A2),('xj_bsad02','CATERING',[(a,str(int(b)*9) if b.isdigit() else b) for a,b in A1]),('xj_bsad03','ALL DAY',A1),('xj_bsad04','DRINKS & TREATS',A2)): menu(n,512,1024,WHITE,INK,t,L,burger,cfa,RED)
    i=Image.new('RGBA',(256,256),(232,0,50,255));put('xj_v_bsbox01',fit(ImageDraw.Draw(i).rectangle((8,208,248,256),fill=(236,236,234,255)) or i,ape(400,WHITE,(232,0,50)),.16,.04,.84,.78));put('xj_v_tart03',fit(Image.new('RGBA',(512,512),WHITE+(255,)),ape(),.14,.12,.86,.88))
    # ---- SFC
    sfc=word('SFC',GREEN,'C',WHITE);food=old('wg1421dsa32');fish=food.crop((0,int(food.height*.28),food.width,food.height));B1=[('3 pc Schizo Box','699'),('8 pc Bucket','1399'),('Hot Wings x10','899'),('Hot Wings x20','1599'),('Tenders x5','749'),('Popcorn Chicken','555'),('Loaded Fries','420'),('Mac & Cope','333'),('Gravy','111'),('Coleslaw','120')];B2=[('Solo','599'),('Duo','1099'),('Squad','2199'),('Whale','4200'),('Mild','-'),('Hot','-'),('Rug Pull Hot','-'),('Liquidation','-')]
    menu('52sadafg',1024,1024,(250,240,190),(34,60,40),'CHICKEN & SIDES',B1+B2,fish,sfc,GREEN,2);menu('52sada221fg',1024,1024,CREAM,(40,30,24),'COMBOS',B2+B1[:6],fish,sfc,RED,2)
    i=Image.new('RGBA',(1024,512),(18,30,24,255));d=ImageDraw.Draw(i);fit(i,sfc,.03,.05,.22,.32);fit(i,word('SCHIZO FRIED CHICKEN',WHITE,'B'),.25,.07,.97,.25);f=font(25,'LB');[(d.text((40+j//6*330,190+j%6*50),t,font=f,fill=WHITE+(255,)),d.text((330+j//6*330,190+j%6*50),p,font=f,fill=GOLD+(255,),anchor='ra')) for j,(t,p) in enumerate((B1+B2)[:18])];put('241sa',i)
    for n,W,H,t in(('wgssa1421dsa32',1024,512,'BUCKET SEASON'),('wg142132',1024,512,'EAT. SLEEP. HODL.'),('wg12',1024,512,'WINGS UP ONLY'),('wg132',1024,1024,'EXTRA CRISPY')): i=ground(W,H,(20,70,46),(8,24,18));w=Image.new('L',fish.size,0);ImageDraw.Draw(w).ellipse((8,8,fish.width-8,fish.height+60),fill=255);p=fish.copy();p.putalpha(w.filter(ImageFilter.GaussianBlur(7)));fit(i,p,.08,.34,.92,1.0);fit(i,word(t,WHITE),.07,.07,.93,.30 if H==512 else .24);fit(i,sfc,.84,.80,.98,.97);put(n,i)
    # ---- Starbags: its mark over the old one, cup by cup
    def cup(n,L,more=None):
        i=old(n)
        for x,y,rx,ry in L: fit(i,badge().resize((600,int(600*ry*i.height/(rx*i.width)))),x-rx,y-ry,x+rx,y+ry)
        if more: more(i)
        put(n,i)
    def blot(i): m=Image.new('L',i.size,0);ImageDraw.Draw(m).ellipse((i.width*.40,-i.height*.12,i.width*.74,i.height*.17),fill=255);i.paste(Image.new('RGBA',i.size,(6,70,46,255)),(0,0),m.filter(ImageFilter.GaussianBlur(14)))
    cup('strrkbck1d241',[(.502,.66,.185,.135)],blot);cup('str1rkb211ck1d241',[(.625,.605,.100,.19)]);cup('strrkbck1d-1',[(.53,.645,.19,.125)]);cup('str241rkbck1d-1',[(.262,.575,.125,.125),(.752,.575,.125,.125)]);cup('strrkbck331d241',[(.304,.55,.090,.165),(.695,.52,.100,.185)])
    put('starbucks-3',fit(Image.new('RGBA',(1024,1024),WHITE+(255,)),badge(900),.06,.06,.94,.94));i=old('str241r241kbck1d-1');put('str241r241kbck1d-1',fit(i,badge(900).resize((900,660)),.20,.28,.80,.74))
    sb=word('STARBAGS',WHITE);C1=[('Bag Brew','210'),('Diamond Latte','321'),('Flat White Paper','299'),('Americano','199'),('Cope-uccino','333'),('Mocha Moon','369'),('Cold Brew','280'),('Iced Liquidity','310'),('Espresso','150'),('Triple Leverage','450')];C2=[('Cake Pop','120'),('Brownie','180'),('Banana Bread','199'),('Croissant','170'),('Blueberry Muffin','190'),('Cookie','110'),('Cheese Toastie','350'),('Bagel Holder','220')]
    menu('untitled-1',1024,1024,(6,56,40),WHITE,'ESPRESSO & COFFEE',C1+C1[:4],None,sb,GOLD,2);menu('untistarrrtled-1',1024,1024,(30,32,32),WHITE,'BLENDED & ICED',C1,None,sb,GOLD);menu('untitle',1024,1024,(8,60,44),WHITE,'FOOD',C2,None,sb,GOLD);menu('untit222le24d-1',1024,1024,WHITE,INK,'THE WHOLE BAG',C1+C2,None,word('STARBAGS',GREEN),GREEN,2)
    # ---- Satoshi's Secret: no faces he would not want shown
    sat=word("SATOSHI'S SECRET",WHITE,'LB');P1,P2=(250,150,196),(150,20,84)
    for n,W,H,L,m,at,tx,a,b in(('11pl22asaaaastic2124',512,1024,[('WHO',WHITE),('IS HE?',WHITE)],body['cap'],(.1,.34,.9,1),(.08,.05,.92,.30),P1,P2),('11plas241tic222oo',1024,1024,[('21',WHITE,1.4),('MILLION REASONS',WHITE,.5)],coin(),(.28,.45,.72,.92),(.1,.06,.9,.42),(255,206,120),(190,90,10)),
        ('11pl22asaa11aastic',1024,1024,[('NOT YOUR KEYS',WHITE),('NOT YOUR SILK',WHITE)],who['sailor'],(.16,.34,.84,1),(.06,.06,.94,.32),P1,P2),('11plasti24521c222oo',1024,512,[("THE BLOCK COLLECTION",WHITE)],None,None,(.05,.38,.95,.62),(60,60,64),INK),('11plastic222oo',512,1024,[('THE',WHITE,.6),('WHITE',WHITE),('PAPER',WHITE)],frog,(.1,.48,.9,.98),(.1,.06,.9,.44),P2,(60,8,40)),
        ('11pl22astic222oo',1024,512,[('SHH...',WHITE)],who['ref'],(.55,.04,.97,1),(.06,.28,.55,.72),(70,70,74),INK),('11pla22s111ti24521c2',1024,1024,[('31 OCT 2008',WHITE),('NEVER FORGET',WHITE,.8)],coin(),(.28,.42,.72,.90),(.08,.08,.92,.36),(60,24,60),INK),('11pl22a241stic222oo',512,1024,[('PINK',WHITE),('CANDLES',WHITE)],body['sailor'],(.1,.32,.9,1),(.08,.05,.92,.28),(60,60,200),(20,16,80))): poster(n,W,H,a,b,L,m,at or (0,0,1,1),tx)
    i=old('km_v_ps_toiletries').resize((1024,1024),Image.LANCZOS);d=ImageDraw.Draw(i)
    for x in(108,186): d.rectangle((x*4+4,178*4-4,x*4+62*4,215*4),fill=(28,24,24,255));fit(i,word("SATOSHI'S",(206,160,70),'LB'),(x+4)/256,182/256,(x+58)/256,194/256);fit(i,word('SECRET',(206,160,70),'LB'),(x+8)/256,198/256,(x+54)/256,211/256)
    put('km_v_ps_toiletries',i)
    # ---- DYOR
    for n,bar,ink in(('diorb2141aggl5211221',(206,202,202),(30,30,34)),('diorb2141aggl2511et',(226,190,182),(250,238,230)),('diorbagglet',(26,28,44),(226,216,196)),('diorb2141aggl5224512',(150,20,60),(244,222,214)),('diorb2141ag2451glet',(36,86,140),(240,240,244))):
        i=old(n).resize((1024,1024),Image.LANCZOS);a=np.asarray(i)[438:452,300:724,:3].reshape(-1,3);g=tuple(int(v) for v in np.median(a,0));ImageDraw.Draw(i).rectangle((0,436,1024,588),fill=g+(255,));fit(i,word('DO YOUR OWN RESEARCH',ink if abs(sum(g)-sum(ink))>150 else (WHITE if sum(g)<380 else INK),'LB'),.05,.445,.95,.555);put(n,i)
    i=Image.new('RGBA',(1024,1024),WHITE+(255,));w=word('DYOR',INK,'LB');[fit(i,w,x/4+(y%2)*.125-.13,y/8,x/4+(y%2)*.125+.08,y/8+.11,turn=12) for x in range(5) for y in range(8)];put('1142_ps_wallet',i)
    # ---- Diamond Hands keeps its diamonds; Moon Mobile
    i=old('phone1');d=ImageDraw.Draw(i);d.rectangle((i.width*.43,i.height*.30,i.width*.97,i.height*.72),fill=(0,0,0,255));fit(i,word('MOON 13',WHITE),.46,.36,.93,.64);put('phone1',i)
    i=old('prop_fruit_final_01').resize((1024,512),Image.LANCZOS);g=i.getpixel((900,30));ImageDraw.Draw(i).rectangle((80,0,560,140),fill=g);put('prop_fruit_final_01',fit(i,word('MOON',WHITE),.10,.05,.50,.25))
    # ---- Nailed It
    for n,k,a,b in(('shariir224422522i','sailor',(236,120,200),(110,30,110)),('shariir224422i','cap',(250,190,90),(190,80,40))): i=ground(1024,1024,a,b,18);put(n,fit(i,who[k],.06,.10,.94,1,ay=1))
    # ---- and Dippin' Donuts' own, made for the other shop
    for n in('graffitiskate40','donutmenu2l','444donutmenu2l','donutmenul','dd6'): 
        p=f'/root/projects/axe-native/source/donut/new/{n}.png'
        if os.path.exists(p): Image.open(p).save(O+n+'.png');seen.add(n)
    print(len(seen),'pictures made')
