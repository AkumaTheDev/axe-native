# Looks for teeth in the van's paint: a triangle of a panel one of whose corners leans away from it, so that light runs over it in a wedge.
# Strips under 4 cm are the panels' bent rims: those are meant to lean, and are counted apart.
#   python -I teeth.py source/van/out/van.bytes 0,7   (the numbers of its paints)   -> how many there are, fineness by fineness; fails when there are many
import sys,json,struct,numpy as np
b=open(sys.argv[1],'rb').read();n=struct.unpack('<I',b[4:8])[0];H=json.loads(b[8:8+n]);B=8+n;MOST=3.;bad=False
M=np.array(H['mats'],float).reshape(len(H['kind']),-1);PAINT=[int(x) for x in sys.argv[2].split(',')]
for L in range(4):
    big=lean=dark=0;worst=0.
    for p in H['parts']:
        if p['lod']!=L or p['name']=='wheel' or p['sub']=='glass': continue
        a=np.frombuffer(b,'<f4',p['verts']*12,B+p['at']).reshape(-1,12);f=np.frombuffer(b,'<i4',p['faces']*3,B+p['at']+p['verts']*48).reshape(-1,3);f=f[np.isin(a[f[:,0],8],PAINT)]
        if not len(f): continue
        T=a[f][:,:,:3].astype(float);g=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]);s=np.linalg.norm(g,axis=1);long=np.linalg.norm(T-T[:,[1,2,0]],axis=2).max(1);wide=s/np.maximum(long,1e-9)>.04;ok=(s/2>2e-4)&wide;g=g[ok]/s[ok,None];N=a[f][ok][:,:,3:6];d=np.einsum('ijk,ik->ij',N,g);d=np.degrees(np.arccos(np.clip(d*np.sign(d.sum(1)+1e-9)[:,None],-1,1))).max(1)
        big+=len(d);lean+=int((d>25).sum());worst=max(worst,float(d.max()) if len(d) else 0);v=a[f][ok][:,:,10];dark+=int((np.ptp(v,axis=1)>.35).sum())
    share=100*lean/max(big,1);bad|=share>MOST;print(f'fineness {L}: {big} painted triangles of panels, {lean} with a corner that leans over 25 degrees ({share:.1f} %), most {worst:.0f}; {dark} lit unevenly')
sys.exit('the paint has teeth' if bad else 0)
