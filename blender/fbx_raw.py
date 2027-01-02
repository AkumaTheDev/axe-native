# An FBX with its lists laid open (they come deflated one by one, which nothing can pack again): the same file to whoever reads it, and a third the size once packed.
#   python -I fbx_raw.py <to folder> <file.fbx>...
import sys,os,struct,zlib
SZ=dict(Y=2,C=1,I=4,F=4,D=8,L=8)
def open_(data):
    assert data[:20]==b'Kaydara FBX Binary  ';ver=struct.unpack_from('<I',data,23)[0];wide=ver>=7500;H='<QQQB' if wide else '<IIIB';hl=struct.calcsize(H);out=bytearray(data[:27])
    def props(p,n):
        o=bytearray()
        for _ in range(n):
            t=chr(data[p]);p+=1;o+=t.encode()
            if t in SZ: o+=data[p:p+SZ[t]];p+=SZ[t]
            elif t in 'SR': l=struct.unpack_from('<I',data,p)[0];o+=data[p:p+4+l];p+=4+l
            else:
                c,enc,l=struct.unpack_from('<III',data,p);p+=12;raw=data[p:p+l];p+=l
                if enc==1: raw=zlib.decompress(raw)
                assert len(raw)==c*dict(f=4,d=8,l=8,i=4,b=1)[t];o+=struct.pack('<III',c,0,len(raw))+raw
        return o,p
    def node(p):
        end,n,pl,nl=struct.unpack_from(H,data,p)
        if end==0: out.extend(data[p:p+hl]);return p+hl,False
        at=len(out);name=data[p+hl:p+hl+nl];q=p+hl+nl;o,q2=props(q,n);assert q2==q+pl;out.extend(b'\0'*hl);out.extend(name);out.extend(o);p=q2
        while p<end: p,_=node(p)
        assert p==end;struct.pack_into(H,out,at,len(out),n,len(o),nl);return p,True
    p=27;more=True
    while more: p,more=node(p)
    # (what stands after the last node is a fixed foot, padded to sixteen)
    foot=data[p:];i=foot.find(struct.pack('<I',ver));assert i>=0
    out.extend(foot[:16]);pad=(16-len(out)%16)%16 or 16;out.extend(b'\0'*pad);out.extend(b'\0'*4) if False else None;out.extend(foot[i-4:] if foot[i-4:i]==b'\0'*4 else foot[i:]);return bytes(out)
if __name__=='__main__':
    to=sys.argv[1];os.makedirs(to,exist_ok=True)
    for f in sys.argv[2:]: a=open(f,'rb').read();b=open_(a);open(os.path.join(to,os.path.basename(f)),'wb').write(b)
