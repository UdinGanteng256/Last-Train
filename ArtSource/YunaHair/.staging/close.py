from pathlib import Path
import sys
import bpy
sys.path.insert(0,str(Path(__file__).parent))
from shots import shot
bpy.data.objects["YunaRig"].data.pose_position="REST"
body=bpy.data.objects["YunaLowMesh"]
material=body.data.materials[0]
nodes=material.node_tree.nodes
texture=next(n for n in nodes if n.type=="TEX_IMAGE")
out=next(n for n in nodes if n.type=="OUTPUT_MATERIAL")
emission=nodes.new("ShaderNodeEmission")
material.node_tree.links.new(texture.outputs["Color"],emission.inputs["Color"])
material.node_tree.links.new(emission.outputs["Emission"],out.inputs["Surface"])
shot(Path(bpy.data.filepath).stem+"-close",0,(0,-.025,1.532),(500,500),.32)
