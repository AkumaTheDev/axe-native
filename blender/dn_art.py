# Dippin' Donuts' pictures: the old brand taken off the owner's pictures and the new one set in its place.
#   ~/tools/py/bin/python -I dn_art.py   -> source/donut/new/*.png (the rest stays as it came, in source/donut/tex)
import os,math,random
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageChops
S='/root/projects/axe-native/source/donut/';T=S+'tex/';O=S+'new/';os.makedirs(O,exist_ok=True)
ORANGE,PINK,BROWN,WHITE,DOUGH=(255,110,12),(240,20,140),(84,44,20),(255,255,255),(226,150,70)
def font(s):
    f=ImageFont.truetype(S+'font/Baloo2.ttf',s);f.set_variation_by_axes([800]);return f
def word(t,high,fat=.045):
    """a word as a mask, its letters grown a little so that they are round and fat"""
    f=font(400);w=int(400*fat);b=f.getbbox(t,stroke_width=w);m=Image.new('L',(b[2]-b[0]+8,b[3]-b[1]+8),0);ImageDraw.Draw(m).text((4-b[0],4-b[1]),t,font=f,fill=255,stroke_width=w,stroke_fill=255);return m.resize((max(1,round(m.width*high/m.height)),high),Image.LANCZOS)
def name(high,mark=PINK,col=ORANGE):
    """DIPPIN' with its apostrophe in pink, on nothing"""
    a=word("DIPPIN'",high);h=Image.new('RGBA',a.size,col+(0,));h.putalpha(a);b=word('DIPPIN',high);x=np.asarray(a).max(0)>40
    # the apostrophe: what comes after the last gap between letters, or else the last tenth
    n=a.width;cut=round(n*.915);t=np.asarray(h).copy();m=np.asarray(a);low=np.nonzero(m[int(high*.62):].max(0)>40)[0].max();t[:,low+1:,:3]=mark;up=m[:int(high*.5)];t[:int(high*.5),low-2:,:3]=mark;return Image.fromarray(t)
def tint(m,c): i=Image.new('RGBA',m.size,c+(0,));i.putalpha(m);return i
def donut(n,top=PINK,seed=1,ring=True,crumbs=True):
    """a donut from above, n wide: dough, dripping icing, sprinkles"""
    k=4;N=n*k if n<600 else n*2;r=random.Random(seed);i=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(i);c=N/2;R=N*.47
    d.ellipse((c-R,c-R,c+R,c+R),fill=DOUGH+(255,),outline=BROWN+(255,),width=max(1,int(N*.022)));ph=[r.random()*6.3 for _ in range(4)]
    edge=lambda a:R*(.83+.045*math.sin(5*a+ph[0])+.035*math.sin(8*a+ph[1])+.02*math.sin(13*a+ph[2]));p=[(c+edge(a)*math.cos(a),c+edge(a)*math.sin(a)) for a in np.linspace(0,2*math.pi,240,False)];d.polygon(p,fill=top+(255,))
    for a in np.linspace(3.5,4.9,40): x,y=c+R*.66*math.cos(a),c+R*.66*math.sin(a);q=N*.016;d.ellipse((x-q,y-q,x+q,y+q),fill=tuple(int(v+(255-v)*.55) for v in top)+(255,))
    if crumbs:
        for _ in range(46):
            a=r.random()*6.283;s=R*(.42+.34*r.random());x,y=c+s*math.cos(a),c+s*math.sin(a);b=r.random()*3.14;l=N*.022;d.line((x-l*math.cos(b),y-l*math.sin(b),x+l*math.cos(b),y+l*math.sin(b)),fill=r.choice((WHITE,(255,214,40),(60,190,255),(120,220,90),ORANGE))+(255,),width=max(1,int(N*.016)))
    h=R*.31;d.ellipse((c-h*1.12,c-h*1.12,c+h*1.12,c+h*1.12),fill=DOUGH+(255,));d.ellipse((c-h,c-h,c+h,c+h),fill=(0,0,0,0),outline=BROWN+(255,),width=max(1,int(N*.018)));return i.resize((n,n),Image.LANCZOS)
def dip(n):
    """the sign: a donut going down into a cup of coffee, on a square half orange and half pink"""
    N=n*2;i=Image.new('RGBA',(N,N),(0,0,0,0));m=Image.new('L',(N,N),0);ImageDraw.Draw(m).rounded_rectangle((N*.08,N*.16,N*.92,N*.97),N*.12,fill=255);h=Image.new('RGBA',(N,N),ORANGE+(255,));ImageDraw.Draw(h).rectangle((N*.5,0,N,N),fill=PINK+(255,));i.paste(h,(0,0),m);w=int(N*.020)
    dn=donut(int(N*.54),PINK if n else PINK,3).rotate(-14,Image.BICUBIC);white=dn.getchannel('A').filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MaxFilter(9));x,y=int(N*.23),int(N*.02);i.paste(tint(white,WHITE),(x,y),white);i.alpha_composite(dn,(x,y))
    d=ImageDraw.Draw(i);top=N*.45;d.polygon([(N*.20,top),(N*.80,top),(N*.72,N*.93),(N*.28,N*.93)],fill=WHITE+(255,));d.line([(N*.20,top),(N*.28,N*.93),(N*.72,N*.93),(N*.80,top)],fill=BROWN+(255,),width=w,joint='curve')
    e=(N*.175,top-N*.045,N*.825,top+N*.06);half=Image.new('RGBA',(N,N),(0,0,0,0));q=ImageDraw.Draw(half);q.ellipse(e,fill=WHITE+(255,),outline=BROWN+(255,),width=w);q.ellipse((e[0]+w*1.8,e[1]+w*1.3,e[2]-w*1.8,e[3]-w*1.3),fill=(118,66,32,255));keep=Image.new('L',(N,N),0);ImageDraw.Draw(keep).rectangle((0,top+N*.012,N,N),fill=255);full=half.getchannel('A')
    # the far rim lies behind the donut, the near one before it
    j=i.copy();j.alpha_composite(half);body=ImageChops.multiply(full,ImageChops.lighter(keep,ImageChops.invert(Image.new('L',(N,N),255))));back=Image.new('L',(N,N),0);back.paste(dn.getchannel('A').point(lambda v:255 if v>90 else 0),(x,y));show=ImageChops.subtract(full,ImageChops.multiply(back,ImageChops.invert(keep)));i.paste(j,(0,0),show)
    s=donut(int(N*.24),PINK,5,crumbs=False);i.alpha_composite(s,(int(N*.38),int(N*.60)));return i.resize((n,n),Image.LANCZOS)
def sign(W,H):
    """the whole sign: the cup, and the name in two lines on white"""
    i=Image.new('RGBA',(W,H),(0,0,0,0));c=dip(int(H*.96));a=name(int(H*.47));b=tint(word('DONUTS',int(H*.43)),PINK);x=int(H*.94);room=W-x-int(W*.03);k=min(1,room/max(a.width,b.width));a=a.resize((int(a.width*k),int(a.height*k)),Image.LANCZOS);b=b.resize((a.width,int(b.height*k*1.0)),Image.LANCZOS);y=(H-a.height-b.height-int(H*.02))//2
    i.alpha_composite(c,(0,int(H*.02)));i.alpha_composite(a,(x,y+int(H*.02)));i.alpha_composite(b,(x,y+a.height+int(H*.04)));m=i.getchannel('A')
    for _ in range(max(1,round(H*.022/3))): m=m.filter(ImageFilter.MaxFilter(7))
    o=tint(m.filter(ImageFilter.GaussianBlur(1)),WHITE);o.alpha_composite(i);return o
def big(n,k=2):
    i=Image.open(T+n+'.png').convert('RGBA');return i.resize((i.width*k,i.height*k),Image.LANCZOS)
def cover(i,box,col=None):
    """box in the old picture's points; painted in its own ground, or in col"""
    k=i.width/W0;b=[round(v*k) for v in box];a=np.asarray(i)[b[1]:b[3],b[0]:b[2],:3].reshape(-1,3);c=col or tuple(int(v) for v in np.median(a[a.sum(1)>=np.percentile(a.sum(1),70)],0));ImageDraw.Draw(i).rectangle(b,fill=c+(255,));return b
def fit(i,w,box,turn=0):
    w=w.rotate(turn,Image.BICUBIC,expand=True) if turn else w;k=min((box[2]-box[0])/w.width,(box[3]-box[1])/w.height);w=w.resize((max(1,int(w.width*k)),max(1,int(w.height*k))),Image.LANCZOS);i.alpha_composite(w,(box[0]+(box[2]-box[0]-w.width)//2,box[1]+(box[3]-box[1]-w.height)//2))
def put(n,i): i.save(O+n+'.png');print('P',n,i.size,flush=True)
def line(i,box,t,col=(38,32,34),wide=False):
    b=cover(i,box);f=ImageFont.truetype('/usr/share/fonts/liberation/LiberationSans-Regular.ttf',int((b[3]-b[1])*.86));m=Image.new('RGBA',(900,80),(0,0,0,0));d=ImageDraw.Draw(m);d.text((2,2),t,font=f,fill=col+(255,));m=m.crop(m.getbbox());m=m.resize((int(m.width*.80),m.height),Image.LANCZOS);i.alpha_composite(m,(b[0]+2,b[1]+max(0,(b[3]-b[1]-m.height)//2)))
if __name__=='__main__':
    full=sign(2048,1024);put('graffitiskate39',full)
    cup=Image.new('RGBA',(1024,512),(0,0,0,0));fit(cup,name(300),(190,190,840,320));put('graffitiskate43pinkcup',cup)
    # the wall behind the counter: the old letters become rings, as faint as they were
    g=Image.open(T+'dd6.png').convert('RGB');ground=g.getpixel((500,500));w=Image.new('RGBA',(1024,1024),ground+(255,))
    for k,(x,y,c) in enumerate(((30,30,ORANGE),(290,30,PINK),(30,400,PINK),(290,400,ORANGE),(560,210,ORANGE),(780,420,PINK),(560,640,PINK),(150,760,ORANGE),(800,60,PINK))):
        m=Image.new('L',(1024,1024),0);d=ImageDraw.Draw(m);d.ellipse((x,y,x+230,y+230),fill=90 if k<4 else 40);d.ellipse((x+78,y+78,x+152,y+152),fill=0);w.paste(Image.new('RGBA',w.size,c+(255,)),(0,0),m)
    put('dd6',w)
    W0=512;i=big('444donutmenu2l')
    line(i,(177,150,266,162),'Dippin Original Coffee');line(i,(177,190,229,201),'Dippaccino');line(i,(177,201,227,212),'Dippalatte')
    for p,t,c in((((9,212),(97,207),(97,240),(9,246)),7,PINK),(((86,366),(194,366),(182,418),(95,418)),8,None),(((58,393),(84,396),(83,410),(60,409)),8,(96,20,50))):
        # (on the cups only between their sides)
        q=[(x*2,y*2) for x,y in p];b=[min(v[0] for v in q),min(v[1] for v in q),max(v[0] for v in q),max(v[1] for v in q)];a_=np.asarray(i)[b[1]+16:b[3]-16,b[0]+16:b[2]-16,:3].reshape(-1,3);g_=c or (247,246,244);z_=Image.new('L',i.size,0);ImageDraw.Draw(z_).polygon(q,fill=255);i.paste(Image.new('RGBA',i.size,g_+(255,)),(0,0),z_.filter(ImageFilter.GaussianBlur(2)));fit(i,full,[b[0]+10,b[1]+4,b[2]-10,b[3]-4],t)
    put('444donutmenu2l',i)
    W0=256;i=big('donutmenu2l');q=cover(i,(74,463,182,487),WHITE);fit(i,name(200),(q[0],q[1],q[0]+140,q[3]));fit(i,tint(word('GO2s',200),BROWN),(q[0]+146,q[1]+4,q[2],q[3]-4));put('donutmenu2l',i)
    # a site's faint mark across the sandwiches
    i=big('donutmenul');a=np.asarray(i).copy();z=a[:,:,:3].astype(int);flat=(z.max(2)-z.min(2)<14)&(z.min(2)>205);zone=np.zeros(flat.shape,bool);zone[610:960,560:990]=True;a[flat&zone,:3]=(250,250,250);put('donutmenul',Image.fromarray(a))
    W0=1024;i=big('kt12_new_tpge_c_d');q=cover(i,(524,516,1010,584),PINK);fit(i,full,(q[0]+300,q[1]+4,q[2]-300,q[3]-4));q=cover(i,(866,604,994,640),(250,214,226));fit(i,name(200),q);line(i,(704,739,764,750),'Dippin Coffee',(60,20,40));cover(i,(909,780,929,811),(232,226,222));put('kt12_new_tpge_c_d',i)
