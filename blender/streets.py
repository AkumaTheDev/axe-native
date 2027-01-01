# The street name plates: black Transport Heavy capitals 89 mm high on white with a black border, after the councils' drawings. One sheet of
# all names at 1.05 points to a millimetre, 170 points to a row; right of them patches of plain black, white and grey.
#   python3 streets.py <Transport Heavy.ttf> <out.jpg>     (the letters: Crown copyright, Open Government Licence v1.0)
import io,sys
from PIL import Image,ImageDraw,ImageFont
NAMES=['ARKASH AVENUE','ELI BEN SASSON WAY','SCHIZO STREET','TIGER LANE','ZABUBUS ROW','AXE ROAD']
K=1.05;SS=4;k=K*SS;F=open(sys.argv[1],'rb').read()
f=ImageFont.truetype(io.BytesIO(F),400);b=f.getbbox('H');f=ImageFont.truetype(io.BytesIO(F),round(400*89*k/(b[3]-b[1])));b=f.getbbox('H')
S=Image.new('RGB',(2048,1024),(238,239,236));out=[]
for i,t in enumerate(NAMES):
    w=round((f.getlength(t)/k+90)*K)/K;im=Image.new('RGB',(round(w*k),round(152*k)),(238,239,236));d=ImageDraw.Draw(im);W,H=im.size
    d.rectangle((0,0,W-1,H-1),outline=(13,13,14),width=round(12.5*k));d.text((45*k,H/2-(b[3]+b[1])/2),t,font=f,fill=(13,13,14))
    im=im.resize((round(w*K),round(152*K)),Image.LANCZOS);y=i*170+5;S.paste((13,13,14),(0,y-5,im.width+5,y+im.height+5));S.paste(im,(0,y));out.append(round(w/1000,3))
for i,c in enumerate([(22,22,23),(238,239,236),(120,123,124)]): S.paste(c,(1880,i*340,2048,i*340+340))
S.save(sys.argv[2],quality=95);print(out)
