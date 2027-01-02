# The three posters that hung there with somebody else's cartoon: our own two and the frog, as stickers with a white edge.   ~/tools/py/bin/python -I dn_posters.py
import sys;sys.path.insert(0,'/root/projects/axe-native/blender')
from PIL import Image,ImageFilter
from dn_art import O,ORANGE,PINK,WHITE,donut,name,tint,word,fit
def sticker(i,w=7):
    m=i.getchannel('A')
    for _ in range(w): m=m.filter(ImageFilter.MaxFilter(3))
    o=tint(m.filter(ImageFilter.GaussianBlur(1)),WHITE);o.alpha_composite(i);return o
def out(n,i): i.save(O+n+'.png');print('P',n,i.size)
def one(src,W,H,k=1.,x=.5,y=1.):
    i=Image.open(O+src+'.png').convert('RGBA');i=i.crop(i.getbbox());r=min((W-30)/i.width,(H-20)/i.height)*k;i=i.resize((int(i.width*r),int(i.height*r)),Image.LANCZOS);p=Image.new('RGBA',(W,H),(0,0,0,0));p.paste(i,(int((W-i.width)*x),int((H-i.height)*y)));return sticker(p)
out('graffitiskate41',one('eat_SchizoAxe',1024,1024));out('graffitiskate42',one('eat_character-2',1024,1024))
p=one('frog',1400,1024,1.,0.,1.);q=Image.new('RGBA',(2048,1024),(0,0,0,0));q.alpha_composite(p,(0,0));fit(q,sticker(name(300),12),(1090,250,2030,480));fit(q,sticker(tint(word('DONUTS',300),PINK),12),(1090,500,2030,730));out('graffitiskate40',q)
