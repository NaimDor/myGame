# Art style studies. Needs Python 3.11 with bpy 4.2: python scene.py -- toy|ink|felt|neon out.png 100 56 [game]
import bpy, math, sys, random
from mathutils import Vector, Euler, Matrix
a=sys.argv[sys.argv.index('--')+1:]; STYLE=a[0]; OUT=a[1]; PCT=int(a[2]); SPP=int(a[3])
bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; random.seed(4)
def hx(h): 
    c=[int(h[i:i+2],16)/255 for i in (0,2,4)]; return tuple((x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4) for x in c)+(1,)
PAL={
'toy':dict(fur='8d93a8',dark='2b2d42',light='f3f0ea',floor='b9794f',floor2='a96a43',wall='5d6fa8',trim='f1e3cf',sofa='e2725b',rug='f2c14e',wood='8a5336',night='16245a',leaf='4f9d69'),
'ink':dict(fur='9aa3b5',dark='2a2440',light='fff6e3',floor='e8a96b',floor2='dd9a5c',wall='3f7f8c',trim='fbe9c6',sofa='e4572e',rug='f3c969',wood='9c5a3c',night='23336b',leaf='5aa469'),
'felt':dict(fur='9b958f',dark='3d3532',light='f5ead9',floor='c9a27a',floor2='bd946b',wall='8fa89b',trim='f0e2cb',sofa='c8553d',rug='e0a458',wood='8c6246',night='33415c',leaf='6b8f5e'),
'neon':dict(fur='6f6a9c',dark='17122e',light='e8e4ff',floor='2a2150',floor2='241b47',wall='2b1c56',trim='4a2f8a',sofa='c2217a',rug='1fb5c9',wood='3a2766',night='0b0a2a',leaf='1f9e8a')}[STYLE]
mats={}
def mat(col,rough=.45,emit=0,metal=0,vc=False,key=''):
    k=(col,rough,emit,metal,vc,key)
    if k in mats: return mats[k]
    m=bpy.data.materials.new(str(k)); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; b=n['Principled BSDF']; out=n['Material Output']
    c=hx(PAL.get(col,col)); src=None
    if vc: v=n.new('ShaderNodeVertexColor'); v.layer_name='Col'; src=v.outputs[0]
    if STYLE=='ink':
        # flat two-tone shading, no realistic light at all
        geo=n.new('ShaderNodeNewGeometry'); dot=n.new('ShaderNodeVectorMath'); dot.operation='DOT_PRODUCT'
        dot.inputs[1].default_value=Vector((-.55,-.55,.75)).normalized(); l.new(geo.outputs['Normal'],dot.inputs[0])
        r=n.new('ShaderNodeValToRGB'); r.color_ramp.interpolation='CONSTANT'
        r.color_ramp.elements[0].color=(.42,.36,.62,1); r.color_ramp.elements[1].position=.18; r.color_ramp.elements[1].color=(1,1,1,1)
        e=r.color_ramp.elements.new(.93); e.color=(1.16,1.13,1.0,1)
        l.new(dot.outputs['Value'],r.inputs[0]); mx=n.new('ShaderNodeMixRGB'); mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1
        if src: l.new(src,mx.inputs[1])
        else: mx.inputs[1].default_value=c
        l.new(r.outputs[0],mx.inputs[2]); em=n.new('ShaderNodeEmission'); l.new(mx.outputs[0],em.inputs[0])
        if emit: em.inputs[0].default_value=c; [l.remove(x) for x in list(em.inputs[0].links)]
        l.new(em.outputs[0],out.inputs[0]); mats[k]=m; return m
    if src: l.new(src,b.inputs['Base Color'])
    else: b.inputs['Base Color'].default_value=c
    b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal
    if STYLE=='toy': b.inputs['Coat Weight'].default_value=.25; b.inputs['Coat Roughness'].default_value=.25; b.inputs['Subsurface Weight'].default_value=.12 if not metal else 0; b.inputs['Subsurface Radius'].default_value=(.08,.05,.04)
    if STYLE=='felt' and not metal and not emit:
        b.inputs['Roughness'].default_value=1; b.inputs['Sheen Weight'].default_value=.7; b.inputs['Sheen Roughness'].default_value=.5
        t=n.new('ShaderNodeTexCoord'); no=n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=30; no.inputs['Detail'].default_value=8; no.inputs['Roughness'].default_value=.72; no.inputs['Distortion'].default_value=3.5
        l.new(t.outputs['Object'],no.inputs[0]); bu=n.new('ShaderNodeBump'); bu.inputs['Strength'].default_value=1; bu.inputs['Distance'].default_value=.085
        l.new(no.outputs[0],bu.inputs['Height']); l.new(bu.outputs[0],b.inputs['Normal'])
    if STYLE=='neon' and not emit: b.inputs['Roughness'].default_value=min(rough,.28); b.inputs['Coat Weight'].default_value=.6
    if emit: b.inputs['Emission Color'].default_value=c; b.inputs['Emission Strength'].default_value=emit
    mats[k]=m; return m
def lathe(name,f,colf=None,m=None,nu=96,nv=64,parent=None,loc=(0,0,0),rot=(0,0,0),scale=(1,1,1)):
    vs=[];fs=[];cs=[]
    for j in range(nv+1):
        for i in range(nu):
            u=2*math.pi*i/nu; v=math.pi*j/nv; vs.append(f(u,v)); 
            if colf: cs.append(colf(u,v,vs[-1]))
    for j in range(nv):
        for i in range(nu): fs.append((j*nu+i,(j+1)*nu+i,(j+1)*nu+(i+1)%nu,j*nu+(i+1)%nu))
    me=bpy.data.meshes.new(name); me.from_pydata(vs,[],fs); me.update(); me.polygons.foreach_set('use_smooth',[True]*len(fs))
    if colf:
        ca=me.color_attributes.new('Col','FLOAT_COLOR','POINT')
        for i,c in enumerate(cs): ca.data[i].color=c
    o=bpy.data.objects.new(name,me); S.collection.objects.link(o); o.data.materials.append(m); o.parent=parent; o.location=loc; o.rotation_euler=rot; o.scale=scale; return o
def ball(loc,size,m,parent=None,rot=(0,0,0),p=1.0):
    def f(u,v):
        q=lambda x:math.copysign(abs(x)**p,x)
        return (q(math.sin(v))*q(math.cos(u)),q(math.sin(v))*q(math.sin(u)),q(math.cos(v)))
    return lathe('ball',f,None,m,48,32,parent,loc,rot,size)
def box(loc,size,m,parent=None,rot=(0,0,0),bev=.06):
    bpy.ops.mesh.primitive_cube_add(size=1); o=bpy.context.object; o.scale=size; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    b=o.modifiers.new('b','BEVEL'); b.width=min(bev,min(size)*.45); b.segments=5; o.data.polygons.foreach_set('use_smooth',[True]*len(o.data.polygons)); w=o.modifiers.new('w','WEIGHTED_NORMAL')
    o.data.materials.append(m); o.parent=parent; o.location=loc; o.rotation_euler=rot; return o
def cyl(loc,r,h,m,parent=None,rot=(0,0,0),r2=None,bev=.03):
    bpy.ops.mesh.primitive_cone_add(vertices=64,radius1=r,radius2=r if r2 is None else r2,depth=h); o=bpy.context.object
    b=o.modifiers.new('b','BEVEL'); b.width=min(bev,h*.4); b.segments=4; b.limit_method='ANGLE'; o.data.polygons.foreach_set('use_smooth',[True]*len(o.data.polygons)); o.modifiers.new('w','WEIGHTED_NORMAL')
    o.data.materials.append(m); o.parent=parent; o.location=loc; o.rotation_euler=rot; return o
def tube(pts,rad,m,parent=None,cols=None,n=140):
    c=bpy.data.curves.new('t','CURVE'); c.dimensions='3D'; s=c.splines.new('NURBS'); s.points.add(len(pts)-1); s.use_endpoint_u=True; s.order_u=4
    for p,q in zip(s.points,pts): p.co=(*q,1)
    # sample it into our own mesh so each ring gets a colour
    from mathutils.geometry import interpolate_bezier
    P=[Vector(p) for p in pts]
    def cr(t):
        t*=len(P)-1; i=min(int(t),len(P)-2); t-=i; p0=P[max(i-1,0)];p1=P[i];p2=P[i+1];p3=P[min(i+2,len(P)-1)]
        return .5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3)
    vs=[];fs=[];cc=[];k=28
    up=Vector((1,0,0))
    for j in range(n+1):
        t=j/n; x=cr(t); d=(cr(min(1,t+.01))-cr(max(0,t-.01))).normalized(); a1=d.cross(up).normalized(); a2=d.cross(a1); r=rad(t)
        for i in range(k): u=2*math.pi*i/k; vs.append(x+(a1*math.cos(u)+a2*math.sin(u))*r); cc.append(cols(t) if cols else (1,1,1,1))
    for j in range(n):
        for i in range(k): fs.append((j*k+i,j*k+(i+1)%k,(j+1)*k+(i+1)%k,(j+1)*k+i))
    me=bpy.data.meshes.new('tube'); me.from_pydata(vs,[],fs); me.update(); me.polygons.foreach_set('use_smooth',[True]*len(fs))
    ca=me.color_attributes.new('Col','FLOAT_COLOR','POINT')
    for i,q in enumerate(cc): ca.data[i].color=q
    o=bpy.data.objects.new('tube',me); S.collection.objects.link(o); o.data.materials.append(m); o.parent=parent; return o
FUR,DARK,LIGHT=hx(PAL['fur']),hx(PAL['dark']),hx(PAL['light'])
def mix(a,b,t): t=max(0,min(1,t)); return tuple(x+(y-x)*t for x,y in zip(a,b))
def sm(e0,e1,x): t=max(0,min(1,(x-e0)/(e1-e0))); return t*t*(3-2*t)
def fuzz(o,n,ln):
    return
    p=o.modifiers.new('h','PARTICLE_SYSTEM').particle_system.settings; p.type='HAIR'; p.count=n; p.hair_length=ln; p.hair_step=3; p.brownian_factor=.03; p.root_radius=.35; p.tip_radius=.05; p.radius_scale=.012; p.child_type='SIMPLE'; p.rendered_child_count=12; p.child_length=.8; p.roughness_1=.03; p.roughness_endpoint=.05
def raccoon(loc,yaw,scarf,lean=0,pose='carry',scale=1,mood='happy'):
    R=bpy.data.objects.new('R',None); S.collection.objects.link(R); R.location=loc; R.rotation_euler=(lean,0,yaw); R.scale=(scale,)*3   # faces -Y
    fm=mat('fur',.6,vc=True); edge=.05 if STYLE!='ink' else .012
    def bodyf(u,v): 
        z=math.cos(v); r=math.sin(v)*(1+.20*(-z)); return (r*math.cos(u)*.42,r*math.sin(u)*.38,z*.46)
    def bodyc(u,v,p): d=math.hypot(p[0]/.27,(p[2]+.06)/.36); return mix(LIGHT,FUR,sm(1-edge*2,1+edge*2,d)) if p[1]<0 else FUR
    b=lathe('body',bodyf,bodyc,fm,160,110,R,(0,0,.62)); fuzz(b,5000,.05)
    H=bpy.data.objects.new('H',None); S.collection.objects.link(H); H.parent=R; H.location=(0,-.06,1.30); H.rotation_euler=(.05,.10 if pose=='carry' else -.12,0)
    def headf(u,v):
        z=math.cos(v); s=math.sin(v); x=s*math.cos(u); y=s*math.sin(u); cheek=math.exp(-((z+.22)/.34)**2)*abs(x)**3*.20
        return (x*.56*(1+cheek),y*.46,z*.43)
    def headc(u,v,p):
        x,y,z=abs(p[0]),p[1],p[2]
        if y>.05: return FUR
        cx,cz=.235,.0; ang=-.22 if mood=='angry' else .52; dx,dz=x-cx,z-cz; rx=dx*math.cos(ang)+dz*-math.sin(ang)*-1*-1; rz=dx*math.sin(ang)+dz*math.cos(ang)
        m=math.hypot(rx/.235,rz/.150)                                     # dark mask
        brow=math.hypot(rx/.31,(rz-.03)/.225)                            # white rim round it
        c=mix(LIGHT,FUR,sm(1-edge,1+edge,brow)); c=mix(DARK,c,sm(1-edge,1+edge,m))
        nose=x/.052; 
        if z>-.05: c=mix(DARK,c,sm(1-edge*4,1+edge*4,nose+max(0,(z-.06))*(6 if mood=='angry' else 9)))
        low=math.hypot(x/.24,(z+.20)/.16); c=mix(LIGHT,c,sm(1-edge*2,1+edge*2,low)); return c
    h=lathe('head',headf,headc,fm,300,220,H); fuzz(h,6000,.045)
    mz=ball((0,-.42,-.125),(.165,.145,.115),mat('light',.6),H); fuzz(mz,900,.02)
    ball((0,-.555,-.065),(.062,.045,.045),mat('17131f',.15),H)
    if mood=='happy': tube([(-.085,-.535,-.165),(-.04,-.565,-.19),(0,-.57,-.172),(.04,-.565,-.19),(.085,-.535,-.165)],lambda t:.0095,mat('dark',.5,key='m'),H)
    else: ball((0,-.535,-.185),(.05,.03,.042),mat('7c2338',.5),H)
    for s in (-1,1):
        ball((.200*s,-.385,.015),(.098,.060,.112),mat('ffffff',.08),H,(0,0,.35*s)); ball((.190*s,-.432,.012),(.062,.030,.076),mat('1a1020',.05),H,(0,0,.35*s))
        ball((.168*s-.0,-.462,.045),(.021,.012,.024),mat('ffffff',.1,emit=1.5),H)
        e=ball((.355*s,.03,.345),(.155,.075,.175),mat('dark',.7),H,(0,.45*s,0)); fuzz(e,900,.03); ball((.345*s,-.035,.335),(.095,.045,.115),mat('d99aa5' if STYLE!='neon' else 'ff4fa3',.7),H,(0,.45*s,0))
    # scarf
    bpy.ops.mesh.primitive_torus_add(major_radius=.30,minor_radius=.085,major_segments=80,minor_segments=28); t=bpy.context.object; t.data.polygons.foreach_set('use_smooth',[True]*len(t.data.polygons)); t.parent=R; t.location=(0,-.02,.98); t.scale=(1,.95,.9); t.data.materials.append(mat(scarf,.65))
    for k,(dx,rz) in enumerate(((.20,.5),(.31,.85))): box((dx+.02,.33,.92-.05*k),(.13,.42,.045),mat(scarf,.65),R,(.35+.2*k,0,-rz),.02)
    # legs, arms
    def limb(p,r,m,q=None): tube(p,r,m,R)
    dm=mat('dark',.6)
    L=((-1,-.10,.02),(1,.16,.10)) if pose!='stand' else ((-1,0,0),(1,0,0))
    for s,dy,dz in L: ball((.20*s,-.03+dy*1.2,.10+dz),(.135,.20,.095),dm,R,(dz*4,0,0)); ball((.19*s,dy*.6,.26+dz*.5),(.14,.15,.16),mat('fur',.6),R)
    if pose=='carry': A=[[(.33*s,-.05,.80),(.50*s,-.24,.66),(.33*s,-.50,.56)] for s in (-1,1)]
    elif pose=='throw': A=[[(-.33,-.02,.82),(-.60,.02,1.02),(-.70,-.05,1.36)],[(.33,-.05,.80),(.55,-.22,.72),(.62,-.40,.80)]]
    else: A=[[(.33*s,-.05,.80),(.46*s,-.10,.62),(.44*s,-.18,.48)] for s in (-1,1)]
    for p in A: tube(p,lambda t:.085-.012*t,mat('fur',.6),R,None,40); ball(p[-1],(.095,.095,.095),dm,R)
    # ringed tail
    tl=tube([(0,.30,.42),(.05,.62,.40),(.16,.92,.62),(.22,1.02,.98),(.12,.96,1.28)],lambda t:.012+.185*max(0,math.sin((t*.93+.07)*math.pi))**.5,fm,R,lambda t:DARK if (t*4.6)%1>.52 else FUR); fuzz(tl,2500,.05)
    return R
def cake(loc,parent=None,s=1):
    E=bpy.data.objects.new('c',None); S.collection.objects.link(E); E.parent=parent; E.location=loc; E.scale=(s,)*3
    cyl((0,0,.02),.40,.035,mat('light',.25),E); cyl((0,0,.17),.31,.26,mat('f7a8b8',.45),E,bev=.05); cyl((0,0,.315),.325,.07,mat('fff3e6',.4),E,bev=.03)
    for i in range(9): u=i*math.tau/9; ball((.30*math.cos(u),.30*math.sin(u),.27-.03*(i%3)),(.055,.055,.085),mat('fff3e6',.4),E)
    for i in range(6): u=i*math.tau/6; ball((.21*math.cos(u),.21*math.sin(u),.385),(.05,.05,.05),mat('d62839',.12),E)
    ball((0,0,.40),(.075,.075,.075),mat('d62839',.12),E)
def vase(loc,parent=None,s=1,c='2f6fde'):
    def f(u,v):
        t=v/math.pi; pr=[(0,.0),(.04,.16),(.3,.27),(.55,.25),(.78,.115),(.88,.11),(1,.175)]
        for (a0,r0),(a1,r1) in zip(pr,pr[1:]):
            if t<=a1: q=(t-a0)/(a1-a0); q=q*q*(3-2*q); r=r0+(r1-r0)*q; break
        return (r*math.cos(u),r*math.sin(u),t*.72)
    W=hx(PAL['light']); B=hx(c)
    o=lathe('vase',f,lambda u,v,p:W if .27<p[2]<.33 or .10<p[2]<.13 or (.16<p[2]<.245 and math.sin(u*9+p[2]*40)>.35) else B,mat('2f6fde',.12,vc=True,key='v'),200,160,parent,loc,(0,0,0),(s,)*3); o.data.flip_normals(); return o
def plant(loc,s=1):
    cyl((loc[0],loc[1],loc[2]+.22*s),.20*s,.44*s,mat('trim',.5),r2=.27*s)
    for i in range(11):
        u=i*2.399; r=.28+.14*(i%3); ball((loc[0]+r*s*math.cos(u)*.7,loc[1]+r*s*math.sin(u)*.7,loc[2]+(.72+.11*(i%4))*s),(.13*s,.05*s,.34*s),mat('leaf',.5),None,(math.sin(u)*-.6,math.cos(u)*.6,u))
# ---------- room
for i in range(-8,9):
    box((i*.62,0,-.06),(.60,9,.12),mat('floor' if i%2 else 'floor2',.35 if STYLE!='neon' else .15),bev=.018)
wm=mat('wall',.8)
box((-3.45,3.0,1.9),(3.9,.2,4.2),wm); box((2.95,3.0,1.9),(4.6,.2,4.2),wm); box((-.43,3.0,.55),(2.2,.2,1.5),wm); box((-.43,3.0,3.6),(2.2,.2,.9),wm)
box((0,2.87,.14),(10.5,.12,.28),mat('trim',.5))
N=box((-.43,3.6,2.2),(6,.05,5),mat('night',1,emit=.7 if STYLE!='neon' else .4),bev=.001)
ball((-.02,3.5,2.62),(.36,.03,.36),mat('fff4cf',1,emit=6 if STYLE!='neon' else 3))
for i in range(14): ball((-1.4+random.random()*2,3.52,1.4+random.random()*1.8),(.014,.01,.014),mat('ffffff',1,emit=5))
tm=mat('trim',.45)
for x in (-1.50,.64,-.43): box((x,2.9,2.22),(.12 if x!=-.43 else .07,.2,1.95),tm)
for z in (1.27,3.17,2.22): box((-.43,2.9,z),(2.26,.2,.12 if z!=2.22 else .07),tm)
box((-.43,2.78,1.24),(2.5,.36,.08),tm)
# sofa
sm_=mat('sofa',.75); sx=2.55
for l_,s_ in (((sx,2.10,.42),(2.3,1.0,.42)),((sx,2.52,.88),(2.3,.36,1.0)),((sx-1.12,2.08,.62),(.34,1.08,.72)),((sx+1.12,2.08,.62),(.34,1.08,.72)),((sx-.48,1.98,.70),(.92,.88,.24)),((sx+.48,1.98,.70),(.92,.88,.24))): box(l_,s_,sm_,bev=.13)
box((sx-.5,2.2,1.02),(.56,.20,.50),mat('rug',.8),rot=(-.3,.25,.1),bev=.12)
# side table + lamp + picture + cabinet
cyl((1.05,2.35,.62),.36,.07,mat('wood',.4)); cyl((1.05,2.35,.3),.05,.6,mat('wood',.4)); cyl((1.05,2.35,.03),.22,.05,mat('wood',.4))
cyl((1.05,2.35,.80),.10,.28,mat('trim',.3),r2=.05); LS=cyl((1.05,2.35,1.16),.31,.40,mat('ffc873' if STYLE!='neon' else 'ff3fa0',.8,emit=3.2 if STYLE!='ink' else 1),r2=.19)
box((-3.25,2.45,.55),(2.0,.72,1.1),mat('wood',.45),bev=.07)
for x in (-3.72,-2.78): box((x,2.07,.55),(.84,.05,.84),mat('floor2' if STYLE!='neon' else 'trim',.45),bev=.03); ball((x+(.30 if x<-3.2 else -.30),2.02,.58),(.05,.05,.05),mat('f2c14e',.25,metal=0 if STYLE in('ink','felt') else 1))
vase((-3.75,2.4,1.10),s=1.05,c='1f9e8a'); box((-2.85,2.45,1.42),(.95,.12,.60),mat('1b1b2a',.2),bev=.05); box((-2.85,2.375,1.42),(.84,.02,.50),mat('7fd8ff',.3,emit=.55),bev=.01)
box((-2.95,2.88,2.65),(1.1,.08,.8),mat('f2c14e',.4)); box((-2.95,2.83,2.65),(.92,.05,.62),mat('leaf',.7)); ball((-2.95,2.80,2.56),(.20,.02,.20),mat('trim',.6))
plant((-4.25,1.2,0),1.15); cyl((-.1,-.05,.012),2.05,.024,mat('rug',.9)); cyl((-.1,-.05,.02),1.72,.024,mat('trim',.9)); cyl((-.1,-.05,.028),1.60,.024,mat('rug',.9))
# ---------- actors
hero=raccoon((-.75,-.55,.06),.42,'2f8fe8',lean=.06)
cake((0,-.60,.56),hero,.80)
rival=raccoon((1.75,.55,.04),-.42,'e63946',pose='throw',lean=.08,mood='angry')
tom=mat('e02f2f',.15); ball((.62,-.05,1.62),(.17,.17,.15),tom,None,(.3,.3,0)); 
for i in range(5): u=i*math.tau/5; ball((.62+.07*math.cos(u)+.03,-.05+.07*math.sin(u),1.765),(.065,.028,.018),mat('3f9b4b',.5),None,(0,.2,u))
third=raccoon((-2.65,.95,0),.95,'58b368',pose='stand',scale=.92)
# loot on the floor
g=mat('f7c331',.22,metal=1 if STYLE in('toy','neon') else 0)
for i in range(20): u=i*math.tau/20; ball((1.0+.24*math.cos(u),-1.42+.17*math.sin(u),.075),(.040,.040,.040),mat('f4f1ff',.12))
ball((1.0,-1.63,.085),(.085,.06,.085),mat('27c4e8' if STYLE!='neon' else '39f3ff',.05))
for x,y,z in ((-1.95,-1.25,.045),(-1.62,-1.42,.045),(-1.80,-1.30,.125)):
    cyl((x,y,z),.16,.07,mat('c98a4b',.7),rot=(0,.0 if z<.1 else .12,0)); [ball((x+.09*math.cos(k*2.1),y+.09*math.sin(k*2.1),z+.037),(.026,.026,.018),mat('4a2c1d',.5)) for k in range(4)]
# banana peel
for k in range(4): 
    u=k*math.pi/2+.4; d=Vector((math.cos(u),math.sin(u),0)); c=Vector((2.55,-1.05,0))
    tube([c+Vector((0,0,.20)),c+d*.14+Vector((0,0,.19)),c+d*.30+Vector((0,0,.07)),c+d*.44+Vector((0,0,.03))],lambda t:.058*(1-.55*t),mat('ffd93b',.5),None,None,30)
cyl((2.55,-1.05,.25),.038,.12,mat('8a6a1f',.6))
# ---------- light
def area(loc,target,size,power,col):
    l=bpy.data.lights.new('a','AREA'); l.size=size; l.energy=power; l.color=col; o=bpy.data.objects.new('a',l); S.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
def point(loc,power,col,r=.15):
    l=bpy.data.lights.new('p','POINT'); l.energy=power; l.color=col; l.shadow_soft_size=r; o=bpy.data.objects.new('p',l); S.collection.objects.link(o); o.location=loc
W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; bg=W.node_tree.nodes['Background']
if STYLE=='toy':
    bg.inputs[0].default_value=(.09,.14,.42,1); bg.inputs[1].default_value=.42
    area((-3.6,-4.2,5.2),(-.3,0,.6),1.8,250,(1,.76,.50)); area((4.2,-1.0,4.2),(.3,.2,.8),2.0,250,(.36,.52,1)); point((1.05,2.02,1.55),150,(1,.56,.22),.22); area((-.4,2.6,3.4),(0,-.6,.6),1.6,210,(.50,.66,1))
elif STYLE=='felt':
    bg.inputs[0].default_value=(.75,.68,.60,1); bg.inputs[1].default_value=.42
    area((-3.5,-4,5.5),(0,0,.6),4.5,430,(1,.90,.76)); area((4,-2.5,3.5),(0,0,.8),4,120,(.80,.88,1)); point((1.05,2.05,1.5),45,(1,.68,.36),.3)
elif STYLE=='neon':
    bg.inputs[0].default_value=(.06,.03,.22,1); bg.inputs[1].default_value=.55
    area((-4.4,-1.2,2.8),(-.3,0,.9),1.6,330,(.05,.75,1)); area((4.4,-.6,2.6),(.3,.1,.9),1.6,360,(1,.06,.52)); area((0,-4.8,4.2),(0,0,.8),2.5,115,(.72,.60,1)); point((1.05,2.05,1.5),70,(1,.12,.55),.2); area((0,2.6,3.6),(0,-.5,.8),1.5,150,(.45,.35,1))
else: bg.inputs[0].default_value=(1,1,1,1)
# ink: painted contact shadows, since that look has no real light
if STYLE=='ink':
    for x,y,sx_,sy_ in ((-.62,-.42,.62,.36),(1.88,.68,.62,.36),(-2.5,1.05,.55,.32),(1.0,-1.45,.32,.24),(2.55,-1.05,.5,.36),(-1.78,-1.33,.42,.26)): SH=cyl((x,y,.055),1,.002,mat('8f5a4a',1,emit=1),bev=0); SH.scale=(sx_*.85,sy_*.85,1); SH.name='nol'; bpy.context.view_layer.update()
# ---------- camera
c=bpy.data.cameras.new('c'); c.lens=43; co=bpy.data.objects.new('c',c); S.collection.objects.link(co); co.location=(.35,-7.6,3.35); co.rotation_euler=(Vector((-.08,.15,.98))-co.location).to_track_quat('-Z','Y').to_euler(); S.camera=co
GAME=len(a)>4 and a[4]=='game'
if GAME: c.lens=36; co.location=(.1,-6.3,7.6); co.rotation_euler=(Vector((0,.05,.35))-co.location).to_track_quat('-Z','Y').to_euler()
c.dof.use_dof=not GAME and STYLE in('toy','felt','neon'); c.dof.focus_distance=(Vector((-.75,-.8,1.2))-co.location).length; c.dof.aperture_fstop=1.3
S.render.engine='CYCLES'; S.cycles.samples=SPP; S.cycles.use_denoising=True; S.cycles.max_bounces=6; S.cycles.transparent_max_bounces=24; S.cycles.use_adaptive_sampling=True
try: S.cycles.denoiser='OPENIMAGEDENOISE'
except Exception as e: print('NO OIDN',e); S.cycles.use_denoising=False
S.render.resolution_x=1600; S.render.resolution_y=1000; S.render.resolution_percentage=PCT
S.view_settings.view_transform='Standard' if STYLE=='ink' else 'AgX'
if STYLE!='ink': S.view_settings.look='AgX - Medium High Contrast' if STYLE!='felt' else 'AgX - High Contrast'
if STYLE!='ink': S.view_settings.exposure=.35 if STYLE!='felt' else -.05
if STYLE=='ink':
    om=bpy.data.materials.new('outline'); om.use_nodes=True; n=om.node_tree.nodes; l=om.node_tree.links; n.clear()
    g_=n.new('ShaderNodeNewGeometry'); e1=n.new('ShaderNodeEmission'); e1.inputs[0].default_value=hx('2a1836'); tr=n.new('ShaderNodeBsdfTransparent'); mx=n.new('ShaderNodeMixShader'); ou=n.new('ShaderNodeOutputMaterial')
    l.new(g_.outputs['Backfacing'],mx.inputs[0]); l.new(tr.outputs[0],mx.inputs[2]); l.new(e1.outputs[0],mx.inputs[1]); l.new(mx.outputs[0],ou.inputs[0])
    for o in list(S.objects):
        if o.type!='MESH' or max(o.dimensions)<.16 or o.name.startswith('nol'): continue
        o.data.materials.append(om); q=o.modifiers.new('ol','SOLIDIFY'); sc=o.matrix_world.to_scale(); q.thickness=.021/max(.05,(abs(o.scale.x*o.scale.y*o.scale.z))**(1/3)); q.offset=1; q.use_flip_normals=True; q.use_rim=False; q.material_offset=len(o.data.materials)-1
S.render.filepath=OUT; bpy.ops.render.render(write_still=True); print('DONE',STYLE)
