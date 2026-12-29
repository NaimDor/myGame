# RUN mode: python raccoons.py -- toy OUTDIR PERCENT SAMPLES run front
# Raccoon design options in the Moonlit style.
#   python raccoons.py -- toy OUT.png PERCENT SAMPLES DESIGN front|game    (Python 3.11 with bpy 4.2)
import os, sys, math
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'scene.py')).read(); exec(compile(src[:src.index('# ---------- room')],'scene','exec'))
NAME,VIEW=a[4],a[5]
# Lengths in metres. head/body: half width, half depth, half height, centre height
BASE=dict(head=(.56,.47,.43,1.30),body=(.40,.37,.46,.62),pear=.20,p=1,cheek=.20,eye=.105,ex=.205,ez=.0,look=0,lid=0,mask=(.235,.155,.45),brow=(1.32,1.45),
 ear=(.16,.30,2.0),ex2=.36,etilt=.42,muz=(.165,.145,.115),mz=-.13,mouth='smile',leg=.0,arm=.085,tail=(1,1),tuft=0,fluff=0,fur='8d93a8',iris=None,stripe=1,scarf=(.30,.085),hands='relaxed',foot=1)
D={
'pip':dict(mouth='smile',tuft=1),
'dumpling':dict(head=(.60,.52,.42,1.10),body=(.66,.60,.58,.62),pear=.10,cheek=.10,eye=.085,ex=.20,ear=(.12,.19,2.4),ex2=.36,mask=(.215,.135,.40),arm=.105,muz=(.150,.13,.10),mz=-.10,scarf=(.585,.085),mouth='cat',tail=(.80,1.25),hands='belly',fur='9aa0b4',foot=1.15),
'button':dict(head=(.68,.56,.56,1.17),body=(.29,.27,.32,.42),pear=.15,cheek=.12,eye=.165,ex=.265,ez=-.05,mask=(.285,.225,.35),brow=(1.22,1.28),ear=(.20,.32,2.0),ex2=.42,muz=(.125,.105,.085),mz=-.25,mouth='open',arm=.065,iris='5b8def',tail=(.85,.85),scarf=(.255,.075),fur='9299b5',foot=.85,tuft=1),
'slick':dict(head=(.47,.42,.38,1.62),body=(.29,.27,.46,.86),pear=.10,cheek=.30,eye=.095,ex=.175,ez=.02,lid=.52,mask=(.225,.125,-.12),ear=(.15,.40,1.25),ex2=.29,etilt=.38,muz=(.145,.185,.10),mz=-.12,mouth='smirk',leg=.26,arm=.066,tail=(1.35,1.15),scarf=(.215,.07),hands='hip',fur='767d98',look=.02),
'scrap':dict(head=(.57,.47,.42,1.27),body=(.42,.38,.46,.62),pear=.22,cheek=.16,eye=.105,ex=.205,mask=(.250,.170,.20),brow=(1.24,1.30),ear=(.17,.34,1.5),muz=(.175,.155,.12),mouth='tooth',fluff=1,tuft=2,arm=.09,tail=(1.05,1.25),fur='8a8490',lid=.18,hands='fists'),
'bean':dict(head=(.50,.45,.46,1.10),body=(.50,.45,.62,.66),pear=.02,p=.92,cheek=0,eye=.060,ex=.185,ez=.02,mask=(.200,.135,.30),brow=(1.25,1.30),ear=(.13,.27,2.4),ex2=.27,etilt=.40,muz=(.115,.075,.08),mz=-.10,mouth='tiny',arm=.085,tail=(.75,1.0),scarf=(.445,.07),stripe=0,fur='8f9ac0',foot=.95),
'scamper':dict(quad=(.30,.47,.29,.24),head=(.47,.40,.37,0),cheek=.24,eye=.098,ex=.180,mask=(.205,.138,.45),ear=(.145,.28,1.9),ex2=.30,muz=(.145,.135,.10),mz=-.11,mouth='smile',tuft=1,arm=.070,scarf=(.255,.068),foot=.95,fur='8d93a8'),
'biscuit':dict(quad=(.45,.54,.42,.11),head=(.50,.43,.38,0),cheek=.14,eye=.082,ex=.180,mask=(.200,.128,.42),ear=(.12,.19,2.4),ex2=.31,muz=(.140,.125,.095),mz=-.10,mouth='cat',arm=.090,scarf=(.34,.075),foot=1.1,tail=(.85,1.3),fur='9aa0b4',stride=.70,turn=-.42),
'rocket':dict(quad=(.235,.58,.225,.36),head=(.40,.37,.32,0),cheek=.32,eye=.082,ex=.150,ez=.02,lid=.42,mask=(.190,.108,-.10),ear=(.125,.34,1.3),ex2=.245,etilt=.40,muz=(.125,.165,.088),mz=-.10,mouth='smirk',arm=.056,scarf=(.200,.060),foot=.82,tail=(1.3,1.15),fur='767d98',stride=1.0),
}
def surf(c,s,x,z,out=0): return (x,c[1]-s[1]*math.sqrt(max(0,1-((x-c[0])/s[0])**2-((z-c[2])/s[2])**2))-out,z)
def make_head(d,R,loc,rot):
    fc=hx(d['fur']); fm=mat('fur',.55,vc=True); fs=mat(d['fur'],.55); dm=mat('dark',.5); E_=.05
    hw,hd,hh,hz=d['head']; H=bpy.data.objects.new('H',None); S.collection.objects.link(H); H.parent=R; H.location=loc; H.rotation_euler=rot
    def hf(u,v): z=math.cos(v); s=math.sin(v)**d['p']; x=s*math.cos(u); return (x*hw*(1+math.exp(-((z+.25)/.36)**2)*abs(x)**3*d['cheek']),s*math.sin(u)*hd,z*hh)
    mx,my,ang=d['mask']; kx,ky=d['brow']
    def hc(u,v,q):
        x,y,z=abs(q[0]),q[1],q[2]
        if y>.04: return fc
        dx,dz=x-d['ex']-.02,z-d['ez']; rx=dx*math.cos(ang)-dz*math.sin(ang); rz=dx*math.sin(ang)+dz*math.cos(ang)
        c=mix(LIGHT,fc,sm(1-E_,1+E_,math.hypot(rx/(mx*kx),(rz-.03)/(my*ky)))); c=mix(DARK,c,sm(1-E_,1+E_,math.hypot(rx/mx,rz/my)))
        if d['stripe'] and z>d['mz']+.05: c=mix(DARK,c,sm(.75,1.25,x/.05+max(0,z-.10)*5.5))
        return mix(LIGHT,c,sm(1-E_*2,1+E_*2,math.hypot(x/(d['muz'][0]*1.45),(z-d['mz']+.07)/(d['muz'][2]*1.40))))
    lathe('head',hf,hc,fm,320,240,H); hs=(hw,hd,hh); O=(0,0,0)
    mzs=d['muz']; m0=surf(O,hs,0,d['mz']); mc=(0,m0[1]+mzs[1]*.25,d['mz']); ball(mc,mzs,mat('light',.55),H)
    nz=d['mz']+mzs[2]*.62; n=surf(mc,mzs,0,nz); ns=mzs[0]*.38; ball((0,n[1]-.012,nz+.01),(ns,ns*.72,ns*.72),mat('17131f',.12),H); ball((-ns*.35,n[1]-.012-ns*.62,nz+.01+ns*.36),(ns*.24,ns*.10,ns*.14),mat('ffffff',.1,emit=1.2),H)
    ln=mat('dark',.5,key='m')
    def line(pts,r=.0085): tube([surf(mc,mzs,x*mzs[0],d['mz']+z*mzs[2],.003) for x,z in pts],lambda t:r*max(.25,math.sin((t*.9+.05)*math.pi)**.4),ln,H,None,60)
    M=d['mouth']
    if M in('smile','cat','tiny','tooth'): 
        w={'smile':.62,'cat':.50,'tiny':.36,'tooth':.68}[M]; line([(-w,-.22),(-w*.55,-.50),(0,-.30),(w*.55,-.50),(w,-.22)],.0085 if M!='tiny' else .007)
    if M=='smirk': line([(-.35,-.42),(0,-.44),(.40,-.32),(.72,.02)])
    if M=='open': q=surf(mc,mzs,0,d['mz']-mzs[2]*.52); ball(q,(.055,.030,.046),mat('7c2338',.5),H); ball((0,q[1]-.012,q[2]-.022),(.034,.022,.018),mat('ff8fa3',.4),H)
    if M=='tooth': q=surf(mc,mzs,mzs[0]*.34,d['mz']-mzs[2]*.55,.004); ball(q,(.018,.012,.030),mat('ffffff',.2),H)
    for s in (-1,1):
        e=d['eye']*(1.13 if NAME=='scrap' and s<0 else 1); q=surf(O,hs,d['ex']*s,d['ez']); nrm=Vector((q[0]/hw**2,q[1]/hd**2,q[2]/hh**2)).normalized(); yaw=math.atan2(nrm.x,-nrm.y)*.75
        if d['eye']<.07:   # simple shiny dots
            ball(q,(e,e*.55,e*1.25),mat('ffffff',.1),H,(0,0,yaw)); q2=Vector(q)+Vector((0,-e*.24,0)); ball(q2,(e*.80,e*.46,e*1.02),mat('120c18',.05),H,(0,0,yaw)); ball(q2+Vector((-e*.25,-e*.42,e*.42)),(e*.26,e*.12,e*.28),mat('ffffff',.1,emit=1.5),H)
        else:
            ball(q,(e*.95,e*.56,e*1.10),mat('ffffff',.08),H,(0,0,yaw)); pz=e*.02; px=-.10*e*s+d['look']
            c=Vector(q)+Vector((px,-e*.30,pz))+nrm*e*.05
            if d['iris']: ball(c,(e*.72,e*.32,e*.86),mat(d['iris'],.1),H,(0,0,yaw)); c=c+nrm*e*.055
            ball(c,(e*.58,e*.31,e*.72) if d['iris'] else (e*.64,e*.32,e*.78),mat('150d1c',.04),H,(0,0,yaw)); g=c+nrm*e*.27
            ball(g+Vector((-.20*e,0,.32*e)),(e*.22,e*.10,e*.24),mat('ffffff',.1,emit=1.6),H); ball(g+Vector((.20*e,.02*e,-.26*e)),(e*.10,e*.06,e*.11),mat('ffffff',.1,emit=1.0),H)
            L_=d['lid']*(1.9 if NAME=='scrap' and s>0 else .3 if NAME=='scrap' else 1)
            if L_: vm=math.acos(max(-1,1-1.75*L_)); lathe('lid',lambda u,v:(math.sin(v/math.pi*vm)*math.cos(u),math.sin(v/math.pi*vm)*math.sin(u),math.cos(v/math.pi*vm)),None,mat('54586f',.5),64,40,H,tuple(Vector(q)+nrm*e*.02),(0,(.10 if NAME!='rocket' else .22)*s,yaw),(e*1.03,e*.80,e*1.17))
        rw,rh,pw=d['ear']; ez=hh*math.sqrt(max(0,1-(d['ex2']/hw)**2))*.90
        def ef(u,v,k=1): t=1-v/math.pi; r=rw*k*math.sqrt(max(0,1-t**pw)); return (r*math.cos(u),r*math.sin(u)*.42,t*rh*k-.05)
        o=lathe('ear',ef,None,dm,64,48,H,(d['ex2']*s,.03,ez),(0,d['etilt']*s,0)); lathe('in',lambda u,v:ef(u,v,.66),None,mat('e3a1ad',.6),64,48,H,(d['ex2']*s*1.0,-.035,ez+.012),(0,d['etilt']*s,0))
        if d['fluff']:
            for k in range(3): z=-.10-.095*k; b=Vector((hw*(1.02-.10*k)*s,-.06,z)); tip=b+Vector((.17*s,-.02,-.05-.03*k)); tube([b-Vector((.12*s,0,-.02)),b+Vector((.03*s,0,.01)),tip],lambda t:.078*(1-t)**.75,mat('light' if k==1 else d['fur'],.55),H,None,30)
    for k in range({0:0,1:3,2:5}[d['tuft']]):
        n_={1:3,2:5}[d['tuft']]; x=(k-(n_-1)/2)*.055; b=Vector((x,-.03,hh*.96)); tube([b-Vector((0,0,.06)),b+Vector((x*.4,-.01,.05)),b+Vector((x*1.1+.03,-.05,.13-.02*abs(k-1)))],lambda t:.036*(1-t)**.7,fs,H,None,24)
def build_quad(d,R,ph=None):
    # Four legs. ph is the point in the gallop, 0 to 2 pi, or None to stand.
    fc=hx(d['fur']); fm=mat('fur',.55,vc=True); fs=mat(d['fur'],.55); dm=mat('dark',.5); E_=.05; run=ph is not None; ph=ph or 0
    bw,bl,bh,leg=d['quad']; amp=d.get('stride',.85) if run else 0
    lift=(.075*math.sin(ph+.4)+.05 if run else 0); pitch=.13*math.sin(ph+1.2) if run else 0; bend=(.10*math.sin(ph+2.9)) if run else 0; long=1+(.07*math.sin(ph) if run else 0)
    bz=leg+bh*.62+lift
    def spine(x,y,z): # local body point to world, with pitch and a flexing back
        z2=z+bend*(1-(y/bl)**2)*1.0; return Vector((x,y*long*math.cos(pitch)-z2*math.sin(pitch),bz+y*long*math.sin(pitch)+z2*math.cos(pitch)))
    def bf(u,v): z=math.cos(v); r=math.sin(v)**.92; y=z*bl; k=1+.10*math.cos((y/bl+.55)*2.2); return tuple(spine(r*math.cos(u)*bw*k,y,r*math.sin(u)*bh*k))
    def bc(u,v,q): return mix(LIGHT,fc,sm(-.62,-.38,math.sin(u)*math.sin(v)))
    lathe('body',bf,bc,fm,140,110,R)
    hy=-bl*.86-d['head'][1]*.45; hp=spine(0,hy,bh*.62+d['head'][2]*.42); hp.z+=.02*math.sin(ph+.6) if run else 0
    make_head(d,R,tuple(hp),(-pitch*.5-(.06 if run else 0),0,.0 if run else d.get('turn',-.45)))
    n0=spine(0,-bl*.66,bh*.42); r0,r1=d['scarf']; sc=mat('2f8fe8',.6)
    bpy.ops.mesh.primitive_torus_add(major_radius=r0,minor_radius=r1,major_segments=96,minor_segments=28); t=bpy.context.object; t.data.polygons.foreach_set('use_smooth',[True]*len(t.data.polygons)); t.parent=R; t.location=n0; t.rotation_euler=(.95,0,0); t.scale=(1,.95,.9); t.data.materials.append(sc)
    if run:
        for q,l in ((-.05,.42),(.05,.32)): tube([tuple(n0+Vector((q,.02,r0*.86))),tuple(n0+Vector((q*1.6,l*.5,r0*1.0+.07*math.sin(ph+q*9)))),tuple(n0+Vector((q*2.4,l,r0*.95+.10*math.sin(ph-1.3+q*9))))],lambda t:.05*(1-.25*t),sc,R,None,30)
    else: ball(tuple(n0+Vector((r0*.75,-r0*.35,-r0*.55))),(.065,.06,.065),sc,R); box(tuple(n0+Vector((r0*.82,-r0*.42,-r0*.55-.14))),(.09,.035,.24),sc,R,(-.1,-.2,0),.015)
    lx=bw*.68; A=d['arm']; ft=d['foot']
    for s_ in (-1,1):
        for front in (True,False):
            lag=(.55 if s_>0 else 0); th=amp*math.sin(ph+(0 if front else math.pi*.95)-lag) if run else 0
            top=spine(lx*s_,(-bl*.60 if front else bl*.62),-bh*.10); L_=leg+bh*.45
            fold=max(0,math.cos(ph+(0 if front else math.pi*.95)-lag))*.42 if run else 0
            foot=top+Vector((0,-math.sin(th)*L_*1.15,-math.cos(th)*L_*(1-fold))); foot.z=max(foot.z,.065*ft); 
            if not run: foot.z=.065*ft
            knee=(top+foot)/2+Vector((.02*s_,(.07 if front else -.09)*(1 if run else .5),.01))
            tube([tuple(top),tuple(knee),tuple(foot+Vector((0,0,.02)))],lambda t:(A*1.45 if not front else A*1.2)*(1-t)+A*.92*t,fs,R,None,40)
            ball(tuple(top),(A*1.5,A*1.75,A*1.7) if not front else (A*1.25,)*3,fs,R)
            ball(tuple(foot+Vector((0,-.045,0))),(.098*ft,.140*ft,.070*ft),dm,R,(-th*.6 if foot.z>.09 else 0,0,0))
    L,T=d['tail']; b=spine(0,bl*.86,bh*.15)
    if run: P_=[b,b+Vector((.03,.32*L,.05+.05*math.sin(ph+.5))),b+Vector((.02,.66*L,.06+.13*math.sin(ph-.5))),b+Vector((0,1.0*L,.04+.20*math.sin(ph-1.5)))]
    else: P_=[b,b+Vector((.10*L,.30*L,-.02)),b+Vector((.28*L,.50*L,.18*L)),b+Vector((.36*L,.46*L,.55*L)),b+Vector((.26*L,.32*L,.86*L))]
    tube([tuple(x) for x in P_],lambda t:.175*T*max(0,math.sin((t*.93+.07)*math.pi))**.5,fm,R,lambda t:DARK if (t*4.93)%1>.50 else fc)
def build(d,parent):
    fc=hx(d['fur']); R=parent; fm=mat('fur',.55,vc=True); fs=mat(d['fur'],.55); dm=mat('dark',.5); lift=d['leg']; E_=.05
    bw,bd,bh,bz=d['body']; P=d['p']
    def bf(u,v): z=math.cos(v); r=math.sin(v)**P*(1-d['pear']*z); return (r*math.cos(u)*bw,r*math.sin(u)*bd,z*bh)
    def bc(u,v,q): k=math.hypot(q[0]/(bw*.66),(q[2]+.10*bh)/(bh*.80)); return mix(LIGHT,fc,sm(1-E_*2,1+E_*2,k)) if q[1]<0 else fc
    lathe('body',bf,bc,fm,180,120,R,(0,0,bz))
    make_head(d,R,(0,-.05,d['head'][3]),(.04,.06,0)); hw,hd,hh,hz=d['head']
    # scarf at the neck with a knot
    r0,r1=d['scarf']; nz=max(bz+bh*.60,hz-hh*.98) if NAME not in('bean','dumpling') else hz-hh*.62; sc=mat('2f8fe8',.6)
    bpy.ops.mesh.primitive_torus_add(major_radius=r0,minor_radius=r1,major_segments=96,minor_segments=28); t=bpy.context.object; t.data.polygons.foreach_set('use_smooth',[True]*len(t.data.polygons)); t.parent=R; t.location=(0,-.02,nz); t.scale=(1,bd/bw*1.02,.85); t.data.materials.append(sc)
    kx_=r0*.62; ky_=-math.sqrt(max(0,r0*r0-kx_*kx_))-.06; ball((kx_,ky_,nz-.01),(.07,.06,.07),sc,R); 
    for q,l in ((.02,.26),(.10,.20)): box((kx_+q,ky_-.02,nz-.05-l/2),(.10,.035,l),sc,R,(-.12,-.25-q,0),.016)
    # limbs
    ft=d['foot']; lx=bw*.48
    for s in (-1,1):
        ball((lx*s,-.05,.095*ft),(.135*ft,.20*ft,.095*ft),dm,R)
        if lift: tube([(lx*s,0,bz-bh*.55),(lx*1.05*s,-.01,.30),(lx*s,0,.12)],lambda t:.105-.02*t,fs,R,None,40)
        else: ball((lx*s,0,.095*ft+.13),(.145*ft,.15*ft,.15),fs,R)
        sh=Vector((bw*.80*s,-.02,bz+bh*.42)); h_=d['hands']
        if h_=='hip' and s<0: pts=[sh,sh+Vector((.24*s,.02,-.24)),Vector((bw*1.02*s,-.10,bz-.06))]
        elif h_=='hip': pts=[sh,sh+Vector((.17*s,-.10,-.20)),sh+Vector((.27*s,-.24,.03))]
        elif h_=='belly': pts=[sh,Vector((bw*1.12*s,-.18,bz+.04)),Vector((bw*.55*s,-bd*1.02,bz-.02))]
        elif h_=='fists': pts=[sh,sh+Vector((.20*s,-.03,-.17)),sh+Vector((.15*s,-.24,-.22))]
        else: pts=[sh,sh+Vector((.14*s,-.03,-.16)),sh+Vector((.15*s,-.11,-.33))]
        A=d['arm']; tube([tuple(p) for p in pts],lambda t:A-.012*t,fs,R,None,40); ball(tuple(sh),(A*1.03,)*3,fs,R); ball(tuple(pts[-1]),(A*1.16,)*3,dm,R)
        if h_=='hip' and s>0: g=pts[-1]+Vector((.0,-.03,.17)); cyl(tuple(g),.115,.035,mat('f7c331',.18,metal=1),R,(1.45,0,-.25),bev=.01)
    L,T=d['tail']; z0=bz-bh*.35; y0=bd*.75
    tube([(0,y0,z0),(.22*L,y0+.26*L,z0-.03),(.52*L+bw*.3,y0+.34*L,z0+.14*L),(.68*L+bw*.4,y0+.30*L,z0+.50*L),(.56*L+bw*.4,y0+.22*L,z0+.86*L)],lambda t:.19*T*max(0,math.sin((t*.93+.07)*math.pi))**.5,fm,R,lambda t:DARK if (t*4.93)%1>.50 else fc)
RUN=NAME=='run'
if RUN: exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'gallop.py')).read(),'gallop','exec')); sys.exit()
d=dict(BASE); d.update(D[NAME]); R=bpy.data.objects.new('R',None); S.collection.objects.link(R); QUAD='quad' in d
(build_quad if QUAD else build)(d,R)
# little stage
cyl((0,0,-.06),1.15,.12,mat('b9794f',.35),bev=.03); cyl((0,0,.004),.98,.012,mat('rug',.9)); R.location=(0,0,.012)
box((0,0,-.13),(40,40,.02),mat('243056',.7),bev=.001); box((0,6,5),(40,.1,14),mat('2f3f78',.9),bev=.001)
def area(loc,target,size,power,col):
    l=bpy.data.lights.new('a','AREA'); l.size=size; l.energy=power; l.color=col; o=bpy.data.objects.new('a',l); S.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
area((-2.9,-3.6,4.0),(0,0,.9),1.8,230,(1,.80,.58)); area((3.2,-.6,3.0),(0,0,1),1.5,170,(.36,.54,1)); area((-.8,3.0,3.4),(0,0,1.1),1.4,190,(.55,.70,1)); area((0,-5,1.2),(0,0,.9),3,45,(.9,.9,1))
W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; bg=W.node_tree.nodes['Background']; bg.inputs[0].default_value=(.10,.15,.40,1); bg.inputs[1].default_value=.55
c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); S.collection.objects.link(co); S.camera=co
if VIEW=='front': R.rotation_euler=(0,0,.30); c.lens=(74 if NAME=='slick' else 84) if not QUAD else 92; co.location=(0,-6.6,2.05); aim=(.06,0,(1.10 if NAME=='slick' else .92) if not QUAD else .62); R.rotation_euler=(0,0,.72 if QUAD else .30); S.render.resolution_x,S.render.resolution_y=1000,1100
else: R.rotation_euler=(0,0,.55); c.lens=112; co.location=(0,-4.3,6.6); aim=(0,.02,.62); S.render.resolution_x,S.render.resolution_y=500,500
co.rotation_euler=(Vector(aim)-co.location).to_track_quat('-Z','Y').to_euler()
S.render.engine='CYCLES'; S.cycles.samples=SPP; S.cycles.use_denoising=True; S.cycles.denoiser='OPENIMAGEDENOISE'; S.cycles.max_bounces=6; S.render.resolution_percentage=PCT
S.view_settings.view_transform='AgX'; S.view_settings.look='AgX - Medium High Contrast'; S.view_settings.exposure=.45
S.render.filepath=OUT; bpy.ops.render.render(write_still=True); print('DONE',NAME)
