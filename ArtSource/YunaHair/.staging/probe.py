from collections import defaultdict, Counter
import bpy
import json
from pathlib import Path
from mathutils import Vector
import numpy as np

out = Path(__file__).parent
body = bpy.data.objects["YunaLowMesh"]
m = body.data
image = next(n.image for n in m.materials[0].node_tree.nodes if n.type=="TEX_IMAGE")
pixels = np.empty(len(image.pixels), dtype=np.float32)
image.pixels.foreach_get(pixels)
pixels = pixels.reshape(image.size[1],image.size[0],4)
faces = []
uvdata=m.uv_layers.active.uv
by_geo = defaultdict(list)
by_uv = defaultdict(list)
z_range = []
for p in m.polygons:
    verts = list(p.vertices)
    uvs = [tuple(uvdata[l].vector) for l in p.loop_indices]
    center = sum((m.vertices[v].co for v in verts),Vector())/len(verts)
    uvcol = []
    for i in range(len(verts)):
        u,v=uvs[i]
        u=(u+sum(x for x,y in uvs)/len(uvs))/2
        v=(v+sum(y for x,y in uvs)/len(uvs))/2
        uvcol.append(pixels[round(v*(image.size[1]-1)),round(u*(image.size[0]-1)),:3])
        j=(i+1)%len(verts)
        key = tuple(sorted((verts[i],verts[j])))
        uv_key = tuple(sorted(((verts[i],*map(lambda x:round(x,5),uvs[i])),(verts[j],*map(lambda x:round(x,5),uvs[j])))))
        by_geo[key].append(p.index)
        by_uv[uv_key].append(p.index)
    faces.append({"points":[list(m.vertices[v].co) for v in verts],"idx":verts,"color":list(map(float,np.median(uvcol,axis=0))),"center":list(center)})
np.save(out/"atlas.npy", pixels)
for group, lookup in (("geo",by_geo),("uv",by_uv)):
    adjacency=defaultdict(set)
    for ids in lookup.values():
        for i in ids:
            adjacency[i].update(ids)
    unseen=set(range(len(faces)))
    islands=[]
    while unseen:
        start=min(unseen)
        unseen.remove(start)
        stack=[start]
        connected=[]
        while stack:
            i=stack.pop()
            connected.append(i)
            neighbors=adjacency[i]&unseen
            unseen-=neighbors
            stack.extend(neighbors)
        islands.append(connected)
    for i,island in enumerate(sorted(islands,key=len,reverse=True)):
        bounds=np.array([point for f in island for point in faces[f]["points"]])
        for f in island:
            faces[f][group]=i
        if len(island)>9:
            print(group,i,len(island), np.round(bounds.min(0),3),np.round(bounds.max(0),3),np.round(np.median([faces[f]["color"] for f in island],axis=0),3))
(out/"body.json").write_text(json.dumps(faces))
