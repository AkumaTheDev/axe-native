# Schizo King's pictures on three sheets (fittings; what has a name or is for sale; what is cut out); only what goes on and on keeps a picture of its own.
#   ~/tools/py/bin/python -I king_atlas.py -> source/king/build/Textures/ml_king_*.{jpg,png}, source/king/cells.json ("model/picture" -> its place)
import sys,os,json,hashlib;sys.path.insert(0,'/root/projects/axe-native/blender')
import numpy as np
import king_read as K
S=K.S;O=S+'build/Textures/';os.makedirs(O,exist_ok=True);N=2048;B=6;NEW=S+'new/'
OWN=dict(sc1_13_rsn_am_burger_roof='blue',ab_burger_floor='floor',ab_wall_whitedirt='wall',ab_ceilingtile01='ceil',ab_burger_countertiles2='tiles',ab_burger_wood_panel2='panel',ab_wood_maplealt='maple',ab_burger_bench_color='seat',ab_burger_countertiles='tiles2')
FOOD=dict(burguer_color=(206,138,72),cheese=(246,178,52),tomate_color=(190,52,34),hoja_lechuga_1_color=(112,158,58),ketchup=(168,24,18),sibuyas=(236,228,222),seeds=(236,208,150))
def file(m,t):
    for f in(f'{m}__{t}.png',f'{t}.png'):
        if os.path.exists(NEW+f): return NEW+f
    return K.picture(m,t)
# dirt and shadow laid over the walls is left out (the light is worked out here), but what is cut out of a wall picture is not
DIRT=lambda t,b:b==2 and any(w in t for w in('dirt','rusty','shad','overlay','brushmat'))
def main():
    from PIL import Image                    # (here, for Blender has none and king.py only wants DIRT)
    use={}
    import itertools
    for m,i,k,tx,b,T,u in itertools.chain(K.pieces(),K.outside()):
        if DIRT(tx[0],b): continue
        e=use.setdefault((m,tx[0]),[0,0.,0.,b]);e[0]+=len(T);e[1]=max(e[1],float(np.ptp(u,axis=1).max()));e[2]=max(e[2],float(np.sqrt(np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1).max())))
    colours={k:tuple(v) for k,v in json.load(open('/root/projects/axe-native/source/donut/colours.json')).items()}
    plain=dict(colours);plain.update(WHITE=(244,242,238),CREAM=(226,206,168),DARK=(30,30,32),BROWN=(84,52,34),STEEL=(168,172,176),STEEL2=(112,116,120),CHROME=(206,210,214),RED=(196,34,30),CYAN=(0,186,222),SEAT=(150,40,30),SEAT2=(52,54,58),INK=(24,26,34),GOLD=(232,178,64),GLOWW=(255,248,236),GLOWR=(255,40,30),GLOWC=(40,214,255),SCREEN=(60,140,220),GREEN=(58,110,48),ROOF=(70,70,74),WALL=(196,186,170),GLASS=(150,170,176))
    page=dict(props=[],goods=[],sign=[]);CELL={};same={};ALIAS={};own={}
    for (m,t),(n,r,big,b) in use.items():
        key=f'{m}/{t}';f=file(m,t)
        if m=='vb_03_bld2' and f is None: plain[key]=dict(wall=(206,196,178),roof=(96,96,98),trim=(92,66,46),hedge=(62,92,46)).get(K.SHELL[t],(150,150,150));continue
        if f is None: plain[key]=(38,40,44) if 'till' in t else (190,205,212);print('no picture',key);continue
        if t in FOOD: plain[key]=FOOD[t];continue
        if t in OWN: own[OWN[t]]=f;CELL[key]=dict(kind='own',page=OWN[t]);continue
        im=Image.open(f);im=im.convert('RGBA' if 'A' in im.getbands() or im.mode=='P' else 'RGB');cut=b in(1,2,3) and im.mode=='RGBA' and np.asarray(im)[:,:,3].min()<200
        if b==1 and not f.startswith(NEW) and not cut: CELL[key]=dict(kind='glass',page='clear');continue
        if b==1 and not f.startswith(NEW): CELL[key]=dict(kind='glass',page='clear');continue
        h=hashlib.md5(im.tobytes()+bytes([int(cut)])).hexdigest()
        if h in same: ALIAS[key]=same[h];continue
        a=np.asarray(im.convert('RGB').resize((32,32),Image.BOX),float)
        if not cut and (a.std((0,1)).max()<1.2 or r>9 and a.std((0,1)).max()<14 or max(im.size)<=16): plain[key]=tuple(int(v) for v in a.mean((0,1)));continue
        same[h]=key;mine=f.startswith(NEW)
        # as many dots as it has, as far as 300 to the metre go; our own signs, twice that
        most=min(max(im.size),max(64,int((620 if mine else 300)*max(big,.12)*1.3)),760 if mine else 380);k_=min(1,most/max(im.size));im=(im if cut else im.convert('RGB')).resize((max(4,round(im.width*k_)),max(4,round(im.height*k_))),Image.LANCZOS)
        page['sign' if cut else 'goods' if mine else 'props'].append((key,im))
    for name,L in page.items():
        mode='RGBA' if name=='sign' else 'RGB'
        for shrink in(1,.92,.85,.78,.7,.62,.55):
            Q=[(t,im if shrink==1 else im.resize((max(4,round(im.width*shrink)),max(4,round(im.height*shrink))),Image.LANCZOS)) for t,im in L];Q.sort(key=lambda q:-q[1].height);y=32*(1+(len(plain)-1)//64) if name=='props' else 0;sky=[y]*(N//4);at=[];ok=True
            for t,im in Q:
                w,h=im.width+2*B,im.height+2*B;q=-(-w//4);y,x=min((max(sky[i:i+q]),i) for i in range(len(sky)-q+1))
                if y+h>N: ok=False;break
                sky[x:x+q]=[y+h]*q;at.append((t,im,x*4,y))
            if ok: break
        if not ok: sys.exit(f'{name} is full')
        h=max(sky);H=next(v for v in(512,1024,2048) if v>=h);sheet=Image.new(mode,(N,H),(255,255,255,0) if mode=='RGBA' else (60,60,60))
        if name=='props':
            for k,(t,c) in enumerate(plain.items()): X,Y=k%64*32,k//64*32;sheet.paste(c,(X,Y,X+32,Y+32));CELL[t]=dict(kind='plain',page=name,at=[(X+12)/N,(Y+12)/H,(X+20)/N,(Y+20)/H])
        for t,im,x,y in at: sheet.paste(Image.fromarray(np.pad(np.asarray(im),((B,B),(B,B),(0,0)),'edge')),(x,y));CELL[t]=dict(kind='cell',page=name,at=[(x+B+.5)/N,(y+B+.5)/H,(x+B+im.width-.5)/N,(y+B+im.height-.5)/H])
        if mode=='RGBA':
            a=np.asarray(sheet).copy();m=a[:,:,3]>8;c=a[:,:,:3].astype(float)*m[...,None];g=m.astype(float)
            for _ in range(6):
                for s in((0,1),(0,-1),(1,0),(-1,0)): r=np.roll(c,s,(0,1));w=np.roll(g,s,(0,1));n=(g==0)&(w>0);c[n]=r[n]/w[n][:,None];g[n]=1
            a[:,:,:3]=np.where((g>0)[...,None],c,255).clip(0,255);Image.fromarray(a).save(O+f'ml_king_{name}.png')
        else: sheet.save(O+f'ml_king_{name}.jpg',quality=94)
        print(name,len(L),'pictures at',shrink,'filled to',h,'of',H)
    for n,f in own.items(): Image.open(f).convert('RGB').save(O+f'ml_king_{n}.jpg',quality=95)
    for k,v in ALIAS.items(): CELL[k]=CELL[v]
    json.dump(CELL,open(S+'cells.json','w'));print(len(CELL),'names,',len(plain),'of one colour,',len(ALIAS),'the same as another,',len(own),'of their own')
if __name__=='__main__': main()
