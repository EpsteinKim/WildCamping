# shore's rods, brought into the space of view.py (blender axes of back()).
import bpy,json,os,numpy as np
A=os.path.join(os.environ['HANDS_CODE'],'../../Assets/Art/Rods/')
def load(kind):
    d=json.load(open(A+f'rod_{kind}.json')); at={}
    for p in d['parts']: q=np.array(list(p['at'].values()),float); at[p['name']]=q+(at[p['parent']] if p['parent'] else 0)
    old=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=A+f'rod_{kind}.fbx'); out=[]
    for o in [o for o in bpy.data.objects if o not in old]:
        if o.type!='MESH': continue
        n=o.name.split('.')[0]; v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3); M=np.array(o.matrix_world); w=v@M[:3,:3].T+0*M[:3,3]
        u=np.stack([-w[:,0],w[:,2],-w[:,1]],1); u=u+at[n if n in at else n.split('_')[0]]; b=np.stack([-u[:,0],-u[:,2],u[:,1]],1); o.data.vertices.foreach_set('co',b.astype(np.float32).ravel()); o.data.update(); o.parent=None; o.matrix_world=__import__('mathutils').Matrix.Identity(4); out.append((n,o,u)); paint(o,kind)
    return out
def paint(o,kind):
    for i,m in enumerate(o.data.materials):
        name=m.name.split('.')[0]; k=bpy.data.materials.get('R_'+name+kind)
        if not k:
            k=bpy.data.materials.new('R_'+name+kind); k.use_nodes=True; t=k.node_tree; p=t.nodes['Principled BSDF']; f=None
            for c in (name,name+'_'+kind): f=A+c+'_d.png' if os.path.exists(A+c+'_d.png') else f
            if f: x=t.nodes.new('ShaderNodeTexImage'); x.image=bpy.data.images.load(f); t.links.new(x.outputs[0],p.inputs['Base Color'])
            else: p.inputs['Base Color'].default_value=(.02,.022,.025,1)
            p.inputs['Roughness'].default_value=.8 if 'cork' in name else .35; p.inputs['Metallic'].default_value=0 if 'cork' in name or 'blank' in name or 'thread' in name else .6
        o.data.materials[i]=k
if __name__=='__main__':
    for k in ('float','fly'):
        for n,o,u in load(k): print('ROD',k,n,u.min(0).round(3),u.max(0).round(3),[m.name for m in o.data.materials])
