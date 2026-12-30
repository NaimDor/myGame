# The human and the dog: jointed toy figures in the house kit's style.   python actors.py OUTDIR   writes Actors.bytes
# Art space: metres, Z up, facing -Y, standing on z=0. The game bends the joints, see HumanView.cs and DogView.cs.
import math,struct,contextlib
import numpy as np
import kit
from kit import ball,tube,lathe,cyl,box,rgb,PIECES
PIECES.clear(); ACTORS={}; BONES=[]; WT=[]
def actor(name,*bones):      # bones: (name, parent, pivot)
    def deco(f):
        BONES[:]=bones; WT.clear(); kit.P=kit.Piece(); f(); ACTORS[name]=(list(bones),kit.P,list(WT)); return f
    return deco
def idx(b): return [x[0] for x in BONES].index(b)
@contextlib.contextmanager
def on(a,b=None,blend=None):   # everything added inside moves with bone a, or fades to bone b as blend(v) goes 0 to 1
    n=len(kit.P.V); yield
    for V in kit.P.V[n:]:
        w=np.clip(blend(V),0,1) if b else np.zeros(len(V)); w=w*w*(3-2*w); WT.append(np.c_[np.full(len(V),idx(a)),np.full(len(V),idx(b or a)),np.round(255*w)])
def rev(rows,seg=22,g=.1,cap=True):
    """A bendy tube. rows: (centre, radius x, radius y, colour). Two rows at one place make a crisp change of colour."""
    C=np.array([r[0] for r in rows],float); R=np.array([r[1:3] for r in rows],float); m=len(rows); pos=np.zeros(m); 
    for i in range(1,m): pos[i]=pos[i-1]+np.linalg.norm(C[i]-C[i-1])
    u,first=np.unique(np.round(pos,6),return_index=True); inv=np.searchsorted(u,np.round(pos,6)); D=np.gradient(C[first],u,axis=0)[inv]; D/=np.linalg.norm(D,axis=1,keepdims=True); S=np.gradient(R[first].mean(1),u)[inv]
    V=[];N=[];T=[];K=[]; a=np.array([1.,0,0]) if abs(D[0,0])<.8 else np.array([0,1.,0])
    for i in range(m):
        a=a-D[i]*(a@D[i]); a/=np.linalg.norm(a); b=np.cross(D[i],a)
        for k in range(seg): t=math.tau*k/seg; o=a*math.cos(t)*R[i,0]+b*math.sin(t)*R[i,1]; n=a*math.cos(t)/max(R[i,0],1e-4)+b*math.sin(t)/max(R[i,1],1e-4); n/=np.linalg.norm(n); V.append(C[i]+o); N.append(n-D[i]*S[i]); K.append(rgb(rows[i][3]))
    for i in range(m-1):
        if pos[i+1]-pos[i]<1e-6: continue
        for k in range(seg): p,q,r,s=i*seg+k,i*seg+(k+1)%seg,(i+1)*seg+(k+1)%seg,(i+1)*seg+k; T+=[(p,q,r),(p,r,s)]
    kit.P.add(V,N,T,np.array(K),g)
def spline(P,n):
    P=np.array(P,float); X=[]
    for x in np.linspace(0,len(P)-1,n): i=min(int(x),len(P)-2); f=x-i; a,b,c,d=P[max(i-1,0)],P[i],P[i+1],P[min(i+2,len(P)-1)]; X.append(.5*(2*b+(c-a)*f+(2*a-5*b+4*c-d)*f*f+(3*b-a-3*c+d)*f**3))
    return np.array(X)
def striped(P,n,width,a,b,start=0):    # P: (x,y,z,rx,ry) control points; stripes of the given width along the path
    X=spline(P,n*4); d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(X[:,:3],axis=0),axis=1))]; marks=sorted(set(np.round(np.r_[np.linspace(0,d[-1],n),np.arange(1,int(d[-1]/width)+1)*width],5))); rows=[]
    at=lambda s:[np.interp(s,d,X[:,k]) for k in range(5)]
    for s in marks:
        k=s/width; x=at(s); c=lambda j:a if (int(j)+start)%2==0 else b
        if abs(k-round(k))<1e-3 and 0<s<d[-1]-1e-4: rows+=[(x[:3],x[3],x[4],c(round(k)-1)),(x[:3],x[3],x[4],c(round(k)))]
        else: rows.append((x[:3],x[3],x[4],c(math.floor(k+1e-6))))
    return rows
def plain(P,n,col): return [(x[:3],x[3],x[4],col) for x in spline(P,n)]
SKIN='f4c19c'; PJ,PJ2='8fb9f0','f6f8ff'; HAIR='7a4a30'; CAP='3a6ea5'
HB=[('hips',-1,(0,0,.60)),('chest',0,(0,0,.86)),('head',1,(0,0,1.22)),('cap1',2,(0,.02,1.82)),('cap2',3,(.17,.05,1.98)),
 ('armL',1,(-.27,0,1.10)),('foreL',5,(-.41,0,.90)),('armR',1,(.27,0,1.10)),('foreR',7,(.41,0,.90)),
 ('legL',0,(-.145,0,.56)),('shinL',9,(-.155,-.01,.33)),('footL',10,(-.155,0,.10)),('legR',0,(.145,0,.56)),('shinR',12,(.155,-.01,.33)),('footR',13,(.155,0,.10)),
 ('open',2,(0,-.30,1.50)),('shut',2,(0,-.30,1.50)),('shout',2,(0,-.32,1.31)),('browL',2,(-.13,-.32,1.62)),('browR',2,(.13,-.32,1.62))]
@actor('human',*HB)
def _():
    with on('hips','chest',lambda v:(v[:,2]-.74)/.24):
        rev([((0,0,.44),.10,.10,PJ)]+striped([(0,0,.44,.20,.18),(0,0,.50,.29,.27),(0,-.01,.64,.335,.315),(0,-.01,.80,.33,.31),(0,0,.96,.295,.265),(0,0,1.10,.245,.215),(0,0,1.19,.16,.15),(0,0,1.23,.12,.12)],26,.075,PJ,PJ2),30)
    with on('chest'):
        for s in (-1,1): ball((s*.075,-.165,1.165),(.095,.045,.050),PJ,(.5,0,s*.45),14,8,g=.1)
        for z,y in ((1.05,-.243),(.92,-.283)): ball((0,y,z),(.026,.014,.026),'ffd34d',seg=12,rings=6,g=.8)
        box((-.15,-.232,.98),(.12,.035,.11),PJ2,.015,(.12,0,-.40),n=1)
    with on('hips'): ball((0,-.323,.76),(.026,.014,.026),'ffd34d',seg=12,rings=6,g=.8)
    for s,n in ((-1,'L'),(1,'R')):
        el=np.array([s*.41,0,.90]); ax=np.array([s*.09,0,-.20]); ax/=np.linalg.norm(ax)
        with on('chest','arm'+n,lambda v:(np.abs(v[:,0])-.20)/.09): ball((s*.235,0,1.10),(.085,.085,.085),PJ,seg=14,rings=9)
        with on('arm'+n,'fore'+n,lambda v:((v-el)@ax)/.12+.5):
            rev(striped([(s*.200,0,1.165,.020,.020),(s*.222,0,1.14,.085,.085),(s*.27,0,1.085,.106,.106),(s*.34,0,1.00,.10,.10),(s*.41,0,.90,.092,.092),(s*.46,-.01,.79,.088,.088),(s*.50,-.02,.69,.095,.095)],20,.06,PJ,PJ2),18)
        with on('fore'+n):
            cyl((s*.488,-.018,.675),.103,.045,'5f8fd6',seg=20,rot=(0,-s*.35,0)); ball((s*.525,-.03,.60),(.078,.072,.095),SKIN,(0,-s*.3,0),16,11); ball((s*.475,-.095,.615),(.032,.036,.055),SKIN,(.5,0,0),10,7)
            for k in range(3): ball((s*(.500+.045*k),-.035-.004*k,.515+.010*k),(.030,.034,.048),SKIN,seg=10,rings=7)
        with on('leg'+n,'shin'+n,lambda v:(.33-v[:,2])/.14+.5): rev(striped([(s*.145,0,.60,.165,.17),(s*.15,0,.50,.155,.16),(s*.155,-.01,.33,.125,.13),(s*.155,0,.17,.12,.12),(s*.155,0,.12,.13,.13)],15,.07,PJ,PJ2,1),20)
        with on('shin'+n): cyl((s*.155,0,.105),.138,.045,'5f8fd6',seg=22)
        with on('foot'+n):      # bunny slippers
            ball((s*.16,-.07,.075),(.115,.185,.085),'ff9fc4',(.05,0,s*.12),18,11); ball((s*.16,-.06,.022),(.118,.19,.028),'fff4ea',(0,0,s*.12),18,6)
            for e in (-1,1): ball((s*.175+e*.045,-.115,.185),(.024,.030,.085),'ff9fc4',(.55,e*.18,0),10,8); ball((s*.175+e*.045,-.135,.19),(.013,.018,.058),'ffd7e6',(.55,e*.18,0),8,6); ball((s*.18+e*.042,-.235,.095),(.014,.010,.018),'2b2d42',seg=8,rings=6,g=1)
            ball((s*.182,-.262,.065),(.022,.014,.016),'e8558f',seg=8,rings=6,g=.6)
    with on('head'):
        rev([((0,0,1.16),.115,.115,SKIN),((0,0,1.28),.12,.12,SKIN)],16); ball((0,-.01,1.50),(.335,.305,.325),SKIN,seg=30,rings=20,g=.15); ball((0,-.03,1.36),(.27,.25,.19),SKIN,seg=24,rings=14,g=.15)
        for s in (-1,1): ball((s*.335,.01,1.48),(.055,.045,.080),SKIN,(0,0,s*.3),12,9); ball((s*.350,-.012,1.48),(.028,.025,.045),'e39c7c',(0,0,s*.3),9,7); ball((s*.215,-.225,1.395),(.060,.030,.045),'f39d8d',(0,0,s*.75),12,7); ball((s*.255,.03,1.60),(.10,.16,.14),HAIR,seg=14,rings=9)
        ball((0,.10,1.55),(.30,.24,.27),HAIR,seg=22,rings=14); ball((0,-.345,1.445),(.080,.080,.072),'eea184',seg=16,rings=11,g=.35)
        for s in (-1,1): tube([(0,-.335,1.375),(s*.075,-.345,1.365),(s*.15,-.305,1.345),(s*.21,-.265,1.375)],lambda t:.052*(1-t**2.2)+.010,HAIR,n=14,seg=10); ball((s*.02,-.335,1.375),(.045,.04,.04),HAIR,seg=10,rings=7)
        ring=[(math.cos(a),math.sin(a)) for a in np.linspace(0,math.tau,23)[:-1]]; [ball((.318*x,.02+.295*y,1.715+.012*(i%2)),(.068,.068,.066),'fbf8f2',seg=10,rings=7) for i,(x,y) in enumerate(ring)]
        lathe([(.33,1.70),(.325,1.76),(.27,1.87),(.20,1.93),(.10,1.955),(0,1.96)],CAP,(0,.02,0),seg=30,scale=(1,.93,1))
    cp=[(0,.02,1.84,.285,.265),(.045,.03,1.93,.235,.22),(.14,.05,2.00,.165,.155),(.27,.07,1.98,.115,.11),(.38,.08,1.87,.080,.078),(.43,.08,1.74,.055,.055)]
    with on('cap1','cap2',lambda v:(v[:,0]-.08)/.18): rev(striped(cp,24,.10,CAP,'4d86c4'),24)
    with on('cap2'): ball((.435,.08,1.68),(.080,.080,.080),'fbf8f2',seg=14,rings=10); [ball((.435+.05*math.cos(i*2.4),.08+.05*math.sin(i*2.4),1.68+.045*math.cos(i*1.7)),(.045,)*3,'fbf8f2',seg=8,rings=6) for i in range(9)]
    with on('open'):
        for s in (-1,1): ball((s*.120,-.262,1.535),(.070,.050,.085),'ffffff',(0,0,s*.35),18,12,g=.9); ball((s*.108,-.306,1.525),(.030,.016,.038),'2b2d42',(0,0,s*.3),12,8,g=1); ball((s*.118-.012,-.320,1.545),(.010,.006,.012),'ffffff',seg=7,rings=5,e=.9)
    with on('shut'):
        for s in (-1,1): ball((s*.120,-.255,1.535),(.074,.050,.080),'eeb08d',(0,0,s*.35),16,11,g=.2); tube([(s*.055,-.312,1.525),(s*.120,-.318,1.503),(s*.185,-.285,1.525)],.010,HAIR,n=9,seg=6)
    with on('shout'): ball((0,-.255,1.275),(.095,.060,.085),'6b2230',seg=18,rings=11,g=.4); ball((0,-.293,1.245),(.055,.028,.035),'f0788c',seg=12,rings=7,g=.4); box((0,-.302,1.325),(.10,.025,.028),'fffaf4',.010,n=1,g=.7)
    for s,n in ((-1,'L'),(1,'R')):
        with on('brow'+n): tube([(s*.050,-.300,1.625),(s*.125,-.305,1.655),(s*.200,-.262,1.635)],lambda t:.030*(1-.55*t),HAIR,n=10,seg=9)
COAT,DARK,CREAM='d69a58','7d4a2b','fbeedb'
DB=[('hips',-1,(0,.24,.44)),('chest',0,(0,-.02,.46)),('head',1,(0,-.30,.62)),('earL',2,(-.19,-.40,.90)),('earR',2,(.19,-.40,.90)),('jaw',2,(0,-.52,.62)),('tail1',0,(0,.40,.54)),('tail2',6,(0,.50,.70)),
 ('legFL',1,(-.135,-.17,.40)),('pawFL',8,(-.14,-.17,.21)),('legFR',1,(.135,-.17,.40)),('pawFR',10,(.14,-.17,.21)),('legBL',0,(-.135,.28,.40)),('pawBL',12,(-.14,.30,.21)),('legBR',0,(.135,.28,.40)),('pawBR',14,(.14,.30,.21)),('angry',2,(0,-.55,.92)),('calm',2,(0,-.55,.95))]
@actor('dog',*DB)
def _():
    with on('hips','chest',lambda v:(.22-v[:,1])/.24):
        rev([((0,.455,.47),.02,.02,COAT)]+plain([(0,.45,.47,.06,.06),(0,.42,.47,.15,.15),(0,.32,.46,.215,.21),(0,.14,.45,.215,.205),(0,-.04,.46,.235,.225),(0,-.20,.48,.225,.225),(0,-.30,.52,.17,.18),(0,-.36,.56,.10,.10)],20,COAT),26)
        ball((0,.12,.375),(.165,.36,.145),CREAM,seg=20,rings=11); ball((0,.13,.56),(.165,.20,.115),DARK,seg=20,rings=11)
    with on('chest'): ball((0,-.25,.45),(.165,.125,.165),CREAM,seg=18,rings=11)
    with on('chest','head',lambda v:(-v[:,1]-.20)/.16): rev(plain([(0,-.16,.52,.19,.19),(0,-.27,.63,.17,.17),(0,-.36,.74,.15,.15)],8,COAT),20)
    with on('chest'):
        lathe([(.170,-.030),(.192,-.024),(.196,0),(.192,.024),(.170,.030)],'d62839',(0,-.275,.625),(.80,0,0),26,g=.5); cyl((0,-.445,.535),.052,.018,'ffcf4a',rot=(math.pi/2-.1,0,0),seg=16,g=1)
    with on('head'):
        ball((0,-.42,.86),(.245,.235,.225),COAT,seg=28,rings=18); ball((0,-.46,.93),(.060,.20,.165),CREAM,seg=14,rings=11)
        for s in (-1,1): ball((s*.062,-.615,.775),(.095,.100,.075),CREAM,seg=16,rings=11); [ball((s*(.075+.028*k),-.700+.015*k,.775-.012*(k%2)),(.007,)*3,DARK,seg=5,rings=4) for k in range(3)]
        ball((0,-.62,.81),(.10,.105,.07),CREAM,seg=16,rings=10); ball((0,-.722,.838),(.055,.040,.040),'2b2d42',seg=14,rings=9,g=1); ball((-.015,-.752,.858),(.014,.008,.008),'ffffff',seg=6,rings=5,e=.7)
        ball((-.115,-.555,.915),(.090,.080,.105),DARK,(0,0,-.35),16,11)
        for s in (-1,1): ball((s*.105,-.612,.915),(.046,.036,.056),'ffffff',(0,0,s*.35),14,10,g=.9); ball((s*.098,-.641,.912),(.027,.016,.036),'2b2d42',(0,0,s*.3),12,8,g=1); ball((s*.105-.010,-.655,.928),(.009,.006,.010),'ffffff',seg=6,rings=5,e=.9)
    with on('jaw'): ball((0,-.575,.690),(.080,.105,.045),CREAM,seg=16,rings=9); ball((0,-.585,.715),(.062,.088,.030),'6b2230',seg=14,rings=7); ball((0,-.650,.712),(.040,.085,.017),'f0788c',(.28,0,0),12,7,g=.5); [ball((s*.05,-.655,.735),(.012,.010,.020),'ffffff',seg=6,rings=5) for s in (-1,1)]
    for s,n in ((-1,'L'),(1,'R')):
        with on('ear'+n): ball((s*.245,-.40,.80),(.050,.100,.175),DARK,(0,-s*.30,0),16,12); ball((s*.215,-.40,.925),(.062,.080,.060),DARK,seg=12,rings=9)
        for f,y,b in (('F',-.17,0),('B',.28,.05)):
            with on('leg'+f+n,'paw'+f+n,lambda v:(.22-v[:,2])/.12+.5):
                r=.105 if f=='B' else .092; X=spline([(s*.085,y,.50,r*.55,r*.7),(s*.118,y,.42,r,r*1.12),(s*.138,y+b*.3,.32,r*.90,r),(s*.14,y+b*.6,.20,.074,.078),(s*.14,y+b*.4,.09,.074,.078)],12); rows=[]
                for i,x in enumerate(X): rows.append((x[:3],x[3],x[4],COAT if x[2]>.18 else CREAM)); 
                k=next(i for i,q in enumerate(rows) if q[3]==CREAM); rows.insert(k,(rows[k][0],rows[k][1],rows[k][2],COAT)); rev(rows,16)
            with on('paw'+f+n): ball((s*.14,y+b*.4-.035,.052),(.090,.115,.056),CREAM,seg=16,rings=9); [ball((s*.14+.045*e,y+b*.4-.125,.045),(.030,.032,.032),CREAM,seg=9,rings=6) for e in (-1,0,1)]
    X=spline([(0,.38,.52,.060,.060),(0,.47,.62,.055,.055),(0,.52,.74,.048,.048),(0,.49,.86,.036,.036),(0,.45,.92,.020,.020)],14); k=9; rows=[(x[:3],x[3],x[4],COAT) for x in X[:k+1]]+[(x[:3],x[3],x[4],CREAM) for x in X[k:]]
    with on('tail1','tail2',lambda v:(v[:,2]-.62)/.16): rev(rows,14); ball((0,.445,.925),(.024,)*3,CREAM,seg=8,rings=6)
    with on('angry'): [tube([(s*.050,-.655,.955),(s*.150,-.595,.995)],.017,'4a2a18',n=3,seg=7) for s in (-1,1)]
    with on('calm'): [ball((s*.115,-.590,.985),(.034,.018,.014),'4a2a18',(0,-s*.2,s*.3),10,6) for s in (-1,1)]
if __name__=='__main__':
    f=open(f'{kit.OUT}/Actors.bytes','wb'); f.write(b'ACT1'+struct.pack('<i',len(ACTORS)))
    for name,(bones,p,wt) in ACTORS.items():
        V,N,K,T=p.done(); W=np.concatenate(wt); assert len(W)==len(V),(len(W),len(V)); V,N,K,T=kit.clean(V,N,np.c_[K,W],T); hide=[i for i,b in enumerate(bones) if b[0] in ('shut','shout','angry')]; keep=~np.isin(K[:,4],hide)
        A=kit.occlusion(V,N,T[keep[T[:,0]]],False); A=np.clip(.25+.75*A,0,1); A=np.where(keep,A,np.maximum(A,.9)); fn=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); bad=((fn*(N[T].mean(1))).sum(1)<-1e-12).mean(); assert len(V)<65536 and np.isfinite(V).all() and np.isfinite(N).all()
        n=name.encode(); f.write(struct.pack('<B',len(n))+n+struct.pack('<3i',len(bones),len(V),len(T)))
        for b,parent,at in bones: b=b.encode(); f.write(struct.pack('<B',len(b))+b+struct.pack('<i3f',parent,*at))
        f.write(V.astype('<f4').tobytes()); f.write(np.round(np.c_[N,A*2-1]*127).astype('i1').tobytes()); f.write(np.clip(np.round(K[:,:4]),0,255).astype('u1').tobytes()); f.write(np.c_[K[:,4:7],K[:,4]*0].astype('u1').tobytes()); f.write(T.astype('<u2').tobytes()); print(name,len(bones),'bones',len(V),'v',len(T),'t','size',np.ptp(V,axis=0).round(2),f'BACKWARDS {bad:.2f}' if bad>.02 else '')
        # the same figure as an ordinary piece, for kitview.py
        q=kit.Piece(); keep2=keep[T].all(1); q.V=[V];q.N=[N];q.K=[K[:,:4]];q.T=[T[keep2]];q.n=len(V); PIECES[name]=(0,0,q)
    f.close(); kit.write(f'{kit.OUT}/preview.bytes',PIECES)
