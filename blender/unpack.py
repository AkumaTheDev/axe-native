# What a file of the owner's holds, for Blender: every piece of it with its points, normals, uv, colours and faces, and its pictures.
#   python3 -I unpack.py <folder to write to> <file.ydr|.yft|.ytd> ...     -> <name>.npz, <name>.json, tex/*.png
import sys,os,io,json,struct;sys.path.insert(0,'/root/projects/axe-native/blender')
import numpy as np
from PIL import Image
from rsc import R,SEM,TY
FM={'2e':('<f2',2),'f':('<f4',1),'4e':('<f2',4),'2f':('<f4',2),'3f':('<f4',3),'4f':('<f4',4),'4B':('u1',4),'I':('<u4',1)}
O=sys.argv[1];os.makedirs(O+'/tex',exist_ok=True)
plain=lambda n:os.path.basename(n.lower().replace('\\','/').split(':')[-1]).removesuffix('.dds')      # (some carry a path: pack:/...dds)
def picture(r,t):
    w,h=t['w'],t['h'];f=t['fmt'];c=f.to_bytes(4,'little');n=max(1,(w+3)//4)*max(1,(h+3)//4);p=f"{O}/tex/{plain(t['name'])}.png"
    if os.path.exists(p) or t['data'] is None: return
    if c[:3]==b'DXT' or c in(b'ATI1',b'ATI2',b'BC7 '):
        z=n*(8 if c in(b'DXT1',b'ATI1') else 16);body=r.d[t['data']:t['data']+z]
        if c==b'BC7 ': H=struct.pack('<4s7I44x2I4s5I4I4x',b'DDS ',124,0x1007,h,w,z,0,1,32,4,b'DX10',0,0,0,0,0,0x1000,0,0,0)+struct.pack('<5I',98,3,0,1,0)
        else: H=struct.pack('<4s7I44x2I4s5I4I4x',b'DDS ',124,0x1007,h,w,z,0,1,32,4,c,0,0,0,0,0,0x1000,0,0,0)
        im=Image.open(io.BytesIO(H+body));im.load()
    elif f==0x15: im=Image.frombytes('RGBA',(w,h),r.d[t['data']:t['data']+w*h*4],'raw','BGRA')
    elif f==0x32: im=Image.frombytes('L',(w,h),r.d[t['data']:t['data']+w*h])
    else: print('unknown picture',t['name'],hex(f));return
    im.convert('RGBA').save(p)
for path in sys.argv[2:]:
    r=R(path);name=os.path.basename(path)[:-4]
    if path.endswith('.ytd'):
        for t in r.dict(0): picture(r,t)
        continue
    car=path.endswith('.yft');dr=r.p(0x30) if car else 0;raw=np.frombuffer(r.d,'u1');g=r.p(dr+0x10);out={};bones=[]
    if r.p(g+8) is not None:
        for t in r.dict(r.p(g+8)): picture(r,t)
    sk=r.p(dr+0x18)
    if sk is not None:
        bs=r.p(sk+0x20);bones=[(r.str(bs+0x50*i+0x38),r.u('h',bs+0x50*i+0x32),r.u('3f',bs+0x50*i+0x10),r.u('4f',bs+0x50*i)) for i in range(r.u('H',sk+0x5e))]
    sh=[dict(name=s['name'],bucket=s['bucket'],tex=[plain(x) for x in s['tex'].values()],val={hex(k):v for k,v in s.get('val',{}).items()}) for s in r.shaders(g)]
    at=[('body',dr+0x50)]
    if car:
        # its wheels are drawables of their own, each on a bone
        l=r.p(r.p(0xf0)+0x10);ch=r.p(l+0xd0);n=r.d[l+0x11e] if r.d[l+0x11e] else 0
        for i in range(n):
            c=r.p(ch+8*i);w=r.p(c+0xa0) if c is not None else None
            if w is not None and r.p(w+0x50) is not None: at.append((f'part{i}',w+0x50))
    k=0
    for tag,a in at:
        L=r.p(a)
        if L is None: continue
        for m in r.list(L):
            gs=r.p(m+8);mp=r.p(m+0x20);bone=r.d[m+0x28+3] if car else 0
            for i in range(r.u('H',m+0x2e)):
                q=r.p(gs+8*i);vb=r.p(q+0x18);ib=r.p(q+0x38);dec=r.p(vb+0x30);fl=r.u('I',dec);ty=r.u('Q',dec+8);st=r.u('H',vb+8);nv=r.u('I',vb+0x18);vd=r.p(vb+0x10) or r.p(vb+0x20) or r.p(q+0x78);ni=r.u('I',ib+8)
                idp=r.p(q+0x68);ids=r.u('H',q+0x72);o=0;buf=raw[vd:vd+nv*st].reshape(nv,st)
                for e in range(16):
                    if fl>>e&1:
                        f,z=TY[ty>>(4*e)&15];dt,c=FM[f]
                        if SEM[e] in('pos','nor','col0','uv0','uv1','bw','bi'): out[f'{k}_{SEM[e]}']=np.ascontiguousarray(buf[:,o:o+z]).view(dt).reshape(nv,c)
                        o+=z
                out[f'{k}_f']=np.frombuffer(r.d,'<u2',ni,r.p(ib+0x10)).reshape(-1,3);out[f'{k}_s']=np.array([r.u('H',mp+2*i),bone]);out[f'{k}_t']=np.array(tag)
                if idp is not None and ids: out[f'{k}_ids']=np.frombuffer(r.d,'<u2',ids,idp)
                k+=1
    np.savez(f'{O}/{name}.npz',**out);json.dump(dict(n=k,shaders=sh,bones=bones),open(f'{O}/{name}.json','w'))
    print(name,k,'pieces',sum(len(out[f'{i}_f']) for i in range(k)),'triangles',[b[0] for b in bones][:70],'parts',[t for t,_ in at])
