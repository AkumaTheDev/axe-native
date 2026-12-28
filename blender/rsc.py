# Reads RSC7 drawables, texture dictionaries and collision bounds (CodeWalker's layout).
import struct,zlib
def size(f):
    n=((f>>27)&1)|((f>>26)&1)<<1|((f>>25)&1)<<2|((f>>24)&1)<<3|((f>>17)&0x7f)<<4|((f>>11)&0x3f)<<5|((f>>7)&0xf)<<6|((f>>5)&3)<<7|((f>>4)&1)<<8
    return (0x200<<(f&15))*n
SEM=['pos','bw','bi','nor','col0','col1']+['uv%d'%i for i in range(8)]+['tan','bin']
TY={1:('2e',4),2:('f',4),3:('4e',8),5:('2f',8),6:('3f',12),7:('4f',16),8:('4B',4),9:('4B',4),10:('I',4)}
class R:
    def __init__(s,p):
        d=open(p,'rb').read();assert d[:4]==b'RSC7'
        s.ver,s.sf,s.gf=struct.unpack('<3I',d[4:16]);s.d=zlib.decompress(d[16:],-15);s.ss=size(s.sf);s.gs=size(s.gf)
    def o(s,p):
        p&=0xffffffff
        if p>>28==5: return p-0x50000000
        if p>>28==6: return p-0x60000000+s.ss
    def u(s,f,at):
        r=struct.unpack_from('<'+f,s.d,at);return r[0] if len(r)==1 else r
    def p(s,at): return s.o(s.u('Q',at))
    def str(s,at):
        a=s.p(at);return s.d[a:s.d.index(b'\0',a)].decode('latin1') if a is not None else ''
    def list(s,at):
        a,n=s.p(at),s.u('H',at+8);return [s.p(a+8*i) for i in range(n)] if a is not None else []
    def tex(s,t):
        w,h,_,stride=s.u('4H',t+0x50);return dict(name=s.str(t+0x28),w=w,h=h,stride=stride,fmt=s.u('I',t+0x58),levels=s.d[t+0x5d],data=s.p(t+0x70))
    def dict(s,t): return [s.tex(x) for x in s.list(t+0x30)] if t is not None else []
    def shaders(s,g):
        out=[]
        for sh in s.list(g+0x10):
            P=s.p(sh);n=s.d[sh+0x10];pr=[(s.d[P+16*i],s.p(P+16*i+8)) for i in range(n)]
            h=P+16*n+sum(16*a for a,_ in pr);hs=s.u('%dI'%n,h) if n>1 else (s.u('I',h),)
            out.append(dict(name=s.u('I',sh+8),file=s.u('I',sh+0x18),bucket=s.d[sh+0x11],tex={k:s.str(a+0x28) for k,(t,a) in zip(hs,pr) if t==0 and a is not None},val={k:s.u('4f',a) for k,(t,a) in zip(hs,pr) if t==1}))
        return out
    def models(s,at):
        a=s.p(at);out=[]
        if a is None: return out
        for m in s.list(a):
            n=s.u('H',m+0x2e);gs=s.p(m+8);mp=s.p(m+0x20)
            for i in range(n):
                g=s.p(gs+8*i);vb=s.p(g+0x18);ib=s.p(g+0x38);dec=s.p(vb+0x30);fl=s.u('I',dec);ty=s.u('Q',dec+8);st=s.u('H',vb+8);nv=s.u('I',vb+0x18);vd=s.p(vb+0x10) or s.p(vb+0x20) or s.p(g+0x78);ni=s.u('I',ib+8);idx=s.u('%dH'%ni,s.p(ib+0x10))
                el={};off=0
                for k in range(16):
                    if fl>>k&1:
                        f,z=TY[ty>>(4*k)&15];el[SEM[k]]=(f,off);off+=z
                out.append(dict(shader=s.u('H',mp+2*i),mask=s.u('H',m+0x2c),stride=st,n=nv,idx=idx,v={k:[s.u(f,vd+j*st+o) for j in range(nv)] for k,(f,o) in el.items()},want=off))
        return out
    def bound(s,b,mat=None):
        t=s.d[b+0x10];out=[]
        def X(p): return p if mat is None else tuple(p[0]*mat[0][k]+p[1]*mat[1][k]+p[2]*mat[2][k]+mat[3][k] for k in range(3))
        if t==10:
            c=s.p(b+0x70);m=s.p(b+0x78)
            for i in range(s.u('H',b+0xa0)):
                k=s.p(c+8*i)
                if k is None: continue
                M=s.u('16f',m+64*i);out+=s.bound(k,[M[j*4:j*4+3] for j in range(4)])
            return out
        if t in(4,8):
            q=s.u('3f',b+0x90);c=s.u('3f',b+0xa0);vp=s.p(b+0xb0);nv,np=s.u('2I',b+0xd0);pp=s.p(b+0x88)
            V=[X(tuple(a*q[k]+c[k] for k,a in enumerate(s.u('3h',vp+6*i)))) for i in range(nv)];tri=[];oth=[]
            for i in range(np):
                a=pp+16*i;k=s.d[a]&7
                if k==0: tri.append(tuple(x&0x7fff for x in s.u('3H',a+4)))
                elif k==3: oth.append(('box',s.u('4h',a+4)))
                elif k==1: oth.append(('sphere',s.u('H',a+2),s.u('f',a+4)))
                else: oth.append(('capsule' if k==2 else 'cylinder',s.u('H',a+2),s.u('H',a+8),s.u('f',a+4)))
            return [dict(type=t,V=V,tri=tri,other=oth)]
        return [dict(type=t,min=s.u('3f',b+0x30),max=s.u('3f',b+0x20),V=[X(s.u('3f',b+0x30)),X(s.u('3f',b+0x20))],tri=[],other=[('kind',t)])]
