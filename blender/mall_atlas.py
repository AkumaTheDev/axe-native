# The mall's pictures, shop by shop, on sheets: what repeats over a large face keeps a picture of its own.
#   ~/tools/py/bin/python -I mall_atlas.py <key>... -> source/mall/build/Textures/ml_<key>_*.{jpg,png}, mlt_*.jpg, source/mall/build/<key>.json
import sys,os,json,math;sys.path.insert(0,'/root/projects/axe-native/blender')
import numpy as np
from PIL import Image
import mall_read as m
from mall_fill import PART,GONE,SAME
S=m.S;O=S+'build/Textures/';os.makedirs(O,exist_ok=True);N=2048;B=6;DN='/root/projects/axe-native/source/donut/'
PLAIN=dict(ORANGE=(255,110,12),PINK=(240,20,140),WHITE=(244,242,238),CREAM=(216,196,156),DARK=(34,32,32),BROWN=(74,48,34),STEEL=(168,172,176),STEEL2=(112,116,120),CHROME=(206,210,214),RED=(214,28,40),GREEN=(0,106,64),GOLD=(214,166,70),WOODY=(150,100,58),GLOWW=(255,250,238),GLOWR=(255,40,50),GLOWG=(30,220,120),GLOWB=(60,190,255),GLOWP=(255,60,160),GLOWO=(255,130,30),GLOWY=(255,200,70),ROOF=(64,62,62),WINDOW=(44,54,64),SEAT=(196,60,44),SEAT2=(40,42,46),CARTON=(176,136,92),LEAF=(70,110,50),INK=(16,17,20))
# dirt laid over walls with a soft edge, and what has no picture at all
MISS=dict(bt1_04_build_txd_ledges_d=(150,154,158),os_mlzc_metal_0001=(120,124,128),mh_v_fh_kitchentop_d=(60,60,62),mh_v_solidblack_d=(14,14,16),gz_sub_black128=(20,20,22),gz_v_cl_wood02=(120,84,54),gz_v_cl_metal02=(150,152,156),gz_v_cl_midtrev07=(196,190,180),xj_v_shelves01=(206,204,198),xj_v_blackedge01=(18,18,20),km_v_ps_hanger=(40,38,38),ah_underlight=(255,248,232),km_ps_shoes01=(30,26,26),franklinsuitrous=(38,40,48),km_v_ps_tabletcover=(30,30,32),km_v_ps_tiepin=(190,160,90),ss_dinersteeldirt=(150,152,154),xj_parquet=(132,92,60),xj_leather01=(70,46,38),jbib_diff_015_a_uni=(232,160,190),meta=(150,152,156))
def pic(t):
    t=SAME.get(t,t)
    for d in(S+'new/',S+'out/tex/',DN+'new/',DN+'tex/',DN+'../king/kit/tex/'):
        if os.path.exists(d+t+'.png'): return Image.open(d+t+'.png')
def glass(t,b,im):
    if 'glass' in t or t.startswith('scrn_ch2'): return True
    return b==1 and im is not None and im.mode=='RGBA' and np.asarray(im.resize((32,32),Image.BOX))[...,3].mean()<150
def sheets(key):
    use={}
    for s,n,k,tx,b,T,u in m.pieces(only=PART[key] if key!='mid' else None):
        if key=='mid' and s not in('MilosMallYMAP','MallProps'): continue
        t=tx[0].lower()
        if t.startswith(GONE) or n=='MilosMallDoorFrame' and False: continue
        e=use.setdefault(t,[0,0,0,0,b]);e[0]+=len(T);e[1]+=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1).sum()/2;a,c=u[:,1]-u[:,0],u[:,2]-u[:,0];e[2]+=abs(a[:,0]*c[:,1]-a[:,1]*c[:,0]).sum()/2;e[3]=max(e[3],float(np.ptp(u,axis=1).max()));e[4]=max(e[4],b)
    CELL={};plain=dict(PLAIN);plain.update({k:tuple(v) for k,v in json.load(open(DN+'colours.json')).items()});L=[];cut=[];own=0
    for t,(n,a,ua,span,b) in use.items():
        im=pic(t)
        if glass(t,b,im): CELL[t]=dict(kind='glass',page='window' if t.startswith(('prop_glass_01b','bh1_06_rsn_os_window')) else 'clear');continue
        if im is None: plain[t]=MISS.get(t,(128,126,122));t in MISS or print('no picture',t);continue
        alpha=im.mode=='RGBA' and b>0 and (np.asarray(im.getchannel('A').resize((64,64),Image.BOX))<128).mean()>.01
        q=np.asarray(im.convert('RGB').resize((32,32),Image.BOX),float);W=math.sqrt(a/max(ua,1e-9))
        if not alpha and (q.std((0,1)).max()<1.2 or t in('black',)): plain[t]=tuple(int(v) for v in q.mean((0,1)));continue
        if not alpha and (span>1.6 and a>14 and a/max(W*W,1e-6)>6 or a>160): CELL[t]=dict(kind='own',page='t_'+t);im.convert('RGB').resize([min(1024,max(64,v)) for v in im.size],Image.LANCZOS).save(O+f'mlt_{t}.jpg',quality=92);own+=1;continue
        mine=os.path.exists(S+'new/'+t+'.png');px=(760 if mine else 420)*W;k=min(1,max(40,px)/max(im.size),1024/max(im.size));(cut if alpha else L).append((t,im.convert('RGBA' if alpha else 'RGB'),k))
    if key=='mid': Image.open('/root/projects/axe-native/unity/Assets/Game/Textures/road_diff.jpg').convert('RGB').resize((1024,1024),Image.LANCZOS).save(O+'mlt_tarmac.jpg',quality=92);CELL['tarmac']=dict(kind='own',page='t_tarmac');own+=1
    from dn_things import OBJ,picture
    for n,(d,_) in OBJ.items():
        if n in('coffee1','coffee2','stove','fridge1','fridge2','stool') and key!='mid': L.append(('nv_'+n,Image.open(picture(d)).convert('RGB'),.0+200/max(Image.open(picture(d)).size)))
        if n.startswith('plant'): cut.append(('nv_'+n,Image.open(picture(d)).convert('RGBA') if n=='plant3' or True else 0,256/max(Image.open(picture(d)).size)))
    for t in('bs_',): pass
    def pack(L,f,pages,rows):
        out=[];R=[];sky=[[rows if p==0 else 0]*(N//4) for p in range(pages)]
        for t,im,k in sorted(L,key=lambda q:-q[1].height*q[2]):
            w,h=max(2,round(im.width*k*f)),max(2,round(im.height*k*f));q=-(-(w+2*B)//4);best=None
            if q>N//4: return None
            for p in range(pages):
                s=sky[p];y,x=min((max(s[i:i+q]),i) for i in range(0,len(s)-q+1,2))
                if y+h+2*B<=N and (best is None or y<best[0]): best=(y,x,p);break
            if best is None: return None
            y,x,p=best;sky[p][x:x+q]=[y+h+2*B]*q;out.append((t,im,w,h,x*4,y,p))
        return out,[max(s) for s in sky]
    rows=32*(1+(len(plain)-1)//64)
    def best(L,rows,most):
        for pages in range(1,most+1):
            for f in(1,.93,.86,.8,.74,.68,.62,.56,.5,.44,.38,.32,.26):
                if pages<most and f<.8: break
                r=pack(L,f,pages,rows)
                if r: return r,pages,f
        sys.exit('full '+key)
    for name,L_,rows_,most in(('props',L,rows,2),('sign',cut,0,1)):
        (got,tall),pages,f=best(L_,rows_,most);mode='RGBA' if name=='sign' else 'RGB';im_=[Image.new(mode,(N,N),(255,255,255,0) if mode=='RGBA' else (60,60,60)) for _ in range(pages)];H=[next(v for v in(256,512,1024,2048) if v>=h) for h in tall];nm=lambda p:name if p==0 else 'goods'
        if name=='props':
            for k,(t,c) in enumerate(plain.items()): X,Y=k%64*32,k//64*32;im_[0].paste(tuple(c),(X,Y,X+32,Y+32));CELL[t]=dict(kind='plain',page='props',at=[(X+12)/N,(Y+12)/H[0],(X+20)/N,(Y+20)/H[0]])
        for t,im,w,h,x,y,p in got:
            a=np.asarray(im.resize((w,h),Image.LANCZOS));im_[p].paste(Image.fromarray(np.pad(a,((B,B),(B,B),(0,0)),'edge')),(x,y));CELL[t]=dict(kind='cell',page=nm(p),at=[(x+B+.5)/N,(y+B+.5)/H[p],(x+B+w-.5)/N,(y+B+h-.5)/H[p]])
        for p,i in enumerate(im_):
            i=i.crop((0,0,N,H[p]))
            if mode=='RGBA':
                a=np.asarray(i).copy();k=a[:,:,3]>8;c=a[:,:,:3].astype(float)*k[...,None];g=k.astype(float)
                for _ in range(5):
                    for s in((0,1),(0,-1),(1,0),(-1,0)): r=np.roll(c,s,(0,1));w=np.roll(g,s,(0,1));n=(g==0)&(w>0);c[n]=r[n]/w[n][:,None];g[n]=1
                a[:,:,:3]=np.where((g>0)[...,None],c,255).clip(0,255);Image.fromarray(a).save(O+f'ml_{key}_sign.png')
            else: i.save(O+f'ml_{key}_{nm(p)}.jpg',quality=93)
        print(key,name,len(got),'pictures on',pages,'sheets at',f,tall,flush=True)
    json.dump(CELL,open(S+f'build/{key}.json','w'));print(key,len(CELL),'pictures,',own,'of their own')
if __name__=='__main__':
    for k in(sys.argv[1:] or PART): sheets(k)
