import os
import struct
import zlib
from math import cos, pi, sin

import bmesh
import bpy

ROOT = r"E:/RazrabIGR/My project"
MODEL_DIR = os.path.join(ROOT, "Assets/Models/Environment")
TEX_DIR = os.path.join(ROOT, "Assets/Textures/Environment")
META = os.path.join(ROOT, "Assets/Textures/Blockouts/T_Brass.png.meta")

GUIDS = {
    "T_Brass": "e11b045501a09a04faddb7c200f47001",
    "T_Copper": "e11b045501a09a04faddb7c200f47002",
    "T_DarkIron": "e11b045501a09a04faddb7c200f47003",
    "T_Wood": "e11b045501a09a04faddb7c200f47004",
    "T_NeonCyan": "e11b045501a09a04faddb7c200f47005",
    "T_NeonMagenta": "e11b045501a09a04faddb7c200f47006",
    "T_SteamOrange": "e11b045501a09a04faddb7c200f47007",
    "T_Gunmetal": "e11b045501a09a04faddb7c200f47008",
    "T_Concrete": "e11b045501a09a04faddb7c200f47009",
    "T_Rust": "e11b045501a09a04faddb7c200f4700a",
}


def noise(x, y, seed):
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return (n & 255) / 255.0


def png(path, w, h, rgb):
    raw = b"".join(b"\x00" + bytes(rgb[y * w * 3:(y + 1) * w * 3]) for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
    data = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as handle:
        handle.write(data)


def fill(w, fn):
    buf = []
    for y in range(w):
        for x in range(w):
            buf.extend(fn(x, y))
    return buf


def tex_brass(x, y):
    n = noise(x, y, 3)
    if x % 16 in (0, 15) or y % 16 in (0, 15):
        return [92, 64, 26]
    if x % 16 in (2, 13) and y % 16 in (2, 13):
        return [220, 176, 78]
    return [int(168 + n * 24), int(122 + n * 14), int(40 + n * 8)]


def tex_copper(x, y):
    n = noise(x, y, 5)
    if x % 16 in (0, 15) or y % 16 in (0, 15):
        return [110, 48, 28]
    if noise(x // 4, y // 4, 8) > 0.82:
        return [48, 130, 72]
    return [int(176 + n * 28), int(74 + n * 16), 34]


def tex_iron(x, y):
    n = noise(x, y, 7)
    if x % 16 == 0 or y % 16 == 0:
        return [12, 12, 14]
    if x % 16 == 1 or y % 16 == 1:
        return [78, 80, 84]
    if noise(x // 3, y // 3, 4) > 0.86:
        return [150, 54, 28]
    v = int(34 + n * 18)
    return [v, v, v + 2]


def tex_wood(x, y):
    n = noise(x, y, 9)
    if y % 8 == 0:
        return [48, 28, 14]
    plank = (y // 8) % 2
    if x % 7 == 0:
        return [96 - plank * 16, 58 - plank * 8, 28]
    base = 132 - plank * 28
    return [int(base + n * 18), int(78 - plank * 10 + n * 8), int(36 + n * 6)]


def tex_cyan(x, y):
    on = (y // 4) % 2 == 0
    if on and x % 8 == 0:
        return [180, 255, 255]
    return [20, 240, 255] if on else [6, 8, 14]


def tex_magenta(x, y):
    on = (y // 4) % 2 == 0
    if on and x % 8 == 0:
        return [255, 180, 220]
    return [255, 24, 140] if on else [10, 4, 10]


def tex_steam(x, y):
    if (x + y) % 8 < 2:
        return [255, 168, 32]
    n = noise(x, y, 15)
    if n > 0.9:
        return [255, 220, 90]
    return [28, 12, 8]


def tex_gun(x, y):
    if x % 16 == 0 or y % 16 == 0:
        return [16, 18, 22]
    if x % 16 == 1 or y % 16 == 1:
        return [90, 96, 104]
    n = noise(x, y, 6)
    v = int(42 + n * 14)
    return [v, v + 2, v + 6]


def tex_concrete(x, y):
    if x % 16 == 0 or y % 16 == 0:
        return [28, 26, 24]
    n = noise(x, y, 12)
    v = int(78 + n * 28)
    if n < 0.08:
        v = 48
    return [v, max(0, v - 2), max(0, v - 8)]


def tex_rust(x, y):
    n = noise(x, y, 13)
    if x % 16 in (0, 15) or y % 16 in (0, 15):
        return [70, 28, 14]
    if n > 0.82:
        return [180, 70, 24]
    return [int(128 + n * 40), int(52 + n * 16), int(22 + n * 8)]


TEXTURES = {
    "T_Brass": (64, tex_brass),
    "T_Copper": (64, tex_copper),
    "T_DarkIron": (64, tex_iron),
    "T_Wood": (32, tex_wood),
    "T_NeonCyan": (32, tex_cyan),
    "T_NeonMagenta": (32, tex_magenta),
    "T_SteamOrange": (32, tex_steam),
    "T_Gunmetal": (64, tex_gun),
    "T_Concrete": (64, tex_concrete),
    "T_Rust": (64, tex_rust),
}


def write_textures():
    template = open(META, encoding="utf-8").read()
    for name, (size, fn) in TEXTURES.items():
        path = os.path.join(TEX_DIR, name + ".png")
        png(path, size, size, fill(size, fn))
        meta_path = path + ".meta"
        if os.path.exists(meta_path):
            continue
        text = template.replace("guid: 23341df401a09a04faddb7c200f46e05", "guid: " + GUIDS[name], 1)
        text = text.replace("maxTextureSize: 2048", "maxTextureSize: 64")
        text = text.replace("textureCompression: 1", "textureCompression: 0")
        text = text.replace("filterMode: 1", "filterMode: 0")
        text = text.replace("enableMipMap: 1", "enableMipMap: 0")
        with open(meta_path, "w", encoding="utf-8", newline="\n") as handle:
            handle.write(text)


def material(name, color, emission=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
    node = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    image_name = "T_" + name
    path = os.path.join(TEX_DIR, image_name + ".png")
    if os.path.exists(path):
        image = bpy.data.images.load(path, check_existing=True)
        tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = image
        tex.interpolation = "Closest"
        mat.node_tree.links.new(tex.outputs["Color"], node.inputs["Base Color"])
        if emission > 0:
            mat.node_tree.links.new(tex.outputs["Color"], node.inputs["Emission Color"])
    node.inputs["Base Color"].default_value = (*color, 1)
    node.inputs["Metallic"].default_value = 0.0 if emission else 0.6
    node.inputs["Roughness"].default_value = 0.45
    if emission > 0 and "Emission Strength" in node.inputs:
        node.inputs["Emission Strength"].default_value = emission
    return mat


def fresh_collection():
    old = bpy.data.collections.get("STEAMBLOOD_Environment")
    if old is not None:
        for obj in list(old.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(old)
    col = bpy.data.collections.new("STEAMBLOOD_Environment")
    bpy.context.scene.collection.children.link(col)
    return col


def begin(name, col):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    bm = bmesh.new()
    return obj, bm


def cube(bm, center, size):
    geom = bmesh.ops.create_cube(bm, size=1.0)
    for vert in geom["verts"]:
        vert.co.x = vert.co.x * size[0] + center[0]
        vert.co.y = vert.co.y * size[1] + center[1]
        vert.co.z = vert.co.z * size[2] + center[2]


def cylinder(bm, center, radius, depth, verts=8, axis="Z"):
    geom = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=verts, radius1=radius, radius2=radius, depth=depth
    )
    for vert in geom["verts"]:
        x, y, z = vert.co.x, vert.co.y, vert.co.z
        if axis == "Y":
            x, y, z = x, z, -y
        elif axis == "X":
            x, y, z = z, y, -x
        vert.co.x = x + center[0]
        vert.co.y = y + center[1]
        vert.co.z = z + center[2]


def gear(bm, center, radius, thick, teeth=8):
    geom = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=teeth * 2, radius1=radius, radius2=radius, depth=thick
    )
    for vert in geom["verts"]:
        if abs(vert.co.z) > thick * 0.4:
            continue
        angle = int(((vert.co.x) ** 2 + (vert.co.y) ** 2) > 0.0001)
        # push every other rim vert
    for vert in geom["verts"]:
        length = (vert.co.x ** 2 + vert.co.y ** 2) ** 0.5
        if length < radius * 0.7:
            continue
        slot = int((vert.co.x + radius) * 10) % 2
        scale = 1.28 if slot == 0 else 0.82
        vert.co.x = vert.co.x / max(length, 0.001) * radius * scale + center[0]
        vert.co.y = vert.co.y / max(length, 0.001) * radius * scale + center[1]
        vert.co.z += center[2]


def uv_box(bm):
    layer = bm.loops.layers.uv.verify()
    for face in bm.faces:
        for loop in face.loops:
            co = loop.vert.co
            loop[layer].uv = (co.x + co.z, co.y + co.z)


def finish(obj, bm, mat):
    uv_box(bm)
    for face in bm.faces:
        face.smooth = False
        face.material_index = 0
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.use_smooth = False
    return obj


def export(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    path = os.path.join(MODEL_DIR, obj.name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        global_scale=1.0,
        apply_unit_scale=True,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        use_mesh_modifiers=False,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
    )
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    print("exported", obj.name, tris)


def build(col, mats):
    def make(name, mat, draw):
        obj, bm = begin(name, col)
        draw(bm)
        finish(obj, bm, mats[mat])
        export(obj)

    make("Crate_Wood", "Wood", lambda bm: (
        cube(bm, (0, 0, 0.32), (0.7, 0.5, 0.64)),
        cube(bm, (0, 0, 0.66), (0.74, 0.54, 0.06)),
        cube(bm, (0.28, -0.22, 0.5), (0.04, 0.04, 0.04)),
        cube(bm, (-0.28, -0.22, 0.16), (0.04, 0.04, 0.04)),
        cube(bm, (0, 0, 0.34), (0.74, 0.06, 0.06)),
    ))
    make("Crate_Brass", "Brass", lambda bm: (
        cube(bm, (0, 0, 0.34), (0.72, 0.52, 0.68)),
        cube(bm, (0.28, 0, 0.34), (0.06, 0.56, 0.72)),
        cube(bm, (-0.28, 0, 0.34), (0.06, 0.56, 0.72)),
        cube(bm, (0.22, -0.28, 0.62), (0.05, 0.04, 0.05)),
        cube(bm, (-0.22, -0.28, 0.12), (0.05, 0.04, 0.05)),
        cube(bm, (0, -0.28, 0.34), (0.16, 0.03, 0.04)),
    ))
    make("Crate_Cyber", "DarkIron", lambda bm: (
        cube(bm, (0, 0, 0.32), (0.8, 0.5, 0.64)),
        cube(bm, (0, -0.26, 0.4), (0.4, 0.04, 0.18)),
    ))
    make("Barrel_Brass", "Brass", lambda bm: (
        cylinder(bm, (0, 0, 0.45), 0.28, 0.9, 8),
        cylinder(bm, (0, 0, 0.86), 0.3, 0.08, 8),
        cylinder(bm, (0, 0, 0.08), 0.3, 0.08, 8),
        cylinder(bm, (0, 0, 0.48), 0.3, 0.06, 8),
        cube(bm, (0.18, -0.22, 0.62), (0.05, 0.04, 0.05)),
        cube(bm, (-0.16, -0.2, 0.28), (0.04, 0.04, 0.04)),
    ))
    make("Barrel_Explosive", "Rust", lambda bm: (
        cylinder(bm, (0, 0, 0.45), 0.28, 0.9, 8),
        cylinder(bm, (0, 0, 0.45), 0.31, 0.16, 8),
        cylinder(bm, (0, 0, 0.78), 0.08, 0.12, 6),
        cube(bm, (0, -0.3, 0.55), (0.1, 0.02, 0.1)),
    ))
    make("Container_Cyber", "DarkIron", lambda bm: (
        cube(bm, (0, 0, 0.7), (1.6, 0.8, 1.4)),
        cube(bm, (0.7, 0, 1.15), (0.12, 0.12, 0.5)),
        cube(bm, (-0.7, 0, 1.15), (0.12, 0.12, 0.5)),
    ))
    make("Container_Brass", "Brass", lambda bm: (
        cube(bm, (0, 0, 0.75), (1.4, 0.7, 1.5)),
        cube(bm, (0, 0, 1.2), (1.2, 0.08, 0.08)),
    ))
    make("Pipe_Straight", "DarkIron", lambda bm: cylinder(bm, (0, 0, 0.12), 0.1, 1.4, 8, "Y"))
    make("Pipe_Corner", "Copper", lambda bm: (
        cylinder(bm, (0, -0.3, 0.12), 0.1, 0.7, 8, "Y"),
        cylinder(bm, (0.3, 0, 0.12), 0.1, 0.7, 8, "X"),
    ))
    make("Pipe_Valve", "Brass", lambda bm: (
        cylinder(bm, (0, 0, 0.16), 0.1, 0.8, 8, "Y"),
        cylinder(bm, (0, 0, 0.36), 0.18, 0.06, 8),
    ))
    make("Gear_Small", "Gunmetal", lambda bm: gear(bm, (0, 0, 0.06), 0.22, 0.08, 6))
    make("Gear_Medium", "DarkIron", lambda bm: gear(bm, (0, 0, 0.08), 0.36, 0.1, 8))
    make("Gear_Large", "Brass", lambda bm: gear(bm, (0, 0, 0.1), 0.55, 0.12, 8))
    make("Lamp_Wall", "Brass", lambda bm: (
        cube(bm, (0, 0.04, 0.2), (0.16, 0.08, 0.28)),
        cube(bm, (0, -0.12, 0.08), (0.22, 0.16, 0.08)),
        cube(bm, (0, -0.16, 0.08), (0.1, 0.04, 0.04)),
        cylinder(bm, (0, -0.2, 0.08), 0.04, 0.04, 6),
    ))
    make("Lamp_Ceiling", "DarkIron", lambda bm: (
        cylinder(bm, (0, 0, 0.35), 0.04, 0.4, 6),
        cylinder(bm, (0, 0, 0.12), 0.16, 0.08, 8),
    ))
    make("Door_Brass", "Brass", lambda bm: (
        cube(bm, (0, 0, 1.1), (1.1, 0.12, 2.2)),
        cube(bm, (0.42, -0.08, 1.0), (0.08, 0.06, 0.16)),
        cube(bm, (-0.4, -0.08, 1.7), (0.06, 0.04, 0.06)),
        cube(bm, (-0.4, -0.08, 0.5), (0.06, 0.04, 0.06)),
        cube(bm, (0, -0.08, 1.1), (0.7, 0.03, 0.08)),
    ))
    make("Door_Cyber", "DarkIron", lambda bm: (
        cube(bm, (0, 0, 1.15), (1.2, 0.1, 2.3)),
        cube(bm, (0, -0.06, 1.4), (0.5, 0.04, 0.18)),
    ))
    make("Press", "DarkIron", lambda bm: (
        cube(bm, (0, 0, 0.2), (2.2, 1.6, 0.4)),
        cube(bm, (-0.9, 0, 1.6), (0.28, 0.28, 2.8)),
        cube(bm, (0.9, 0, 1.6), (0.28, 0.28, 2.8)),
        cube(bm, (0, 0, 2.9), (2.2, 0.4, 0.28)),
        cube(bm, (0, 0, 2.2), (1.2, 0.9, 0.5)),
    ))
    make("Shredder", "Rust", lambda bm: (
        cube(bm, (0, 0, 0.35), (1.8, 1.4, 0.7)),
        cube(bm, (0, 0, 0.15), (1.2, 0.8, 0.3)),
        cylinder(bm, (0, 0, 0.55), 0.18, 1.3, 8, "X"),
        cylinder(bm, (0, 0, 0.85), 0.18, 1.3, 8, "X"),
    ))
    make("Throne", "Gunmetal", lambda bm: (
        cube(bm, (0, 0, 0.15), (1.6, 1.2, 0.3)),
        cube(bm, (0, 0.15, 0.55), (1.1, 0.8, 0.2)),
        cube(bm, (0, 0.45, 1.15), (1.2, 0.16, 1.3)),
        cube(bm, (-0.7, 0.1, 0.7), (0.18, 0.7, 0.7)),
        cube(bm, (0.7, 0.1, 0.7), (0.18, 0.7, 0.7)),
    ))
    make("Tree_Pine", "Wood", lambda bm: (
        cylinder(bm, (0, 0, 0.7), 0.12, 1.4, 6),
        cube(bm, (0, 0, 1.7), (0.7, 0.7, 0.7)),
        cube(bm, (0, 0, 2.2), (0.45, 0.45, 0.45)),
    ))
    make("Tree_Block", "Wood", lambda bm: (
        cube(bm, (0, 0, 0.6), (0.22, 0.22, 1.2)),
        cube(bm, (0, 0, 1.5), (0.9, 0.9, 0.7)),
    ))


def main():
    os.makedirs(MODEL_DIR, exist_ok=True)
    os.makedirs(TEX_DIR, exist_ok=True)
    if bpy.context.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    write_textures()
    mats = {
        "Brass": material("Brass", (0.62, 0.42, 0.18)),
        "Copper": material("Copper", (0.55, 0.28, 0.14)),
        "DarkIron": material("DarkIron", (0.16, 0.15, 0.15)),
        "Wood": material("Wood", (0.4, 0.24, 0.12)),
        "NeonCyan": material("NeonCyan", (0.1, 0.9, 1), 2.5),
        "NeonMagenta": material("NeonMagenta", (1, 0.1, 0.5), 2.5),
        "SteamOrange": material("SteamOrange", (1, 0.4, 0.08), 2.5),
        "Gunmetal": material("Gunmetal", (0.2, 0.21, 0.23)),
        "Concrete": material("Concrete", (0.3, 0.28, 0.26)),
        "Rust": material("Rust", (0.45, 0.16, 0.08)),
    }
    col = fresh_collection()
    build(col, mats)
    print("environment done")


if __name__ == "__main__":
    main()
