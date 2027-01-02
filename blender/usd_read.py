# NVIDIA's free objects (Hugging Face: nvidia/USDCraft-10K, nvidia/USDCraft-Daily-10K, Apache 2.0) -> plain pieces.
#   python usd_read.py <folder with the usd reader> <out folder> <file.usdc>...   -> <out>/<name>.npz: {k}_T (n,3,3 metres, z up), {k}_c colour 0..1 (sRGB), {k}_m (metal, rough, opacity), {k}_n name
import sys,os;sys.path.insert(0,sys.argv[1])
import numpy as np
from pxr import Usd,UsdGeom,UsdShade
def look(prim):
    m,_=UsdShade.MaterialBindingAPI(prim).ComputeBoundMaterial();c=(.6,.6,.6);v=dict(metallic=0.,roughness=.5,opacity=1.);pic=''
    if m:
        for q in Usd.PrimRange(m.GetPrim()):
            s=UsdShade.Shader(q)
            if not s: continue
            for i in s.GetInputs():
                n=i.GetBaseName();x=i.Get()
                if n in('diffuseColor','diffuse_color_constant','base_color') and x is not None: c=tuple(x)[:3]
                elif n in v and isinstance(x,(int,float)): v[n]=float(x)
                elif n=='metallic_constant': v['metallic']=float(x)
                elif n=='reflection_roughness_constant': v['roughness']=float(x)
                elif n=='opacity_constant': v['opacity']=float(x)
                elif n=='file' and x is not None: pic=x.path
    else:
        d=UsdGeom.Gprim(prim).GetDisplayColorAttr().Get()
        if d: c=tuple(d[0])
    return c,v,pic
for f in sys.argv[3:]:
    st=Usd.Stage.Open(f);X=UsdGeom.XformCache();u=UsdGeom.GetStageMetersPerUnit(st);up=UsdGeom.GetStageUpAxis(st);out={};k=0;n=0;pics=set()
    for p in st.Traverse():
        if not p.IsA(UsdGeom.Mesh): continue
        g=UsdGeom.Mesh(p);pts=g.GetPointsAttr().Get()
        if not pts or UsdGeom.Imageable(p).ComputePurpose() in('guide','proxy') or UsdGeom.Imageable(p).ComputeVisibility()=='invisible': continue
        pts=np.array(pts,float);M=np.array(X.GetLocalToWorldTransform(p));pts=(np.c_[pts,np.ones(len(pts))]@M)[:,:3]*u
        if up=='Y': pts=pts[:,[0,2,1]]*(1,-1,1)
        ct=np.array(g.GetFaceVertexCountsAttr().Get());ix=np.array(g.GetFaceVertexIndicesAttr().Get());at=np.r_[0,np.cumsum(ct)[:-1]];tri=[]
        for c in np.unique(ct):
            b=at[ct==c]
            for j in range(1,c-1): tri.append(np.c_[ix[b],ix[b+j],ix[b+j+1]])
        t=np.concatenate(tri);part=[(p,t)]
        T=pts[t]
        if np.linalg.det(M[:3,:3])<0: T=T[:,::-1]
        subs=UsdShade.MaterialBindingAPI(p).GetMaterialBindSubsets()
        if subs: print('  in parts:',p.GetName(),len(subs))
        c,v,pic=look(p);c=np.clip(np.array(c,float),0,1);c=np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
        if pic: pics.add(pic)
        out[f'{k}_T']=T.astype('f4');out[f'{k}_c']=c;out[f'{k}_m']=np.array([v['metallic'],v['roughness'],v['opacity']]);out[f'{k}_n']=np.array(p.GetPath().pathString);k+=1;n+=len(T)
    nm=os.path.basename(f)[:-5];os.makedirs(sys.argv[2],exist_ok=True);np.savez_compressed(f'{sys.argv[2]}/{nm}.npz',**out)
    if k: q=np.concatenate([out[f'{i}_T'].reshape(-1,3) for i in range(k)]);print(nm,k,'meshes',n,'triangles',q.min(0).round(3).tolist(),q.max(0).round(3).tolist(),pics or '')
    else: print(nm,'EMPTY')
