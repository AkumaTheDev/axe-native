# The slabs of the pavement by the shop: a scan (Poly Haven, CC0, concrete_tiles_02).   python3 -I pave.py
import numpy as np
from PIL import Image
S='/root/projects/axe-native/source/ph/pave/';O='/root/projects/axe-native/unity/Assets/Game/Textures/'
d=np.asarray(Image.open(S+'Diffuse.jpg').convert('RGB'),'f4')/255;l=np.where(d<=.04045,d/12.92,((d+.055)/1.055)**2.4);print('mean of its colour, linear',l.mean((0,1)).round(3))
ao=np.asarray(Image.open(S+'AO.jpg').convert('L'),'f4')/255;l=l*(.55+.45*ao[...,None])
Image.fromarray((np.where(l<=.0031308,l*12.92,1.055*l**(1/2.4)-.055).clip(0,1)*255).astype('u1')).save(O+'pave_diff.jpg',quality=93)
Image.open(S+'nor_gl.jpg').convert('RGB').save(O+'pave_nor.jpg',quality=94)
g=lambda n:np.asarray(Image.open(S+n).convert('L').resize((1024,1024),Image.LANCZOS),'f4')
h=g('Displacement.jpg');lo,hi=np.percentile(h,(1,99));h=((h-lo)/(hi-lo)).clip(0,1);print('height',lo,hi,'joints',(h<.35).mean().round(3));r=g('Rough.jpg');print('rough',r.mean()/255)
Image.fromarray(np.dstack([r,h*255,h*255]).astype('u1')).save(O+'pave_data.png',optimize=True)
