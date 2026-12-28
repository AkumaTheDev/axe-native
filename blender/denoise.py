# denoise.py <dir>: hdr/alb/nrm .pfm in, out.pfm (Intel Open Image Denoise through ctypes)
import ctypes as C,glob,os,sys
H=os.path.expanduser('~/tools/oidn-phone/lib/');C.CDLL(sorted(glob.glob(os.path.expanduser('~/tools/tbb-dev/lib/libtbb.so.12*')))[-1],C.RTLD_GLOBAL)
for n in('libOpenImageDenoise_core.so*',):
    for f in sorted(glob.glob(H+n))[-1:]: C.CDLL(f,C.RTLD_GLOBAL)
L=C.CDLL(sorted(glob.glob(H+'libOpenImageDenoise.so*'))[-1]);P=C.c_void_p;z=C.c_size_t
def fn(n,res,*a): f=getattr(L,n);f.restype=res;f.argtypes=a;return f
dev=fn('oidnNewDevice',P,C.c_int)(0);fn('oidnCommitDevice',None,P)(dev)
flt=fn('oidnNewFilter',P,P,C.c_char_p)(dev,b'RT');si=fn('oidnSetSharedFilterImage',None,P,C.c_char_p,P,C.c_int,z,z,z,z,z);keep=[]
def rd(f):
    b=open(f,'rb').read();l=b.split(b'\n',3);w,h=map(int,l[1].split());return bytearray(l[3]),w,h
for k,n in((b'color','hdr'),(b'albedo','alb'),(b'normal','nrm')):
    b,w,h=rd(f'{sys.argv[1]}/{n}.pfm');c=(C.c_char*len(b)).from_buffer(b);keep.append(c);si(flt,k,C.addressof(c),3,w,h,0,0,0)
o=(C.c_char*(w*h*12))();si(flt,b'output',C.addressof(o),3,w,h,0,0,0)
fn('oidnSetFilterBool',None,P,C.c_char_p,C.c_bool)(flt,b'hdr',True);fn('oidnCommitFilter',None,P)(flt);fn('oidnExecuteFilter',None,P)(flt)
m=C.c_char_p();e=fn('oidnGetDeviceError',C.c_int,P,C.POINTER(C.c_char_p))(dev,C.byref(m))
if e: sys.exit(f'OIDN {e} {m.value}')
open(sys.argv[1]+'/out.pfm','wb').write(b'PF\n%d %d\n-1.0\n'%(w,h)+bytes(o))
