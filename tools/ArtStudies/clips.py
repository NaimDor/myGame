# Animation studies: every move as a function from time to a pose. Run through sculpt.py.
SHARP=.42; HQ=True; GPU=bool(os.environ.get('GPU'))
E_=lambda t:(lambda t:t*t*(3-2*t))(max(0,min(1,t)))
def key(t,ks):          # smooth value through (time, value) keys
    if t<=ks[0][0]: return np.asarray(ks[0][1],float)
    for (t0,v0),(t1,v1) in zip(ks,ks[1:]):
        if t<=t1: u=E_((t-t0)/(t1-t0)); return np.asarray(v0,float)*(1-u)+np.asarray(v1,float)*u
    return np.asarray(ks[-1][1],float)
def euler(M): return tuple(Matrix(M.tolist()).to_euler())
def biped(d,x=0,y=0,z=0,lean=0,side=0,twist=0,feet=((0,0,0,0),)*2,hands=(None,None),hr=(.02,0,0),hk=.35,sway=0,lift=0,sw=0,sb=0,crouch=0):
    s=d['slim']; lg=.47*d['leg']; ar=d['arm']; te=(lean,side,twist); M=rotm(te); pe=V3(x,.03+y,lg+.05+z-crouch); ch=pe+M@V3(0,-.035,.30)
    J=dict(pelvis=pe,chest=ch,mid=(pe+ch)/2,te=te,w=0.,quad=False,clip=True,legs=[],arms=[],sw=sw,sb=sb)
    for i,sg in enumerate((-1,1)):
        dx,dy,dz,pi_=feet[i]; hip=pe+M@V3(.084*s*sg,-.01,-.03); an=V3(.115*sg+dx,.035+dy,.075+dz); kn,an=ik(hip,an,lg*.52,lg*.52,(.10*sg,-1,.25)); f=rotm((pi_,0,0))@V3(.035*sg,-.135,-.040); J['legs'].append((hip,kn,an,an+f))
        sh=ch+M@V3(.125*s*sg,-.005,.075); h=hands[i]; t=sh+M@(V3(.115*sg,-.095,-.275)*ar) if h is None else ch+M@np.asarray(h,float); el,wr=ik(sh,t,.190*ar,.170*ar,M@V3(.45*sg,.8,-.45)); J['arms'].append((sh,el,wr,nv(nv(wr-el)+M@V3(-.10*sg,-.25,0))))
    J['neck']=ch+M@V3(0,-.005,.13); hs=d['hs']; Mh=rotm(tuple(k*hk for k in te)); J['head']=J['neck']+M@V3(0,-.010,.04)+Mh@V3(0,-.025,.04+.255*hs); J['hrot']=euler(Mh@rotm(hr))
    L=d['tail']; b=pe+M@V3(0,.12,-.02); T=[b]
    for k,q in enumerate(((.07,.17,-.05),(.25,.30,.03),(.43,.33,.27),(.47,.27,.56),(.36,.20,.78)),1): q=V3(*q)*L; q=rotm((-lift*.20*k,0,sway*(.4+.18*k)))@q; q=b+rotm((lean*.4,0,0))@q; q[2]=max(q[2],.10); T.append(q)
    J['tail']=T; return J
def quad(d,z=0,pt=0,bn=0,L=.235,front=((0,0),)*2,hind=((0,0),)*2,ho=(0,0,0),hr=(-.05,0,.15),tail=lambda k:(0,0,0),x=0,fly=False,sw=0):
    s=d['slim']; lg=.36*d['leg']; zz=lg+.09+z; B=lambda y,q=0,xx=0:V3(xx+x,y*math.cos(pt)-q*math.sin(pt),zz+bn*(1-(y/.24)**2)+y*math.sin(pt)+q*math.cos(pt))
    J=dict(pelvis=B(L),chest=B(-L),mid=B(0,.02),te=(1.35,0,0),w=1.,quad=True,clip=True,fly=fly,sw=sw,legs=[],arms=[])
    for i,sg in enumerate((-1,1)):
        sh=B(-L-.06,-.03,.085*s*sg); dy,dz=front[i]; t=V3(.085*sg+x,-L-.11+dy,.050+dz); el,wr=ik(sh,t,lg*.60,lg*.62,(0,1,-.1)); J['arms'].append((sh,el,wr,nv(V3(.02*sg,-1,-.15-dz*6))))
        hp=B(L+.01,-.02,.088*s*sg); dy,dz=hind[i]; t=V3(.095*sg+x,L+.06+dy,.085+dz); kn,an=ik(hp,t,lg*.62,lg*.62,(.15*sg,-1,.1)); J['legs'].append((hp,kn,an,an+nv(V3(.02*sg,-1,-.35-dz*6))*.125))
    n=B(-L-.15,.10); J['neck']=n; hs=d['hs']; J['head']=n+V3(0,-.150*hs-.02,.170*hs)+V3(*ho); J['hrot']=hr; T=d['tail']; b=B(L+.15,.03); J['tail']=[b]+[b+V3(.03*k,.200*k*T,.045*k)+V3(*tail(k)) for k in (1,2,3,4,5)]; return J
def blend(A,B,t):
    o=dict(A); 
    for k in ('pelvis','chest','mid','neck','head'): o[k]=A[k]*(1-t)+B[k]*t
    o['te']=tuple(x*(1-t)+y*t for x,y in zip(A['te'],B['te'])); o['hrot']=tuple(x*(1-t)+y*t for x,y in zip(A['hrot'],B['hrot'])); o['w']=A['w']*(1-t)+B['w']*t; o['quad']=o['w']>.98; o['fly']=False; o['sw']=0
    for k in ('legs','arms'): o[k]=[tuple(x*(1-t)+y*t if i<3 or k=='legs' else nv(x*(1-t)+y*t) for i,(x,y) in enumerate(zip(p,q))) for p,q in zip(A[k],B[k])]
    o['tail']=[x*(1-t)+y*t for x,y in zip(spline(A['tail'],5),spline(B['tail'],5))]; return o
def step(q,A,up,st=.5):  # one foot of a walk: slides back on the ground, then swings forward
    q%=1
    if q<st: return -A+2*A*q/st,0
    r=(q-st)/(1-st); return A-2*A*E_(r),up*math.sin(math.pi*r)
def blink(t,at,w=.045): return max(0,1-abs(t-at)/w)
def star(p,s,R):
    V=[];n=5
    for i in range(10): u=i*tau/10; k=s*(1 if i%2==0 else .45); V.append((k*math.sin(u),0,k*math.cos(u)))
    V+=[(0,-s*.35,0),(0,s*.35,0)]; F=[(i,(i+1)%10,10) for i in range(10)]+[((i+1)%10,i,11) for i in range(10)]; me=bpy.data.meshes.new('st'); me.from_pydata(V,[],F); o=bpy.data.objects.new('st',me); S.collection.objects.link(o); o.data.materials.append(mat('ffd23f',.3,emit=.9)); o.parent=R; o.location=p; b=o.modifiers.new('b','BEVEL'); b.width=s*.10; b.segments=3
def banana(p,rot,R):
    g=bpy.data.objects.new('b',None); S.collection.objects.link(g); g.parent=R; g.location=p; g.rotation_euler=rot; m=mat('ffd02e',.45)
    for i in range(4): u=i*tau/4+.4; c,s=math.cos(u),math.sin(u); tube([(0,0,.10),(.05*c,.05*s,.085),(.115*c,.115*s,.035),(.175*c,.175*s,.018)],lambda t:.030*(1-t*.55),m,g,None,24)
    tube([(0,0,.09),(.01,0,.135),(.02,0,.165)],lambda t:.022*(1-t*.4),m,g,None,12); ball((.021,0,.168),(.015,.015,.012),mat('5a3a1c',.6),g)
HOLD=((-.150,-.245,-.085),(.150,-.245,-.085))
def cake_at(J,R,dz=0): p=J['chest']+rotm(J['te'])@V3(0,-.325,-.125+dz); g=bpy.data.objects.new('k',None); S.collection.objects.link(g); g.parent=R; g.location=p; g.rotation_euler=(J['te'][0]*.5,J['te'][1],0); cake((0,0,0),g,.52)
# Each clip: character, frames, yaw, and a function (t from 0 to 1) -> pose, changes to the look, props, floor travel
def c_idle(d,t):
    a=t*tau; look=key(t,[(0,0),(.14,0),(.24,.55),(.44,.55),(.56,-.50),(.76,-.50),(.88,0),(1,0)]); b=max(blink(t,.19),blink(t,.50),blink(t,.80)); br=math.sin(a*3)
    J=biped(d,x=.018*math.sin(a),z=.004*br,crouch=.012,side=.05*math.sin(a),twist=.10*look,hr=(.02+.02*br,.07*math.sin(a+1)-.10*look,look),sway=.22*math.sin(a*2),lift=.04*math.sin(a*2+1),hands=(None,None)); return J,dict(lid=d['lid']+1.2*b,eart=d['eart']+.10*blink(t,.62,.03)),None,0
def c_sneak(d,t):
    a=t*tau; f=lambda o:step(t+o,.20,.085,.72); look=.42*math.sin(a); J=quad(d,z=-.095+.010*math.sin(a*2),pt=-.05+.025*math.sin(a*2+1),bn=.02*math.sin(a*2),front=(f(.25),f(.75)),hind=(f(0),f(.5)),ho=(0,-.015*math.cos(a*2),-.085+.012*math.sin(a*2)),hr=(-.10,.06*math.sin(a),.12+look),tail=lambda k:(.035*k*math.sin(a-.5*k),0,-.075*k+.05*max(0,k-2)**1.2+.012*k*math.sin(a*2-.6*k)))
    return J,dict(lid=d['lid']+.22+1.0*blink(t,.5,.03),eart=d['eart']+.28),None,.62
def c_run(d,t): 
    ph=(t*tau+1)%tau; J=pose_run(d,ph); J['clip']=True; J['hrot']=(-.05-.13*math.sin(ph+1.3)*.35,0,.16); return J,dict(eart=d['eart']+.22+.16*math.sin(ph+2.2),earx=d['earx']+.01),None,1.24
def c_pickup(d,t):
    A=quad(d,z=-.05*key(t,[(0,0),(.10,1),(.22,1.6),(.3,0),(1,0)]),ho=(0,-.04*E_(t/.15),-.10*key(t,[(0,0),(.12,1),(.22,1.2),(.3,.5),(1,0)])),hr=(.16*E_(t/.12),0,0),tail=lambda k:(.03*k*math.sin(t*26-.5*k),0,.02*k))
    u=max(0,t-.44); wob=math.exp(-u*6)*math.sin(u*24); hop=max(0,math.sin((t-.58)/.18*math.pi)) if .58<t<.76 else 0
    B_=biped(d,z=.11*hop-.04*wob,crouch=.02,lean=-.10+.10*wob,hands=HOLD,hr=(.10+.14*key(t,[(0,0),(.52,0),(.66,1),(.86,1),(1,0)]),.12*math.sin(t*20)*hop,0),sway=.25*math.sin(t*16),lift=.1*hop)
    w=key(t,[(0,0),(.22,0),(.52,1),(1,1)]); J=blend(A,B_,float(w)); wd=dict(lid=d['lid']+1.2*max(blink(t,.27),blink(t,.68,.09)),eart=d['eart']-.10*hop)
    def props(R):
        p0=V3(0,-.92,.0); p1=J['chest']+rotm(J['te'])@V3(0,-.325,-.125); k=key(t,[(0,0),(.24,0),(.52,1),(1,1)]); p=p0*(1-k)+p1*k; p[2]+=.10*math.sin(math.pi*float(k)); g=bpy.data.objects.new('k',None); S.collection.objects.link(g); g.parent=R; g.location=p; g.rotation_euler=(.12*wob-.10*k,.10*math.sin(t*20)*hop,0); cake((0,0,0),g,.52)
        h=J['arms']
    if .16<t<.60:    # paws reach for the cake on the way up
        k=key(t,[(0,0),(.24,0),(.52,1),(1,1)]); p=V3(0,-.92,.05)*(1-k)+(J['chest']+rotm(J['te'])@V3(0,-.325,-.085))*k; g=E_((t-.16)/.10); 
        for i,sg in enumerate((-1,1)): sh,el,wr,hd=J['arms'][i]; e2,w2=ik(sh,p+V3(.16*sg,.06,0),.2*d['arm'],.19*d['arm'],(.4*sg,.7,-.6)); q=g*(1-E_((t-.50)/.10)); w2=wr*(1-q)+w2*q; e2=el*(1-q)+e2*q; J['arms'][i]=(sh,e2,w2,nv(hd*(1-q)+nv(w2-e2)*q))
    wd['sq']=-.10*hop+.10*blink(t,.785,.035)+.05*abs(wob)*(t>.44); return J,wd,props,0
def c_carry(d,t):
    a=t*tau; A=.155; l=step(t,A,.075); r=step(t+.5,A,.075); J=biped(d,x=.032*math.cos(a+.3),z=.020*abs(math.sin(a+.2))-.012,crouch=.045,lean=-.15+.03*math.sin(a*2),side=-.15*math.cos(a+.3),twist=.10*math.sin(a),feet=((.0,l[0],l[1],-3.5*l[1]),(0,r[0],r[1],-3.5*r[1])),hands=HOLD,hr=(.10+.04*math.sin(a*2+1),.13*math.cos(a-.4),.06*math.sin(a)),sway=-.30*math.cos(a-.5),lift=.05*math.sin(a*2),sw=.03*math.cos(a-.8),sb=.03)
    return J,dict(lid=d['lid']+1.2*blink(t,.8,.05),eart=d['eart']+.08*math.sin(a*2)),lambda R:cake_at(J,R,.012*math.sin(a*2+.8)),.62
def c_throw(d,t):
    h=key(t,[(0,(.23,-.16,-.16)),(.10,(.23,-.16,-.16)),(.34,(.27,.20,.20)),(.42,(.27,.22,.22)),(.50,(.12,-.36,.17)),(.62,(-.06,-.28,-.20)),(.72,(-.04,-.27,-.18)),(1,(.23,-.16,-.16))]); o=key(t,[(0,(-.20,-.12,-.19)),(.34,(-.24,-.30,.06)),(.42,(-.24,-.30,.07)),(.54,(-.25,.10,-.16)),(1,(-.20,-.12,-.19))])
    tw=float(key(t,[(0,0),(.34,.60),(.42,.66),(.52,-.50),(.66,-.55),(1,0)])); le=float(key(t,[(0,0),(.36,-.18),(.42,-.20),(.54,.36),(.70,.26),(1,0)])); st=float(key(t,[(0,0),(.18,0),(.36,.4),(.48,1),(.74,1),(.92,0),(1,0)])); up=.13*key(t,[(0,0),(.16,0),(.32,1),(.42,1),(.48,0),(1,0)])+.05*math.sin(math.pi*max(0,min(1,(t-.74)/.18)))
    J=biped(d,y=-.10*st+.05*E_(t/.34)*(1-E_((t-.42)/.08)),crouch=.02+.05*st,lean=le,twist=tw,feet=((0,-.22*st,float(up),-1.4*float(up)),(0,.03,.0,0)),hands=(o,h),hr=(.02-.3*le,0,-tw*.75),hk=.35,sway=-.5*tw,sb=-.10*max(0,le))
    def props(R):
        if t<.485: sc=E_(t/.06); sh,el,wr,hd=J['arms'][1]; p=wr+hd*.075+V3(0,0,.045); v=0
        else: v=t-.485; sc=1; w0=J0; p=w0+V3(0,-7.5*v,.55*v-3.0*v*v)
        if sc>0 and p[1]>-2.6: ball(tuple(p),(.075*sc,)*3,mat('e0312f',.18),R,(v*30,0,0)); [ball(tuple(p+rotm((v*30,0,0))@V3(.03*math.cos(u)*sc,.03*math.sin(u)*sc,.072*sc)),(.026*sc,.012*sc,.007*sc),mat('4f9d50',.5),R,(0,0,u)) for u in (0,2.1,4.2)]
    J0=None
    if t>=.485: Jr=c_throw(d,.4849)[0]; q=Jr['arms'][1]; J0=q[2]+q[3]*.075+V3(0,0,.045)
    return J,dict(lid=d['lid']+(.12 if t<.45 else 0)+1.2*blink(t,.84),mouth='open' if .42<t<.72 else d['mouth'],eart=d['eart']+.2*max(0,le)),props,0
def c_slip(d,t):
    lg=.47*d['leg']; fr=t*46; T0=9; T1=21
    if fr<T0:
        a=fr/18*tau; l=step(fr/18+.10,.155,.07); r=step(fr/18+.60,.155,.07); J=biped(d,z=.02*abs(math.sin(a)),crouch=.02,side=.06*math.cos(a),feet=((0,l[0],l[1],-3*l[1]),(0,r[0],r[1],-3*r[1])),hr=(-.10,.06*math.sin(a),.25),sway=.2*math.sin(a)); return J,dict(lid=d['lid']+.75),lambda R:banana((0,-.20-.62/18*(T0-fr),0),(0,0,.3),R),.62/18*fr/1
    u=min(1,(fr-T0)/(T1-T0)); v=max(0,fr-T1); bo=math.exp(-v*.16)*abs(math.sin(v*.52)); hit=max(blink(fr,T1,2.2),.45*blink(fr,T1+6.05,1.8))
    z=float(key(u,[(0,0),(.35,.10),(.60,.05),(1,-(lg+.05-.165))])) + (.20*bo if v else 0); le=float(key(u,[(0,0),(.5,-.95),(.75,-.95),(1,-.42)]))+(-.22*bo if v else 0); y=float(key(u,[(0,0),(1,.16)])); wob=.20*min(1,v/6); a=v*.42
    L1=key(u,[(0,(0,-.1,0,0)),(.4,(-.06,-.62,.52,-.9)),(.7,(-.06,-.62,.46,-.9)),(1,(-.07,-.40,.02,-.95))]); R1=key(u,[(0,(0,-.16,.02,0)),(.45,(.08,-.58,.72,-1.0)),(.7,(.08,-.60,.56,-1.0)),(1,(.09,-.38,.02,-.95))])
    if v: L1=L1+np.array([-.02,.02,.30,-.1])*bo; R1=R1+np.array([.03,.02,.36,-.1])*bo
    hl=key(u,[(0,(-.24,-.1,-.2)),(.35,(-.36,-.05,.24)),(.7,(-.36,.05,.22)),(1,(-.27,.16,-.24))]); hr_=key(u,[(0,(.24,-.1,-.2)),(.4,(.36,-.08,.26)),(.7,(.36,.05,.24)),(1,(.27,.16,-.24))])
    J=biped(d,y=y,z=z,lean=le,side=.05*math.sin(a)*min(1,v/6),feet=(L1,R1),hands=(hl,hr_),hk=.45,hr=(.10+wob*math.cos(a) if v else -.15*u,wob*math.sin(a),0),sway=.3*math.sin(u*3)*(1-u),lift=.6*math.sin(u*math.pi),sw=.02*math.sin(a),sb=-.12*(1-u) if v==0 else 0)
    def props(R):
        if fr<T0+14: w=(fr-T0)/24; banana((.10*w,-.20-1.5*w,max(0,3.4*w-6.2*w*w)),(w*16,w*6,0),R)
        if 0<v<13:
            dm=mat('e8d8c4',1.0,key='dust'); dm.node_tree.nodes['Principled BSDF'].inputs['Alpha'].default_value=.30*(1-v/13)
            for i in range(26): q=i*2.399; w=1-(1-v/13)**2; g_=.7+.6*((i*37%11)/10); z_=.030*(1+1.3*w)*g_; ball((math.cos(q)*(.17+.46*w*g_),y+.05+math.sin(q)*(.15+.40*w*g_),z_*.7+.05*w*(i%3)),(z_*1.5,z_*1.5,z_),dm,R)
        if v>4:
            g=min(1,(v-4)/5); hp=J['head']+rotm(J['hrot'])@V3(0,0,.44*d['hs'])
            for i in range(4): q=v*.24+i*tau/4; star(tuple(hp+V3(.27*g*math.cos(q),.27*g*math.sin(q),.03+.03*math.sin(q*2))),.075*g,R)
    air=E_((fr-T0)/3)*(fr<T1); return J,dict(lid=(-.0 if fr<T1 else .40+.10*math.sin(a)),mouth='open',eye=d['eye']*(1+.14*air),eart=d['eart']+(.35 if v else -.1),sq=.34*hit-.10*air),props,.62/18*T0
def c_dance(d,t):
    a=t*tau; b=abs(math.sin(a*2)); s=math.sin(a*2); jump=max(0,math.sin((t-.75)/.25*math.pi)) if t>.75 else 0; q=1 if t<.75 else 1-math.sin((t-.75)/.25*math.pi)
    H=[]
    for sg in (-1,1): p=.5+.5*math.sin(a*2*1+(0 if sg<0 else math.pi)); up=V3(.34*sg,-.17,.02+.30*p); H.append(up*q+V3(.36*sg,-.10,.28)*(1-q))
    J=biped(d,x=.095*s*q,z=.045*b+.32*jump,crouch=.085*q*(1-b)+.01,side=.27*s*q,twist=.40*math.sin(a*2+.6)*q,feet=((0,.0,.055*max(0,s)*q+.32*jump,-.5*max(0,s)*q-.5*jump),(0,.0,.055*max(0,-s)*q+.32*jump,-.5*max(0,-s)*q-.5*jump)),hands=H,hr=(-.03-.10*jump,-.30*s*q,.12*math.sin(a*2)*q),sway=-.75*s*q,lift=.15*b+.5*jump,sw=-.05*s)
    return J,dict(lid=d['lid']+(1.0 if .28<t<.47 or jump>.35 else 0),mouth='open',eart=d['eart']-.12*b,sq=.09*q*(1-b)-.12*jump+.16*blink(t,.985,.03)+.10*blink(t,.735,.03),spin=-tau*E_((t-.77)/.21)),None,0
CLIPS=dict(idle=('pip',48,.15,c_idle),sneak=('slick',40,-1.10,c_sneak),run=('button',14,-1.10,c_run),pickup=('scrap',44,-.95,c_pickup),carry=('mochi',18,-.80,c_carry),throw=('luna',34,-1.05,c_throw),slip=('scrap',46,-1.05,c_slip),dance=('luna',44,.0,c_dance))
CN=a[5]; vox=float(a[6]) if len(a)>6 else .011; who,N,yaw,fn=CLIPS[CN]; only=[int(x) for x in a[7].split(',')] if len(a)>7 else range(N); os.makedirs(OUT,exist_ok=True)
planks=[box((i*.62,1,-.06),(.60,12,.12),mat('floor',.35),bev=.018) for i in range(-10,11)]; xs=[p.location.x for p in planks]
box((0,3.6,2.2),(24,.2,4.6),mat('wall',.85)); box((0,3.47,.14),(24,.12,.28),mat('trim',.5))
area((-2.8,-3.6,4.0),(0,0,.6),2.0,330,(1,.80,.57)); area((3.6,-1.0,3.2),(0,0,.7),1.8,230,(.38,.55,1)); area((-.4,2.8,3.4),(0,0,.8),1.8,220,(.55,.70,1)); area((0,-5,1.2),(0,0,.7),3,30,(.8,.85,1))
wide=CN in('throw','slip','pickup'); camera((-.22 if wide else -.05,-6.0,1.9),(-.22 if wide else -.05,0,{'run':.52,'sneak':.46,'slip':.66,'dance':.98,'pickup':.84}.get(CN,.72)),{'pickup':62,'dance':58,'sneak':71}.get(CN,70 if wide else 80),1080,860); S.view_settings.exposure=.18; texture(mat('floor',.35),(22,1.1,8),.10,.16); texture(mat('wall',.85),(9,9,9),.12,.05); base=set(S.objects)
S.cycles.max_bounces=5 if GPU else 3; S.cycles.diffuse_bounces=4 if GPU else 2; S.cycles.glossy_bounces=3 if GPU else 2; S.cycles.transmission_bounces=0; S.cycles.caustics_reflective=False; S.cycles.denoising_prefilter='ACCURATE' if GPU else 'FAST'; S.render.use_persistent_data=True
def quick():
    for m in bpy.data.materials:     # no skin glow: it doubles the render time
        b=m.node_tree and m.node_tree.nodes.get('Principled BSDF')
        if b: b.inputs['Subsurface Weight'].default_value=0
for f in only:
    for o in [o for o in S.objects if o not in base]: bpy.data.objects.remove(o,do_unlink=True)
    d=dict(BASE); d.update(D[who]); J,look,props,go=fn(d,f/N); sq=look.pop('sq',0); spin=look.pop('spin',0); d.update(look); 
    if CN!='slip': go*=f/N
    for p,x in zip(planks,xs): p.location.x=x+go%.62
    R=bpy.data.objects.new('R',None); S.collection.objects.link(R); R.rotation_euler=(0,0,yaw+spin); R.scale=(1+sq*.55,1+sq*.55,1-sq); R.location=(-.02 if CN=='sneak' else .15,0,0) if CN in('run','sneak') else (0,0,0); skin(d,J,vox,R); face(d,J,R); scarf(d,J,(f/N*tau+1) if CN=='run' else 0,R)
    if props: props(R)
    if not GPU: quick()
    S.render.filepath=os.path.join(OUT,f'{CN}{f:03d}.png'); bpy.ops.render.render(write_still=True)
print('DONE',CN)
