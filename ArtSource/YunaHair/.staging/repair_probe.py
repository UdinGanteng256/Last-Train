from collections import Counter
from itertools import combinations
import bmesh
import bpy

h=bpy.data.objects["YunaHairMesh"]
m=bmesh.new()
m.from_mesh(h.data)
bmesh.ops.remove_doubles(m,verts=list(m.verts),dist=.00008)
bmesh.ops.dissolve_degenerate(m,edges=list(m.edges),dist=.00003)
bmesh.ops.recalc_face_normals(m,faces=list(m.faces))
for edge in sorted([e for e in m.edges if len(e.link_faces)>2],key=lambda e:-e.calc_length()):
    linked=list(edge.link_faces)
    if len(linked)<=2:
        continue
    loops={loop.face:loop.vert for loop in edge.link_loops}
    keep=max(combinations(linked,2),key=lambda pair: (
        loops[pair[0]] != loops[pair[1]], pair[0].normal.dot(pair[1].normal),
        pair[0].calc_area()+pair[1].calc_area()
    ))
    for face in set(linked)-set(keep):
        m.faces.remove(face)
bmesh.ops.recalc_face_normals(m,faces=list(m.faces))
bad=[e for e in m.edges if e.is_manifold and not e.is_contiguous]
print("bad winding",len(bad))
if bad:
    bmesh.ops.split_edges(m,edges=bad)
bmesh.ops.recalc_face_normals(m,faces=list(m.faces))
wire=[e for e in m.edges if e.is_wire]
for edge in wire:
    m.edges.remove(edge)
for v in list(m.verts):
    if not v.link_edges:
        m.verts.remove(v)
edges={e for e in m.edges if e.is_boundary}
while edges:
    start=edges.pop()
    component=[start]
    for edge in component:
        neighbors={e for v in edge.verts for e in v.link_edges if e in edges}
        component.extend(neighbors)
        edges.difference_update(neighbors)
    degree=Counter(v for e in component for v in e.verts)
    xyz=list(zip(*(tuple(v.co) for v in degree)))
    print("boundary",len(component),Counter(degree.values()), tuple(tuple(round(n,4) for n in (min(dim),max(dim))) for dim in xyz))
    if all(d==2 for d in degree.values()) and len(component)<=16 and min(xyz[2])>1.55 and min(xyz[1])>.09:
         patch=bmesh.ops.holes_fill(m,edges=component,sides=16)['faces']
         print("fixed",len(patch))
         bmesh.ops.triangulate(m,faces=patch)
print("stats", len(m.verts), len(m.faces),Counter(len(e.link_faces) for e in m.edges), "bad winding after",sum(e.is_manifold and not e.is_contiguous for e in m.edges))
m.to_mesh(h.data)
m.free()
bpy.ops.wm.save_as_mainfile(filepath=bpy.path.abspath("//fit-repair.blend"),compress=True)
