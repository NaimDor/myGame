# Loot, gadgets, outfit parts, effects and the menu room, in the house kit's style and file format.  python props.py OUTDIR
import sys,math
import numpy as np
import kit
from kit import piece,box,lathe,cyl,ball,tube,light,pot,shade,PIECES,rgb,sofa,disc
HOUSE=dict(PIECES); PIECES.clear()
gold=dict(col='f7b92e',g=1)
def ring(at,R,r,col,rot=(0,0,0),scale=(1,1,1),seg=36,n=9,**k):      # a torus lying flat
    lathe([(R+r*math.cos(u),r*math.sin(u)) for u in np.linspace(-math.pi,math.pi,n)],col,at,rot,seg,scale=scale,**k)
def star(at,r,col,rot=(0,0,0),thick=.35,**k):       # standing, facing -y
    P=[(r*(1 if i%2==0 else .5)*math.sin(i*math.pi/5),r*(1 if i%2==0 else .5)*math.cos(i*math.pi/5)) for i in range(10)]; V=[];N=[];T=[]
    for s in (-1,1):
        for i in range(10):
            a,b=P[i],P[(i+1)%10]; tri=[(0,s*r*thick,0),(a[0],0,a[1]),(b[0],0,b[1])]; n=np.cross(np.subtract(tri[1],tri[0]),np.subtract(tri[2],tri[0])); j=len(V)
            if n[1]*s<0: tri=[tri[0],tri[2],tri[1]]; n=-n
            V+=tri; N+=[tuple(n)]*3; T.append((j,j+1,j+2))
    kit.P.add(V,N,T,col,rot=rot,at=at,**k)
# ---------- loot, standing on the floor
@piece('loot0')
def _():        # two chocolate chip cookies
    for x,y,z,t in ((-.05,.02,0,0),(.05,-.03,.075,.12)):
        lathe([(0,0),(.17,0),(.205,.02),(.205,.045),(.17,.072),(0,.082)],'d39a55',(x,y,z),(t,t*.6,0),22,g=.1)
        for i in range(8): u=i*2.4+z*9; r=.045+.045*(i%3); ball((x+r*math.cos(u),y+r*math.sin(u),z+.079+ (r*math.sin(u))*t),(.030,.030,.018),'5a3322',seg=8,rings=5,g=.6)
@piece('loot1')
def _():        # a wedge of cheese
    kit.P.light_at_least=.88; c,d='ffcf45','ffe08a'; w=.23; h=.24; V=[(-.24,-w,0),(.26,0,0),(-.24,w,0),(-.24,-w,h),(.26,0,h),(-.24,w,h)]
    def face(ix,col):
        a=[V[i] for i in ix]; n=np.cross(np.subtract(a[1],a[0]),np.subtract(a[2],a[0]))
        if n@(np.mean(a,axis=0)-np.array([-.07,0,h/2]))<0: a=a[::-1]; n=-n
        kit.P.add(a,[tuple(n)]*len(a),[(0,i,i+1) for i in range(1,len(a)-1)],col,.35)
    face((0,1,4,3),d); face((1,2,5,4),d); face((2,0,3,5),c); face((3,4,5),c); face((0,2,1),c)
    for a,b in ((0,1),(1,2),(2,0)): tube([V[a],V[b]],.018,c,n=2,seg=8,g=.35); tube([V[a+3],V[b+3]],.018,c,n=2,seg=8,g=.35)
    for i in range(3): tube([V[i],V[i+3]],.018,c,n=2,seg=8,g=.35); ball(V[i+3],(.018,)*3,c,seg=8,rings=5,g=.35)
    for s in (-1,1):
        for t,z,r in ((.25,.15,.045),(.55,.08,.035),(.62,.18,.026),(.12,.06,.028)): x=-.24+.5*t; ball((x,s*w*(1-t)*1.0,z),(r,.012,r),'e3a62c',(0,0,-s*.43),10,6)
    for x,y,r in ((-.12,.06,.05),(-.02,-.05,.035),(-.15,-.10,.03)): ball((x,y,h),(r,r,.010),'e8ae30',seg=12,rings=5)
@piece('loot2')
def _():        # pearl necklace with a blue gem
    for i in range(18): u=math.tau*i/18; ball((.20*math.cos(u),.17*math.sin(u),.065+.02*math.sin(u)),(.040,)*3,'fbf3ff',seg=10,rings=7,g=1)
    ball((0,-.235,.075),(.085,.05,.10),'29c8f0',(.5,0,0),6,5,g=1); ring((0,-.235,.075),.085,.016,rot=(.5+math.pi/2,0,0),scale=(1,1.15,1),seg=18,n=7,**gold); ball((-.02,-.285,.115),(.018,.01,.022),'ffffff',seg=6,rings=5,e=.6)
@piece('loot3')
def _():        # strawberry cake
    cyl((0,0,0),.34,.03,'f7f3ec',g=.7,seg=30); lathe([(.27,.03),(.28,.05),(.28,.13),(.28,.13),(.285,.14),(.285,.16),(.28,.17),(.28,.17),(.28,.27)],'f4b3c4',seg=30,g=.15,cols=['f0a9bd']*3+['fff4ea']*4+['f0a9bd']*2)
    lathe([(.27,.24),(.30,.25),(.305,.29),(.28,.325),(0,.33)],'fff4ea',seg=30,g=.4)
    for i in range(10): u=math.tau*i/10; h=.055+.045*(i*7%3)/2; ball((.288*math.cos(u),.288*math.sin(u),.245-h*.4),(.036,.036,h),'fff4ea',seg=9,rings=7,g=.4); v=u+.31; ball((.21*math.cos(v),.21*math.sin(v),.345),(.045,.045,.035),'fff4ea',seg=9,rings=6,g=.4)
    for x,y in ((0,0),(.10,.05),(-.08,.08),(.0,-.11)): lathe([(0,0),(.035,.0),(.055,.045),(.035,.10),(0,.12)],'e3263a',(x,y,.33),seg=12,g=.8); [ball((x+.028*math.cos(k*1.57),y+.028*math.sin(k*1.57),.445),(.026,.010,.008),'5fb04a',(0,0,k*1.57),7,4) for k in range(4)]
@piece('loot4')
def _():        # painted vase
    pr=[(0,0),(.10,0),(.115,.02),(.17,.13),(.205,.26),(.19,.37),(.115,.47),(.075,.52),(.07,.57),(.115,.64),(.125,.66),(.10,.655),(.05,.57),(0,.55)]; X=[]; 
    for (a,b),(c,d) in zip(pr[:12],pr[1:12]): X+=[(a+(c-a)*t,b+(d-b)*t) for t in (0,.25,.5,.75)]
    X+=pr[11:]; lathe(X,'2f74de',seg=30,g=1,cols=['fff6e6' if .185<z<.215 or .33<z<.355 or z<.03 or z>.625 else '27429a' if z>.655 or (r<.1 and z>.5 and 0) else '2f74de' for r,z in X])
    for i in range(7): u=math.tau*i/7; ball((.197*math.cos(u),.197*math.sin(u),.275),(.034,.034,.034),'ffd34d',seg=9,rings=7,g=.8)
    for s in (-1,1): tube([(s*.10,0,.55),(s*.21,0,.56),(s*.25,0,.46),(s*.185,0,.37)],.021,'fff6e6',n=12,g=1)
@piece('loot5')
def _():        # a small television with an aerial
    box((0,.02,.33),(.80,.34,.52),'e2725b',.10,g=.5,n=3); box((-.07,-.150,.34),(.58,.05,.42),'2b2d42',.05,g=.8); box((-.07,-.175,.34),(.50,.03,.34),'8fe3ff',.05,e=.45); ball((-.20,-.193,.42),(.07,.004,.035),'ffffff',(0,.5,0),10,5,e=.7)
    for z in (.44,.34): cyl((.30,-.150,z),.038,.04,'fff4ea',rot=(math.pi/2,0,0),seg=14,g=.6)
    for z in (.24,.21,.18): box((.30,-.155,z),(.09,.02,.014),'8f3f34',.005,n=1)
    for s in (-1,1): cyl((s*.26,0,0),.035,.09,'8a5336',r2=.05,seg=10); tube([(0,.04,.58),(s*.22,.04,.84)],.012,'c3c9d6',n=2,seg=7,g=.9); ball((s*.22,.04,.84),(.026,)*3,'c3c9d6',seg=8,rings=6,g=.9)
    ball((0,.04,.59),(.09,.07,.04),'2b2d42',seg=14,rings=6,g=.5); light(-.07,-.4,.34,'6fc4ff',.3)
@piece('loot6')
def _():        # the golden trash can
    lathe([(0,0),(.25,0),(.27,.02),(.305,.52),(.33,.52),(.335,.55),(.30,.57),(0,.57)],seg=30,**gold)
    for i in range(12): u=math.tau*i/12; tube([(.272*math.cos(u),.272*math.sin(u),.06),(.300*math.cos(u),.300*math.sin(u),.48)],.020,'ffd86a',seg=6,n=3,g=1)
    lathe([(.35,.56),(.355,.59),(.30,.65),(.12,.69),(0,.695)],'ffcb45',seg=30,g=1); tube([(-.08,0,.68),(-.07,0,.76),(.07,0,.76),(.08,0,.68)],.022,'f7b92e',n=10,g=1)
    for s in (-1,1): tube([(s*.29,0,.40),(s*.38,0,.41),(s*.38,0,.29),(s*.285,0,.28)],.020,'f7b92e',n=10,g=1)
    star((0,-.315,.30),.13,'fff3b0',thick=.18,e=.45); light(0,0,.6,'ffc24a',.7)
# ---------- gadgets: thrown ones are centred, traps stand on the floor
@piece('air_gadget1')
def _():        # pillow
    n=14; V=[];N=[];T=[];K=[]
    for s in (1,-1):
        b=len(V)
        for i in range(n+1):
            for j in range(n+1): x,y=i/n*2-1,j/n*2-1; q=max(0,(1-x*x)*(1-y*y))**.42; V.append((x*.31*(1-.10*(1-y*y)),y*.22*(1-.12*(1-x*x)),s*(.105*q+.004))); K.append(rgb('8fb8ee' if abs(x)>.62 and abs(x)<.78 else 'fffaf2'))
        for i in range(n):
            for j in range(n): a=b+i*(n+1)+j; f=[(a,a+n+1,a+n+2),(a,a+n+2,a+1)]; T+=f if s>0 else [(p,r,q) for p,q,r in f]
    V=np.array(V); T=np.array(T); N=np.zeros_like(V); f=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); [np.add.at(N,T[:,k],f) for k in range(3)]; kit.P.add(V,N,T,np.array(K),0)
@piece('air_gadget2')
def _():        # squeaky rubber duck
    ball((0,.03,-.05),(.16,.20,.13),'ff7ac0',seg=18,rings=12,g=.9); ball((0,-.09,.12),(.12,.12,.115),'ff7ac0',seg=16,rings=11,g=.9); ball((0,-.215,.105),(.06,.06,.025),'ffb02e',seg=12,rings=6,g=.8); ball((0,.21,.03),(.05,.08,.05),'ff7ac0',(.7,0,0),10,7,g=.9)
    for s in (-1,1): ball((s*.055,-.19,.155),(.022,.016,.026),'2b2d42',seg=8,rings=6,g=1); ball((s*.150,.05,-.03),(.035,.11,.07),'ff9fd3',(.2,0,0),10,7,g=.9)
@piece('gadget3')
def _():        # banana peel
    for k in range(4): u=k*math.pi/2+.4; d=np.array([math.cos(u),math.sin(u)]); q=lambda r,z:(*(d*r),z); tube([q(0,.17),q(.09,.16),q(.19,.06),q(.30,.035)],lambda t:.045*(1-.62*t),'ffd93b',n=12,g=.4); tube([q(.03,.125),q(.10,.115),q(.19,.030),q(.28,.018)],lambda t:.036*(1-.62*t),'fff3c0',n=10)
    cyl((0,0,.16),.030,.10,'c99a2e',r2=.022,seg=8); ball((0,0,.265),(.024,.024,.014),'6a4a1f',seg=8,rings=5)
@piece('gadget4')
def _():        # pots on a string
    def panl(x,y,z,rot,r,col): lathe([(0,0),(r*.86,0),(r,.03),(r,.15),(r*1.08,.16),(r*1.08,.175),(r*.92,.175),(r*.9,.04),(0,.035)],col,(x,y,z),rot,20,g=.9)
    panl(-.17,.02,.02,(0,0,0),.14,'e2725b'); tube([(-.17,-.13,.16),(-.17,-.32,.19)],.020,'2b2d42',n=2,g=.5); panl(.15,.06,.13,(1.15,.2,.5),.12,'9aa1b5'); tube([(.21,.15,.20),(.30,.28,.30)],.018,'2b2d42',n=2,g=.5)
    lathe([(0,0),(.16,0),(.165,.018),(.03,.045),(.028,.07),(0,.075)],'c3c9d6',(.03,-.14,.02),(.12,-.1,0),20,g=.9); tube([(-.30,.10,.16),(-.10,.20,.26),(.10,.10,.22),(.33,-.05,.10),(.36,-.20,.02)],.011,'f3e4c4',seg=6,n=22)
@piece('air_gadget5')
def _():        # tomato
    a=np.linspace(-math.pi/2,math.pi/2,13); lathe([(max(0,.185*math.cos(x)**.85)if math.cos(x)>1e-6 else 0,.15*math.sin(x)-(.03*max(0,math.sin(x))**8)) for x in a],'e8322a',seg=22,g=1)
    for i in range(5): u=i*math.tau/5; ball((.06*math.cos(u),.06*math.sin(u),.128),(.065,.024,.012),'4f9d3f',(0,.25,u),9,5)
    cyl((0,0,.12),.014,.06,'3f7d33',seg=7)
@piece('air_gadget6')
def _():        # stinky sock
    P=[(-.02,.04,.24),(-.02,.04,.10),(-.01,.03,-.04),(0,-.03,-.13),(0,-.14,-.16),(0,-.20,-.155)]; tube(P,lambda t:.082+.012*math.sin(t*5) if t<.93 else .06,'b9cf62',seg=14,n=26,g=.05); ball((0,-.20,-.155),(.080,.075,.078),'8fa63f',seg=14,rings=9); ball((0,.045,-.125),(.080,.070,.075),'8fa63f',seg=12,rings=8)
    for z in (.225,.17): ring((-.02,.04,z),.082,.018,'f7f3ec',seg=20,n=8)
    for x,z in ((.06,.05),(-.09,-.02)): ball((x,-.02,z),(.03,.03,.035),'7f9438',seg=8,rings=6)
@piece('gadget7')
def _():        # glue puddle
    n=40; r=lambda u:.42+.055*math.sin(3*u+1)+.04*math.sin(5*u); V=[(0,0,.045)];N=[(0,0,1)];T=[]
    prof=((.55,.047,.1),(.85,.040,.5),(.97,.022,1.4),(1.,.0,3))
    for q,z,s in prof:
        for i in range(n): u=math.tau*i/n; V.append((q*r(u)*math.cos(u),q*r(u)*.85*math.sin(u),z)); N.append((s*math.cos(u),s*math.sin(u),1))
    for i in range(n):
        j=(i+1)%n; T.append((0,1+i,1+j))
        for k in range(len(prof)-1): a,b=1+k*n+i,1+k*n+j; T+=[(a,a+n,b+n),(a,b+n,b)]
    kit.P.add(V,N,T,'e9f4ff',1); [ball((x,y,.04),(s,s,s*.6),'ffffff',seg=10,rings=7,g=1) for x,y,s in ((.12,.08,.05),(-.18,-.05,.035),(.02,-.16,.03))]
    cyl((-.10,.12,.05),.055,.20,'ffffff',rot=(1.25,0,.9),seg=14,g=.6); cyl((.015,.03,.095),.05,.02,'e2725b',rot=(1.25,0,.9),seg=14); lathe([(.045,0),(.012,.08),(0,.085)],'ff9a3d',(.035,.015,.105),(1.25,0,.9),12,g=.5)
@piece('gadget8')
def _():        # a present with a grin: the fake loot trap
    box((0,0,.17),(.36,.36,.32),'8f4ff0',.04,g=.5); box((0,0,.33),(.41,.41,.09),'a768ff',.03,g=.5); box((0,0,.19),(.075,.425,.385),'ffd34d',.02,g=.7); box((0,0,.19),(.425,.075,.385),'ffd34d',.02,g=.7)
    for s in (-1,1): ring((s*.085,0,.43),.062,.024,'ffd34d',rot=(math.pi/2,s*.5,0),scale=(1.25,.9,1),seg=18,n=8,g=.7); ball((s*.10,-.185,.20),(.034,.02,.048),'ffffff',seg=10,rings=7,g=.8); ball((s*.095,-.203,.195),(.017,.01,.026),'2b2d42',seg=8,rings=6,g=1)
    ball((0,0,.40),(.04,)*3,'ffd34d',seg=10,rings=7,g=.7); tube([(-.10,-.19,.11),(0,-.222,.07),(.10,-.19,.11)],.014,'2b2d42',n=10,seg=6)
# ---------- effects, one metre wide or so and scaled when used
@piece('air_star')
def _(): star((0,0,0),.5,'ffd34d',e=.45)
@piece('air_spark')
def _(): star((0,0,0),.5,'ffffff',e=.8)
@piece('air_puff')
def _(): ball((0,0,0),(.5,.5,.5),'ffffff',seg=18,rings=12)
@piece('air_drop')
def _(): lathe([(0,-.42),(.25,-.36),(.36,-.18),(.30,.04),(.14,.28),(0,.5)],'ffffff',seg=12,g=1)
@piece('air_coin')
def _(): cyl((0,.05,0),.5,.14,'ffc93a',rot=(math.pi/2,0,0),seg=22,b=.05,g=1); star((0,-.09,0),.30,'ffe58a',thick=.12,g=1)
@piece('air_dash')
def _(): [tube([(x-.16,0,.34),(x+.16,0,0),(x-.16,0,-.34)],.085,'ffffff',n=3,seg=10,g=.4) for x in (-.24,.14)]
@piece('air_note')
def _(): ball((-.16,0,-.30),(.20,.10,.15),'ff5fb0',(0,.3,0),12,8,g=.6); tube([(.02,0,-.28),(.02,0,.36)],.045,'ff5fb0',n=2,g=.6); tube([(.02,0,.36),(.16,0,.24),(.26,0,.04)],.05,'ff5fb0',n=8,g=.6)
@piece('air_z')
def _(): tube([(-.3,0,.36),(.3,0,.36)],.07,'dfe8ff',n=2,e=.5); tube([(.3,0,.36),(-.3,0,-.36)],.07,'dfe8ff',n=2,e=.5); tube([(-.3,0,-.36),(.3,0,-.36)],.07,'dfe8ff',n=2,e=.5); [ball((x,0,z),(.07,)*3,'dfe8ff',seg=8,rings=6,e=.5) for x in (-.3,.3) for z in (-.36,.36)]
@piece('air_shout')
def _(): lathe([(0,-.18),(.07,-.16),(.13,.40),(.09,.47),(0,.49)],'ff4a3a',seg=16,e=.55); ball((0,0,-.36),(.10,)*3,'ff4a3a',seg=14,rings=9,e=.55)
@piece('air_blanket')
def _():       # over the sleeping human; x runs from the chest to the feet, standing on the mattress
    n=26; m=22; V=[];T=[];K=[]
    for i in range(n+1):
        for j in range(m+1):
            x=i/n*2-1; u=(j/m*2-1); w=max(0,1-abs(x)**5)**.5; y=u; q=max(0,1-abs(u)**2.6)**.62; h=(.36+.05*math.sin(x*3+.6)-.05*x)*q*w; V.append((x*.74,y*.60,h+.012*math.sin(9*u+4*x)*q)); K.append(rgb('8fc4ea' if x<-.72 else '2f3d73'))
    for i in range(n):
        for j in range(m): a=i*(m+1)+j; T+=[(a,a+m+1,a+m+2),(a,a+m+2,a+1)]
    V=np.array(V); T=np.array(T); N=np.zeros_like(V); f=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); [np.add.at(N,T[:,k],f) for k in range(3)]; kit.P.add(V,N,T,np.array(K),0)
    for i in range(4,n,5):
        for j in range(3,m,4): a=i*(m+1)+j+(2 if i%2 else 0); q=N[a]/np.linalg.norm(N[a]); ball(V[a],(.045,.045,.008),'f2c14e',(-math.asin(q[1]),math.asin(q[0]),0),5,3) if j+2<m else 0
# ---------- outfits, on the reference raccoon: x right, y forward (towards the face), z up
@piece('air_propeller')
def _():
    lathe([(.375,1.60),(.385,1.63),(.36,1.72),(.27,1.83),(.14,1.89),(0,1.905)],'ffd34d',(0,.02,0),seg=26,g=.4,cols=['e63946']*2+['ffd34d']*4); ball((0,.36,1.625),(.27,.20,.035),'e63946',(-.12,0,0),18,7,g=.5); cyl((0,.02,1.89),.03,.10,'2b2d42',seg=10); ring((0,.02,1.625),.375,.020,'c92c3a',seg=28,n=7)
@piece('air_propeller_blade')
def _(): [ball((s*.17,0,0),(.17,.062,.016),'e63946' if s>0 else '2f8fe8',(s*.25,0,0),14,6,g=.7) for s in (-1,1)]; ball((0,0,.01),(.045,.045,.04),'ffd34d',seg=12,rings=7,g=.8)
@piece('air_chef')
def _(): lathe([(.285,1.60),(.30,1.61),(.30,1.77),(.285,1.79),(.20,1.79)],'fffaf2',(0,.02,0),seg=28,g=.1); ring((0,.02,1.625),.300,.016,'dfe6f2',seg=28,n=6)
@piece('air_wizard')
def _():
    lathe([(0,1.62),(.40,1.625),(.54,1.665),(.55,1.68),(.52,1.69),(.32,1.665),(.30,1.70),(.27,1.76),(0,1.76)],'5b3fc4',(0,.02,0),seg=32,g=.15); lathe([(.31,1.665),(.325,1.68),(.305,1.745),(.28,1.75)],'ffd34d',(0,.02,0),seg=30,g=.8); star((0,.345,1.715),.075,'fff3b0',thick=.3,g=.9)
@piece('air_crown')
def _():
    lathe([(.235,1.65),(.265,1.65),(.275,1.67),(.275,1.69),(.265,1.70),(.275,1.82),(.25,1.82),(.24,1.70),(.235,1.65)],'f7b92e',(0,.02,0),seg=30,g=1); ring((0,.02,1.675),.262,.026,'ffcf50',seg=30,n=8,g=1); lathe([(0,1.70),(.24,1.70),(.24,1.70),(.22,1.78),(0,1.84)],'b3263e',(0,.02,0),seg=24)
    for i in range(6): a=math.tau*i/6+math.pi/2; x,y=.262*math.cos(a),.02+.262*math.sin(a); lathe([(.075,1.79),(.055,1.84),(.0,1.95)],'f7b92e',(x,y,0),(0,0,a),10,g=1,scale=(.35,1,1)); ball((x,y,1.955),(.032,)*3,'fff3d0',seg=10,rings=7,g=1); ball((x*1.05,y*1.05-.001,1.755),(.03,.03,.034),['2fb5f0','e63946'][i%2],seg=8,rings=6,g=1)
@piece('air_nightcap')
def _():
    ring((0,0,1.655),.335,.070,'ffffff',seg=34,n=10)
    for i in range(20): a=math.tau*i/20; ball((.345*math.cos(a),.335*math.sin(a),1.655+.018*(i%2)),(.075,.075,.072),'fbf7f2',seg=9,rings=6)
@piece('air_shades')
def _():
    for s in (-1,1): ball((s*.20,.505,1.31),(.165,.035,.13),'20222f',(0,0,-s*.12),20,10,g=1); ring((s*.20,.505,1.31),.158,.022,'ff4f6d',rot=(math.pi/2,0,-s*.12),scale=(1.05,.83,1),seg=24,n=7,g=.8); tube([(s*.355,.48,1.34),(s*.45,.28,1.36),(s*.47,.02,1.36)],.018,'ff4f6d',n=8,seg=7,g=.8); ball((s*.20-.055,.543,1.365),(.030,.004,.018),'ffffff',(0,.5,0),8,5,e=.6)
    tube([(-.055,.525,1.34),(0,.54,1.36),(.055,.525,1.34)],.018,'ff4f6d',n=7,seg=7,g=.8)
@piece('air_monocle')
def _(): ring((.20,.505,1.31),.150,.020,rot=(math.pi/2,0,0),seg=28,n=8,**gold); tube([(.115,.515,1.38),(.145,.515,1.41),(.18,.515,1.425)],.009,'ffffff',n=7,seg=6,e=.7)
@piece('air_bandana')
def _(): lathe([(.485,1.435),(.505,1.45),(.51,1.50),(.505,1.55),(.485,1.565)],'d62839',(0,.05,0),seg=36,g=.1,scale=(1,.85,1)); [ball((.505*math.cos(a),.05+.434*math.sin(a),1.50),(.024,.024,.024),'fff4ea',seg=8,rings=5) for a in np.linspace(0,math.pi,8)]; ball((0,-.40,1.46),(.075,.05,.065),'c01f30',seg=12,rings=8)
@piece('air_scarf')
def _(): ring((0,.02,.985),.350,.085,'e63946',seg=34,n=10,scale=(1,.95,1)); ring((0,.02,.93),.372,.060,'f3f0ea',seg=34,n=9,scale=(1,.95,1)); ball((0,-.35,.97),(.10,.08,.10),'cf2b3a',seg=12,rings=8)
@piece('air_bell')
def _(): lathe([(.365,.925),(.383,.935),(.383,.985),(.365,.995)],'d62839',(0,.02,0),seg=34,g=.5,scale=(1,.95,1)); [ball((.383*math.cos(a),.02+.364*math.sin(a),.96),(.018,)*3,'ffd34d',seg=7,rings=5,g=1) for a in np.arange(12)*math.tau/12]
@piece('air_chain')
def _(): [ring((.375*math.cos(a),.02+.356*math.sin(a),.95),.036,.013,rot=(0 if i%2 else 1.2,0,a+math.pi/2),scale=(1.35,1,1),seg=12,n=6,**gold) for i,a in enumerate(np.arange(26)*math.tau/26)]
@piece('air_medal')
def _(): lathe([(.365,.92),(.383,.93),(.383,.945),(.383,.945),(.383,.965),(.383,.965),(.383,.98),(.365,.99)],'2f8fe8',(0,.02,0),seg=34,g=.2,scale=(1,.95,1),cols=['2f8fe8']*3+['ffffff']*2+['2f8fe8']*3)
@piece('air_ribbon')
def _():
    for s in (-1,1): ball((.16+s*.13,-.98,.75),(.125,.055,.085),'ff7eb6',(0,s*.25,0),14,9,g=.5); ball((.16+s*.15,-.965,.75),(.065,.05,.040),'e25a98',(0,s*.25,0),10,7)
    ball((.16,-.97,.74),(.055,.06,.055),'ff9cc8',seg=12,rings=8,g=.5)
# rope ends: radius 1 around the origin, hanging from +z
@piece('air_end')
def _(): ball((0,0,0),(1,1,1),'ffffff',seg=20,rings=13,g=.5)
@piece('air_end_bell')
def _(): ball((0,0,0),(1,1,1),seg=20,rings=13,**gold); ring((0,0,-.05),1.0,.09,seg=24,n=7,**gold); ball((0,0,-.78),(.30,.30,.28),'5a3a18',seg=10,rings=7); tube([(0,-.98,-.25),(0,-.80,-.62),(0,0,-.99),(0,.80,-.62),(0,.98,-.25)],.06,'5a3a18',n=16,seg=6); ring((0,0,1.05),.20,.07,rot=(math.pi/2,0,0),seg=14,n=7,**gold)
@piece('air_end_chain')
def _(): cyl((0,-.14,0),1.,.28,'f7b92e',rot=(-math.pi/2,0,0),seg=28,b=.08,g=1); [star((0,s*.16,0),.62,'ffe58a',thick=.14*1,g=1) for s in (-1,1)]
@piece('air_end_medal')
def _(): cyl((0,-.14,0),1.,.28,'ffd34d',rot=(-math.pi/2,0,0),seg=28,b=.08,g=1); [ring((0,s*.15,0),.80,.06,'f7b92e',rot=(math.pi/2,0,0),seg=26,n=6,g=1) for s in (-1,1)]; [star((0,s*.16,0),.60,'fff3b0',thick=.16,g=1) for s in (-1,1)]
@piece('air_end_balloon')
def _(): a=np.linspace(-math.pi/2,math.pi/2,15); lathe([(max(0,math.cos(x))*(1-.10*math.sin(x)),1.12*math.sin(x)) for x in a],'ff5d73',seg=24,g=1); lathe([(.05,1.08),(.15,1.24),(0,1.22)],'e2435a',seg=10,g=.5); ball((-.42,-.62,-.42),(.16,.08,.26),'ffd0d7',(.5,.3,.4),10,7,e=.35)
@piece('air_end_cans')
def _(): cyl((0,0,-.95),.72,1.9,'c3c9d6',seg=22,b=.06,g=1); lathe([(.735,-.62),(.745,-.60),(.745,.58),(.735,.60)],'e2725b',seg=22,g=.4); [ring((0,0,z),.735,.05,'dfe4ee',seg=22,n=6,g=1) for z in (-.8,.8)]; [star((0,s*.76,0),.40,'fff4ea',thick=.12,g=.4) for s in (-1,1)]
@piece('air_end_lantern')
def _(): lathe([(.35,-.95),(.75,-.62),(.98,-.2),(1.,.1),(.80,.6),(.40,.92)],'ffe3a0',seg=20,e=.75); [ring((0,0,z),r,.045,'c9743a',seg=20,n=6) for z,r in ((-.62,.76),(-.2,.99),(.25,.96),(.6,.81))]; cyl((0,0,-1.12),.40,.2,'8a3b2a',seg=16,g=.4); cyl((0,0,.88),.44,.2,'8a3b2a',seg=16,g=.4); ring((0,0,1.18),.16,.05,'8a3b2a',rot=(math.pi/2,0,0),seg=12,n=6); light(0,0,0,'ffd58a',.6)
@piece('air_end_wizard')
def _(): star((0,0,0),1.25,'ffd34d',e=.35)
@piece('air_end_nightcap')
def _(): ball((0,0,0),(.92,.92,.92),'fffaf4',seg=14,rings=9); [ball((.55*math.cos(i*2.4)*math.sqrt(1-(1-2*(i+.5)/16)**2),.55*math.sin(i*2.4)*math.sqrt(1-(1-2*(i+.5)/16)**2),.55*(1-2*(i+.5)/16)),(.55,.55,.55),'fffaf4',seg=9,rings=6) for i in range(16)]
# ---------- the room behind the menus: wall at y=0, floor in front of it (towards -y)
@piece('stage')
def _():
    for a,b in ((-9,-3.35),(-1.25,11)): box(((a+b)/2,.1,2.6),(b-a,.2,5.2),'5d6fa8',.01,n=1,g=.1)
    box((-2.3,.1,.55),(2.1,.2,1.1),'5d6fa8',.01,n=1,g=.1); box((-2.3,.1,4.1),(2.1,.2,2.2),'5d6fa8',.01,n=1,g=.1); box((1,-.03,.16),(20,.07,.32),'f1e3cf',.03,g=.5); box((1,-.015,1.02),(20,.04,.06),'f1e3cf',.015,g=.5)
    for i in range(24): x=-8.6+i*.82; box((x,-.004,.66),(.62,.02,.50),'5063a0',.01,n=1,g=.1)
    box((-2.3,.6,2.2),(5,.05,4),'16245a',.01,n=1,e=.16); ball((-1.85,.5,2.55),(.30,.02,.30),'fff4cf',seg=26,rings=5,e=.95)
    r=np.random.default_rng(4)
    for i in range(26): ball((-3.3+2.1*r.random(),.52,1.2+1.8*r.random()),(.012+.012*r.random(),.008,.012+.012*r.random()),'ffffff',seg=5,rings=3,e=.9)
    for x in (-3.35,-1.25,-2.3): box((x,-.02,2.05),(.13 if x!=-2.3 else .07,.16,2.0),'f1e3cf',.03,g=.5)
    for z in (1.07,3.03,2.05): box((-2.3,-.02,z),(2.2,.16,.13 if z!=2.05 else .07),'f1e3cf',.03,g=.5)
    box((-2.3,-.12,1.05),(2.5,.34,.09),'f1e3cf',.03,g=.5); [box((x,-.10,2.1),(.42,.14,2.25),'e2725b',.06,g=0) for x in (-3.72,-.88)]; [tube([(x+.13*k,-.18,1.05),(x+.13*k,-.18,3.1)],.045,'d4614b',n=2,seg=8) for x in (-3.72,-.88) for k in (-1,0,1)]; tube([(-4.1,-.16,3.25),(-.5,-.16,3.25)],.035,'8a5336',n=2,g=.6)
    def put(name,x,y,s,turn=0):
        V,N,K,T=HOUSE[name][2].done(); V=V@kit.euler((0,0,turn)).T*s+np.array([x,y,0]); kit.P.V.append(V); kit.P.N.append(N@kit.euler((0,0,turn)).T); kit.P.K.append(K); kit.P.T.append(T+kit.P.n); kit.P.n+=len(V)
    put('lamp',.62,-.75,1.25); put('sofa3',3.1,-.75,1.3); put('plant',-4.3,-1.0,1.5); put('shelf2',6.4,-.45,1.5); put('toybox',-3.0,-.75,1.05,.2); put('rug_round',0,-3.2,.95); put('plant',5.2,-.8,1.4)
    for x,z,w,h,c,q in ((2.4,2.45,1.1,.8,'f2b63a','8fd0c4'),(3.75,2.55,.75,.95,'8a5336','e2725b')): box((x,-.04,z),(w,.07,h),c,.03,g=.6); box((x,-.075,z),(w-.16,.03,h-.16),q,.01,n=1); ball((x-.08,-.092,z-.14),(w*.32,.008,h*.18),'4f9d69' if q[0]=='8' else '9aa1b5',seg=16,rings=5)
    light(.62,-1.05,1.45,'ffb45e',1.6)
if __name__=='__main__': kit.write(f'{kit.OUT}/Props.bytes',PIECES)
