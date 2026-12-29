# Renders the game's own outfit physics in the Moonlit style.
#   dotnet run -c Release --project tools/OutfitDemo -- outfits.json
#   python outfits.py -- toy OUTDIR PERCENT SAMPLES outfits.json FIRST LAST   (Python 3.11 with bpy 4.2)
import sys, os, json, math
here=os.path.dirname(os.path.abspath(__file__)); src=open(os.path.join(here,'scene.py')).read()
def cut(a,b): i=src.index(a) if a else 0; j=src.index(b) if b else len(src); return src[i:j]
LEGS={}
head=cut('','# ---------- room').replace("for s,dy,dz in L: ball((.20*s,-.03+dy*1.2,.10+dz),(.135,.20,.095),dm,R,(dz*4,0,0)); ball((.19*s,dy*.6,.26+dz*.5),(.14,.15,.16),mat('fur',.6),R)",
 "LEGS[R.name]=[(s,ball((.20*s,-.03,.10),(.135,.20,.095),dm,R),ball((.19*s,0,.26),(.14,.15,.16),mat('fur',.6),R)) for s in (-1,1)]")
assert 'LEGS[R.name]' in head
i=head.index("    # scarf\n"); j=head.index("    # legs, arms\n"); head=head[:i]+head[j:]
exec(compile(head,'scene','exec'))
exec(compile(cut('# ---------- room','# ---------- actors'),'room','exec'))
B=lambda p:Vector((-p[0],-p[2],p[1]))   # game axes to Blender axes
data=json.load(open(a[4])); FIRST,LAST=int(a[5]),int(a[6])
gold=mat('f7c331',.2,metal=1); red=mat('d62839',.55)
def at(x,y,z): return tuple(B((x,y,z)))
def ring(R_,z,rx,ry,h,m,y=-.02): o=cyl((0,y,z),1,h,m,R_,bev=.02); o.scale=(rx,ry,1); return o
def torus(R_,z,maj,mnr,m,sc=(1,.95,.9)):
    bpy.ops.mesh.primitive_torus_add(major_radius=maj,minor_radius=mnr,major_segments=80,minor_segments=24); t=bpy.context.object; t.data.polygons.foreach_set('use_smooth',[True]*len(t.data.polygons)); t.parent=R_; t.location=(0,-.02,z); t.scale=sc; t.data.materials.append(m); return t
SPINS=[]
def solid(R_,id):
    if id=='nightcap': torus(R_,1.66,.31,.085,mat('light',.8),(1,.96,.95))
    if id=='wizard': ring(R_,1.665,.56,.54,.035,mat('5b3fc4',.7)); ring(R_,1.74,.315,.315,.09,gold)
    if id=='propeller':
        ball((0,-.02,1.64),(.37,.35,.22),mat('ffd34d',.4),R_); ring(R_,1.60,.40,.385,.05,red); b=box((0,-.33,1.60),(.42,.34,.035),red,R_,(.18,0,0),.015)
        cyl((0,-.02,1.89),.022,.12,mat('dark',.4),R_); p=bpy.data.objects.new('prop',None); S.collection.objects.link(p); p.parent=R_; p.location=(0,-.02,1.95); SPINS.append(p)
        for s in (-1,1): ball((.17*s,0,0),(.17,.05,.014),mat('e63946' if s>0 else '2f8fe8',.35),p,(.25*s,0,0))
        ball((0,0,.01),(.035,.035,.035),gold,p)
    if id=='chain': torus(R_,.95,.335,.032,gold)
    if id=='scarf': torus(R_,.98,.31,.095,mat('e63946',.8))
    if id=='cape': torus(R_,.985,.315,.05,mat('d62839',.6)); ball((0,-.36,.95),(.06,.04,.06),gold,R_)
def spline(P,t):
    t*=len(P)-1; i=min(int(t),len(P)-2); t-=i; p0,p1,p2,p3=P[max(i-1,0)],P[i],P[i+1],P[min(i+2,len(P)-1)]
    return .5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3)
class Part:
    def __init__(s,d,id):
        s.d=d; s.cloth=d['columns']>0; col=d['color']; m=gold if col=='f7c331' else mat(col,.65 if col!='f3f0ea' else .5); me=bpy.data.meshes.new('soft'); s.o=bpy.data.objects.new('soft',me); S.collection.objects.link(s.o); me.materials.append(m); s.end=None
        if s.cloth:
            C=d['columns']; N=len(d['radius']); s.f=[(i-C-1,i-C,i,i-1) for i in range(C,N) if i%C]; w=s.o.modifiers.new('s','SUBSURF'); w.levels=w.render_levels=2; q=s.o.modifiers.new('t','SOLIDIFY'); q.thickness=.03
        if d['endRadius']>0:
            e=d['endRadius']; metal=d['end'] in('f7c331','b9c2cf'); em=mat(d['end'],.12 if d['end']=='ff5d73' else .22 if metal else .8,metal=1 if metal else 0)
            if id=='cans': s.end=cyl((0,0,0),e*.85,e*2.1,em,bev=.02)
            elif id=='chain': s.end=cyl((0,0,0),e*1.1,.05,em,bev=.018)
            else: s.end=ball((0,0,0),(e,e,e*(1.16 if d['end']=='ff5d73' else 1)),em)
            s.end.rotation_mode='QUATERNION'
        s.id=id
    def set(s,pts):
        P=[B(p) for p in pts]; me=s.o.data; m=me.materials[0]; me.clear_geometry()
        if s.cloth: me.from_pydata(P,[],s.f)
        else:
            n=(len(P)-1)*5; k=20; vs=[]; fs=[]; r=s.d['radius']; a1=None
            for j in range(n+1):
                t=j/n; x=spline(P,t); d=(spline(P,min(1,t+.02))-spline(P,max(0,t-.02))).normalized(); a1=(d.orthogonal() if a1 is None else a1-d*a1.dot(d)).normalized(); a2=d.cross(a1); u=t*(len(r)-1); i=min(int(u),len(r)-2); w=r[i]+(r[i+1]-r[i])*(u-i)
                if s.id in('chain',): w*=1+.35*math.cos(j*math.pi)
                flat=.42 if s.id=='scarf' else 1
                for q in range(k): an=2*math.pi*q/k; vs.append(x+a1*math.cos(an)*w*flat+a2*math.sin(an)*w*(1.25 if flat<1 else 1))
            for j in range(n):
                for q in range(k): fs.append((j*k+q,j*k+(q+1)%k,(j+1)*k+(q+1)%k,(j+1)*k+q))
            fs.append(tuple(range(k))[::-1]); fs.append(tuple(n*k+q for q in range(k))); me.from_pydata(vs,[],fs)
        if not me.materials: me.materials.append(m)
        me.update(); me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
        if s.end:
            d=(P[-1]-P[-2]).normalized(); e=s.d['endRadius']; s.end.location=P[-1]+d*(e*.8 if s.id in('balloon','cans','chain') else 0); s.end.rotation_quaternion=d.to_track_quat('Y' if s.id=='chain' else 'Z','X')
racs=[]
for k,A_ in enumerate(data['actors']):
    R=raccoon((0,0,0),0,None,pose='stand',mood=['happy','happy','angry'][k]); [solid(R,i) for i in A_['ids']]
    import itertools
    owners=[i for i in A_['ids'] for _ in range({'scarf':2,'cans':2,'propeller':0}.get(i,1))]; assert len(owners)==len(A_['parts']),(owners,len(A_['parts']))
    racs.append((R,[Part(d,o) for d,o in zip(A_['parts'],owners)],A_['frames']))
exec(compile(cut('# ---------- light','# ink: painted'),'light','exec'))
exec(compile(cut('# ---------- camera',"S.render.filepath=OUT"),'camera','exec'))
c.dof.use_dof=False; c.lens=38; co.location=(0,-7.4,3.0); co.rotation_euler=(Vector((0,0,1.12))-co.location).to_track_quat('-Z','Y').to_euler()
S.render.use_persistent_data=True; os.makedirs(OUT,exist_ok=True)
for f in range(FIRST,LAST):
    for k,(R,parts,fr) in enumerate(racs):
        F=fr[f]; R.location=B(F['pos']); R.rotation_euler=(.10*min(1,F['speed']/3),0,-F['yaw']); amp=min(1,F['speed']/1.5); ph=f/72*2*math.pi*8
        for s,foot,knee in LEGS[R.name]:
            w=math.sin(ph+(0 if s>0 else math.pi))*amp; l=max(0,math.cos(ph+(0 if s>0 else math.pi)))*amp
            foot.location=(.20*s,-.03-.20*w,.10+.13*l); foot.rotation_euler=(.5*w,0,0); knee.location=(.19*s,-.10*w,.26+.06*l)
        for p,pts in zip(parts,F['points']): p.set(pts)
    for p in SPINS: p.rotation_euler=(0,0,f*1.9)
    S.render.filepath=os.path.join(OUT,f'f{f:03d}.png'); bpy.ops.render.render(write_still=True)
print('DONE')
