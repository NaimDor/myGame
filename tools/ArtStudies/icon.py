# The app icon, from the game's own Pip in a pose from the game's own animation:
#   dotnet run --project tools/RigPreview -- Unity/Assets/Resources/Raccoons/pip.bytes win POSES.txt
#   python icon.py OUT.png SIZE SAMPLES POSES.txt FRAME
import sys,struct,math
import numpy as np,bpy
from mathutils import Vector
OUT,SIZE,SPP=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); D='Unity/Assets/Resources/Raccoons/pip'; bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene
b=open(D+'.bytes','rb').read(); nv,nt,nb,nj,nn=struct.unpack('<5i',b[4:24]); o=24+nn*4; J=np.frombuffer(b,'<f4',nj*3,o).reshape(nj,3); o+=nj*12; V=np.frombuffer(b,'<f4',nv*3,o).reshape(nv,3); o+=nv*12; N=np.frombuffer(b,'<f4',nv*3,o).reshape(nv,3); o+=nv*12; U=np.frombuffer(b,'<f4',nv*2,o).reshape(nv,2); o+=nv*8+nv*20; T=np.frombuffer(b,'<u2',nt*3,o).reshape(nt,3)
import os; here=os.path.dirname(os.path.abspath(__file__)); src=open(here+'/rigview.py').read(); exec(src[src.index('def load(who)'):src.index('mats={}')].replace('{DIR}','Unity/Assets/Resources/Raccoons')); S=bpy.context.scene
PL=[np.array(l.split(),float) for l in open(sys.argv[4])]; V,N=pose(load('pip'),PL[0],PL[1+int(sys.argv[5])]); N=N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
print('size',V.min(0),V.max(0))
me=bpy.data.meshes.new('m'); me.from_pydata(V.tolist(),[],T.tolist()); uv=me.uv_layers.new(); uv.data.foreach_set('uv',U[T.ravel()].ravel()); me.normals_split_custom_set_from_vertices(N.tolist()); ob=bpy.data.objects.new('m',me); S.collection.objects.link(ob)
m=bpy.data.materials.new('m'); m.use_nodes=True; n=m.node_tree.nodes; L=m.node_tree.links; p=n['Principled BSDF']; t=n.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(__import__('os').path.abspath(D+'.png')); t.image.alpha_mode='CHANNEL_PACKED'; L.new(t.outputs[0],p.inputs['Base Color']); r=n.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=-.5; r.inputs[2].default_value=.55; L.new(t.outputs[1],r.inputs[0]); L.new(r.outputs[0],p.inputs['Roughness']); me.materials.append(m)
top=V[:,2].max(); head=V[V[:,2]>top-.75]; c=Vector((0,(head[:,1].min()+head[:,1].max())/2,top-.40))
def flat(col,e=1):
    x=bpy.data.materials.new('f'); x.use_nodes=True; q=x.node_tree.nodes; q.clear(); em=q.new('ShaderNodeEmission'); em.inputs[0].default_value=[*[(k/255)**2.2 for k in bytes.fromhex(col)],1]; em.inputs[1].default_value=e; out=q.new('ShaderNodeOutputMaterial'); x.node_tree.links.new(em.outputs[0],out.inputs[0]); return x
def disc(at,r,col,e=1):
    bpy.ops.mesh.primitive_circle_add(vertices=96,radius=r,fill_type='NGON',location=at,rotation=(math.pi/2,0,0)); bpy.context.object.data.materials.append(flat(col,e))
bpy.ops.mesh.primitive_plane_add(size=30,location=(0,6,0),rotation=(math.pi/2,0,0)); bpy.context.object.data.materials.append(flat('2a2f86'))
disc((-1.12,5.6,c.z+.02),2.05,'3d45b0'); disc((-1.1,5.5,c.z+.02),1.72,'ffdf8a')
rng=np.random.default_rng(3)
for i in range(16): a=i*2.399; q=2.2+.5*rng.random(); disc((-1.1+q*math.cos(a),5.4,c.z+q*math.sin(a)),.022+.025*rng.random(),'ffffff')
for at,en,col,sz in (((-2.2,-3.2,c.z+2.2),225,(1,.93,.84),1.6),((2.6,1.2,c.z+1.4),420,(.45,.6,1),1.2),((-2.4,1.6,c.z+.8),220,(1,.75,.4),1.2),((1.5,-3,c.z-.6),70,(.7,.8,1),2)):
    l=bpy.data.lights.new('a','AREA'); l.energy=en; l.color=col; l.size=sz; q=bpy.data.objects.new('a',l); q.location=at; q.rotation_euler=(c-Vector(at)).to_track_quat('-Z','Y').to_euler(); S.collection.objects.link(q)
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.25,.3,.6,1); w.node_tree.nodes['Background'].inputs[1].default_value=.6
cam=bpy.data.cameras.new('c'); cam.lens=66; co=bpy.data.objects.new('c',cam); S.collection.objects.link(co); co.location=c+Vector((.55,-2.75,.10)); co.rotation_euler=(c+Vector((0,0,-.02))-co.location).to_track_quat('-Z','Y').to_euler(); S.camera=co
S.render.engine='CYCLES'; S.cycles.samples=SPP; S.cycles.use_denoising=True; S.render.resolution_x=S.render.resolution_y=SIZE; S.view_settings.view_transform='Standard'; S.render.image_settings.color_mode='RGB'; S.render.filepath=__import__('os').path.abspath(OUT); bpy.ops.render.render(write_still=True)
