# Loads the movement library as Unity will and lets him sprint two seconds.
import ctypes as C,sys,math
l=C.CDLL("unity/Assets/Plugins/x86_64/libaxemove.so");l.axe_new.restype=C.c_void_p
m=(C.c_float*13)(.0531,.2696,.2666,.0785,.096,.2006,.1101,.1453,.1588,.1231,.164,.15,.177)
p=C.c_void_p(l.axe_new(m));i=(C.c_float*16)();o=(C.c_float*151)();i[1]=1;i[4]=1
print('new',bool(p.value),'place',l.axe_place(p,C.c_float(0),C.c_float(0),C.c_float(0)))
for k in range(120): r=l.axe_step(p,C.c_float(1/60),i,o)
print('step',r,'at',[round(v,3) for v in o[119:123]],'speed',round(o[128],2),'leg',round(o[138],3),'all finite',all(math.isfinite(v) for v in o))
assert r==1 and o[128]>5
l.axe_free(p); print("MOVEMENT OK")
