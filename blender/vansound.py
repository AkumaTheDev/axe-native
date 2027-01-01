# The van's engine: a four-cylinder diesel made from what makes its sound, one firing every half turn, each a hard knock in the block and a thump
# down the pipe, no two alike; in the same file format as the car's (carsound.py).   ~/tools/py/bin/python -I vansound.py [listen.wav]
import numpy as np,struct,sys,wave
R=32000;O='/root/projects/axe-native/source/van/out/';rnd=np.random.default_rng(4)
def ring(x,f,q):
    """a thing that rings at f when struck"""
    w=2*np.pi*f/R;a=np.sin(w)/(2*q);b0,a0,a1,a2=a,1+a,-2*np.cos(w),1-a;n=int(R*q/f*2.2)+8;h=np.zeros(n);y1=y2=0;
    for i in range(n): u=(b0/a0 if i==0 else 0)-(b0/a0 if i==2 else 0)-a1/a0*y1-a2/a0*y2;h[i]=u;y2,y1=y1,u
    m=1<<int(np.ceil(np.log2(len(x)+n)));return np.fft.irfft(np.fft.rfft(x,m)*np.fft.rfft(h,m),m)[:len(x)]
def take(lo,hi,secs,load,pipe,seed):
    """revs run from lo to hi; load: how hard it pulls; pipe: heard behind, else at the bonnet"""
    r=np.random.default_rng(seed);n=int(R*secs);t=np.arange(n)/R;hz=(lo+(hi-lo)*t/secs)/120;ph=np.cumsum(hz)/R;rpm=hz*120
    hit=np.zeros(n);puff=np.zeros(n);own=np.array([1,.90,1.06,.95])
    for k in range(int(ph[-1]*4)):
        i=int(np.searchsorted(ph,k/4+(0,.002,-.0015,.001)[k%4]))
        if i>=n-900: break
        s=own[k%4]*r.normal(1,.07);l=R/hz[i]/4
        # the knock: fuel that catches all at once, hardest when it turns slowly
        m=int(R*.0042);e=np.exp(-np.arange(m)/(R*.0009));hit[i:i+m]+=s*r.normal(0,1,m)*e*(1.15-.55*min(1,rpm[i]/3800))*(.55+.45*load);hit[i]+=s*2.2
        # and the push of the burnt gas, as long as the valve is open
        m=int(min(l*.95,R*.02));w=np.arange(m)/m;puff[i:i+m]+=s*np.sin(np.pi*w)**1.5*(1-w)*(.35+.65*load)
    noise=r.normal(0,1,n);whine=np.sin(2*np.pi*np.cumsum(hz*2*23.4)/R)
    # every part as loud as it should stand beside the others: a phone's loudspeaker gives nothing under 150 turns a second, so the body of it lies above
    one=lambda x:x/(np.sqrt((x*x).mean())+1e-9);deep=one(ring(puff,58,1.1)+ring(puff,118,1.5))*.45;body_=one(ring(puff,235,2.4)+ring(hit,255,2.2)*.05)*.50;mid=one(ring(hit,620,2.0)+ring(hit,880,2.6)*.7);knock=one(ring(hit,1250,2.6)+ring(hit,2350,3.4)*.8);tick=one(ring(hit,3600,3.5)+ring(hit,5200,3)*.5);air=one(ring(noise,900,.8))*(rpm/4600)**1.6
    # turning fast the knock melts into a roar
    soft=1-.45*np.clip((rpm-1500)/2600,0,1)
    x=(deep*1.3+body_*1.25+mid*.34+knock*.20*soft+tick*.05*soft+air*.07*load) if pipe else (deep*.55+body_*.8+mid*.46+knock*.50*soft+tick*.20*soft+air*.10+whine*.035*(rpm/4600))
    # as loud at every speed as the next: the game has its own volume
    w=int(R*.35);p=np.sqrt(np.convolve(x*x,np.ones(w)/w,'same'))+1e-9;x=x/p*.17*(.85+.25*rpm/4600);x=np.tanh(x*1.3)/1.3
    c=np.arange(1,int(ph[-1])-2);a=np.searchsorted(ph,c);keep=a+R/hz[a]*2.6<n;a=a[keep];return x,a,hz[a]
TAKES=[take(900,4900,13,1,False,1),take(900,4900,13,1,True,2),take(4900,800,13,.25,False,3),take(4900,800,13,.25,True,4),take(752,768,7,.3,False,5),take(752,768,7,.3,True,6)]
o=bytearray(b'SND1')+struct.pack('<ii',6,1)
for x,a,h in TAKES:
    o+=struct.pack('<iii',R,len(x),len(a))+a.astype('<i4').tobytes()+h.astype('<f4').tobytes()+(x.clip(-1,1)*32000).astype('<i2').tobytes()+(b'\0\0' if len(x)%2 else b'');print('P',len(a),'cycles',round(h[0]*120),'to',round(h[-1]*120),'rpm, loudest',np.abs(x).max().round(2))
o+=struct.pack('<ii',R,64)+bytes(128);open(O+'vansound.bytes','wb').write(o);print('P',len(o),'bytes')
if len(sys.argv)>1:
    mix=[(TAKES[a][0][:n]*.45+TAKES[a+1][0][:n]*.75) for a,n in((4,R*3),(0,R*9),(2,R*9))];w=wave.open(sys.argv[1],'wb');w.setparams((1,2,R,0,'NONE',''));w.writeframes((np.concatenate(mix).clip(-1,1)*32000).astype('<i2').tobytes());w.close()
