# The pictures of the yard round the warehouse (yard.py): the warehouse's own sheet with signs of a yard in place of what only stands indoors,
# what is painted on its ground and on its containers, and the wire of its fence.   python3 -I yard_art.py
# -> unity/Assets/Game/Textures/yard_{props.jpg,sign.png,mesh.png,wire.png}, source/yard/cells.json
import json,math
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageChops
import random
R='/root/projects/axe-native/';T=R+'unity/Assets/Game/Textures/';F='/usr/share/fonts/liberation/LiberationSans-Bold.ttf';r=random.Random(5)
J=json.load(open(R+'source/ware/cells.json'));CELL=J['cells'];sheet=Image.open(T+'ware_props.jpg').convert('RGB');N=2048;C=256;BLUE,INK,WHITE,RED,YEL=(20,150,214),(24,27,33),(244,246,248),(196,28,32),(250,198,20)
font=lambda s:ImageFont.truetype(F,s)
old=Image.open(T+'ware_sign.png');cut=lambda k:(lambda c:old.crop((round(c[0]*1024),round(c[1]*512),round(c[2]*1024),round(c[3]*512))).getchannel('A'))(J['sign'][k]);WORD,ICON,MELT=cut('word'),cut('icon'),cut('melt')
def lay(im,m,cx,cy,wide=None,high=None,col=WHITE):
    k=wide/m.width if wide else high/m.height;m=m.resize((round(m.width*k),round(m.height*k)),Image.LANCZOS);im.paste(Image.new('RGB',m.size,col),(round(cx-m.width/2),round(cy-m.height/2)),m)
def text(im,s,cx,cy,size,col,wide=None):
    d=ImageDraw.Draw(im);f=font(size)
    while wide and d.textlength(s,font=f)>wide: size-=1;f=font(size)
    d.text((cx,cy),s,font=f,fill=col,anchor='mm')
def new(w,h,c): return Image.new('RGB',(round(w*C*2),round(h*C*2)),c)     # drawn twice as large, for soft edges
def put(name,im,x,y): im=im.resize((im.width//2,im.height//2),Image.LANCZOS);sheet.paste(im,(round(x*C),round(y*C)));e=2;CELL[name]=[(x*C+e)/N,(y*C+e)/N,(x*C+im.width-e)/N,(y*C+im.height-e)/N]
for k in('laptop','phone','phoneback','phonebox','tabletbox','sign_PACKING','sign_DEVICES','sign_AISLE1','sign_AISLE2','poster3','keys','lid'): CELL.pop(k)
t=new(1,1,WHITE);d=ImageDraw.Draw(t);d.ellipse((76,20,436,380),fill=RED);d.ellipse((122,66,390,334),fill=WHITE);text(t,'5',256,204,250,INK);text(t,'MPH MAX',256,446,74,INK,460);put('five',t,4,2)
t=new(1,1,YEL);d=ImageDraw.Draw(t);d.rectangle((10,10,501,501),outline=INK,width=8);d.rounded_rectangle((120,92,330,178),14,fill=INK);d.polygon(((330,112),(392,84),(392,186),(330,158)),fill=INK);d.rectangle((196,178,226,232),fill=INK);d.rectangle((150,226,272,246),fill=INK);text(t,'CCTV',256,318,120,INK,440);text(t,'IN OPERATION',256,402,62,INK,440);text(t,'24 HOURS A DAY',256,456,50,INK,400);put('cctv',t,5,2)
t=new(1,1,WHITE);d=ImageDraw.Draw(t);d.ellipse((36,36,476,476),fill=RED);d.rectangle((100,218,412,294),fill=WHITE);put('noentry',t,6,2)
t=new(1,1,WHITE);d=ImageDraw.Draw(t);P=[(256+232*math.cos(math.radians(22.5+45*i)),256+232*math.sin(math.radians(22.5+45*i))) for i in range(8)];d.polygon(P,fill=RED);text(t,'STOP',256,256,150,WHITE,390);put('halt',t,7,2)
def name(n,s,bg,fg,x,y,arrow=0,icon=True):
    t=new(2,.5,bg);d=ImageDraw.Draw(t);d.rectangle((12,12,1011,243),outline=fg,width=7);c=560 if icon or arrow else 512
    if arrow: a=116;d.polygon([(a-arrow*-70,128),(a+arrow*-4,56),(a+arrow*-4,100),(a+arrow*-70,100),(a+arrow*-70,156),(a+arrow*-4,156),(a+arrow*-4,200)],fill=fg)
    elif icon: lay(t,ICON,116,128,high=156,col=fg)
    text(t,s,c+46,132,150,fg,690) if icon or arrow else text(t,s,512,132,150,fg,860);put(n,t,x,y)
name('goods','GOODS IN',BLUE,WHITE,4,3,1);name('wayout','WAY OUT',YEL,INK,6,3,1);name('guard','SECURITY',INK,WHITE,0,3.5);name('visit','VISITORS REPORT TO SECURITY',BLUE,WHITE,2,3.5,0,False);name('house','WAREHOUSE',BLUE,WHITE,4,5.5,0,False);name('vans','VANS ONLY',INK,WHITE,6,5.5)
t=new(1,1.5,WHITE);d=ImageDraw.Draw(t);d.rectangle((0,0,512,124),fill=(0,84,166));text(t,'SITE SAFETY',256,62,70,WHITE,470)
for k,(s,c) in enumerate((('HI-VIS MUST BE WORN',(0,84,166)),('SAFETY BOOTS',(0,84,166)),('NO SMOKING',RED),('WATCH FOR REVERSING VANS',YEL),('KEEP TO THE WALKWAY',(0,140,72)))):
    y=196+k*114;d.ellipse((26,y-42,110,y+42),fill=c) if c!=YEL else d.polygon(((68,y-44),(116,y+40),(20,y+40)),fill=c);text(t,'!' if c==YEL else str(k+1),68,y+(10 if c==YEL else 0),52,INK if c==YEL else WHITE);text(t,s,316,y,46,INK,372)
put('safety',t,6,4)
t=new(1,1,(52,55,60));d=ImageDraw.Draw(t)
for k in range(8): d.rounded_rectangle((34,20+k*61,478,54+k*61),16,fill=(9,10,12))
put('grate',t,6,7)
t=new(1,1,(228,231,234));text(t,'ZBUU 202701 4',256,90,60,INK,450);text(t,'22G1',256,160,60,INK);[text(t,a,130,240+k*56,38,INK) or text(t,b,360,240+k*56,38,INK) for k,(a,b) in enumerate((('MAX GR','30,480 KG'),('TARE','2,230 KG'),('NET','28,250 KG'),('CU CAP','33.2 CU M')))];put('crate_no',t,7,7)
sheet.save(T+'yard_props.jpg',quality=92)
# ---- paint on the ground and on steel, cut out: white, and yellow; worn where wheels go
S=Image.new('RGBA',(2048,1024),(236,238,240,0));SIGN={}
def worn(m,k): 
    a=Image.effect_noise((m.width//3+1,m.height//3+1),90).resize(m.size,Image.BICUBIC).filter(ImageFilter.GaussianBlur(1)).point(lambda v:255 if v>k else 110 if v>k-26 else 0);return ImageChops.multiply(m,a)
def paste(n,m,x,y,col=(236,238,240),wear=0): 
    m=worn(m,wear) if wear else m;S.paste(Image.new('RGB',m.size,col),(x,y));S.paste(Image.merge('RGBA',[Image.new('L',m.size,c) for c in col]+[m]),(x,y));SIGN[n]=[x/2048,y/1024,(x+m.width)/2048,(y+m.height)/1024]
def words(s,size): f=font(size);b=f.getbbox(s);m=Image.new('L',(b[2]-b[0]+8,b[3]-b[1]+8));ImageDraw.Draw(m).text((4-b[0],4-b[1]),s,font=f,fill=255);return m
def fit(m,wide): return m.resize((wide,round(m.height*wide/m.width)),Image.LANCZOS)
paste('wordw',fit(WORD,860),8,8);paste('iconw',fit(ICON,300),884,8);paste('meltw',fit(MELT,230),1200,8)
for k in range(8): paste(str(k+1),words(str(k+1),200),1440+(k%4)*146,8+(k//4)*170,wear=40)
a=Image.new('L',(160,420));ImageDraw.Draw(a).polygon(((80,0),(158,150),(104,150),(104,418),(56,418),(56,150),(2,150)),fill=255);paste('ahead',a,8,400,wear=46)
a=Image.new('L',(300,400));d=ImageDraw.Draw(a);d.polygon(((0,120),(140,20),(140,90),(246,90),(246,398),(194,398),(194,146),(140,146),(140,220)),fill=255);paste('left',a,190,400,wear=46)
paste('keep',words('KEEP CLEAR',150),520,400,(246,190,30),46);paste('stop',words('STOP',230),520,560,wear=46);paste('load',words('LOADING',170),520,790,(246,190,30),46)
a=Image.new('L',(200,420));d=ImageDraw.Draw(a);d.ellipse((70,0,130,60),fill=255);d.line((100,70,96,210),fill=255,width=46);d.line((96,205,50,410),fill=255,width=30);d.line((98,205,150,300,160,410),fill=255,width=30,joint='curve');d.line((98,86,40,170,56,230),fill=255,width=22,joint='curve');d.line((104,86,160,160,176,214),fill=255,width=22,joint='curve');paste('walker',a,1500,590,wear=46)
paste('five_',words('5',330),1500,400,wear=46);paste('mph',words('MPH',120),1720,430,wear=46)
S.save(T+'yard_sign.png');json.dump(dict(cells=CELL,sign=SIGN),open(R+'source/yard/cells.json','w'))
# ---- the fence: wire 5 mm thick, 50 mm by 200 mm, galvanised and painted; four panes wide and one high of 200 mm. Barbed wire: one turn and its barb
W=Image.new('RGBA',(1024,1024),(50,55,60,0));d=ImageDraw.Draw(W)
for k in range(4):
    x=128+k*256
    for i in range(-13,14): s=1-abs(i)/13;c=round(46+52*s);d.line((x+i,0,x+i,1023),fill=(c,c+4,c+8,255))
for i in range(-15,16): s=1-abs(i)/15;c=round(52+60*s);d.line((0,512+i,1023,512+i),fill=(c,c+4,c+8,255))
W.resize((256,256),Image.LANCZOS).save(T+'yard_mesh.png')
W=Image.new('RGBA',(1024,256),(120,124,128,0));d=ImageDraw.Draw(W)
for ph in(0,math.pi):
    P=[(x,128+14*math.sin(x/1024*2*math.pi*6+ph)) for x in range(0,1025,8)];d.line(P,fill=(138,142,146,255),width=20)
for a in((430,40,530,216),(520,36,440,220),(470,30,560,210)): d.line(a,fill=(170,173,176,255),width=14)
W.resize((256,64),Image.LANCZOS).save(T+'yard_wire.png')
print(len(CELL),{k:[round(q,3) for q in v] for k,v in SIGN.items()})
