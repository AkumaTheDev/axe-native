# The weapon on the attack button, one cell of 256 each: the owner's own Axe game draws its fist, axe and gun so (its weapon toggle); the rifle and
# the bazooka are drawn to match.   python3 icons.py  (needs rsvg-convert)   -> unity/Assets/Game/Textures/hud_weapons.png
import subprocess,io
from PIL import Image
R='/root/projects/axe-native/';s=Image.new('RGBA',(1024,512),(255,255,255,0))
for k,n in enumerate(('axe','gun','rifle','rocket','fist')):
    a=Image.open(io.BytesIO(subprocess.run(['rsvg-convert','-w','232','-h','232',R+f'blender/icons/{n}.svg'],capture_output=True,check=True).stdout)).convert('RGBA');m=Image.new('L',(256,256));m.paste(a.getchannel('A'),(12,12));c=Image.new('RGBA',(256,256),(255,255,255,0));c.putalpha(m);s.paste(c,(k%4*256,k//4*256))
s.save(R+'unity/Assets/Game/Textures/hud_weapons.png')
# cell 6: Axe's particle axe, its own points seen from the side (spark.bytes: x across, y up, z through; 1 high)
from PIL import ImageDraw
import struct
def spark(png=R+'unity/Assets/Game/Textures/hud_weapons.png'):
    b=open(R+'unity/Assets/Game/Resources/spark.bytes','rb').read();p=struct.unpack(f'<{len(b)//4}f',b)
    c=Image.new('L',(1024,1024),0);d=ImageDraw.Draw(c)
    for i in range(0,len(p),3):
        x=512+p[i]*880;y=952-p[i+1]*880
        d.ellipse((x-5.5,y-5.5,x+5.5,y+5.5),fill=255)
    c=c.rotate(-38,Image.BICUBIC).resize((256,256),Image.LANCZOS);o=Image.new('RGBA',(256,256),(255,255,255,0));o.putalpha(c)
    s=Image.open(png).convert('RGBA');s.paste(o,(512,256));s.save(png)
spark()
# cell 7: a steering wheel, for when he drives
def helm(png=R+'unity/Assets/Game/Textures/hud_weapons.png'):
    c=Image.new('L',(1024,1024),0);d=ImageDraw.Draw(c);w=30;o=512
    d.ellipse((112,112,912,912),outline=255,width=w);d.ellipse((204,204,820,820),outline=255,width=w)
    for a,b in (((236,452),(400,436)),((228,560),(410,590)),((788,452),(624,436)),((796,560),(614,590)),((462,640),(462,800)),((562,640),(562,800))): d.line((*a,*b),fill=255,width=w)
    d.rounded_rectangle((392,410,632,644),70,outline=255,width=w)
    c=c.resize((256,256),Image.LANCZOS);i=Image.new('RGBA',(256,256),(255,255,255,0));i.putalpha(c)
    s=Image.open(png).convert('RGBA');s.paste(i,(768,256));s.save(png)
helm()
