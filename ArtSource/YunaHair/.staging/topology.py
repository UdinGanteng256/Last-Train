from collections import Counter
from pathlib import Path
import bmesh
import bpy
from mathutils import Vector
stage=Path(__file__).parent
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(stage.parent/"YunaHair-Tripo.fbx"))
h=next(o for o in bpy.context.scene.objects if o.type=="MESH")
bm=bmesh.new()
bm.from_mesh(h.data)
for e in bm.edges:
    e.tag=False
for v in bm.verts:
    v.tag=False
todo=set(bm.verts)
groups=[]
while todo:
    todo_start=todo.pop()
    stack=[todo_start]
    group=[todo_start]
    while stack:
        v=stack.pop()
        for e in v.link_edges:
            target=e.other_vert(v)
            if target in todo:
                todo.remove(target)
                stack.append(target)
                group.append(target)
    groups.append(group)
for i,g in enumerate(sorted(groups,key=len,reverse=True)):
    b=[(round(min(v.co[i] for v in g),3),round(max(v.co[i] for v in g),3)) for i in range(3)]
    print("island",i,len(g),b, "face area", round(sum(f.calc_area() for f in {f for v in g for f in v.link_faces}),6))
for tag, edge_pred in (('boundary',lambda e:e.is_boundary),('nonmanifold',lambda e:len(e.link_faces)>2),('short',lambda e:e.calc_length() < .00015)):
    left=set(e for e in bm.edges if edge_pred(e))
    groups=[]
    while left:
        e=left.pop()
        stack=[e]
        group=[e]
        while stack:
            e=stack.pop()
            for v in e.verts:
                for other in v.link_edges:
                    if other in left:
                        left.remove(other)
                        stack.append(other)
                        group.append(other)
        groups.append(group)
    for g in sorted(groups,key=len,reverse=True):
        mid=sum((v.co for e in g for v in e.verts),Vector())/(2*len(g))
        degree=Counter(v for e in g for v in e.verts)
        print(tag,len(g), {i: list(degree.values()).count(i) for i in set(degree.values())}, tuple(round(x,4) for x in mid), round(sum(e.calc_length() for e in g),4))
print('degenerate',sum(f.calc_area()<1e-8 for f in bm.faces))
