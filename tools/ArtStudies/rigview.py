# Draws the game's own models in poses written by tools/RigPreview, to check them without Unity.
#   python rigview.py MODELDIR OUT.png PERCENT SAMPLES "DESIGN:POSES.txt:frame,frame..." ...   one picture per entry and frame, in a row
import sys,struct,math,os
import numpy as np,bpy
from mathutils import Vector
DIR,OUT,PCT,SPP=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]); COLS=int(os.environ.get('COLS',6)); YAW=float(os.environ.get('YAW',-55)); TILT=float(os.environ.get('TILT',12))
bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene
def load(who):
    b=open(f'{DIR}/{who}.bytes','rb').read(); nv,nt,nb,nj,nn=struct.unpack('<5i',b[4:24]); o=24+nn*4+nj*12; g=lambda n,t,w:np.frombuffer(b,t,n*w,o).reshape(n,w)
    V=g(nv,'<f4',3); o+=nv*12; N=g(nv,'<f4',3); o+=nv*12; U=g(nv,'<f4',2); o+=nv*8; I=g(nv,'u1',4); o+=nv*4; W=g(nv,'<f4',4); o+=nv*16; T=g(nt,'<u2',3); return V,N,U,I,W,T
def rot(q): x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
G=np.array([[-1,0,0],[0,0,1],[0,-1,0]],float)      # art to game space
def pose(m,bind,fr):
    V,N,U,I,W,T=m; V=V@G.T; N=N@G.T; P=np.zeros_like(V); Q=np.zeros_like(N)
    for i in range(35):
        b=bind[i*7:i*7+7]; c=fr[8+i*10:18+i*10]; A=rot(c[3:7])@np.diag(c[7:10])@rot(b[3:7]).T; w=(W*(I==i)).sum(1)[:,None]; P+=w*((V-b[:3])@A.T+c[:3]); Q+=w*(N@A.T)
    P=P*fr[:3]; y=fr[3]; R=np.array([[math.cos(y),0,math.sin(y)],[0,1,0],[-math.sin(y),0,math.cos(y)]]); P=P@R.T; Q=Q@R.T; return P@G,Q@G      # back to art space (G is its own way back)
mats={}
def material(who):
    if who in mats: return mats[who]
    m=bpy.data.materials.new(who); m.use_nodes=True; n=m.node_tree.nodes; b=n['Principled BSDF']; t=n.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(f'{os.path.abspath(DIR)}/{who}.png'); t.image.alpha_mode='CHANNEL_PACKED'; m.node_tree.links.new(t.outputs[0],b.inputs['Base Color']); r=n.new('ShaderNodeMapRange'); r.inputs[3].default_value=.6; r.inputs[4].default_value=.08; m.node_tree.links.new(t.outputs[1],r.inputs[0]); m.node_tree.links.new(r.outputs[0],b.inputs['Roughness']); mats[who]=m; return m
x=0; n=0; GAP=1.9; todo=[]
for e in sys.argv[5:]:
    who,f,fr=e.split(':'); L=[np.array(l.split(),float) for l in open(f)]; todo+=[(who,L[0],L[1+int(k)]) for k in fr.split(',')]
rows=(len(todo)+COLS-1)//COLS
for k,(who,bind,fr) in enumerate(todo):
    m=load(who); P,Q=pose(m,bind,fr); y=math.radians(YAW); R=np.array([[math.cos(y),-math.sin(y),0],[math.sin(y),math.cos(y),0],[0,0,1]]); P=P@R.T; Q=Q@R.T; off=np.array([(k%COLS-(min(COLS,len(todo))-1)/2)*GAP,0,-(k//COLS)*1.75]); me=bpy.data.meshes.new('m'); me.from_pydata((P+off).tolist(),[],m[5].tolist()); uv=me.uv_layers.new(); uv.data.foreach_set('uv',m[2][m[5].ravel()].ravel()); me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.update()
    me.normals_split_custom_set_from_vertices((Q/np.maximum(np.linalg.norm(Q,axis=1,keepdims=True),1e-9)).tolist()); o=bpy.data.objects.new('o',me); S.collection.objects.link(o); me.materials.append(material(who))
    fl=bpy.data.meshes.new('f'); c=off; fl.from_pydata([(c[0]-GAP/2+.03,-.7,c[2]),(c[0]+GAP/2-.03,-.7,c[2]),(c[0]+GAP/2-.03,.9,c[2]),(c[0]-GAP/2+.03,.9,c[2])],[],[(0,1,2,3)]); fo=bpy.data.objects.new('f',fl); S.collection.objects.link(fo); fm=mats.get('_') or bpy.data.materials.new('_'); mats['_']=fm; fm.use_nodes=True; fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.35,.20,.12,1); fl.materials.append(fm)
def sun(rx,rz,e,c): l=bpy.data.lights.new('s','SUN'); l.energy=e; l.color=c; l.angle=.2; o=bpy.data.objects.new('s',l); o.rotation_euler=(rx,0,rz); S.collection.objects.link(o)
sun(.75,-.6,3.2,(1,.92,.82)); sun(1.0,2.2,1.4,(.55,.7,1)); W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; W.node_tree.nodes['Background'].inputs[0].default_value=(.16,.22,.42,1); W.node_tree.nodes['Background'].inputs[1].default_value=1.
c=bpy.data.cameras.new('c'); c.type='ORTHO'; w=min(COLS,len(todo))*GAP; h=rows*1.75; c.ortho_scale=max(w,h); co=bpy.data.objects.new('c',c); S.collection.objects.link(co); S.camera=co; t=math.radians(TILT); aim=Vector((0,0,.80-(rows-1)*1.75/2)); co.location=aim+Vector((0,-20*math.cos(t),20*math.sin(t))); co.rotation_euler=(math.pi/2-t,0,0)
S.render.engine='CYCLES'; S.cycles.samples=SPP; S.cycles.use_denoising=True; S.cycles.max_bounces=2; S.render.resolution_x=int(w*300); S.render.resolution_y=int(h*300); S.render.resolution_percentage=PCT; S.view_settings.view_transform='Standard'; S.render.filepath=os.path.abspath(OUT); bpy.ops.render.render(write_still=True)
