# The mall's doors, names, panes and lamps, and the walls the old map had other houses for (mall.py reads this in).
FONT=lambda n:('/root/projects/melting-face-promo/promo/assets/unbounded-900.woff2' if n=='Unbounded' else R+f'source/donut/font/{n}.ttf')
def door(zone,x,y,a,w,fl,leaves=2,z1=2.46):
    """glass leaves in dark frames across an opening along `a`, and a fixed light over them"""
    d=np.array([math.cos(math.radians(a)),math.sin(math.radians(a)),0]);o=np.array([x,y,fl]);half=w/2
    def part(z,p,q,z0,z2,c,t=.025):
        q_=corners((p,-t,z0),(q,t,z2))
        for f,P in q_.items(): P=turned(np.array(P,float),a,o);emit(z,c,P[[[0,1,2],[0,2,3]]],np.zeros((2,3,2)))
    def sheet(z,p,q,z0,z2): P=turned(np.array([(p,0,z0),(q,0,z0),(q,0,z2),(p,0,z2)],float),a,o);emit(z,'GLASS',P[[[0,1,2],[0,2,3]]],np.zeros((2,3,2)))
    for i in range(leaves):
        p,q=-half+.03+i*(w-.06)/leaves,-half+.03+(i+1)*(w-.06)/leaves;z=f'{zone}_{"ab"[i]}'
        part(z,p+.004,p+.07,.02,z1,'DARK');part(z,q-.07,q-.004,.02,z1,'DARK');part(z,p+.07,q-.07,.02,.2,'DARK');part(z,p+.07,q-.07,z1-.08,z1,'DARK');h=q-.16 if i==0 else p+.16;part(z,h-.02,h+.02,.9,1.35,'CHROME',.05);sheet(z,p+.07,q-.07,.2,z1-.08)
    return part,sheet,d
if MID:
    for i,(k,x,y,a,w,fl) in enumerate(DOORS):
        if k: continue
        # an empty unit: shut for good, a board behind its glass
        part,sheet,d=door(f'fit',x,y,a,w,fl) if False else (None,None,None);o=np.array([x,y,fl]);half=w/2
        for z0,z2,c,t in((0,3.36,'SEAT2',.03),):
            for f,P in corners((-half,-t,z0),(half,t,z2)).items(): P=turned(np.array(P,float),a,o);emit('out',c,P[[[0,1,2],[0,2,3]]],np.zeros((2,3,2)))
        side=1 if np.dot(np.array([-math.sin(math.radians(a)),math.cos(math.radians(a))]),np.array([-x,62-y]))>0 else -1
        P=turned(np.array([(-half,-.05,0),(half,-.05,0),(half,.05,0),(-half,.05,0),(-half,-.05,3.36),(half,-.05,3.36),(half,.05,3.36),(-half,.05,3.36)],float),a,o);F=[(0,1,5),(0,5,4),(2,3,7),(2,7,6)];tri(P[F])
        n=np.array([-math.sin(math.radians(a)),math.cos(math.radians(a)),0])*side;g=a+(180 if side>0 else 0)
        letters('out','OPENING','WHITE',o+n*.032+(0,0,1.62),g,.20 if w<2 else .26,FONT('Unbounded'),.02);letters('out','SOON','WHITE',o+n*.032+(0,0,1.32),g,.20 if w<2 else .26,FONT('Unbounded'),.02)
    for k,x,y,a,w,fl in DOORS:
        if not k: continue
        side=1 if np.dot(np.array([-math.sin(math.radians(a)),math.cos(math.radians(a))]),np.array([-x,62-y]))>0 else -1;n=np.array([-math.sin(math.radians(a)),math.cos(math.radians(a)),0])*side;cell,f,size,_,_=LOOK[k]
        # out from the wall over the door, as far as the wall itself stands out there
        # (both its ends stand as far out as the wall does there; where the wall turns away the name keeps to the door's side of the corner)
        al=np.array([math.cos(math.radians(a)),math.sin(math.radians(a)),0]);half=dict(nail=3.43,moon=3.41,foot=4.02,sat=3.78,dyor=2.1,gm=2.37,ice=3.94,dip=4.62,sfc=2.04,bags=3.13,ape=3.55)[k]/2+.1;best=None
        for go in sorted(np.arange(-2.4,2.41,.1),key=abs):
            H=[HIT.ray_cast(Vector(np.array([x,y,fl+3.9+dz])+al*(go+e*half)+n*3),Vector(-n),4)[0] for e in(-1,-.5,0,.5,1) for dz in(.05,size*.6)]
            if any(h is None for h in H): continue
            o=np.array([(np.array(h)-(x,y,0))@n for h in H]);e=np.repeat((-1,-.5,0,.5,1),2);m,c=np.polyfit(e*half,o,1);r=(o-m*e*half-c)
            if best is None or np.ptp(r)+.02*abs(go)<best[0]: best=(np.ptp(r)+.02*abs(go),go,m,c+r.max())
        _,go,m,c=best;at=np.array([x,y,fl+3.9])+al*go+n*c;n2=n-al*m;n2/=np.linalg.norm(n2);g=math.degrees(math.atan2(n2[0],-n2[1]));print('P name at',k,[round(float(v),3) for v in best],round(g,1),flush=True)
        wide=letters('names',NAMES[k],cell,at+n2*.10,g,size,FONT(f),.09);print('P name',k,round(wide,2),'m at',at.round(2).tolist(),flush=True)
    # the back of the house, where the old map had another one leaning on it: a wall from corner to corner but for the passage
    t='bt1_04_rsn_rls_mainwall_0001' if KIND.get('bt1_04_rsn_rls_mainwall_0001',{}).get('kind')=='own' else 'ggg2422'
    for x0,x1,z0,z1 in((-53.5,-4.6,-2,11.1),(4.6,53.4,-2,11.1),(-4.6,4.6,3.4,11.1),(-53.5,53.4,11.1,16.6)):
        P=np.array([(x1,123.5,z0),(x0,123.5,z0),(x0,123.5,z1),(x1,123.5,z1)],float);T=P[[[0,1,2],[0,2,3]]];T,_=fine(T,T[:,:,[0,2]],6);emit('out','textuayyyyyydo' if z1<12 else t,T,np.stack([T[:,:,0]/4,-T[:,:,2]/4],2));tri(P[[[0,1,2],[0,2,3]]])
    # the moving stairs' slope
    for s,y0,y1 in((1,53.0,62.1),(-1,80.0,70.9)): P=np.array([(-1.62,y0,.0),(1.62,y0,.0),(1.62,y1,5.62),(-1.62,y1,5.62),(1.62,y1+s*.4,5.63),(-1.62,y1+s*.4,5.63)]);tri(P[[[0,1,2],[0,2,3],[3,2,4],[3,4,5]]])
    # ---- the car park before it: y -38.5 (the road) to the front; bays of 2.5 x 5, ways in and out at x = -36 and 36 (Roads.MallWay)
    G0=-.012
    def flat(t,x0,x1,y0,y1,z=G0,k=4,hard=True):
        P=np.array([(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],float)[[[0,1,2],[0,2,3]]]
        if hard: tri(P)
        T,_=fine(P,P[:,:,:2],8);emit('out',t,T,T[:,:,:2]/k)
    def line(x0,x1,y0,y1,c='WHITE'): P=np.array([(x0,y0,G0+.008),(x1,y0,G0+.008),(x1,y1,G0+.008),(x0,y1,G0+.008)],float)[[[0,1,2],[0,2,3]]];emit('fit',c,P,np.zeros((2,3,2)))
    def kerb(x0,x1,y0,y1,h=.13,c='CREAM'):
        for f,P in corners((x0,y0,G0-.05),(x1,y1,G0+h)).items():
            if f!='-z': emit('fit',c,np.array(P,float)[[[0,1,2],[0,2,3]]],np.zeros((2,3,2)))
        both((x0,y0,G0-.05),(x1,y1,G0+h))
    HEDGE=next((c for c in KIND if KIND[c]['kind'] in('own','cell') and any(w in c for w in('hedge','bush','grass'))),'LEAF')
    def hedge(x0,x1,y0,y1):
        kerb(x0,x1,y0,y1);lo,hi=(x0+.15,y0+.15,G0+.1),(x1-.15,y1-.15,G0+.72)
        for f,P in corners(lo,hi).items():
            if f=='-z': continue
            P=np.array(P,float);T=P[[[0,1,2],[0,2,3]]];a,b={'x':(1,2),'y':(0,2),'z':(0,1)}[f[1]];T,_=fine(T,T[:,:,[a,b]],6);emit('out',HEDGE,T,np.stack([T[:,:,a],-T[:,:,b]],2)/1.2)
        both(lo,hi)
    WAY=(-36,36)
    flat('tarmac',-58,58,-38.5,-3.2);flat('tarmac',-58,-53.2,-3.2,127.5);flat('tarmac',53.2,58,-3.2,127.5);flat('tarmac',-53.2,53.2,123.3,127.5)
    flat('ch1_07_rsn_mc_ground_0001',-53.2,53.2,-3.2,3.4,G0+.006)
    # the corners between the front and the walls that stand back from it
    for x0,x1 in((-53.2,-20),(20,53.2)): flat('ch1_07_rsn_mc_ground_0001',x0,x1,3.4,15,-.035)
    def bays(y0,y1,back):
        # (a bay is there where no way runs through the row)
        for i in range(-22,23):
            x=i*2.5;free=lambda q:abs(q)<3.2 or any(abs(q-w)<4.6 for w in WAY)
            if not free(x-1.25) or not free(x+1.25): line(x-.05,x+.05,y0,y1)
    bays(-36.9,-32,0);bays(-25,-15.2,0);bays(-8.2,-3.4,0)
    for x0,x1 in((-40.5,-3.4),(3.4,40.5)):
        # between the ways and the walk, and outside the ways
        a,b=(x0+9.1,x1) if x0<0 else (x0,x1-9.1);line(a,b,-20.15,-20.05)
    line(-56,-40.6,-20.15,-20.05);line(40.6,56,-20.15,-20.05)
    for x0,x1 in((-57.8,-41.2),(-30.8,-3.6),(3.6,30.8),(41.2,57.8)): hedge(x0,x1,-38.3,-37.1)
    # the walk from the road to the front: stripes over the lanes, and the lanes' middle lines
    for y0,y1 in((-31.6,-25.4),(-14.8,-8.6)):
        for i in range(6): x=-2.6+i*.95;line(x,x+.5,y0,y1)
        for i in range(-13,14):
            x=i*4
            if abs(x)>5: line(x-.9,x+.9,(y0+y1)/2-.05,(y0+y1)/2+.05)
    for w in WAY: [line(w-.05,w+.05,y,y+1.6) for y in(-37.6,-34.4,-23,-19.4)]
    # islands at the ends of the double row: hedges, and the lamp posts down its middle
    ISLE=[(x,-20.1) for x in(-57,-41.2,-30.8,-4.4,4.4,30.8,41.2,57)]
    for x,y in ISLE: hedge(x-.55,x+.55,y-4.7,y+4.7)
    for x in(-49,-17.5,17.5,49):
        pot([(.0,0),(.22,0),(.22,.5),(.075,.6),(.055,6.6),(0,6.6)],'DARK',(x,-20.1,G0),10);both((x-.2,-20.3,G0),(x+.2,-19.9,6.5))
        for s in(-1,1): bx((-.07,0,6.45),(.07,1.5,6.53),'DARK',(x,-20.1,G0),0 if s>0 else 180);bx((-.17,1.1,6.38),(.17,1.9,6.47),'DARK',(x,-20.1,G0),0 if s>0 else 180);bx((-.13,1.15,6.365),(.13,1.85,6.379),'GLOWW',(x,-20.1,G0),0 if s>0 else 180)
    for i,x in enumerate((-2.62,2.58)): door(f'door_{i}',x,123.4,0,3.1,0)
else:
    if KEY=='foot': c=KIND['untitle2414142sssd-1']['at'];T=np.array([(-42.74,83.25,.75),(-42.74,86.45,.75),(-42.74,86.45,3.95),(-42.74,83.25,3.95)]);U=np.array([(0,1),(1,1),(1,0),(0,0)],float);emit('in','untitle2414142sssd-1',T[[[0,1,2],[0,2,3]]],U[[[0,1,2],[0,2,3]]])
    k,x,y,a,w,fl=next(d for d in DOORS if d[0]==KEY);part,sheet,d=door('door_0',x,y,a,w,fl,2,2.3 if STREET else 2.46)
    if not STREET:
        for p,q,z0,z2 in((-w/2,w/2,2.49,2.56),(-w/2,w/2,3.28,3.35),(-w/2,-w/2+.03,0,3.35),(w/2-.03,w/2,0,3.35)): part('in',p,q,z0,z2,'DARK',.04)
        sheet('in',-w/2+.03,w/2-.03,2.56,3.28);lo=turned(np.array([(-w/2,-.04,2.5),(w/2,.04,2.5)],float),a,(x,y,fl));P=turned(np.array([(-w/2,0,2.49),(w/2,0,2.49),(w/2,0,3.4),(-w/2,0,3.4)],float),a,(x,y,fl));tri(P[[[0,1,2],[0,2,3]]])
GLOW=[c for c in CELL if CELL[c] and KIND[c]['kind']!='own'];SCREENS=[(c,v) for c,v in(('GLOWW',3.0),('GLOWR',(1.9,.5,.5)),('GLOWG',(.5,1.8,.9)),('GLOWB',(.7,1.5,2)),('GLOWP',(1.9,.7,1.3)),('GLOWO',(1.9,.95,.5)),('GLOWY',(1.9,1.5,.7)))]
SCREENS+=[(c,2.6) for c in GLOW if any(w in c for w in('light','lamp','white_full','led_','_emis')) and KIND[c]['page']!='sign'];SCREENS+=[(c,1.5) for c in GLOW if c in('52sadafg','52sada221fg','241sa','xj_bsad01','xj_bsad02','xj_bsad03','xj_bsad04','untitled-1','untistarrrtled-1','untitle','donutmenu2l','444donutmenu2l','donutmenul','445donutmenu2l','phone1','phone2','phone3','phone6','phoen4','phone')]
print('P shines',[c for c,_ in SCREENS[7:]],flush=True)
def LIGHTS():
    if MID:
        for x in np.arange(-50,51,6.0):
            for y in np.arange(4,122,6.0):
                for z in(.5,6.1):
                    h=HIT.ray_cast(Vector((x,y,z+.6)),Vector((0,0,1)),5.2);g=HIT.ray_cast(Vector((x,y,z+.3)),Vector((0,0,-1)),1)
                    if h[0] and g[0] and h[0].z-z<5.4 and any(HIT.ray_cast(Vector((x,y,z+1)),Vector((math.cos(b),math.sin(b),.25)),60)[0] is None for b in np.arange(0,6.28,.13)): lamp(f'a{x}{y}{z}','AREA',W(x,y,h[0].z-.12),60,(1,.93,.82),shape='SQUARE',size=.8)
    else:
        _,f,_,col,k=LOOK[KEY];Q=Z.reshape(-1,3);lo,hi=Q.min(0),Q.max(0);n=0;fl=next(d[5] for d in DOORS if d[0]==KEY)
        for x in np.arange(lo[0]+1.4,hi[0]-.8,3.3):
            for y in np.arange(lo[1]+1.4,hi[1]-.8,3.3):
                g=HIT.ray_cast(Vector((x,y,fl+1.9)),Vector((0,0,-1)),2.4);h=SEEN.ray_cast(Vector((x,y,fl+2.0)),Vector((0,0,1)),6)
                if g[0] and h[0] and h[0].z-fl>2.2: n+=1;t=h[0].z-fl;lamp(f'a{n}','AREA',W(x,y,h[0].z-.10),62*k*(t/3.3)**1.4,col,shape='RECTANGLE',size=.9,size_y=1.6)
        print('P lamps',n,flush=True)
