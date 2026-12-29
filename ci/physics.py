# Looks into a finished app: does its physics run by itself? (Build 20 was sent out with it switched off.)  python3 -I ci/physics.py <apk>
import sys,zipfile,struct
def lz4(b,n):
    o=bytearray();i=0
    while i<len(b):
        t=b[i];i+=1;l=t>>4
        if l==15:
            while 1:
                x=b[i];i+=1;l+=x
                if x!=255: break
        o+=b[i:i+l];i+=l
        if i>=len(b): break
        off=b[i]|b[i+1]<<8;i+=2;l=(t&15)
        if l==15:
            while 1:
                x=b[i];i+=1;l+=x
                if x!=255: break
        l+=4;s=len(o)-off
        for k in range(l): o.append(o[s+k])
    assert len(o)==n,(len(o),n);return bytes(o)
def cstr(b,i): e=b.index(0,i);return b[i:e].decode(),e+1
def files(p):
    b=zipfile.ZipFile(p).read('assets/bin/Data/data.unity3d');s,i=cstr(b,0);v,=struct.unpack('>I',b[i:i+4]);i+=4;_,i=cstr(b,i);_,i=cstr(b,i)
    size,cb,ub,fl=struct.unpack('>QIII',b[i:i+20]);i+=20
    if v>=7: i=(i+15)&~15
    if fl&0x80: info=b[len(b)-cb:]; 
    else: info=b[i:i+cb];i+=cb
    if fl&63: info=lz4(info,ub)
    if fl&0x200: i=(i+15)&~15
    j=16;n,=struct.unpack('>I',info[j:j+4]);j+=4;bl=[]
    for _ in range(n): bl.append(struct.unpack('>IIH',info[j:j+10]));j+=10
    m,=struct.unpack('>I',info[j:j+4]);j+=4;nodes=[]
    for _ in range(m):
        o,z,f=struct.unpack('>QQI',info[j:j+20]);name,j2=cstr(info,j+20);j=j2;nodes.append((name,o,z))
    want=[x for x in nodes if x[0]=='globalgamemanagers'][0]
    out=bytearray();pos=0;start=None
    for u,c,f in bl:
        if pos+u>want[1] and pos<want[1]+want[2]:
            if start is None: start=pos
            d=b[i:i+c];out+=lz4(d,u) if f&63 in(2,3) else d
        i+=c;pos+=u
    return bytes(out[want[1]-start:want[1]-start+want[2]])
def physics(g):
    ms,fs,ver,do=struct.unpack('>IIII',g[:16]);big=g[16];ms,=struct.unpack('>I',g[20:24]);do,=struct.unpack('>Q',g[32:40]);i=48
    uv,i=cstr(g,i);i+=4;tree=g[i];i+=1;tn,=struct.unpack('<i',g[i:i+4]);i+=4;types=[]
    for _ in range(tn):
        c,=struct.unpack('<i',g[i:i+4]);i+=4+1;si,=struct.unpack('<h',g[i:i+2]);i+=2
        if c==114: i+=16
        i+=16;types.append(c)
        assert not tree
    n,=struct.unpack('<i',g[i:i+4]);i+=4
    for _ in range(n):
        i=(i+3)&~3;pid,st,sz,ty=struct.unpack('<qqIi',g[i:i+24]);i+=24
        if types[ty]==55: return uv,g[do+st:do+st+sz]
uv,d=physics(files(sys.argv[1]))
# the 49th number of Unity's physics settings, after the 32 rows of what meets what: 0 by itself, 1 every frame, 2 by hand
mode,=struct.unpack('<i',d[48*4:49*4])
print(f'the physics of this app runs {["by itself","every frame","by hand"][mode]} ({uv})');sys.exit(mode!=0)
