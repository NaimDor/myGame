# Three four-legged designs galloping on a loop. Run through raccoons.py.
N=14; os.makedirs(OUT,exist_ok=True); CAST=['biscuit','scamper','rocket']; planks=[]
for i in range(-14,15): planks.append(box((i*.62,0,-.06),(.60,9,.12),mat('floor' if i%2 else 'floor2',.35),bev=.018))
box((0,3.4,2.2),(16,.2,4.6),mat('wall',.85)); box((0,3.27,.14),(16,.12,.28),mat('trim',.5))
def area(loc,target,size,power,col):
    l=bpy.data.lights.new('a','AREA'); l.size=size; l.energy=power; l.color=col; o=bpy.data.objects.new('a',l); S.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
area((-3.6,-4.4,5.0),(-.2,0,.5),2.2,430,(1,.80,.56)); area((4.4,-2.0,4.0),(.6,0,.6),2.2,290,(.38,.55,1)); area((0,2.8,3.8),(0,0,.6),2,200,(.55,.70,1))
W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; bg=W.node_tree.nodes['Background']; bg.inputs[0].default_value=(.10,.15,.42,1); bg.inputs[1].default_value=.55
c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); S.collection.objects.link(co); S.camera=co; c.lens=35; co.location=(0,-7.2,2.5); co.rotation_euler=(Vector((0,0,.62))-co.location).to_track_quat('-Z','Y').to_euler()
S.render.engine='CYCLES'; S.cycles.samples=SPP; S.cycles.use_denoising=True; S.cycles.denoiser='OPENIMAGEDENOISE'; S.cycles.max_bounces=5; S.render.resolution_x,S.render.resolution_y,S.render.resolution_percentage=1600,760,PCT
S.view_settings.view_transform='AgX'; S.view_settings.look='AgX - Medium High Contrast'; S.view_settings.exposure=.4
base=set(S.objects); xs=[p.location.x for p in planks]; only=[int(x) for x in a[6].split(',')] if len(a)>6 else range(N)
for f in only:
    for o in [o for o in S.objects if o not in base]: bpy.data.objects.remove(o,do_unlink=True)
    for p,x in zip(planks,xs): p.location.x=x+1.24*f/N          # two planks a stride, so it loops
    for k,n in enumerate(CAST):
        NAME=n; d=dict(BASE); d.update(D[n]); R=bpy.data.objects.new('R',None); S.collection.objects.link(R); R.location=((k-1)*2.12+.10,[.1,-.35,.1][k],0); R.rotation_euler=(0,0,-.86); build_quad(d,R,(2*math.pi*f/N+k*1.9)%(2*math.pi)+1e-6)
    S.render.filepath=os.path.join(OUT,f'g{f:03d}.png'); bpy.ops.render.render(write_still=True)
print('DONE run')
