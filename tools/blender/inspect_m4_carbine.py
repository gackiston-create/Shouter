import bpy
import bmesh
import math
import os
from mathutils import Vector

MODEL_PATH = os.path.abspath("Assets/M4_Carbine/M4_Carbine.fbx")
OUTPUT_DIR = os.path.abspath("artifacts")
os.makedirs(OUTPUT_DIR, exist_ok=True)
assert os.path.isfile(MODEL_PATH), "User M4 Carbine FBX is missing"

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=MODEL_PATH)

mesh_objects = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
assert mesh_objects, "User M4 Carbine did not import any mesh objects"

depsgraph = bpy.context.evaluated_depsgraph_get()
world_points = []
total_vertices = 0
total_triangles = 0
non_manifold_edges = 0
boundary_edges = 0
loose_edges = 0
zero_area_faces = 0
missing_uv_meshes = []
mesh_report = []
material_names = set()
texture_sizes = set()

for obj in mesh_objects:
    total_vertices += len(obj.data.vertices)
    obj.data.calc_loop_triangles()
    total_triangles += len(obj.data.loop_triangles)
    evaluated = obj.evaluated_get(depsgraph)
    world_points.extend(obj.matrix_world @ Vector(corner) for corner in evaluated.bound_box)

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    non_manifold_edges += sum(1 for edge in bm.edges if not edge.is_manifold)
    boundary_edges += sum(1 for edge in bm.edges if edge.is_boundary)
    loose_edges += sum(1 for edge in bm.edges if not edge.link_faces)
    zero_area_faces += sum(1 for face in bm.faces if face.calc_area() <= 1e-10)
    bm.free()

    if not obj.data.uv_layers:
        missing_uv_meshes.append(obj.name)

    mesh_report.append({
        "name": obj.name,
        "vertices": len(obj.data.vertices),
        "triangles": len(obj.data.loop_triangles),
        "materials": [mat.name for mat in obj.data.materials if mat],
        "uv_layers": [layer.name for layer in obj.data.uv_layers],
        "world_dimensions": tuple(round(value, 5) for value in obj.dimensions),
    })

    for mat in obj.data.materials:
        if not mat:
            continue
        material_names.add(mat.name)
        if mat.use_nodes and mat.node_tree:
            for node in mat.node_tree.nodes:
                if node.type == "TEX_IMAGE" and node.image:
                    texture_sizes.add((node.image.name, node.image.size[0], node.image.size[1]))

minimum = Vector((min(point.x for point in world_points),
                  min(point.y for point in world_points),
                  min(point.z for point in world_points)))
maximum = Vector((max(point.x for point in world_points),
                  max(point.y for point in world_points),
                  max(point.z for point in world_points)))
center = (minimum + maximum) * 0.5
dimensions = maximum - minimum
max_dimension = max(dimensions)
assert max_dimension > 0.25, "Imported M4 Carbine dimensions are implausibly small"

scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.render.resolution_x = 720
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.film_transparent = False
scene.world.color = (0.012, 0.016, 0.02)
scene.view_settings.view_transform = "AgX"

# Neutral studio illumination for a consistent visual inspection set.
world = scene.world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.018, 0.024, 0.03, 1)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.35

def aim(camera, point):
    camera.rotation_euler = (Vector(point) - camera.location).to_track_quat("-Z", "Y").to_euler()

def add_area(name, location, energy, size, target):
    bpy.ops.object.light_add(type="AREA", location=location)
    light = bpy.context.object
    light.name = name
    light.data.energy = energy
    light.data.shape = "DISK"
    light.data.size = size
    aim(light, target)
    return light

radius = max_dimension * 2.8
lights = [
    add_area("M4 audit key", center + Vector((radius, -radius, radius)), 1100, max_dimension * 1.4, center),
    add_area("M4 audit fill", center + Vector((-radius, -radius * 0.25, radius * 0.25)), 650, max_dimension * 1.3, center),
    add_area("M4 audit rim", center + Vector((0, radius, radius * 0.8)), 900, max_dimension, center),
]

original_cameras = [obj for obj in scene.objects if obj.type == "CAMERA"]
for obj in original_cameras:
    bpy.data.objects.remove(obj, do_unlink=True)

turntable_files = []
for index in range(8):
    angle = math.radians(index * 45.0)
    direction = Vector((math.sin(angle), 0.30, math.cos(angle)))
    bpy.ops.object.camera_add(location=center + direction.normalized() * radius)
    camera = bpy.context.object
    camera.name = "M4 Audit Camera " + str(index + 1)
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = max_dimension * 1.45
    camera.data.lens = 55
    aim(camera, center)
    scene.camera = camera
    filepath = os.path.join(OUTPUT_DIR, "M4-Carbine-Turntable-%02d.png" % (index + 1))
    scene.render.filepath = filepath
    bpy.ops.render.render(write_still=True)
    turntable_files.append(filepath)
    bpy.data.objects.remove(camera, do_unlink=True)

# Render a wireframe copy, leaving the delivered FBX source unchanged.
wire_objects = []
for source in mesh_objects:
    duplicate = source.copy()
    duplicate.data = source.data.copy()
    duplicate.name = "AUDIT_WIRE_" + source.name
    scene.collection.objects.link(duplicate)
    duplicate.hide_render = False
    source.hide_render = True
    wire = duplicate.modifiers.new("Audit wireframe", "WIREFRAME")
    wire.thickness = max_dimension * 0.0007
    wire.use_replace = True
    wire.use_even_offset = True
    wire_objects.append(duplicate)

wire_material = bpy.data.materials.new("Audit Wireframe Charcoal")
wire_material.diffuse_color = (0.52, 0.62, 0.7, 1)
wire_material.use_nodes = True
bsdf = wire_material.node_tree.nodes.get("Principled BSDF")
if bsdf:
    bsdf.inputs["Base Color"].default_value = (0.32, 0.43, 0.5, 1)
    bsdf.inputs["Metallic"].default_value = 0.12
    bsdf.inputs["Roughness"].default_value = 0.56
for obj in wire_objects:
    obj.data.materials.clear()
    obj.data.materials.append(wire_material)

bpy.ops.object.camera_add(location=center + Vector((radius, -radius, radius)))
wire_camera = bpy.context.object
wire_camera.data.type = "ORTHO"
wire_camera.data.ortho_scale = max_dimension * 1.45
aim(wire_camera, center)
scene.camera = wire_camera
scene.render.filepath = os.path.join(OUTPUT_DIR, "M4-Carbine-Wireframe.png")
bpy.ops.render.render(write_still=True)

# Join copies of every UV-bearing mesh for one complete, non-destructive atlas review.
for obj in bpy.context.selected_objects:
    obj.select_set(False)
uv_objects = []
for source in mesh_objects:
    if not source.data.uv_layers:
        continue
    copy = source.copy()
    copy.data = source.data.copy()
    copy.name = "AUDIT_UV_" + source.name
    copy.hide_render = True
    scene.collection.objects.link(copy)
    copy.select_set(True)
    uv_objects.append(copy)

if uv_objects:
    bpy.context.view_layer.objects.active = uv_objects[0]
    bpy.ops.object.join()
    uv_object = bpy.context.object
    uv_object.name = "AUDIT_COMBINED_M4_UV"
    scene.tool_settings.uv_select_mode = "FACE"
    uv_path = os.path.join(OUTPUT_DIR, "M4-Carbine-UV-Layout.png")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.export_layout(filepath=uv_path, size=(2048, 2048), opacity=0.85)
    bpy.ops.object.mode_set(mode="OBJECT")
else:
    raise RuntimeError("The user M4 Carbine has no UV-mapped mesh objects")

# Inspect named mechanisms and helper sockets without changing the model.
all_names = {obj.name for obj in scene.objects}
required_nodes = [
    "Magazine", "Magazine_Socket", "MagRelease", "BoltCarrier", "BoltRelease",
    "ChargingHandle", "DustCover", "Trigger", "Muzzle_Point",
    "SuppressorMuzzle_Point", "Eject_Point", "Aim_Point",
    "RightHand_IK", "LeftHand_IK",
]
found_nodes = sorted(name for name in required_nodes if name in all_names)
missing_nodes = sorted(name for name in required_nodes if name not in all_names)

report_path = os.path.join(OUTPUT_DIR, "M4-Carbine-Inspection-Report.txt")
with open(report_path, "w", encoding="utf-8") as report:
    report.write("SOURCE=User-provided M4 Carbine FBX; inspection only; no source geometry modified\n")
    report.write("BLENDER_VERSION=" + bpy.app.version_string + "\n")
    report.write("MESH_OBJECTS=" + str(len(mesh_objects)) + "\n")
    report.write("VERTICES=" + str(total_vertices) + "\n")
    report.write("TRIANGLES=" + str(total_triangles) + "\n")
    report.write("BOUNDS_WORLD_UNITS=" + repr(tuple(round(v, 5) for v in dimensions)) + "\n")
    report.write("NON_MANIFOLD_EDGES=" + str(non_manifold_edges) + "\n")
    report.write("BOUNDARY_EDGES=" + str(boundary_edges) + "\n")
    report.write("LOOSE_EDGES=" + str(loose_edges) + "\n")
    report.write("ZERO_AREA_FACES=" + str(zero_area_faces) + "\n")
    report.write("MESHES_WITHOUT_UV=" + repr(missing_uv_meshes) + "\n")
    report.write("MATERIALS=" + repr(sorted(material_names)) + "\n")
    report.write("TEXTURES=" + repr(sorted(texture_sizes)) + "\n")
    report.write("FOUND_MECHANISM_NODES=" + repr(found_nodes) + "\n")
    report.write("MISSING_MECHANISM_NODES=" + repr(missing_nodes) + "\n")
    report.write("CALIBER=NOT_GEOMETRICALLY_VERIFIED; requires bore diameter and magazine width measurement\n")
    report.write("TURN_TABLE_IMAGES=" + repr([os.path.basename(p) for p in turntable_files]) + "\n")
    report.write("WIREFRAME_IMAGE=M4-Carbine-Wireframe.png\n")
    report.write("UV_LAYOUT_IMAGE=M4-Carbine-UV-Layout.png\n")
    report.write("\nPER_MESH\n")
    for item in mesh_report:
        report.write(repr(item) + "\n")

print("SHOUTER_M4_INSPECTION_OK meshes=%d vertices=%d triangles=%d nonmanifold=%d uv_missing=%d" %
      (len(mesh_objects), total_vertices, total_triangles, non_manifold_edges, len(missing_uv_meshes)))
