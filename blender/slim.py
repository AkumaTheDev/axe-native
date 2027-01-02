# triangles (n,3,3) with their places in a picture (n,3,2) -> as many as wanted, and how far the surface moved at most
import bpy,bmesh,numpy as np
from mathutils.bvhtree import BVHTree
def slim(T,U,want):
    me=bpy.data.meshes.new('m');n=len(T);me.from_pydata(T.reshape(-1,3).tolist(),[],np.arange(3*n).reshape(-1,3).tolist());l=me.uv_layers.new(name='u');l.data.foreach_set('uv',U.reshape(-1,2).astype('f4').ravel())
    b=bmesh.new();b.from_mesh(me);size=float(np.ptp(T.reshape(-1,3),axis=0).max());bmesh.ops.remove_doubles(b,verts=b.verts,dist=max(1e-6,size*2e-5));bmesh.ops.dissolve_degenerate(b,edges=b.edges,dist=size*1e-5);b.to_mesh(me);tree=BVHTree.FromBMesh(b);b.free()
    o=bpy.data.objects.new('o',me);bpy.context.scene.collection.objects.link(o)
    if len(me.polygons)>want: m=o.modifiers.new('d','DECIMATE');m.ratio=want/len(me.polygons);m.use_collapse_triangulate=True
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();e.calc_loop_triangles();k=len(e.loop_triangles);v=np.empty(3*len(e.vertices),'f4');e.vertices.foreach_get('co',v);v=v.reshape(-1,3);vi=np.empty(3*k,'i4');e.loop_triangles.foreach_get('vertices',vi);li=np.empty(3*k,'i4');e.loop_triangles.foreach_get('loops',li);uv=np.empty(2*len(e.loops),'f4');e.uv_layers[0].data.foreach_get('uv',uv)
    t=v[vi].reshape(-1,3,3);far=max([tree.find_nearest(p)[3] or 0 for p in t.mean(1)[:3000].tolist()] or [0]);u=uv.reshape(-1,2)[li].reshape(-1,3,2);bpy.data.objects.remove(o,do_unlink=True);return t,u,far
