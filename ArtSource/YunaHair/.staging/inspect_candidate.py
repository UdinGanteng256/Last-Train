from collections import Counter
import json
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector

stage = Path(__file__).parent
sys.path.insert(0, str(stage))
bpy.ops.import_scene.fbx(filepath=str(stage.parent / "YunaHair-Tripo.fbx"))
from shots import shot

mesh_objects = [ob for ob in bpy.context.scene.objects if ob.type == "MESH"]
points = [tuple(ob.matrix_world @ v.co) for ob in mesh_objects for v in ob.data.vertices]
bounds = [(min(p[i] for p in points), max(p[i] for p in points)) for i in range(3)]
center = tuple((lo + hi)/2 for lo,hi in bounds)
span = max(hi - lo for lo,hi in bounds)
for obj in mesh_objects:
    obj.data.calc_loop_triangles()
    print(obj.name,len(obj.data.vertices),len(obj.data.polygons),len(obj.data.loop_triangles),
          dict(Counter(len(f.vertices) for f in obj.data.polygons)), [u.name for u in obj.data.uv_layers])
    print("matrix", obj.matrix_world, "bounds", bounds)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    print("edges", Counter(len(e.link_faces) for e in bm.edges))
    bm.free()
    (stage / "hair-points.json").write_text(json.dumps(points))
for angle in (0,90,180,270):
    shot(f"raw-{angle}", angle, center, (420,500), span * 1.12)
