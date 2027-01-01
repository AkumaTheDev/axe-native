# Where things stand in a map file of the owner's (.ymap, .ytyp): every entity whose name is known.   python3 -I places.py <stream folder>
import sys,os,struct,json;sys.path.insert(0,'/root/projects/axe-native/blender')
from rsc import R
def joaat(s):
    h=0
    for c in s.lower().encode(): h=(h+c)&0xffffffff;h=(h+(h<<10))&0xffffffff;h^=h>>6
    h=(h+(h<<3))&0xffffffff;h^=h>>11;return (h+(h<<15))&0xffffffff
d=sys.argv[1];names={joaat(f.rsplit('.',1)[0]):f.rsplit('.',1)[0] for f in os.listdir(d)}
out=[]
for f in sorted(os.listdir(d)):
    if not f.endswith(('.ymap','.ytyp')): continue
    try: r=R(d+'/'+f)
    except Exception as e: print(f,repr(e)[:80]);continue
    D=r.d
    for a in range(0,len(D)-128,16):
        h=struct.unpack_from('<I',D,a+8)[0];p=struct.unpack_from('<4f',D,a+32);q=struct.unpack_from('<4f',D,a+48);s=struct.unpack_from('<2f',D,a+64)
        if h and abs(sum(x*x for x in q)-1)<1e-3 and .01<s[0]<20 and .01<s[1]<20 and all(abs(x)<9000 for x in p[:3]) and p[3]==0:
            out.append(dict(file=f,name=names.get(h,hex(h)),pos=p[:3],rot=q,scale=s));print(f,names.get(h,hex(h)),[round(x,3) for x in p[:3]],[round(x,4) for x in q],[round(x,2) for x in s])
json.dump(out,open(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(d))))+'/places.json','w'))
