import os
import bpy
from mathutils import Vector

output_dir = os.path.abspath("artifacts")
os.makedirs(output_dir, exist_ok=True)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

bpy.ops.mesh.primitive_cube_add(size=2.0, location=(0.0, 0.0, 0.0))
cube = bpy.context.object
cube.name = "Shouter_Blender_Validation_Cube"
material = bpy.data.materials.new("Shouter_Validation_Material")
material.diffuse_color = (0.08, 0.28, 0.72, 1.0)
cube.data.materials.append(material)

bpy.ops.mesh.primitive_plane_add(size=8.0, location=(0.0, 0.0, -1.02))
floor = bpy.context.object
floor.name = "Shouter_Validation_Floor"

bpy.ops.object.camera_add(location=(5.5, -7.0, 5.0))
camera = bpy.context.object
camera.rotation_euler = (Vector((0.0, 0.0, 0.0)) - camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.lens = 52
bpy.context.scene.camera = camera

bpy.ops.object.light_add(type="AREA", location=(1.5, -3.5, 6.0))
light = bpy.context.object
light.data.energy = 850
light.data.shape = "DISK"
light.data.size = 5.0
light.rotation_euler = (Vector((0.0, 0.0, 0.0)) - light.location).to_track_quat("-Z", "Y").to_euler()

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 8
scene.cycles.device = "CPU"
scene.render.resolution_x = 256
scene.render.resolution_y = 256
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = os.path.join(output_dir, "blender-smoke-test.png")

blend_path = os.path.join(output_dir, "blender-smoke-test.blend")
bpy.ops.wm.save_as_mainfile(filepath=blend_path)
bpy.ops.render.render(write_still=True)

assert os.path.isfile(blend_path) and os.path.getsize(blend_path) > 0
assert os.path.isfile(scene.render.filepath) and os.path.getsize(scene.render.filepath) > 0
print("SHOUTER_BLENDER_SMOKE_TEST_OK")
print("BLENDER_VERSION=" + bpy.app.version_string)
print("BLEND_FILE=" + blend_path)
print("RENDER_FILE=" + scene.render.filepath)
