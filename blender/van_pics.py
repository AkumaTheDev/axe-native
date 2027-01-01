# The van's two picture sheets (van_pack.py calls this): the small ones, nine on a sheet, and the name on its sides.
R='/root/projects/axe-native/';S=R+'source/van/';O=S+'out/'
from PIL import Image
def tex(n): return Image.open(n).convert('RGBA')
NAMES=['veh_lights','16 (2)','tiresidewallbmp_2','int_badgesemis','int_dails','engi_spint','reflector_bump','amber_plastic'];C=512;sheet=Image.new('RGBA',(C*3,C*3),(255,)*4)
for i,t in enumerate(NAMES,1): sheet.paste(tex(f'{S}tex/{t}.png').resize((C,C),Image.LANCZOS),(i%3*C,i//3*C))
sheet.save(O+'van_wide.png');sign=tex(O+'sign.png');print('P sign',sign.size);sign.resize((2048*max(1,sign.width//2048),)*2 if sign.width==sign.height else sign.size,Image.LANCZOS).convert('RGB').save(O+'van_fine.png')
