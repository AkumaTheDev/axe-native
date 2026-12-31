# The road signs, drawn after the Traffic Signs Regulations 2016 (Open Government Licence): sixteen on one sheet.   python3 -I signs.py
import math,sys
from PIL import Image,ImageDraw
N=256;K=4;M=N*K;RED=(196,18,34);BLK=(16,16,18);WHT=(240,240,236);GREY=(118,122,124);YEL=(247,190,0)
S=Image.new('RGB',(N*4,N*4),GREY)
def put(k,im): S.paste(im.resize((N,N),Image.LANCZOS),(k%4*N,k//4*N))
def new(bg): im=Image.new('RGB',(M,M),bg);return im,ImageDraw.Draw(im)
# the letters of the plates are the same family of shapes; the figures of the limits are drawn round and heavy
def digit(d,c,x,y,w,h,s,f=BLK):
    def arc(b,a0,a1): d.arc(b,a0,a1,fill=f,width=int(s))
    if c=='0': d.ellipse((x,y,x+w,y+h),fill=f);d.ellipse((x+s,y+s*.95,x+w-s,y+h-s*.95),fill=WHT)
    if c=='3':
        r=w/2;arc((x,y,x+w,y+h*.54),200,450);arc((x-w*.02,y+h*.46-s*.45,x+w*1.02,y+h),-90,160)
    if c=='4': d.polygon([(x+w*.55,y),(x+w*.55+s,y),(x+s*1.05,y+h*.62),(x-s*.05,y+h*.62)],fill=f);d.rectangle((x-s*.05,y+h*.60,x+w*1.02,y+h*.60+s*.9),fill=f);d.rectangle((x+w*.55,y+h*.0,x+w*.55+s,y+h),fill=f)
def limit(k,t):
    im,d=new(RED);d.ellipse((0,0,M-1,M-1),fill=RED);q=M*.115;d.ellipse((q,q,M-q,M-q),fill=WHT);w,h,s=M*.255,M*.40,M*.072
    digit(d,t[0],M*.5-w-M*.022,M*.3,w,h,s);digit(d,t[1],M*.5+M*.022,M*.3,w,h,s);put(k,im)
limit(0,'30');limit(1,'40')
im,d=new(WHT);d.ellipse((0,0,M-1,M-1),fill=BLK);d.ellipse((M*.012,M*.012,M*.988,M*.988),fill=WHT);a=math.radians(45);u=(math.cos(a),math.sin(a));r=M*.7;t=M*.085
c=(M/2,M/2);d.polygon([(c[0]-u[0]*r+u[1]*t,c[1]+u[1]*r+u[0]*t),(c[0]+u[0]*r+u[1]*t,c[1]-u[1]*r+u[0]*t),(c[0]+u[0]*r-u[1]*t,c[1]-u[1]*r-u[0]*t),(c[0]-u[0]*r-u[1]*t,c[1]+u[1]*r-u[0]*t)],fill=BLK);put(2,im)
# the board on the island: white arrows to the left on black
im,d=new(BLK);
for i in range(3):
    x=M*(.05+i*.30);p=M*.15;w=M*.15;d.polygon([(x+p,M*.06),(x+p+w,M*.06),(x+w,M*.5),(x+p+w,M*.94),(x+p,M*.94),(x,M*.5)],fill=WHT)
put(3,im)
def tri(flip=False,inner=WHT):
    im,d=new(RED);q=.145
    P=lambda g:[(M/2+math.sin(math.radians(i*120))*M/2*g*1.0,M/2-(math.cos(math.radians(i*120))*g-.27)*M/2) for i in range(3)]
    p=P(.985-.115)
    if flip: p=[(M-x,M-y) for x,y in p]
    d.polygon(p,fill=inner);d.line(p+p[:2],fill=inner,width=int(M*.05),joint='curve');return im,d
# roundabout: three arrows one after the other, clockwise
im,d=tri();cx,cy,R=M*.5,M*.655,M*.115
for i in range(3):
    a0=-90+i*120+18;d.arc((cx-R,cy-R,cx+R,cy+R),a0,a0+62,fill=BLK,width=int(M*.042));e=math.radians(a0+62);rr=R-M*.021;x,y=cx+math.cos(e)*rr,cy+math.sin(e)*rr;tx,ty=-math.sin(e),math.cos(e);nx,ny=math.cos(e),math.sin(e);h=M*.052
    d.polygon([(x+nx*h,y+ny*h),(x-nx*h,y-ny*h),(x+tx*h*1.7,y+ty*h*1.7)],fill=BLK)
put(4,im)
im,d=tri(True)
# GIVE WAY, in strokes
G={'G':[[(1,.2),(.8,0),(.2,0),(0,.2),(0,.8),(.2,1),(.8,1),(1,.8),(1,.55),(.6,.55)]],'I':[[(.5,0),(.5,1)]],'V':[[(0,0),(.5,1),(1,0)]],'E':[[(1,0),(0,0),(0,1),(1,1)],[(0,.5),(.85,.5)]],'W':[[(0,0),(.25,1),(.5,.25),(.75,1),(1,0)]],'A':[[(0,1),(.5,0),(1,1)],[(.2,.66),(.8,.66)]],'Y':[[(0,0),(.5,.5),(1,0)],[(.5,.5),(.5,1)]]}
def word(t,x,y,w,h,gap,s):
    for c in t:
        q=w*(.3 if c=='I' else 1.25 if c=='W' else 1)
        for l in G[c]:
            pts=[(x+px*q,y+py*h) for px,py in l];d.line(pts,fill=BLK,width=int(s),joint='curve')
            for px,py in pts: d.ellipse((px-s/2,py-s/2,px+s/2,py+s/2),fill=BLK)
        x+=q+gap
    return x
word('GIVE',M*.318,M*.265,M*.082,M*.105,M*.036,M*.024);word('WAY',M*.372,M*.435,M*.072,M*.092,M*.030,M*.021);put(5,im)
def bend(k,s):
    im,d=tri();w=int(M*.062);X=lambda v:M*(.5+s*v);p=[(X(-.045),M*.82),(X(-.045),M*.66)]
    for i in range(10): a=math.radians(i*90/9*.78);p.append((X(-.045+.15*(1-math.cos(a))),M*(.66-.15*math.sin(a))))
    d.line(p,fill=BLK,width=w,joint='curve');x,y=p[-1];b=math.radians(20);tx,ty=s*math.cos(b),-math.sin(b);nx,ny=-ty,tx;h=M*.072
    d.polygon([(x+nx*h,y+ny*h),(x-nx*h,y-ny*h),(x+tx*h*1.5,y+ty*h*1.5)],fill=BLK);put(k,im)
bend(6,-1);bend(7,1)
S.save('/root/projects/axe-native/unity/Assets/Game/Textures/signs_diff.jpg',quality=95)
