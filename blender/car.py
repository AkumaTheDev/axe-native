# The car, from what source/car/read.py took out of the user's file: its parts, each with four coarser and finer versions, in one file the
# editor makes meshes from (Editor/Cars.cs), and its pictures on two sheets. The four rings give way to the four shapes of the buttons, lit.
#   python3 -I car.py      -> source/car/out/{car.bytes,car_wide.png,car_fine.png,car_bump.png}
import numpy as np,json,struct,os,sys
from PIL import Image,ImageDraw
S='/root/projects/axe-native/source/car/';O=S+'out/';os.makedirs(O,exist_ok=True)
z=np.load(S+'car.npz');I=json.load(open(S+'car.json'));B=I['lo']['bones'];names=[b[0] for b in B];sh=I['lo']['shaders']
def tex(n): return Image.open(S+f'tex/{n}.png').convert('RGBA')
NEON=[(0,228,135),(255,55,55),(0,180,255),(247,131,201)] # triangle, circle, cross, square: the order they stand in on the car

# ---- what each surface is made of
spec={'rs5_spec_paint':(.86,0),'rs5_spec_gloss':(.88,0),'rs5_spec_metal':(.78,1),'rs5_spec_rim':(.74,.85),'rs5_spec_plastic':(.42,0),'rs5_spec_matte':(.22,0),'rs5_spec_tyre':(.16,0),'vc_int_leather_s':(.38,0),'vc_int_plastic_s':(.3,0),'vc_int_suede_s':(.08,0),'vc_int_carpet_n':(.05,0),'vc_int_carpet_k':(.05,0)}
FINE=['rs5_interior_r','rs5_int_icon_r','rs5_screen','rs5_badge_r','rs5_engine','rs5_engine_lbl','rs5_wheelsrc','rs5_tyre','rs5_int_tint']
CUT={'rs5_badge_r','rs5_calbadge','rs5_engine_lbl','rs5_int_icon_r','rs5_grille1','rs5_grille6','rs5_grille9'}
LED={'rs5_led_b':(.25,.55,1),'rs5_led_w':(1,.97,.92),'rs5_led_v':(.75,.7,1),'rs5_led_r':(1,.03,.02),'rs5_led_a':(1,.42,.02)}
FLAT={}
for f in os.listdir(S+'tex'):
    a=np.asarray(tex(f[:-4])).reshape(-1,4).astype(float)
    if a.std(0).max()<4: FLAT[f[:-4]]=a.mean(0)/255
wide=['white'];fine=list(FINE);bump=['flat']
def slot(l,n):
    if n not in l: l.append(n)
    return l.index(n)
lin=lambda c:float(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4)
M=[] # tint rgb, metal | layer, bump layer, smooth, glow | kind
kinds={'solid':0,'paint':1,'cut':2,'glass':3,'lamp':4}
def material(s):
    t=s['tex'][0];n=next((x for x in s['tex'] if x.endswith('_n') and 'plate' not in x),None);sm,me=(spec.get(s['tex'][-1],(.4,0)));tint=(1,1,1);kind='solid';glow=0;isfine=0
    if t in ('vehicle_generic_glasswindows2','rs5_lens_dark','rs5_roofglass'):
        kind='glass';layer=0;tint={'vehicle_generic_glasswindows2':(.02,.025,.03),'rs5_lens_dark':(.05,.004,.004),'rs5_roofglass':(.004,.004,.005)}[t];me={'vehicle_generic_glasswindows2':.32,'rs5_lens_dark':.45,'rs5_roofglass':.9}[t];sm=.96
    elif t in LED: kind='lamp';layer=slot(wide,'rs5_led_w');tint=LED[t];glow=1;sm=.6
    elif t=='rs5_seat_led': kind='lamp';layer=slot(wide,t);glow=1
    elif t=='vehicle_generic_smallspecmap': kind='paint';layer=0;sm,me=(.86,.0) if s['tex'][-1]=='rs5_spec_paint' else (.7,.8)
    elif t=='vehicle_genericmud_car': layer=slot(wide,'plate01');sm=.4
    elif t in FLAT: layer=0;tint=tuple(lin(c) for c in FLAT[t][:3])
    elif t in FINE: isfine=1;layer=fine.index(t);kind='cut' if t in CUT else 'solid'
    else: layer=slot(wide,t);kind='cut' if t in CUT else 'solid'
    if t=='rs5_screen': kind='lamp';glow=.8;sm=.9
    b=0 if n in (None,'rs5_flat_n') else slot(bump,n)
    if t=='vehicle_generic_smallspecmap' and s['tex'][-1]!='rs5_spec_paint': kind='solid';tint=(.05,.052,.055)
    return dict(t=t,kind=kind,fine=isfine,row=[*tint,me,layer,b,sm,glow])
mats=[material(s) for s in sh]

# ---- the parts. a lamp's group: which switch lights it
def root(i):
    while B[i][1]>0: i=B[i][1]
    return i
def world(i):
    p=np.zeros(3)
    while i>=0: p+=B[i][2];i=B[i][1]
    return p
GROUP={'headlight':1,'taillight':2,'brakelight':3,'indicator_l':4,'indicator_r':5,'reversinglight':6}
MOVES=['door_dside_f','door_dside_r','door_pside_f','door_pside_r','bonnet','boot','steeringwheel']
def part(i):
    n=names[root(i)];return n if n in MOVES else 'body'
def group(i,m):
    for k,v in GROUP.items():
        if names[i].startswith(k): return v
    return 7 if mats[m]['t'] in('rs5_screen','rs5_seat_led') or mats[m]['kind']=='lamp' else 0
# the pieces of a mesh that hang together
def pieces(f,v):
    k,ix=np.unique(np.round(v,4),axis=0,return_inverse=True);ix=ix.reshape(-1);p=np.arange(len(k));g=ix[f]
    while True:
        m=np.minimum(np.minimum(p[g[:,0]],p[g[:,1]]),p[g[:,2]]);q=p.copy()
        for c in range(3): np.minimum.at(q,g[:,c],m)
        q=q[q]
        if (q==p).all(): return p[g[:,0]]
        p=q
# the driver's seat is a thing of its own: it goes lower for him (source/car/sit.py has the same rule)
def seat(f,v,tb,t):
    if t in ('rs5_metal','rs5_satin','rs5_grille6','rs5_int_icon_r','rs5_cloth','vc_int_carpet_k'): return np.zeros(len(f),bool)
    p=pieces(f,v);u,ix=np.unique(p,return_inverse=True);w=v[f];lo=np.full((len(u),3),9.);hi=-lo
    for c in range(3): np.minimum.at(lo[:,c],ix,w[:,:,c].min(1));np.maximum.at(hi[:,c],ix,w[:,:,c].max(1))
    ok=(lo[:,0]>-.655)&(hi[:,0]<-.10)&(lo[:,1]>-.50)&(hi[:,1]<.345)&(lo[:,2]>-.13)&(hi[:,2]<.845);return ok[ix]&(tb==names.index('chassis'))
LOD=['lo_high','lo_med','lo_low','lo_vlow'];parts={};rings=[]
def add(name,lod,m,v,n,uv,ao,grp,f):
    parts.setdefault(name,{}).setdefault(lod,{}).setdefault(('glass' if mats[m]['kind']=='glass' else ('fine' if mats[m]['fine'] else 'wide')+('holes' if mats[m]['kind']=='cut' else '')),[]).append((m,v,n,uv,ao,grp,f))
for L,lod in enumerate(LOD):
    for i in range(90):
        k=f'{lod}_{i}'
        if k+'_f' not in z: continue
        m=int(z[k+'_s'][0]);f=z[k+'_f'].astype(int);v=z[k+'_pos'].astype('f8');w=z[k+'_bw'];b=z[k+'_ids'][z[k+'_bi'][np.arange(len(w)),w.argmax(1)]];tb=b[f[:,0]]
        # one of the three looks its trim can have: forged carbon, as it comes
        keep=np.array([not names[q].startswith('extra') for q in tb])
        # its own number plate gives way to a British one (Plate.cs)
        if mats[m]['t']=='vehicle_genericmud_car': print('plate gone',lod,{names[root(q)] for q in tb});keep[:]=False
        # and what that was held by, a black frame on the boot, goes with it: ours lies on the paint
        if mats[m]['t']=='rs5_satin':
            c=v[f];keep&=~((np.abs(c[:,:,0]).max(1)<.156)&(c[:,:,1].max(1)<-2.325)&(c[:,:,2].min(1)>.255)&(c[:,:,2].max(1)<.412))
        if mats[m]['t']=='rs5_badge_r':
            # no maker's letters, on the boot or in the grille
            c=v[f];g=c.mean(1);on=(g[:,1]<-2.3)&(g[:,0]<-.42)&(g[:,0]>-.6)&(g[:,2]>.285)&(g[:,2]<.335);old=(g[:,1]>2.35)&(g[:,0]>.36)&(g[:,0]<.436)&(g[:,2]>.10)&(g[:,2]<.14)
            keep&=~(on|old)
            p=pieces(f,v)
            for q in np.unique(p):
                a=v[f[p==q]].reshape(-1,3);lo,hi=a.min(0),a.max(0)
                # wide, low, in the middle of the front or the back
                if abs(lo[0]+hi[0])<.02 and .15<hi[0]-lo[0]<.3 and hi[2]-lo[2]<.12 and (lo[1]>2.2 or hi[1]<-2.2):
                    keep&=p!=q
                    if L==0: rings.append((lo,hi,names[tb[p==q][0]]));print('rings gone at',lo.round(3),hi.round(3),names[tb[p==q][0]])
        st=seat(f,v,tb,mats[m]['t'])
        for q,sits in [(q,y) for q in np.unique(tb[keep]) for y in (False,True)]:
            g=f[keep&(tb==q)&(st==sits)]
            if not len(g): continue
            u,ix=np.unique(g,return_inverse=True)
            pn='seat' if sits else part(q);o=world(names.index('seat_dside_f' if sits else pn)) if pn!='body' else 0
            add(pn,L,m,v[u]-o,z[k+'_nor'][u][:,:3].astype('f8'),z[k+'_uv0'][u].astype('f4'),z[k+'_col0'][u][:,0]/255,group(q,m),ix.reshape(-1,3))
    wl=lod.replace('_','_wheel')
    for i in range(20):
        k=f'{wl}_{i}'
        if k+'_f' not in z: continue
        add('wheel',L,int(z[k+'_s'][0]),z[k+'_pos'].astype('f8'),z[k+'_nor'][:,:3].astype('f8'),z[k+'_uv0'].astype('f4'),z[k+'_col0'][:,0]/255,0,z[k+'_f'].astype(int))

# ---- the four shapes: a bright core in its own colour with a dark rim, standing where the rings stood
shape_m=[]
for c in NEON: shape_m.append(len(mats));mats.append(dict(t='shape',kind='lamp',fine=0,row=[*(lin(x/255) for x in c),0,0,0,.8,1]))
rim=len(mats);mats.append(dict(t='rim',kind='solid',fine=0,row=[.02,.02,.022,.6,0,0,.85,0]))
def tube(path,closed,r,h):
    """a bar with a rounded top along a flat path -> points (x,y,up), faces"""
    P=np.array(path);n=len(P);prof=[(-r,0),(-r,h*.55),(-r*.62,h*.9),(0,h),(r*.62,h*.9),(r,h*.55),(r,0)];V=[];F=[]
    for i in range(n):
        a=P[i-1] if closed or i else P[i];b=P[(i+1)%n] if closed or i<n-1 else P[i]
        d1=(P[i]-a);d2=(b-P[i]);d1=d1/max(np.linalg.norm(d1),1e-9);d2=d2/max(np.linalg.norm(d2),1e-9)
        if not closed and i==0: d1=d2
        if not closed and i==n-1: d2=d1
        t=d1+d2;t/=max(np.linalg.norm(t),1e-9);s=np.array([t[1],-t[0]]);k=1/max(.5,abs(s@np.array([d1[1],-d1[0]])))
        for x,y in prof: V.append([*(P[i]+s*x*k),y])
    m=len(prof)
    for i in range(n if closed else n-1):
        j=(i+1)%n
        for q in range(m-1): F+=[[i*m+q,j*m+q,j*m+q+1],[i*m+q,j*m+q+1,i*m+q+1]]
    if not closed:
        for e in (0,n-1):
            c=[e*m+q for q in range(m)]
            for q in range(1,m-1): F.append([c[0],c[q],c[q+1]] if e==0 else [c[0],c[q+1],c[q]])
    return np.array(V),np.array(F)
def outline(k,R):
    if k==0: return [(np.array([[np.cos(a)*R*1.12,np.sin(a)*R*1.12-R*.16] for a in np.radians([90,210,330])]),True)]
    if k==1: return [(np.array([[np.cos(a)*R,np.sin(a)*R] for a in np.linspace(0,2*np.pi,28,endpoint=False)]),True)]
    if k==2: q=R*.80;return [(np.array([[-q,-q],[q,q]]),False),(np.array([[-q,q],[q,-q]]),False)]
    q=R*.86;return [(np.array([[-q,-q],[-q,q],[q,q],[q,-q]]),True)]
def shapes(name,lod,mid,right,up,out,span,flip=False):
    """a row of the four, span wide"""
    R=span/8*.80
    for k in range(4):
        x=(k-1.5)*span/4
        for path,closed in outline(k,R):
            if lod==2 and k==1: path=path[::2]
            for r,h,m in ((R*.24,span*.018,rim),(R*.145,span*.03,shape_m[k])):
                V,F=tube(path,closed,r,h);W=mid+right*(V[:,:1]+x)+up*V[:,1:2]+out*V[:,2:]
                n=np.cross(W[F[:,1]]-W[F[:,0]],W[F[:,2]]-W[F[:,0]]);
                if (n@out).sum()<0: F=F[:,::-1];n=-n
                N=np.zeros_like(W)
                for c in range(3): np.add.at(N,F[:,c],n)
                N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
                add(name,lod,m,W,N,np.zeros((len(W),2),'f4')+.5,np.ones(len(W)),7,F)
X,Y,Z=np.eye(3)
for lo,hi,bone in rings:
    c=(lo+hi)/2;front=c[1]>0
    if not front: continue
    pn=part(names.index(bone));o=world(names.index(pn)) if pn!='body' else 0;y=np.array([0,1,0]) if front else np.array([0,-1,0])
    for L in range(3): shapes(pn,L,np.array([0,(lo[1] if front else hi[1]),c[2]])-o,-X if front else X,Z,y,(hi[0]-lo[0])*1.08)

# ---- and on what is printed: painted into the pictures, in the same row
def draw(im,box,bg=None,keepalpha=True):
    x0,y0,x1,y1=[int(v*s) for v,s in zip(box,(im.width,im.height,im.width,im.height))];w,h=x1-x0,y1-y0;k=4;t=Image.new('RGBA',(w*k,h*k),bg or (0,0,0,0));d=ImageDraw.Draw(t);c=min(w/4,h)*k
    for i,col in enumerate(NEON):
        mx,my,R=(w*k)*(i+.5)/4,h*k/2,c*.36;lw=max(2,int(c*.13))
        if i==0: p=[(mx+np.cos(a)*R*1.12,my-np.sin(a)*R*1.12+R*.16) for a in np.radians([90,210,330])];d.line(p+p[:2],fill=col+(255,),width=lw,joint='curve')
        elif i==1: d.ellipse((mx-R,my-R,mx+R,my+R),outline=col+(255,),width=lw)
        elif i==2: q=R*.8;d.line((mx-q,my-q,mx+q,my+q),fill=col+(255,),width=lw);d.line((mx-q,my+q,mx+q,my-q),fill=col+(255,),width=lw)
        else: q=R*.86;p=[(mx-q,my-q),(mx+q,my-q),(mx+q,my+q),(mx-q,my+q)];d.line(p+p[:2],fill=col+(255,),width=lw,joint='curve')
    im.paste(t.resize((w,h),Image.LANCZOS),(x0,y0))
# the maker's letters are taken out of every picture they are in (its bumps too): boxes, and what goes there
CLEAR=(0,0,0,0)
_in=[(.004,.318,.397,.473),(.352,.405,.56,.553),(.5,.425,.778,.545),(.004,.512,.133,.562)]
WIPE={'rs5_badge_r':([(0,0,1,.30),(.57,.31,1,.47),(0,.54,.65,.935),(.62,.64,.79,.935),(0,.93,.55,.99),(.80,.5,1,.985)],CLEAR),
    'rs5_int_icon_r':(_in,CLEAR),'rs5_interior_r':(_in,(20,20,20,255)),'rs5_interior_n':(_in,(128,128,255,255)),
    'rs5_screen':([(.225,.255,.262,.277),(.515,.455,.805,.687),(.008,.66,.131,.705),(.405,.955,.458,.992)],None),
    'rs5_wheelsrc':([(.012,.02,.147,.41)],None),'rs5_tyre':([(.012,.02,.147,.41)],None),'rs5_int_tint':(_in,None),
    'rs5_wheel_n':([(.012,.02,.147,.41),(0,.85,.385,1)],(128,128,255,255)),'rs5_engine_n':([(.31,.215,1,.46)],(128,128,255,255))}
def wipe(n,im):
    for b in WIPE.get(n,([],))[0]:
        x0,y0,x1,y1=[int(v*s) for v,s in zip(b,(im.width,im.height)*2)];c=WIPE[n][1]
        im.paste(c or im.getpixel((x0,y0)),(x0,y0,x1,y1))
    return im
def pic(n,size):
    if n=='white': return Image.new('RGBA',(size,size),(255,)*4)
    if n=='flat': return Image.new('RGBA',(size,size),(128,128,255,255))
    im=wipe(n,tex(n)) if n!='plate01' else Image.new('RGBA',(512,256),(235,235,232,255))
    if n=='plate01': d=ImageDraw.Draw(im);d.rectangle((0,0,511,255),outline=(20,20,20,255),width=8);draw(im,(.12,.2,.88,.8),(235,235,232,255))
    if n=='rs5_wheelsrc' or n=='rs5_tyre': draw(im,(0,.86,.385,1),(38,38,38,255))
    if n=='rs5_screen': draw(im,(.14,.51,.36,.62),(38,48,110,255))
    if n=='rs5_engine_lbl' or n=='rs5_engine': draw(im,(.31,.215,1,.45),(0,0,0,0 if n.endswith('lbl') else 255))
    if n=='rs5_badge_r':
        draw(im,(.01,.315,.53,.51))
    if n=='rs5_calbadge':
        im=Image.new('RGBA',(256,64),(0,0,0,0));draw(im,(0,0,1,1))
    return im.resize((size,size),Image.LANCZOS)
def sheet(l,size,out):
    c=int(np.ceil(np.sqrt(len(l))));s=Image.new('RGBA',(c*size,c*size),(0,0,0,255))
    for i,n in enumerate(l): s.paste(pic(n,size),(i%c*size,i//c*size))
    s.save(O+out);return c
grid=[sheet(wide,512,'car_wide.png'),sheet(fine,1024,'car_fine.png'),sheet(bump,512,'car_bump.png')]

# ---- out: x right, y up, z ahead, as Unity has it
out=bytearray();head=dict(mats=[m['row'] for m in mats],kind=[kinds[m['kind']] for m in mats],grid=grid,layers=[len(wide),len(fine),len(bump)],bones={n:[float(world(i)[0]),float(world(i)[2]),float(world(i)[1])] for i,n in enumerate(names)},parts=[])
tot=[0]*4;done=[]
for n,lods in parts.items():
    for L,subs in lods.items():
        for sub,l in subs.items():
            V=[];F=[];o=0
            for m,v,nn,uv,ao,g,f in l:
                a=np.zeros((len(v),12),'<f4');a[:,0:3]=v[:,[0,2,1]];a[:,3:6]=nn[:,[0,2,1]];a[:,6]=uv[:,0];a[:,7]=1-uv[:,1];a[:,8]=m;a[:,9]=g;a[:,10]=ao;V.append(a);F.append(f[:,::-1]+o if np.linalg.det(np.eye(3)[[0,2,1]])>0 else f[:,[0,2,1]]+o);o+=len(v)
            done.append((n,L,sub,np.concatenate(V),np.concatenate(F).astype('<i4')))
# how much of the sky each corner may mirror: next to nothing on the thin rims of the panels and in the gaps between them (rims.py)
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));import rims
for L in range(4):
    for alone in (True,False):
        l=[d for d in done if d[1]==L and (d[0]=='wheel')==alone]
        if not l: continue
        at=lambda n:np.array(head['bones'].get('seat_dside_f' if n=='seat' else n,(0,0,0)))
        P=np.concatenate([d[3][:,:3].astype(float)+at(d[0]) for d in l]);N=np.concatenate([d[3][:,3:6].astype(float) for d in l]);first=np.r_[0,np.cumsum([len(d[3]) for d in l])]
        F=np.concatenate([d[4]+o for d,o in zip(l,first)]);who=sorted({d[0] for d in l});own=np.concatenate([np.full(len(d[3]),who.index(d[0])) for d in l])
        w=rims.mirrors(P,N,F,own,.004 if L<2 else .006)
        for d,o in zip(l,first): d[3][:,11]=w[o:o+len(d[3])]
for n,L,sub,V,F in done:
    tot[L]+=len(F);head['parts'].append(dict(name=n,lod=L,sub=sub,verts=len(V),faces=len(F),at=len(out)));out+=V.tobytes()+F.tobytes()
h=json.dumps(head).encode();h+=b' '*(-len(h)%4);open(O+'car.bytes','wb').write(struct.pack('<4sI',b'CAR1',len(h))+h+out)
print('triangles',tot,'bytes',len(out),'wide',wide,'bump',bump);print({(p['name'],p['sub']):p['faces'] for p in head['parts'] if p['lod']==0})
