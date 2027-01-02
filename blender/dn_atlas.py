# The donut shop's pictures on two sheets (fittings; what has a name or is for sale); only what goes on and on keeps a picture of its own.
#   ~/tools/py/bin/python -I dn_atlas.py -> source/donut/out/dn_*.{jpg,png}, source/donut/cells.json
import sys,os,json;sys.path.insert(0,'/root/projects/axe-native/blender')
import numpy as np
from PIL import Image
from dn_read import S,B as KITCHEN,KIT,pieces,lent
O=S+'out/';os.makedirs(O,exist_ok=True);CELL={};N=2048;B=6
OWN=dict(floorbumpdonut1l='wood',chicfilathreethree='tile',hunnidracks='kitchen',chicfila2='paver',tl_v_graboffice_ceiling_panel='ceil',ss_v_woodpanel3='panel',im_grass02='grass',im_grass03='grass')
PLAIN=dict(v_glass_d=(120,130,136),black=(10,10,12),gz_sub_black128=(22,22,24),ss_v_walnutwood=(74,48,32),env_smooth_concrete2=(150,148,142))
SIGNS={'graffitiskate39':(900,450),'graffitiskate40':(1000,500),'graffitiskate41':(640,640),'graffitiskate42':(640,640),'graffitiskate43pinkcup':(400,200),'graffitiskate30':(420,420),'graffitiskate31':(420,420),'graffitiskate32':(420,420),'graffitiskate33':(260,520)}
GOODS={'graffitiskate36':(420,420),'donutmenu2l':(330,660),'donutmenul':(512,512),'444donutmenu2l':(660,660),'445donutmenu2l':(660,660),'dd6':(360,360),'kt12_new_tpge_c_d':(820,820)}
def pic(t):
    for d in(S+'new/',S+'tex/',KITCHEN+'tex/'):
        if os.path.exists(d+t+'.png'): return Image.open(d+t+'.png')
use={}
for n,i,k,t,b,T,u in pieces(): e=use.setdefault(t,[0,0]);e[0]+=len(T);e[1]=max(e[1],float(np.ptp(u,axis=1).max()))
for n in KIT:
    for t,b,T,u in lent(n): e=use.setdefault(t,[0,0]);e[0]+=len(T);e[1]=max(e[1],float(np.ptp(u,axis=1).max()))
plain=dict(ORANGE=(255,110,12),PINK=(240,20,140),WHITE=(244,242,238),CREAM=(216,196,156),DARK=(34,32,32),BROWN=(74,48,34),STEEL=(168,172,176),STEEL2=(112,116,120),CHROME=(206,210,214),DOUGH=(222,150,76),ICEPINK=(244,120,170),ICECHOC=(70,38,24),RED=(196,40,38),GLOWW=(255,250,238),GLOWO=(255,120,20),GLOWP=(255,40,150),SCREEN=(40,120,160),PORCELAIN=(232,234,234),ROOF=(64,62,62),GREEN=(70,110,50),RUBBER=(24,24,26),SEAT=(238,98,22),SEAT2=(222,36,120),PAPER=(196,160,112))
plain.update({k:tuple(v) for k,v in json.load(open(S+'colours.json')).items()});plain['GLASS']=(150,170,176)
page={'props':[],'goods':[],'sign':[]}
from dn_things import OBJ,picture
for n,(d,_) in OBJ.items(): page['sign' if n in('plant1','plant2','plant3') else 'goods' if n in('soap','coffee1','coffee2','stool') else 'props'].append(('nv_'+n,Image.open(picture(d)).convert('RGB').convert('RGBA' if n.startswith('plant') else 'RGB').resize((128,128) if n in('soap','pan','stool') else (240,240),Image.LANCZOS)))
for t in use:
    if t in OWN: continue
    im=pic(t)
    if t in PLAIN or im is None: plain[t]=PLAIN.get(t,(128,126,122));print('no picture' if im is None else 'plain',t);continue
    if t in SIGNS: page['sign'].append((t,im.convert('RGBA').resize(SIGNS[t],Image.LANCZOS)));continue
    im=im.convert('RGB');a=np.asarray(im.resize((32,32),Image.BOX),float)
    if a.std((0,1)).max()<1.2 or use[t][1]>9: plain[t]=tuple(int(v) for v in a.mean((0,1)));continue
    w=GOODS.get(t)
    if w: page['goods'].append((t,im.resize(w,Image.LANCZOS)));continue
    donut=t.startswith('donut') or t.endswith('222242422');k=min(1,(200 if donut else 256)/max(im.size));page['goods' if donut or t.startswith('prop_d') else 'props'].append((t,im.resize((max(1,round(im.width*k)),max(1,round(im.height*k))),Image.LANCZOS)))
for name,L in page.items():
    mode='RGBA' if name=='sign' else 'RGB';sheet=Image.new(mode,(N,N),(255,255,255,0) if mode=='RGBA' else (60,60,60));L.sort(key=lambda q:-q[1].height);y=0
    if name=='props':
        for k,(t,c) in enumerate(plain.items()): X,Y=k%64*32,k//64*32;sheet.paste(c,(X,Y,X+32,Y+32));CELL[t]=dict(kind='plain',page=name,at=[(X+12)/N,(Y+12)/N,(X+20)/N,(Y+20)/N])
        y=32*(1+(len(plain)-1)//64)
    sky=[y]*(N//4)
    for t,im in L:
        w,h=im.width+2*B,im.height+2*B;q=-(-w//4);y,x=min((max(sky[i:i+q]),i) for i in range(len(sky)-q+1))
        if y+h>N: sys.exit(f'{name} is full at {t}')
        sky[x:x+q]=[y+h]*q;x*=4;sheet.paste(Image.fromarray(np.pad(np.asarray(im),((B,B),(B,B),(0,0)),'edge')),(x,y));CELL[t]=dict(kind='cell',page=name,at=[(x+B+.5)/N,(y+B+.5)/N,(x+B+im.width-.5)/N,(y+B+im.height-.5)/N])
    h=max(sky);H=next(v for v in(512,1024,2048) if v>=h)
    for c in CELL.values():
        if c['page']==name: c['at'][1]*=N/H;c['at'][3]*=N/H
    sheet=sheet.crop((0,0,N,H))
    if mode=='RGBA':
        # the colour goes on under the edge, or a light line shows round everything
        a=np.asarray(sheet).copy();m=a[:,:,3]>8;c=a[:,:,:3].astype(float)*m[...,None];g=m.astype(float)
        for _ in range(6):
            for s in((0,1),(0,-1),(1,0),(-1,0)): r=np.roll(c,s,(0,1));w=np.roll(g,s,(0,1));n=(g==0)&(w>0);c[n]=r[n]/w[n][:,None];g[n]=1
        a[:,:,:3]=np.where((g>0)[...,None],c,255).clip(0,255);sheet=Image.fromarray(a);sheet.save(O+f'dn_{name}.png')
    else: sheet.save(O+f'dn_{name}.jpg',quality=93)
    print(name,len(L),'pictures, filled to',h,'of',H)
for t,n in OWN.items():
    im=pic(t)
    if im is not None: im.convert('RGB').save(O+f'dn_{n}.jpg',quality=94);CELL[t]=dict(kind='own',page=n)
    else: CELL[t]=dict(kind='own',page=n)
json.dump(CELL,open(S+'cells.json','w'));print(len(CELL),'pictures,',len(plain),'of one colour')
