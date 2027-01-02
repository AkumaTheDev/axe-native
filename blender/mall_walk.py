# What one sees in a shop and could walk through, made solid (mall.py and king.py read this in, once all else is in its place): the files' own solids have the
# walls and floors, but not every counter, seat and shelf. Columns of 8 cm, up to the top that is seen, laid together to boxes.
#   walk(floor, doors [(x,y,deg,width)], drawn [T...], people [(x,y,lx,ly)])
def walk(up,doors,drawn,people):
    G=.08;r=np.random.default_rng(1)
    def pts(T,step):
        a=np.linalg.norm(np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]),axis=1)/2;n=np.minimum(np.ceil(a/step**2).astype(int)+1,200000);i=np.repeat(np.arange(len(T)),n);u,v=r.random(len(i)),r.random(len(i));f=u+v>1;u[f],v[f]=1-u[f],1-v[f]
        return T[i,0]+u[:,None]*(T[i,1]-T[i,0])+v[:,None]*(T[i,2]-T[i,0]),(a/n)[i]
    def faces(L):
        o=[np.array([s for s in L if len(s)==3],float).reshape(-1,3,3)]
        for s in L:
            if len(s)!=3: q=np.array(s,float).reshape(-1,4,3);o+=[q[:,[0,1,2]],q[:,[0,2,3]]]
        return np.concatenate(o)+O_
    band=lambda T,a,b:T[(T[:,:,2].max(1)>up+a)&(T[:,:,2].min(1)<up+b)]
    V=band(np.concatenate(drawn),.3,1.35);q,a=pts(V,.05);m=(q[:,2]>up+.3)&(q[:,2]<up+1.35);q,a=q[m],a[m]
    O=np.append(q[:,:2].min(0)-1,up);N=np.ceil((np.append(q[:,:2].max(0)+1,up+1.5)-O)/G).astype(int)+1;at=lambda p:tuple(np.clip(np.floor((p-O)/G).astype(int),0,N-1).T)
    def taken():
        p,_=pts(band(faces(SOLID),.2,1.4),.05);p=p[((p>O)&(p<O+N*G)).all(1)&(p[:,2]>up+.2)&(p[:,2]<up+1.4)];o=np.zeros(N,bool);o[at(p)]=1;return o
    def wide(o,w):
        for ax,k in enumerate(w):
            b=o.copy()
            for d in range(1,k+1):
                f,g=[slice(None)]*o.ndim,[slice(None)]*o.ndim;f[ax],g[ax]=slice(d,None),slice(None,-d);b[tuple(f)]|=o[tuple(g)];b[tuple(g)]|=o[tuple(f)]
            o=b
        return o
    g=~wide(taken(),(1,1,1))[at(q)];q,a=q[g],a[g];seen=a.sum()
    I=at(q);A_=np.zeros(N[:2]);np.add.at(A_,I[:2],a);Z_=np.full(N[:2],-9.);np.maximum.at(Z_,I[:2],q[:,2]);on=A_>.004
    # the ways in stay open, and where somebody stands; what is for sale is not built in
    X,Y=np.meshgrid(O[0]+(np.arange(N[0])+.5)*G,O[1]+(np.arange(N[1])+.5)*G,indexing='ij')
    for x,y,deg,w in doors: c,s=math.cos(math.radians(deg)),math.sin(math.radians(deg));on&=~((abs((X-x)*c+(Y-y)*s)<w/2+.1)&(abs(-(X-x)*s+(Y-y)*c)<1.5))
    for x,y,lx,ly in people: on&=np.hypot(X-x,Y-y)>.34
    Z_[Z_>up+1.3]=up+2.2
    for b in LOOSE:
        # (up to just under it, if that is not too low to be worth it)
        m=(X>b[0][0]-.05)&(X<b[1][0]+.05)&(Y>b[0][1]-.05)&(Y<b[1][1]+.05)&(Z_>b[0][2]-.009)&(b[1][2]>up)
        if b[0][2]>up+.35: Z_[m]=b[0][2]-.012
        else: on&=~m
    H=np.where(on,np.round((Z_-up)/.05),-1).astype(int);n=0
    for i in range(N[0]):
        for j in range(N[1]):
            h=H[i,j]
            if h<0: continue
            e=j
            while e+1<N[1] and H[i,e+1]==h: e+=1
            k=i
            while k+1<N[0] and (H[k+1,j:e+1]==h).all(): k+=1
            H[i:k+1,j:e+1]=-1;both((O[0]+i*G,O[1]+j*G,up+.02),(O[0]+(k+1)*G,O[1]+(e+1)*G,float(Z_[i:k+1,j:e+1].min())-.001));n+=1
    # can he still come from the door to who works there?
    o=taken()
    for i,(x,y,deg,w) in enumerate(doors[:1]):
        c,s=math.cos(math.radians(deg)),math.sin(math.radians(deg));o[:,:,:]&=~((abs((X-x)*c+(Y-y)*s)<w/2)&(abs(-(X-x)*s+(Y-y)*c)<.5))[:,:,None]
        shut=wide(o[:,:,3:13].any(2),(3,3));mid=V.reshape(-1,3)[:,:2].mean(0);side=1 if (mid[0]-x)*-s+(mid[1]-y)*c>0 else -1;p=np.array((x-s*side*1.2,y+c*side*1.2));reach=np.zeros(N[:2],bool);reach[tuple(((p-O[:2])/G).astype(int))]=1
        reach&=~shut
        while True:
            b=wide(reach,(1,1))&~shut
            if (b==reach).all(): break
            reach=b
        far=[round(float(np.hypot(X[reach]-a_,Y[reach]-b_).min()),1) if reach.any() else None for a_,b_,*_ in people]
    print('P walk',round(float(seen),1),'m2 seen and not solid, now',n,'boxes; from the door he comes to',far,'m from who works there, over',round(float(reach.sum())*G*G),'m2',flush=True)
