# A painted head seen straight on, and which spot of its texture each point of the face is: the three people's eyes are part of one painted
# skin, cut up at seams, so what is painted on a face is painted by where it lies on the head.
import json,struct,numpy as np
from PIL import Image
P='/root/projects/axe-native/'
def load(i):
    b=open(f'{P}source/people/character-{i}.glb','rb').read();n=struct.unpack('<I',b[12:16])[0];g=json.loads(b[20:20+n]);B=b[28+n:]
    def acc(k):
        a=g['accessors'][k];v=g['bufferViews'][a['bufferView']];c={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']];t={5121:np.uint8,5123:np.uint16,5125:np.uint32,5126:np.float32}[a['componentType']]
        o=v.get('byteOffset',0)+a.get('byteOffset',0);s=v.get('byteStride',0) or c*np.dtype(t).itemsize
        return np.stack([np.frombuffer(B,t,c,o+s*j) for j in range(a['count'])])
    p=g['meshes'][0]['primitives'][0];A=p['attributes']
    return acc(A['POSITION']).astype(float),acc(A['TEXCOORD_0']).astype(float),acc(p['indices']).reshape(-1,3).astype(int)
def raster(corners,values,w,h,depth=None):
    """triangles (n,3,2) in pixels, values (n,3,k): the values at every pixel, nearest by the largest depth value (its last column)"""
    out=np.full((h,w,values.shape[2]),np.nan);z=np.full((h,w),-1e9)
    for t,v in zip(corners,values):
        x0,y0=np.floor(t.min(0)).astype(int);x1,y1=np.ceil(t.max(0)).astype(int)+1;x0,y0=max(x0,0),max(y0,0);x1,y1=min(x1,w),min(y1,h)
        if x1<=x0 or y1<=y0: continue
        X,Y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5);a,b,c=t;d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9: continue
        u=((b[0]-X)*(c[1]-Y)-(c[0]-X)*(b[1]-Y))/d;q=((c[0]-X)*(a[1]-Y)-(a[0]-X)*(c[1]-Y))/d;r=1-u-q;e=-1e-6 if depth else -.02
        I=u[...,None]*v[0]+q[...,None]*v[1]+r[...,None]*v[2];ok=(u>=e)&(q>=e)&(r>=e);D=I[...,-1] if depth else np.zeros_like(u)
        s=z[y0:y1,x0:x1];ok&=D>s if depth else True;s[ok]=D[ok];out[y0:y1,x0:x1][ok]=I[ok]
    return out
def front(i,tex,size=900,part=.42):
    """the head from the front; also gives metres per pixel's corner so a pixel is a place"""
    p,uv,tr=load(i);top=p[:,1].max();tall=top-p[:,1].min();s=size/(tall*part);x0=-size/2/s
    c=np.stack([(p[tr][...,0]-x0)*s,(top-p[tr][...,1])*s],-1);I=raster(c,np.concatenate([uv[tr],p[tr]],-1),size,size,True)
    T=np.asarray(tex.convert('RGB')).astype(float);H,W=T.shape[:2];ok=~np.isnan(I[...,0]);U=np.nan_to_num(I)
    img=T[np.clip((U[...,1]*H).astype(int),0,H-1),np.clip((U[...,0]*W).astype(int),0,W-1)];img[~ok]=90
    return Image.fromarray(img.astype(np.uint8)),(s,x0,top)
