# The weapon on the attack button, one cell of 256 each: the owner's own Axe game draws its fist, axe and gun so (its weapon toggle); the rifle and
# the bazooka are drawn to match.   python3 icons.py  (needs rsvg-convert)   -> unity/Assets/Game/Textures/hud_weapons.png
import subprocess,io
from PIL import Image
R='/root/projects/axe-native/';s=Image.new('RGBA',(1024,512),(255,255,255,0))
for k,n in enumerate(('axe','gun','rifle','rocket','fist')):
    a=Image.open(io.BytesIO(subprocess.run(['rsvg-convert','-w','232','-h','232',R+f'blender/icons/{n}.svg'],capture_output=True,check=True).stdout)).convert('RGBA');m=Image.new('L',(256,256));m.paste(a.getchannel('A'),(12,12));c=Image.new('RGBA',(256,256),(255,255,255,0));c.putalpha(m);s.paste(c,(k%4*256,k//4*256))
s.save(R+'unity/Assets/Game/Textures/hud_weapons.png')
