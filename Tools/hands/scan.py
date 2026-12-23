# Reads the scan of a hand round a handle (CREDITS.md: Hand Scan 5.1, in millimetres) into HANDS_GRIPPED: v in metres, Blender's axes, and t.
import bpy,sys,os,numpy as np
OUT=os.environ.get('HANDS_GRIPPED',os.environ['HANDS_WORK']+'/scan-racket/scan.npz')
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.dirname(OUT)+'/hand.glb')
o=next(x for x in bpy.data.objects if x.type=='MESH'); o.data.calc_loop_triangles(); v=np.array([o.matrix_world@p.co for p in o.data.vertices])/1000; t=np.array([l.vertices[:] for l in o.data.loop_triangles])
v,ix=np.unique(np.round(v,6),axis=0,return_inverse=True); t=ix.ravel()[t]; t=t[(t[:,0]!=t[:,1])&(t[:,1]!=t[:,2])&(t[:,0]!=t[:,2])]; np.savez(OUT,v=v,t=t); print('SCAN',len(v),len(t))
