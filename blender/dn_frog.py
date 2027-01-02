# The frog with his donut, for the wall of Dippin' Donuts: drawn here, in flat colours with thick lines.   ~/tools/py/bin/python -I dn_frog.py -> source/donut/new/frog.png
import sys;sys.path.insert(0,'/root/projects/axe-native/blender')
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from dn_art import donut,O,PINK,WHITE
K=3;N=1024*K;INK=(22,34,20);SKIN,DARK,LIGHT=(98,160,72),(70,124,52),(132,190,96);LIP,LIPD=(178,92,66),(140,62,46);BLUE,BLUED=(46,84,190),(30,58,146)
I=Image.new('RGBA',(N,N),(0,0,0,0));D=ImageDraw.Draw(I)
def curve(P,shut=True,n=24):
    P=np.array(P,float)*K;m=len(P);o=[]
    for i in range(m if shut else m-1):
        a,b,c,d=(P[(i+j)%m] if shut else P[min(max(i+j,0),m-1)] for j in(-1,0,1,2));t=np.linspace(0,1,n,False)[:,None];o.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t**2+(3*b-a-3*c+d)*t**3))
    if not shut: o.append(P[-1:])
    return [tuple(v) for v in np.concatenate(o)]
def line(P,w=11,col=INK,shut=False):
    p=curve(P,shut) if len(P)>2 else [tuple(np.array(v)*K) for v in P];w=w*K
    if shut: p=p+p[:2]
    D.line(p,fill=col+(255,),width=w,joint='curve')
    for q in p[::3]+[p[-1]]: D.ellipse((q[0]-w/2,q[1]-w/2,q[0]+w/2,q[1]+w/2),fill=col+(255,))
def shape(P,col,w=11): D.polygon(curve(P),fill=col+(255,)); w and line(P,w,shut=True)
def inside(P,Q,col):
    """Q painted, but only within P"""
    a=Image.new('L',(N,N),0);ImageDraw.Draw(a).polygon(curve(P),fill=255);b=Image.new('L',(N,N),0);ImageDraw.Draw(b).polygon(curve(Q),fill=255);I.paste(Image.new('RGBA',(N,N),col+(255,)),(0,0),Image.fromarray(np.minimum(np.asarray(a),np.asarray(b))))
body=[(120,1060),(140,900),(215,800),(340,745),(520,740),(680,760),(790,835),(840,940),(855,1060)];shape(body,BLUE);inside(body,[(100,1080),(130,880),(215,790),(300,780),(235,880),(215,1080)],BLUED);line([(300,770),(400,815),(540,828),(690,785)],9)
head=[(196,560),(190,440),(232,318),(316,226),(420,186),(520,196),(578,222),(640,196),(730,190),(812,236),(846,318),(852,410),(884,500),(884,610),(828,712),(700,782),(520,800),(350,776),(238,690)];shape(head,SKIN)
inside(head,[(180,600),(176,420),(226,300),(262,300),(236,430),(246,580),(330,712),(470,776),(560,812),(330,800),(220,700)],DARK);inside(head,[(330,262),(400,214),(500,212),(540,236),(440,238),(350,290)],LIGHT)
# the eyes, half shut
for x0,x1,y0,y1,px in((392,618,262,418,540),(640,842,258,408,770)):
    c=((x0+x1)/2,(y0+y1)/2);r=((x1-x0)/2,(y1-y0)/2);e=[(c[0]+r[0]*np.cos(a),c[1]+r[1]*np.sin(a)) for a in np.linspace(0,2*np.pi,14,False)];shape([(c[0]+(x-c[0])*1.13,c[1]+(y-c[1])*1.2) for x,y in e],SKIN,10);shape(e,(250,250,246),9)
    p=Image.new('L',(N,N),0);ImageDraw.Draw(p).polygon(curve(e),fill=255);q=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(q);R=47;y=c[1]+16;d.ellipse([v*K for v in(px-R,y-R,px+R,y+R)],fill=(14,16,14,255));d.ellipse([v*K for v in(px-26,y-30,px-2,y-6)],fill=WHITE+(255,));d.ellipse([v*K for v in(px+10,y+10,px+24,y+24)],fill=WHITE+(255,))
    d.rectangle([v*K for v in(x0-30,y0-30,x1+30,c[1]-26)],fill=SKIN+(255,));I.paste(q,(0,0),Image.fromarray(np.minimum(np.asarray(p),np.asarray(q.getchannel('A')))));line([(x0+6,c[1]-22),(c[0],c[1]-31),(x1-6,c[1]-22)],12);line(e,9,shut=True)
line([(372,214),(470,206),(560,246)],9);line([(660,226),(740,208),(820,250)],9);line([(420,452),(510,466),(600,440)],7,DARK);line([(668,436),(750,452),(826,426)],7,DARK);line([(624,470),(636,482)],9);line([(672,468),(662,482)],9)
# the lips, wide and pleased, open round the donut
lips=[(286,560),(336,548),(470,556),(600,536),(720,528),(826,540),(880,572),(872,626),(800,668),(660,694),(500,690),(370,650),(298,604)];shape(lips,LIP);inside(lips,[(300,606),(420,640),(560,656),(720,646),(872,606),(890,660),(700,712),(480,704),(340,650)],LIPD);line([(262,536),(288,570),(330,584),(440,604),(580,612),(720,600),(864,580)],12)
# the donut, a bite gone, and his hand on it
dn=donut(330*K,PINK,11);a=np.asarray(dn).copy();y,x=np.mgrid[0:dn.height,0:dn.width]/K
bite=np.zeros(x.shape,bool)
for cx,cy,r in((36,60,52),(86,24,46),(14,118,42)): bite|=(x-cx)**2+(y-cy)**2<r*r
edge=np.zeros(x.shape,bool)
for cx,cy,r in((36,60,60),(86,24,54),(14,118,50)): edge|=(x-cx)**2+(y-cy)**2<r*r
a[edge&(a[:,:,3]>0),:3]=(247,206,140);a[bite,3]=0;dn=Image.fromarray(a);o=dn.getchannel('A')
for _ in range(5): o=o.filter(ImageFilter.MaxFilter(7))
pos=(640*K,560*K);ink=Image.new('RGBA',dn.size,INK+(255,));I.paste(ink,pos,o);I.alpha_composite(dn,pos)
arm=[(1000,1060),(985,960),(950,880),(890,850),(820,870),(800,940),(830,1060)];shape(arm,BLUE);hand=[(806,900),(790,830),(830,790),(900,786),(960,816),(976,880),(940,920),(860,930)];shape(hand,SKIN)
for f in([(812,838),(770,806),(742,770),(756,742),(794,752),(846,796)],[(856,806),(828,762),(822,714),(850,700),(880,724),(902,790)],[(904,800),(902,752),(916,706),(946,706),(958,744),(950,812)]): shape(f,SKIN)
inside(hand,[(820,880),(800,836),(840,806),(900,800),(950,828),(962,876),(930,904)],SKIN);line([(838,842),(866,862)],7,DARK);line([(890,828),(908,850)],7,DARK)
for cx,cy,r in((606,586,8),(628,722,7),(600,748,5),(664,706,5)): D.ellipse([v*K for v in(cx-r,cy-r,cx+r,cy+r)],fill=(226,150,70,255),outline=INK+(255,),width=3*K)
m=I.getchannel('A')
for _ in range(6): m=m.filter(ImageFilter.MaxFilter(9))
w=Image.new('RGBA',(N,N),WHITE+(0,));w.putalpha(m);w.alpha_composite(I);w.resize((1024,1024),Image.LANCZOS).save(O+'frog.png');print('P frog')
