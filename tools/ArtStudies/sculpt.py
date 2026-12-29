# Lighter raccoon designs: each is one continuous skin, sculpted from blended shapes, not separate parts.
#   python sculpt.py -- toy OUT.png PERCENT SAMPLES DESIGN [voxel]     standing next to running
#   python sculpt.py -- toy OUTDIR PERCENT SAMPLES gallop DESIGN [voxel] [frames]    looping run
#   python sculpt.py -- toy OUT.png PERCENT SAMPLES hero DESIGN [voxel] [strands]  high quality still with fur, see hero.py
#   python sculpt.py -- toy OUTDIR PERCENT SAMPLES clip CLIP [voxel] [frames]        one move from clips.py
# Needs Python 3.11 with bpy 4.2, numpy and scikit-image.
import os, sys, math
import numpy as np
from skimage.measure import marching_cubes; from scipy.spatial import cKDTree
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'scene.py')).read(); exec(compile(src[:src.index('# ---------- room')],'scene','exec'))
NAME=a[4]; tau=math.tau; V3=lambda *p:np.array(p,float)
BASE=dict(hs=1.0,head=(.335,.29,.275),cheek=1.0,snout=.20,sw=.088,ear=(.105,.20),earx=.205,eart=.38,eye=.082,ex=.128,ez=.015,lid=.12,lidt=.10,iris='6b3f22',slim=1.0,leg=1.0,arm=1.0,tail=1.0,tailw=1.0,hair='swept',earp=2.1,torn=0,fang=0,fluff=.6,
 fur='8f96ad',light='f6f1e8',dark='2a2c40',scarf='2f8fe8',mask=(.150,.088,.42),mouth='smile',stand='relaxed')
D={
'pip':dict(),
'button':dict(hs=1.13,eye=.112,ex=.145,ez=-.02,iris='3f78d8',snout=.145,sw=.075,ear=(.12,.21),slim=.86,leg=.86,arm=.88,tail=.86,mask=(.180,.125,.35),lid=0,mouth='open',fur='9aa3c0',scarf='ff7aa8',stand='hands',hair='curl',earp=2.4),
'slick':dict(hs=.92,eye=.074,lid=.50,lidt=.20,iris='c98a1c',snout=.25,sw=.076,ear=(.092,.26),earx=.18,eart=.30,slim=.84,leg=1.22,arm=1.14,tail=1.2,tailw=.92,mask=(.158,.078,.05),head=(.305,.285,.265),cheek=.8,fur='565d7a',dark='1d1e2e',hair='back',earp=1.6,fluff=.4,mouth='smirk',scarf='8a5cf0',stand='hip'),
'scrap':dict(eye=.086,lid=.22,lidt=.26,iris='4f9d50',ear=(.112,.23),eart=.46,cheek=1.5,hair='messy',torn=1,fang=1,fluff=1.5,tailw=1.15,fur='94806f',dark='33272a',light='f7e8d2',mask=(.158,.096,.22),mouth='smirk',scarf='f2662f',stand='relaxed'),
'mochi':dict(hair='cloud',earp=2.8,hs=1.05,head=(.372,.315,.292),eye=.078,ex=.138,ez=-.015,iris='4a2b1c',snout=.135,sw=.082,ear=(.112,.140),earx=.235,cheek=.72,slim=1.26,leg=.76,arm=.90,tail=.92,tailw=1.28,fluff=1.0,fur='d3b79c',dark='553a38',light='fff5e6',scarf='38b98a',stand='hands'),
'luna':dict(hair='fringe',earp=1.8,hs=.98,eye=.092,lid=.20,lidt=-.16,iris='2fa58f',snout=.185,sw=.072,ear=(.108,.245),earx=.19,eart=.34,slim=.80,leg=1.14,arm=1.05,tail=1.22,tailw=1.10,fluff=.9,mask=(.160,.092,.55),fur='c3c6e2',dark='3d376b',scarf='f2c14e',stand='hip'),
}
# ---------- shapes: distance to the surface, negative inside
def rotm(r): return np.array(Euler(r).to_matrix())
def ell(P,c,r,rot=None):
    q=P-np.asarray(c); q=q@rotm(rot) if rot is not None else q; r=np.asarray(r); k0=np.sqrt(((q/r)**2).sum(-1)); k1=np.sqrt(((q/(r*r))**2).sum(-1)); return k0*(k0-1)/np.maximum(k1,1e-6)
def cone(P,p,q,r1,r2):
    p=np.asarray(p,float); q=np.asarray(q,float); ba=q-p; t=np.clip(((P-p)@ba)/(ba@ba),0,1); return np.sqrt(((P-p-t[...,None]*ba)**2).sum(-1))-(r1+(r2-r1)*t)
def smin(x,y,k): h=np.maximum(k-np.abs(x-y),0)/k; return np.minimum(x,y)-h*h*k*.25
def smax(x,y,k): return -smin(-x,-y,k)
def spline(pts,n):
    P=[np.asarray(p,float) for p in pts]; out=[]
    for i in range(n+1):
        t=i/n*(len(P)-1); j=min(int(t),len(P)-2); t-=j; p0,p1,p2,p3=P[max(j-1,0)],P[j],P[j+1],P[min(j+2,len(P)-1)]
        out.append(.5*(2*p1+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3))
    return out
def chain(P,C,rad,want=False):     # distance to a smooth tube; far away it just says "far"
    C=np.asarray(C,float); n=len(C)-1; m=max(1,int(np.ceil(160/n))); g=np.linspace(0,n,n*m+1); k=np.minimum(g.astype(int),n-1); D_=C[k]+(C[k+1]-C[k])*(g-k)[:,None]; g=g/n
    q,ix=cKDTree(D_).query(P.reshape(-1,3),distance_upper_bound=float(np.max(rad(g)))+.15); far=ix>=len(g); t=g[np.where(far,0,ix)]; e=np.where(far,.15,q-rad(t)); R_=rad(g); k=np.nonzero(~far)[0]
    if np.ptp(R_)>0 and len(k):     # where the tube narrows quickly, a thicker spot further back can be closer: keeps tips round
        for o in range(5,46,5): j=np.maximum(ix[k]-o,0); e[k]=np.minimum(e[k],np.sqrt(((P.reshape(-1,3)[k]-D_[j])**2).sum(-1))-R_[j])
    e=e.reshape(P.shape[:-1])
    return (e,np.where(far,0,t).reshape(P.shape[:-1])) if want else e
def ik(s,t,l1,l2,bend):
    s=np.asarray(s,float); t=np.asarray(t,float); v=t-s; D_=np.linalg.norm(v); L=min(D_,(l1+l2)*.995); u=v/D_; t=s+u*L; x=(l1*l1-l2*l2+L*L)/(2*L); h=math.sqrt(max(0,l1*l1-x*x)); b=np.asarray(bend,float); b=b-u*(b@u); b/=np.linalg.norm(b); return s+u*x+b*h,t
nv=lambda v:np.asarray(v,float)/np.linalg.norm(v)
# ---------- head, in its own space, facing -Y
HAIR=dict(none=[],
 swept=[(-.055,-.05,(-.02,-.06,.075),(.055,-.10,.115),.046),(.005,-.04,(.02,-.05,.085),(.110,-.075,.115),.046),(.055,-.02,(.03,-.03,.055),(.105,-.04,.070),.040)],
 curl=[(0,-.06,(-.045,-.05,.085),(.035,-.115,.125),.052),(.035,-.02,(.035,-.01,.060),(.085,-.01,.070),.034),(-.035,-.02,(-.035,-.01,.055),(-.080,-.01,.060),.034)],
 back=[(0,.03,(0,.09,.045),(0,.20,.030),.050),(-.06,.05,(-.01,.09,.030),(-.02,.19,.005),.042),(.06,.05,(.01,.09,.030),(.02,.19,.005),.042)],
 messy=[(-.085,-.02,(-.045,-.02,.055),(-.105,-.03,.085),.044),(-.045,-.05,(-.030,-.05,.090),(.005,-.10,.135),.048),(.000,.00,(.000,.02,.100),(-.035,.03,.160),.048),(.040,-.05,(.035,-.05,.075),(.095,-.09,.085),.046),(.080,.00,(.035,.01,.075),(.050,.02,.130),.042)],
 cloud=[(-.045,-.03,(-.012,-.01,.030),(-.018,-.015,.040),.058),(.045,-.03,(.012,-.01,.030),(.018,-.015,.040),.058),(0,-.05,(0,-.02,.050),(0,-.025,.065),.064)],
 fringe=[(.045,-.05,(-.060,-.085,.060),(-.165,-.110,.010),.052),(.060,-.02,(-.020,-.05,.090),(-.120,-.080,.085),.048),(.075,.01,(.040,-.01,.050),(.095,-.02,.020),.036)])
def head_parts(d,P):
    hw,hd,hh=d['head']; X=np.abs(P[...,0:1]); M=np.concatenate([X,P[...,1:]],-1); sn=d['snout']; sw=d['sw']
    h=ell(P,(0,.02,.03),(hw*.90,hd,hh)); h=smin(h,ell(M,(hw*.36,-.03,-.075),(hw*.50,hd*.76,hh*.62)),.12)
    ck=d['cheek']                                              # cheek ruff, three soft points
    for y0,z0,l,dz,r in ((-.02,-.040,.170,-.030,.088),(.0,-.112,.115,-.080,.078)): h=smin(h,cone(M,(hw*.62,y0,z0),(hw*.66+l*(.55+.45*ck),y0+.03,z0+dz*ck),r,.022),.060)
    h=smin(h,cone(P,(0,-hd*.62,-.070),(0,-hd-sn*.62,-.088),sw*1.28,sw*.62),.085)        # snout
    h=smin(h,ell(M,(sw*.42,-hd-sn*.28,-.108),(sw*.66,sn*.42,sw*.56)),.035); h=smin(h,ell(P,(0,-hd-sn*.18,-.150),(sw*.55,sn*.34,.034)),.03)
    ex,ez=d['ex'],d['ez']; h=smax(h,-ell(M,(ex*1.03,-hd*1.10,ez),(d['eye']*1.20,.105,d['eye']*1.22)),.05)      # eye sockets
    for x,y,o1,o2,r in HAIR[d['hair']]:
        b=V3(x,y,hh*.93); L_=[b,b+V3(*o1),b+V3(*o2)]; h=smin(h,chain(P,spline(L_,120),lambda g,r=r:r*np.clip(1-g,0,1)**.62+.006),.017)
    er,el=d['ear']; ax=nv((math.sin(d['eart']),.02,math.cos(d['eart']))); b=V3(d['earx'],.035,hh*.80); q=M-b; up=q@ax; sd=nv(np.cross(ax,(0,1,0))); fr=np.cross(sd,ax); u=q@sd; w=q@fr
    t=np.clip(up/el,-.25,.975); tp=np.maximum(t,0); wd=er*np.sqrt(1-tp**d['earp'])*(1+.10*np.sin(tp*3.1)); dp=.046*np.sqrt(1-tp**4); r=np.sqrt((u/wd)**2+(w/dp)**2+np.where(t<=-.25,((up+.25*el)/.05)**2,0)+(np.maximum(up-el*.975,0)/.0065)**2); ear=(r-1)*np.minimum(wd,dp)*.8
    cup=ell(np.stack([u,w*(1 if fr[1]<0 else -1),up],-1),(0,.050,el*.44),(er*.66,.050,el*.42))
    if d['torn']: q2=P-V3(d['earx']+math.sin(d['eart'])*el*.62+er*.80*math.cos(d['eart']),.035,hh*.80+math.cos(d['eart'])*el*.62-er*.80*math.sin(d['eart'])); ear=smax(ear,-ell(q2,(0,0,0),(er*.46,.2,er*.30),(0,.75,0)),.012)
    return h,smax(ear,-cup,.012),cup
def head_sdf(d,P): h,e,_=head_parts(d,P); return smin(h,e,.03)
SHARP=1.
def seg(edge,x): edge=edge*SHARP; t=np.clip((x-(1-edge))/(2*edge),0,1); return (t*t*(3-2*t))[...,None]
def head_col(d,P,C):
    F,K,L=C; hw,hd,hh=d['head']; x=np.abs(P[:,0]); y=P[:,1]; z=P[:,2]; h,e,cup=head_parts(d,P); mx,mz,an=d['mask']; ex,ez=d['ex'],d['ez']
    dx=x-ex-.018; dz=z-ez; wrap=1+np.clip((y+hd*.55)/.5,0,1); rx=(dx*math.cos(an)-dz*math.sin(an))*wrap; rz=dx*math.sin(an)+dz*math.cos(an); mzz=mz*(1-.28*np.clip(rx/mx,-1,1))
    c=np.repeat(F[None],len(P),0); lo=lambda c,q,m:q*(1-m)+c*m; front=np.clip((.10-y)/.10,0,1)[:,None]
    c=c*(1-front)+lo(c,L,seg(.09,np.hypot(rx/(mx*1.30),(rz-.020)/(mzz*1.52))))*front
    c=lo(c,L,seg(.12,np.hypot((x-hw*.80)/.19,(z+.135)/.085)))                       # pale cheek tips
    muz=np.sqrt((x/(d['sw']*1.38))**2+((z+.125)/.082)**2+(np.maximum(0,y+hd*.45)/.10)**2)
    c=c*(1-front)+lo(c,K,seg(.05,1+smax(np.hypot(rx/mx,rz/mzz)-1,1-muz,.45)))*front      # the mask stays on the face
    c=np.where((z>-.06)[:,None]&(y<0)[:,None],lo(c,K,seg(.25,x/.026+np.maximum(0,z-.05)*7)),c)      # stripe up the nose
    c=lo(c,L,seg(.10,muz))
    m=np.clip((h-e)/.012,0,1)[:,None]; c=c*(1-m)+K*m; m=np.clip(1-cup/.009,0,1)[:,None]*np.clip((h-e+.02)/.01,0,1)[:,None]; return c*(1-m)+np.array(hx('e8a3ad')[:3])*m
# ---------- poses: joints in metres, facing -Y
def pose_stand(d):
    s=d['slim']; lg=.47*d['leg']; ar=d['arm']; zp=lg+.05; zc=zp+.30; J=dict(pelvis=V3(0,.03,zp),chest=V3(0,-.005,zc),pr=V3(.185*s,.165*s,.185),cr=V3(.150*s,.130*s,.170),legs=[],arms=[],quad=False)
    for sg in (-1,1):
        hip=V3(.084*s*sg,.02,zp-.03); an=V3(.115*sg+.0,.035,.075); kn,an=ik(hip,an,lg*.52,lg*.52,(.10*sg,-1,0)); J['legs'].append((hip,kn,an,an+V3(.035*sg,-.135,-.040)))
        sh=V3(.125*s*sg,-.01,zc+.075); st=d['stand']
        if st=='hip' and sg<0: el=sh+V3(-.17,.03,-.12)*ar; wr=V3(-.150*s-.03,-.085,zp+.10)
        elif st=='hip': el=sh+V3(.12,-.06,-.15)*ar; wr=el+V3(.075,-.13,.09)*ar
        elif st=='hands': el=sh+V3(.095*sg,-.05,-.155)*ar; wr=V3(.060*sg,-.225*max(s,.9),zc-.03)
        else: el=sh+V3(.085*sg,.01,-.165)*ar; wr=el+V3(.035*sg,-.105,-.115)*ar
        hd=nv(wr-el); hd=nv(hd+V3(-.6*sg if st=='hands' else .1*sg,-.2,0)); J['arms'].append((sh,el,wr,hd))
    J['neck']=V3(0,-.01,zc+.13); hs=d['hs']; J['head']=V3(0,-.045,zc+.21+.255*hs); J['hrot']=(.03,.07,.12)
    L=d['tail']; b=J['pelvis']+V3(0,.12,-.02); J['tail']=[b,b+V3(.07,.17,-.05)*L,b+V3(.25,.30,.03)*L,b+V3(.43,.33,.27)*L,b+V3(.47,.27,.56)*L,b+V3(.36,.20,.78)*L]; return J
def pose_run(d,ph):
    s=d['slim']; lg=.36*d['leg']; g=math.sin(ph); up=max(0,-math.cos(ph))*.085; z=lg+.10+.020*math.sin(ph*2)+up; L=.235*(1+.10*math.sin(ph+.3)); pt=.13*math.sin(ph+1.3); bn=.050*math.sin(ph+3.4)
    B=lambda y,zz=0,x=0:V3(x,y*math.cos(pt)-zz*math.sin(pt),z+bn*(1-(y/.24)**2)+y*math.sin(pt)*1+zz*math.cos(pt))
    J=dict(pelvis=B(L),chest=B(-L),mid=B(0,.02),pr=V3(.158*s,.185,.160*s**.5),cr=V3(.140*s,.185,.155*s**.5),legs=[],arms=[],quad=True)
    for sg in (-1,1):
        q=ph-(.50 if sg>0 else 0)
        p=q+.15; sh=B(-L-.06,-.03,.085*s*sg); A=.30*d['leg']; t=V3(.085*sg,sh[1]-.05+A*math.cos(p),.050+up*.9+max(0,math.sin(p))*.17); el,wr=ik(sh,t,lg*.60,lg*.62,(0,1,-.1)); f=max(0,math.sin(p)); J['arms'].append((sh,el,wr,nv(V3(.02*sg,-1+.75*f*(math.cos(p)>0),-.18-.8*f))))
        p=q+math.pi*1.02; hp=B(L+.01,-.02,.088*s*sg); t=V3(.095*sg,hp[1]+.03+A*1.05*math.cos(p),.085+up*.9+max(0,math.sin(p))*.16); kn,an=ik(hp,t,lg*.62,lg*.62,(.15*sg,-1,.1)); f=max(0,math.sin(p)); k=max(0,math.cos(p)); J['legs'].append((hp,kn,an,an+nv(V3(.02*sg,-1+.75*k*f,-.35-.7*k))*.125))
    for K in ('arms','legs'):
        J[K]=[tuple(x) for x in J[K]]
    n=B(-L-.15,.10); J['neck']=n; hs=d['hs']; J['head']=n+V3(0,-.150*hs-.02,.170*hs+.012*math.sin(ph+.8)); J['hrot']=(-.05-pt*.35,0,.18)
    T=d['tail']; b=B(L+.15,.03); J['tail']=[b]+[b+V3(.03*k,.215*k*T,.035*k+.055*k**.8*math.sin(ph+.9-.62*k)) for k in (1,2,3,4)]; return J
def tail_r(d): W=.112*d['tailw']; return lambda t:W*(.40+.60*np.clip(t/.35,0,1)**.8)*np.sqrt(np.clip(1-np.clip((t-.54)/.465,0,1)**2.3,1e-4,1))+.004
def field(d,J,P,torso=False):
    s=d['slim']; ar=.052*(s**.4)
    w=J.get('w',1. if J['quad'] else 0.); pe,ch=J['pelvis'],J['chest']; Mt=rotm(J.get('te',(0,0,0)))
    if w<1: Q=(P-pe)@Mt; cl=(ch-pe)@Mt; b=smin(ell(Q,(0,0,0),(.185*s,.165*s,.185)),ell(Q,cl,(.150*s,.130*s,.170)),.16); b=smin(b,ell(Q,cl/2+V3(0,-.015,-.03),(.160*s,.145*s,.18)),.10)
    if w>0: b2=smin(ell(P,pe,(.158*s,.185,.160*s**.5)),ell(P,ch,(.140*s,.185,.155*s**.5)),.16); b2=smin(b2,ell(P,J['mid'],(.135*s,.24,.135)),.10); b=b2 if w>=1 else b*(1-w)+b2*w
    b=smin(b,cone(P,J['chest'],J['neck'],.115*s,.095),.07)
    if torso: return b
    fl=d['fluff']; nk=J['neck']
    limbs=[]
    for hip,kn,an,toe in J['legs']:
        l=smin(cone(P,hip,kn,.110*s**.5,.062),cone(P,kn,an,.060,.040),.05); mid=(hip+kn)/2; l=smin(l,ell(P,hip+(kn-hip)*.30,(.095*s**.5,.115,.120)),.06)
        l=smin(l,cone(P,an,toe,.042,.043),.04); fw=nv(toe-an); sd=nv(np.cross(fw,(0,0,1)))
        for k in (-1,0,1): l=smin(l,cone(P,toe+sd*.028*k,toe+fw*.036+sd*.037*k,.030,.026),.016)
        limbs.append(l); b=smin(b,l,.075)
    for sh,el,wr,hd in J['arms']:
        l=smin(cone(P,sh,el,ar*1.28,ar*.92),cone(P,el,wr,ar*.92,ar*.68),.04); l=smin(l,cone(P,el,el+nv(el-wr)*.03+V3(0,.045,-.03)*fl,.030,.004),.03)
        pc=wr+hd*.035; l=smin(l,ell(P,pc,(.046,.046,.042)),.03); sx=V3(1,0,0)-hd*hd[0]; sd=nv(sx if J['quad'] or (J.get('clip') and abs(hd[0])<.9) else np.cross(hd,(0,.35,1))); up=nv(np.cross(hd,sd))
        for k in (-1,0,1): l=smin(l,cone(P,pc+sd*.024*k+hd*.015,pc+sd*.036*k+hd*(.074-.010*abs(k)),.024,.0215),.014)
        limbs.append(l); b=smin(b,l,.055)
    C=spline(J['tail'],240); b=smin(b,chain(P,C,tail_r(d)),.06)
    return b
def shape(d,J):     # the whole body as one distance function, plus the way into the head's own space
    Rm=rotm(J['hrot']); hs=d['hs']; loc=lambda P:(P-J['head'])@Rm/hs
    return (lambda P:smin(field(d,J,P),head_sdf(d,loc(P))*hs,.045)),loc,Rm
def grad(f,vs,e=.004): gr=np.stack([f(vs+x)-f(vs-x) for x in np.eye(3)*e],-1); return gr/np.maximum(np.linalg.norm(gr,axis=1,keepdims=True),1e-9)
def sculpt(d,J,vox):
    f,loc,_=shape(d,J); hs=d['hs']
    pts=[J['head']+V3(.5,.42,.55)*hs*k for k in (-1,1)]+[J['head']+V3(0,-.6,0)*hs]+[x[i]+k*.16 for x in J['legs']+J['arms'] for i in range(3) for k in (-1,1)]+[p+k*.17 for p in J['tail'] for k in (-1,1)]+[l[3]+k*.10 for l in J['legs'] for k in (-1,1)]
    lo=np.min(pts,0); hi=np.max(pts,0); lo[2]=max(lo[2],-.03)
    # rough pass first, then only the blocks the surface crosses
    B=8; n=(np.ceil((hi-lo)/vox/B).astype(int)); cs=vox*B; g=[lo[i]+(np.arange(n[i])+.5)*cs for i in range(3)]; G=np.stack(np.meshgrid(*g,indexing='ij'),-1); near=np.abs(f(G))<cs*1.35; N=n*B+1; vol=np.where(np.repeat(np.repeat(np.repeat(f(G)>0,B,0),B,1),B,2),1.,-1.).astype(np.float32)
    vol=np.pad(vol,((0,1),)*3,mode='edge'); idx=np.argwhere(near); off=np.stack(np.meshgrid(*[np.arange(B+1)]*3,indexing='ij'),-1)
    for i in range(0,len(idx),400):
        I=idx[i:i+400]*B; Q=I[:,None,None,None,:]+off[None]; val=f(lo+Q*vox); vol[Q[...,0],Q[...,1],Q[...,2]]=val
    vs,fs,_,_=marching_cubes(vol,0,spacing=(vox,)*3); vs=vs+lo
    gr=grad(f,vs)
    t0=vs[fs[:4000]]; fn=np.cross(t0[:,1]-t0[:,0],t0[:,2]-t0[:,0]); return vs,(fs if (fn*gr[fs[:4000,0]]).sum()>0 else fs[:,::-1]),gr      # faces point outwards
def paint(d,J,vs,gr):
    loc=shape(d,J)[1]; hs=d['hs']
    F,K,L=[np.array(hx(d[k])[:3]) for k in ('fur','dark','light')]; c=np.repeat(F[None],len(vs),0)
    w=J.get('w',1. if J['quad'] else 0.); Mt=rotm(J.get('te',(0,0,0)))
    m=w*np.clip((-gr[:,2]-.45)/.25,0,1)*np.clip((.105*d['slim']-np.abs(vs[:,0]))/.03,0,1)*(vs[:,2]>.2)
    q=(vs-(J['chest']*.45+J['pelvis']*.55))@Mt; m=np.maximum(m,(1 if J.get('belly') else 1-w)*(1-seg(.10,np.hypot(q[:,0]/(.122*d['slim']),(q[:,2]-.01)/.285))[:,0])*np.clip(-(gr@Mt)[:,1]/.3,0,1))
    c=c*(1-m[:,None])+L*m[:,None]; body=field(d,J,vs); hd_=head_sdf(d,loc(vs))*hs; tor=field(d,J,vs,True)
    for limb,st in [(l,.10) for l in J['legs']]+[(x,.22) for x in J['arms']]:
        p=[limb[0],limb[1],limb[2],limb[3] if st==.10 else limb[2]+limb[3]*.12]; e_,t=chain(vs,p,lambda t:.05*np.ones_like(t),True); m=np.clip((t-(.44 if st==.22 else .50))/.12,0,1); m=m*m*(3-2*m)*np.clip((tor-e_)/.018+.6,0,1)*np.clip((.075-e_)/.02,0,1); c=c*(1-m[:,None])+K*m[:,None]
    C=spline(J['tail'],240); e_,t=chain(vs,C,tail_r(d),True); w=.5+.5*np.sin((t*5.0+.02)*tau); m=np.clip((w-.5)/(.10+.12*(SHARP<1))+.5,0,1)*np.clip((.02-e_)/.012,0,1)*np.clip((t-.10)/.03,0,1); m=np.where((t>.80)&(e_<.02),np.maximum(m,np.clip((t-.875)/.01,0,1)),m); c=c*(1-m[:,None])+K*m[:,None]
    hc=head_col(d,loc(vs),(F,K,L)); m=np.clip((body-hd_)/.03+.5,0,1)[:,None]; return c*(1-m)+hc*m,body,hd_,C
def skin(d,J,vox,parent):
    vs,fs,gr=sculpt(d,J,vox); c,body,hd_,C=paint(d,J,vs,gr); _,loc,Rm=shape(d,J)
    if FUR: hair=hair_length(d,J,vs,loc(vs),body,hd_,C)
    me=bpy.data.meshes.new('skin'); me.from_pydata(vs.tolist(),[],fs.tolist()); me.update(); me.polygons.foreach_set('use_smooth',np.ones(len(fs),bool)); me.normals_split_custom_set_from_vertices(gr.tolist())
    ca=me.color_attributes.new('Col','FLOAT_COLOR','POINT'); ca.data.foreach_set('color',np.concatenate([c,np.ones((len(c),1))],1).astype(np.float32).ravel())
    m=mat('fur',.58,vc=True,key='skin'); b=m.node_tree.nodes['Principled BSDF']; b.inputs['Coat Weight'].default_value=0; b.inputs['Sheen Weight'].default_value=.10; b.inputs['Sheen Roughness'].default_value=.45; b.inputs['Subsurface Weight'].default_value=.10
    o=bpy.data.objects.new('skin',me); S.collection.objects.link(o); o.data.materials.append(m); o.parent=parent
    if FUR: fur(vs,fs,gr,c,hair,flow(d,J,vs,loc(vs),Rm,body,hd_,C),parent)
    return o
HQ=FUR=False
EYES={}
def face(d,J,parent):
    H=bpy.data.objects.new('H',None); S.collection.objects.link(H); H.parent=parent; H.location=J['head']; H.rotation_euler=J['hrot']; H.scale=(d['hs'],)*3
    hd=d['head'][1]; dk=d['dark']
    def hit(x,z):
        y=np.linspace(-hd-d['snout']-.12,0,700); P=np.stack([np.full(700,x),y,np.full(700,z)],-1); v=head_parts(d,P)[0]; k=np.argmax(v<0); return y[k]
    e=d['eye']
    for s in (-1,1):
        x,z=d['ex']*s,d['ez']; y=hit(x,z); yaw=.42*s; n=Vector((math.sin(yaw),-math.cos(yaw),.02)).normalized(); c=Vector((x,y,z))-n*e*.52
        look=Vector((-.10*s,-1,.03)).normalized().lerp(n,.45).normalized(); ic=hx(d['iris']); wh=hx('ffffff'); bk=hx('0d0a14')
        def cf(u,v,p):
            q=Vector(p).normalized(); an=math.acos(max(-1,min(1,q.dot(look)))); r=an/.98; glow=max(0,-q.z+.1)*1.7
            fib=1+(.22*math.sin(38*math.atan2(q.z-look.z,q.x-look.x)+3*math.sin(9*q.x/.3))+.12*math.sin(83*math.atan2(q.z-look.z,q.x-look.x)) if HQ else 0); ir=tuple(min(1,k*(.55+glow)*fib) for k in ic[:3])+(1,); return mix(mix(bk,ir,sm(.56,.64,r)),mix(bk,wh,sm(1.05,1.10,r)),sm(.93,1.0,r))
        o=EYES.get((d['iris'],s)) and bpy.data.objects.new('eye',EYES[d['iris'],s])
        if o: S.collection.objects.link(o); o.parent=H; o.location=c; o.scale=(e,e,e*1.10)
        else: o=lathe('eye',lambda u,v:(math.sin(v)*math.cos(u),math.sin(v)*math.sin(u),math.cos(v)),cf,mat('ffffff',.05,vc=True,key='eye'),*((460,340) if HQ else (140,100)),H,tuple(c),(0,0,0),(e,e,e*1.10)); EYES[d['iris'],s]=o.data; o.data.use_fake_user=True
        for ox,oz,w_,h_,em in ((-.27,.36,.21,.24,1.7),(.30,-.26,.09,.10,1.1)):      # catchlights lie flat on the eye
            u_=Vector((look.x+ox,look.y,oz)).normalized(); nn=Vector((u_.x,u_.y,u_.z/1.1)).normalized(); ball((c.x+u_.x*e*.985,c.y+u_.y*e*.985,c.z+u_.z*e*1.10*.985),(e*w_,e*.045,e*h_),mat('ffffff',.1,emit=em),H,tuple(nn.to_track_quat('-Y','Z').to_euler()))
        vm=math.acos(max(-1,min(1,.80-1.05*d['lid']))); lathe('lid',lambda u,v:(math.sin(v/math.pi*vm)*math.cos(u),math.sin(v/math.pi*vm)*math.sin(u),math.cos(v/math.pi*vm)),None,mat(dk,.6),64,40,H,tuple(c),(-.10,d['lidt']*s,0),(e*1.07,e*1.07,e*1.18))
        if NAME=='luna' or (len(a)>5 and a[5]=='luna'):
            for k in range(3): t=.62+.22*k; p=c+Vector((math.sin(t)*e*1.02*s,-math.cos(t)*e*.75,e*(.72-.20*k))); q=p+Vector((.034*s,-.014,.030-.008*k)); tube([tuple(p),tuple((p+q)/2+Vector((.006*s,0,-.004))),tuple(q)],lambda t:.007*(1-t)+.0015,mat(dk,.5,key='l'),H,None,14)
    sw=d['sw']; zt=-.082+sw*.18; yt=hit(0,zt); r=sw*.40; ball((0,yt-.004,zt+.012),(r,r*.72,r*.68),mat('14101c',.12),H); ball((-r*.32,yt-r*.60,zt+.012+r*.38),(r*.26,r*.10,r*.14),mat('ffffff',.1,emit=1.2),H)
    def line(pts,w=.0058): tube([(x*sw,hit(x*sw,z)-.001,z) for x,z in pts],lambda t:w*max(.25,math.sin((t*.9+.05)*math.pi)**.5),mat(dk,.5,key='m'),H,None,50)
    z0=zt-sw*.62
    if d['mouth']=='smirk': line([(-.42,z0-.004),(-.05,z0-.012),(.35,z0-.006),(.66,z0+.016)])
    else: line([(-.66,z0+.006),(-.36,z0-.012),(0,z0),(.36,z0-.012),(.66,z0+.006)])
    if d['fang']: x=-.40*sw; y=hit(x,z0-.012); ball((x,y+.001,z0-.017),(.0105,.007,.016),mat('ffffff',.2),H)
    if d['mouth']=='open': y=hit(0,z0-.020); ball((0,y+.004,z0-.022),(sw*.34,.016,.020),mat('7c2338',.5),H); ball((0,y-.006,z0-.030),(sw*.22,.010,.009),mat('ff8fa3',.4),H)
def scarf(d,J,ph,parent):
    m=mat(d['scarf'],.6); n=J['neck']; r=.105*(d['slim']**.3); w=J.get('w',1. if J['quad'] else 0.); n=n*(1-.42*w)+J['chest']*.42*w+V3(0,0,.012)*w; r*=1+.25*w; q=J['quad'] and J.get('fly',True); tilt=.10+.75*w+.6*J.get('te',(0,))[0]*(1-w); sw=J.get('sw',0)
    ring=[]
    def out(Q,gap):
        Q=np.array(Q,float)
        for _ in range(4): v=field(d,J,Q,True); g=np.stack([field(d,J,Q+x,True)-field(d,J,Q-x,True) for x in np.eye(3)*.004],-1); g/=np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-9); Q=Q+g*np.maximum(gap-v,0)[:,None]
        return Q
    for i in range(49): u=i/48*tau; p=V3(math.cos(u)*r*1.02,math.sin(u)*r*1.0,0); ring.append(tuple(n+(rotm((tilt,0,0))@p)+V3(0,-.005,.012+.006*math.sin(3*u))))
    ring=[tuple(x) for x in out(ring,.012)]; tube(ring,lambda t:.034,m,parent,None,160)
    b=n+rotm((tilt,0,0))@V3(.055,r*1.0,.01)
    if q: ends=[[b,b+V3(.03,.13,.05+.03*math.sin(ph)),b+V3(.05,.27,.045+.05*math.sin(ph-1)),b+V3(.06,l,.05+.07*math.sin(ph-2))] for l in (.40,)]+[[b,b+V3(-.03,.12,.07+.03*math.sin(ph+.6)),b+V3(-.03,.29,.09+.05*math.sin(ph-.6))]]
    else: b=n+V3(.07,-r*.92,-.01); ends=[[b,b+V3(.02+.3*sw,-.045,-.07),b+V3(.03+sw,-.035+J.get('sb',0),-.17+abs(sw)*.4)],[b,b+V3(.055+.3*sw,-.03,-.06),b+V3(.085+.8*sw,-.015+J.get('sb',0),-.13+abs(sw)*.3)]]
    for E in ends:
        C=out(spline(E,26),.016); vs=[];fs=[]
        for i,p in enumerate(C):
            t=i/26; wd=.020+.022*t; tn=nv(C[min(i+1,26)]-C[max(i-1,0)]); tw=(1.0+.35*math.sin(ph-t*3))*min(1,t*4) if q else 0; wd*=1.45 if q else 1; sd=V3(math.cos(tw),0,math.sin(tw)); sd=nv(sd-tn*(sd@tn)); up=np.cross(tn,sd); 
            for k in range(16): an=k/16*tau; vs.append(tuple(p+sd*wd*math.cos(an)*(1 if t<.97 else .8)+up*.010*math.sin(an)))
        for i in range(26):
            for k in range(16): fs.append((i*16+k,i*16+(k+1)%16,(i+1)*16+(k+1)%16,(i+1)*16+k))
        fs.append(tuple(range(26*16,27*16))); me=bpy.data.meshes.new('s'); me.from_pydata(vs,[],fs); me.update(); me.polygons.foreach_set('use_smooth',[True]*len(fs)); o=bpy.data.objects.new('s',me); S.collection.objects.link(o); o.data.materials.append(m); o.parent=parent; o.modifiers.new('n','WEIGHTED_NORMAL')
def make(name,ph,vox,loc,yaw):
    d=dict(BASE); d.update(D[name]); J=pose_stand(d) if ph is None else pose_run(d,ph); R=bpy.data.objects.new('R',None); S.collection.objects.link(R); R.location=loc; R.rotation_euler=(0,0,yaw); skin(d,J,vox,R); face(d,J,R); scarf(d,J,ph or 0,R); return R
def area(loc,target,size,power,col):
    l=bpy.data.lights.new('a','AREA'); l.size=size; l.energy=power; l.color=col; o=bpy.data.objects.new('a',l); S.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
def camera(loc,aim,lens,w,h):
    c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); S.collection.objects.link(co); S.camera=co; c.lens=lens; co.location=loc; co.rotation_euler=(Vector(aim)-co.location).to_track_quat('-Z','Y').to_euler()
    S.render.engine='CYCLES'; S.cycles.samples=SPP; S.cycles.use_denoising=True; S.cycles.denoiser='OPENIMAGEDENOISE'; S.cycles.max_bounces=5; S.render.resolution_x,S.render.resolution_y,S.render.resolution_percentage=w,h,PCT
    S.view_settings.view_transform='AgX'; S.view_settings.look='AgX - Medium High Contrast'; S.view_settings.exposure=.45; W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; bg=W.node_tree.nodes['Background']; bg.inputs[0].default_value=(.10,.15,.40,1); bg.inputs[1].default_value=.6
def texture(m,scale,strength,colour=0,wave=False):      # surface detail for cloth and wood
    nt=m.node_tree; b=nt.nodes['Principled BSDF']; tc=nt.nodes.new('ShaderNodeTexCoord'); mp=nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=scale; nt.links.new(tc.outputs['Object'],mp.inputs[0])
    if wave: t=nt.nodes.new('ShaderNodeTexVoronoi'); out=t.outputs['Distance']
    else: t=nt.nodes.new('ShaderNodeTexNoise'); t.inputs['Detail'].default_value=9; t.inputs['Roughness'].default_value=.62; t.inputs['Distortion'].default_value=.7; out=t.outputs[0]
    nt.links.new(mp.outputs[0],t.inputs['Vector']); bu=nt.nodes.new('ShaderNodeBump'); bu.inputs['Strength'].default_value=strength; bu.inputs['Distance'].default_value=.006; nt.links.new(out,bu.inputs['Height']); nt.links.new(bu.outputs[0],b.inputs['Normal'])
    if colour: base=tuple(b.inputs['Base Color'].default_value); rp=nt.nodes.new('ShaderNodeValToRGB'); rp.color_ramp.elements[0].position=.36; rp.color_ramp.elements[1].position=.66; rp.color_ramp.elements[0].color=tuple(x*(1-colour) for x in base[:3])+(1,); rp.color_ramp.elements[1].color=tuple(min(1,x*(1+colour*.5)) for x in base[:3])+(1,); nt.links.new(out,rp.inputs[0]); nt.links.new(rp.outputs[0],b.inputs['Base Color'])
def use_gpu():     # GPU=1 renders on an NVIDIA card
    pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='OPTIX'; pr.get_devices(); on=[]
    for d_ in pr.devices: d_.use=d_.type=='OPTIX'; on+=[d_.name] if d_.use else []
    if not on: raise SystemExit('No OptiX graphics card found')
    S.cycles.device='GPU'; print('GPU:',*on)
if os.environ.get('THREADS'): S.render.threads_mode='FIXED'; S.render.threads=int(os.environ['THREADS'])
if __name__=='__main__' and NAME not in('gallop','clip','hero','model'):
    vox=float(a[5]) if len(a)>5 else .009
    make(NAME,None,vox,(-.70,.05,.0),.34); make(NAME,2.95,vox,(.58,.0,.0),-.92)
    box((.08,.03,-.05),(3.0,1.0,.10),mat('b9794f',.35),bev=.04); box((0,0,-.11),(40,40,.02),mat('243056',.7),bev=.001); box((0,5,5),(40,.1,14),mat('2f3f78',.9),bev=.001)
    area((-2.8,-3.4,3.8),(0,0,.6),1.8,230,(1,.80,.58)); area((3.4,-.8,2.8),(0,0,.7),1.5,170,(.36,.54,1)); area((-.4,2.8,3.2),(0,0,.8),1.6,210,(.55,.70,1)); area((0,-5,1.2),(0,0,.7),3,45,(.9,.9,1))
    camera((.10,-6.4,1.75),(.10,0,.735),71,1280,900); S.render.filepath=OUT; bpy.ops.render.render(write_still=True); print('DONE',NAME)
if NAME=='gallop':     # all the designs running in place over a moving floor; two planks a stride, so it loops
    N=14; vox=float(a[6]) if len(a)>6 else .011; only=[int(x) for x in a[7].split(',')] if len(a)>7 else range(N); cast=list(D) if a[5]=='all' else a[5].split(','); os.makedirs(OUT,exist_ok=True)
    planks=[box((i*.62,1,-.06),(.60,12,.12),mat('floor' if i%2 else 'floor2',.35),bev=.018) for i in range(-16,17)]; xs=[p.location.x for p in planks]
    box((0,4.6,2.2),(24,.2,4.6),mat('wall',.85)); box((0,4.47,.14),(24,.12,.28),mat('trim',.5))
    area((-3.6,-4.4,5.0),(-.2,.6,.4),2.4,520,(1,.80,.56)); area((4.8,-1.6,4.0),(.6,.8,.5),2.4,340,(.38,.55,1)); area((0,4.0,3.8),(0,.8,.5),2.4,240,(.55,.70,1)); camera((-.12,-7.6,3.0),(-.12,.62,.52),42,1600,800); base=set(S.objects)
    for f in only:
        for o in [o for o in S.objects if o not in base]: bpy.data.objects.remove(o,do_unlink=True)
        for p,x in zip(planks,xs): p.location.x=x+1.24*f/N
        for k,n in enumerate(cast): make(n,(tau*f/N+k*2.3)%tau,vox,((k%3-1)*2.0+(.55 if k//3 else -.25),(1.75 if k//3 else -.15),0),-1.02)
        S.render.filepath=os.path.join(OUT,f'g{f:03d}.png'); bpy.ops.render.render(write_still=True)
    print('DONE gallop')
if os.environ.get('GPU'):
    bpy.ops.preferences.addon_enable(module='cycles') if 'cycles' not in bpy.context.preferences.addons else None; use_gpu()
if NAME=='hero': exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'hero.py')).read(),'hero','exec'))
if NAME=='model': exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'model.py')).read(),'model','exec'))
if NAME=='clip': exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'clips.py')).read(),'clips','exec'))
