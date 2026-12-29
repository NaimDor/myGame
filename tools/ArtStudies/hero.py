# High quality still: crisp markings and detailed eyes. Run through sculpt.py.
# COAT=smooth (clean toy, the default) or fur (real hairs; the user found this too realistic)
COAT=os.environ.get('COAT','smooth'); SHARP=.45 if COAT=='fur' else .42; HQ=True; who=a[5]; vox=float(a[6]) if len(a)>6 else .006; STR=int(a[7]) if len(a)>7 else 500000
def hair_length(d,J,vs,hp,body,hd_,C):
    # relative fur length at each vertex: long on cheeks and tail, short on the snout, none in the ears, eyes and nose
    hw,hd,hh=d['head']; h,e,cup=head_parts(d,hp); x=np.abs(hp[:,0]); y=hp[:,1]; z=hp[:,2]; L=np.full(len(vs),.85); inhead=hd_<body+.01
    f=np.full(len(vs),.62); f+=1.15*np.clip((x-hw*.62)/.12,0,1)*np.clip((.10-z)/.10,0,1); sn=np.clip((-y-hd*.80)/.10,0,1)*np.clip((.12-x)/.05,0,1)*np.clip((.02-z)/.05,0,1); f=f*(1-sn)+.20*sn; f=np.where(e<h,.38,f)
    f=np.where((cup<.012)&(e<h+.02),0,f); eye=np.sqrt((x-d['ex'])**2+(z-d['ez'])**2)/d['eye']; f=np.where(y<-hd*.4,f*np.clip((eye-.93)/.40,0,1),f); f=np.where(y<-hd-d['snout']*.62-.03,f*.35,f); f=np.where((z>hh*1.02)&(e>h),1.5,f); L=np.where(inhead,f,L)
    for leg,limb in [(1,l) for l in J['legs']]+[(0,l) for l in J['arms']]:
        P_=[limb[0],limb[1],limb[2]]; q,t=chain(vs,P_,lambda t:.05*np.ones_like(t),True); end=limb[3] if leg else limb[2]+limb[3]*.09; m=np.clip((t-.45)/.45,0,1)*np.clip((.05-q)/.02,0,1); L=L*(1-m)+.34*m; g=np.sqrt(((vs-end)**2).sum(1)); L=np.where(g<.075,.10,L)
    q,t=chain(vs,C,tail_r(d),True); m=np.clip((.03-q)/.02,0,1)*np.clip((t-.05)/.15,0,1); L=L*(1-m)+1.75*m; nk=np.abs((vs-J['neck'])[:,2]); L=np.where((nk<.05)&~inhead,.25,L); return L
def flow(d,J,vs,hp,Rm,body,hd_,C):
    # which way the fur lies: back from the nose, down the body, along the limbs and the tail
    f=np.repeat((J['pelvis']-J['chest'])[None],len(vs),0); f=f/np.linalg.norm(f[0]); f[:,1]+=.15; near=np.full(len(vs),.03)
    lines=[[np.asarray(p) for p in l[:3]] for l in J['legs']+J['arms']]+[C]
    for i,l in enumerate(lines):
        P_=spline(l,16) if i<4 else l; q,t=chain(vs,P_,(lambda t:.05*np.ones_like(t)) if i<4 else tail_r(d),True); T=np.array([P_[min(k+1,len(P_)-1)]-P_[max(k-1,0)] for k in range(len(P_))]); T/=np.linalg.norm(T,axis=1,keepdims=True); m=q<near; k=np.clip(np.round(t*(len(P_)-1)).astype(int),0,len(P_)-1); f[m]=T[k[m]]; near=np.minimum(near,q)
    h=hp-V3(0,-d['head'][1]-d['snout']*.7,-.06); h/=np.maximum(np.linalg.norm(h,axis=1,keepdims=True),1e-6); top=np.clip((hp[:,2]-d['head'][2]*1.0)/.04,0,1)[:,None]*(np.abs(hp[:,0])<.12)[:,None]; h=h*(1-top)+V3(.25,-.35,1)*top; h=h@Rm.T; return np.where((hd_<body)[:,None],h,f)
def fur(vs,fs,nr,col,L,fl,parent):
    if COAT=='smooth': return
    rng=np.random.default_rng(3); tri=vs[fs]; ar=np.linalg.norm(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]),axis=1); k=rng.choice(len(fs),STR,p=ar/ar.sum()); u=rng.random((STR,2)); u=np.where(u.sum(1,keepdims=True)>1,1-u,u); w=np.stack([1-u.sum(1),u[:,0],u[:,1]],1)
    at=lambda A:(A[fs[k]]*(w[...,None] if A.ndim>1 else w)).sum(1); p=at(vs); n=nv_(at(nr)); L_=at(L); g=at(fl); c=at(col); ok=L_>.03; p,n,L_,g,c=[q[ok] for q in (p,n,L_,g,c)]; N=len(p)
    g=nv_(g-n*(g*n).sum(1,keepdims=True)); ln=(.043*L_*rng.uniform(.65,1.15,N))[:,None]; jit=rng.normal(0,.16,(N,3)); d0=nv_(n*.75+g*.65+jit); d1=nv_(n*.18+g+jit*.8+V3(0,0,-.10)); mid=p+d0*ln*.45; tip=mid+d1*ln*.62
    for cell,am in ((.020,.42),(.008,.30)):       # strands gather into small tufts
        q=np.floor((p+rng.random(3)*cell)/cell).astype(np.int64); _,inv,cnt=np.unique(q@np.array([1,4096,4096**2]),return_inverse=True,return_counts=True); inv=inv.ravel(); mt=np.stack([np.bincount(inv,tip[:,i])/cnt for i in range(3)],1); tip=tip*(1-am)+mt[inv]*am
    pts=np.stack([p-n*.002,p+(mid-p)*.55,mid,mid*.45+tip*.55+n*ln*.02,tip],1).astype(np.float32); K_=5; br=rng.normal(1,.13,N)[:,None].clip(.65,1.4); pc=np.clip(c[:,None,:]*br[:,None,:]*np.array([.62,.85,1,1.08,1.18])[None,:,None],0,1)
    cv=bpy.data.hair_curves.new('fur'); cv.add_curves([K_]*N); cv.points.foreach_set('position',pts.ravel()); 
    ra=cv.attributes.new('radius','FLOAT','POINT') if 'radius' not in cv.attributes else cv.attributes['radius']; th=(.00085*rng.uniform(.7,1.3,N)[:,None]*np.array([1,.95,.8,.5,.08])[None]).astype(np.float32); ra.data.foreach_set('value',th.ravel())
    ca=cv.attributes.new('Col','FLOAT_COLOR','POINT'); ca.data.foreach_set('color',np.concatenate([pc,np.ones((N,K_,1))],-1).astype(np.float32).ravel())
    m=bpy.data.materials.new('strand'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; at_=nt.nodes.new('ShaderNodeAttribute'); at_.attribute_name='Col'; nt.links.new(at_.outputs['Color'],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.55; b.inputs['Specular IOR Level'].default_value=.35; b.inputs['Sheen Weight'].default_value=.15
    o=bpy.data.objects.new('fur',cv); S.collection.objects.link(o); o.data.materials.append(m); o.parent=parent; print('strands',N)
nv_=lambda a:a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-9)
S.render.hair_type='STRAND'; S.cycles_curves.shape='RIBBONS'
R=make(who,None,vox,(0,0,0),.34)
for m_ in bpy.data.materials:
    if 'skin' in m_.name:
        b=m_.node_tree.nodes['Principled BSDF']; f=COAT=='fur'; b.inputs['Sheen Weight'].default_value=0 if f else .10; b.inputs['Roughness'].default_value=.9 if f else .58; b.inputs['Coat Weight'].default_value=0; b.inputs['Coat Roughness'].default_value=.35; b.inputs['Subsurface Weight'].default_value=.12
planks=[box((i*.62,1,-.06),(.60,12,.12),mat('floor',.35),bev=.018) for i in range(-10,11)]; box((0,3.6,2.2),(24,.2,4.6),mat('wall',.85)); box((0,3.47,.14),(24,.12,.28),mat('trim',.5))
def texture(m,scale,strength,colour=0,wave=False):      # surface detail for cloth and wood
    nt=m.node_tree; b=nt.nodes['Principled BSDF']; tc=nt.nodes.new('ShaderNodeTexCoord'); mp=nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=scale; nt.links.new(tc.outputs['Object'],mp.inputs[0])
    if wave: t=nt.nodes.new('ShaderNodeTexVoronoi'); out=t.outputs['Distance']
    else: t=nt.nodes.new('ShaderNodeTexNoise'); t.inputs['Detail'].default_value=9; t.inputs['Roughness'].default_value=.62; t.inputs['Distortion'].default_value=.7; out=t.outputs[0]
    nt.links.new(mp.outputs[0],t.inputs['Vector']); bu=nt.nodes.new('ShaderNodeBump'); bu.inputs['Strength'].default_value=strength; bu.inputs['Distance'].default_value=.006; nt.links.new(out,bu.inputs['Height']); nt.links.new(bu.outputs[0],b.inputs['Normal'])
    if colour: base=tuple(b.inputs['Base Color'].default_value); rp=nt.nodes.new('ShaderNodeValToRGB'); rp.color_ramp.elements[0].position=.36; rp.color_ramp.elements[1].position=.66; rp.color_ramp.elements[0].color=tuple(x*(1-colour) for x in base[:3])+(1,); rp.color_ramp.elements[1].color=tuple(min(1,x*(1+colour*.5)) for x in base[:3])+(1,); nt.links.new(out,rp.inputs[0]); nt.links.new(rp.outputs[0],b.inputs['Base Color'])
sm_=mat({**BASE,**D[who]}['scarf'],.6); COAT=='smooth' or texture(sm_,(75,75,75),.9,.28,True); sb=sm_.node_tree.nodes['Principled BSDF']; sb.inputs['Roughness'].default_value=.9; sb.inputs['Coat Weight'].default_value=0; sb.inputs['Sheen Weight'].default_value=.8
texture(mat('floor',.35),(22,1.1,8),.10,.16); texture(mat('wall',.85),(9,9,9),.12,.05)
area((-2.0,-2.8,2.5),(0,0,1.1),.9,150,(1,.78,.55)); area((2.4,.2,2.3),(0,0,1.05),1.0,230,(.34,.52,1)); area((-1.1,2.2,2.5),(0,0,1.2),.9,250,(.60,.76,1)); area((0,-5,1.2),(0,0,1),3,20,(.7,.8,1))
ht=.47*{**BASE,**D[who]}['leg']+.05+.30+.21+.255*{**BASE,**D[who]}['hs']; camera((-.12,-5.0,ht+.12),(.04,0,ht-.16),118,1400,1600); S.cycles.max_bounces=6; S.view_settings.exposure=.22; S.camera.data.dof.use_dof=COAT=='fur'; S.camera.data.dof.focus_distance=4.62; S.camera.data.dof.aperture_fstop=1.6
S.render.filepath=OUT; bpy.ops.render.render(write_still=True); print('DONE hero',who)
