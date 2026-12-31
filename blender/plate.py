# The letters of British number plates, drawn after the measures of the law: 79 mm high, 50 wide, strokes of 14 mm (The Road Vehicles
# (Display of Registration Marks) Regulations 2001, schedule 3).   python3 -I plate.py  -> unity/Assets/Game/Resources/plate.bytes: 36 letters, 150 x 237 each, 3 points to the mm,
# and the small mark of the British Standard every plate carries, 150 x 18
import numpy as np,sys
from PIL import Image,ImageDraw,ImageFont
W,H,S=50,79,14;K=8;O='/root/projects/axe-native/unity/Assets/Game/Resources/plate.bytes'
def glyph(c):
    im=Image.new('L',(W*K,H*K),0);d=ImageDraw.Draw(im);d._image=im
    box=lambda x0,y0,x1,y1,f=255:d.rectangle((x0*K,y0*K,x1*K-1,y1*K-1),fill=f)
    poly=lambda p,f=255:d.polygon([(x*K,y*K) for x,y in p],fill=f)
    def ring(x0,y0,x1,y1,r,s=S,sx=None):
        """a rounded frame: strokes s thick"""
        sx=sx or s
        d.rounded_rectangle((x0*K,y0*K,x1*K-1,y1*K-1),radius=r*K,fill=255)
        q=max(r-s,2.5);d.rounded_rectangle(((x0+sx)*K,(y0+s)*K,(x1-sx)*K-1,(y1-s)*K-1),radius=q*K,fill=0)
    R=17
    if c in 'O0': ring(0,0,W,H,R)
    elif c=='Q': ring(0,0,W,H,R);poly([(24,50),(34,43),(51,71),(41,79)])
    elif c=='D': ring(0,0,W,H,R);box(0,0,20,14);box(0,65,20,79);box(0,0,14,79)
    elif c=='C': ring(0,0,W,H,R);box(34,27,50,52,0)
    elif c=='G': ring(0,0,W,H,R);box(34,27,50,39,0);box(27,39,50,52);box(36,52,50,62)
    elif c=='U': ring(0,-30,W,H,R);
    elif c=='J': ring(0,-30,W,H,R);box(0,0,14,50,0)
    elif c=='I' : box(18,0,32,79)
    elif c=='1': box(18,0,32,79)
    elif c=='L': box(0,0,14,79);box(0,65,48,79)
    elif c=='T': box(0,0,50,14);box(18,0,32,79)
    elif c=='E': box(0,0,14,79);box(0,0,47,14);box(0,32,42,46);box(0,65,47,79)
    elif c=='F': box(0,0,14,79);box(0,0,47,14);box(0,33,41,47)
    elif c=='H': box(0,0,14,79);box(36,0,50,79);box(0,32,50,46)
    elif c=='P': ring(0,0,W,49,R);box(0,0,14,79);box(0,0,20,14);box(0,35,20,49)
    elif c=='R': ring(0,0,W,47,R);box(0,0,14,79);box(0,0,20,14);box(0,33,20,47);poly([(19,45),(34,43),(50.5,79),(34.5,79)])
    elif c=='B': ring(0,0,48,44,15);ring(0,31,W,H,16);box(0,0,14,79);box(0,0,20,14);box(0,31,20,44);box(0,65,20,79)
    elif c=='S': half(d,ring,box,True)
    elif c=='N': box(0,0,14,79);box(36,0,50,79);poly([(0,0),(15,0),(50,79),(35,79)])
    elif c=='M': box(0,0,13,79);box(37,0,50,79);poly([(0,0),(13.5,0),(30.5,50),(19.5,50)]);poly([(50,0),(36.5,0),(19.5,50),(30.5,50)])
    elif c=='W': poly([(0,0),(12.5,0),(18,55),(18,79),(8.5,79)]);poly([(50,0),(37.5,0),(32,55),(32,79),(41.5,79)]);poly([(8.5,79),(19.5,79),(30.5,22),(19.5,22)]);poly([(41.5,79),(30.5,79),(19.5,22),(30.5,22)])
    elif c=='V': poly([(0,0),(14.5,0),(25,50),(35.5,0),(50,0),(32.5,79),(17.5,79)])
    elif c=='A': poly([(17,0),(33,0),(50,79),(35.5,79),(25,20),(14.5,79),(0,79)]);box(12,50,38,62)
    elif c=='X': poly([(0,0),(16,0),(50,79),(34,79)]);poly([(50,0),(34,0),(0,79),(16,79)])
    elif c=='Y': poly([(0,0),(15.5,0),(25,28),(34.5,0),(50,0),(32,46),(32,79),(18,79),(18,46)])
    elif c=='Z': box(1,0,49,14);box(0,65,50,79);poly([(33,13),(49,13),(17,66),(0,66)])
    elif c=='K': box(0,0,14,79);poly([(33,0),(50,0),(14,50),(14,28)]);poly([(16,36),(27,25),(50.5,79),(34,79)])
    elif c=='7': box(0,0,50,14);poly([(35,13),(50,13),(29,79),(13.5,79)])
    elif c=='4': poly([(23,0),(38,0),(17,50),(1,50)]);box(1,50,50,63);box(29,30,43,79)
    elif c=='8': ring(2,0,48,43,15);ring(0,31,W,H,16)
    elif c=='6': ring(0,0,W,H,R);box(34,21,50,30,0);ring2(d)
    elif c=='9': im=glyph_raw('6').rotate(180);
    elif c=='5': five(d,box,ring)
    elif c=='2': two(d,box,ring,poly)
    elif c=='3': three(d,box,ring)
    return im
def ring2(d):
    w=Image.new('L',(W*K,H*K),0);q=ImageDraw.Draw(w);q.rounded_rectangle((0,30*K,W*K-1,H*K-1),radius=17*K,fill=255);q.rounded_rectangle((14*K,44*K,36*K-1,65*K-1),radius=4*K,fill=0)
    d.rectangle((0,0,0,0));a=np.asarray(w);im=d._image;b=np.array(im);b[30*K+17*K:]=np.maximum(0,a[47*K:]);b[30*K:47*K,14*K:]=np.maximum(b[30*K:47*K,14*K:]*0,a[30*K:47*K,14*K:]);im.paste(Image.fromarray(b))
glyph_raw=lambda c:glyph(c)
def half(d,ring,box,_):
    im=d._image;a=Image.new('L',im.size,0);q=ImageDraw.Draw(a)
    def r(dr,x0,y0,x1,y1,rad): dr.rounded_rectangle((x0*K,y0*K,x1*K-1,y1*K-1),radius=rad*K,fill=255);dr.rounded_rectangle(((x0+14)*K,(y0+13.5)*K,(x1-14)*K-1,(y1-13.5)*K-1),radius=3.5*K,fill=0)
    r(q,0,0,50,46,16);q.rectangle((25*K,22*K,50*K,46*K),fill=0);q.rectangle((25*K,32.5*K,34*K,46*K-1),fill=255);q.rectangle((34*K,14*K,50*K,24*K),fill=0)
    b=Image.new('L',im.size,0);p=ImageDraw.Draw(b);r(p,0,32.5,50,79,16);p.rectangle((0,32*K,25*K,57*K),fill=0);p.rectangle((16*K,32.5*K,25*K,46*K-1),fill=255);p.rectangle((0,55*K,16*K,58*K),fill=0)
    # the lower ring's own left foot, up to its end
    im.paste(Image.fromarray(np.maximum(np.asarray(a),np.asarray(b))))
def five(d,box,ring):
    im=d._image;b=Image.new('L',im.size,0);p=ImageDraw.Draw(b);p.rounded_rectangle((0,29*K,50*K-1,79*K-1),radius=17*K,fill=255);p.rounded_rectangle((14*K,43*K,36*K-1,65*K-1),radius=4*K,fill=0);p.rectangle((0,29*K,14*K,57*K),fill=0)
    im.paste(b);box(2,0,46,14);box(2,0,16,44);box(2,30,25,43)
def two(d,box,ring,poly):
    im=d._image;b=Image.new('L',im.size,0);p=ImageDraw.Draw(b);p.rounded_rectangle((0,0,50*K-1,50*K-1),radius=17*K,fill=255);p.rounded_rectangle((14*K,14*K,36*K-1,40*K-1),radius=4*K,fill=0);p.rectangle((0,23*K,33*K,51*K),fill=0)
    p.polygon([(x*K,y*K) for x,y in [(36,26),(50,26),(50,33),(17,66),(0,66),(0,64)]],fill=255);im.paste(b);box(0,65,50,79)
def three(d,box,ring):
    im=d._image;b=Image.new('L',im.size,0);p=ImageDraw.Draw(b)
    for x0,y0,x1,y1 in((1,0,48,44),(0,31,50,79)): p.rounded_rectangle((x0*K,y0*K,x1*K-1,y1*K-1),radius=16*K,fill=255)
    for x0,y0,x1,y1 in((15,14,34,31.5),(14,44.5,36,65)): p.rounded_rectangle((x0*K,y0*K,x1*K-1,y1*K-1),radius=3.5*K,fill=0)
    p.rectangle((0,22*K,18*K,57*K),fill=0);p.rectangle((14*K,31.5*K,24*K,44.5*K-1),fill=255);im.paste(b)
G=[glyph(c).resize((150,237),Image.LANCZOS) for c in 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789']
mark=Image.new('L',(1200,144),0);d=ImageDraw.Draw(mark);f=ImageFont.load_default(112);d.text((600,72),'BS AU 145e',font=f,fill=255,anchor='mm');mark=mark.resize((150,18),Image.LANCZOS)
open(O,'wb').write(b''.join(g.tobytes() for g in G+[mark]))
if len(sys.argv)>2: mark.resize((900,108)).save(sys.argv[2])
if len(sys.argv)>1:
    s=Image.new('L',(12*116,3*180+300),210)
    for i,g in enumerate(G): s.paste(0,(8+i%12*116,10+i//12*180),g)
    for j,t in enumerate(('AB76 CDE','SK76 RXV','LM26 GWZ')):
        x=60+j*450
        for c in t:
            if c==' ': x+=24;continue
            g=G['ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'.index(c)].resize((50,79));s.paste(0,(x,620),g);x+=57 if j else 61
    s.save(sys.argv[1])
