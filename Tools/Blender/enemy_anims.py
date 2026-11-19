"""24 fps bone clips for the STEAMBLOOD cast. Run with blender --background --python."""
import math
import os

import bpy
from mathutils import Euler

OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Models", "Actors", "EnemyRig.fbx"))
os.makedirs(os.path.dirname(OUT), exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 24
scene.frame_start = 1

arm = bpy.data.armatures.new("EnemyArmature")
rig = bpy.data.objects.new("EnemyRig", arm)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)

bpy.ops.object.mode_set(mode="EDIT")
spec = [
    ("Root", (0, 0, 0.05), (0, 0, 0.25), None),
    ("Spine", (0, 0, 0.9), (0, 0, 1.45), "Root"),
    ("Head", (0, 0, 1.55), (0, 0, 1.85), "Spine"),
    ("ArmL", (-0.2, 0, 1.4), (-0.55, 0, 1.15), "Spine"),
    ("ArmR", (0.2, 0, 1.4), (0.55, 0, 1.15), "Spine"),
    ("LegL", (-0.12, 0, 0.85), (-0.12, 0, 0.15), "Root"),
    ("LegR", (0.12, 0, 0.85), (0.12, 0, 0.15), "Root"),
]
for name, head, tail, parent in spec:
    bone = arm.edit_bones.new(name)
    bone.head = head
    bone.tail = tail
    if parent:
        bone.parent = arm.edit_bones[parent]
bpy.ops.object.mode_set(mode="POSE")
for pose_bone in rig.pose.bones:
    pose_bone.rotation_mode = "XYZ"


def begin(name):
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


def key(bone, frame, rot):
    pose_bone = rig.pose.bones[bone]
    pose_bone.rotation_euler = Euler(rot)
    pose_bone.keyframe_insert(data_path="rotation_euler", frame=frame)


def pose(name, u):
    s = math.sin(u * math.pi * 2.0)
    swing = math.sin(max(0.0, min(1.0, u)) * math.pi)
    if name == "Idle":
        return {"Spine": (0.06 * s, 0, 0), "Head": (0.04 * s, 0, 0)}
    if name == "Walk":
        return {
            "LegL": (0.7 * s, 0, 0),
            "LegR": (-0.7 * s, 0, 0),
            "ArmL": (-0.45 * s, 0, 0),
            "ArmR": (0.45 * s, 0, 0),
            "Spine": (0.1, 0, 0.06 * s),
        }
    if name == "Run":
        return {
            "LegL": (1.0 * s, 0, 0),
            "LegR": (-1.0 * s, 0, 0),
            "ArmL": (-0.8 * s, 0, 0),
            "ArmR": (0.8 * s, 0, 0),
            "Spine": (0.25, 0, 0),
        }
    if name == "Jump":
        return {"LegL": (-0.8, 0, 0), "LegR": (-0.8, 0, 0), "Spine": (-0.3, 0, 0), "ArmL": (-1.2, 0, 0), "ArmR": (-1.2, 0, 0)}
    if name == "Attack":
        return {"ArmR": (-2.2 * swing, 0, 0), "Spine": (0.4 * swing, 0, 0)}
    if name == "Shoot":
        return {"ArmR": (-1.4, 0.2 * swing, 0), "Head": (-0.1, 0, 0)}
    if name == "Death":
        return {"Spine": (1.4 * u, 0, 0.4 * u), "Head": (0.8 * u, 0, 0)}
    if name == "Twitch":
        j = math.sin(u * math.pi * 8.0)
        return {"Spine": (0, 0, 0.35 * j), "Head": (0.4 * j, 0, 0)}
    if name == "Stomp":
        return {"Spine": (0.5 * swing, 0, 0), "LegL": (0.4 * swing, 0, 0), "LegR": (0.4 * swing, 0, 0)}
    if name == "Laser":
        return {"ArmL": (-1.5, 0, 0), "ArmR": (-1.5, 0, 0), "Spine": (-0.2, 0, 0)}
    if name == "Hook":
        return {"ArmR": (0, 0, -1.6 * swing), "Spine": (0, 0.4 * swing, 0)}
    if name == "Grab":
        return {"ArmL": (-1.2 * swing, 0, 0.6 * swing), "ArmR": (-1.2 * swing, 0, -0.6 * swing), "Spine": (0.5 * swing, 0, 0)}
    if name == "Summon":
        return {"ArmL": (-2.2 * swing, 0, 0), "ArmR": (-2.2 * swing, 0, 0), "Spine": (-0.2 * swing, 0, 0)}
    if name == "PhaseChange":
        return {"Spine": (0, 0, 0.5 * s), "Head": (0.3 * s, 0, 0)}
    return {"Spine": (0, 0, 0)}


CLIPS = {
    "Idle": 24,
    "Walk": 24,
    "Run": 16,
    "Jump": 12,
    "Attack": 12,
    "Shoot": 12,
    "Death": 24,
    "Twitch": 12,
    "Stomp": 14,
    "Laser": 16,
    "Hook": 16,
    "Grab": 18,
    "Summon": 18,
    "PhaseChange": 18,
}

for clip_name, frames in CLIPS.items():
    begin(clip_name)
    scene.frame_end = frames
    for frame in range(1, frames + 1):
        unit = 0 if frames <= 1 else (frame - 1) / (frames - 1)
        for bone_name, rot in pose(clip_name, unit).items():
            key(bone_name, frame, rot)
    print("clip", clip_name, frames)

bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.export_scene.fbx(
    filepath=OUT,
    use_selection=False,
    object_types={"ARMATURE"},
    bake_anim=True,
    bake_anim_use_all_actions=True,
    bake_anim_simplify_factor=0.0,
    add_leaf_bones=False,
    axis_forward="-Z",
    axis_up="Y",
)
print("exported", OUT)
