import bpy
import os
from mathutils import Vector

source_path = os.path.abspath("artifacts/run-sam-3d-person-animated.glb")
output_dir = os.path.abspath("artifacts")
os.makedirs(output_dir, exist_ok=True)

assert os.path.isfile(source_path), "CC0 character source GLB is missing"

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=source_path)

mesh_objects = [o for o in bpy.context.scene.objects if o.type == "MESH"]
armatures = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
assert mesh_objects, "Imported character has no mesh objects"
assert armatures, "Imported character has no armature"

depsgraph = bpy.context.evaluated_depsgraph_get()
all_points = []
for obj in mesh_objects:
    evaluated = obj.evaluated_get(depsgraph)
    for corner in evaluated.bound_box:
        all_points.append(obj.matrix_world @ Vector(corner))

minimum = Vector((min(p.x for p in all_points), min(p.y for p in all_points), min(p.z for p in all_points)))
maximum = Vector((max(p.x for p in all_points), max(p.y for p in all_points), max(p.z for p in all_points)))
center = (minimum + maximum) * 0.5
dimensions = maximum - minimum

with open(os.path.join(output_dir, "character-inspection.txt"), "w", encoding="utf-8") as report:
    report.write("BLENDER_VERSION=" + bpy.app.version_string + "\n")
    report.write("MESH_COUNT=" + str(len(mesh_objects)) + "\n")
    report.write("ARMATURE_COUNT=" + str(len(armatures)) + "\n")
    report.write("BOUNDS_MIN=" + repr(tuple(minimum)) + "\n")
    report.write("BOUNDS_MAX=" + repr(tuple(maximum)) + "\n")
    report.write("DIMENSIONS=" + repr(tuple(dimensions)) + "\n")
    for obj in mesh_objects:
        report.write("MESH=" + obj.name + " VERTICES=" + str(len(obj.data.vertices)) +
                     " MATERIALS=" + repr([m.name if m else None for m in obj.data.materials]) + "\n")
    for armature in armatures:
        report.write("ARMATURE=" + armature.name + "\n")
        for bone in armature.data.bones:
            report.write("BONE=" + bone.name + " HEAD=" + repr(tuple(bone.head_local)) +
                         " TAIL=" + repr(tuple(bone.tail_local)) + "\n")
    for action in bpy.data.actions:
        report.write("ACTION=" + action.name + " FRAMES=" + repr(tuple(action.frame_range)) + "\n")

# Render four diagnostic angles so the actual front and model proportions can be reviewed.
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.render.resolution_x = 640
scene.render.resolution_y = 800
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
scene.world.color = (0.012, 0.018, 0.024)

def aim(obj, point):
    obj.rotation_euler = (Vector(point) - obj.location).to_track_quat("-Z", "Y").to_euler()

for index, offset in enumerate([
    Vector((0.0, -3.4, 0.15)),
    Vector((0.0, 3.4, 0.15)),
    Vector((3.4, 0.0, 0.15)),
    Vector((-3.4, 0.0, 0.15)),
]):
    bpy.ops.object.camera_add(location=center + offset + Vector((0.0, 0.0, dimensions.z * 0.04)))
    camera = bpy.context.object
    camera.data.lens = 58
    aim(camera, center + Vector((0.0, 0.0, dimensions.z * 0.02)))
    scene.camera = camera

    bpy.ops.object.light_add(type="AREA", location=center + Vector((2.5, -2.7, 3.4)))
    key = bpy.context.object
    key.data.energy = 520
    key.data.shape = "DISK"
    key.data.size = 3.0
    aim(key, center)

    bpy.ops.object.light_add(type="AREA", location=center + Vector((-2.5, 1.8, 2.2)))
    fill = bpy.context.object
    fill.data.energy = 260
    fill.data.size = 2.5
    aim(fill, center)

    scene.render.filepath = os.path.join(output_dir, f"character-view-{index + 1}.png")
    bpy.ops.render.render(write_still=True)

    bpy.data.objects.remove(camera, do_unlink=True)
    bpy.data.objects.remove(key, do_unlink=True)
    bpy.data.objects.remove(fill, do_unlink=True)

print("SHOUTER_CHARACTER_INSPECTION_OK")
print("CHARACTER_DIMENSIONS=" + repr(tuple(dimensions)))
print("CHARACTER_MESHES=" + str(len(mesh_objects)))
print("CHARACTER_ARMATURES=" + str(len(armatures)))
