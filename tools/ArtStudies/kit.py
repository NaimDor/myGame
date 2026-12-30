# The house kit: furniture, walls, garden and floor textures for the game, in the Moonlit style.
#   python kit.py OUTDIR      writes House.bytes and floor-*.png (needs bpy, only for its fast ray casting)
# Pieces are built facing -Y (towards the camera), in metres, Z up, standing on z=0 around the middle of their footprint.
# Colour alpha is the material: 1 is matte, down to .5 is glossier, below .5 glows (0 is brightest). Unity gives plain shapes alpha 1.
import sys,struct,math,os
import numpy as np
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
OUT=sys.argv[1] if len(sys.argv)>1 else '.'; rnd=np.random.default_rng(7)
C=dict(cream='f1e3cf',wood='8a5336',wood2='a9683f',dark='2b2d42',coral='e2725b',yellow='f2c14e',teal='1f9e8a',mint='9fd3c0',white='f7f3ec',leaf='4f9d69',leaf2='3b8257',red='d8434a',blue='4f7fd6',sky='8fc4ea',pink='f29bb0',gold='f2b63a',grey='9aa1b5',steel='c3c9d6',purple='8a6fc4',orange='ee8a3c',navy='2f3d73',screen='8fdcff',glow='ffd58a',tan='c99a68')
def rgb(c): h=C.get(c,c); return np.array([int(h[i:i+2],16) for i in (0,2,4)],float)
class Piece:
    def __init__(s): s.V=[];s.N=[];s.K=[];s.T=[];s.n=0;s.lights=[]
    def add(s,V,N,T,col,g=0,e=0,rot=(0,0,0),at=(0,0,0)):
        R=euler(rot); V=np.asarray(V,float)@R.T+np.array(at); N=np.asarray(N,float)@R.T; N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-12
        k=np.zeros((len(V),4)); k[:,:3]=col if isinstance(col,np.ndarray) and col.ndim==2 else rgb(col); k[:,3]=round(255*(.49-.49*e)) if e else round(255*(1-.45*g))
        s.V.append(V);s.N.append(N);s.K.append(k);s.T.append(np.asarray(T,int)+s.n);s.n+=len(V)
    def done(s): return np.concatenate(s.V),np.concatenate(s.N),np.concatenate(s.K),np.concatenate(s.T)
def euler(r):
    x,y,z=r; cx,sx,cy,sy,cz,sz=math.cos(x),math.sin(x),math.cos(y),math.sin(y),math.cos(z),math.sin(z)
    return np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])@np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]])
P=None; PIECES={}
def piece(name,w=0,d=0):
    def deco(f):
        global P
        P=Piece(); f(); PIECES[name]=(w,d,P); return f
    return deco
def box(at,size,col,r=.04,rot=(0,0,0),g=.25,e=0,n=2):
    h=np.array(size,float)/2; r=min(r,h.min()*.98); a=np.r_[np.linspace(-1,0,n+1)*r,np.linspace(0,1,n+1)*r]; m=len(a); sg=np.r_[-np.ones(n+1),np.ones(n+1)]
    V=[];N=[];T=[]
    for ax in range(3):
        for s in (-1,1):
            u,v=(ax+1)%3,(ax+2)%3; i,j=np.meshgrid(range(m),range(m),indexing='ij'); i=i.ravel(); j=j.ravel()
            o=np.zeros((m*m,3)); o[:,ax]=s*r; o[:,u]=a[i]; o[:,v]=a[j]; nn=o/np.linalg.norm(o,axis=1,keepdims=True); core=np.zeros((m*m,3)); core[:,ax]=s*(h[ax]-r); core[:,u]=sg[i]*(h[u]-r); core[:,v]=sg[j]*(h[v]-r)
            b=len(V)*m*m; V.append(core+nn*r); N.append(nn)
            for p in range(m-1):
                for q in range(m-1):
                    x0,x1,x2,x3=b+p*m+q,b+(p+1)*m+q,b+(p+1)*m+q+1,b+p*m+q+1; T+= [(x0,x1,x2),(x0,x2,x3)] if s>0 else [(x0,x2,x1),(x0,x3,x2)]
    P.add(np.concatenate(V),np.concatenate(N),T,col,g,e,rot,at)
def lathe(prof,col,at=(0,0,0),rot=(0,0,0),seg=20,g=.25,e=0,scale=(1,1,1),cols=None):
    """prof: (radius, z) from bottom to top. Repeat a point for a hard edge."""
    p=np.array(prof,float); m=len(p); d=np.zeros((m,2))
    for i in range(m):
        t=np.zeros(2)
        if i>0 and np.abs(p[i]-p[i-1]).sum()>1e-6: q=p[i]-p[i-1]; t+=q/np.linalg.norm(q)
        if i<m-1 and np.abs(p[i+1]-p[i]).sum()>1e-6: q=p[i+1]-p[i]; t+=q/np.linalg.norm(q)
        d[i]=(t[1],-t[0])
    V=[];N=[];T=[];K=[]
    for i in range(m):
        for k in range(seg): u=math.tau*k/seg; V.append((p[i,0]*math.cos(u),p[i,0]*math.sin(u),p[i,1])); N.append((d[i,0]*math.cos(u),d[i,0]*math.sin(u),d[i,1])); K.append(rgb(cols[i]) if cols else rgb(col))
    for i in range(m-1):
        if np.abs(p[i+1]-p[i]).sum()<1e-6: continue
        for k in range(seg):
            a,b,c_,e_=i*seg+k,i*seg+(k+1)%seg,(i+1)*seg+(k+1)%seg,(i+1)*seg+k
            if p[i,0]>1e-6: T.append((a,b,c_))
            if p[i+1,0]>1e-6: T.append((a,c_,e_))
    s=np.array(scale,float); P.add(np.array(V)*s,np.array(N)/s,T,np.array(K),g,e,rot,at)
def cyl(at,r,h,col,r2=None,b=.02,seg=20,**k):
    r2=r if r2 is None else r2; b=min(b,h*.45,r*.9,r2*.9); q=.7071
    lathe([(0,0),(r-b,0),(r-b*(1-q),b*(1-q)),(r,b),(r2,h-b),(r2-b*(1-q),h-b*(1-q)),(r2-b,h),(0,h)],col,at,seg=seg,**k)
def ball(at,size,col,rot=(0,0,0),seg=14,rings=9,**k):
    a=np.linspace(-math.pi/2,math.pi/2,rings); lathe([(max(0,math.cos(x)),math.sin(x)) for x in a],col,at,rot,seg,scale=size,**k)
def tube(pts,rad,col,seg=8,n=10,**k):
    Q=np.array(pts,float); t=np.linspace(0,len(Q)-1,n); X=[]
    for x in t:
        i=min(int(x),len(Q)-2); f=x-i; p0,p1,p2,p3=Q[max(i-1,0)],Q[i],Q[i+1],Q[min(i+2,len(Q)-1)]; X.append(.5*(2*p1+(p2-p0)*f+(2*p0-5*p1+4*p2-p3)*f*f+(3*p1-p0-3*p2+p3)*f**3))
    X=np.array(X); D=np.gradient(X,axis=0); D/=np.linalg.norm(D,axis=1,keepdims=True); up=np.array([0,0,1.]) if abs(D[0,2])<.9 else np.array([1.,0,0]); V=[];N=[];T=[]
    for i in range(n):
        up=up-D[i]*(up@D[i]); up/=np.linalg.norm(up); s=np.cross(D[i],up); r=rad(i/(n-1)) if callable(rad) else rad
        for j in range(seg): u=math.tau*j/seg; o=up*math.cos(u)+s*math.sin(u); V.append(X[i]+o*r); N.append(o)
    for i in range(n-1):
        for j in range(seg): a,b,c_,e_=i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j; T+=[(a,c_,b),(a,e_,c_)]
    for i,s in ((0,-1),(n-1,1)):
        b=len(V); V.append(X[i]); N.append(D[i]*s)
        for j in range(seg): T.append((b,i*seg+j,i*seg+(j+1)%seg) if s<0 else (b,i*seg+(j+1)%seg,i*seg+j))
    P.add(V,N,[(a,c_,b) for a,b,c_ in T] if np.cross(V[1]-X[0],V[0]-X[0])@D[0]<0 else T,col,**k)
def light(x,y,z,col,power): P.lights.append((x,y,z,*[(c/255)**2.2 for c in rgb(col)],power))
def shade(at,s=1,col='glow',power=1.):       # a table lamp
    x,y,z=at; cyl((x,y,z),.10*s,.03*s,'cream',g=.6); cyl((x,y,z+.03*s),.035*s,.16*s,'cream',g=.6); lathe([(.19*s,.16*s),(.12*s,.42*s),(.12*s,.42*s),(0,.42*s)],'ffd9a0',at,e=.80); light(x,y,z+.3*s,'ffb45e',power)
def pot(at,s=1,col='cream',n=9,leaf='leaf',tall=1.):
    x,y,z=at; lathe([(0,0),(.15*s,0),(.21*s,.30*s),(.23*s,.30*s),(.23*s,.36*s),(.19*s,.36*s),(.18*s,.32*s),(0,.32*s)],col,at,g=.5,cols=[col]*6+['5a3a2a']*2)
    for i in range(n):
        u=i*2.399; r=(.10+.07*(i%3))*s; h=(.52+.13*(i%4)*tall)*s; ball((x+r*math.cos(u)*1.5,y+r*math.sin(u)*1.5,z+h),(.085*s,.035*s,.24*s),leaf if i%2 else 'leaf2',(-math.sin(u)*.65,math.cos(u)*.65,u),10,7,g=.35)
def books(x0,x1,y,z,h=.24,d=.2):
    x=x0; cs=['coral','teal','yellow','blue','cream','purple','red','mint']
    while x<x1-.03: w=rnd.uniform(.045,.085); hh=h*rnd.uniform(.72,1); box((x+w/2,y,z+hh/2),(w*.92,d,hh),cs[rnd.integers(8)],.012,n=1,g=.1); x+=w+(.06 if rnd.random()<.12 else 0)
def legs(w,d,h,col='wood',r=.035,z=0,cx=0,cy=0):
    for a in (-1,1):
        for b in (-1,1): cyl((cx+a*w/2,cy+b*d/2,z),r,h,col,r2=r*1.2,seg=10,b=.01)
def drawers(xs,zs,w,h,y,col,knob='gold'):
    for x in xs:
        for z in zs: box((x,y,z),(w,.035,h),col,.015,n=1); ball((x,y-.03,z),(.024,.024,.024),knob,seg=8,rings=5,g=.8)
# ---------- living room
def sofa(w,seats,col,pil):
    d=.86; box((0,.02,.20),(w-.1,d-.12,.28),col,.07,g=.12); box((0,.30,.50),(w-.06,.26,.72),col,.12,g=.12)
    for s in (-1,1): box((s*(w/2-.12),-.02,.33),(.22,d,.52),col,.10,g=.12)
    sw=(w-.46)/seats
    for i in range(seats): box((-w/2+.23+sw*(i+.5),-.07,.42),(sw-.02,.58,.20),col,.075,g=.12)
    for x,c,r in pil: box((x,.10,.62),(.34,.13,.32),c,.06,(-.35,.15*r,.12*r),g=.08)
    legs(w-.3,.6,.07,'wood',.03)
@piece('sofa2',2,1)
def _(): sofa(1.9,2,'coral',[(-.48,'yellow',1)])
@piece('sofa3',3,1)
def _(): sofa(2.9,3,'coral',[(-.95,'yellow',1),(.95,'teal',-1),(.70,'cream',-1)])
@piece('armchair',1,1)
def _(): sofa(.94,1,'teal',[(.02,'yellow',1)])
@piece('plant',1,1)
def _(): pot((0,0,0),1.15,'cream',12)
@piece('lamp',1,1)
def _(): cyl((0,0,.50),.36,.06,'wood',g=.5); cyl((0,0,.03),.05,.48,'wood',seg=10); cyl((0,0,0),.22,.05,'wood'); shade((0,0,.56),1.25,power=1.5)
@piece('tv',2,1)
def _():
    box((0,.08,.27),(1.84,.62,.50),'wood',.05,g=.45); drawers((-.46,.46),(.28,),.82,.34,-.245,'wood2'); legs(1.6,.4,.05,'dark',.03,cy=.08)
    box((0,.12,.86),(1.16,.08,.62),'dark',.03,g=.6); box((0,.075,.87),(1.06,.02,.52),'screen',.005,e=.42,n=1); cyl((0,.12,.52),.16,.03,'dark'); light(0,-.35,.7,'6fc4ff',.75); pot((-.76,.10,.52),.42,'coral',7); box((.74,.06,.57),(.22,.16,.10),'cream',.03)
def shelf(w):
    box((0,.22,.52),(w,.10,1.04),'wood',.02); 
    for s in (-1,1): box((s*(w/2-.03),.02,.52),(.07,.50,1.04),'wood',.025,g=.45)
    for z in (.05,.39,.72,1.05): box((0,.02,z),(w,.50 if z<1 else .56,.06),'wood' if z<1 else 'wood2',.025,g=.45)
    for z in (.08,.42,.75): books(-w/2+.09,w/2-.1-rnd.uniform(0,.35),.03,z,.26,.30)
    lathe([(0,0),(.05,0),(.11,.10),(.10,.18),(.045,.25),(.06,.30),(.04,.29),(0,.2)],'teal',(w/2-.32,0,1.08),g=.8,seg=16); ball((-w/2+.32,0,1.17),(.10,.10,.10),'gold',g=.8); cyl((-w/2+.32,0,1.08),.06,.03,'wood')
@piece('shelf2',2,1)
def _(): shelf(1.84)
@piece('shelf3',3,1)
def _(): shelf(2.84)
@piece('sideboard',3,1)
def _():
    box((0,.05,.37),(2.8,.68,.62),'wood',.05,g=.45); legs(2.5,.45,.08,'dark',.035,cy=.05); drawers((-1.02,-.34,.34,1.02),(.38,),.62,.46,-.30,'wood2'); shade((-1.05,.05,.68),1.05,power=1.3); pot((1.05,.05,.68),.55,'teal',9)
    for x,c,h in ((-.32,'coral',.30),(.0,'cream',.38),(.32,'yellow',.26)): box((x,.16,.68+h/2),(.26,.04,h),c,.015,(-.12,0,0)); box((x,.135,.68+h/2),(.19,.02,h-.07),'sky',.005,(-.12,0,0),n=1)
@piece('tank',1,1)
def _():
    box((0,0,.25),(.86,.62,.50),'dark',.04,g=.4); box((0,0,.76),(.84,.58,.50),'6fd0ea',.04,g=1,e=.10); box((0,0,1.03),(.88,.62,.07),'dark',.025); box((0,-.292,.555),(.78,.02,.08),'tan',.01,n=1)
    for x,z,c in ((-.18,.80,'orange'),(.14,.90,'orange'),(.20,.69,'yellow')): ball((x,-.30,z),(.075,.02,.045),c,seg=10,rings=7); ball((x+.075,-.30,z),(.035,.012,.045),c,seg=8,rings=5)
    for x in (-.28,.30): ball((x,-.298,.70),(.03,.012,.14),'leaf',seg=8,rings=7)
    light(0,-.3,.75,'59c8f0',.8)
@piece('coffee',2,2)
def _():
    cyl((0,0,.36),.72,.08,'wood2',seg=32,g=.6,b=.035); legs(.8,.8,.37,'wood',.05); cyl((0,0,.12),.52,.04,'wood',seg=24)
    lathe([(0,0),(.09,0),(.15,.12),(.07,.24),(.10,.28),(.06,.26),(0,.2)],'blue',(.18,.12,.44),g=.8,seg=16)
    for i in range(5): u=i*1.26; ball((.18+.09*math.cos(u),.12+.09*math.sin(u),.80+.03*(i%2)),(.075,.075,.06),['pink','cream','coral'][i%3],seg=10,rings=6); 
    for i in range(3): box((-.30,-.05,.465+.045*i),(.34,.25,.04),['coral','cream','teal'][i],.01,(0,0,.3*i-.2),n=1)
    cyl((.1,-.40,.44),.06,.10,'cream',seg=14)
    for a in (0,2.2,4.1): cyl((.0+.0*a,0,0),.001,.001,'cream',seg=3)
@piece('piano',2,1)
def _():
    box((0,.16,.52),(1.80,.42,1.04),'dark',.05,g=.9); box((0,-.14,.56),(1.76,.36,.12),'dark',.03,g=.9); box((0,-.20,.63),(1.60,.20,.035),'white',.01,g=.6,n=1)
    for i in range(16):
        if i%7 not in (2,6): box((-.75+i*.1,-.165,.655),(.05,.12,.03),'dark',.008,n=1,g=.6)
    for s in (-1,1): box((s*.82,-.24,.27),(.09,.12,.54),'dark',.03,g=.9)
    box((0,-.10,.86),(.5,.04,.30),'cream',.01,(-.2,0,0)); shade((.66,.16,1.04),.75,power=1.)
# ---------- kitchen
def counter(w,top='cream',body='mint'):
    box((0,.04,.40),(w,.76,.72),body,.03); box((0,.02,.80),(w+.04,.86,.08),top,.03,g=.7); box((0,.0,.03),(w-.06,.70,.06),'dark',.01,n=1)
@piece('sink',2,1)
def _():
    counter(1.88); drawers((-.70,-.23,.23,.70),(.42,),.42,.52,-.345,'c5e6d9'); box((-.42,.0,.845),(.66,.52,.03),'steel',.02,g=.9); box((-.42,.0,.85),(.54,.40,.03),'7d8598',.02,g=.8); tube([(-.42,.32,.84),(-.42,.32,1.08),(-.42,.18,1.16),(-.42,.06,1.08)],.026,'steel',g=.95)
    for i in range(3): cyl((.30,.18,.84+.035*i),.15-.01*i,.03,['white','sky','white'][i],seg=18,g=.7)
    lathe([(0,0),(.05,0),(.05,.16),(.02,.21),(.02,.25),(0,.25)],'leaf',(-.02,.28,.84),g=.8,seg=12); cyl((.68,.10,.84),.10,.16,'coral',seg=16,g=.7)
@piece('stove',2,1)
def _():
    counter(1.88); box((-.46,-.0,.42),(.86,.80,.80),'white',.04,g=.7); box((-.46,-.405,.40),(.66,.02,.38),'dark',.03,g=.9,n=1); box((-.46,-.412,.38),(.50,.02,.22),'ff9a4a',.01,e=.35,n=1); tube([(-.76,-.45,.66),(-.16,-.45,.66)],.022,'steel',n=3,g=.9); light(-.46,-.7,.4,'ff8a3a',.55)
    for x in (-.68,-.24):
        for y in (-.20,.20): cyl((x,y,.835),.14,.02,'dark',seg=16)
    lathe([(0,0),(.15,0),(.17,.04),(.17,.20),(.18,.20),(.18,.23),(0,.26)],'red',(-.24,.20,.855),g=.8,seg=18); ball((-.24,.20,1.13),(.03,.03,.03),'dark',seg=8,rings=5); cyl((-.68,-.20,.855),.15,.05,'dark',seg=18); tube([(-.68,-.33,.89),(-.68,-.52,.92)],.02,'wood',n=3)
    drawers((.24,.70),(.42,),.42,.52,-.345,'c5e6d9'); box((.48,.02,.86),(.46,.32,.035),'wood2',.015); 
    for i in range(3): ball((.38+.10*i,.03,.905),(.055,.055,.055),['red','red','yellow'][i],seg=10,rings=7,g=.7)
@piece('counter3',3,1)
def _():
    counter(2.88); drawers((-1.18,-.71,-.24,.24,.71,1.18),(.42,),.42,.52,-.345,'c5e6d9'); box((-.95,.10,1.0),(.52,.36,.32),'coral',.06,g=.7); box((-1.0,-.085,1.0),(.32,.02,.20),'dark',.02,g=.9,n=1); ball((-.74,-.09,1.05),(.02,.02,.02),'cream',seg=8,rings=5)
    lathe([(0,0),(.12,0),(.24,.10),(.25,.10),(.13,.02),(0,.02)],'white',(.05,0,.84),g=.7,seg=20)
    for i in range(5): u=i*1.256; ball((.05+.11*math.cos(u),.11*math.sin(u),.94),(.07,.07,.07),['red','orange','yellow','leaf','orange'][i],seg=10,rings=7,g=.6)
    ball((.05,0,1.0),(.075,.075,.075),'red',seg=10,rings=7,g=.6); shade((1.12,.10,.84),.9,power=1.2); cyl((.62,.14,.84),.11,.20,'yellow',seg=16,g=.6); cyl((.62,.14,1.04),.115,.03,'wood',seg=16)
@piece('fridge',1,1)
def _():
    box((0,.03,.62),(.86,.80,1.20),'mint',.10,g=.8); box((0,-.38,.86),(.80,.05,.66),'b4dfcf',.05,g=.8); box((0,-.38,.28),(.80,.05,.42),'b4dfcf',.05,g=.8); tube([(-.30,-.43,.62),(-.30,-.45,.70),(-.30,-.45,.95),(-.30,-.43,1.02)],.022,'steel',g=.95); tube([(-.30,-.43,.34),(-.30,-.45,.38),(-.30,-.43,.44)],.022,'steel',g=.95)
    for x,z,c in ((.05,1.0,'yellow'),(.22,.90,'coral'),(.12,.76,'cream')): box((x,-.41,z),(.13,.012,.13),c,.004,(0,.12,0),n=1,g=0)
@piece('dining',2,2)
def _():
    box((0,0,.60),(1.30,1.10,.08),'wood2',.04,g=.6); legs(1.0,.8,.58,'wood',.05)
    for x,y,r in ((-.35,-.72,0),(.35,-.72,0),(-.35,.72,math.pi),(.35,.72,math.pi)):
        s=1 if r==0 else -1; box((x,y,.34),(.40,.38,.07),'coral',.03); legs(.28,.26,.32,'wood',.024,cx=x,cy=y); box((x,y-.17*s,.60),(.40,.06,.42),'coral',.03)
    box((0,0,.648),(.42,1.12,.015),'cream',.006,n=1,g=0)
    for x,y in ((-.38,-.28),(.38,-.28),(-.38,.28),(.38,.28)): cyl((x,y,.64),.15,.025,'white',seg=18,g=.7); cyl((x,y,.655),.09,.018,'sky',seg=14,g=.7)
    for x,h in ((-.09,.24),(.0,.32),(.09,.20)): cyl((x,0,.65),.028,h,'white',seg=10); ball((x,0,.65+h+.045),(.02,.02,.045),'ffd98a',seg=8,rings=6,e=1)
    light(0,0,1.0,'ffb45e',1.4)
# ---------- bathroom
@piece('tub',2,1)
def _():
    box((0,0,.32),(1.84,.84,.50),'white',.20,g=.9,n=3); box((0,0,.555),(1.54,.58,.05),'8fd8f0',.02,g=1); legs(1.4,.5,.10,'gold',.05)
    for i in range(16): u=i*2.399; r=.08+.045*i; ball((min(.66,max(-.66,r*math.cos(u)*1.1)),max(-.22,min(.22,r*math.sin(u)*.5)),.60),(.10,.10,.085),'white',seg=9,rings=6,g=.6)
    ball((.35,-.08,.72),(.10,.085,.075),'yellow',seg=12,rings=8,g=.6); ball((.29,-.08,.82),(.055,.055,.055),'yellow',seg=10,rings=7,g=.6); ball((.235,-.08,.815),(.03,.022,.014),'orange',seg=8,rings=5); tube([(-.80,0,.55),(-.80,0,.86),(-.66,0,.90),(-.60,0,.82)],.03,'gold',g=.95)
@piece('toilet',1,1)
def _(): box((0,.26,.58),(.56,.24,.52),'white',.07,g=.9); box((0,.26,.86),(.62,.30,.07),'white',.03,g=.9); lathe([(0,0),(.17,0),(.14,.14),(.26,.34),(.27,.40),(0,.40)],'white',(0,-.08,0),g=.9,scale=(1,1.25,1)); lathe([(0,.40),(.27,.40),(.28,.43),(.26,.46),(0,.46)],'sky',(0,-.08,0),g=.7,scale=(1,1.25,1)); ball((.16,.26,.90),(.035,.035,.02),'gold',seg=8,rings=5,g=.9)
@piece('basin',1,1)
def _():
    box((0,.05,.34),(.86,.66,.64),'sky',.05,g=.5); drawers((-.2,.2),(.34,),.36,.46,-.285,'b7dcf2'); box((0,.03,.70),(.92,.76,.09),'white',.04,g=.9); lathe([(0,0),(.20,0),(.27,.04),(.27,.04),(.22,.05),(0,.012)],'white',(0,-.02,.735),g=.9); tube([(0,.28,.74),(0,.28,.94),(0,.18,1.0),(0,.10,.93)],.024,'gold',g=.95); cyl((.32,.20,.74),.05,.12,'coral',seg=12); cyl((-.32,.22,.74),.06,.10,'mint',seg=12)
@piece('washer',1,1)
def _():
    box((0,.02,.45),(.88,.80,.88),'white',.07,g=.8); lathe([(.29,0),(.31,.03),(.27,.06),(.24,.03),(.24,.03),(0,.045)],'steel',(0,-.37,.43),(math.pi/2,0,0),g=.95,cols=['steel']*4+['4a6fa8']*2); box((-.24,-.385,.80),(.26,.02,.09),'sky',.02,n=1); cyl((.26,-.38,.80),.045,.03,'coral',rot=(math.pi/2,0,0),seg=12)
    for i in range(3): box((-.05+.03*i,.05,.93+.075*i),(.52,.40,.075),['pink','cream','sky'][i],.035,(0,0,.08*i),g=0)
@piece('vanity',3,1)
def _():
    box((0,.05,.34),(2.84,.70,.64),'sky',.05,g=.5); drawers((-1.1,-.55,0,.55,1.1),(.34,),.48,.46,-.31,'b7dcf2'); box((0,.03,.70),(2.92,.80,.09),'white',.04,g=.9)
    for x in (-.75,.75): lathe([(0,0),(.22,0),(.30,.05),(.30,.05),(.25,.06),(0,.012)],'white',(x,-.04,.735),g=.9); tube([(x,.28,.74),(x,.28,.96),(x,.16,1.02),(x,.08,.94)],.026,'gold',g=.95)
    pot((0,.10,.745),.45,'coral',8); shade((1.25,.12,.745),.75,power=1.); 
    for i in range(3): cyl((-1.22+.14*i,.18,.745),.05,.10+.04*i,['pink','mint','yellow'][i],seg=12,g=.6)
@piece('spa',2,2)
def _():
    lathe([(0,0),(.86,0),(.92,.06),(.92,.46),(.88,.52),(.78,.52),(.74,.46),(.74,.44),(0,.44)],'white',seg=36,g=.9,cols=['white']*7+['8fd8f0']*2)
    for i in range(26): u=i*2.399; r=.13*math.sqrt(i); ball((r*math.cos(u),r*math.sin(u),.46),(.11,.11,.08),'white',seg=8,rings=6,g=.6)
    ball((.30,-.30,.60),(.13,.11,.09),'yellow',seg=12,rings=8,g=.6); ball((.23,-.32,.72),(.07,.07,.07),'yellow',seg=10,rings=7,g=.6); ball((.165,-.34,.715),(.035,.028,.016),'orange',seg=8,rings=5)
    for a in (.8,2.4,3.9,5.5): x,y=.90*math.cos(a),.90*math.sin(a); cyl((x*.93,y*.93,.52),.04,.10,'cream',seg=10); ball((x*.93,y*.93,.66),(.018,.018,.04),'ffd98a',seg=8,rings=6,e=1)
    light(0,0,1.,'ffc07a',1.1)
# ---------- study
@piece('desk',2,1)
def _():
    box((0,0,.62),(1.84,.80,.07),'wood2',.03,g=.6); box((.62,.04,.30),(.52,.66,.58),'wood',.03,g=.45); drawers((.62,),(.17,.42),.44,.20,-.30,'wood2'); box((-.84,.04,.30),(.08,.66,.58),'wood',.03); shade((-.66,.20,.655),.95,'teal',1.4); box((.05,.20,.90),(.62,.05,.40),'dark',.025,g=.7); box((.05,.170,.90),(.55,.015,.33),'screen',.004,e=.35,n=1); cyl((.05,.22,.655),.10,.06,'dark',seg=12); box((.05,-.16,.67),(.46,.17,.03),'cream',.012); books(.46,.80,.18,.655,.24,.18)
    box((-.42,-.18,.665),(.26,.34,.015),'white',.004,(0,0,.2),n=1,g=0)
    box((-.1,-.36,.30),(.42,.12,.40),'coral',.05); light(.05,-.2,.9,'6fc4ff',.35)
@piece('globe',1,1)
def _():
    legs(.36,.36,.42,'wood',.03); lathe([(.36,0),(.38,.03),(.36,.06),(.32,.03),(.36,0)],'wood2',(0,0,.44),seg=24,g=.6); ball((0,0,.62),(.33,.33,.33),'blue',seg=22,rings=13,g=.8)
    for a,b,s in ((-1.9,.5,.16),(-1.0,-.1,.17),(-2.6,-.4,.13),(.2,.6,.17),(1.4,.1,.18),(2.4,.7,.13),(-1.5,1.1,.12)): d=np.array([math.cos(a)*math.cos(b),math.sin(a)*math.cos(b),math.sin(b)]); ball(tuple(d*.255+[0,0,.62]),(s,s,s*.8),'leaf',seg=12,rings=8,g=.6)
@piece('study',2,2)
def _():
    cyl((0,0,.58),.80,.08,'wood',seg=32,g=.7,b=.03); cyl((0,0,.04),.10,.55,'wood',seg=14); cyl((0,0,0),.42,.07,'wood',seg=22,b=.03); shade((.28,.24,.66),1.1,power=1.5)
    for i in range(4): box((-.32,.18,.69+.055*i),(.38,.28,.05),['purple','yellow','teal','coral'][i],.012,(0,0,.25*i),n=1)
    box((-.10,-.32,.675),(.58,.38,.02),'cream',.006,(0,0,-.15),n=1,g=0); box((-.22,-.31,.695),(.26,.30,.02),'white',.006,(0,.08,-.15),n=1,g=0); cyl((.42,-.28,.66),.055,.10,'red',seg=12)
    for a in (.9,2.9,4.5): x,y=.74*math.cos(a),.74*math.sin(a); cyl((x,y,.34),.18,.08,'teal',seg=18,b=.03); cyl((x,y,0),.05,.34,'wood',seg=10)
# ---------- playroom
@piece('toybox',1,1)
def _():
    box((0,0,.26),(.86,.66,.50),'yellow',.05,g=.5); box((0,0,.10),(.88,.68,.06),'coral',.02); ball((0,-.34,.32),(.09,.02,.09),'coral',seg=12,rings=5); ball((-.20,.0,.58),(.19,.19,.19),'red',seg=16,rings=10,g=.8); ball((.20,.06,.60),(.15,.13,.15),'tan',seg=14,rings=9,g=0); ball((.20,.02,.80),(.13,.12,.12),'tan',seg=14,rings=9,g=0)
    for s in (-1,1): ball((.20+.09*s,.04,.91),(.05,.03,.05),'tan',seg=9,rings=6); ball((.20+.045*s,-.095,.82),(.014,.012,.016),'dark',seg=7,rings=5,g=.9)
    ball((.20,-.105,.77),(.045,.03,.035),'cream',seg=9,rings=6); box((.02,-.14,.60),(.17,.17,.17),'blue',.025,(.3,.4,.2))
@piece('dresser',2,1)
def _():
    box((0,.04,.44),(1.80,.68,.78),'cream',.05,g=.4); legs(1.5,.45,.07,'wood',.035,cy=.04); drawers((-.44,.44),(.24,.46,.68),.80,.19,-.31,'white'); shade((-.58,.06,.83),1.0,power=1.4); box((.10,.20,1.03),(.40,.04,.40),'gold',.02,(-.1,0,0)); box((.10,.17,1.03),(.32,.02,.32),'sky',.005,(-.1,0,0),n=1,g=1); pot((.62,.05,.83),.42,'pink',7)
@piece('train',3,1)
def _():
    box((0,0,.32),(2.84,.86,.10),'leaf',.04,g=0); legs(2.5,.6,.30,'wood',.05)
    for s in (-1,1): box((0,.42*s,.36),(2.88,.05,.14),'wood2',.02)
    for s in (-1,1): box((1.42*s,0,.36),(.05,.88,.14),'wood2',.02)
    n=44
    for i in range(n):
        u=math.tau*i/n; x=1.05*math.copysign(abs(math.cos(u))**.6,math.cos(u)); y=.26*math.copysign(abs(math.sin(u))**.6,math.sin(u)); box((x,y,.38),(.05,.14,.02),'wood',.005,(0,0,math.atan2(.26*math.cos(u),-1.05*math.sin(u))),n=1)
    for x,c,h in ((-.62,'red',.20),(-.30,'blue',.13),(.02,'yellow',.13)): box((x,-.26,.44+h/2),(.26,.15,h),c,.03,g=.8); [cyl((x+a,-.26+b,.42),.035,.03,'dark',rot=(math.pi/2,0,0),seg=8) for a in (-.08,.08) for b in (-.07,.10)]
    cyl((-.70,-.26,.62),.035,.12,'dark',r2=.05,seg=10); ball((.55,.02,.42),(.28,.13,.18),'leaf2',seg=12,rings=8); 
    for x,y in ((-.45,.05),(-.15,.0),(.15,.08)): cyl((x,y,.37),.02,.08,'wood',seg=7); lathe([(.10,0),(0,.24)],'leaf2',(x,y,.44),seg=10)
    box((.95,.02,.46),(.22,.18,.18),'cream',.02); lathe([(.19,0),(0,.16)],'coral',(.95,.02,.55),(0,0,math.pi/4),seg=4); light(.95,-.2,.6,'ffc46a',.6)
@piece('tent',2,2)
def _():
    for i in range(4):
        a=math.pi/4+i*math.pi/2; b=a+math.pi/2; p,q=np.array([math.cos(a),math.sin(a),0])*1.18,np.array([math.cos(b),math.sin(b),0])*1.18; t=np.array([0,0,1.38]); front=i==2; m=8; V=[];K=[];T=[]
        for r in range(9):
            for c in range(m+1): V.append((p+(q-p)*c/m)*(1-r/9.6)+t*(r/9.6)); K.append(rgb('cream' if (c//2)%2 else 'coral'))
        for r in range(8):
            for c in range(m):
                if front and abs(c-3.5)<2.6-r*.42 and r<6: continue
                x0=r*(m+1)+c; T+=[(x0,x0+1,x0+m+2),(x0,x0+m+2,x0+m+1)]
        n=np.cross(q-p,t-p); n/=np.linalg.norm(n); V=np.array(V); P.add(V,np.tile(n,(len(V),1)),T,np.array(K),0); P.add(V-n*.02,np.tile(-n,(len(V),1)),[(x,z,y) for x,y,z in T],np.array(K)*.8,0)
        tube([p*1.02,t*.5+p*.5,t*1.0+p*.06],.03,'wood',n=4,seg=7)
    box((0,-.1,.05),(1.2,1.1,.10),'yellow',.05,g=0); box((-.25,.1,.16),(.46,.34,.15),'blue',.07,(0,0,.3),g=0); box((.28,.15,.16),(.42,.34,.15),'pink',.07,(0,0,-.4),g=0); ball((0,0,1.36),(.06,.06,.06),'gold',g=.8); light(0,-.75,.45,'ffb45e',1.3); ball((0,-.45,.75),(.07,.07,.09),'ffd98a',e=.8)
# ---------- bedroom and the human's bed
@piece('bed')
def _():
    box((0,0,.10),(2.06,1.24,.12),'wood',.05,g=.5); box((0,0,.20),(1.98,1.16,.16),'white',.07,g=0); box((.26,0,.24),(1.48,1.24,.16),'navy',.075,g=0); box((-.46,0,.265),(.22,1.25,.14),'sky',.06,g=0); box((-.78,0,.32),(.40,.82,.15),'white',.07,g=0); box((-1.06,0,.34),(.12,1.36,.68),'wood',.05,g=.5); box((1.05,0,.20),(.10,1.34,.38),'wood',.04,g=.5)
    for x in (.05,.45,.85):
        for y in (-.36,0,.36): ball((x,y+(.18 if x==.45 else 0),.322),(.05,.05,.008),'yellow',seg=5,rings=3)
# ---------- on walls: back at y=0, the wall's face; z from the floor
def frame(w,h,z,col): box((0,-.03,z),(w,.06,h),col,.02,g=.5)
@piece('window')
def _():
    box((0,-.02,.62),(1.30,.05,.62),'cream',.02,g=.4); box((0,-.045,.62),(1.14,.02,.48),'20408f',.005,e=.10,n=1); box((0,-.055,.62),(.05,.03,.50),'cream',.01,n=1); box((0,-.055,.62),(1.16,.03,.04),'cream',.01,n=1); box((0,-.08,.30),(1.42,.15,.06),'cream',.025,g=.4); ball((.30,-.05,.74),(.075,.012,.075),'fff4cf',seg=14,rings=5,e=.85)
    for x,z in ((-.42,.76),(-.20,.70),(-.36,.52),(.14,.54),(.46,.50)): ball((x,-.055,z),(.014,.006,.014),'ffffff',seg=5,rings=3,e=.9)
    for s in (-1,1): box((s*.66,-.06,.62),(.20,.07,.70),'coral',.03,g=0)
@piece('picture1')
def _(): frame(.62,.50,.64,'gold'); box((0,-.06,.64),(.50,.02,.38),'8fd0c4',.004,n=1,g=0); ball((-.05,-.068,.52),(.24,.008,.13),'leaf',seg=12,rings=5); ball((.12,-.07,.73),(.06,.008,.06),'yellow',seg=12,rings=5)
@piece('picture2')
def _(): frame(.44,.54,.64,'wood'); box((0,-.06,.64),(.33,.02,.43),'coral',.004,n=1,g=0); ball((0,-.068,.60),(.11,.008,.12),'grey',seg=14,rings=5); [ball((s*.05,-.076,.62),(.04,.008,.025),'dark',seg=10,rings=5) for s in (-1,1)]; [ball((s*.075,-.07,.71),(.035,.008,.04),'dark',seg=10,rings=5) for s in (-1,1)]
@piece('clock')
def _(): lathe([(0,0),(.20,0),(.22,.03),(.20,.06),(.18,.045),(.18,.045),(0,.045)],'gold',(0,0,.66),(math.pi/2,0,0),seg=24,g=.8,cols=['gold']*5+['white']*2); box((0,-.055,.71),(.022,.01,.11),'dark',.003,n=1); box((.04,-.055,.66),(.09,.01,.022),'dark',.003,n=1)
@piece('sconce')
def _(): box((0,-.03,.56),(.12,.06,.22),'gold',.025,g=.8); lathe([(.085,0),(.13,.18),(.12,.20),(0,.215)],'ffdca4',(0,-.13,.60),e=.80,seg=16); cyl((0,-.13,.57),.03,.05,'gold',seg=10); light(0,-.35,.8,'ffb45e',1.15)
@piece('mirror')
def _(): lathe([(0,0),(.24,0),(.26,.03),(.23,.05),(.23,.05),(0,.05)],'gold',(0,0,.64),(math.pi/2,0,0),seg=26,g=.8,scale=(1,1.1,1),cols=['gold']*4+['cfeaf7']*2)
# ---------- garden
def bush(k,flower=None):
    r=np.random.default_rng(k); box((0,0,.32),(1.02,.94,.62),'2f6f4c',.20,g=.1,n=1)
    for i in range(11): a=i*2.399; q=.20+.26*r.random(); x,y=q*math.cos(a)*1.15,q*math.sin(a); s=.20+.09*r.random(); ball((x,y,.58+.10*r.random()),(s,s,s*.85),['leaf2','2f6f4c','468f61'][i%3],seg=8,rings=5,g=.15)
    if flower:
        for i in range(6): a=i*2.1+k; q=.18+.24*r.random(); ball((q*math.cos(a),q*math.sin(a)-.08,.80),(.055,.055,.04),flower,seg=8,rings=5)
for k_,(n_,f_) in enumerate((('hedge1',None),('hedge2','pink'),('hedge3','cream'))): piece(n_)(lambda k_=k_,f_=f_:bush(k_+3,f_))
@piece('tree')
def _():
    cyl((0,0,0),.17,1.1,'wood',r2=.12,seg=12)
    for x,y,z,s,c in ((0,0,1.75,.80,'leaf2'),(-.45,-.15,1.45,.52,'2f6f4c'),(.45,-.10,1.50,.55,'468f61'),(.05,-.35,1.95,.50,'468f61'),(0,.3,2.2,.52,'leaf2')): ball((x,y,z),(s,s,s*.88),c,seg=16,rings=11,g=.15)
@piece('tuft')
def _():
    for i in range(5): a=i*1.3; ball((.05*math.cos(a),.05*math.sin(a),.07),(.018,.018,.10),'468f61' if i%2 else 'leaf',(math.sin(a)*.5,-math.cos(a)*.5,0),6,4)
def flower(c): cyl((0,0,0),.014,.14,'leaf2',seg=5,b=.001); [ball((.045*math.cos(i*1.257),.045*math.sin(i*1.257),.15),(.032,.032,.018),c,seg=6,rings=4) for i in range(5)]; ball((0,0,.16),(.024,.024,.02),'yellow',seg=6,rings=4)
piece('flower1')(lambda:flower('pink')); piece('flower2')(lambda:flower('white')); piece('flower3')(lambda:flower('8fb4ff'))
@piece('stone')
def _(): lathe([(.30,0),(.31,.02),(.27,.045),(0,.05)],'9aa3b8',seg=11,scale=(1.05,.85,1),g=.1)
@piece('mushroom')
def _(): cyl((0,0,0),.035,.10,'cream',seg=8); lathe([(.09,.08),(.10,.10),(.07,.16),(0,.18)],'red',seg=12,g=.6); [ball((.055*math.cos(i*2.1),.055*math.sin(i*2.1),.155),(.018,.018,.012),'white',seg=6,rings=4) for i in range(3)]
@piece('post')
def _(): cyl((0,0,0),.10,.06,'dark',seg=12); cyl((0,0,.05),.045,1.15,'dark',seg=10,g=.5); lathe([(.10,1.18),(.16,1.46),(.16,1.46),(.11,1.46)],'ffd27a',seg=8,e=.85); lathe([(.20,1.46),(.20,1.49),(.05,1.60),(0,1.62)],'dark',seg=8,g=.5); light(0,0,1.3,'ffb45e',1.7)
@piece('mat')
def _(): box((0,0,.012),(1.0,.62,.03),'tan',.012,g=0); box((0,0,.017),(.84,.46,.03),'coral',.01,g=0)
@piece('can')
def _():       # white parts take the player's colour
    lathe([(0,0),(.33,0),(.35,.03),(.40,.62),(.43,.62),(.43,.68),(.39,.68),(.36,.62),(.33,.10),(0,.10)],'ffffff',seg=26,g=.6,cols=['ffffff']*7+['3a3a4a']*3)
    for i in range(10): u=math.tau*i/10; r1,r2=.352,.402; tube([(r1*math.cos(u),r1*math.sin(u),.07),(r2*math.cos(u),r2*math.sin(u),.58)],.022,'dcdce4',seg=6,n=3,g=.6)
    lathe([(0,0),(.44,0),(.46,.03),(.40,.10),(.12,.16),(0,.16)],'ffffff',(.40,-.36,.28),(1.15,.0,.75),seg=26,g=.6)
    for s in (-1,1): tube([(s*.38,0,.46),(s*.48,0,.48),(s*.48,0,.36),(s*.37,0,.34)],.022,'3a3a4a',seg=6,n=8,g=.7)
def disc(r,z,col,seg=40): lathe([(0,0),(r,0),(r,z*.6),(r-.012,z),(0,z)],col,seg=seg,g=0)
@piece('rug_round')
def _(): disc(1.72,.020,'yellow',56); disc(1.50,.024,'cream',56); disc(1.41,.028,'yellow',56)
@piece('rug_star')
def _():
    disc(1.72,.020,'6f8fd8',56); disc(1.56,.024,'8fb0ea',56)
    for k in range(5): a=math.tau*k/5+math.pi/2; ball((1.36*math.cos(a),1.36*math.sin(a),.024),(.13,.13,.007),'cream',seg=14,rings=5)
@piece('rug_rect')
def _():
    box((0,0,.010),(2.9,1.7,.020),'navy',.009,g=0); box((0,0,.013),(2.66,1.46,.022),'cream',.009,g=0); box((0,0,.016),(2.52,1.32,.024),'navy',.009,g=0)
    for x in (-.8,0,.8): box((x,0,.019),(.42,.42,.026),'coral',.009,(0,0,math.pi/4),g=0); box((x,0,.022),(.22,.22,.028),'yellow',.009,(0,0,math.pi/4),g=0)
@piece('rug_bed')
def _():
    lathe([(0,0),(1.3,0),(1.3,.012),(1.288,.020),(0,.020)],'cream',seg=64,g=0,scale=(1.5,1.14,1)); lathe([(0,0),(1.2,0),(1.2,.016),(1.19,.024),(0,.024)],'pink',seg=64,g=0,scale=(1.5,1.12,1))
@piece('window_lit')
def _():
    box((0,-.02,.56),(1.30,.05,.62),'cream',.02,g=.4); box((0,-.045,.56),(1.14,.02,.48),'ffcb80',.005,e=.70,n=1); box((0,-.055,.56),(.05,.03,.50),'cream',.01,n=1); box((0,-.055,.56),(1.16,.03,.04),'cream',.01,n=1); box((0,-.10,.22),(1.36,.20,.14),'wood',.03)
    for i in range(7): ball((-.54+.18*i,-.11,.33+.02*(i%2)),(.10,.09,.09),'leaf' if i%2 else 'leaf2',seg=8,rings=6); ball((-.54+.18*i,-.16,.40),(.04,.04,.035),['pink','white','yellow'][i%3],seg=7,rings=5)
    light(0,-.5,.5,'ffb45e',.9)
# ---------- walls, by quarter tiles: corner at the origin, going 0.5 in +x and +y. Outside is towards -x and -y.
INSET=.15    # walls look slimmer than the metre they block; HousePlan.Inset has the same number
def wallset(tag,prof,top):
    """prof: (depth into the wall, height, colour, gloss) from the floor up. A repeated height or depth makes an edge."""
    prof=[(d+INSET,*r) for d,*r in prof]
    def ribs(path,flip=False):     # path(d) gives points and outward normals along the wall for a given depth
        for (d0,z0,c0,g0),(d1,z1,c1,g1) in zip(prof,prof[1:]):
            A,na=path(d0); B,nb=path(d1); s=np.array([z1-z0,d0-d1]); l=np.hypot(*s)
            if l<1e-6: continue
            up=-s[1]/l; out=s[0]/l; V=[];N=[];T=[]; m=len(A)
            for X,z,nn in ((A,z0,na),(B,z1,nb)):
                for p,q in zip(X,nn): V.append((*p,z)); N.append((q[0]*out,q[1]*out,-up if d1<d0 else -up))
            N=np.array(N); N[:,2]=(d1-d0)/l
            for i in range(m-1): T+=[(i,i+1,m+i+1),(i,m+i+1,m+i)]
            f=np.cross(np.array(V[1])-V[0],np.array(V[m+1])-V[0]); f=f if np.linalg.norm(f)>1e-9 else np.cross(np.array(V[m+1])-V[0],np.array(V[m])-V[0])
            if f@N[0]<0: T=[(a,c,b) for a,b,c in T]
            P.add(V,N,T,c1,g1)
    dl,zt=prof[-1][0],prof[-1][1]; R=.34
    def topfan(poly):
        V=[(x,y,zt) for x,y in poly]; T=[(0,i,i+1) for i in range(1,len(V)-1)]; a=np.cross(np.array(V[1])-V[0],np.array(V[2])-V[0])[2]
        P.add(V,[(0,0,1)]*len(V),T if a>0 else [(x,z,y) for x,y,z in T],top,0)
    def outer(d):
        A=[(d,.5)]; N=[(-1,0)]; 
        for i in range(7): u=math.pi+i*math.pi/12; A.append((R+(R-d)*math.cos(u),R+(R-d)*math.sin(u))); N.append((math.cos(u),math.sin(u)))
        return np.array(A+[(.5,d)]),np.array(N+[(0,-1)])
    def inner(d): u=np.linspace(math.pi/2,0,7); return np.stack([d*np.cos(u),d*np.sin(u)],1),np.stack([-np.cos(u),-np.sin(u)],1)*1.
    piece(tag+'outer')(lambda:(ribs(outer),topfan([(.5,.5)]+[tuple(p) for p in outer(dl)[0]])))
    piece(tag+'edge')(lambda:(ribs(lambda d:(np.array([(0,d),(.5,d)]),np.array([(0,-1),(0,-1)]))),topfan([(0,dl),(.5,dl),(.5,.5),(0,.5)])))      # runs along x, outside is -y
    piece(tag+'inner')(lambda:(ribs(inner),topfan([(.5,.5)]+[(0,.5)]+[tuple(p) for p in inner(dl)[0]]+[(.5,0)])))
    piece(tag+'full')(lambda:topfan([(0,0),(.5,0),(.5,.5),(0,.5)]))
H=1.0
# ff00ff becomes the room's wallpaper, 00ffff the darker panel below it, 0000ff the top
wallset('wall_',[(0,0,'cream',.4),(0,.13,'cream',.4),(.02,.15,'cream',.4),(.045,.15,'cream',.4),(.045,.40,'00ffff',.15),(.03,.40,'cream',.4),(.03,.44,'cream',.4),(.045,.44,'cream',.4),(.045,H-.10,'ff00ff',.1),(.01,H-.07,'cream',.4),(0,H-.05,'cream',.4),(0,H-.02,'cream',.4),(.02,H,'cream',.4),(.12,H,'cream',.4),(.13,H-.015,'cream',.4)],'0000ff')
# ---------- floors: 4 by 4 metres, repeating, alpha is shine
import zlib
def png(name,A):
    A=np.clip(np.round(A),0,255).astype('u1'); h,w,_=A.shape; raw=np.c_[np.ones((h,1),'u1'),np.diff(np.concatenate([np.zeros((h,1,4),'i2'),A.astype('i2')],1),axis=1).astype('u1').reshape(h,-1)].tobytes()
    ch=lambda t,d:struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d)); open(f'{OUT}/floor-{name}.png','wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+ch(b'IDAT',zlib.compress(raw,9))+ch(b'IEND',b''))
def floors(n=1024):
    y,x=np.mgrid[0:n,0:n]*4./n+2./n; hsh=lambda a,b,k=0:np.modf(np.abs(np.sin(a*127.1+b*311.7+k*74.7)*43758.5453))[0]; ss=lambda a,b,v:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
    def wave(k,s): 
        o=np.zeros((n,n)); q=np.random.default_rng(s)
        for _ in range(14): fx,fy=q.integers(-k,k+1,2); o+=np.sin(math.tau*(fx*x+fy*y)/4+q.random()*7)
        return o/5.3
    def slab(d,col,gap,g,w=.010,r=.030):        # d: distance to the slab's edge. A dark joint, a lit rounded edge, then flat.
        m=ss(w*.35,w,d)[...,None]; edge=np.exp(-((d-w*1.6)/(r*.45))**2)[...,None]; return np.concatenate([(rgb(gap)*(1-m)+(col*(1+.10*edge))*m),(g*m*255)],2)
    def boards(cols,W,L,g):
        i=np.floor(x/W); off=hsh(i,1)*L; j=np.floor(np.mod(y+off,4)/L); u=np.mod(x,W); v=np.mod(np.mod(y+off,4),L); d=np.minimum(np.minimum(u,W-u),np.minimum(v,L-v)+.004); t=hsh(i,j,3)
        grain=np.sin((x*9+.5*np.sin(math.tau*y/4*2+i*1.7))*6+i*2.1)*.5+np.sin(x*150+i+np.sin(math.tau*y/4+i)*3)*.35; c=cols[0]+(cols[1]-cols[0])*t[...,None]; return slab(d,c*(1+.022*grain[...,None]),'4a2b22',g)
    png('bedroom',boards((rgb('c08055'),rgb('a4643f')),.5,2.,.42))
    def tiles(W,pick,gap,g,r=.05):
        i,j=np.floor(x/W),np.floor(y/W); u,v=np.abs(np.mod(x,W)-W/2),np.abs(np.mod(y,W)-W/2); q=np.hypot(np.maximum(u-(W/2-r),0),np.maximum(v-(W/2-r),0)); d=np.where((u>W/2-r)&(v>W/2-r),r-q,W/2-np.maximum(u,v)); return slab(d,pick(i,j)*(1+.03*(hsh(i,j,5)-.5))[...,None],gap,g)
    two=lambda a,b:lambda i,j:np.where(((i+j)%2)[...,None]<.5,rgb(a),rgb(b))
    png('kitchen',tiles(.5,two('ece2cf','86bfae'),'8f8a86',.62)); png('bath',tiles(.25,lambda i,j:np.where((((i%4==0)&(j%4==0)))[...,None],rgb('4f9fc4'),np.where(((i+j)%2)[...,None]<.5,rgb('dcebf0'),rgb('b9dbe6'))),'8fa6b8',.72,.035))
    fo=[rgb(c) for c in ('cf8a7c','dcbb78','84b0a3','8b9fc6')]
    png('play',tiles(1.,lambda i,j:np.stack(fo)[((i+2*(j%2)+ (j//2))%4).astype(int)],'8a6a6a',.10,.10))
    W=.25; a,b=np.floor(x/W).astype(int),np.floor(y/W).astype(int); k=(a-b)%4; hz=k<2; u,v=np.mod(x,W),np.mod(y,W)      # herringbone, blocks of one by two
    along=np.where(hz,np.where(k==0,u,u+W),np.where(k==3,v,v+W)); acr=np.where(hz,v,u); d=np.minimum(np.minimum(acr,W-acr),np.minimum(along,2*W-along)); ia=np.where(hz,a-(k==1),a); ib=np.where(hz,b,b-(k==2)); t=hsh(ia%16,ib%16,9)
    c=rgb('9a6238')+(rgb('74452b')-rgb('9a6238'))*t[...,None]; png('study',slab(d,c*(1+.02*np.sin(acr*160+t*9))[...,None],'38211a',.50,.007,.022))
    dia=np.abs(np.mod(x+y,1)-.5)+np.abs(np.mod(x-y,1)-.5); c=rgb('b98560')*(1+.035*wave(9,1)[...,None]); m=ss(.20,.16,dia)[...,None]; c=c*(1-m)+rgb('d0a27c')*m; c=c*(1+.03*np.sin(x*math.tau*24)*np.sin(y*math.tau*24))[...,None]; png('living',np.concatenate([c,np.zeros((n,n,1))],2))
    s=ss(-.12,.12,np.sin(x*math.tau/2)); c=rgb('4c8c5c')*(1-s[...,None])+rgb('5a9d66')*s[...,None]; tuft=ss(.45,1.0,wave(20,3)); tuft2=ss(.5,1.1,wave(28,8)); c=c*(1+.05*wave(5,2)-.10*tuft+.10*tuft2)[...,None]; png('garden',np.concatenate([c,np.zeros((n,n,1))],2))
# ---------- write
def clean(V,N,K,T):
    a=np.linalg.norm(np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]),axis=1); T=T[a>1e-9]; key=np.round(np.c_[V*2e4,N*200,K]).astype(np.int64); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); T=inv.ravel()[T]; used,T2=np.unique(T,return_inverse=True); f=first[used]; return V[f],N[f],K[f],T2.reshape(-1,3)
def occlusion(V,N,T,flat,ground=True):
    G=4 if ground else .001; g=[(-G,-G,0),(G,-G,0),(G,G,0),(-G,G,0)]; b=len(V); tree=BVHTree.FromPolygons([tuple(v) for v in V]+g,[tuple(t) for t in T.tolist()]+[(b,b+1,b+2),(b,b+2,b+3)]); n=40; k=np.arange(n)+.5; ph=k*2.399963; z=np.sqrt(1-k/n); r=np.sqrt(1-z*z); D=np.stack([r*np.cos(ph),r*np.sin(ph),z],1); A=np.ones(len(V))
    if flat: return A
    for i,(v,nn) in enumerate(zip(V,N)):
        a=np.array([1,0,0]) if abs(nn[0])<.8 else np.array([0,1,0]); t=np.cross(nn,a); t/=np.linalg.norm(t); u=np.cross(nn,t); d=D@np.stack([t,u,nn]); o=Vector(v+nn*.006); o.z=max(o.z,.004) if ground else o.z
        A[i]=1-sum((1-h[3]/.7)**.7 for q in d if (h:=tree.ray_cast(o,Vector(q),.7))[0] is not None)/n
    return A
def write(path,pieces,ground=True):
    """pieces: name -> (tiles wide, tiles deep, Piece). ground=False leaves out the floor when working out baked shade."""
    f=open(path,'wb'); f.write(b'HKT1'+struct.pack('<i',len(pieces))); tot=0
    for name,(w,d,p) in pieces.items():
        V,N,K,T=clean(*p.done()); wall=name.startswith('wall_'); A=np.clip(occlusion(V,N,T,wall or name.startswith('stage'),ground and not name.startswith('air_')),0,1)
        if wall: A=np.clip(.62+.38*np.clip(V[:,2]/.45,0,1),0,1)
        A=np.maximum(A,getattr(p,'light_at_least',0)); fn=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); bad=((fn*(N[T].mean(1))).sum(1)<-1e-12).mean(); assert len(V)<65536 and np.isfinite(V).all() and np.isfinite(N).all()
        n=name.encode(); f.write(struct.pack('<B',len(n))+n+struct.pack('<5i',w,d,len(p.lights),len(V),len(T)))
        for l in p.lights: f.write(struct.pack('<7f',*l))
        f.write(V.astype('<f4').tobytes()); f.write(np.round(np.c_[N,A*2-1]*127).astype('i1').tobytes()); f.write(np.clip(np.round(K),0,255).astype('u1').tobytes()); f.write(T.astype('<u2').tobytes()); tot+=len(V)
        print(f'{name:10} {len(V):5} v {len(T):5} t  size {np.ptp(V,axis=0).round(2)}'+(f'  BACKWARDS {bad:.2f}' if bad>.02 else ''))
        if w and ((np.abs(V[:,0]).max()>w/2+.05) or (np.abs(V[:,1]).max()>d/2+.05)): print('   TOO BIG for its footprint',np.abs(V[:,:2]).max(0).round(2),w/2,d/2)
    f.close(); print('total',tot,'vertices',os.path.getsize(path)//1024,'KB')
if __name__=='__main__': floors(); write(f'{OUT}/House.bytes',PIECES)
