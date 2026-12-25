import bpy
import addon_utils
import os
from mathutils import Vector, Matrix

output_dir = os.path.abspath("artifacts")
source_path = os.path.join(output_dir, "FieldOperator.glb")
fbx_path = os.path.join(output_dir, "FieldOperator.fbx")
os.makedirs(output_dir, exist_ok=True)
assert os.path.isfile(source_path) and os.path.getsize(source_path) > 100_000, "Generated character GLB is missing or too small"

try:
    addon_utils.enable("io_scene_fbx", default_set=True, persistent=True)
except Exception:
    if not hasattr(bpy.ops.export_scene, "fbx"):
        raise RuntimeError("Blender FBX exporter extension is not available")

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=source_path)

meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
armatures = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
assert meshes, "Generated character has no mesh objects"
assert len(armatures) == 1, f"Expected one armature, got {len(armatures)}"
armature = armatures[0]

depsgraph = bpy.context.evaluated_depsgraph_get()
points = []
vertex_count = 0
for obj in meshes:
    vertex_count += len(obj.data.vertices)
    evaluated = obj.evaluated_get(depsgraph)
    points.extend(evaluated.matrix_world @ Vector(corner) for corner in evaluated.bound_box)
minimum = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
maximum = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
center = (minimum + maximum) * 0.5
dimensions = maximum - minimum

# Derive vertical from the actual head bone rather than trusting imported GLB axis labels.
# Some MakeHuman/GLB exports retain a Z-up mesh even when the armature metadata says Y-up.
basis = armature.matrix_world.to_3x3()
head_bone = next((b for b in armature.data.bones if "head" in b.name.lower()), None)
assert head_bone is not None, "Humanoid head bone was not found"
head_axis = (basis @ (head_bone.tail_local - head_bone.head_local)).normalized()
if head_axis.dot((maximum - minimum).normalized()) < 0:
    head_axis.negate()
up = head_axis
height_world = max(p.dot(up) for p in points) - min(p.dot(up) for p in points)
scale = height_world / 1.80
assert 0.5 < scale < 2.0, f"Unexpected character scale ratio: {scale:.3f} (height {height_world:.3f}, bounds {tuple(dimensions)})"

# Project the rig's forward axis onto the ground plane; if it is parallel to up,
# use the strongest remaining horizontal armature axis.
forward_candidates = [
    basis @ Vector((0.0, 0.0, 1.0)),
    basis @ Vector((0.0, 1.0, 0.0)),
    basis @ Vector((1.0, 0.0, 0.0)),
]
forward = None
for candidate in forward_candidates:
    projected = candidate - up * candidate.dot(up)
    if projected.length > 0.35:
        forward = projected.normalized()
        break
assert forward is not None, "Could not derive a horizontal forward direction from the humanoid rig"
# The selected rig axis points toward the character's back; invert it so the camera and visor face the front.
forward.negate()
right = up.cross(forward).normalized()
forward = right.cross(up).normalized()
head_local = (head_bone.head_local + head_bone.tail_local) * 0.5
head_world = armature.matrix_world @ head_local
face_center = head_world + forward * (0.105 * scale) - up * (0.018 * scale)

# Build a thin, rounded checkerboard visor aligned to the rig's own right/up/forward axes.
# The local Y axis points backward so the face of the visor points forward.
orientation_matrix = Matrix((right, -forward, up)).transposed()
orientation = orientation_matrix.to_quaternion()

def checker_material():
    mat = bpy.data.materials.new("Shouter_Face_Privacy_Mosaic")
    mat.diffuse_color = (0.22, 0.24, 0.26, 1.0)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.78

    image = bpy.data.images.new("Shouter_Face_Mosaic_Texture", width=128, height=128, alpha=True)
    pixels = []
    cell = 16
    for y in range(128):
        for x in range(128):
            light = ((x // cell) + (y // cell)) % 2 == 0
            value = 0.66 if light else 0.025
            pixels.extend((value, value * 1.03, value * 1.06, 1.0))
    image.pixels = pixels
    image.pack()

    texture = nodes.new("ShaderNodeTexImage")
    texture.image = image
    texture.interpolation = "Closest"
    texture.extension = "REPEAT"
    uv = nodes.new("ShaderNodeTexCoord")
    links.new(uv.outputs["UV"], texture.inputs["Vector"])
    links.new(texture.outputs["Color"], bsdf.inputs["Base Color"])
    return mat

def make_mask_piece(name, dimensions_local, location, material, bevel_width):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = orientation
    obj.scale = dimensions_local
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    bevel = obj.modifiers.new("Soft rounded privacy edge", "BEVEL")
    bevel.width = bevel_width
    bevel.segments = 4
    bevel.profile = 0.5
    normal = obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
    normal.keep_sharp = True
    return obj

backing_mat = bpy.data.materials.new("Shouter_Mask_Dark_Rim")
backing_mat.diffuse_color = (0.012, 0.016, 0.02, 1.0)
backing_mat.use_nodes = True
backing_bsdf = backing_mat.node_tree.nodes.get("Principled BSDF")
backing_bsdf.inputs["Base Color"].default_value = (0.012, 0.016, 0.02, 1.0)
backing_bsdf.inputs["Metallic"].default_value = 0.18
backing_bsdf.inputs["Roughness"].default_value = 0.42

mask_backing = make_mask_piece(
    "FieldOperator_FaceMask_Rim",
    (0.205 * scale, 0.024 * scale, 0.137 * scale),
    face_center - forward * (0.009 * scale),
    backing_mat,
    0.014 * scale,
)
mask_checker = make_mask_piece(
    "FieldOperator_Pixelated_Face",
    (0.185 * scale, 0.012 * scale, 0.117 * scale),
    face_center + forward * (0.009 * scale),
    checker_material(),
    0.009 * scale,
)

# Add missing tactical head protection and gloves as real skinned-to-bone mesh
# accessories. The source Soldier preset supplies the uniform and plate carrier,
# but its generated preview had a bare head and bare hands.
helmet_mat = bpy.data.materials.new("FieldOperator_Helmet_Matte_Olive")
helmet_mat.diffuse_color = (0.055, 0.075, 0.045, 1.0)
helmet_mat.use_nodes = True
helmet_bsdf = helmet_mat.node_tree.nodes.get("Principled BSDF")
helmet_bsdf.inputs["Base Color"].default_value = (0.055, 0.075, 0.045, 1.0)
helmet_bsdf.inputs["Roughness"].default_value = 0.82

glove_mat = bpy.data.materials.new("FieldOperator_Gloves_Charcoal")
glove_mat.diffuse_color = (0.025, 0.032, 0.029, 1.0)
glove_mat.use_nodes = True
glove_bsdf = glove_mat.node_tree.nodes.get("Principled BSDF")
glove_bsdf.inputs["Base Color"].default_value = (0.025, 0.032, 0.029, 1.0)
glove_bsdf.inputs["Roughness"].default_value = 0.9

def make_bone_accessory(name, bone, location, dimensions, material, bevel=0.0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = orientation
    obj.scale = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    if bevel > 0.0:
        modifier = obj.modifiers.new("Soft equipment edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 3
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    world = obj.matrix_world.copy()
    obj.parent = armature
    obj.parent_type = "BONE"
    obj.parent_bone = bone.name
    obj.matrix_world = world
    meshes.append(obj)
    return obj

# A low-profile modern combat helmet with a rounded shell and separate lower rim.
helmet_center = head_world + up * (0.105 * scale)
helmet = make_bone_accessory(
    "FieldOperator_Modular_Combat_Helmet",
    head_bone,
    helmet_center,
    (0.142 * scale, 0.171 * scale, 0.118 * scale),
    helmet_mat,
)
bpy.ops.mesh.primitive_torus_add(
    major_segments=32, minor_segments=10,
    major_radius=0.126 * scale, minor_radius=0.012 * scale,
    location=helmet_center - up * (0.045 * scale),
)
helmet_rim = bpy.context.object
helmet_rim.name = "FieldOperator_Helmet_Impact_Rim"
helmet_rim.rotation_mode = "QUATERNION"
helmet_rim.rotation_quaternion = orientation
helmet_rim.data.materials.append(helmet_mat)
for polygon in helmet_rim.data.polygons:
    polygon.use_smooth = True
world = helmet_rim.matrix_world.copy()
helmet_rim.parent = armature
helmet_rim.parent_type = "BONE"
helmet_rim.parent_bone = head_bone.name
helmet_rim.matrix_world = world
meshes.append(helmet_rim)

# Fit protective gloves to both hand bones. The accessories follow the hands
# through the retained locomotion clips rather than floating as scene props.
hand_bones = [b for b in armature.data.bones if "hand" in b.name.lower()]
for hand_bone in hand_bones:
    side = "Left" if any(token in hand_bone.name.lower() for token in (".l", "_l", "-l", "left")) else "Right"
    hand_world = armature.matrix_world @ hand_bone.tail_local
    make_bone_accessory(
        "FieldOperator_" + side + "_Tactical_Glove",
        hand_bone,
        hand_world,
        (0.052 * scale, 0.074 * scale, 0.043 * scale),
        glove_mat,
    )
assert len(hand_bones) >= 2, "Both humanoid hand bones are required for tactical gloves"

# Keep only non-combat locomotion and stance clips in the exported character.
allowed = ("idle", "walk", "run", "back", "strafe", "crouch", "turn")
removed_actions = []
kept_actions = []
for action in list(bpy.data.actions):
    name = action.name.lower()
    if any(token in name for token in allowed):
        kept_actions.append(action.name)
    else:
        removed_actions.append(action.name)
        bpy.data.actions.remove(action, do_unlink=True)

assert kept_actions, "No safe locomotion/stance animations survived filtering"
assert not any(any(token in n.lower() for token in ("shoot", "fire", "reload", "pistol", "rifle", "punch", "hit", "death", "attack", "grenade", "sword")) for n in kept_actions), "Combat animation leaked into the retained clip list"

# Bind the visor to the head before posing so it follows the selected preview animation.
for obj in (mask_backing, mask_checker):
    world = obj.matrix_world.copy()
    obj.parent = armature
    obj.parent_type = "BONE"
    obj.parent_bone = head_bone.name
    obj.matrix_world = world

# Never render the first imported clip blindly: the first clip can be Crouch idle.
idle_action = next((a for a in bpy.data.actions if a.name.lower() == "idle"), None)
if idle_action is None:
    idle_action = next((a for a in bpy.data.actions
                        if "idle" in a.name.lower() and "crouch" not in a.name.lower()), None)
assert idle_action is not None, "A neutral Idle animation is required for the character review render"
armature.animation_data_create()
armature.animation_data.action = idle_action
armature.data.pose_position = "POSE"
preview_frame = int(round(idle_action.frame_range[0]))
scene = bpy.context.scene
scene.frame_set(preview_frame)
bpy.context.view_layer.update()

# Recalculate framing from the posed character, not the bind pose.
depsgraph = bpy.context.evaluated_depsgraph_get()
points = []
for obj in meshes:
    evaluated = obj.evaluated_get(depsgraph)
    points.extend(evaluated.matrix_world @ Vector(corner) for corner in evaluated.bound_box)
minimum = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
maximum = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
center = (minimum + maximum) * 0.5

# Render a review image from the character's true front axis in its idle pose.
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 768
scene.render.resolution_y = 1024
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
scene.world.color = (0.025, 0.032, 0.045)
scene.view_settings.view_transform = "Standard"
scene.view_settings.look = "Medium High Contrast"
scene.view_settings.exposure = 0.65

bpy.ops.object.camera_add(location=center + forward * (3.0 * scale) + up * (0.12 * scale))
camera = bpy.context.object
camera.data.lens = 45
# Keep the preview horizon aligned to the rig's own basis. A global-Y up hint
# can roll a correctly oriented humanoid into an overhead-looking preview after GLB axis conversion.
# A Blender camera's local +Z axis points backward, away from its view.
# The world-space basis therefore uses the rig's +forward vector as camera +Z.
# Negating it creates a reflection (determinant -1), not a valid camera rotation.
camera_basis = Matrix((right, up, forward)).transposed()
camera.rotation_euler = camera_basis.to_euler()
scene.camera = camera

bpy.ops.object.light_add(type="AREA", location=center + right * (2.2 * scale) + forward * (2.6 * scale) + up * (2.7 * scale))
key = bpy.context.object
key.data.energy = 950
key.data.shape = "DISK"
key.data.size = 2.5 * scale
key.rotation_euler = (center - key.location).to_track_quat("-Z", "Y").to_euler()

bpy.ops.object.light_add(type="AREA", location=center - right * (2.0 * scale) - forward * (1.4 * scale) + up * (1.8 * scale))
fill = bpy.context.object
fill.data.energy = 420
fill.data.size = 2.2 * scale
fill.rotation_euler = (center - fill.location).to_track_quat("-Z", "Y").to_euler()

scene.render.filepath = os.path.join(output_dir, "FieldOperator-preview.png")
bpy.ops.render.render(write_still=True)

# Reject blank/dark preview renders instead of uploading them as a valid character review.
preview_image = bpy.data.images.load(scene.render.filepath, check_existing=False)
from array import array
pixel_count = len(preview_image.pixels) // 4
pixel_data = array('f', [0.0]) * (pixel_count * 4)
preview_image.pixels.foreach_get(pixel_data)
print("SHOUTER_PREVIEW_PIXEL_SCAN count=" + str(pixel_count))
luminance_sum = 0.0
luminance_squared_sum = 0.0
for i in range(0, len(pixel_data), 4):
    luminance = (0.2126 * pixel_data[i] +
                 0.7152 * pixel_data[i + 1] +
                 0.0722 * pixel_data[i + 2])
    luminance_sum += luminance
    luminance_squared_sum += luminance * luminance
mean_luminance = luminance_sum / max(pixel_count, 1)
luminance_variance = max(0.0, luminance_squared_sum / max(pixel_count, 1) -
                         mean_luminance * mean_luminance)
luminance_stddev = luminance_variance ** 0.5
bpy.data.images.remove(preview_image)
if luminance_stddev < 0.012:
    raise RuntimeError(
        f"Character preview is effectively blank (luminance stddev={luminance_stddev:.5f})"
    )
print("SHOUTER_CHARACTER_PREVIEW_VALID stddev=" + f"{luminance_stddev:.5f}")

# Keep the selected idle animation active for the exported FBX.
armature.data.pose_position = "POSE"
armature.animation_data.action = idle_action
export_frame = int(round(idle_action.frame_range[0]))
scene.frame_set(export_frame)
bpy.context.view_layer.update()

for obj in (camera, key, fill):
    bpy.data.objects.remove(obj, do_unlink=True)

bpy.ops.object.select_all(action="DESELECT")
for obj in meshes + [armature, mask_backing, mask_checker]:
    obj.select_set(True)
bpy.context.view_layer.objects.active = armature

bpy.ops.export_scene.fbx(
    filepath=fbx_path,
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    global_scale=1.0 / scale,
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z",
    axis_up="Y",
    use_mesh_modifiers=True,
    mesh_smooth_type="FACE",
    use_armature_deform_only=True,
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=True,
    bake_anim_force_startend_keying=True,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
    path_mode="COPY",
    embed_textures=True,
)

assert os.path.isfile(fbx_path) and os.path.getsize(fbx_path) > 1_000_000, "FBX export is missing or unexpectedly small"
report_path = os.path.join(output_dir, "FieldOperator-Blender-report.txt")
with open(report_path, "w", encoding="utf-8") as report:
    report.write("SOURCE=3d-gen-TU + MakeHuman CC0 1.0\n")
    report.write("BLENDER_VERSION=" + bpy.app.version_string + "\n")
    report.write("DIMENSIONS_METRES=" + repr(tuple(dimensions)) + "\n")
    report.write("RIG_RIGHT_WORLD=" + repr(tuple(right)) + "\n")
    report.write("RIG_UP_WORLD=" + repr(tuple(up)) + "\n")
    report.write("RIG_FORWARD_WORLD=" + repr(tuple(forward)) + "\n")
    report.write("PROJECTED_HEIGHT_METRES=" + str(height_world / scale) + "\n")
    report.write("HEIGHT_METRES=" + str(height_world / scale) + "\n")
    report.write("MESH_OBJECTS=" + str(len(meshes)) + "\n")
    report.write("VERTICES=" + str(vertex_count) + "\n")
    report.write("ARMATURE=" + armature.name + "\n")
    report.write("BONES=" + str(len(armature.data.bones)) + "\n")
    report.write("HEAD_BONE=" + head_bone.name + "\n")
    report.write("KEPT_ANIMATIONS=" + repr(kept_actions) + "\n")
    report.write("REMOVED_NON_LOCOMOTION_ANIMATIONS=" + str(len(removed_actions)) + "\n")
    report.write("FACE_MASK=rounded checkerboard visor parented to head bone\n")
    report.write("PREVIEW_ACTION=" + idle_action.name + " FRAME=" + str(preview_frame) + " EXPORT_ACTION=" + idle_action.name + " FRAME=" + str(export_frame) + "\n")
    report.write("FBX_BYTES=" + str(os.path.getsize(fbx_path)) + "\n")

print("SHOUTER_FIELD_OPERATOR_BLENDER_OK")
print("FBX=" + fbx_path)
print("PREVIEW=" + scene.render.filepath)
print("KEPT_ANIMATIONS=" + repr(kept_actions))
