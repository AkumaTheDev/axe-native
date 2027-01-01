# The motorway's signs on one sheet: white Transport Medium on blue, route numbers in the Motorway alphabet, after the Traffic Signs Manual, chapter 7,
# and photos of the M1 near junctions 9 and 12; the lit faces of the lane signals, the camera sign and the countdown markers.
#   python3 msigns.py <fonts folder> <out.jpg> <out.json>     (the letters: Crown copyright, Open Government Licence v1.0)
import io,json,math,sys
from PIL import Image,ImageDraw,ImageFont
D,OUT,LIST=sys.argv[1:4];K=.25;SS=3;k=K*SS;BLUE=(0,82,160);WHITE=(242,243,240);BLACK=(14,14,15);GREY=(146,158,152)
def face(path,mm,what='x'):
    b=open(path,'rb').read();f=ImageFont.truetype(io.BytesIO(b),500);q=f.getbbox(what);return ImageFont.truetype(io.BytesIO(b),round(500*mm*k/(q[3]-q[1])))
T=D+'/transportmedium/Transport Medium.ttf';W_=D+'/motorwaypermanent/Motorway Permanent.ttf'
TX=face(T,300);HX=TX.getbbox('H');CAP=(HX[3]-HX[1])/k;TS=face(T,190);MW=face(W_,CAP*1.5,'M')
S=Image.new('RGB',(2048,2048),GREY);at=[0,0,0];R={}
def put(n,im,w,h):
    im=im.resize((round(w*K),round(h*K)),Image.LANCZOS)
    if at[0]+im.width+8>2048: at[0]=0;at[1]+=at[2]+8;at[2]=0
    x,y=at[0]+4,at[1]+4
    # its own edge goes on a little past it, so that nothing of its neighbour shows from afar
    S.paste(im.resize((im.width+8,im.height+8)),(x-4,y-4));S.paste(im,(x,y));at[0]+=im.width+8;at[2]=max(at[2],im.height)
    assert y+im.height<2044,n
    R[n]=[round(v,5) for v in(x/2048,1-(y+im.height)/2048,(x+im.width)/2048,1-y/2048)]+[round(w/1000,3),round(h/1000,3)]
def panel(w,h,bg=BLUE,edge=45,rad=110,ink=WHITE):
    im=Image.new('RGB',(round(w*k),round(h*k)),bg);d=ImageDraw.Draw(im);d.rectangle((0,0,im.width,im.height),fill=GREY)
    d.rounded_rectangle((0,0,im.width-1,im.height-1),rad*k,fill=ink);d.rounded_rectangle((edge*k,edge*k,im.width-1-edge*k,im.height-1-edge*k),(rad-edge)*k,fill=bg);return im,d
def arrow(d,cx,cy,size,deg,ink=WHITE):
    # the arrow of the manual: a shaft and a broad head with cut barbs, its point up, turned by deg
    a=size/2;p=[(0,-a),(a*.62,-a*.18),(a*.62,a*.22),(a*.17,-a*.20),(a*.17,a),(-a*.17,a),(-a*.17,-a*.20),(-a*.62,a*.22),(-a*.62,-a*.18)];t=math.radians(deg)
    d.polygon([((cx+x*math.cos(t)-y*math.sin(t))*k,(cy+x*math.sin(t)+y*math.cos(t))*k) for x,y in p],fill=ink)
def write(d,x,mid,t,f,ref,ink=WHITE): b=f.getbbox(ref);d.text((x*k,mid*k-(b[1]+b[3])/2),t,font=f,fill=ink);return x+f.getlength(t)/k
H=CAP+430
def ahead(n,text):
    w=150+TX.getlength(text)/k+210+MW.getlength('M1')/k+170+330+130;im,d=panel(w,H);x=write(d,150,H/2,text,TX,'H');x=write(d,x+210,H/2,'M1',MW,'M');arrow(d,x+170+165,H/2,CAP*1.45,0);put(n,im,w,H)
def leave(n,text):
    w=130+460+120+TX.getlength(text)/k+150;im,d=panel(w,H);arrow(d,130+230,H/2,CAP*1.45,-45);write(d,130+460+120,H/2,text,TX,'H');put(n,im,w,H)
ahead('north','The NORTH, Luton');ahead('south','London, Watford');leave('exit0','Eli Ben Sasson Way');leave('exit1','Zabubus Row')
# the junction's number, white on black
for j in range(6):
    t=str(7+j);w=340+TX.getlength(t)/k*.9;im,d=panel(w,560,BLACK,26,50);write(d,(w-TX.getlength(t)/k)/2,280,t,TX,'H');put('j%d'%j,im,w,560)
def lit(n,num):
    # a lane signal at work: white lamps for the number, a ring of red ones round it, on a grid of 64 by 64
    N=64;g=Image.new('L',(N*8,N*8),0);d=ImageDraw.Draw(g);r=Image.new('L',g.size,0);e=ImageDraw.Draw(r);c=N*4
    if num:
        e.ellipse((c-29*8,c-29*8,c+29*8,c+29*8),fill=255);e.ellipse((c-24*8,c-24*8,c+24*8,c+24*8),fill=0)
        b=open(D+'/transportheavy/Transport Heavy.ttf','rb').read();f=ImageFont.truetype(io.BytesIO(b),250);q=f.getbbox(num);d.text((c-(q[0]+q[2])/2,c-(q[1]+q[3])/2),num,font=f,fill=255)
    g=g.resize((N,N),Image.BOX);r=r.resize((N,N),Image.BOX);s=12;im=Image.new('RGB',(N*s,N*s),(7,7,8));d=ImageDraw.Draw(im)
    for y in range(N):
        for x in range(N):
            a,b=g.getpixel((x,y))>110,r.getpixel((x,y))>110;col=(255,250,235) if a else (255,22,10) if b else (19,19,20);o=1.2 if a or b else 3.4
            d.ellipse((x*s+o,y*s+o,x*s+s-o,y*s+s-o),fill=col)
    put(n,im,1160,1160)
lit('lit60','60');lit('lit40','40');lit('dark','')
# the camera: black on white
im,d=panel(900,760,WHITE,24,60,BLACK);u=lambda *v:[q*k for q in v]
d.rounded_rectangle(u(150,230,520,570),30*k,fill=BLACK);d.ellipse(u(205,270,365,430),fill=WHITE);d.ellipse(u(240,305,330,395),fill=BLACK);d.rectangle(u(215,465,460,525),fill=WHITE)
d.rectangle(u(520,330,600,470),fill=BLACK);d.polygon(u(600,330,740,230,740,570,600,470),fill=BLACK);put('camera',im,900,760)
# the countdown to the exit: a bar for every hundred yards
for n in(1,2,3):
    im,d=panel(820,1350,BLUE,30,60)
    for i in range(n): y=1040-i*330;d.polygon(u(130,y,690,y-250,690,y-90,130,y+160),fill=WHITE)
    put('count%d'%n,im,820,1350)
# where the motorway begins, and where it ends
def start(n,end):
    im,d=panel(1300,1500,BLUE,40,90)
    for g in(-1,1): d.polygon(u(650+g*330,1290,650+g*205,1290,650+g*95,620,650+g*140,620),fill=WHITE)
    d.rectangle(u(300,520,1000,620),fill=WHITE)
    for x in(330,920): d.rectangle(u(x,620,x+50,760),fill=WHITE)
    if end: d.polygon(u(140,1330,1060,120,1170,200,250,1410),fill=(196,20,24))
    put(n,im,1300,1500)
start('start',0);start('end',1)
S.paste(GREY,(1900,1900,2048,2048));R['grey']=[.95,.02,.98,.05,1,1]
S.save(OUT,quality=94);json.dump(R,open(LIST,'w'));print(at,{n:v[4:] for n,v in R.items()})
