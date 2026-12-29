# The owner's name and sign, Zabubus and its bitten Z, put on everything in the shop and in the store pack that said Cookies: each old
# mark is taken out, what was behind it filled in from round about, and the new one set in the same place.
#   blender -b --python brand.py            reads tex_before, writes tex and the game's own pictures
import bpy,os,shutil
import numpy as np
R='/root/projects/axe-native/';B=R+'source/brand/';GAME=R+'unity/Assets/Game/Textures/'
def load(p):
    im=bpy.data.images.load(p);im.colorspace_settings.name='Non-Color';im.alpha_mode='CHANNEL_PACKED';w,h=im.size;a=np.empty(w*h*4,np.float32);im.pixels.foreach_get(a);bpy.data.images.remove(im);return a.reshape(h,w,4)[::-1].copy()
def save(p,a):
    h,w=a.shape[:2];im=bpy.data.images.new('o',w,h,alpha=True);im.colorspace_settings.name='Non-Color';im.alpha_mode='CHANNEL_PACKED';im.pixels.foreach_set(np.clip(a,0,1)[::-1].astype(np.float32).ravel());im.filepath_raw=p;im.file_format='PNG';im.save();bpy.data.images.remove(im)
def trim(m): y,x=np.where(m>.5);return m[max(y.min()-2,0):y.max()+3,max(x.min()-2,0):x.max()+3]
q=load(B+'word.png');m=np.clip((1-q[...,0])/.94,0,1);m[:490,952:]=0;WORD=trim(m)
q=load(B+'icon.png');blue=np.clip((1-q[...,0])/.93,0,1);ICON=trim(blue);z=np.zeros_like(blue);z[200:830,212:800]=1-blue[200:830,212:800];y,x=np.where(blue>.5);ZED=z[max(y.min()-2,0):y.max()+3,max(x.min()-2,0):x.max()+3];FULL=np.clip(ICON+ZED,0,1)
def ink(n): return trim(1-load(B+n+'.png')[...,0])
def soft(m,s):
    if s<.4: return m
    k=int(s*3)+1;g=np.exp(-np.arange(-k,k+1)**2/(2*s*s));g/=g.sum()
    for ax in(0,1): m=np.apply_along_axis(lambda v:np.convolve(np.pad(v,k,mode='edge'),g,'valid'),ax,m)
    return m
def place(shape,mark,x0,y0,x1,y1,turn=0):
    # the mark drawn into this box of a picture of this shape, turned about the box's middle
    H,W=shape[:2];w,h=x1-x0,y1-y0;mh,mw=mark.shape;mark=soft(mark,max(mw/w,mh/h)*.42);cx,cy=(x0+x1)/2,(y0+y1)/2;Y,X=np.mgrid[0:H,0:W]+.5;a=np.radians(turn);X=X-cx;Y=Y-cy
    u=(X*np.cos(a)-Y*np.sin(a))/w*mw+mw/2-.5;v=(X*np.sin(a)+Y*np.cos(a))/h*mh+mh/2-.5;ok=(u>=0)&(v>=0)&(u<mw-1)&(v<mh-1);u=np.clip(u,0,mw-1.001);v=np.clip(v,0,mh-1.001);i,j=u.astype(int),v.astype(int);f,g=u-i,v-j
    return ok*((mark[j,i]*(1-f)+mark[j,i+1]*f)*(1-g)+(mark[j+1,i]*(1-f)+mark[j+1,i+1]*f)*g)
def paint(a,m,c): a[...,:3]=a[...,:3]*(1-m[...,None])+np.array(c)[:3]*m[...,None]
def heal(a,hole,grain=None):
    # fills the hole from its rim inwards, coarse to fine; grain is a place (dx, dy) to take the fine structure from
    y,x=np.where(hole);p=6;y0,y1,x0,x1=max(y.min()-p,0),min(y.max()+p+1,a.shape[0]),max(x.min()-p,0),min(x.max()+p+1,a.shape[1]);s=a[y0:y1,x0:x1,:3].copy();h=hole[y0:y1,x0:x1];s[h]=s[~h].mean(0)
    n=int(max(h.shape)*6)
    for _ in range(n): e=np.pad(s,((1,1),(1,1),(0,0)),mode='edge');t=(e[:-2,1:-1]+e[2:,1:-1]+e[1:-1,:-2]+e[1:-1,2:])/4;s[h]=t[h]
    if grain: t=a[y0+grain[1]:y1+grain[1],x0+grain[0]:x1+grain[0],:3];b=np.stack([soft(t[...,i],5) for i in range(3)],2);s[h]+=(t-b)[h]
    a[y0:y1,x0:x1,:3]=s
def box(a,x0,y0,x1,y1): m=np.zeros(a.shape[:2],bool);m[int(y0):int(y1),int(x0):int(x1)]=True;return m
def grown(m,n):
    for _ in range(n): m=m|np.roll(m,1,0)|np.roll(m,-1,0)|np.roll(m,1,1)|np.roll(m,-1,1)
    return m
def bounds(m): y,x=np.where(m);return x.min(),y.min(),x.max()+1,y.max()+1
def bigger(a,k): return np.repeat(np.repeat(a,k,0),k,1)
BLUE=(.035,.635,.878);BLACK=(.02,.02,.025)
def cut_word(a): # a name standing alone, clear all round
    m=a[...,3]>.4;c=np.median(a[m][:,:3],0);k=place(a.shape,WORD,*bounds(m));a[...,:3]=c;a[...,3]=k
def cut_icon(a):
    m=a[...,3]>.4;c=np.median(a[m][:,:3],0);k=place(a.shape,ICON,*bounds(m));a[...,:3]=c;a[...,3]=k
def halo_icon(a): # the same with its glow
    m=(a[...,3]>.8)&(a[...,2]<.35);b=bounds(m);k=place(a.shape,ICON,*b);full=place(a.shape,FULL,*b);g=np.maximum(np.clip(soft(full,13)*1.7,0,1),full*.93);a[...,:3]=np.array((.10,.27,.80))*(1-k[...,None])+.19*k[...,None];a[...,3]=np.maximum(g,k)
def door(a):
    m=a[...,3]>.4;rows=np.where(m.any(1))[0];gap=rows[np.argmax(np.diff(rows)>2)] if (np.diff(rows)>2).any() else None;c=np.median(a[m][:,:3],0)
    if gap is None: raise Exception('the door sign has no gap')
    up=m.copy();up[gap+1:]=False;dn=m.copy();dn[:gap+1]=False;k=np.maximum(place(a.shape,ICON,*bounds(up)),place(a.shape,WORD,*bounds(dn)));a[...,:3]=c;a[...,3]=k
def neon(a):
    m=(a[...,3]>.8)&(a[...,:3].max(2)<.12);b=bounds(m);k=place(a.shape,WORD,*b);near=np.clip(soft(k,6)*2.8,0,1);far=np.clip(soft(k,12)*1.6,0,1);g=np.maximum(near,far*.8)
    a[...,:3]=(np.array((.06,.55,1))+np.array((.16,.22,0))*near[...,None])*(1-k[...,None])+.004*k[...,None];a[...,3]=np.maximum(g,k)
def on_white(a,part=None): # blue on white
    m=(a[...,2]-a[...,0]>.25)&(box(a,*part) if part else True);b=bounds(m);a[grown(m,4)]=a[b[1]-6 if b[1]>6 else 0,b[0]][None];paint(a,place(a.shape,WORD,*b),BLUE)
def poster(a):
    dark=a[...,:3].max(2)<.45;dark[:, :12]=dark[:, -12:]=False;dark[:10]=dark[-10:]=False;up=dark.copy();up[211:]=False;dn=dark.copy();dn[:211]=False;p,q=bounds(up),bounds(dn);heal(a,grown(dark,4));paint(a,place(a.shape,ICON,*p),(.07,.07,.09));paint(a,place(a.shape,WORD,*q),(.07,.07,.09))
def bag(a):
    p=(137,49,340,252);full=place(a.shape,FULL,*p);Y,X=np.mgrid[0:512,0:512];heal(a,(X-238)**2+(Y-150)**2<105**2);k=place(a.shape,ICON,*p);paint(a,k*.98,BLACK);paint(a,place(a.shape,ZED,*p),(.02,.65,.92))
def cream(a):
    p=(190,140,309,232);c=a[125,250,:3].copy();heal(a,box(a,p[0]-3,p[1]-3,p[2]+4,p[3]+4));paint(a,place(a.shape,ICON,*p),BLUE);t=box(a,121,361,242,389);heal(a,t);paint(a,place(a.shape,ink('title'),127,367,238,383),(.93,.88,.70))
def tray(a):
    w=(a[...,0]>.42)&box(a,115,180,395,325);g=grown(w,9);heal(a,g);p=(132,202,378,298);k=place(a.shape,WORD,*p,turn=11);v=np.clip(soft(k,6)*1.3,0,1);paint(a,v*.65,(.36,.30,1));paint(a,k,(.80,.76,1));heal(a,box(a,128,82,166,98));paint(a,place(a.shape,WORD,131,84,164,96),(.10,.45,.85))
def tube(a):
    p=(119,205,391,438);c=a[300,60,:3].copy();a[box(a,p[0]-8,p[1]-8,p[2]+8,p[3]+8),:3]=c;paint(a,place(a.shape,ICON,*p),(.96,.96,.97));a[box(a,124,630,376,651),:3]=c;paint(a,place(a.shape,ink('made'),132,633,366,648),(.03,.12,.17))
def lid_box(a):
    a=bigger(a,4);r=np.random.default_rng(2);a[...,:3]=np.array((.345,.302,.297))+r.standard_normal((512,512,1))*.008;a[...,3]=1;paint(a,place(a.shape,ICON,48,50,462,470),(0,.635,.875));return a
def carton(icon):
    def f(a):
        if icon: p=(665,688,824,827);Y,X=np.mgrid[0:1024,0:1024];h=((X-744)/87)**2+((Y-758)/77)**2<1;heal(a,h,(-330,0));paint(a,place(a.shape,FULL,*p)*.92,(.09,.55,.72));paint(a,place(a.shape,ZED,*p)*.92,(.93,.93,.92))
        else: h=grown((a[...,2]>a[...,0])&box(a,600,695,905,805),4);heal(a,h,(-330,0));paint(a,place(a.shape,WORD,612,706,892,794)*.94,(.09,.58,.76))
    return f
def small(a): a=bigger(a,4);a[...,:3]=(.07,.59,.81);paint(a,place(a.shape,ICON,9,6,247,250),(1,1,1));return a
def folder(a):
    a[box(a,528,540,592,726),:3]=a[533,560,:3];w=57;h=176;cx,cy=560,632;paint(a,place(a.shape,WORD,cx-h/2,cy-w/2,cx+h/2,cy+w/2,turn=90),BLUE)
def photo(a):
    d=(a[...,:3].max(2)<.42)&box(a,380,95,845,205);heal(a,grown(d,5));k=place(a.shape,WORD,392,96,834,214,turn=-3);paint(a,np.clip(soft(k,5)*.9,0,1)*.6,(.10,.45,.85));paint(a,k,(.06,.07,.13));heal(a,box(a,672,406,731,462));paint(a,place(a.shape,ICON,676,411,727,458),(.03,.05,.09))
def camera(a): a[box(a,79,136,125,152),:3]=(.82,.84,.85);paint(a,place(a.shape,WORD,81,137,123,151),BLUE)
def camera2(a): # these two hang upside down in it
    for p in((0,60,54,96),(238,62,312,92)):
        m=(a[...,2]-a[...,0]>.18)&box(a,*p)
        if m.any(): heal(a,grown(m,2)&box(a,p[0],p[1]-3,p[2]+3,p[3]+3))
    paint(a,place(a.shape,WORD[::-1],246,66,306,87),BLUE)
import sys
ONLY=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
SHOP={'shell_cookies':cut_word,'out_neon':neon,'shell_C-Bite-Logo-Blue':cut_icon,'door_bud':door,'fridge_cj_sprunk_front2':on_white,'shell_cookies2':poster}
for n in('shell','fridge'): SHOP[n+'_c1']=bag;SHOP[n+'_c2']=cream
for n in('plate','plate2','plate3'): SHOP[n+'_cookies_plate']=tray
desk=lambda a:on_white(a,(320,140,850,340))
STORE={'cookies':cut_word,'bud':door,'cj_sprunk_front2':on_white,'cookies2':poster,'C-Bite-Logo-Blue':halo_icon,'cookies_plate':tray,'plate2_cookies_plate':tray,'proll':tube,'prop_meth_boxbottom_dprop_meth_boxbottom_d':lid_box,'table_1_prop_meth_boxbottom_dprop_meth_boxbottom_d':lid_box,
    'Prop_WareHseShelf':carton(True),'prop_warehseshelf':carton(False),'prop_trailer_desktop_01':desk,'char_cookies':small,'km_v_fbideskstuff1':folder,'km_v_fbideskstuff2':folder,'cookies_pic':photo,'prop_lcd1':camera,'prop_lcd2':camera2}
for n in('c1','fridge_c1','shell_c1','table_c1'): STORE[n]=bag
for n in('c2','shell_c2'): STORE[n]=cream
for where,L in(('shop',SHOP),('store',STORE)):
    S=R+f'source/{where}/'
    for n,f in L.items():
        p=S+'tex_before/'+n+'.png'
        if ONLY and n not in ONLY: continue
        if not os.path.exists(p): print('B none',where,n);continue
        try:
            a=load(p);a=(lambda b:a if b is None else b)(f(a));save(S+'tex/'+n+'.png',a);g=GAME+'shop_'+n.lower().replace('-','_')+'.png'
            if where=='shop' and os.path.exists(g): shutil.copy(S+'tex/'+n+'.png',g);print('B game',n)
        except Exception as e: print('B WRONG',where,n,repr(e))
print('B done')
