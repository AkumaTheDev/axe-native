# Takes the files out of an open (not enciphered) RPF7, those in archives inside it too; the resources get their RSC7 head back.
#   python3 -I rpf.py <file.rpf> <new folder>
import sys,os,struct,zlib
def take(d,base,out,depth=0):
    m,n,nl,enc=struct.unpack_from('<4I',d,base);assert m==0x52504637,hex(m)
    if enc not in(0x4E45504F,0): print('ENCIPHERED',out,hex(enc));return 0
    T=base+16;names=T+16*n
    def name(o):
        a=names+o;s=d[a:d.index(b'\0',a)].decode('latin1');s=os.path.basename(s.replace('\\','/'));assert s not in('..','.');return s
    def walk(i,path):
        a,b,c,e=struct.unpack_from('<4I',d,T+16*i);assert b==0x7fffff00;k=0;os.makedirs(path,exist_ok=True)
        for j in range(c,c+e):
            h=d[T+16*j:T+16*j+16];x,y=struct.unpack_from('<2I',h)
            if y==0x7fffff00: k+=walk(j,os.path.join(path,name(x)));continue
            q=struct.unpack('<Q',h[:8])[0];nm=name(q&0xffff);at=base+((q>>40)&0x7fffff)*512;sz=(q>>16)&0xffffff;u,v=struct.unpack_from('<2I',h,8);p=os.path.join(path,nm)
            if q>>63:
                if sz==0xffffff: sz=d[at+7]|d[at+14]<<8|d[at+5]<<16|d[at+2]<<24
                ver=((u>>28)<<4)|(v>>28);b_=b'RSC7'+struct.pack('<3I',ver,u,v)+d[at+16:at+sz]
            elif sz==0:
                if nm.endswith('.rpf'): k+=take(d,at,p,depth+1);continue
                b_=d[at:at+u]
            else: b_=zlib.decompress(d[at:at+sz],-15)
            open(p,'wb').write(b_);k+=1
        return k
    return walk(0,out)
if __name__=='__main__': print(sys.argv[1],take(open(sys.argv[1],'rb').read(),0,sys.argv[2]),'files')
