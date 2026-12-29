# Game models: turns a sculpted raccoon into a light mesh with a painted texture and bone weights.
#   python sculpt.py -- toy OUTDIR 100 1 model DESIGN [triangles] [texture size]
# Writes DESIGN.bytes (read by RaccoonModel.cs) and DESIGN.png. Everything is in art space: metres, Z up, facing -Y.
import struct
from scipy import ndimage
from PIL import Image
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'clips.py')).read(); exec(compile(src[:src.index('E_=lambda')],'x','exec')); exec(compile(src[src.index('E_=lambda'):src.index('def step(')],'poses','exec'))
SHARP=.42; WHO=a[5]; TRIS=int(a[6]) if len(a)>6 else 9000; TEX=int(a[7]) if len(a)>7 else 1024; STRIP=int(TEX*.18); d=dict(BASE); d.update(D[WHO]); os.makedirs(OUT,exist_ok=True)
BONES=['pelvis','chest','neck','head','legL0','legL1','legL2','legR0','legR1','legR2','armL0','armL1','armL2','armR0','armR1','armR2','tail0','tail1','tail2','tail3','tail4','earL','earR','lidL','lidR','mouth','scarf','endA0','endA1','endA2','endA3','endB0','endB1','endB2','endB3']; B={n:i for i,n in enumerate(BONES)}
S_=lambda x,lo,hi:(lambda t:t*t*(3-2*t))(np.clip((x-lo)/(hi-lo),0,1))
# ---------- bind pose: halfway between standing and four legs, so neither has to bend far
J=blend(biped(d,hands=((-.20,-.16,-.27),(.20,-.16,-.27))),quad(d),.5); J['belly']=True; J['hrot']=(0,0,0); hs=d['hs']; J['tail']=[np.asarray(x) for x in J['tail']]
f,loc,_=shape(d,J); vs,fs,gr=sculpt(d,J,.010)
me=bpy.data.meshes.new('m'); me.from_pydata(vs.tolist(),[],fs.tolist()); me.update(); o=bpy.data.objects.new('m',me); S.collection.objects.link(o); bpy.context.view_layer.objects.active=o; o.select_set(True)
m=o.modifiers.new('d','DECIMATE'); m.ratio=TRIS/len(fs); bpy.ops.object.modifier_apply(modifier='d')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.006,scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT'); me=o.data
P=np.zeros(len(me.vertices)*3); me.vertices.foreach_get('co',P); P=P.reshape(-1,3)
for _ in range(3): P=P-grad(f,P)*np.clip(f(P),-.01,.01)[:,None]      # back onto the exact surface
T=np.zeros(len(me.loops),int); me.loops.foreach_get('vertex_index',T); T=T.reshape(-1,3); U=np.zeros(len(me.loops)*2); me.uv_layers.active.data.foreach_get('uv',U); U=U.reshape(-1,3,2)
lo,hi=U.min((0,1)),U.max((0,1)); U=(U-lo)/(hi-lo).max(); U=U*np.array([.985,(TEX-STRIP)/TEX-.015])/np.maximum(U.max((0,1)),1e-6)+.0075
# ---------- paint every texel from the sculpture itself
img=np.zeros((TEX,TEX,4)); pos=np.zeros((TEX,TEX,3)); hit_=np.zeros((TEX,TEX),bool); px=U*TEX-.5
for t in range(len(T)):
    q=px[t]; x0,y0=np.floor(q.min(0)).astype(int); x1,y1=np.ceil(q.max(0)).astype(int)+1; x0=max(x0,0); y0=max(y0,0); X,Y=np.meshgrid(np.arange(x0,min(x1,TEX)),np.arange(y0,min(y1,TEX))); a_,b_,c_=q; den=(b_[1]-c_[1])*(a_[0]-c_[0])+(c_[0]-b_[0])*(a_[1]-c_[1])
    if abs(den)<1e-9: continue
    u=((b_[1]-c_[1])*(X-c_[0])+(c_[0]-b_[0])*(Y-c_[1]))/den; v=((c_[1]-a_[1])*(X-c_[0])+(a_[0]-c_[0])*(Y-c_[1]))/den; w=1-u-v; k=(u>-.03)&(v>-.03)&(w>-.03)
    if k.any(): pos[Y[k],X[k]]=u[k][:,None]*P[T[t,0]]+v[k][:,None]*P[T[t,1]]+w[k][:,None]*P[T[t,2]]; hit_[Y[k],X[k]]=True
q=pos[hit_]
for _ in range(2): q=q-grad(f,q)*np.clip(f(q),-.012,.012)[:,None]
g=grad(f,q); col=paint(d,J,q,g)[0]; ao=1.
for h_ in (.03,.07,.13): ao=ao-.16*np.clip(1-f(q+g*h_)/h_,0,1)      # soft shade in the creases
img[hit_,:3]=np.clip(col,0,1)*ao[:,None]
near=ndimage.distance_transform_edt(~hit_,return_distances=False,return_indices=True); img=img[near[0],near[1]]; img[...,3]=0
# ---------- weights: which body part each vertex belongs to, then where along that part
def limb(P,p): e_,t=chain(P,p,lambda t:.05*np.ones_like(t),True); e_=np.where(e_>.14,9,e_); return e_,t*(len(p)-1)
W=np.zeros((len(P),len(BONES))); tor=field(d,J,P,True); G=[('torso',tor)]; hp=loc(P); h_,ear_,_=head_parts(d,hp); hd_=smin(h_,ear_,.03)*hs; sp=J['chest']-J['pelvis']; s_=((P-J['pelvis'])@sp)/(sp@sp)
e=lambda x:np.exp(-np.clip(x,0,1)/.020); tw=e(tor); W[:,B['chest']]+=tw*S_(s_,.15,.85); W[:,B['pelvis']]+=tw*(1-S_(s_,.15,.85)); nk=e(cone(P,J['chest']*.35+J['neck']*.65,J['neck'],.09,.09)); W[:,B['neck']]+=nk*.8; W[:,B['head']]+=e(hd_)*6*S_(-hd_,-.05,-.005)
for i,sd in enumerate('LR'):
    ex=S_(h_-ear_,0,.03)*(P[:,0]*(1 if i else -1)>0)*e(hd_); W[:,B['ear'+sd]]+=ex*6; W[:,B['head']]*=1-.98*ex
    side=S_(P[:,0]*(1 if i else -1),-.05,.02)
    for n,p,s0 in (('leg',list(J['legs'][i]),.062),('arm',list(J['arms'][i][:3])+[J['arms'][i][2]+J['arms'][i][3]*.09],.050)):
        e_,x=limb(P,p); g_=e(np.maximum(e_-(s0-.05),0)*(2.6 if n=='arm' else 1.3))*side   # arms let go of the body quickly, so raising one doesn't pull the belly along
        g_=g_*(.10+.90*S_(x,.05,.55))*1.6; k1,k2=S_(x,.78,1.22),S_(x,1.82,2.18)
        W[:,B[n+sd+'0']]+=g_*(1-k1); W[:,B[n+sd+'1']]+=g_*k1*(1-k2); W[:,B[n+sd+'2']]+=g_*k2
C=spline(J['tail'],240); e_,t=chain(P,C,tail_r(d),True); g_=e(np.maximum(e_,0))*S_(t,.0,.14)*3*(e_<.05); x=np.clip(t*5-.5,0,4)
for k in range(5): W[:,B[f'tail{k}']]+=g_*np.clip(1-np.abs(x-k),0,1)
adj=[set() for _ in P]
for a0,b0,c0 in T: adj[a0]|={b0,c0}; adj[b0]|={a0,c0}; adj[c0]|={a0,b0}
W/=W.sum(1,keepdims=True)+1e-9
for _ in range(4): W=.5*W+.5*np.stack([W[list(n)].mean(0) for n in adj])      # iron out hard changes
# ---------- one vertex per texture corner
V=[];N=[];UV=[];BW=[];F=[]; seen={}; NR=grad(f,P)
for t in range(len(T)):
    r_=[]
    for k in range(3):
        key_=(T[t,k],round(U[t,k,0]*8192),round(U[t,k,1]*8192))
        if key_ not in seen: seen[key_]=len(V); V.append(P[T[t,k]]); N.append(NR[T[t,k]]); UV.append(U[t,k]); BW.append(W[T[t,k]])
        r_.append(seen[key_])
    F.append(r_)
body_n=len(F)
# ---------- small parts, each on one bone, coloured from the strip at the top of the texture
one=lambda b:np.eye(len(BONES))[B[b]]; cell=0; Y0=TEX-STRIP
def swatch(rgb,gloss):
    global cell; s_=TEX//64; x=TEX-(cell%16+1)*s_*2; y=Y0+4+cell//16*s_*2; img[y:y+s_*2-2,x:x+s_*2-2]=(*rgb[:3],gloss); cell+=1; return ((x+s_-1)/TEX,(y+s_-1)/TEX)
def part(v,n,t,uv,bw,M=None):
    b0=len(V); V.extend(np.asarray(v,float)); N.extend(np.asarray(n,float)); UV.extend(uv if len(np.shape(uv))==2 else [uv]*len(v)); BW.extend(bw if len(np.shape(bw))==2 else [bw]*len(v)); F.extend((np.asarray(t)+b0).tolist())
HP=lambda v:J['head']+np.asarray(v,float)*hs
def sphere(c,r,nu,nv,keep=None):
    v=[(math.sin(math.pi*j/nv)*math.cos(tau*i/nu),math.sin(math.pi*j/nv)*math.sin(tau*i/nu),math.cos(math.pi*j/nv)) for j in range(nv+1) for i in range(nu)]; v=np.array(v); t=[]
    for j in range(nv):
        for i in range(nu): p,q,x,y=j*nu+i,(j+1)*nu+i,(j+1)*nu+(i+1)%nu,j*nu+(i+1)%nu; t+=[(p,q,x)] if j<nv-1 else []; t+=[(p,x,y)] if j>0 else []
    if keep is not None: ok=keep(v); t=[x for x in t if ok[list(x)].any()]
    used=sorted({i for x in t for i in x}); mp={i:k for k,i in enumerate(used)}; v=v[used]; r=np.asarray(r,float); n=v/r; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.asarray(c)+v*r,n,[tuple(mp[i] for i in x) for x in t],v
def pipe(pts,rad,sides,uv,bone,flat=None):
    pts=np.asarray(pts,float); v=[];n=[];t=[]; m_=len(pts)
    for i,p in enumerate(pts):
        tn=nv(pts[min(i+1,m_-1)]-pts[max(i-1,0)]); sd=np.cross(tn,(0,0,1) if abs(tn[2])<.9 else (0,1,0)) if flat is None else np.asarray(flat,float)-tn*(tn@np.asarray(flat,float)); sd=nv(sd); up=np.cross(tn,sd); r=rad(i/(m_-1)); r=r if isinstance(r,tuple) else (r,r)
        for k in range(sides): an=k/sides*tau; v.append(p+sd*r[0]*math.cos(an)+up*r[1]*math.sin(an)); n.append(nv(sd*math.cos(an)/r[0]+up*math.sin(an)/r[1]))
    for i in range(m_-1):
        for k in range(sides): q,w_=i*sides+k,i*sides+(k+1)%sides; t+=[(q,w_,w_+sides),(q,w_+sides,q+sides)]
    for e0,sg in ((0,-1),(m_-1,1)):
        c=len(v); v.append(pts[e0]); n.append(nv(pts[-1]-pts[-2]) if sg>0 else nv(pts[0]-pts[1])); t+=[(c,e0*sides+(k if sg>0 else (k+1)%sides),e0*sides+((k+1)%sides if sg>0 else k)) for k in range(sides)]
    part(v,n,t,uv,bone if not callable(bone) else np.array([bone(min(i//sides,m_-1)/(m_-1) if i<m_*sides else float(i>m_*sides)) for i in range(len(v))]))
def surf(x,z): y=np.linspace(-d['head'][1]-d['snout']-.12,0,900); v=head_parts(d,np.stack([np.full(900,x),y,np.full(900,z)],-1))[0]; return y[np.argmax(v<0)]
E=d['eye']; dk=hx(d['dark']); sw_dark=swatch(dk,.05); sw_ink=swatch(hx('14101c'),1.); sw_line=swatch(dk,.3); EY=[]; eyes=[]
for i,s in enumerate((-1,1)):
    x,z=d['ex']*s,d['ez']; y=surf(x,z); n=Vector((math.sin(.42*s),-math.cos(.42*s),.02)).normalized(); c=np.array((x,y,z))-np.array(n)*E*.52; eyes.append(c); look=np.array(Vector((-.10*s,-1,.03)).normalized().lerp(n,.45).normalized())
    side=nv(np.cross(look,(0,0,1))); up=np.cross(side,look); sz=STRIP-8; ox=4+i*(sz+6); oy=Y0+4; gx,gy=np.meshgrid((np.arange(sz)+.5)/sz*2-1,(np.arange(sz)+.5)/sz*2-1); rr=np.hypot(gx,gy); an=rr*2.0; dr=np.cos(an)[...,None]*look+(np.sin(an)/np.maximum(rr,1e-6))[...,None]*(gx[...,None]*side+gy[...,None]*up)
    r=an/.98; ph=np.arctan2(dr[...,2]-look[2],dr[...,0]-look[0]); fib=1+.22*np.sin(38*ph+3*np.sin(30*dr[...,0]))+.12*np.sin(83*ph); glow=np.maximum(0,-dr[...,2]+.1)*1.7; ir=np.minimum(1,np.array(hx(d['iris'])[:3])*((.55+glow)*fib)[...,None]); bk=np.array(hx('0d0a14')[:3]); mx_=lambda a,b,t:a+(b-a)*np.clip(t,0,1)[...,None]
    c_=mx_(mx_(bk[None,None],ir,S_(r,.56,.64)),mx_(bk[None,None],np.ones(3),S_(r,1.05,1.10)),S_(r,.93,1.0))
    for hx_,hz,w_,h2 in ((-.27,.36,.21,.24),(.30,-.26,.09,.10)): u_=nv((look[0]+hx_,look[1],hz)); q_=dr-u_; c_=mx_(c_,np.ones(3),S_(1-np.sqrt((q_@side/w_)**2+(q_@up/h2)**2),-.05,.10)*(dr@u_>0))
    img[oy:oy+sz,ox:ox+sz,:3]=c_; img[oy:oy+sz,ox:ox+sz,3]=1
    v,n_,t,raw=sphere(HP(c),np.array((E,E,E*1.1))*hs,28,18,lambda v,look=look:v@look>-.25); an=np.arccos(np.clip(raw@look,-1,1)); pr=np.stack([raw@side,raw@up],-1); pr/=np.maximum(np.linalg.norm(pr,axis=1,keepdims=True),1e-9); uv=pr*(np.minimum(an,1.94)/2.0)[:,None]; part(v,n_,t,np.stack([(ox+(uv[:,0]+1)/2*sz)/TEX,(oy+(uv[:,1]+1)/2*sz)/TEX],-1),one('head'))
    v,n_,t,_=sphere(HP(c),(E*1.125*hs,)*3,24,14,lambda v:v[:,2]>-.02); part(v,n_,t,sw_dark,one('lid'+'LR'[i]))
    if WHO=='luna':
        for k in range(3): t=.62+.22*k; p=c+V3(math.sin(t)*E*1.02*s,-math.cos(t)*E*.75,E*(.72-.20*k)); q=p+V3(.034*s,-.014,.030-.008*k); pipe([HP(p),HP((p+q)/2+V3(.006*s,0,-.004)),HP(q)],lambda t:.008*(1-t)+.002,6,sw_dark,one('head'))
sw=d['sw']; zt=-.082+sw*.18; yt=surf(0,zt); r=sw*.40; v,n_,t,_=sphere(HP((0,yt-.004,zt+.012)),np.array((r,r*.72,r*.68))*hs,16,10); part(v,n_,t,sw_ink,one('head')); z0=zt-sw*.62
L=[(-.42,z0-.004),(-.05,z0-.012),(.35,z0-.006),(.66,z0+.016)] if d['mouth']=='smirk' else [(-.66,z0+.006),(-.36,z0-.012),(0,z0),(.36,z0-.012),(.66,z0+.006)]
L=spline([V3(x*sw,0,z) for x,z in L],14); pipe([HP((x,surf(x,z)-.002,z)) for x,_,z in L],lambda t:.0066*hs*max(.3,math.sin((t*.9+.05)*math.pi)**.5),6,sw_line,one('head'))
if d['fang']: x=-.40*sw; v,n_,t,_=sphere(HP((x,surf(x,z0-.012)+.001,z0-.017)),np.array((.0115,.008,.018))*hs,8,6); part(v,n_,t,swatch(hx('ffffff'),.6),one('head'))
y=surf(0,z0-.020); mouth=np.array((0,y+.010,z0-.022)); v,n_,t,_=sphere(HP((0,y+.004,z0-.024)),np.array((sw*.40,.018,.026))*hs,14,8); part(v,n_,t,swatch(hx('6a1c30'),.3),one('mouth')); v,n_,t,_=sphere(HP((0,y-.007,z0-.034)),np.array((sw*.26,.010,.012))*hs,12,6); part(v,n_,t,swatch(hx('ff8fa3'),.5),one('mouth'))
# scarf: a ring in the scarf bone's own space, and two ribbons made of four bones each
n=J['neck']*.79+J['chest']*.21; r=.105*d['slim']**.3*1.10; sc=hx(d['scarf']); sw_s=swatch(sc,.0); sw_s2=swatch(tuple(x*.72 for x in sc[:3]),.0); ring=[n+V3(math.cos(u)*r*1.02,math.sin(u)*r,.006*math.sin(3*u)) for u in np.linspace(0,tau,33)]; pipe(ring,lambda t:(.036,.036),9,sw_s,one('scarf'))
v,n_,t,_=sphere(n+V3(.055,-r*1.03,-.005),(.034,.030,.034),12,8); part(v,n_,t,sw_s2,one('scarf')); ENDS=[]
for nm,x,ln in (('endA',.045,.062),('endB',.075,.048)):
    p0=n+V3(x,-r*1.05,-.02); pts=[p0+V3(0,0,-ln*k/3) for k in range(13)]; ENDS.append([p0+V3(0,0,-ln*k) for k in range(5)])
    def bw(t,nm=nm): k=min(t*4,3.999); i=int(k); u=k-i; o_=np.zeros(len(BONES)); a1=max(0,.5-u); b1=max(0,u-.5); o_[B[f'{nm}{i}']]=1-a1-b1; o_[B[f'{nm}{max(i-1,0)}']]+=a1; o_[B[f'{nm}{min(i+1,3)}']]+=b1; return o_
    pipe(pts,lambda t:(.030+.018*t,.009),10,sw_s,bw,(1,0,0))
# ---------- write
V=np.array(V,'<f4'); N=np.array(N,'<f4'); UV=np.array(UV,'<f4'); BW=np.array(BW); ix=np.argsort(-BW,1)[:,:4]; w=np.take_along_axis(BW,ix,1); w/=w.sum(1,keepdims=True); F=np.array(F,'<u2'); assert len(V)<65536 and np.isfinite(V).all() and np.isfinite(w).all()
eb=[HP(V3(d['earx']*s,.035,d['head'][2]*.80)) for s in (-1,1)]
bind=[J['pelvis'],J['mid'],J['chest'],J['neck'],J['head']]+[p for l in J['legs'] for p in l]+[p for l in J['arms'] for p in (l[0],l[1],l[2],l[2]+l[3]*.09)]+J['tail']+eb+[HP(c) for c in eyes]+[HP(mouth),n]+[p for e_ in ENDS for p in e_]
num=[d['slim'],d['leg'],d['arm'],d['tail'],hs,d['earx'],d['eart'],d['lid'],d['lidt'],float(d['mouth']=='open'),d['head'][2],d['eye'],J['te'][0],r]
with open(os.path.join(OUT,WHO+'.bytes'),'wb') as h:
    h.write(struct.pack('<4s5i',b'RCN1',len(V),len(F),len(BONES),len(bind),len(num))); h.write(np.array(num,'<f4').tobytes()); h.write(np.array(bind,'<f4').tobytes()); h.write(V.tobytes()); h.write(N.tobytes()); h.write(UV.tobytes()); h.write(ix.astype('u1').tobytes()); h.write(w.astype('<f4').tobytes()); h.write(F.tobytes())
rgb=np.clip(img[...,:3],0,1); rgb=np.where(rgb<=.0031308,rgb*12.92,1.055*rgb**(1/2.4)-.055); Image.fromarray((np.dstack([rgb,img[...,3]])[::-1]*255+.5).astype('u1'),'RGBA').save(os.path.join(OUT,WHO+'.png'),optimize=True)
print('DONE',WHO,len(V),'vertices',len(F),'triangles, body',body_n)
