# Draws every piece of House.bytes on one sheet.  python kitview.py House.bytes OUT.png [names...]
import sys,struct,math,os
import numpy as np,bpy
from mathutils import Vector
def load(f):
    b=open(f,'rb').read(); assert b[:4]==b'HKT1'; n,=struct.unpack('<i',b[4:8]); o=8; R={}
    for _ in range(n):
        l=b[o]; name=b[o+1:o+1+l].decode(); o+=1+l; w,d,nl,nv,nt=struct.unpack('<5i',b[o:o+20]); o+=20+nl*28; g=lambda t,k,m:np.frombuffer(b,t,k*m,o).reshape(k,m)
        V=g('<f4',nv,3); o+=nv*12; N=g('i1',nv,4)/127.; o+=nv*4; K=g('u1',nv,4)/255.; o+=nv*4; T=g('<u2',nt,3); o+=nt*6; R[name]=(w,d,V,N,K,T)
    return R
if __name__=='__main__':
    R=load(sys.argv[1]); names=sys.argv[3:] or [n for n in R if not n.startswith('wall_')]; bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene
    m=bpy.data.materials.new('m'); m.use_nodes=True; n=m.node_tree.nodes; L=m.node_tree.links; b=n['Principled BSDF']; v=n.new('ShaderNodeVertexColor'); v.layer_name='c'; e=n.new('ShaderNodeVertexColor'); e.layer_name='e'; L.new(v.outputs[0],b.inputs['Base Color']); L.new(e.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=2.5; b.inputs['Roughness'].default_value=.4
    COL=int(os.environ.get('COLS',9)); G=float(os.environ.get('GAP',0)) or (3.1 if any(R[n][0]>2 for n in names) else 1.8); H=G*.86
    for k,nm in enumerate(names):
        w,d,V,N,K,T=R[nm]; at=np.array([(k%COL-(min(COL,len(names))-1)/2)*G,-(k//COL)*H,0]); lift=np.array([0,0,-min(0,V[:,2].min())]) if nm.startswith('air_') else np.zeros(3); at=at+lift; V=V-[0,0,V[:,2].min()] if V[:,2].min()>.5 else V; me=bpy.data.meshes.new(nm); me.from_pydata((V+at).tolist(),[],T.tolist()); me.polygons.foreach_set('use_smooth',[True]*len(T)); lin=np.where(K[:,:3]<=.04045,K[:,:3]/12.92,((K[:,:3]+.055)/1.055)**2.4); ao=((N[:,3]+1)/2)[:,None]; gl=np.clip(1-K[:,3:]*2,0,1)
        for q,c in (('c',lin*ao*(gl<.01)),('e',lin*gl)): a=me.color_attributes.new(q,'FLOAT_COLOR','POINT'); a.data.foreach_set('color',np.c_[c,np.ones(len(V))].ravel())
        me.update(); me.normals_split_custom_set_from_vertices((N[:,:3]/np.maximum(np.linalg.norm(N[:,:3],axis=1,keepdims=True),1e-9)).tolist()); o=bpy.data.objects.new(nm,me); S.collection.objects.link(o); me.materials.append(m)
    f=bpy.data.meshes.new('f'); f.from_pydata([(-60,-60,-.002),(60,-60,-.002),(60,60,-.002),(-60,60,-.002)],[],[(0,1,2,3)]); fo=bpy.data.objects.new('f',f); S.collection.objects.link(fo); fm=bpy.data.materials.new('f'); fm.use_nodes=True; fm.node_tree.nodes['Principled BSDF'].inputs[0].default_value=(.42,.17,.08,1); f.materials.append(fm)
    for rx,rz,en,c in ((.75,-.6,2.6,(1,.92,.82)),(1.,2.2,1.1,(.55,.7,1))): l=bpy.data.lights.new('s','SUN'); l.energy=en; l.color=c; l.angle=.2; o=bpy.data.objects.new('s',l); o.rotation_euler=(rx,0,rz); S.collection.objects.link(o)
    W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; W.node_tree.nodes['Background'].inputs[0].default_value=(.3,.36,.6,1); W.node_tree.nodes['Background'].inputs[1].default_value=.7
    rows=(len(names)+COL-1)//COL; c=bpy.data.cameras.new('c'); c.type='ORTHO'; t=math.radians(48); w=min(COL,len(names))*G; h=rows*H*math.sin(t)+1.2; c.ortho_scale=max(w,h); co=bpy.data.objects.new('c',c); S.collection.objects.link(co); S.camera=co; aim=Vector((0,-(rows-1)*H/2,.4)); co.location=aim+Vector((0,-30*math.cos(t),30*math.sin(t))); co.rotation_euler=(math.pi/2-t,0,0)
    S.render.engine='CYCLES'; S.cycles.samples=int(os.environ.get('SPP',16)); S.cycles.use_denoising=True; S.cycles.max_bounces=2; X=int(os.environ.get('PX',1900)); px=X/w; S.render.resolution_x=X; S.render.resolution_y=int(h*px); S.view_settings.view_transform='Standard'; S.render.filepath=os.path.abspath(sys.argv[2]); bpy.ops.render.render(write_still=True)
