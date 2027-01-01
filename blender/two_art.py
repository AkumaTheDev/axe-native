# The second shop's pictures: the old brand taken off and Zabubus set in its place, and 120 pictures laid on two sheets (fittings, goods); only what
# goes on and on (floor, wood, ceiling) keeps a picture of its own.   ~/tools/py/bin/python -I two_art.py -> source/store2/out/two_*.{jpg,png}, source/store2/cells.json
import json,os,sys,math
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
R='/root/projects/axe-native/';S=R+'source/store2/';T=R+'unity/Assets/Game/Textures/';F='/usr/share/fonts/liberation/LiberationSans-Bold.ttf';O=S+'out/'
z=np.load(S+'cut.npz');at=z['at'];J=json.load(open(R+'source/ware/cells.json'));old=Image.open(T+'ware_sign.png');cut=lambda k:(lambda c:old.crop((round(c[0]*1024),round(c[1]*512),round(c[2]*1024),round(c[3]*512))).getchannel('A'))(J['sign'][k]);WORD,ICON,MELT=cut('word'),cut('icon'),cut('melt')
BLUE,INK,WHITE=(20,150,214),(24,27,33),(246,248,250);font=lambda s:ImageFont.truetype(F,s)
def lay(im,m,cx,cy,wide=None,high=None,col=WHITE,turn=0):
    k=wide/m.width if wide else high/m.height;m=m.resize((max(1,round(m.width*k)),max(1,round(m.height*k))),Image.LANCZOS);m=m.rotate(turn,Image.BICUBIC,expand=True) if turn else m;im.paste(Image.new('RGB',m.size,col),(round(cx-m.width/2),round(cy-m.height/2)),m)
def text(im,s,cx,cy,size,col,wide=None):
    d=ImageDraw.Draw(im);f=font(size)
    while wide and d.textlength(s,font=f)>wide: size-=1;f=font(size)
    d.text((cx,cy),s,font=f,fill=col,anchor='mm')
pic=lambda n:Image.open(f'{S}tex/{n}.png').convert('RGB')
def ground(im): return im.getpixel((6,6))
# ---- the brand, picture by picture
NEW={}
for n,c in(('cookieswhite',BLUE),('cookiesred',WHITE),('cookiesorange',(240,128,30)),('cookiesclothing',WHITE),('mural1_jose',WHITE)):
    im=pic(n);t=Image.new('RGB',im.size,ground(im));a=np.abs(np.asarray(im,float)-np.array(ground(im))).max(2)>40;y,x=np.where(a);w=x.max()-x.min();lay(t,WORD,(x.max()+x.min())/2,(y.max()+y.min())/2,wide=w*1.12,col=c);NEW[n]=t
im=pic('cookiedesp1');t=Image.new('RGB',im.size,WHITE);lay(t,ICON,256,190,high=230,col=BLUE);text(t,'EXPRESS',252,370,64,BLUE,205);NEW['cookiedesp1']=t
bud=pic('weedbudtexture')
for n,c,big in(('mural_galleon',WHITE,.74),('mural_jose',(40,196,236),.46)):
    w,h=pic(n).size;b=bud.resize((1024,512));t=Image.new('RGB',(w,h));[t.paste(b if (i+j)%2==0 else b.transpose(Image.ROTATE_180),(i*1024-300*(j%2),j*512)) for i in range(-1,3) for j in range(-1,3)];t=Image.fromarray((np.asarray(t,float)*.78).astype('uint8'));s=Image.new('L',(w,h));m=ICON.resize((round(h*big*ICON.width/ICON.height),round(h*big)),Image.LANCZOS);s.paste(m,((w-m.width)//2+8,(h-m.height)//2+10));t=Image.composite(Image.new('RGB',(w,h),(8,14,12)),t,s.filter(ImageFilter.GaussianBlur(14)).point(lambda v:int(v*.8)));lay(t,ICON,w/2,h/2,high=h*big,col=c);NEW[n]=t
im=pic('prop_tshirt_combo_1');a=np.asarray(im).copy();h,w=a.shape[:2];t=im.copy()
for i in range(3):
    for j in range(2):
        x0,x1,y0,y1=i*w//3,(i+1)*w//3,j*h//2,(j+1)*h//2;X0,X1,Y0,Y1=x0+round(w*.055),x1-round(w*.045),y0+round(h*.17),y0+round(h*.35);col=tuple(int(v) for v in np.median(a[y0+round(h*.38):y0+round(h*.44),X0:X1].reshape(-1,3),0));d=ImageDraw.Draw(t);d.rectangle((X0,Y0,X1,Y1),fill=col);lay(t,WORD,(X0+X1)/2,(Y0+Y1)/2,wide=(X1-X0)*.94)
NEW['prop_tshirt_combo_1']=t
t=Image.new('RGB',(512,1024),BLUE)
for k in range(1024): t.paste((20,round(150-50*k/1024),round(214-60*k/1024)),(0,k,512,k+1))
lay(t,ICON,256,360,wide=380);lay(t,WORD,256,700,wide=440);text(t,'2027',256,860,90,WHITE);NEW['gary']=t
for n,c,s in(('mushroom3',BLUE,'CARTRIDGE'),('mushroom4',(40,90,200),'PEN'),('mushroom5',(230,90,40),'CARTRIDGE')):
    w,h=pic(n).size;t=Image.new('RGB',(w*2,h*2),WHITE);d=ImageDraw.Draw(t);d.rectangle((0,0,w*2,h*.62),fill=c);lay(t,ICON,w,h*.31,high=h*.46);lay(t,WORD,w,h*.86,wide=w*1.5,col=c);text(t,'CBD '+s,w,h*1.14,52,INK,w*1.8);d.rounded_rectangle((w*.8,h*1.3,w*1.2,h*1.9),26,fill=c);d.rectangle((w*.9,h*1.24,w*1.1,h*1.32),fill=INK);NEW[n]=t.resize((w,h),Image.LANCZOS)
# ---- which go where
TILE=dict(f3='floor',gz_dlc_ex1_wooddark03='wood',rsn_os_polystyreneceiling_1='ceil',km_v_vu_shelf1='wood',km_v_vu_desk1='wood',prop_darkwood_01='wood');GLASS=('v_glass_d','km_v_barglass','gz_v_dirtyglass','prop_green_glass','rsnos_glass');PLAIN={'-':(206,208,210),'prop_wood_ply_01':(120,84,52),'mh_v_fh_lightfitting01_d':(40,44,50),'white':(250,250,250),'123456789987':(255,70,190),'albedodesktop':(206,209,212),'prop_base_counter':(203,196,188),'tl_v_carshowroom_floor_tiles':(170,164,152)}
DROP=('prop_t_shirt_row_cage','gz_v_mesh');GOOD=('gp','georgiapie','labsm','mushroom','kokonugz','packwoods','backwood','ediblesm','weedbud');BIG={'mural_jose':(960,600),'mural_galleon':(840,420),'mural1_jose':(420,420),'gelatti':(400,400),'georgia_pie':(400,400),'gary':(256,512),'weedbudtexture':(640,320),'cookiedesp1':(256,256),'km_v_clubdeskstuff':(360,360),'km_v_clubdeskstuff3':(360,360)}
CELL={};todo=dict(props=[],goods=[]);plain={};names=sorted({str(t) for t in z['tex']})
for t in names:
    if any(t.startswith(g) for g in DROP): CELL[t]=dict(kind='drop');continue
    if any(t.startswith(g) for g in GLASS): CELL[t]=dict(kind='glass');continue
    if t in TILE: CELL[t]=dict(kind=TILE[t]);continue
    im=NEW.get(t)
    if im is None and t not in PLAIN and os.path.exists(f'{S}tex/{t}.png'): im=pic(t)
    a=None if im is None else np.asarray(im.resize((32,32),Image.BOX),float)
    if im is None or a.std((0,1)).max()<1.2: plain[t]=PLAIN.get(t) or tuple(int(v) for v in a.mean((0,1)));continue
    page='goods' if t.startswith(GOOD) else 'props';w,h=BIG.get(t,(0,0))
    if not w: k=min(1,(300 if page=='goods' else 200)/max(im.size));w,h=round(im.width*k),round(im.height*k)
    todo[page].append((t,im.resize((w,h),Image.LANCZOS)))
N=2048;B=6
plain.update(name_ink=(18,20,26),name_blue=(0,190,236),name_violet=(46,30,110),glow_blue=(120,232,255),name_side=(150,164,176),glow_white=(255,253,246),wall=(232,234,236),dark=(38,40,46))
for page,L in todo.items():
    sheet=Image.new('RGB',(N,N),(60,60,60));L.sort(key=lambda q:-q[1].height);x=y=0;row=0
    if page=='props':
        for k,(t,c) in enumerate(plain.items()): X,Y=k%64*32,k//64*32;sheet.paste(c,(X,Y,X+32,Y+32));CELL[t]=dict(kind='plain',page=page,at=[(X+12)/N,(Y+12)/N,(X+20)/N,(Y+20)/N])
        y=32*(1+(len(plain)-1)//64)
    sky=[y]*(N//4);print(page,'asks for',round(sum((i.width+12)*(i.height+12) for _,i in L)/N/N,2),'of the sheet')
    for t,im in L:
        w,h=im.width+2*B,im.height+2*B;q=-(-w//4);y,x=min((max(sky[i:i+q]),i) for i in range(len(sky)-q+1))
        if y+h>N: sys.exit(f'{page} is full at {t}')
        sky[x:x+q]=[y+h]*q;x*=4;a=np.pad(np.asarray(im),((B,B),(B,B),(0,0)),'edge');sheet.paste(Image.fromarray(a),(x,y));CELL[t]=dict(kind='cell',page=page,at=[(x+B+.5)/N,(y+B+.5)/N,(x+B+im.width-.5)/N,(y+B+im.height-.5)/N])
    y=max(sky);row=0
    sheet.save(O+f'two_{page}.jpg',quality=92);print(page,len(L),'pictures, filled to',y+row);sheet.resize((1000,1000),Image.LANCZOS).save(f'/tmp/claude-0/s/435999704632/scratchpad/two_{page}.jpg',quality=85)
for t,n in(('f3','floor'),('gz_dlc_ex1_wooddark03','wood'),('rsn_os_polystyreneceiling_1','ceil')): pic(t).save(O+f'two_{n}.jpg',quality=93)
Image.open(S+'tex/f3_n.png').convert('RGB').save(O+'two_floor_n.jpg',quality=93)
# the names as outlines, for letters that stand out
np.savez(S+'marks.npz',word=np.asarray(WORD),icon=np.asarray(ICON));json.dump(CELL,open(S+'cells.json','w'));print(len(CELL),len(plain),'plain')
