"""Original low-poly cast for STEAMBLOOD. Blender background only, not the live scene."""
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Models", "Original"))
PREVIEW = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "Preview"))
os.makedirs(OUT, exist_ok=True)
os.makedirs(PREVIEW, exist_ok=True)

COLORS = {
    "Brass": (0.78, 0.55, 0.18, 1),
    "Copper": (0.66, 0.3, 0.14, 1),
    "DarkIron": (0.12, 0.12, 0.13, 1),
    "DarkMetal": (0.05, 0.05, 0.055, 1),
    "DarkChrome": (0.28, 0.3, 0.34, 1),
    "Gunmetal": (0.34, 0.36, 0.38, 1),
    "HumanSkin": (0.62, 0.4, 0.3, 1),
    "HumanEye": (0.9, 0.95, 1, 1),
    "NeonCyan": (0.15, 0.95, 1, 1),
    "NeonMagenta": (1, 0.16, 0.55, 1),
    "SteamOrange": (1, 0.42, 0.08, 1),
}
MATS = {}


def boot():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name, color in COLORS.items():
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = color
        mat.use_nodes = False
        MATS[name] = mat


def root(name):
    obj = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def commit(name, mat, bm, parent):
    for face in bm.faces:
        face.smooth = False
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(MATS[mat])
    obj.parent = parent
    return obj


def sphere(parent, name, center, radius, mat, scale=(1, 1, 1), u=12, v=8):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=1.0)
    sx, sy, sz = scale
    c = Vector(center)
    for vert in bm.verts:
        vert.co.x *= radius * sx
        vert.co.y *= radius * sy
        vert.co.z *= radius * sz
        vert.co += c
    return commit(name, mat, bm, parent)


def tube(parent, name, a, b, r0, r1, mat, segs=10):
    a = Vector(a)
    b = Vector(b)
    delta = b - a
    length = delta.length
    if length < 0.0001:
        return None
    quat = delta.to_track_quat("Z", "Y")
    matrix = quat.to_matrix().to_4x4()
    matrix.translation = (a + b) * 0.5
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segs,
        radius1=r0,
        radius2=r1,
        depth=length,
        matrix=matrix,
    )
    return commit(name, mat, bm, parent)


def cone(parent, name, center, radius, length, mat, segs=10, up=True):
    z0 = center[2] - (0 if up else length)
    z1 = z0 + length
    r0 = radius if up else 0.012
    r1 = 0.012 if up else radius
    return tube(parent, name, (center[0], center[1], z0), (center[0], center[1], z1), r0, r1, mat, segs)


def slab(parent, name, center, size, mat):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    c = Vector(center)
    for vert in bm.verts:
        vert.co.x *= size[0]
        vert.co.y *= size[1]
        vert.co.z *= size[2]
        vert.co += c
    return commit(name, mat, bm, parent)


def ring(parent, name, center, major, minor, mat, segs=10, sides=6):
    bm = bmesh.new()
    rings = []
    for i in range(segs):
        angle = i / segs * math.tau
        row = []
        for j in range(sides):
            beta = j / sides * math.tau
            radius = major + minor * math.cos(beta)
            row.append(bm.verts.new((
                radius * math.cos(angle),
                radius * math.sin(angle),
                minor * math.sin(beta),
            )))
        rings.append(row)
    for i in range(segs):
        for j in range(sides):
            bm.faces.new((
                rings[i][j],
                rings[(i + 1) % segs][j],
                rings[(i + 1) % segs][(j + 1) % sides],
                rings[i][(j + 1) % sides],
            ))
    c = Vector(center)
    for vert in bm.verts:
        vert.co += c
    return commit(name, mat, bm, parent)


def rivets(parent, points, radius, mat, prefix):
    for i, point in enumerate(points):
        sphere(parent, prefix + str(i), point, radius, mat, u=6, v=4)


def arm(parent, prefix, shoulder, hand, r0, r1, mat, glove):
    shoulder = Vector(shoulder)
    hand = Vector(hand)
    elbow = (shoulder + hand) * 0.5 + Vector((0, -0.02, -0.04))
    tube(parent, prefix + "Upper", shoulder, elbow, r0, (r0 + r1) * 0.5, mat, 8)
    tube(parent, prefix + "Lower", elbow, hand, (r0 + r1) * 0.5, r1, mat, 8)
    sphere(parent, prefix + "Elbow", elbow, r0 * 0.72, mat, u=8, v=6)
    sphere(parent, prefix + "Hand", hand, r1 * 1.15, glove, u=8, v=6)
    thumb = hand + Vector((0.04 if hand.x >= 0 else -0.04, 0.03, -0.02))
    tube(parent, prefix + "Thumb", hand, thumb, r1 * 0.35, r1 * 0.16, glove, 6)


def leg(parent, prefix, hip, foot, r0, r1, mat, boot):
    hip = Vector(hip)
    foot = Vector(foot)
    knee = Vector((hip.x, hip.y + 0.02, (hip.z + foot.z) * 0.52))
    tube(parent, prefix + "Thigh", hip, knee, r0, (r0 + r1) * 0.55, mat, 8)
    tube(parent, prefix + "Shin", knee, foot + Vector((0, 0, 0.05)), (r0 + r1) * 0.55, r1, boot, 8)
    sphere(parent, prefix + "Knee", knee, r0 * 0.62, mat, u=8, v=6)
    tube(parent, prefix + "Boot", foot + Vector((0, -0.02, 0.04)), foot + Vector((0, 0.1, 0.04)), r1 * 1.05, r1 * 0.7, boot, 8)


def humanoid(name, height, skin, cloth, metal, trim, coat=True, visor="NeonCyan"):
    body = root(name)
    s = height / 1.85
    hip_z = 0.92 * s
    shoulder_z = 1.42 * s
    head_z = 1.62 * s
    if coat:
        tube(body, "CoatHem", (0, 0, 0.28 * s), (0, 0, 1.2 * s), 0.4 * s, 0.18 * s, cloth, 12)
    tube(body, "Torso", (0, 0, hip_z), (0, 0, shoulder_z), 0.2 * s, 0.23 * s, cloth, 10)
    sphere(body, "Pelvis", (0, 0, hip_z), 0.16 * s, cloth, (1.1, 0.85, 0.8))
    sphere(body, "Chest", (0, 0.02 * s, shoulder_z - 0.05 * s), 0.2 * s, metal, (1.15, 0.75, 0.85))
    sphere(body, "Head", (0, 0.01 * s, head_z), 0.15 * s, skin, (0.92, 1.02, 1.08), 14, 10)
    sphere(body, "Jaw", (0, 0.07 * s, head_z - 0.06 * s), 0.07 * s, skin, (0.9, 1.3, 0.7))
    slab(body, "Visor", (0, 0.13 * s, head_z + 0.02 * s), (0.16 * s, 0.03 * s, 0.045 * s), visor)
    sphere(body, "Nose", (0, 0.16 * s, head_z - 0.01 * s), 0.012 * s, trim, u=6, v=4)
    tube(body, "Collar", (0, 0, shoulder_z + 0.02 * s), (0, 0, head_z - 0.08 * s), 0.09 * s, 0.07 * s, metal, 10)
    arm(body, "ArmL", (-0.24 * s, 0, shoulder_z), (-0.34 * s, 0.06 * s, 0.95 * s), 0.07 * s, 0.045 * s, metal, trim)
    arm(body, "ArmR", (0.24 * s, 0, shoulder_z), (0.34 * s, 0.06 * s, 0.95 * s), 0.07 * s, 0.045 * s, cloth, skin)
    leg(body, "LegL", (-0.1 * s, 0, hip_z), (-0.12 * s, 0.02 * s, 0), 0.09 * s, 0.055 * s, cloth, metal)
    leg(body, "LegR", (0.1 * s, 0, hip_z), (0.12 * s, 0.02 * s, 0), 0.09 * s, 0.055 * s, cloth, metal)
    return body


def build_hamer():
    body = humanoid("Hamer", 1.85, "HumanSkin", "DarkIron", "Brass", "Copper", True, "NeonCyan")
    ring(body, "Piston", (-0.32, 0.02, 1.15), 0.045, 0.012, "Brass", 8, 5)
    tube(body, "CoatTail", (0, -0.08, 0.7), (0, -0.22, 0.25), 0.16, 0.22, "DarkIron", 8)
    return body


def build_worker():
    body = root("SteamWorker")
    tube(body, "Torso", (0, 0, 0.7), (0, 0, 1.25), 0.28, 0.24, "Copper", 12)
    sphere(body, "Boiler", (0, -0.16, 1.15), 0.26, "Brass", (1, 0.85, 1), 14, 10)
    ring(body, "BoilerBand", (0, -0.16, 1.15), 0.27, 0.025, "DarkIron", 12, 5)
    rivets(body, [(0.12, -0.34, 1.28), (-0.12, -0.34, 1.28), (0, -0.38, 1.05), (0.18, -0.28, 1.05)], 0.025, "DarkMetal", "Rivet")
    tube(body, "Funnel", (0, 0.02, 1.55), (0, 0.02, 1.85), 0.1, 0.16, "DarkIron", 10)
    sphere(body, "Head", (0, 0.04, 1.48), 0.14, "DarkChrome", (1, 0.9, 0.85))
    slab(body, "Eye", (0, 0.16, 1.5), (0.14, 0.02, 0.035), "SteamOrange")
    sphere(body, "Nose", (0, 0.18, 1.48), 0.015, "SteamOrange", u=6, v=4)
    arm(body, "ArmL", (-0.28, 0, 1.25), (-0.4, 0.08, 0.75), 0.07, 0.05, "Brass", "Copper")
    arm(body, "ArmR", (0.28, 0, 1.25), (0.4, 0.08, 0.75), 0.07, 0.05, "Brass", "Copper")
    leg(body, "LegL", (-0.12, 0, 0.7), (-0.14, 0.04, 0), 0.1, 0.06, "DarkIron", "Brass")
    leg(body, "LegR", (0.12, 0, 0.7), (0.14, 0.04, 0), 0.1, 0.06, "DarkIron", "Brass")
    tube(body, "Pipe", (0.22, 0.12, 1.05), (0.22, 0.12, 1.45), 0.035, 0.035, "Brass", 8)
    return body


def build_hound():
    body = root("GearHound")
    tube(body, "Chest", (0, 0.15, 0.42), (0, -0.25, 0.48), 0.16, 0.13, "DarkIron", 10)
    tube(body, "Belly", (0, -0.25, 0.42), (0, -0.55, 0.38), 0.13, 0.1, "Gunmetal", 10)
    sphere(body, "Haunch", (0, -0.5, 0.4), 0.14, "DarkChrome", (0.8, 1.2, 0.8))
    sphere(body, "Head", (0, 0.38, 0.5), 0.13, "DarkIron", (0.85, 1.25, 0.8), 12, 8)
    tube(body, "Snout", (0, 0.48, 0.46), (0, 0.72, 0.4), 0.07, 0.035, "Copper", 8)
    sphere(body, "Nose", (0, 0.74, 0.4), 0.02, "SteamOrange", u=6, v=4)
    slab(body, "EarL", (-0.08, 0.34, 0.64), (0.02, 0.08, 0.1), "Brass")
    slab(body, "EarR", (0.08, 0.34, 0.64), (0.02, 0.08, 0.1), "Brass")
    sphere(body, "EyeL", (-0.06, 0.48, 0.54), 0.025, "SteamOrange", u=6, v=4)
    sphere(body, "EyeR", (0.06, 0.48, 0.54), 0.025, "SteamOrange", u=6, v=4)
    ring(body, "Gear", (0.14, 0.05, 0.5), 0.07, 0.02, "Brass", 8, 5)
    for side, x in (("L", -0.1), ("R", 0.1)):
        tube(body, "Fore" + side, (x, 0.18, 0.38), (x, 0.28, 0.16), 0.045, 0.03, "DarkChrome", 6)
        tube(body, "PawF" + side, (x, 0.28, 0.16), (x, 0.36, 0.04), 0.03, 0.035, "Brass", 6)
        tube(body, "Hind" + side, (x, -0.42, 0.38), (x, -0.5, 0.16), 0.05, 0.032, "DarkChrome", 6)
        tube(body, "PawH" + side, (x, -0.5, 0.16), (x, -0.42, 0.04), 0.032, 0.038, "Brass", 6)
    tube(body, "Tail0", (0, -0.62, 0.42), (0, -0.82, 0.55), 0.035, 0.02, "Copper", 6)
    tube(body, "Tail1", (0, -0.82, 0.55), (0, -0.98, 0.48), 0.02, 0.012, "Brass", 6)
    return body


def build_soldier():
    body = humanoid("NeonSoldier", 1.88, "DarkChrome", "DarkMetal", "Gunmetal", "NeonCyan", False, "NeonCyan")
    tube(body, "Stripe", (0, 0.12, 0.4), (0, 0.12, 1.45), 0.02, 0.02, "NeonCyan", 6)
    tube(body, "Antenna", (0, 0, 1.78), (0, 0, 2.02), 0.015, 0.008, "NeonCyan", 6)
    sphere(body, "AntennaTip", (0, 0, 2.04), 0.025, "NeonMagenta", u=6, v=4)
    return body


def build_drone():
    body = root("SparkDrone")
    sphere(body, "Hull", (0, 0, 0.28), 0.22, "DarkMetal", (1.7, 1.7, 0.38), 16, 8)
    ring(body, "Rim", (0, 0, 0.28), 0.34, 0.03, "NeonCyan", 14, 5)
    sphere(body, "Eye", (0, 0.12, 0.3), 0.07, "NeonCyan", u=10, v=6)
    sphere(body, "Nose", (0, 0.2, 0.3), 0.02, "NeonCyan", u=6, v=4)
    for i, (x, y) in enumerate(((0.28, 0.08), (-0.28, 0.08), (0.16, -0.24), (-0.16, -0.24))):
        tube(body, "Fin" + str(i), (x * 0.4, y * 0.4, 0.3), (x, y, 0.48), 0.04, 0.012, "DarkChrome", 6)
    tube(body, "Thruster", (0, -0.05, 0.22), (0, -0.05, 0.08), 0.06, 0.03, "SteamOrange", 8)
    return body


def build_discharger():
    body = humanoid("Discharger", 1.9, "DarkChrome", "DarkIron", "Gunmetal", "NeonCyan", False, "NeonCyan")
    sphere(body, "CapL", (-0.32, 0, 1.5), 0.12, "DarkMetal", (0.8, 0.8, 1.4))
    sphere(body, "CapR", (0.32, 0, 1.5), 0.12, "DarkMetal", (0.8, 0.8, 1.4))
    ring(body, "CoilL", (-0.32, 0, 1.5), 0.1, 0.02, "NeonCyan", 8, 5)
    ring(body, "CoilR", (0.32, 0, 1.5), 0.1, 0.02, "NeonCyan", 8, 5)
    tube(body, "Cable", (-0.2, 0.16, 1.2), (0.2, 0.16, 1.35), 0.025, 0.025, "Copper", 6)
    return body


def build_feral(name, height, elite=False):
    body = root(name)
    s = height / 1.7
    tube(body, "Spine", (0, -0.05 * s, 0.7 * s), (0, 0.12 * s, 1.15 * s), 0.16 * s, 0.12 * s, "HumanSkin", 10)
    sphere(body, "Hump", (0, -0.08 * s, 1.05 * s), 0.18 * s, "DarkIron", (1, 0.7, 0.8))
    sphere(body, "Head", (0, 0.22 * s, 1.28 * s), 0.13 * s, "HumanSkin", (0.85, 1.2, 0.9), 12, 8)
    sphere(body, "EyeLive", (-0.04 * s, 0.32 * s, 1.32 * s), 0.035 * s, "SteamOrange", u=8, v=6)
    sphere(body, "Nose", (0, 0.36 * s, 1.26 * s), 0.015 * s, "DarkMetal", u=6, v=4)
    tube(body, "Jaw", (0, 0.18 * s, 1.2 * s), (0, 0.34 * s, 1.12 * s), 0.06 * s, 0.02 * s, "HumanSkin", 6)
    arm(body, "ArmL", (-0.18 * s, 0.05 * s, 1.15 * s), (-0.28 * s, 0.28 * s, 0.45 * s), 0.055 * s, 0.03 * s, "HumanSkin", "DarkIron")
    arm(body, "ArmR", (0.18 * s, 0.05 * s, 1.15 * s), (0.32 * s, 0.3 * s, 0.4 * s), 0.055 * s, 0.03 * s, "HumanSkin", "DarkIron")
    tube(body, "ClawL", (-0.28 * s, 0.28 * s, 0.45 * s), (-0.34 * s, 0.4 * s, 0.32 * s), 0.02 * s, 0.008 * s, "DarkMetal", 5)
    tube(body, "ClawR", (0.32 * s, 0.3 * s, 0.4 * s), (0.4 * s, 0.42 * s, 0.28 * s), 0.02 * s, 0.008 * s, "DarkMetal", 5)
    leg(body, "LegL", (-0.08 * s, 0, 0.7 * s), (-0.1 * s, 0.05 * s, 0), 0.07 * s, 0.04 * s, "HumanSkin", "DarkIron")
    leg(body, "LegR", (0.08 * s, 0, 0.7 * s), (0.12 * s, 0.02 * s, 0), 0.07 * s, 0.04 * s, "HumanSkin", "DarkIron")
    if elite:
        tube(body, "HornL", (-0.08 * s, 0.16 * s, 1.38 * s), (-0.16 * s, 0.1 * s, 1.62 * s), 0.03 * s, 0.01 * s, "Brass", 6)
        tube(body, "HornR", (0.08 * s, 0.16 * s, 1.38 * s), (0.16 * s, 0.1 * s, 1.62 * s), 0.03 * s, 0.01 * s, "Brass", 6)
        sphere(body, "Pad", (0.22 * s, -0.02 * s, 1.2 * s), 0.08 * s, "Copper")
    return body


def build_hybrid(name, metal, seam_color, ally=False):
    body = humanoid(name, 1.9, "HumanSkin", "DarkIron", metal, seam_color, True, seam_color)
    slab(body, "Seam", (0.02, 0.16, 1.15), (0.04, 0.02, 0.7), seam_color)
    if ally:
        tube(body, "Sash", (-0.12, 0.14, 1.3), (0.16, 0.14, 0.7), 0.025, 0.025, "NeonCyan", 6)
    else:
        sphere(body, "Plate", (0.12, 0.08, 1.25), 0.1, metal, (1.2, 0.4, 0.8))
    return body


def build_giant(name, metal, glow):
    body = root(name)
    tube(body, "Hull", (0, 0, 1.2), (0, 0, 3.6), 0.7, 0.55, metal, 12)
    sphere(body, "Belly", (0, 0.15, 2.2), 0.72, "DarkIron", (1.1, 0.75, 0.9))
    sphere(body, "Head", (0, 0.25, 4.15), 0.38, "DarkChrome", (0.9, 1.05, 0.8), 12, 8)
    slab(body, "Visor", (0, 0.55, 4.2), (0.4, 0.06, 0.1), glow)
    sphere(body, "Nose", (0, 0.62, 4.15), 0.04, glow, u=6, v=4)
    sphere(body, "KneeL", (-0.45, 0.1, 1.35), 0.28, "Brass", u=10, v=8)
    sphere(body, "KneeR", (0.45, 0.1, 1.35), 0.28, "Brass", u=10, v=8)
    tube(body, "ShinL", (-0.48, 0.05, 1.15), (-0.55, 0.08, 0.15), 0.22, 0.16, "DarkIron", 8)
    tube(body, "ShinR", (0.48, 0.05, 1.15), (0.55, 0.08, 0.15), 0.22, 0.16, "DarkIron", 8)
    tube(body, "BootL", (-0.55, 0.05, 0.12), (-0.55, 0.35, 0.12), 0.2, 0.14, "Brass", 8)
    tube(body, "BootR", (0.55, 0.05, 0.12), (0.55, 0.35, 0.12), 0.2, 0.14, "Brass", 8)
    arm(body, "ArmL", (-0.7, 0, 3.3), (-1.15, 0.3, 1.8), 0.22, 0.12, metal, "Copper")
    arm(body, "ArmR", (0.7, 0, 3.3), (1.15, 0.3, 1.8), 0.22, 0.12, metal, "Copper")
    tube(body, "Vent", (0, -0.45, 3.1), (0, -0.75, 3.4), 0.16, 0.08, glow, 8)
    return body


def build_kotel():
    body = root("BossKotel")
    sphere(body, "Boiler", (0, 0, 1.55), 0.85, "Copper", (1, 0.82, 1.05), 16, 10)
    ring(body, "Band", (0, 0, 1.55), 0.88, 0.06, "Brass", 14, 6)
    rivets(body, [(0.5, 0.55, 1.9), (-0.5, 0.55, 1.9), (0.55, 0.4, 1.2), (-0.55, 0.4, 1.2)], 0.06, "DarkMetal", "Rivet")
    tube(body, "Stack", (0, -0.15, 2.3), (0, -0.15, 2.9), 0.16, 0.22, "DarkIron", 10)
    sphere(body, "EyeL", (-0.28, 0.7, 1.85), 0.1, "SteamOrange", u=8, v=6)
    sphere(body, "EyeR", (0.28, 0.7, 1.85), 0.1, "SteamOrange", u=8, v=6)
    sphere(body, "Nose", (0, 0.9, 1.7), 0.04, "SteamOrange", u=6, v=4)
    arm(body, "ArmL", (-0.7, 0.1, 1.7), (-1.15, 0.45, 0.7), 0.14, 0.08, "Brass", "DarkIron")
    arm(body, "ArmR", (0.7, 0.1, 1.7), (1.15, 0.45, 0.7), 0.14, 0.08, "Brass", "DarkIron")
    leg(body, "LegL", (-0.35, 0, 0.85), (-0.4, 0.1, 0), 0.16, 0.1, "DarkIron", "Brass")
    leg(body, "LegR", (0.35, 0, 0.85), (0.4, 0.1, 0), 0.16, 0.1, "DarkIron", "Brass")
    return body


def build_generator():
    body = root("BossGenerator")
    tube(body, "Cage", (0, 0, 0.4), (0, 0, 2.5), 0.55, 0.4, "DarkChrome", 8)
    sphere(body, "Core", (0, 0.05, 1.45), 0.32, "NeonCyan", u=12, v=8)
    ring(body, "CoreRing", (0, 0.05, 1.45), 0.4, 0.04, "Brass", 12, 5)
    sphere(body, "Head", (0, 0.05, 2.35), 0.28, "DarkMetal", (0.9, 1, 0.8))
    sphere(body, "EyeL", (-0.12, 0.28, 2.4), 0.06, "NeonCyan", u=8, v=6)
    sphere(body, "EyeR", (0.12, 0.28, 2.4), 0.06, "NeonCyan", u=8, v=6)
    sphere(body, "Nose", (0, 0.36, 2.32), 0.03, "NeonCyan", u=6, v=4)
    arm(body, "ArmL", (-0.5, 0, 1.9), (-0.9, 0.25, 0.8), 0.1, 0.06, "Gunmetal", "NeonCyan")
    arm(body, "ArmR", (0.5, 0, 1.9), (0.9, 0.25, 0.8), 0.1, 0.06, "Gunmetal", "NeonCyan")
    leg(body, "LegL", (-0.22, 0, 0.5), (-0.26, 0.05, 0), 0.12, 0.07, "DarkIron", "Brass")
    leg(body, "LegR", (0.22, 0, 0.5), (0.26, 0.05, 0), 0.12, 0.07, "DarkIron", "Brass")
    return body


def build_executioner():
    body = root("BossExecutioner")
    tube(body, "Body", (0, 0, 0.3), (0, 0, 3.2), 0.38, 0.28, "DarkIron", 10)
    slab(body, "BackPlate", (0, -0.32, 1.9), (0.7, 0.12, 1.3), "Copper")
    sphere(body, "Head", (0, 0.05, 3.35), 0.26, "DarkMetal")
    slab(body, "Visor", (0, 0.28, 3.4), (0.28, 0.04, 0.08), "NeonMagenta")
    sphere(body, "Nose", (0, 0.34, 3.35), 0.03, "NeonMagenta", u=6, v=4)
    tube(body, "PressL", (-0.55, 0.35, 1.5), (-0.85, 0.55, 1.15), 0.14, 0.18, "Brass", 8)
    tube(body, "PressR", (0.55, 0.35, 1.5), (0.85, 0.55, 1.15), 0.14, 0.18, "Brass", 8)
    tube(body, "HookL", (-0.4, 0.1, 2.6), (-0.75, 0.45, 2.15), 0.05, 0.02, "DarkChrome", 6)
    tube(body, "HookR", (0.4, 0.1, 2.6), (0.75, 0.45, 2.15), 0.05, 0.02, "DarkChrome", 6)
    sphere(body, "SawL", (-0.48, 0.1, 0.95), 0.22, "Gunmetal", (1, 0.18, 1), 12, 4)
    sphere(body, "SawR", (0.48, 0.1, 0.95), 0.22, "Gunmetal", (1, 0.18, 1), 12, 4)
    leg(body, "LegL", (-0.16, 0, 0.4), (-0.18, 0.05, 0), 0.12, 0.07, "DarkIron", "Brass")
    leg(body, "LegR", (0.16, 0, 0.4), (0.18, 0.05, 0), 0.12, 0.07, "DarkIron", "Brass")
    return body


def build_almight():
    body = root("BossAlmight")
    tube(body, "Hull", (0, 0, 0.4), (0, 0, 4.6), 1.05, 0.7, "DarkChrome", 12)
    sphere(body, "Shoulder", (0, 0, 4.2), 0.9, "DarkIron", (1.4, 0.7, 0.6))
    sphere(body, "Core", (0, 0.55, 3.1), 0.38, "SteamOrange", u=12, v=8)
    sphere(body, "Head", (0, 0.15, 5.35), 0.42, "DarkMetal")
    slab(body, "Crown", (0, 0.1, 5.85), (0.7, 0.15, 0.12), "Brass")
    sphere(body, "Nose", (0, 0.55, 5.35), 0.05, "HumanEye", u=6, v=4)
    tube(body, "GunL", (-0.85, 0.35, 3.6), (-0.85, 1.15, 3.6), 0.16, 0.1, "Gunmetal", 10)
    tube(body, "GunR", (0.85, 0.35, 3.6), (0.85, 1.15, 3.6), 0.16, 0.1, "Gunmetal", 10)
    sphere(body, "MuzzleL", (-0.85, 1.2, 3.6), 0.1, "SteamOrange", u=8, v=6)
    sphere(body, "MuzzleR", (0.85, 1.2, 3.6), 0.1, "SteamOrange", u=8, v=6)
    leg(body, "LegL", (-0.4, 0, 0.8), (-0.45, 0.1, 0), 0.22, 0.14, "DarkIron", "Brass")
    leg(body, "LegR", (0.4, 0, 0.8), (0.45, 0.1, 0), 0.22, 0.14, "DarkIron", "Brass")
    return body


def gun_root(name):
    return root(name)


def build_pistol():
    gun = gun_root("Weapon_Pistol")
    tube(gun, "Grip", (0, 0.02, -0.02), (0.01, -0.02, -0.11), 0.022, 0.016, "DarkIron", 8)
    tube(gun, "Body", (0, 0.0, 0.0), (0, 0.14, 0.0), 0.028, 0.024, "Brass", 10)
    tube(gun, "Barrel", (0, 0.1, 0.012), (0, 0.3, 0.012), 0.012, 0.01, "Gunmetal", 8)
    sphere(gun, "Cylinder", (0, 0.06, 0.0), 0.03, "Copper", (1, 0.7, 1), 10, 6)
    tube(gun, "Hammer", (0, -0.01, 0.02), (0, -0.03, 0.05), 0.008, 0.004, "DarkMetal", 5)
    sphere(gun, "MuzzleBulb", (0, 0.31, 0.012), 0.012, "DarkMetal", u=6, v=4)
    return gun


def build_rifle():
    gun = gun_root("Weapon_SteamRifle")
    tube(gun, "Body", (0, 0.05, 0), (0, 0.48, 0.02), 0.035, 0.028, "Brass", 10)
    tube(gun, "Barrel", (0, 0.4, 0.03), (0, 0.92, 0.03), 0.016, 0.014, "Gunmetal", 8)
    tube(gun, "Stock", (0, 0.02, 0), (0, -0.28, -0.02), 0.03, 0.02, "DarkIron", 8)
    tube(gun, "Grip", (0, 0.12, -0.01), (0, 0.08, -0.12), 0.02, 0.014, "Copper", 8)
    tube(gun, "Mag", (0, 0.22, -0.02), (0, 0.22, -0.12), 0.02, 0.016, "DarkMetal", 6)
    tube(gun, "Scope", (0, 0.28, 0.07), (0, 0.52, 0.07), 0.016, 0.016, "DarkChrome", 8)
    sphere(gun, "ScopeEye", (0, 0.27, 0.07), 0.02, "NeonCyan", u=8, v=5)
    tube(gun, "Tank", (0.04, 0.3, -0.01), (0.04, 0.55, -0.01), 0.018, 0.018, "Copper", 8)
    sphere(gun, "MuzzleBulb", (0, 0.94, 0.03), 0.018, "DarkMetal", u=6, v=4)
    return gun


def build_shotgun():
    gun = gun_root("Weapon_Shotgun")
    tube(gun, "Body", (0, 0.02, 0), (0, 0.28, 0), 0.04, 0.032, "DarkIron", 8)
    tube(gun, "BarrelA", (-0.018, 0.2, 0.02), (-0.018, 0.62, 0.02), 0.016, 0.014, "Gunmetal", 8)
    tube(gun, "BarrelB", (0.018, 0.2, 0.02), (0.018, 0.62, 0.02), 0.016, 0.014, "Gunmetal", 8)
    tube(gun, "Pump", (0, 0.22, -0.02), (0, 0.4, -0.02), 0.028, 0.028, "Brass", 8)
    tube(gun, "Stock", (0, 0.0, 0), (0, -0.32, -0.03), 0.028, 0.018, "Copper", 8)
    tube(gun, "Grip", (0, 0.08, -0.01), (0, 0.04, -0.1), 0.018, 0.012, "DarkMetal", 6)
    return gun


def build_rocket():
    gun = gun_root("Weapon_RocketLauncher")
    tube(gun, "Tube", (0, -0.05, 0), (0, 0.7, 0), 0.055, 0.05, "DarkIron", 12)
    tube(gun, "Warhead", (0, 0.7, 0), (0, 0.92, 0), 0.05, 0.012, "SteamOrange", 10)
    tube(gun, "Grip", (0, 0.18, -0.02), (0, 0.14, -0.14), 0.024, 0.016, "Brass", 8)
    tube(gun, "Sight", (0, 0.15, 0.06), (0, 0.4, 0.07), 0.012, 0.012, "NeonMagenta", 6)
    ring(gun, "Band", (0, 0.35, 0), 0.06, 0.012, "Brass", 10, 5)
    return gun


def build_blade():
    gun = gun_root("Weapon_Blade")
    tube(gun, "Handle", (0, 0, 0), (0, 0, 0.12), 0.018, 0.016, "DarkIron", 8)
    tube(gun, "Guard", (-0.05, 0, 0.13), (0.05, 0, 0.13), 0.012, 0.012, "Brass", 6)
    tube(gun, "Edge", (0, 0, 0.14), (0, 0.02, 0.48), 0.04, 0.004, "NeonCyan", 6)
    return gun


def build_knuckle():
    gun = gun_root("Weapon_Knuckle")
    sphere(gun, "Fist", (0, 0.02, 0), 0.045, "Brass", (1.3, 0.8, 0.9), 10, 8)
    for i, x in enumerate((-0.03, -0.01, 0.01, 0.03)):
        tube(gun, "Spike" + str(i), (x, 0.05, 0.02), (x, 0.1, 0.02), 0.01, 0.003, "DarkMetal", 5)
    sphere(gun, "Nose", (0, 0.11, 0.02), 0.008, "SteamOrange", u=5, v=4)
    return gun


BUILDERS = [
    build_hamer, build_worker, build_hound, build_soldier, build_drone, build_discharger,
    lambda: build_feral("FeralEnemy", 1.7, False),
    lambda: build_feral("FeralElite", 2.0, True),
    lambda: build_hybrid("HybridEnemy", "Brass", "SteamOrange", False),
    lambda: build_hybrid("AllyHybrid", "DarkChrome", "NeonCyan", True),
    lambda: build_giant("GiantSteam", "Copper", "SteamOrange"),
    lambda: build_giant("GiantCyber", "DarkChrome", "NeonCyan"),
    lambda: build_giant("GiantHybrid", "Brass", "NeonMagenta"),
    build_kotel, build_generator, build_executioner, build_almight,
    build_pistol, build_rifle, build_shotgun, build_rocket, build_blade, build_knuckle,
]


def select_tree(obj):
    obj.select_set(True)
    for child in obj.children:
        select_tree(child)


def orient_unity(obj):
    # Blender Z-up, face +Y  ->  Y-up, face +Z, grip/down toward -Y.
    matrix = Matrix.Rotation(math.pi, 4, "Y") @ Matrix.Rotation(-math.pi / 2, 4, "X")
    for child in obj.children:
        if child.type != "MESH" or child.data is None:
            continue
        child.data.transform(matrix)
        child.data.update()


def export_one(obj):
    bpy.ops.object.select_all(action="DESELECT")
    select_tree(obj)
    bpy.context.view_layer.objects.active = obj
    path = os.path.join(OUT, obj.name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"EMPTY", "MESH"},
        apply_unit_scale=True,
        bake_space_transform=False,
        axis_forward="Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        path_mode="AUTO",
    )
    print("exported", obj.name)


def preview(obj):
    keep = {obj}
    stack = [obj]
    while stack:
        current = stack.pop()
        for child in current.children:
            keep.add(child)
            stack.append(child)
    for other in bpy.context.scene.objects:
        other.hide_render = other not in keep
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = 720
    scene.render.resolution_y = 480
    scene.render.film_transparent = False
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.render.filepath = os.path.join(PREVIEW, "sculpt_" + obj.name + ".png")
    cam_data = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    points = []
    for child in keep:
        if child.type != "MESH":
            continue
        for corner in child.bound_box:
            points.append(child.matrix_world @ Vector(corner))
    if not points:
        return
    low = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
    high = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
    center = (low + high) * 0.5
    span = max(high.x - low.x, high.y - low.y, high.z - low.z, 0.2)
    cam.location = center + Vector((span * 1.15, -span * 1.45, span * 0.55))
    direction = center - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 50
    scene.camera = cam
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.cameras.remove(cam_data)
    for other in bpy.context.scene.objects:
        other.hide_render = False


def main():
    boot()
    made = []
    for builder in BUILDERS:
        made.append(builder())
    for obj in made:
        orient_unity(obj)
        try:
            preview(obj)
        except Exception as exc:
            print("preview failed", obj.name, exc)
        export_one(obj)
    print("sculpted", len(made))


if __name__ == "__main__":
    main()
