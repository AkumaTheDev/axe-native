# The glow of the four buttons, blurred exactly as Axe's page has it (its app.css: drop-shadow and box-shadow), for Game/Shaders/Key.shader. The lines
# themselves are not in here; the shader works them out for the screen's own pixels.   python3 keys.py <Textures dir>
# Top row, a cell for each of cross, triangle, square, circle, 88 css px wide: r blur 2 of the lines, g blur 5, b blur 10 of lines and g together.
# Below left, 184 css px wide, the round button itself: r blur 10, g 23, b 7, and a 8 of its inside.
import sys,numpy as np
from PIL import Image
N=256
def grid(w): a=((np.arange(N)+.5)/N-.5)*w;return np.meshgrid(a,a)
def seg(x,y,pts):
    d=np.full(x.shape,1e9)
    for (ax,ay),(bx,by) in zip(pts,pts[1:]+pts[:1]):
        t=np.clip(((x-ax)*(bx-ax)+(y-ay)*(by-ay))/((bx-ax)**2+(by-ay)**2),0,1);d=np.minimum(d,np.hypot(x-ax-t*(bx-ax),y-ay-t*(by-ay)))
    return d
def blur(a,s):
    n=int(np.ceil(s*4));k=np.exp(-np.arange(-n,n+1)**2/(2*s*s));k/=k.sum();a=np.pad(a,n)
    for ax in(0,1): a=np.apply_along_axis(lambda r:np.convolve(r,k,'same'),ax,a)
    return a[n:-n,n:-n]
X=[(3.73,1.47),(12,9.74),(20.27,1.47),(22.53,3.73),(14.26,12),(22.53,20.27),(20.27,22.53),(12,14.26),(3.73,22.53),(1.47,20.27),(9.74,12),(1.47,3.73)]
box=lambda x,y,h:abs(np.maximum(abs(x-12),abs(y-12))-h);ring=lambda x,y,h:abs(np.hypot(x-12,y-12)-h)
shapes=[(.52,1.57,lambda x,y:seg(x,y,X)),(.62,1.32,lambda x,y:np.minimum(seg(x,y,[(12,.7),(2.21,17.65),(21.79,17.65)]),seg(x,y,[(12,6.88),(7.57,14.56),(16.43,14.56)]))),
        (.52,1.57,lambda x,y:np.minimum(box(x,y,9.5),box(x,y,5.8))),(.74,1.11,lambda x,y:np.minimum(ring(x,y,9.5),ring(x,y,5.8)))]
out=np.zeros((2*N,4*N,4));out[:N,:,3]=1
px=N/88;x,y=grid(88)
for i,(size,w,f) in enumerate(shapes):
    u=size*42/24;g=np.clip(.5-(f(x/u+12,y/u+12)-w/2)*u*px,0,1);s5=blur(g,5*px)
    out[:N,i*N:(i+1)*N,0]=blur(g,2*px);out[:N,i*N:(i+1)*N,1]=s5;out[:N,i*N:(i+1)*N,2]=blur(g+(1-g)*s5,10*px)
px=N/184;x,y=grid(184);d=np.hypot(x,y);disc=lambda r:np.clip(.5-(d-r)*px,0,1)
for c,(r,s) in enumerate(((22,10),(22,23),(22,7),(21,8))): out[N:,:N,c]=np.pad(blur(disc(r),s*px),0)*np.clip((91-d)/8,0,1)
Image.fromarray((out*255+.5).astype('uint8'),'RGBA').save(sys.argv[1]+'/hud_keys.png')
print([round(float(v),3) for v in out[N+N//2,N//2]],[round(float(out[:N,i*N:(i+1)*N,1].max()),2) for i in range(4)])
