# Schizo King's own solids (bs_BurgerShot.ybn) in the rooms' axes -> source/king/solid.npz T (n,3,3)
#   ~/tools/py/bin/python -I king_col.py
import sys;sys.path.insert(0,'/root/projects/axe-native/blender')
import numpy as np,mall_col,king_read as K
mall_col.D=K.S+'shot/FiveM/burgershot/stream/collisions/'
T,odd=mall_col.read('bs_BurgerShot.ybn');print(len(T),'as they came',odd,T.min((0,1)).round(2),T.max((0,1)).round(2))
far=np.abs(T.reshape(-1,3).mean(0)-K.HT).max()<60
if far: T=(T-K.HT)@K.HR
print('in the rooms',T.min((0,1)).round(2),T.max((0,1)).round(2));np.savez_compressed(K.S+'solid.npz',T=T.astype('f4'))
