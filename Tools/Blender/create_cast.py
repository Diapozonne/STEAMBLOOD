"""Low-poly flat cast for STEAMBLOOD. Run with blender --background --python only."""
import math
import os

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Models", "Cast"))
os.makedirs(ROOT, exist_ok=True)

COLORS = {
    "Brass": (0.72, 0.52, 0.18, 1),
    "Copper": (0.62, 0.28, 0.14, 1),
    "DarkIron": (0.16, 0.16, 0.17, 1),
    "HumanSkin": (0.72, 0.48, 0.36, 1),
    "NeonCyan": (0.15, 0.9, 1, 1),
    "NeonMagenta": (1, 0.15, 0.55, 1),
    "SteamOrange": (1, 0.42, 0.08, 1),
    "Gunmetal": (0.28, 0.3, 0.32, 1),
    "DarkMetal": (0.04, 0.04, 0.045, 1),
    "DarkChrome": (0.22, 0.24, 0.28, 1),
    "HumanEye": (0.85, 0.9, 0.95, 1),
}

MATS = {}


def boot():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 24
    bpy.context.scene.frame_start = 1
    for name, color in COLORS.items():
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = color
        MATS[name] = mat


def wipe_objects():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)
    for arm in list(bpy.data.armatures):
        if arm.users == 0:
            bpy.data.armatures.remove(arm)


def new_mesh(name, mat_name):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(MATS[mat_name])
    return obj, mesh


def finish(obj, mesh, bm):
    for face in bm.faces:
        face.smooth = False
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    return obj


def box(name, center, size, mat, bevel=None):
    obj, mesh = new_mesh(name, mat)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    small = min(abs(size[0]), abs(size[1]), abs(size[2]))
    cut = 0.0 if bevel is None else bevel
    if bevel is None and small >= 0.08:
        cut = small * 0.18
    if cut > 0.001:
        try:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=cut, segments=1, affect="EDGES")
        except Exception:
            pass
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return finish(obj, mesh, bm)


def wedge(name, center, size, mat, waist=0.58):
    obj, mesh = new_mesh(name, mat)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    for vert in bm.verts:
        if vert.co.z < 0:
            vert.co.x *= waist
            vert.co.y *= waist
    small = min(abs(size[0]), abs(size[1]), abs(size[2]))
    if small >= 0.08:
        try:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=small * 0.14, segments=1, affect="EDGES")
        except Exception:
            pass
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return finish(obj, mesh, bm)


def cone(name, center, radius, tip, length, axis, mat, segs=6):
    obj, mesh = new_mesh(name, mat)
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segs,
        radius1=radius,
        radius2=max(0.004, tip),
        depth=length,
    )
    if axis == "X":
        rot = Matrix.Rotation(math.pi / 2, 4, "Y")
    elif axis == "Y":
        rot = Matrix.Rotation(math.pi / 2, 4, "X")
    else:
        rot = Matrix.Identity(4)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=rot)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return finish(obj, mesh, bm)


def cyl(name, center, radius, length, axis, mat, segs=6):
    obj, mesh = new_mesh(name, mat)
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segs,
        radius1=radius,
        radius2=radius,
        depth=length,
    )
    if axis == "X":
        rot = Matrix.Rotation(math.pi / 2, 4, "Y")
    elif axis == "Y":
        rot = Matrix.Rotation(math.pi / 2, 4, "X")
    else:
        rot = Matrix.Identity(4)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=rot)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return finish(obj, mesh, bm)


def sph(name, center, radius, mat):
    obj, mesh = new_mesh(name, mat)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=radius)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return finish(obj, mesh, bm)


def unwrap(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    for poly in obj.data.polygons:
        poly.use_smooth = False


def tris(obj):
    count = 0
    for poly in obj.data.polygons:
        count += max(1, len(poly.vertices) - 2)
    return count


def armature(scale, parts):
    groups = {}
    for bone, _part_name, _kind, center, _dim, _mat in parts:
        c = (center[0] * scale, center[1] * scale, center[2] * scale)
        groups.setdefault(bone, []).append(c)
    parents = {
        "Hips": "Root",
        "Spine": "Hips",
        "Head": "Spine",
        "ArmL": "Spine",
        "ArmR": "Spine",
        "LegL": "Hips",
        "LegR": "Hips",
    }
    spec = [("Root", (0, 0, 0), (0, 0, 0.12 * scale), None)]
    order = ["Hips", "Spine", "Head", "ArmL", "ArmR", "LegL", "LegR"]
    for name in order:
        pts = groups.get(name)
        if not pts:
            continue
        ax = sum(p[0] for p in pts) / len(pts)
        ay = sum(p[1] for p in pts) / len(pts)
        az = sum(p[2] for p in pts) / len(pts)
        spec.append((name, (ax, ay, az), (ax, ay + 0.02, az + 0.16 * scale), parents[name]))
    arm = bpy.data.armatures.new("Armature")
    rig = bpy.data.objects.new("Rig", arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = {}
    for name, head, tail, parent in spec:
        bone = arm.edit_bones.new(name)
        bone.head = head
        bone.tail = tail
        bones[name] = bone
    for name, head, tail, parent in spec:
        if parent and parent in bones:
            bones[name].parent = bones[parent]
        elif parent and "Root" in bones:
            bones[name].parent = bones["Root"]
    bpy.ops.object.mode_set(mode="POSE")
    for pose_bone in rig.pose.bones:
        pose_bone.rotation_mode = "XYZ"
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def bind(obj, rig, bone):
    world = obj.matrix_world.copy()
    obj.parent = rig
    obj.parent_type = "BONE"
    obj.parent_bone = bone
    rest = rig.matrix_world @ rig.data.bones[bone].matrix_local
    obj.matrix_parent_inverse = rest.inverted()
    obj.matrix_world = world


def begin(rig, name):
    action = bpy.data.actions.new(name)
    rig.animation_data_create()
    data = rig.animation_data
    data.action = action
    if hasattr(action, "slots") and hasattr(data, "action_slot"):
        try:
            slot = action.slots.new(id_type="OBJECT", name=rig.name)
            data.action_slot = slot
        except Exception:
            pass
    return action


def key(rig, bone, frame, rot):
    if bone not in rig.pose.bones:
        return
    pose_bone = rig.pose.bones[bone]
    pose_bone.rotation_euler = Euler(rot)
    pose_bone.keyframe_insert(data_path="rotation_euler", frame=frame)


def clip_pose(name, unit):
    s = math.sin(unit * math.pi * 2)
    swing = math.sin(max(0.0, min(1.0, unit)) * math.pi)
    if name == "Idle":
        return {"Spine": (0.04 * s, 0, 0), "Head": (0.02 * s, 0, 0)}
    if name == "Walk":
        return {"Hips": (0.06, 0, 0.05 * s), "ArmL": (0.55 * s, 0, 0), "ArmR": (-0.55 * s, 0, 0), "LegL": (-0.65 * s, 0, 0), "LegR": (0.65 * s, 0, 0)}
    if name == "Run":
        return {"Spine": (0.18, 0, 0), "ArmL": (0.9 * s, 0, 0), "ArmR": (-0.9 * s, 0, 0), "LegL": (-0.95 * s, 0, 0), "LegR": (0.95 * s, 0, 0)}
    if name in ("Attack", "Attack_Fist", "Melee"):
        return {"ArmR": (-1.4 * swing, 0, 0), "Spine": (0.2 * swing, 0, 0)}
    if name in ("Attack_Blade", "Ultimate_Blade"):
        return {"ArmR": (0, 0, -1.2 * swing), "Spine": (0, 0.2 * swing, 0)}
    if name in ("Attack_Rocket", "Fire", "Shoot"):
        return {"ArmR": (-0.7, 0.15 * swing, 0), "Spine": (0.08 * swing, 0, 0)}
    if name in ("Ultimate_Fist", "Ultimate_Rocket"):
        return {"ArmR": (-0.4 + 1.1 * swing, 0, 0.4 * swing), "Spine": (-0.2 * swing, 0, 0)}
    if name == "SwitchChip":
        return {"ArmL": (0.4 * swing, 0, 0.5 * swing), "Head": (0, 0.2 * swing, 0)}
    if name == "Jump":
        return {"Hips": (-0.15, 0, 0), "LegL": (-0.8 * swing, 0, 0), "LegR": (-0.8 * swing, 0, 0), "ArmL": (-0.6, 0, 0), "ArmR": (-0.6, 0, 0)}
    if name == "Dash":
        return {"Spine": (0.55, 0, 0), "Hips": (0.25, 0, 0)}
    if name == "Slide":
        return {"Hips": (1.0, 0, 0), "Spine": (0.4, 0, 0), "Head": (0.3, 0, 0)}
    if name == "WallRun":
        return {"Spine": (0.15, 0, 0.45), "ArmR": (-0.4, 0, 0.3), "LegL": (0.4 * s, 0, 0), "LegR": (-0.4 * s, 0, 0)}
    if name == "Finisher":
        return {"Spine": (-0.5 * swing, 0, 0), "ArmR": (-1.2 * swing, 0, 0)}
    if name == "Rage":
        return {"Spine": (0.08 * math.sin(unit * math.pi * 8), 0, 0.12 * s), "Head": (0, 0.2 * s, 0)}
    if name == "Death":
        return {"Hips": (1.25 * unit, 0, 0), "Head": (0.4 * unit, 0, 0)}
    if name == "Twitch":
        return {"Spine": (0.12 * math.sin(unit * math.pi * 6), 0, 0.2 * s), "Head": (0.15 * s, 0, 0)}
    if name == "PhaseChange":
        return {"Spine": (0.35 * swing, 0, 0), "Head": (-0.2 * swing, 0, 0)}
    if name == "Stomp":
        return {"LegR": (0.2 - 1.1 * swing, 0, 0), "Hips": (0.2 * swing, 0, 0)}
    if name == "Laser":
        return {"ArmR": (-1.1, 0, 0), "ArmL": (-1.1, 0, 0), "Spine": (0.1 * swing, 0, 0)}
    if name == "Hook":
        return {"ArmL": (0, 0.8 * swing, 0), "Spine": (0, 0.15 * swing, 0)}
    if name == "Grab":
        return {"ArmL": (-0.9 * swing, 0.4, 0), "ArmR": (-0.9 * swing, -0.4, 0)}
    if name == "Summon":
        return {"ArmL": (-1.3 * swing, 0, 0.4 * swing), "ArmR": (-1.3 * swing, 0, -0.4 * swing)}
    if name == "Reload":
        return {"ArmL": (-0.5 * swing, 0.4 * swing, 0), "ArmR": (-0.3, 0, 0)}
    if name == "Overheat":
        return {"Spine": (0.1 * math.sin(unit * math.pi * 8), 0, 0), "ArmR": (-0.5, 0.2 * swing, 0)}
    return {"Spine": (0, 0, 0)}


ENEMY_CLIPS = {
    "Idle": 24,
    "Walk": 24,
    "Run": 16,
    "Attack": 12,
    "Shoot": 12,
    "Death": 18,
    "Twitch": 16,
    "PhaseChange": 18,
    "Jump": 12,
    "Stomp": 14,
    "Laser": 16,
    "Hook": 14,
    "Grab": 16,
    "Summon": 16,
}

HAMER_CLIPS = {
    "Idle": 24,
    "Walk": 24,
    "Run": 16,
    "Jump": 14,
    "Dash": 10,
    "Slide": 16,
    "WallRun": 16,
    "Attack_Fist": 12,
    "Attack_Blade": 12,
    "Attack_Rocket": 12,
    "Ultimate_Fist": 16,
    "Ultimate_Blade": 14,
    "Ultimate_Rocket": 16,
    "SwitchChip": 18,
    "Finisher": 16,
    "Rage": 16,
    "Death": 18,
}

WEAPON_CLIPS = {"Fire": 10, "Reload": 18, "Overheat": 16, "Hook": 14}


def animate(rig, clips):
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="POSE")
    for clip_name, frames in clips.items():
        begin(rig, clip_name)
        bpy.context.scene.frame_end = frames
        for frame in range(1, frames + 1):
            unit = 0 if frames <= 1 else (frame - 1) / (frames - 1)
            for bone_name, rot in clip_pose(clip_name, unit).items():
                key(rig, bone_name, frame, rot)
    bpy.ops.object.mode_set(mode="OBJECT")


def export_actor(rig, meshes, path, animated):
    for mesh in meshes:
        unwrap(mesh)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for mesh in meshes:
        mesh.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE", "MESH", "EMPTY"},
        mesh_smooth_type="FACE",
        use_mesh_modifiers=False,
        add_leaf_bones=False,
        bake_anim=animated,
        bake_anim_use_all_actions=animated,
        bake_anim_simplify_factor=0.0,
        axis_forward="-Z",
        axis_up="Y",
    )


def make_part(part_name, kind, center, dim, mat, scale):
    c = (center[0] * scale, center[1] * scale, center[2] * scale)
    if kind == "box":
        size = (dim[0] * scale, dim[1] * scale, dim[2] * scale)
        return box(part_name, c, size, mat)
    if kind == "wedge":
        size = (dim[0] * scale, dim[1] * scale, dim[2] * scale)
        return wedge(part_name, c, size, mat, dim[3] if len(dim) > 3 else 0.58)
    if kind == "cyl":
        return cyl(part_name, c, dim[0] * scale, dim[1] * scale, dim[2], mat, dim[3] if len(dim) > 3 else 8)
    if kind == "cone":
        return cone(part_name, c, dim[0] * scale, dim[4] * scale, dim[1] * scale, dim[2], mat, dim[3] if len(dim) > 3 else 6)
    return sph(part_name, c, dim[0] * scale, mat)


def actor(name, scale, parts, clips):
    wipe_objects()
    rig = armature(scale, parts)
    meshes = []
    total = 0
    for bone, part_name, kind, center, dim, mat in parts:
        obj = make_part(part_name, kind, center, dim, mat, scale)
        bind(obj, rig, bone)
        meshes.append(obj)
        total += tris(obj)
    bpy.context.view_layer.update()
    sample = meshes[0].matrix_world.translation
    animate(rig, clips)
    path = os.path.join(ROOT, name + ".fbx")
    export_actor(rig, meshes, path, True)
    print("CAST", name, "tris", total, "parts", len(meshes), "rest", round(sample.x, 2), round(sample.y, 2), round(sample.z, 2))


def S(scale, parts):
    return parts


def human(scale=1.0):
    return [
        ("Hips", "Pelvis", "box", (0, 0, 0.92), (0.46, 0.36, 0.32), "Brass"),
        ("Spine", "Waist", "box", (0, 0, 1.08), (0.36, 0.32, 0.24), "HumanSkin"),
        ("Spine", "Chest", "wedge", (0, 0, 1.34), (0.78, 0.46, 0.5, 0.52), "HumanSkin"),
        ("Spine", "ShoulderL", "box", (-0.34, 0, 1.46), (0.22, 0.18, 0.14), "Brass"),
        ("Spine", "ShoulderR", "box", (0.34, 0, 1.46), (0.22, 0.18, 0.14), "Brass"),
        ("Head", "Skull", "wedge", (0, 0, 1.7), (0.34, 0.38, 0.34, 0.72), "HumanSkin"),
        ("ArmL", "ArmL", "cone", (-0.46, 0, 1.32), (0.09, 0.28, "Z", 6, 0.06), "HumanSkin"),
        ("ArmR", "ArmR", "cone", (0.46, 0, 1.32), (0.09, 0.28, "Z", 6, 0.06), "HumanSkin"),
        ("ArmL", "ForeL", "cone", (-0.52, 0, 1.02), (0.07, 0.26, "Z", 6, 0.045), "Gunmetal"),
        ("ArmR", "ForeR", "cone", (0.52, 0, 1.02), (0.07, 0.26, "Z", 6, 0.045), "Gunmetal"),
        ("ArmL", "HandL", "wedge", (-0.54, -0.04, 0.84), (0.1, 0.12, 0.08, 0.45), "Gunmetal"),
        ("ArmR", "HandR", "wedge", (0.54, -0.04, 0.84), (0.1, 0.12, 0.08, 0.45), "Gunmetal"),
        ("LegL", "ThighL", "cone", (-0.14, 0, 0.74), (0.11, 0.34, "Z", 6, 0.07), "HumanSkin"),
        ("LegR", "ThighR", "cone", (0.14, 0, 0.74), (0.11, 0.34, "Z", 6, 0.07), "HumanSkin"),
        ("LegL", "ShinL", "cone", (-0.15, 0, 0.4), (0.08, 0.3, "Z", 6, 0.055), "DarkIron"),
        ("LegR", "ShinR", "cone", (0.15, 0, 0.4), (0.08, 0.3, "Z", 6, 0.055), "DarkIron"),
        ("LegL", "BootL", "box", (-0.15, -0.05, 0.1), (0.14, 0.26, 0.12), "Brass"),
        ("LegR", "BootR", "box", (0.15, -0.05, 0.1), (0.14, 0.26, 0.12), "Brass"),
    ]


def hamer_parts():
    parts = human()
    parts.extend([
        ("Head", "PlateL", "box", (-0.1, -0.02, 1.7), (0.16, 0.3, 0.32), "Brass"),
        ("Head", "RivetA", "box", (-0.16, -0.14, 1.78), (0.035, 0.03, 0.035), "Copper"),
        ("Head", "RivetB", "box", (-0.16, -0.14, 1.62), (0.035, 0.03, 0.035), "Copper"),
        ("Head", "Socket", "box", (-0.07, -0.16, 1.7), (0.08, 0.04, 0.08), "DarkMetal"),
        ("Head", "Eye", "cyl", (0.07, -0.16, 1.7), (0.045, 0.03, "Y", 8), "HumanEye"),
        ("Spine", "Seam", "box", (0, -0.16, 1.28), (0.02, 0.02, 0.42), "DarkIron"),
        ("Spine", "Collar", "box", (0, -0.12, 1.5), (0.5, 0.06, 0.06), "Brass"),
        ("ArmL", "RingL", "cyl", (-0.48, 0, 1.18), (0.1, 0.04, "Z", 8), "Brass"),
        ("ArmR", "RingR", "cyl", (0.48, 0, 1.18), (0.1, 0.04, "Z", 8), "Brass"),
        ("ArmL", "ElbowL", "cyl", (-0.5, 0, 1.1), (0.09, 0.04, "X", 8), "Brass"),
        ("ArmR", "ElbowR", "cyl", (0.5, 0, 1.1), (0.09, 0.04, "X", 8), "Brass"),
        ("ArmL", "ToothL", "box", (-0.5, -0.08, 1.16), (0.03, 0.05, 0.04), "Brass"),
        ("ArmR", "ToothR", "box", (0.5, -0.08, 1.16), (0.03, 0.05, 0.04), "Brass"),
        ("ArmL", "ChipL", "box", (-0.58, -0.04, 0.98), (0.04, 0.08, 0.05), "NeonCyan"),
        ("ArmR", "ChipR", "box", (0.58, -0.04, 0.98), (0.04, 0.08, 0.05), "NeonMagenta"),
        ("LegL", "KneeL", "cyl", (-0.15, 0, 0.52), (0.09, 0.04, "X", 8), "Brass"),
        ("LegR", "KneeR", "cyl", (0.15, 0, 0.52), (0.09, 0.04, "X", 8), "Brass"),
        ("LegL", "PadL", "box", (-0.15, -0.1, 0.52), (0.12, 0.04, 0.14), "Brass"),
        ("LegR", "PadR", "box", (0.15, -0.1, 0.52), (0.12, 0.04, 0.14), "Brass"),
        ("Spine", "Neck", "box", (0, 0, 1.54), (0.16, 0.16, 0.1), "HumanSkin"),
        ("Hips", "Belt", "box", (0, -0.02, 0.98), (0.46, 0.08, 0.08), "Brass"),
        ("Spine", "RivetC", "box", (-0.22, -0.16, 1.38), (0.03, 0.03, 0.03), "Copper"),
        ("Spine", "RivetD", "box", (0.22, -0.16, 1.38), (0.03, 0.03, 0.03), "Copper"),
        ("Head", "Jaw", "box", (0.04, -0.16, 1.56), (0.14, 0.04, 0.06), "Brass"),
        ("Head", "Slit", "box", (-0.08, -0.18, 1.66), (0.1, 0.02, 0.02), "DarkMetal"),
        ("Spine", "SeamB", "box", (0.18, -0.2, 1.34), (0.02, 0.02, 0.28), "DarkIron"),
        ("Spine", "SeamC", "box", (-0.18, -0.2, 1.22), (0.02, 0.02, 0.22), "DarkIron"),
        ("ArmL", "ToothL2", "box", (-0.56, -0.02, 1.14), (0.03, 0.04, 0.03), "Brass"),
        ("ArmR", "ToothR2", "box", (0.56, -0.02, 1.14), (0.03, 0.04, 0.03), "Brass"),
        ("ArmL", "CuffL", "cyl", (-0.52, 0, 0.86), (0.08, 0.035, "Z", 8), "Brass"),
        ("ArmR", "CuffR", "cyl", (0.52, 0, 0.86), (0.08, 0.035, "Z", 8), "Brass"),
        ("LegL", "ToothL", "box", (-0.15, -0.1, 0.58), (0.03, 0.04, 0.03), "Brass"),
        ("LegR", "ToothR", "box", (0.15, -0.1, 0.58), (0.03, 0.04, 0.03), "Brass"),
        ("Hips", "Buckle", "box", (0, -0.08, 0.98), (0.08, 0.04, 0.08), "Copper"),
        ("Spine", "Patina", "box", (-0.22, -0.2, 1.46), (0.06, 0.02, 0.1), "Copper"),
    ])
    return parts


def worker_parts():
    parts = [
        ("Hips", "Pelvis", "box", (0, 0, 0.7), (0.55, 0.4, 0.4), "DarkIron"),
        ("Spine", "Body", "wedge", (0, 0, 1.18), (0.82, 0.56, 0.78, 0.7), "Brass"),
        ("Spine", "Boiler", "sph", (0, -0.28, 1.2), (0.28,), "SteamOrange"),
        ("Spine", "Gauge", "cyl", (0.18, -0.32, 1.35), (0.07, 0.03, "Y", 8), "Copper"),
        ("Spine", "RivetA", "box", (-0.22, -0.26, 1.4), (0.04, 0.03, 0.04), "Copper"),
        ("Spine", "RivetB", "box", (0.22, -0.26, 1.0), (0.04, 0.03, 0.04), "Copper"),
        ("Head", "Head", "wedge", (0, 0, 1.64), (0.38, 0.36, 0.34, 0.55), "DarkIron"),
        ("Head", "Brim", "box", (0, -0.12, 1.78), (0.46, 0.22, 0.06), "Brass"),
        ("Head", "EyeL", "box", (-0.08, -0.18, 1.66), (0.07, 0.04, 0.05), "SteamOrange"),
        ("Head", "EyeR", "box", (0.08, -0.18, 1.66), (0.07, 0.04, 0.05), "SteamOrange"),
        ("Spine", "Stack", "cone", (0.28, 0.16, 1.62), (0.09, 0.42, "Z", 6, 0.04), "DarkIron"),
        ("Spine", "Cap", "cyl", (0.28, 0.16, 1.86), (0.07, 0.04, "Z", 8), "Brass"),
        ("Spine", "TubeA", "cyl", (-0.16, -0.34, 1.05), (0.035, 0.28, "Z", 6), "Copper"),
        ("Spine", "TubeB", "cyl", (0.16, -0.34, 1.28), (0.035, 0.22, "Z", 6), "Copper"),
        ("Spine", "GaugeB", "cyl", (-0.2, -0.3, 1.42), (0.05, 0.025, "Y", 8), "Brass"),
        ("Spine", "RivetC", "sph", (-0.28, -0.24, 1.22), (0.035,), "Copper"),
        ("Spine", "RivetD", "sph", (0.28, -0.24, 1.22), (0.035,), "Copper"),
        ("Spine", "RivetE", "sph", (0, -0.3, 0.95), (0.03,), "Copper"),
        ("ArmL", "ArmL", "cone", (-0.46, 0, 1.16), (0.1, 0.58, "Z", 6, 0.06), "Gunmetal"),
        ("ArmR", "ArmR", "cone", (0.46, 0, 1.16), (0.1, 0.58, "Z", 6, 0.06), "Gunmetal"),
        ("ArmL", "HandL", "wedge", (-0.48, -0.08, 0.86), (0.16, 0.18, 0.12, 0.4), "Brass"),
        ("ArmR", "HandR", "wedge", (0.48, -0.08, 0.86), (0.16, 0.18, 0.12, 0.4), "Brass"),
        ("ArmL", "PipeL", "cyl", (-0.48, -0.1, 1.25), (0.04, 0.35, "Y", 6), "Copper"),
        ("ArmR", "PipeR", "cyl", (0.48, -0.1, 1.25), (0.04, 0.35, "Y", 6), "Copper"),
        ("ArmL", "BandL", "cyl", (-0.48, 0, 1.28), (0.11, 0.04, "Z", 8), "Brass"),
        ("ArmR", "BandR", "cyl", (0.48, 0, 1.28), (0.11, 0.04, "Z", 8), "Brass"),
        ("LegL", "LegL", "cone", (-0.18, 0, 0.36), (0.12, 0.52, "Z", 6, 0.07), "DarkIron"),
        ("LegR", "LegR", "cone", (0.18, 0, 0.36), (0.12, 0.52, "Z", 6, 0.07), "DarkIron"),
        ("LegL", "BootL", "box", (-0.18, -0.06, 0.08), (0.16, 0.28, 0.12), "Brass"),
        ("LegR", "BootR", "box", (0.18, -0.06, 0.08), (0.16, 0.28, 0.12), "Brass"),
    ]
    return parts


def hound_parts():
    return [
        ("Spine", "Body", "wedge", (0, 0.04, 0.58), (0.42, 0.86, 0.36, 0.62), "DarkIron"),
        ("Spine", "GearBack", "cyl", (0, 0.08, 0.76), (0.16, 0.05, "Z", 8), "Brass"),
        ("Spine", "GearBack2", "cyl", (-0.14, 0.06, 0.7), (0.1, 0.04, "Z", 8), "Copper"),
        ("Spine", "GearBack3", "cyl", (0.14, 0.06, 0.7), (0.1, 0.04, "Z", 8), "Copper"),
        ("Spine", "GearBack4", "cyl", (0, 0.1, 0.62), (0.08, 0.035, "Y", 8), "Brass"),
        ("Head", "Head", "wedge", (0, -0.38, 0.64), (0.3, 0.36, 0.26, 0.5), "Gunmetal"),
        ("Head", "Snout", "cone", (0, -0.62, 0.56), (0.1, 0.28, "Y", 6, 0.035), "DarkIron"),
        ("Head", "Maw", "wedge", (0, -0.58, 0.48), (0.16, 0.18, 0.08, 0.35), "DarkMetal"),
        ("Head", "Tooth", "box", (0, -0.7, 0.5), (0.04, 0.06, 0.05), "Brass"),
        ("Head", "Eye", "box", (0.08, -0.5, 0.72), (0.05, 0.03, 0.04), "SteamOrange"),
        ("Head", "Antenna", "cyl", (-0.06, -0.4, 0.84), (0.015, 0.22, "Z", 5), "Brass"),
        ("Head", "AntennaB", "cyl", (0.08, -0.36, 0.8), (0.012, 0.16, "Z", 5), "Copper"),
        ("ArmL", "LegFL", "cone", (-0.2, -0.24, 0.32), (0.07, 0.4, "Z", 6, 0.035), "Brass"),
        ("ArmR", "LegFR", "cone", (0.2, -0.24, 0.32), (0.07, 0.4, "Z", 6, 0.035), "Brass"),
        ("LegL", "LegBL", "cone", (-0.2, 0.24, 0.32), (0.07, 0.4, "Z", 6, 0.035), "Brass"),
        ("LegR", "LegBR", "cone", (0.2, 0.24, 0.32), (0.07, 0.4, "Z", 6, 0.035), "Brass"),
        ("Spine", "Tail", "cone", (0, 0.48, 0.62), (0.02, 0.32, "Y", 6, 0.07), "DarkIron"),
        ("ArmL", "GearFL", "cyl", (-0.18, -0.22, 0.48), (0.09, 0.04, "X", 8), "Copper"),
        ("ArmR", "GearFR", "cyl", (0.18, -0.22, 0.48), (0.09, 0.04, "X", 8), "Copper"),
        ("LegL", "GearBL", "cyl", (-0.18, 0.22, 0.48), (0.09, 0.04, "X", 8), "Copper"),
        ("LegR", "GearBR", "cyl", (0.18, 0.22, 0.48), (0.09, 0.04, "X", 8), "Copper"),
    ]


def soldier_parts():
    return [
        ("Hips", "Pelvis", "box", (0, 0, 0.78), (0.42, 0.32, 0.28), "DarkChrome"),
        ("Spine", "Body", "cyl", (0, 0, 1.2), (0.28, 0.72, "Z", 8), "DarkChrome"),
        ("Spine", "Plate", "box", (0, -0.24, 1.22), (0.38, 0.06, 0.46), "DarkIron"),
        ("Spine", "Strip", "box", (0, -0.28, 1.22), (0.08, 0.03, 0.55), "NeonCyan"),
        ("Spine", "StripB", "box", (0.22, -0.12, 1.15), (0.03, 0.04, 0.42), "NeonMagenta"),
        ("Spine", "Cable", "cyl", (-0.22, 0.08, 1.05), (0.025, 0.48, "Z", 6), "DarkIron"),
        ("Spine", "CableB", "cyl", (0.18, 0.12, 1.38), (0.02, 0.36, "Z", 5), "Gunmetal"),
        ("Spine", "PauldronL", "box", (-0.34, 0, 1.5), (0.22, 0.16, 0.12), "DarkChrome"),
        ("Spine", "PauldronR", "box", (0.34, 0, 1.5), (0.22, 0.16, 0.12), "DarkChrome"),
        ("Spine", "RibA", "box", (0, -0.26, 1.38), (0.42, 0.03, 0.045), "Gunmetal"),
        ("Spine", "RibB", "box", (0, -0.26, 1.12), (0.42, 0.03, 0.045), "Gunmetal"),
        ("Spine", "RibC", "box", (0, -0.26, 0.96), (0.34, 0.03, 0.04), "Gunmetal"),
        ("Head", "Skull", "wedge", (0, 0, 1.72), (0.34, 0.32, 0.32, 0.62), "DarkChrome"),
        ("Head", "Led", "box", (0, -0.18, 1.7), (0.2, 0.04, 0.045), "NeonCyan"),
        ("Head", "Brow", "box", (0, -0.12, 1.84), (0.32, 0.08, 0.06), "DarkIron"),
        ("Head", "Vent", "box", (0.1, 0.12, 1.7), (0.06, 0.04, 0.12), "DarkMetal"),
        ("ArmL", "ArmL", "cyl", (-0.46, 0, 1.18), (0.07, 0.5, "Z", 6), "DarkChrome"),
        ("ArmR", "ArmR", "cyl", (0.46, 0, 1.18), (0.07, 0.5, "Z", 6), "DarkChrome"),
        ("ArmL", "BandL", "cyl", (-0.46, 0, 1.02), (0.09, 0.05, "Z", 8), "NeonMagenta"),
        ("ArmR", "BandR", "cyl", (0.46, 0, 1.02), (0.09, 0.05, "Z", 8), "NeonCyan"),
        ("LegL", "LegL", "cone", (-0.14, 0, 0.38), (0.1, 0.5, "Z", 6, 0.06), "DarkChrome"),
        ("LegR", "LegR", "cone", (0.14, 0, 0.38), (0.1, 0.5, "Z", 6, 0.06), "DarkChrome"),
        ("LegL", "KneeL", "box", (-0.14, -0.08, 0.5), (0.12, 0.04, 0.1), "NeonCyan"),
        ("LegR", "KneeR", "box", (0.14, -0.08, 0.5), (0.12, 0.04, 0.1), "NeonMagenta"),
        ("LegL", "BootL", "box", (-0.14, -0.02, 0.1), (0.16, 0.2, 0.14), "DarkIron"),
        ("LegR", "BootR", "box", (0.14, -0.02, 0.1), (0.16, 0.2, 0.14), "DarkIron"),
        ("Spine", "HipRing", "cyl", (0, 0, 0.95), (0.32, 0.05, "Z", 8), "NeonCyan"),
        ("Spine", "Pack", "box", (0, 0.2, 1.28), (0.22, 0.14, 0.32), "DarkIron"),
        ("Head", "CheekL", "box", (-0.14, -0.12, 1.62), (0.06, 0.04, 0.1), "NeonMagenta"),
        ("Head", "CheekR", "box", (0.14, -0.12, 1.62), (0.06, 0.04, 0.1), "NeonCyan"),
        ("ArmL", "WireL", "cyl", (-0.5, -0.06, 1.15), (0.02, 0.32, "Z", 5), "DarkIron"),
        ("ArmR", "WireR", "cyl", (0.5, -0.06, 1.15), (0.02, 0.32, "Z", 5), "DarkIron"),
    ]


def drone_parts():
    return [
        ("Spine", "Body", "sph", (0, 0, 0.42), (0.22,), "DarkChrome"),
        ("Spine", "Ring", "cyl", (0, 0, 0.42), (0.26, 0.04, "Y", 8), "DarkIron"),
        ("Head", "Led", "box", (0, -0.2, 0.44), (0.08, 0.03, 0.08), "NeonCyan"),
        ("Head", "Antenna", "cyl", (-0.06, 0, 0.66), (0.015, 0.16, "Z", 5), "Brass"),
        ("Head", "AntennaB", "cyl", (0.08, 0.02, 0.64), (0.012, 0.12, "Z", 5), "NeonCyan"),
        ("ArmL", "WingL", "box", (-0.38, 0, 0.46), (0.34, 0.06, 0.1), "DarkChrome"),
        ("ArmR", "WingR", "box", (0.38, 0, 0.46), (0.34, 0.06, 0.1), "DarkChrome"),
        ("LegL", "WingBL", "box", (-0.28, 0.16, 0.34), (0.28, 0.12, 0.045), "NeonCyan"),
        ("LegR", "WingBR", "box", (0.28, 0.16, 0.34), (0.28, 0.12, 0.045), "NeonCyan"),
        ("Spine", "RingB", "cyl", (0, 0, 0.42), (0.18, 0.035, "Z", 8), "NeonCyan"),
        ("ArmL", "StrutL", "box", (-0.22, 0, 0.44), (0.1, 0.04, 0.08), "Brass"),
        ("ArmR", "StrutR", "box", (0.22, 0, 0.44), (0.1, 0.04, 0.08), "Brass"),
        ("Head", "Lens", "cyl", (0, -0.22, 0.44), (0.05, 0.02, "Y", 8), "NeonCyan"),
        ("Spine", "Fin", "box", (0, 0.18, 0.4), (0.08, 0.16, 0.05), "DarkIron"),
    ]


def discharger_parts():
    return [
        ("Spine", "Body", "wedge", (0, 0, 1.2), (0.78, 0.55, 0.85, 0.62), "DarkChrome"),
        ("Spine", "CoilL", "cyl", (-0.32, 0, 1.55), (0.12, 0.18, "Z", 8), "Copper"),
        ("Spine", "CoilR", "cyl", (0.32, 0, 1.55), (0.12, 0.18, "Z", 8), "Copper"),
        ("Spine", "WindL", "cyl", (-0.32, 0, 1.48), (0.15, 0.03, "Z", 8), "NeonCyan"),
        ("Spine", "WindR", "cyl", (0.32, 0, 1.62), (0.15, 0.03, "Z", 8), "NeonCyan"),
        ("Spine", "Cable", "cyl", (0, 0.12, 1.15), (0.025, 0.55, "Y", 5), "Gunmetal"),
        ("Spine", "CableB", "cyl", (-0.2, 0.08, 1.3), (0.02, 0.4, "Z", 5), "DarkIron"),
        ("Spine", "CableC", "cyl", (0.2, 0.08, 1.05), (0.02, 0.35, "Z", 5), "DarkIron"),
        ("Head", "Head", "wedge", (0, 0, 1.68), (0.32, 0.28, 0.28, 0.6), "DarkChrome"),
        ("Head", "Led", "box", (0, -0.13, 1.68), (0.12, 0.03, 0.04), "NeonCyan"),
        ("ArmL", "ArmL", "cyl", (-0.55, 0, 1.1), (0.08, 0.5, "Z", 6), "DarkChrome"),
        ("ArmR", "ArmR", "cyl", (0.55, 0, 1.1), (0.08, 0.5, "Z", 6), "DarkChrome"),
        ("ArmL", "OrbL", "sph", (-0.55, -0.05, 0.78), (0.14,), "NeonCyan"),
        ("ArmR", "OrbR", "sph", (0.55, -0.05, 0.78), (0.14,), "NeonCyan"),
        ("LegL", "LegL", "cone", (-0.18, 0, 0.38), (0.12, 0.58, "Z", 6, 0.07), "DarkIron"),
        ("LegR", "LegR", "cone", (0.18, 0, 0.38), (0.12, 0.58, "Z", 6, 0.07), "DarkIron"),
        ("Spine", "WindL2", "cyl", (-0.32, 0, 1.38), (0.16, 0.035, "Z", 8), "NeonCyan"),
        ("Spine", "WindR2", "cyl", (0.32, 0, 1.7), (0.16, 0.035, "Z", 8), "NeonCyan"),
        ("Spine", "Plate", "box", (0, -0.28, 1.15), (0.5, 0.06, 0.4), "DarkIron"),
        ("ArmL", "BandL", "cyl", (-0.55, 0, 1.25), (0.11, 0.04, "Z", 8), "NeonCyan"),
        ("ArmR", "BandR", "cyl", (0.55, 0, 1.25), (0.11, 0.04, "Z", 8), "NeonCyan"),
        ("Spine", "Pack", "box", (0, 0.22, 1.35), (0.22, 0.12, 0.28), "DarkChrome"),
    ]


def feral_parts(elite):
    parts = [
        ("Spine", "Body", "wedge", (0.04, 0, 1.0), (0.48, 0.4, 0.9, 0.45), "DarkIron"),
        ("Spine", "Board", "box", (0.02, -0.16, 1.45), (0.22, 0.04, 0.1), "SteamOrange"),
        ("Head", "EyeLive", "box", (-0.08, -0.18, 1.35), (0.07, 0.04, 0.07), "SteamOrange"),
        ("Head", "EyeDead", "box", (0.1, -0.16, 1.32), (0.08, 0.05, 0.06), "DarkMetal"),
        ("ArmL", "WireA", "cyl", (-0.28, 0.05, 1.2), (0.02, 0.35, "Z", 5), "NeonCyan"),
        ("ArmR", "WireB", "cyl", (0.26, -0.05, 1.05), (0.02, 0.4, "Z", 5), "Copper"),
        ("LegL", "LegL", "box", (-0.12, 0, 0.28), (0.12, 0.12, 0.45), "Gunmetal"),
        ("LegR", "LegR", "box", (0.14, 0.04, 0.26), (0.12, 0.12, 0.42), "Gunmetal"),
    ]
    if elite:
        parts.extend([
            ("Spine", "WireC", "cyl", (0.05, 0.12, 1.25), (0.018, 0.45, "Y", 5), "NeonMagenta"),
            ("Head", "Spark", "box", (0.16, -0.1, 1.5), (0.05, 0.05, 0.05), "NeonCyan"),
        ])
    return parts


def hybrid_parts(ally):
    parts = human()
    parts.extend([
        ("Spine", "Seam", "box", (0, -0.18, 1.28), (0.46, 0.05, 0.08), "HumanEye"),
        ("ArmL", "SteamArm", "cyl", (-0.5, 0, 1.15), (0.09, 0.4, "Z", 6), "Brass"),
        ("ArmR", "CyberArm", "box", (0.5, 0, 1.15), (0.12, 0.12, 0.4), "Gunmetal"),
        ("ArmR", "Neon", "box", (0.5, -0.08, 1.15), (0.04, 0.02, 0.32), "NeonCyan"),
        ("Spine", "PlateL", "box", (-0.16, -0.14, 1.25), (0.2, 0.05, 0.28), "Brass"),
        ("Spine", "PlateR", "box", (0.16, -0.14, 1.25), (0.2, 0.05, 0.28), "DarkIron"),
    ])
    if ally:
        parts.append(("Spine", "AllyStripe", "box", (0, -0.2, 1.15), (0.5, 0.02, 0.06), "NeonCyan"))
    return parts


def giant_parts(kind):
    brass = kind == "steam"
    parts = [
        ("Hips", "Hull", "box", (0, 0, 1.35), (1.3, 0.9, 1.5), "Brass" if brass else "Gunmetal"),
        ("Spine", "Torso", "wedge", (0, 0, 2.2), (1.6, 1.05, 1.2, 0.62), "DarkIron"),
        ("Head", "Head", "wedge", (0, -0.12, 2.9), (0.78, 0.62, 0.58, 0.55), "Gunmetal"),
        ("ArmL", "ArmL", "box", (-1.05, 0, 2.0), (0.35, 0.35, 1.1), "Brass" if brass else "DarkIron"),
        ("ArmR", "ArmR", "box", (1.05, 0, 2.0), (0.35, 0.35, 1.1), "Brass" if brass else "DarkIron"),
        ("LegL", "LegL", "box", (-0.45, 0, 0.55), (0.4, 0.4, 0.9), "DarkIron"),
        ("LegR", "LegR", "box", (0.45, 0, 0.55), (0.4, 0.4, 0.9), "DarkIron"),
        ("LegL", "KneeL", "cyl", (-0.45, -0.15, 0.95), (0.22, 0.1, "X", 8), "SteamOrange" if brass else "NeonCyan"),
        ("LegR", "KneeR", "cyl", (0.45, -0.15, 0.95), (0.22, 0.1, "X", 8), "SteamOrange" if brass else "NeonCyan"),
        ("Spine", "BackVent", "box", (0, 0.42, 2.2), (0.45, 0.12, 0.35), "SteamOrange" if kind != "cyber" else "NeonCyan"),
    ]
    if kind == "hybrid":
        parts.append(("Spine", "Seam", "box", (0, -0.48, 2.1), (0.7, 0.06, 0.12), "HumanEye"))
    return parts


def kotel_parts():
    return [
        ("Spine", "Body", "wedge", (0, 0, 1.75), (1.9, 1.25, 2.15, 0.72), "DarkIron"),
        ("Spine", "Boiler", "sph", (0, -0.72, 1.75), (0.62,), "SteamOrange"),
        ("Spine", "TubeA", "cyl", (-0.35, -0.78, 1.35), (0.06, 0.55, "Z", 6), "Copper"),
        ("Spine", "TubeB", "cyl", (0.35, -0.78, 2.05), (0.06, 0.5, "Z", 6), "Copper"),
        ("Spine", "Gauge", "cyl", (0.28, -0.95, 2.15), (0.12, 0.04, "Y", 8), "Brass"),
        ("Spine", "GaugeB", "cyl", (-0.28, -0.9, 1.45), (0.1, 0.035, "Y", 8), "Copper"),
        ("Head", "EyeL", "box", (-0.28, -0.62, 2.4), (0.14, 0.05, 0.16), "SteamOrange"),
        ("Head", "EyeR", "box", (0.28, -0.62, 2.4), (0.14, 0.05, 0.16), "SteamOrange"),
        ("Head", "Brow", "box", (0, -0.55, 2.7), (0.9, 0.12, 0.16), "Brass"),
        ("ArmL", "ArmL", "cyl", (-1.15, 0, 1.6), (0.18, 1.3, "Z", 8), "Brass"),
        ("ArmR", "ArmR", "cyl", (1.15, 0, 1.6), (0.18, 1.3, "Z", 8), "Brass"),
        ("ArmL", "BandL", "cyl", (-1.15, 0, 1.9), (0.24, 0.08, "Z", 8), "Copper"),
        ("ArmR", "BandR", "cyl", (1.15, 0, 1.9), (0.24, 0.08, "Z", 8), "Copper"),
        ("Spine", "RivetA", "sph", (-0.62, -0.58, 2.25), (0.06,), "Copper"),
        ("Spine", "RivetB", "sph", (0.62, -0.58, 2.25), (0.06,), "Copper"),
        ("Spine", "RivetC", "sph", (-0.62, -0.58, 1.35), (0.06,), "Copper"),
        ("Spine", "RivetD", "sph", (0.62, -0.58, 1.35), (0.06,), "Copper"),
        ("Spine", "RivetE", "sph", (0, -0.6, 2.55), (0.05,), "Brass"),
        ("LegL", "LegL", "box", (-0.45, 0, 0.4), (0.4, 0.4, 0.7), "Gunmetal"),
        ("LegR", "LegR", "box", (0.45, 0, 0.4), (0.4, 0.4, 0.7), "Gunmetal"),
        ("Spine", "Plate", "box", (0, -0.62, 1.7), (1.15, 0.08, 1.35), "Brass"),
        ("Spine", "PlateB", "box", (0, -0.55, 2.15), (0.9, 0.06, 0.14), "DarkIron"),
        ("Spine", "PlateC", "box", (0, -0.55, 1.25), (0.9, 0.06, 0.14), "DarkIron"),
        ("Spine", "RibL", "box", (-0.78, -0.35, 1.7), (0.08, 0.1, 1.45), "Brass"),
        ("Spine", "RibR", "box", (0.78, -0.35, 1.7), (0.08, 0.1, 1.45), "Brass"),
        ("Spine", "Stack", "cyl", (0.55, -0.15, 2.45), (0.1, 0.4, "Z", 8), "DarkIron"),
        ("Spine", "StackB", "cyl", (-0.55, -0.15, 2.45), (0.1, 0.4, "Z", 8), "DarkIron"),
        ("Spine", "Collar", "cyl", (0, 0, 2.6), (0.38, 0.1, "Z", 8), "Brass"),
        ("ArmL", "CuffL", "cyl", (-1.15, 0, 1.15), (0.26, 0.08, "Z", 8), "DarkIron"),
        ("ArmR", "CuffR", "cyl", (1.15, 0, 1.15), (0.26, 0.08, "Z", 8), "DarkIron"),
        ("LegL", "KneePadL", "box", (-0.45, -0.24, 0.72), (0.32, 0.08, 0.18), "Brass"),
        ("LegR", "KneePadR", "box", (0.45, -0.24, 0.72), (0.32, 0.08, 0.18), "Brass"),
        ("Spine", "Valve", "sph", (0.72, -0.4, 2.15), (0.14,), "SteamOrange"),
        ("Spine", "ValveB", "sph", (-0.72, -0.4, 1.4), (0.14,), "SteamOrange"),
        ("Spine", "ValveC", "sph", (0, -0.85, 2.05), (0.11,), "Copper"),
        ("Spine", "BoltA", "box", (-0.35, -0.98, 1.95), (0.07, 0.04, 0.07), "Copper"),
        ("Spine", "BoltB", "box", (0.35, -0.98, 1.55), (0.07, 0.04, 0.07), "Copper"),
    ]


def generator_parts():
    return [
        ("Spine", "Body", "wedge", (0, 0, 1.7), (1.7, 1.15, 2.15, 0.7), "DarkChrome"),
        ("Spine", "Core", "sph", (0, 0.72, 1.85), (0.55,), "NeonCyan"),
        ("Spine", "CoreRing", "cyl", (0, 0.95, 1.85), (0.62, 0.08, "Y", 8), "DarkIron"),
        ("Head", "EyeL", "box", (-0.22, -0.52, 2.35), (0.12, 0.04, 0.1), "NeonCyan"),
        ("Head", "EyeR", "box", (0.22, -0.52, 2.35), (0.12, 0.04, 0.1), "NeonMagenta"),
        ("Head", "Brow", "box", (0, -0.48, 2.6), (0.8, 0.1, 0.12), "DarkIron"),
        ("ArmL", "ArmL", "cyl", (-1.05, 0, 1.55), (0.16, 1.2, "Z", 8), "DarkChrome"),
        ("ArmR", "ArmR", "cyl", (1.05, 0, 1.55), (0.16, 1.2, "Z", 8), "DarkChrome"),
        ("ArmL", "OrbL", "sph", (-1.05, -0.1, 0.85), (0.22,), "NeonCyan"),
        ("ArmR", "OrbR", "sph", (1.05, -0.1, 0.85), (0.22,), "NeonMagenta"),
        ("Spine", "Cable", "cyl", (0.4, 0.15, 1.45), (0.04, 0.85, "Z", 6), "DarkIron"),
        ("Spine", "CableB", "cyl", (-0.4, 0.12, 1.7), (0.035, 0.7, "Z", 6), "Gunmetal"),
        ("Spine", "CableC", "cyl", (0.15, 0.2, 2.15), (0.03, 0.45, "Y", 5), "NeonCyan"),
        ("LegL", "LegL", "box", (-0.4, 0, 0.4), (0.35, 0.35, 0.7), "DarkIron"),
        ("LegR", "LegR", "box", (0.4, 0, 0.4), (0.35, 0.35, 0.7), "DarkIron"),
        ("Spine", "Plate", "box", (0, -0.55, 1.65), (1.05, 0.08, 1.3), "DarkIron"),
        ("Spine", "PlateB", "box", (0, -0.48, 2.15), (0.7, 0.06, 0.12), "NeonMagenta"),
        ("Spine", "RibL", "box", (-0.68, -0.3, 1.65), (0.08, 0.08, 1.3), "DarkChrome"),
        ("Spine", "RibR", "box", (0.68, -0.3, 1.65), (0.08, 0.08, 1.3), "DarkChrome"),
        ("Spine", "Coil", "cyl", (0.45, 0.35, 2.2), (0.12, 0.28, "Z", 8), "NeonCyan"),
        ("Spine", "CoilB", "cyl", (-0.45, 0.35, 2.2), (0.12, 0.28, "Z", 8), "NeonMagenta"),
        ("Spine", "Collar", "cyl", (0, 0, 2.55), (0.34, 0.08, "Z", 8), "DarkIron"),
        ("ArmL", "CuffL", "cyl", (-1.05, 0, 1.15), (0.22, 0.08, "Z", 8), "NeonCyan"),
        ("ArmR", "CuffR", "cyl", (1.05, 0, 1.15), (0.22, 0.08, "Z", 8), "NeonMagenta"),
        ("Spine", "Node", "sph", (0.55, -0.35, 2.35), (0.12,), "NeonCyan"),
        ("Spine", "NodeB", "sph", (-0.55, -0.35, 1.2), (0.12,), "NeonMagenta"),
        ("Spine", "Bulb", "sph", (0, 0.15, 2.45), (0.16,), "NeonCyan"),
        ("Head", "Lamp", "sph", (0, -0.4, 2.7), (0.14,), "NeonCyan"),
        ("Spine", "PanelD", "box", (0, 0.55, 1.7), (0.9, 0.08, 1.0), "DarkIron"),
        ("Spine", "PanelE", "box", (0.25, 0.42, 1.15), (0.35, 0.06, 0.22), "NeonCyan"),
        ("Head", "Chin", "box", (0, -0.55, 2.15), (0.45, 0.06, 0.1), "DarkChrome"),
        ("Spine", "Hose", "cyl", (0.25, 0.35, 1.45), (0.05, 0.7, "Y", 6), "DarkIron"),
        ("LegL", "KneeL", "box", (-0.4, -0.2, 0.7), (0.28, 0.06, 0.14), "NeonCyan"),
        ("LegR", "KneeR", "box", (0.4, -0.2, 0.7), (0.28, 0.06, 0.14), "NeonMagenta"),
    ]


def executioner_parts():
    return [
        ("Spine", "Armor", "box", (0, 0, 2.0), (2.2, 1.4, 2.4), "DarkIron"),
        ("Head", "Helm", "wedge", (0, -0.18, 3.4), (1.15, 0.9, 0.8, 0.55), "Copper"),
        ("Spine", "BackPlate", "box", (0, 0.85, 2.15), (1.2, 0.35, 1.3), "Brass"),
        ("ArmL", "PressL", "box", (-1.45, -0.2, 1.7), (0.45, 0.7, 0.9), "Gunmetal"),
        ("ArmR", "PressR", "box", (1.45, -0.2, 1.7), (0.45, 0.7, 0.9), "Gunmetal"),
        ("ArmL", "HookL", "box", (-1.55, -0.55, 2.3), (0.12, 0.45, 0.7), "Brass"),
        ("ArmR", "HookR", "box", (1.55, -0.55, 2.3), (0.12, 0.45, 0.7), "Brass"),
        ("ArmL", "SawL", "cyl", (-1.35, -0.4, 1.15), (0.38, 0.08, "Y", 8), "Copper"),
        ("ArmR", "SawR", "cyl", (1.35, -0.4, 1.15), (0.38, 0.08, "Y", 8), "Copper"),
        ("LegL", "LegL", "box", (-0.55, 0, 0.55), (0.5, 0.5, 1.0), "DarkIron"),
        ("LegR", "LegR", "box", (0.55, 0, 0.55), (0.5, 0.5, 1.0), "DarkIron"),
    ]


def almight_parts():
    return [
        ("Spine", "Hull", "wedge", (0, 0, 2.45), (2.6, 1.7, 2.7, 0.58), "Gunmetal"),
        ("Spine", "Core", "sph", (0, -0.2, 2.4), (0.7,), "NeonCyan"),
        ("Head", "Brow", "box", (0, -0.7, 3.5), (1.6, 0.25, 0.35), "DarkIron"),
        ("ArmL", "GunL", "box", (-1.7, -0.3, 2.3), (0.4, 0.4, 1.4), "DarkIron"),
        ("ArmR", "GunR", "box", (1.7, -0.3, 2.3), (0.4, 0.4, 1.4), "DarkIron"),
        ("ArmL", "MuzzleL", "cyl", (-1.7, -0.55, 1.7), (0.16, 0.35, "Y", 6), "NeonCyan"),
        ("ArmR", "MuzzleR", "cyl", (1.7, -0.55, 1.7), (0.16, 0.35, "Y", 6), "NeonCyan"),
        ("LegL", "LegL", "box", (-0.6, 0, 0.6), (0.55, 0.5, 1.1), "Gunmetal"),
        ("LegR", "LegR", "box", (0.6, 0, 0.6), (0.55, 0.5, 1.1), "Gunmetal"),
    ]


def tilt(obj, degrees):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    if not bm.verts:
        bm.free()
        return
    center = sum((vert.co for vert in bm.verts), Vector()) / len(bm.verts)
    bmesh.ops.rotate(
        bm,
        verts=bm.verts,
        cent=center,
        matrix=Matrix.Rotation(math.radians(degrees), 4, "X"),
    )
    bm.to_mesh(obj.data)
    bm.free()


def gun_box(name, center, size, mat):
    small = min(size)
    return box(name, center, size, mat, bevel=max(0.004, small * 0.16))


def static_weapon(name, meshes):
    total = 0
    for obj in meshes:
        unwrap(obj)
        total += tris(obj)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    path = os.path.join(ROOT, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        mesh_smooth_type="FACE",
        use_mesh_modifiers=False,
        bake_anim=False,
        axis_forward="-Z",
        axis_up="Y",
    )
    print("CAST", name, "tris", total, "parts", len(meshes))


def build_pistol():
    x = 0.24
    grip = gun_box("Grip", (x, -0.2, -0.24), (0.05, 0.055, 0.13), "Brass")
    tilt(grip, -24)
    return [
        grip,
        gun_box("Frame", (x, -0.34, -0.145), (0.055, 0.18, 0.05), "Gunmetal"),
        gun_box("Slide", (x, -0.36, -0.1), (0.046, 0.22, 0.038), "DarkIron"),
        cyl("Barrel", (x, -0.5, -0.118), 0.014, 0.16, "Y", "DarkIron", 10),
        gun_box("Muzzle", (x, -0.59, -0.118), (0.028, 0.02, 0.028), "SteamOrange"),
        gun_box("Sight", (x, -0.28, -0.072), (0.012, 0.028, 0.02), "Brass"),
        gun_box("Hammer", (x, -0.22, -0.09), (0.02, 0.025, 0.04), "Copper"),
        gun_box("Guard", (x, -0.3, -0.175), (0.036, 0.07, 0.012), "Brass"),
        cyl("Gauge", (x + 0.03, -0.32, -0.12), 0.016, 0.012, "X", "SteamOrange", 8),
        gun_box("Rivet", (x + 0.02, -0.4, -0.1), (0.012, 0.012, 0.012), "Copper"),
        gun_box("Mag", (x, -0.3, -0.22), (0.04, 0.045, 0.09), "DarkIron"),
        gun_box("Front", (x, -0.5, -0.096), (0.01, 0.016, 0.018), "Brass"),
    ]


def build_rifle():
    x = 0.2
    grip = gun_box("Grip", (x, -0.12, -0.22), (0.05, 0.05, 0.12), "Brass")
    tilt(grip, -20)
    return [
        grip,
        gun_box("Stock", (x, 0.02, -0.16), (0.05, 0.16, 0.07), "DarkIron"),
        gun_box("Body", (x, -0.28, -0.13), (0.06, 0.34, 0.07), "Gunmetal"),
        gun_box("Hand", (x, -0.48, -0.16), (0.045, 0.16, 0.05), "Brass"),
        cyl("Barrel", (x, -0.72, -0.1), 0.016, 0.42, "Y", "DarkIron", 10),
        gun_box("Muzzle", (x, -0.94, -0.1), (0.03, 0.025, 0.03), "SteamOrange"),
        gun_box("Mag", (x, -0.22, -0.2), (0.04, 0.07, 0.1), "DarkIron"),
        gun_box("Sight", (x, -0.18, -0.07), (0.014, 0.05, 0.028), "Brass"),
        cyl("Gauge", (x, -0.16, -0.08), 0.02, 0.012, "Z", "SteamOrange", 8),
        cyl("Ring", (x, -0.55, -0.1), 0.028, 0.02, "Y", "Copper", 8),
        gun_box("Rivet", (x + 0.03, -0.3, -0.09), (0.012, 0.012, 0.012), "Copper"),
    ]


def build_shotgun():
    x = 0.22
    grip = gun_box("Grip", (x, -0.1, -0.22), (0.055, 0.05, 0.12), "Brass")
    tilt(grip, -18)
    return [
        grip,
        gun_box("Body", (x, -0.28, -0.12), (0.09, 0.28, 0.08), "Gunmetal"),
        gun_box("Stock", (x, 0.02, -0.15), (0.06, 0.18, 0.07), "DarkIron"),
        cyl("Barrel", (x - 0.02, -0.55, -0.1), 0.018, 0.32, "Y", "DarkIron", 8),
        cyl("BarrelB", (x + 0.02, -0.55, -0.1), 0.018, 0.32, "Y", "DarkIron", 8),
        gun_box("Muzzle", (x, -0.72, -0.1), (0.07, 0.03, 0.04), "SteamOrange"),
        gun_box("Pump", (x, -0.42, -0.15), (0.07, 0.1, 0.045), "Brass"),
        cyl("Gauge", (x, -0.2, -0.07), 0.022, 0.014, "Z", "Copper", 8),
        gun_box("Sight", (x, -0.16, -0.06), (0.012, 0.03, 0.02), "Brass"),
    ]


def build_rocket():
    x = 0.18
    grip = gun_box("Grip", (x, -0.16, -0.24), (0.06, 0.06, 0.12), "Brass")
    tilt(grip, -16)
    return [
        grip,
        cyl("Tube", (x, -0.48, -0.12), 0.055, 0.62, "Y", "DarkIron", 10),
        cyl("TubeB", (x, -0.48, -0.12), 0.07, 0.12, "Y", "Brass", 10),
        gun_box("Muzzle", (x, -0.82, -0.12), (0.09, 0.04, 0.09), "SteamOrange"),
        gun_box("Fin", (x, -0.22, -0.05), (0.02, 0.08, 0.06), "Copper"),
        gun_box("FinB", (x + 0.06, -0.55, -0.12), (0.05, 0.08, 0.02), "Copper"),
        cyl("Gauge", (x, -0.3, -0.05), 0.024, 0.014, "Z", "SteamOrange", 8),
        gun_box("Stock", (x, -0.05, -0.16), (0.06, 0.12, 0.06), "Gunmetal"),
        gun_box("Rivet", (x + 0.04, -0.4, -0.08), (0.014, 0.014, 0.014), "Brass"),
    ]


def build_blade():
    return [
        gun_box("Grip", (0, 0, 0.05), (0.04, 0.055, 0.11), "Brass"),
        gun_box("Edge", (0, 0, 0.28), (0.012, 0.05, 0.34), "NeonCyan"),
        cyl("Ring", (0, 0, 0.12), 0.032, 0.02, "Z", "Copper", 8),
        gun_box("Rivet", (0.02, -0.02, 0.08), (0.012, 0.012, 0.012), "Copper"),
    ]


def build_knuckle():
    return [
        gun_box("Knuckle", (0, 0, 0.04), (0.16, 0.09, 0.11), "Brass"),
        gun_box("Plate", (0, -0.02, 0.08), (0.12, 0.035, 0.07), "Copper"),
        gun_box("Chip", (0.05, 0, 0.03), (0.035, 0.02, 0.03), "NeonCyan"),
    ]


def main():
    boot()
    actor("Hamer", 1.0, hamer_parts(), HAMER_CLIPS)
    actor("SteamWorker", 1.0, worker_parts(), ENEMY_CLIPS)
    actor("GearHound", 1.0, hound_parts(), ENEMY_CLIPS)
    actor("NeonSoldier", 1.0, soldier_parts(), ENEMY_CLIPS)
    actor("SparkDrone", 1.0, drone_parts(), ENEMY_CLIPS)
    actor("Discharger", 1.0, discharger_parts(), ENEMY_CLIPS)
    actor("FeralEnemy", 1.0, feral_parts(False), ENEMY_CLIPS)
    actor("FeralElite", 1.05, feral_parts(True), ENEMY_CLIPS)
    actor("HybridEnemy", 1.0, hybrid_parts(False), ENEMY_CLIPS)
    actor("AllyHybrid", 1.0, hybrid_parts(True), ENEMY_CLIPS)
    actor("GiantSteam", 1.15, giant_parts("steam"), ENEMY_CLIPS)
    actor("GiantCyber", 1.15, giant_parts("cyber"), ENEMY_CLIPS)
    actor("GiantHybrid", 1.2, giant_parts("hybrid"), ENEMY_CLIPS)
    actor("BossKotel", 1.05, kotel_parts(), ENEMY_CLIPS)
    actor("BossGenerator", 1.05, generator_parts(), ENEMY_CLIPS)
    actor("BossExecutioner", 1.05, executioner_parts(), ENEMY_CLIPS)
    actor("BossAlmight", 1.15, almight_parts(), ENEMY_CLIPS)
    wipe_objects()
    static_weapon("Weapon_Pistol", build_pistol())
    wipe_objects()
    static_weapon("Weapon_SteamRifle", build_rifle())
    wipe_objects()
    static_weapon("Weapon_Shotgun", build_shotgun())
    wipe_objects()
    static_weapon("Weapon_RocketLauncher", build_rocket())
    wipe_objects()
    static_weapon("Weapon_Blade", build_blade())
    wipe_objects()
    static_weapon("Weapon_Knuckle", build_knuckle())
    print("CAST DONE")


if __name__ == "__main__":
    main()
