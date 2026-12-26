import bpy
import addon_utils
import os
import math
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

# Build a fitted, curved textile balaclava from the character's head axes.
# The eye slit remains open; the fabric covers the nose, cheeks and lower face.
orientation_matrix = Matrix((right, -forward, up)).transposed()
orientation = orientation_matrix.to_quaternion()

fabric_mat = bpy.data.materials.new("FieldOperator_Balaclava_Matte_Fabric")
fabric_mat.diffuse_color = (0.012, 0.016, 0.018, 1.0)
fabric_mat.use_nodes = True
fabric_bsdf = fabric_mat.node_tree.nodes.get("Principled BSDF")
fabric_bsdf.inputs["Base Color"].default_value = (0.012, 0.016, 0.018, 1.0)
fabric_bsdf.inputs["Metallic"].default_value = 0.0
fabric_bsdf.inputs["Roughness"].default_value = 0.94

def make_fitted_balaclava():
    width = 0.198 * scale
    height = 0.148 * scale
    depth = 0.052 * scale
    u_steps = 64
    v_steps = 44
    u_min, u_max = -1.28, 1.28
    v_min, v_max = -1.30, 1.23
    vertices = []
    for row in range(v_steps + 1):
        v = v_min + (v_max - v_min) * row / v_steps
        for column in range(u_steps + 1):
            u = u_min + (u_max - u_min) * column / u_steps
            x = 0.5 * width * math.sin(u) * math.cos(v)
            y = 0.5 * depth * math.cos(u) * math.cos(v) + 0.0015 * scale
            z = 0.5 * height * math.sin(v)
            point = face_center + right * x + forward * y + up * z
            vertices.append(tuple(point))

    faces = []
    stride = u_steps + 1
    for row in range(v_steps):
        v_center = v_min + (v_max - v_min) * (row + 0.5) / v_steps
        for column in range(u_steps):
            u_center = u_min + (u_max - u_min) * (column + 0.5) / u_steps
            eye_opening = abs(u_center) < 0.82 and 0.16 < v_center < 0.40
            if eye_opening:
                continue
            a = row * stride + column
            b = (row + 1) * stride + column
            c = b + 1
            d = a + 1
            # Front-facing winding: the balaclava's visible surface points along the rig's +forward axis.
            faces.append((a, b, c, d))

    mesh = bpy.data.meshes.new("FieldOperator_Balaclava_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(fabric_mat)
    mesh.update()
    obj = bpy.data.objects.new("FieldOperator_Fitted_Balaclava", mesh)
    bpy.context.collection.objects.link(obj)
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    thickness = obj.modifiers.new("Fine textile thickness", "SOLIDIFY")
    thickness.thickness = 0.0015 * scale
    thickness.offset = -0.25
    world = obj.matrix_world.copy()
    obj.parent = armature
    obj.parent_type = "BONE"
    obj.parent_bone = head_bone.name
    obj.matrix_world = world
    meshes.append(obj)
    return obj

face_balaclava = make_fitted_balaclava()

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

def make_bone_accessory(name, bone, location, dimensions, material, bevel=0.0, rotation=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = rotation if rotation is not None else orientation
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
def normalized_bone_name(bone):
    leaf = bone.name.split(":")[-1].lower()
    return "".join(character for character in leaf if character.isalnum())

# Select only the two palm bones. The GLB armature rest-bone coordinates are
# not in the same effective space as the evaluated skinned hand mesh in this
# source (the previous anchors landed at X=+/-0.739 m while the visible hands
# were near the torso). Derive each glove centre from the evaluated vertices
# actually weighted to that exact palm group instead of using bone.head_local.
palm_names = {"handl", "handr", "lefthand", "righthand", "lhand", "rhand"}
hand_bones = [bone for bone in armature.data.bones if normalized_bone_name(bone) in palm_names]
hand_bone_records = []

def evaluated_skinned_hand_center(hand_bone):
    target = normalized_bone_name(hand_bone)
    weighted_positions = []
    total_weight = 0.0
    for source_mesh in meshes:
        matching_groups = {
            group.index for group in source_mesh.vertex_groups
            if normalized_bone_name(group) == target
        }
        if not matching_groups:
            continue
        evaluated_obj = source_mesh.evaluated_get(depsgraph)
        evaluated_mesh = evaluated_obj.to_mesh()
        try:
            for vertex in evaluated_mesh.vertices:
                weight = sum(
                    membership.weight
                    for membership in vertex.groups
                    if membership.group in matching_groups
                )
                if weight >= 0.20:
                    world_position = evaluated_obj.matrix_world @ vertex.co
                    weighted_positions.append((world_position.copy(), weight))
                    total_weight += weight
        finally:
            evaluated_obj.to_mesh_clear()

    if len(weighted_positions) < 8 or total_weight <= 0.0:
        raise RuntimeError(
            f"No reliable evaluated skinned vertices found for palm bone {hand_bone.name}; "
            "refusing to place a floating glove from a guessed bone origin"
        )

    center = Vector((0.0, 0.0, 0.0))
    for position, weight in weighted_positions:
        center += position * weight
    center /= total_weight
    return center, len(weighted_positions), total_weight

# Build gloves as a material treatment on the character's own skinned hand
# polygons. This keeps every glove vertex on the original deforming hand mesh
# and avoids separate accessory primitives that can drift away from the rig.
hand_surface_records = []
for hand_bone in hand_bones:
    target = normalized_bone_name(hand_bone)
    # Include every descendant finger/thumb bone as well as the palm. The
    # palm group alone covers the wrist and centre of the hand, but leaves
    # finger geometry in the skin material.
    hand_chain_names = {target}
    for candidate in armature.data.bones:
        parent = candidate.parent
        while parent is not None:
            if parent.name == hand_bone.name:
                hand_chain_names.add(normalized_bone_name(candidate))
                break
            parent = parent.parent
    matching_meshes = 0
    assigned_faces = 0
    for source_mesh in list(meshes):
        matching_groups = {
            group.index for group in source_mesh.vertex_groups
            if normalized_bone_name(group) in hand_chain_names
        }
        if not matching_groups or source_mesh.type != "MESH":
            continue
        glove_slot = source_mesh.data.materials.find(glove_mat.name)
        if glove_slot < 0:
            source_mesh.data.materials.append(glove_mat)
            glove_slot = len(source_mesh.data.materials) - 1
        group_weights = []
        for vertex in source_mesh.data.vertices:
            weight = sum(
                membership.weight
                for membership in vertex.groups
                if membership.group in matching_groups
            )
            group_weights.append(weight)
        mesh_face_count = 0
        for polygon in source_mesh.data.polygons:
            weights = [group_weights[index] for index in polygon.vertices]
            # Average weighting includes finger-tip faces whose influence is
            # shared with neighbouring joints, without recolouring forearms.
            if weights and sum(weights) / len(weights) >= 0.22 and max(weights) >= 0.35:
                polygon.material_index = glove_slot
                mesh_face_count += 1
        if mesh_face_count:
            matching_meshes += 1
            assigned_faces += mesh_face_count
    if matching_meshes == 0 or assigned_faces < 4:
        raise RuntimeError(
            f"Could not create a fitted glove surface for {hand_bone.name}; "
            f"matched meshes={matching_meshes}, faces={assigned_faces}"
        )
    hand_surface_records.append((hand_bone.name, sorted(hand_chain_names), matching_meshes, assigned_faces))

assert len(hand_bones) == 2, "Exactly two palm bones are required for left/right tactical gloves"
assert {("Left" if normalized_bone_name(bone) in {"handl", "lefthand", "lhand"} else "Right") for bone in hand_bones} == {"Left", "Right"}, "Left/right palm bones were not both found"
assert all(record[3] >= 4 for record in hand_surface_records), "Both glove surfaces must cover hand polygons"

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
# Blender 5.2 exposes this official Eevee render-sample property.
scene.eevee.taa_render_samples = 24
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

# Turntable views are for silhouette/fit review, so keep them at half resolution
# and use 8 TAA samples instead of the default 64. The hero preview above stays higher quality.
preview_render_path = scene.render.filepath
scene.eevee.taa_render_samples = 8
scene.render.resolution_percentage = 50
for angle_index in range(8):
    angle = math.radians(angle_index * 45.0)
    view_direction = (forward * math.cos(angle) + right * math.sin(angle)).normalized()
    camera_right = up.cross(view_direction).normalized()
    camera_up = view_direction.cross(camera_right).normalized()
    camera.location = center + view_direction * (3.0 * scale) + up * (0.12 * scale)
    camera.rotation_mode = "QUATERNION"
    camera.rotation_quaternion = Matrix((camera_right, camera_up, view_direction)).transposed().to_quaternion()
    scene.render.filepath = os.path.join(output_dir, "FieldOperator-turntable-" + str(angle_index).zfill(2) + ".png")
    bpy.ops.render.render(write_still=True)

scene.render.resolution_percentage = 100
scene.render.filepath = preview_render_path

# Keep the selected idle animation active for the exported FBX.
armature.data.pose_position = "POSE"
armature.animation_data.action = idle_action
export_frame = int(round(idle_action.frame_range[0]))
scene.frame_set(export_frame)
bpy.context.view_layer.update()

for obj in (camera, key, fill):
    bpy.data.objects.remove(obj, do_unlink=True)

bpy.ops.object.select_all(action="DESELECT")
for obj in meshes + [armature]:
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
    report.write("HAND_BONES_AND_GLOVE_ANCHORS=" + repr(hand_bone_records) + "\n")
    report.write("HAND_SURFACE_GLOVE_ASSIGNMENTS=" + repr(hand_surface_records) + "\n")
    report.write("HEAD_BONE=" + head_bone.name + "\n")
    report.write("KEPT_ANIMATIONS=" + repr(kept_actions) + "\n")
    report.write("REMOVED_NON_LOCOMOTION_ANIMATIONS=" + str(len(removed_actions)) + "\n")
    report.write("FACE_MASK=fitted matte textile balaclava with open eye slit, parented to head bone\n")
    report.write("PREVIEW_ACTION=" + idle_action.name + " FRAME=" + str(preview_frame) + " EXPORT_ACTION=" + idle_action.name + " FRAME=" + str(export_frame) + "\n")
    report.write("FBX_BYTES=" + str(os.path.getsize(fbx_path)) + "\n")

print("SHOUTER_FIELD_OPERATOR_BLENDER_OK")
print("FBX=" + fbx_path)
print("PREVIEW=" + scene.render.filepath)
print("KEPT_ANIMATIONS=" + repr(kept_actions))
