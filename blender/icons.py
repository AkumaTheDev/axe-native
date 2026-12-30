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
