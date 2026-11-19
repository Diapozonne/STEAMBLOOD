"""24 fps clips for STEAMBLOOD implants and weapons. blender --background --python."""
import math
import os

import bpy
from mathutils import Euler

OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Models", "Actors", "WeaponRig.fbx"))
os.makedirs(os.path.dirname(OUT), exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 24
scene.frame_start = 1

arm = bpy.data.armatures.new("WeaponArmature")
rig = bpy.data.objects.new("WeaponRig", arm)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)

bpy.ops.object.mode_set(mode="EDIT")
spec = [
    ("Root", (0, 0, 0.9), (0, 0, 1.1), None),
    ("Arm", (0.2, 0, 1.2), (0.45, -0.1, 0.7), "Root"),
    ("Hand", (0.45, -0.1, 0.7), (0.55, -0.05, 0.45), "Arm"),
    ("Weapon", (0.5, 0, 0.55), (0.55, 0.05, 0.15), "Hand"),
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
    swing = math.sin(max(0.0, min(1.0, u)) * math.pi)
    if name in ("Attack_Fist", "Melee"):
        return {"Arm": (-1.4 * swing, 0, 0), "Hand": (-0.8 * swing, 0, 0)}
    if name in ("Ultimate_Fist", "Ultimate_Rocket"):
        return {"Arm": (-0.4 + 1.2 * swing, 0, 0.4 * swing), "Hand": (0.6 * swing, 0, 0)}
    if name == "SwitchChip":
        return {"Hand": (0, 0.8 * swing, 0.6 * swing), "Arm": (0.2 * swing, 0, 0)}
    if name in ("Attack_Rocket", "Fire"):
        return {"Weapon": (0.35 * swing, 0, 0), "Arm": (0.15 * swing, 0, 0)}
    if name == "Overheat":
        return {"Arm": (0.5 * swing, 0, 0.3 * math.sin(u * math.pi * 6)), "Hand": (0.2 * swing, 0, 0)}
    if name in ("Attack_Blade", "Ultimate_Blade"):
        return {"Arm": (0, 0, -1.1 * swing), "Hand": (-0.4 * swing, 0, 0)}
    if name == "Reload":
        return {"Weapon": (0.9 * swing, 0.2 * swing, 0), "Hand": (0.4 * swing, 0, 0)}
    if name == "Hook":
        return {"Arm": (0, 0.7 * swing, 0), "Weapon": (0, 0.4 * swing, 0)}
    return {"Arm": (0, 0, 0)}


CLIPS = {
    "Attack_Fist": 12,
    "Ultimate_Fist": 16,
    "SwitchChip": 18,
    "Attack_Rocket": 12,
    "Ultimate_Rocket": 16,
    "Overheat": 18,
    "Attack_Blade": 12,
    "Ultimate_Blade": 14,
    "Fire": 10,
    "Reload": 20,
    "Hook": 14,
    "Melee": 12,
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
