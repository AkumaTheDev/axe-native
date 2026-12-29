# The store pack's objects, with the Zabubus pictures on them, made ready one by one (glb), and what can be carried taken out alone:
# the closed and the open box, both cartons, the bag, the tube, the tray.   blender -b --python store.py -- [names]
import bpy,json,os,sys
from collections import defaultdict
from mathutils import Vector
S='/root/projects/axe-native/source/store/';O=S+'ready/';os.makedirs(O,exist_ok=True);IX=json.load(open(S+'tex.json'));LOW={k.lower():v for k,v in IX.items()}
def picture(o,t):
    a=LOW.get((o+'/'+t).lower()) or next((v for k,v in LOW.items() if k.split('/')[1]==t.lower()),None);return a and S+'tex/'+a+'.png'
def read(n): return json.load(open(S+'json/'+n+'.json'))
def parts(G,want):
    # what hangs together, by place, of the pieces with these pictures
    L={}
    def r(k):
        while L.setdefault(k,k)!=k: L[k]=L[L[k]];k=L[k]
        return k
    F=[]
    for i,g in enumerate(G):
        if not want(g): continue
        K=[tuple(round(c*300) for c in p) for p in g['v']]
        for a in range(0,len(g['idx']),3): t=g['idx'][a:a+3];x=r(K[t[0]]);L[r(K[t[1]])]=x;L[r(K[t[2]])]=x;F.append((i,t,K[t[0]]))
    D=defaultdict(list)
    for i,t,k in F: D[r(k)].append((i,t))
    return list(D.values())
def span(G,F): P=[G[i]['v'][x] for i,t in F for x in t];return [min(p[k] for p in P) for k in range(3)],[max(p[k] for p in P) for k in range(3)]
def make(name,src,G,F=None):
    bpy.ops.wm.read_factory_settings(use_empty=True);F=F or [(i,g['idx'][a:a+3]) for i,g in enumerate(G) for a in range(0,len(g['idx']),3)];lo,hi=span(G,F);mid=((lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]);by=defaultdict(list)
    for i,t in F:
        if len(set(t))==3: by[i].append(t)
    obs=[]
    for i,T in by.items():
        g=G[i];use={x:k for k,x in enumerate(sorted({x for t in T for x in t}))};me=bpy.data.meshes.new(name);me.from_pydata([[c-m for c,m in zip(g['v'][x],mid)] for x in use],[],[[use[x] for x in t] for t in T]);u=me.uv_layers.new(name='UVMap');uvs=[]
        for t in T:
            # a sign laid on back to front is turned round
            A,B,C=[g['uv'][x] for x in t];p,q,r=[Vector(g['v'][x]) for x in t];back=((B[0]-A[0])*(C[1]-A[1])-(B[1]-A[1])*(C[0]-A[0]))*((q-p).cross(r-p).dot(Vector(g['n'][t[0]])))>0 and 'boxbottom' in g['tex']
            for x in t: uvs+=[(1-g['uv'][x][0]) if back else g['uv'][x][0],1-g['uv'][x][1]]
        u.data.foreach_set('uv',uvs);me.normals_split_custom_set([g['n'][x] for t in T for x in t])
        m=bpy.data.materials.new(g['tex'][:40] or 'plain');m.use_nodes=True;n=m.node_tree;b=n.nodes['Principled BSDF'];b.inputs['Roughness'].default_value=.55;p=picture(src,g['tex']) if g['tex'] else None
        if p and os.path.exists(p):
            q=n.nodes.new('ShaderNodeTexImage');q.image=bpy.data.images.load(p,check_existing=True);n.links.new(q.outputs[0],b.inputs[0])
            if any(k in g['shader'] for k in('alpha','cutout','decal','glass')): n.links.new(q.outputs[1],b.inputs['Alpha'])
        me.materials.append(m);o=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(o);obs.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]
    if len(obs)>1: bpy.ops.object.join()
    bpy.ops.export_scene.gltf(filepath=O+name+'.glb',export_format='GLB',use_selection=True,export_yup=True);print('O',name,'tris',sum(map(len,by.values())),'size',[round(b-a,2) for a,b in zip(lo,hi)],os.path.getsize(O+name+'.glb')//1000,'kB',flush=True)
def carry():
    lid=lambda g:'meth' in g['tex'].lower()
    G=read('cookies_shelf2');F=[f for p in parts(G,lid) for f in p];lo,hi=span(G,F);print('O shelf boxes',[round(x,2) for x in lo+hi]);cx=(lo[0]+hi[0])/2
    one=[(i,t) for i,t in F if sum(G[i]['v'][x][0] for x in t)/3<cx] if hi[0]-lo[0]>1 else F;make('box_shut','cookies_shelf2',G,one)
    G=read('cookies_table_1');F=[f for p in parts(G,lambda g:lid(g) or g['tex'] in('c1','c_txt')) for f in p];make('box_open','cookies_table_1',G,F)
    for n,src in(('carton_name','cookies_shelfint1'),('carton_sign','cookies_shelfint2')):
        G=read(src);C=[]
        for p in parts(G,lambda g:True):
            V=[G[i]['uv'][x][1] for i,t in p for x in t];lo,hi=span(G,p);s=[b-a for a,b in zip(lo,hi)]
            if min(v%1 for v in V)>.41 and min(s)>.15: C.append((len(p),s,p))
        print('O',src,'cartons',len(C),[(c[0],[round(x,2) for x in c[1]]) for c in C[:6]])
        if C: make(n,src,G,max(C,key=lambda c:(c[1][0]*c[1][1]*c[1][2]<.5,c[1][0]*c[1][1]*c[1][2]))[2])
    for n,src in(('bag','cookies_bag'),('tube','cookies_proll'),('tray','cookies_plate')): make(n,src,read(src))
A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
if not A: carry()
for n in A: make(n,n,read(n))
