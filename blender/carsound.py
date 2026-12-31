# The car's engine, from the user's own sound pack (source/car/awc.py took it apart): six recordings with every cycle of the engine marked,
# and the pops of its exhaust, in one file.   python3 -I carsound.py  -> source/car/out/carsound.bytes
import numpy as np,struct,wave
S='/root/projects/axe-native/source/car/';C=dict(engine_accel='1f7402aa',exhaust_accel='03ab9171',engine_decel='18648298',exhaust_decel='0e804842',engine_idle='1d18b9a1',exhaust_idle='179ddcaa')
POPS=['0152dd47','0fac79fa','1cc4942c','1a8dcfc2','0b0730b1','02fabe43','093bcac4','187f694b']
def wav(h): w=wave.open(S+f'snd/{h}.wav');return np.frombuffer(w.readframes(1<<30),'<i2'),w.getframerate()
o=bytearray(b'SND1')+struct.pack('<ii',len(C),len(POPS))
for n,h in C.items():
    x,r=wav(h);b=open(S+f'snd/{h}.5a','rb').read();g=[struct.unpack_from('<If',b,i) for i in range(0,len(b)-11,12)]
    # idling, every half turn of the engine is marked: two marks make a whole one
    if 'idle' in n: g=[(a,f/2) for a,f in g]
    # only cycles that lie in the recording, a cycle and a half of it left over; and every mark as long as it says
    g=[(a,f) for a,f in g if a+r/f*2.6<len(x)];d=np.diff([a for a,_ in g]);e=np.array([r/f for _,f in g[:-1]])/(2 if 'idle' in n else 1);print(n,len(g),'cycles',round(g[0][1]*120),'to',round(g[-1][1]*120),'rpm, marks off by',np.abs(d-e).max().round(1),'samples, loud',np.sqrt((x/32768.)**2).mean().round(3),'length',round(len(x)/r,1))
    o+=struct.pack('<iii',r,len(x),len(g));o+=np.array([a for a,_ in g],'<i4').tobytes()+np.array([f for _,f in g],'<f4').tobytes()+x.astype('<i2').tobytes()
    if len(x)%2: o+=b'\0\0'
for h in POPS:
    x,r=wav(h);o+=struct.pack('<ii',r,len(x))+x.astype('<i2').tobytes()+(b'\0\0' if len(x)%2 else b'')
open(S+'out/carsound.bytes','wb').write(o);print(len(o))
