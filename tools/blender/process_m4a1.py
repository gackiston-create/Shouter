import bpy
import os
import math
from mathutils import Vector

source = os.path.abspath("artifacts/arsenal.glb")
output = os.path.abspath("artifacts/M4A1.fbx")
os.makedirs(os.path.dirname(output), exist_ok=True)
assert os.path.isfile(source) and os.path.getsize(source) > 100_000, "CC0 arsenal GLB is missing"

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=source)

root = next((o for o in bpy.context.scene.objects if o.name.split(".")[0] == "Gun_M4A1"), None)
assert root is not None, "Gun_M4A1 root was not found in the CC0 arsenal bundle"
objects = [root] + list(root.children_recursive)
meshes = [o for o in objects if o.type == "MESH"]
assert meshes, "M4A1 model root contains no mesh objects"

# Remove every other weapon from the bundled arsenal before exporting.
for obj in list(bpy.context.scene.objects):
    if obj not in objects:
        bpy.data.objects.remove(obj, do_unlink=True)

# The source bundle documents the M4A1 barrel along -X, +Y up, and the origin at the grip.
# Rotate the complete model so the barrel faces the Unity viewmodel's +Z axis.
root.rotation_mode = "XYZ"
root.rotation_euler[2] += -math.pi / 2.0
bpy.context.view_layer.update()

# Verify a rifle-like aspect ratio after the axis conversion.
depsgraph = bpy.context.evaluated_depsgraph_get()
points = []
for obj in meshes:
    evaluated = obj.evaluated_get(depsgraph)
    points.extend(evaluated.matrix_world @ Vector(corner) for corner in evaluated.bound_box)
minimum = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
maximum = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
dimensions = maximum - minimum
assert max(dimensions) > 0.65 and max(dimensions) < 2.2, "M4A1 dimensions are outside the expected rifle scale"
assert len(meshes) >= 1, "M4A1 import contains no mesh geometry"

bpy.ops.object.select_all(action="DESELECT")
for obj in objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = root
bpy.ops.export_scene.fbx(
    filepath=output,
    use_selection=True,
    object_types={"EMPTY", "MESH"},
    global_scale=1.0,
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z",
    axis_up="Y",
    use_mesh_modifiers=True,
    mesh_smooth_type="FACE",
    path_mode="COPY",
    embed_textures=True,
)

assert os.path.isfile(output) and os.path.getsize(output) > 100_000, "M4A1 FBX export is missing"
with open(os.path.join(os.path.dirname(output), "M4A1-report.txt"), "w", encoding="utf-8") as f:
    f.write("SOURCE=Stein Games Free Classic Weapons Pack, CC0 1.0\n")
    f.write("ROOT=" + root.name + "\n")
    f.write("MESH_OBJECTS=" + str(len(meshes)) + "\n")
    f.write("MESH_POLYGONS=" + str(sum(len(obj.data.polygons) for obj in meshes)) + "\n")
    f.write("BOUNDS_METRES=" + repr(tuple(dimensions)) + "\n")
    f.write("FBX_BYTES=" + str(os.path.getsize(output)) + "\n")
print("SHOUTER_M4A1_FBX_OK meshes=" + str(len(meshes)) + " bounds=" + repr(tuple(dimensions)))
