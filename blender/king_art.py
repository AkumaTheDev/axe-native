# Schizo King's pictures: every old name taken off, our own set in its place; the photos stay as they came.
#   ~/tools/py/bin/python -I king_art.py   -> source/king/new/[<model>__]<picture>.png
import os,math,sys;sys.path.insert(0,'/root/projects/axe-native/blender')
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import king_read as K
O=K.S+'new/';F='/root/projects/axe-native/source/donut/font/';U_='/root/projects/melting-face-promo/promo/assets/unbounded-900.woff2';os.makedirs(O,exist_ok=True)
WHITE,INK,RED,ORANGE,CYAN,BROWN,KRAFT,GOLD,CREAM=(250,250,248),(20,18,20),(214,28,38),(240,140,28),(38,196,226),(74,36,24),(196,160,112),(246,186,40),(246,238,216)
font=lambda s,k='T':ImageFont.truetype(dict(T=F+'TitanOne-Regular.ttf',B=F+'Baloo2.ttf',C=F+'Chango-Regular.ttf',U=U_,L='/usr/share/fonts/liberation/LiberationSans-Bold.ttf')[k],s)
old=lambda n,m='x':Image.open(K.picture(m,n)).convert('RGBA')
def put(n,i,m=None): i.save(O+(m+'__' if m else '')+n+'.png')
def word(t,col=WHITE,k='T',edge=None,fat=.06,size=200):
    f=font(size,k);b=f.getbbox(t);e=int(size*fat) if edge else 0;i=Image.new('RGBA',(b[2]-b[0]+2*e+6,b[3]-b[1]+2*e+6),tuple(edge or col)+(0,));d=ImageDraw.Draw(i);p=(e+3-b[0],e+3-b[1])
    if edge: d.text(p,t,font=f,fill=edge+(255,),stroke_width=e,stroke_fill=edge+(255,))
    d.text(p,t,font=f,fill=col+(255,));return i
def fit(i,w,box,turn=0,full=False,ax=.5,ay=.5):
    """into a box given in shares of the picture; full: stretched to all of it, where the picture is drawn out on its model"""
    if turn: w=w.rotate(turn,Image.BICUBIC,expand=True)
    x0,y0,x1,y1=[v*s for v,s in zip(box,(i.width,i.height)*2)];kx,ky=(x1-x0)/w.width,(y1-y0)/w.height
    if not full: kx=ky=min(kx,ky)
    w=w.resize((max(1,round(w.width*kx)),max(1,round(w.height*ky))),Image.LANCZOS);c=Image.new('RGBA',i.size,(0,0,0,0));c.paste(w,(round(x0+(x1-x0-w.width)*ax),round(y0+(y1-y0-w.height)*ay)));i.alpha_composite(c);return i
def wipe(i,box,way='y',seed=1):
    """what stands in the box goes: from its one edge to the other runs what lies just outside it, with the grain of the rest"""
    a=np.asarray(i).astype('f4').copy();H,W=a.shape[:2];x0,y0,x1,y1=[int(round(v*s)) for v,s in zip(box,(W,H,W,H))]
    if way=='x': a=a.transpose(1,0,2);x0,y0,x1,y1=y0,x0,y1,x1
    g=lambda y:a[max(0,y-3):max(1,min(a.shape[0],y+3)),x0:x1].mean(0);p,q=g(y0-3),g(y1+3)
    if y1+3>=a.shape[0]: q=p
    if y0-3<0: p=q
    ker=np.ones(7)/7;p,q=[np.stack([np.convolve(np.pad(v[:,c],3,'edge'),ker,'valid') for c in range(4)],1) for v in(p,q)];t=np.linspace(0,1,y1-y0)[:,None,None];n=np.random.default_rng(seed).normal(0,2.2,(y1-y0,x1-x0,1));a[y0:y1,x0:x1]=p*(1-t)+q*t;a[y0:y1,x0:x1,:3]+=n
    if way=='x': a=a.transpose(1,0,2)
    return Image.fromarray(a.clip(0,255).astype('uint8'),'RGBA')
def fill(i,box,c): ImageDraw.Draw(i).rectangle([box[0]*i.width,box[1]*i.height,box[2]*i.width,box[3]*i.height],fill=tuple(c)+(255,));return i
def stack(rows,col,k='T',edge=None,gap=.10,W=900):
    L=[word(r,col,k,edge) for r in rows];L=[w.resize((W,round(w.height*W/w.width)),Image.LANCZOS) for w in L];h=sum(w.height for w in L)+int(gap*W*.25)*(len(L)-1);i=Image.new('RGBA',(W,h),(0,0,0,0));y=0
    for w in L: i.alpha_composite(w,(0,y));y+=w.height+int(gap*W*.25)
    return i
def crown(W=600,c=GOLD):
    i=Image.new('RGBA',(W,int(W*.52)),c+(0,));d=ImageDraw.Draw(i);h=i.height
    d.polygon([(W*.06,h*.97),(W*.02,h*.28),(W*.27,h*.60),(W*.5,h*.10),(W*.73,h*.60),(W*.98,h*.28),(W*.94,h*.97)],fill=c+(255,))
    for x,y in((.02,.24),(.5,.08),(.98,.24)): r=W*.045;X=min(max(x*W,r),W-r);d.ellipse((X-r,y*h-r+h*.02,X+r,y*h+r+h*.02),fill=c+(255,))
    return i
def mark(D=1000,a=RED,bun=ORANGE,ring=CYAN,back=None,one=None):
    """our sign: a crowned bun that says our name, in a ring that winds like a spiral"""
    if one: a=bun=ring=one
    i=Image.new('RGBA',(D,D),tuple(a)+(0,));d=ImageDraw.Draw(i)
    if back: d.ellipse((0,0,D-1,D-1),fill=tuple(back)+(255,))
    n=1500
    for s in range(n):      # (the ring: one turn and a half, thinner as it winds in)
        t=s/n;r=D*(.478-.050*t);w=D*.040*(1-.75*t);g=math.radians(62+t*400)
        if 250<(62+t*400)%360<300 and t>.5: continue
        x,y=D/2+r*math.cos(g),D/2+r*math.sin(g);d.ellipse((x-w/2,y-w/2,x+w/2,y+w/2),fill=tuple(ring)+(255,))
    b=Image.new('RGBA',(D,D),tuple(bun)+(0,));e=ImageDraw.Draw(b);e.pieslice((D*.20,D*.17,D*.80,D*.62),180,360,fill=tuple(bun)+(255,));e.rounded_rectangle((D*.22,D*.735,D*.78,D*.86),D*.06,fill=tuple(bun)+(255,))
    if not one:
        for x,y in((.36,.27),(.46,.225),(.57,.235),(.66,.29),(.51,.30),(.41,.32)): e.ellipse((D*x-D*.016,D*y-D*.008,D*x+D*.016,D*y+D*.010),fill=CREAM+(255,))
    i.alpha_composite(b);c=crown(round(D*.25),GOLD if not one else tuple(one));i.alpha_composite(c,(round(D*.375),round(D*.065)))
    w=Image.new('RGBA',(D,D),(0,0,0,0));edge=None if one and not back else tuple(back or WHITE)
    if one and not back:      # (in one colour the bun makes room for the name)
        h=np.asarray(i).copy();h[round(D*.375):round(D*.725),round(D*.13):round(D*.87),3]=0;i=Image.fromarray(h)
    fit(w,word('SCHIZO',a,edge=edge),(.10,.375,.90,.575));fit(w,word('KING',a,edge=edge),(.20,.545,.80,.755));i.alpha_composite(w.rotate(6,Image.BICUBIC,center=(D/2,D*.56)));return i
M=mark(back=WHITE);ONE=lambda c:mark(one=c)
def on(i,box,m=None,turn=0): return fit(i,m or M,box,turn)
def drink(t,c,D=300): i=Image.new('RGBA',(D,D),(0,0,0,0));d=ImageDraw.Draw(i);d.ellipse((0,0,D-1,D-1),fill=(225,225,228,255));d.ellipse((D*.05,)*2+(D*.95,)*2,fill=c+(255,));return fit(i,word(t,WHITE),(.10,.30,.90,.70),8)
DR=[('HODL',(20,120,60)),('PUMP',(240,120,20)),('MOON',(40,110,210)),('ZERO',INK),('FUD',(150,152,158)),('GM',RED)]
if __name__=='__main__':
    # ---- the sign itself
    for n,g in(('logo',(232,232,232)),('burger_king_logo',WHITE)): i=Image.new('RGBA',(1024,1024),g+(255,));put(n,on(i,(.02,.02,.98,.98),mark(back=g)))
    i=Image.new('RGBA',(1024,1024),(60,8,12,255));put('d',on(i,(.06,.06,.94,.94),mark(a=(255,70,60),bun=(255,190,90),ring=(70,220,255),back=(40,6,10))))
    for m,left in(('bs_cj_bs_door_l',True),('bs_cj_bs_door_r',False)):
        t='cj_bs_glasscj_bs_glass_a';i=old(t,m);b=(.44,.20,1,.77) if left else (0,.20,.56,.77);i=wipe(i,b).resize((512,1024),Image.LANCZOS);w=M.resize((560,560),Image.LANCZOS);i.alpha_composite(w.crop((0,0,280,560)),(232,216)) if left else i.alpha_composite(w.crop((280,0,560,560)),(0,216));put(t,i,m)
    # ---- signs of the rooms: on nothing, or on a board of one colour
    def ink(i): a=np.asarray(i);k=a[...,3]>60;y,x=np.where(k);H,W=k.shape;return (x.min()/W,y.min()/H,(x.max()+1)/W,(y.max()+1)/H),tuple(int(v) for v in np.median(a[k][:,:3],0))
    for m,t,make in(('burgerking_freshgrilled_art','ap1_01_hangre_dr2',lambda c:stack(['THE SCHIZO','100% PURE BEEF','FRESHLY','FLAME GRILLED','FOR THE','TRENCHES'],c)),('burgerking_sign_wallref','ap1_01_hangre_dr2',lambda c:ONE(c)),('brand_decal','prop_kerry_d',lambda c:ONE(c)),
                    ('burgerking_sign_counter','prop_kerry_d',lambda c:stack(['HOME OF','THE SCHIZO'],c)),('burgerking_since_1954','prop_kerry_d',lambda c:word('SINCE 2024',c))):
        i=old(t,m);b,c=ink(i);print('sign',m,i.size,[round(v,2) for v in b],c);put(t,fit(Image.new('RGBA',i.size,c+(0,)),make(c),b,full=m.endswith('1954')),m)
    i=old('ap1_01_hangre_dr2','burgerking_sign1');a=np.asarray(i).astype(int);k=(a[...,:3].min(2)>150)&(a[...,3]>60);y,x=np.where(k);b=(x.min()/i.width,y.min()/i.height,(x.max()+1)/i.width,(y.max()+1)/i.height);g=tuple(int(v) for v in np.median(a[(a[...,3]>60)&~k][:,:3],0));print('board',b,g);e=(max(0,b[0]-.01),b[1]-.005,min(1,b[2]+.01),min(1,b[3]+.005))
    put('ap1_01_hangre_dr2',fit(fill(i,e,g),word('HOME OF THE SCHIZO',WHITE),b,full=True),'burgerking_sign1')
    i=wipe(old('prop_kerry_d','bgking_block_wallart'),(.02,.13,.78,.64));i=i.resize((1024,512),Image.LANCZOS);fit(i,word('HOME OF THE',BROWN),(.10,.16,.70,.34));fit(i,word('SCHIZO',RED),(.06,.36,.74,.64));put('prop_kerry_d',i,'bgking_block_wallart')
    i=old('prop_kerry_d','burgerking_sign_visacards');i=i.resize((1024,512),Image.LANCZOS);fill(i,(.15,.325,.36,.42),WHITE);fit(i,word('GM, SCHIZO',RED),(.153,.335,.35,.41),ax=0);put('prop_kerry_d',on(i,(.125,.69,.285,.99)),'burgerking_sign_visacards')
    # ---- paper and cups
    i=wipe(old('prop_food_bsbag_01'),(.09,.265,.485,.60)).resize((1024,1024),Image.LANCZOS);put('prop_food_bsbag_01',fit(on(i,(.13,.25,.45,.55),ONE((150,40,34))),word('EAT. SLEEP. HODL.',(150,40,34)),(.12,.56,.46,.60)))
    i=wipe(old('prop_bs_coffee_01'),(.26,.42,.77,.72)).resize((1024,1024),Image.LANCZOS);fit(i,crown(c=ORANGE),(.36,.43,.67,.58));put('prop_bs_coffee_01',fit(i,word('SCHIZO CAFÉ',(70,62,62)),(.24,.60,.79,.72)))
    i=old('prop_bs_cup_01').resize((1024,512),Image.LANCZOS);[fill(i,b,(248,246,246)) for b in((.115,.08,.63,.90),(.0,.58,.09,.84),(.70,.16,.95,.55))];fit(i,stack(['SCHIZO','KING'],RED),(.14,.10,.44,.90),90);on(i,(.47,.52,.61,.86),drink(*DR[5]));on(i,(.74,.18,.90,.52),drink(*DR[5]));put('prop_bs_cup_01',i)
    i=old('prop_ff_bs_burger').resize((512,1024),Image.LANCZOS);i=wipe(i,(.27,.685,.90,.765));fit(i,word('SCHIZO KING',BROWN,edge=CREAM),(.30,.69,.88,.755));fill(i,(.22,.12,.80,.143),RED);put('prop_ff_bs_burger',fit(i,word('GM, SCHIZO',WHITE),(.24,.122,.78,.142)))
    i=old('bm_burgershot_box').resize((512,512),Image.LANCZOS);i=wipe(i,(.06,.30,.96,.54));put('bm_burgershot_box',fit(i,word('SCHIZO KING',BROWN,edge=CREAM),(.10,.32,.92,.52)))
    i=wipe(old('cj_napkin1'),(.01,.345,.97,.505),'y').resize((1024,1024),Image.LANCZOS);put('cj_napkin1',fit(i,word('THE SCHIZO',(96,36,24)),(.04,.36,.94,.50)))
    i=old('ng_proc_paper_burger01a','paper_burger01a').resize((1024,1024),Image.LANCZOS);[(wipe_:=wipe(i,b,'x'),i.paste(wipe_),fit(i,word('SCHIZO',(110,62,40)),(b[0]+.02,b[1]+.03,b[2]-.02,b[3]-.03),t)) for b,t in(((.02,.34,.145,.66),90),((.81,.32,.955,.68),-90))];put('ng_proc_paper_burger01a',on(i,(.36,.34,.64,.62),mark(one=BROWN,back=(214,172,112))),'paper_burger01a')
    i=old('color').resize((2048,512),Image.LANCZOS);put('color',on(i,(.495,.60,.585,.97)))
    i=old('prop_food_bs').resize((1024,1024),Image.LANCZOS);i=wipe(i,(.03,.10,.21,.25));on(i,(.05,.105,.19,.245),ONE((150,40,34)))
    for x in(.525,.855): on(i,(x,.115,x+.095,.21),mark(one=(70,40,30),back=(236,232,228)))
    fill(i,(.501,.252,.731,.498),(70,222,200));fit(i,stack(['SCHIZO','BURGER'],INK),(.52,.27,.71,.40));on(i,(.565,.405,.665,.495))
    for y in(.215,.425): on(i,(.862,y,.948,y+.13),turn=-90)
    d=ImageDraw.Draw(i);W=1024;d.polygon([(.703*W,.552*W),(W,.552*W),(W,.72*W),(.703*W,.83*W)],fill=RED+(255,));d.polygon([(.703*W,.83*W),(W,.72*W),(W,W),(.703*W,W)],fill=(206,194,182,255));on(i,(.74,.57,.96,.76));fit(i,stack(['SCHIZO','KING'],BROWN),(.74,.83,.97,.98));put('prop_food_bs',i)
    # ---- the machines
    i=old('bm_fastfood_soda').resize((1024,1024),Image.LANCZOS)
    for k,x in enumerate((.085,.236,.393,.540,.685)): fill(i,(x-.066,.285,x+.066,.42),(34,34,36));on(i,(x-.056,.295,x+.056,.408),drink(*DR[k]))
    i=wipe(i,(.585,.045,.72,.165),'x');fit(i,word('SCHIZO CAFÉ',(60,60,64)),(.595,.08,.71,.13));on(i,(.845,.01,.955,.115));put('bm_fastfood_soda',i)
    i=old('bm_juicemachine').resize((1024,1024),Image.LANCZOS)
    for k,(x,y) in enumerate(((.07,.30),(.182,.30),(.07,.435),(.182,.435))): on(i,(x-.058,y-.058,x+.058,y+.058),drink(*DR[k]))
    fill(i,(.515,.49,.858,.72),(8,96,44));put('bm_juicemachine',fit(i,stack(['MOON','JUICE'],WHITE,edge=(4,60,28)),(.54,.505,.83,.705),8))
    i=old('bm_juicelabels').resize((1024,1024),Image.LANCZOS);on(i,(.02,.01,.235,.20));on(i,(.05,.525,.30,.725));fill(i,(.47,.115,.69,.243),(236,236,238));fit(i,word('PUMP',RED),(.49,.13,.67,.205));fill(i,(.035,.30,.215,.385),(236,236,238));fit(i,word('BLOCK',(30,70,150)),(.04,.31,.175,.375));put('bm_juicelabels',i)
    # ---- boards and posters
    i=old('cj_bs_pos1').resize((1024,2048),Image.LANCZOS);C=(250,244,232);D_=(92,38,24)
    for b,t in(((.036,.070,.232,.0965),['THE SCHIZO']),((.382,.0635,.575,.0965),['DOUBLE','SCHIZO']),((.722,.068,.925,.093),['XXL SCHIZO']),((.376,.199,.502,.2235),['BIG APE']),((.733,.5345,.850,.568),['CHICKEN','BIG APE'])):
        fill(i,b,C);h=(b[3]-b[1])/len(t);[fit(i,word(q,D_),(b[0]+.004,b[1]+h*j+.001,b[2],b[1]+h*(j+1)-.001),ax=0) for j,q in enumerate(t)]
    put('cj_bs_pos1',i)
    i=wipe(old('cj_bs_pos2'),(.36,.355,.63,.398),'x').resize((1024,2048),Image.LANCZOS);put('cj_bs_pos2',fit(i,word('SCHIZO',(110,40,28)),(.38,.357,.61,.396)))
    i=old('cj_bs_pos3').resize((1024,2048),Image.LANCZOS);put('cj_bs_pos3',on(i,(.045,.60,.305,.765)))
    i=old('cj_bs_pos4').resize((1024,2048),Image.LANCZOS)
    for b,t in(((.135,.150,.322,.305),['SCHIZO JR','MEAL']),((.475,.150,.660,.305),['SCHIZO','MEAL']),((.812,.125,.995,.335),['DOUBLE','SCHIZO','MEAL'])): a=np.asarray(i);g=tuple(int(v) for v in np.median(a[int((b[3]+.006)*2048):int((b[3]+.02)*2048),int(b[0]*1024):int(b[2]*1024),:3].reshape(-1,3),0));fill(i,b,g);fit(i,stack(t,WHITE),(b[0]+.008,b[1],b[2]-.008,b[1]+.11),ay=.2)
    put('cj_bs_pos4',i)
    i=wipe(old('burger_post_d'),(.10,.805,.90,.975),'x').resize((1024,2048),Image.LANCZOS);put('burger_post_d',fit(i,stack(['THE','SCHIZO'],(104,44,28)),(.14,.81,.86,.965)))
    i=wipe(old('burger_post_e'),(.83,.01,.985,.135),'x').resize((1024,2048),Image.LANCZOS);put('burger_post_e',on(i,(.80,.015,.985,.125)))
    i=old('capolavoro_movie_billboard_1024x512')
    for b in((.22,.02,.78,.275),(.02,.30,.26,.645),(.68,.27,.99,.67)):
        i=wipe(i,b);m=Image.new('L',i.size,0);ImageDraw.Draw(m).rectangle([b[0]*1024,b[1]*512,b[2]*1024,b[3]*512],fill=255);i=Image.composite(i.filter(ImageFilter.GaussianBlur(20)),i,m.filter(ImageFilter.GaussianBlur(3)))
    i=wipe(i,(.02,.655,.36,.83),'x').resize((2048,1024),Image.LANCZOS);on(i,(.25,.02,.37,.27));fit(i,word('SCHIZO BITES',WHITE),(.39,.05,.76,.20));fit(i,word('THEY TALK BACK',CREAM),(.44,.205,.71,.265));fit(i,stack(['IT IS NOT FDA APPROVED.','NEITHER ARE WE.'],WHITE),(.03,.67,.34,.81));put('capolavoro_movie_billboard_1024x512',i)
    i=old('ah_metroscroll2');a=np.asarray(i);g=tuple(int(v) for v in np.median(a[int(.41*2048):int(.425*2048),100:300,:3].reshape(-1,3),0));fill(i,(.17,.373,.83,.421),g);fit(i,word('SCHIZO',WHITE),(.20,.376,.80,.418));on(i,(.42,.428,.58,.492));on(i,(.82,.918,.985,.997));put('ah_metroscroll2',i)
    i=old('gz_v_gc_compscrn01').resize((1024,1024),Image.LANCZOS);fill(i,(.01,.015,.128,.162),WHITE);on(i,(.012,.018,.128,.155));[(fill(i,(.846,y,.93,y+.017),WHITE),fit(i,word('SCHIZO',(30,80,160)),(.85,y+.002,.91,y+.015),ax=0)) for y in(.163,.2)];put('gz_v_gc_compscrn01',i)
    i=old('ab_burger_redwood_sign').resize((1024,256),Image.LANCZOS);i=wipe(i,(.09,.24,.91,.70));put('ab_burger_redwood_sign',fit(i,word('GM, SCHIZO',WHITE),(.15,.22,.85,.74)))
    t='ab_burger_win2ab_burger_win2';i=old(t);a=np.asarray(i).astype(int);e=a[2:6].reshape(-1,4);j=Image.new('RGBA',(1024,256),tuple(int(v) for v in np.median(e,0)));c=np.median(a[40:90,40:480].reshape(-1,4),0);print('pane',np.median(e,0),c);w=word('SCHIZO KING',tuple(int(v) for v in c[:3]));put(t,fit(j,w,(.05,.14,.95,.86)))
    i=old('gz_bs_rules_128').resize((512,512),Image.LANCZOS);[(fill(i,b,g),fit(i,word('Schizo King',(40,30,30),'B'),b)) for b,g in(((.05,.86,.46,.98),(232,228,214)),((.54,.86,.96,.98),(150,140,40)),((.56,.365,.97,.455),(130,30,30)))];put('gz_bs_rules_128',i)
    L=sorted(os.listdir(O));C=300;W=8;im=Image.new('RGB',(W*C,(len(L)+W-1)//W*(C+14)),(60,60,84));d=ImageDraw.Draw(im)
    for k,f in enumerate(L): q=Image.open(O+f);q.thumbnail((C-4,C-4));x,y=k%W*C,k//W*(C+14);im.paste(q,(x,y),q);d.text((x+2,y+C),f[-46:-4],fill=(255,255,255))
    im.save(K.S+'art.jpg',quality=88);print(len(L),'pictures')
