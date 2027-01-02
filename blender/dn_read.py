# Dippin' Donuts' pieces in the rooms' own axes, the floor at 0: x along the front, y to the street (the front at 0, the back at -23.6), z up.
import numpy as np,json
S='/root/projects/axe-native/source/donut/';P=json.load(open(S+'places.json'));FLOOR=-1.12
def turn(q): x,y,z,w=q;return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
# what stands there but came without a model of its own
NAMES={'0xee4745fb':'till','0x42104ce9':'bag','0xc81484d2':'coffee1','0xf5d66055':'coffee2','0x85b647da':'door','0xc883e74f':'toilet','0xfd8a3806':'fridge','0x3dc31836':'tv','0x341d729b':'donut2','0x6e201d39':'donut1','0xe16f99fb':'pan','0xb0effbdd':'counter','0x95c95659':'cooker','0x1a209277':'chair','0x8a805ef9':'chair2','0x9369e341':'maindoor','0x5a1cac20':'stall','0xc843b238':'?1','0x50d213f4':'?2','0xd02abbb2':'?3'}
def places(): return [(NAMES.get(p['name'],p['name']),turn((-p['rot'][0],-p['rot'][1],-p['rot'][2],p['rot'][3])),np.array(p['pos'])-(0,0,FLOOR)) for p in P]
def pieces():
    """name, which of its kind, number, picture, glass or not, corners (n,3,3), their places in the picture (n,3,2; v down)"""
    L=[];c={}
    for p in P:
        n=p['name']
        if n.startswith('0x') or n in('MilosDunkinDonutsCol','MilosDunkinDonutsExterior'): continue
        c[n]=c.get(n,-1)+1;L.append((n,c[n],turn((-p['rot'][0],-p['rot'][1],-p['rot'][2],p['rot'][3])),np.array(p['pos'])))
    for n,i,R,t in L+[('MilosDunkinDonutsExterior',0,np.eye(3),np.zeros(3))]:
        z=np.load(S+n+'.npz');J=json.load(open(S+n+'.json'))
        for k in range(J['n']):
            p=z[f'{k}_pos'][:,:3].astype(float)@R.T+t-(0,0,FLOOR);f=z[f'{k}_f']
            if not len(f): continue
            sh=J['shaders'][z[f'{k}_s'][0]];uv=z[f'{k}_uv0'].astype(float) if f'{k}_uv0' in z.files else np.zeros((len(p),2));yield n,i,k,(sh['tex'] or ['-'])[0],sh['bucket'],p[f],uv[f]
# what the burger place's kitchen lends: the same kind of things, from the owner's other files
B='/root/projects/axe-native/source/king/kit/';KIT=('bs_bm_pos_fastfood2','bs_ab_dinerchair','bs_ind_1_bsfridge','bs_bm_ff_table1','bs_bm_ff_table02','bs_bm_ff_table4','bs_bm_soda_dispence2','bs_bm_chipfryer','bs_gz_burger_cook1','bs_bm_ff_sink1','bs_bm_handtowels')
def lent(n):
    z=np.load(B+n+'.npz');J=json.load(open(B+n+'.json'))
    for k in range(J['n']):
        p=z[f'{k}_pos'][:,:3].astype(float);f=z[f'{k}_f'];sh=J['shaders'][z[f'{k}_s'][0]];uv=z[f'{k}_uv0'].astype(float);yield (sh['tex'] or ['-'])[0],sh['bucket'],p[f],uv[f]
