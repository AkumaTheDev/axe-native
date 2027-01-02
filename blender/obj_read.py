# NVIDIA's free kitchen things (Hugging Face: nvidia/PhysicalAI-Robotics-Manipulation-Objects-Kitchen-MJCF, CC BY 4.0, made by Lightwheel): one thing = a folder of parts already in their places, one picture
import os,glob
import numpy as np
O='/root/projects/axe-native/source/nvidia/open/'
def obj(path):
    v=[];t=[];f=[]
    for l in open(path,errors='replace'):
        if l.startswith('v '): v.append(l.split()[1:4])
        elif l.startswith('vt '): t.append(l.split()[1:3])
        elif l.startswith('f '):
            q=[x.split('/') for x in l.split()[1:]]
            for i in range(1,len(q)-1): f.append([(int(a[0])-1,int(a[1])-1 if len(a)>1 and a[1] else 0) for a in(q[0],q[i],q[i+1])])
    v=np.array(v,float);t=np.array(t,float) if t else np.zeros((1,2));f=np.array(f).reshape(-1,3,2);u=t[f[:,:,1]];return v[f[:,:,0]],np.stack([u[:,:,0],1-u[:,:,1]],-1)
def thing(d):
    """corners (n,3,3), places in the picture (n,3,2; v down), glass or not (n), the picture's path; stands on the floor, its middle at 0"""
    T=[];U=[];G=[];p=glob.glob(O+d+'/visual*/T_BC001.png')
    for f in sorted(glob.glob(O+d+'/visual*/*.obj')): a,u=obj(f);T.append(a);U.append(u);G.append(np.full(len(a),'Clear' in f))
    T=np.concatenate(T);q=T.reshape(-1,3);T=T-[(q[:,0].min()+q[:,0].max())/2,(q[:,1].min()+q[:,1].max())/2,q[:,2].min()];return T,np.concatenate(U),np.concatenate(G),p[0] if p else None
