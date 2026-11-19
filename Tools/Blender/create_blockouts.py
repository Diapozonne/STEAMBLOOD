# STEAMBLOOD blockouts: low-poly, flat-shaded, PS1 / ULTRAKILL read.
# Re-run inside Blender: exec(open(r"E:/RazrabIGR/My project/Tools/Blender/create_blockouts.py", encoding="utf-8").read())

import math
import os
import traceback

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = r"E:/RazrabIGR/My project"
MODEL_DIR = os.path.join(ROOT, "Assets", "Models", "Blockouts")
TEX_DIR = os.path.join(ROOT, "Assets", "Textures", "Blockouts")
COLLECTION = "STEAMBLOOD_Blockouts"

MATERIALS = {}


def hash2(x, y, seed):
    n = (int(x) * 374761393 + int(y) * 668265263 + int(seed) * 1274126177) & 0xFFFFFFFF
    n ^= (n >> 13)
    n = (n * 1274126177) & 0xFFFFFFFF
    n ^= n >> 16
    return (n & 255) / 255.0


def clamp01(c):
    return tuple(max(0.0, min(1.0, v)) for v in c)


def blocky(x, y, size, cell, base, vary, seed):
    n = hash2(x // cell, y // cell, seed)
    col = [base[i] + (n - 0.5) * vary[i] for i in range(3)]
    if hash2(0, y // 2, seed + 3) > 0.84:
        col = [c * 0.52 for c in col]
    return clamp01(col)


def neon_tex(x, y, size, color):
    if y % 8 == 0:
        return tuple(c * 0.28 for c in color)
    if hash2(x // 4, y // 4, 11) > 0.88:
        return tuple(c * 0.35 for c in color)
    return color


def eye_tex(x, y, size):
    u = (x + 0.5) / size - 0.5
    v = (y + 0.5) / size - 0.5
    d = math.hypot(u, v) * 2.0
    if d < 0.26:
        return (0.02, 0.015, 0.015)
    if d < 0.58:
        return (0.32, 0.18, 0.1)
    if d < 0.92:
        return (0.86, 0.78, 0.68)
    return (0.42, 0.3, 0.24)


def make_image(name, size, shader):
    old = bpy.data.images.get(name)
    if old is not None:
        bpy.data.images.remove(old)
    img = bpy.data.images.new(name, size, size, alpha=False)
    pixels = [0.0] * (size * size * 4)
    for y in range(size):
        for x in range(size):
            r, g, b = shader(x, y, size)
            i = (y * size + x) * 4
            pixels[i] = r
            pixels[i + 1] = g
            pixels[i + 2] = b
            pixels[i + 3] = 1.0
    img.pixels.foreach_set(pixels)
    img.pack()
    path = os.path.join(TEX_DIR, name + ".png")
    img.filepath_raw = path
    img.file_format = "PNG"
    try:
        img.colorspace_settings.name = "sRGB"
    except (TypeError, AttributeError):
        pass
    img.save()
    print("texture", path)
    return img


def sock(node, *names):
    for item in node.inputs:
        if item.name in names or item.identifier in names:
            return item
    return None


def ensure_material(name, image, metallic, roughness, emission=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    for node in list(nt.nodes):
        if node.type == "TEX_IMAGE":
            nt.nodes.remove(node)
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = image
    tex.interpolation = "Closest"
    base = sock(bsdf, "Base Color")
    if base is not None:
        nt.links.new(tex.outputs["Color"], base)
    metallic_in = sock(bsdf, "Metallic")
    if metallic_in is not None:
        metallic_in.default_value = metallic
    rough_in = sock(bsdf, "Roughness")
    if rough_in is not None:
        rough_in.default_value = roughness
    strength = sock(bsdf, "Emission Strength")
    emit = sock(bsdf, "Emission Color", "Emission")
    if emission > 0.0 and emit is not None:
        nt.links.new(tex.outputs["Color"], emit)
        if strength is not None:
            strength.default_value = emission
    elif strength is not None:
        strength.default_value = 0.0
    MATERIALS[name] = mat
    return mat


def prepare_collection():
    scene = bpy.context.scene
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        scene.collection.children.link(col)
    else:
        for obj in list(col.objects):
            mesh = obj.data if obj.type == "MESH" else None
            bpy.data.objects.remove(obj, do_unlink=True)
            if mesh is not None and mesh.users == 0:
                bpy.data.meshes.remove(mesh)
    return col


def link(obj, col):
    if obj.name not in col.objects:
        col.objects.link(obj)
    for owner in list(obj.users_collection):
        if owner != col:
            owner.objects.unlink(obj)


class Builder:
    def __init__(self):
        self.bm = bmesh.new()
        self.mat_names = []

    def slot(self, name):
        if name not in self.mat_names:
            self.mat_names.append(name)
        return self.mat_names.index(name)

    def _paint(self, name):
        index = self.slot(name)
        for face in self.bm.faces:
            if not face.tag:
                face.material_index = index
                face.tag = True

    def _place(self, verts, center, axis):
        if axis == "X":
            rot = Matrix.Rotation(math.radians(90.0), 4, "Y")
        elif axis == "Y":
            rot = Matrix.Rotation(math.radians(90.0), 4, "X")
        else:
            rot = Matrix.Identity(4)
        bmesh.ops.rotate(self.bm, verts=verts, cent=Vector((0.0, 0.0, 0.0)), matrix=rot)
        bmesh.ops.translate(self.bm, verts=verts, vec=Vector(center))

    def box(self, center, size, mat, chamfer=0.0):
        geom = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = geom["verts"]
        bmesh.ops.scale(self.bm, verts=verts, vec=Vector(size))
        bmesh.ops.translate(self.bm, verts=verts, vec=Vector(center))
        if chamfer > 0.001:
            edges = list({e for v in verts for e in v.link_edges})
            try:
                bmesh.ops.bevel(
                    self.bm,
                    geom=edges,
                    offset=chamfer,
                    segments=1,
                    profile=0.5,
                    affect="EDGES",
                    clamp_overlap=True,
                )
            except TypeError:
                bmesh.ops.bevel(self.bm, geom=edges, offset=chamfer, segments=1)
        self._paint(mat)
        return verts

    def cyl(self, center, radius, length, segs, mat, axis="Z"):
        geom = bmesh.ops.create_cone(
            self.bm,
            cap_ends=True,
            segments=max(3, segs),
            radius1=radius,
            radius2=radius,
            depth=length,
        )
        verts = geom["verts"]
        self._place(verts, center, axis)
        self._paint(mat)
        return verts

    def sphere(self, center, scale, mat, u=8, v=5):
        geom = bmesh.ops.create_uvsphere(
            self.bm,
            u_segments=u,
            v_segments=max(3, v),
            radius=1.0,
        )
        verts = geom["verts"]
        bmesh.ops.scale(self.bm, verts=verts, vec=Vector(scale))
        bmesh.ops.translate(self.bm, verts=verts, vec=Vector(center))
        self._paint(mat)
        return verts

    def gear(self, center, radius, thick, teeth, mat, axis="X"):
        segs = max(4, teeth) * 2
        geom = bmesh.ops.create_cone(
            self.bm,
            cap_ends=True,
            segments=segs,
            radius1=radius,
            radius2=radius,
            depth=thick,
        )
        verts = geom["verts"]
        for vert in verts:
            ang = math.atan2(vert.co.y, vert.co.x)
            if ang < 0.0:
                ang += math.tau
            sector = int((ang / math.tau) * segs + 0.5) % segs
            length = math.hypot(vert.co.x, vert.co.y)
            if sector % 2 == 0 and length > radius * 0.35:
                scale = (radius * 1.45) / length
                vert.co.x *= scale
                vert.co.y *= scale
        self._place(verts, center, axis)
        self._paint(mat)
        return verts

    def cavity_box(self, center, size, shell, cavity):
        geom = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = geom["verts"]
        bmesh.ops.scale(self.bm, verts=verts, vec=Vector(size))
        bmesh.ops.translate(self.bm, verts=verts, vec=Vector(center))
        cube_faces = [f for f in self.bm.faces if not f.tag]
        self._paint(shell)
        front = [f for f in cube_faces if f.is_valid and f.normal.y < -0.8]
        if not front:
            return verts
        ret = bmesh.ops.extrude_face_region(self.bm, geom=front)
        pushed = [g for g in ret["geom"] if isinstance(g, bmesh.types.BMVert)]
        cx, _, cz = center
        for vert in pushed:
            vert.co.x = cx + (vert.co.x - cx) * 0.42
            vert.co.z = cz + (vert.co.z - cz) * 0.32
            vert.co.y += size[1] * 0.28
        cavity_index = self.slot(cavity)
        for face in front:
            if face.is_valid:
                face.material_index = cavity_index
        self._paint(cavity)
        return verts


def view3d():
    window = bpy.context.window
    if window is None:
        return None
    screen = window.screen
    for area in screen.areas:
        if area.type == "VIEW_3D":
            region = next((r for r in area.regions if r.type == "WINDOW"), None)
            if region is not None:
                return {"window": window, "screen": screen, "area": area, "region": region}
    return None


def box_uv(mesh):
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv = mesh.uv_layers.active.data
    for poly in mesh.polygons:
        n = poly.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            if ax >= ay and ax >= az:
                uv[li].uv = (co.y, co.z)
            elif ay >= ax and ay >= az:
                uv[li].uv = (co.x, co.z)
            else:
                uv[li].uv = (co.x, co.y)
    coords = [uv[i].uv for i in range(len(mesh.loops))]
    if not coords:
        return
    minx = min(c.x for c in coords)
    maxx = max(c.x for c in coords)
    miny = min(c.y for c in coords)
    maxy = max(c.y for c in coords)
    dx = max(maxx - minx, 1e-6)
    dy = max(maxy - miny, 1e-6)
    for i in range(len(mesh.loops)):
        u, v = uv[i].uv
        uv[i].uv = ((u - minx) / dx * 0.96 + 0.02, (v - miny) / dy * 0.96 + 0.02)


def smart_uv(obj):
    override = view3d()
    if override is None:
        print("smart uv skipped, no view3d", obj.name)
        return False
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    try:
        with bpy.context.temp_override(**override):
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
            bpy.ops.object.mode_set(mode="OBJECT")
        return True
    except Exception as exc:
        print("smart uv failed", obj.name, exc)
        try:
            if bpy.context.mode != "OBJECT":
                bpy.ops.object.mode_set(mode="OBJECT")
        except Exception:
            pass
        return False


def stamp_front(obj, mat_names):
    mesh = obj.data
    if not mesh.uv_layers or not mesh.materials:
        return
    wanted = set()
    for index, mat in enumerate(mesh.materials):
        if mat is not None and mat.name in mat_names:
            wanted.add(index)
    if not wanted:
        return
    uv = mesh.uv_layers.active.data
    for poly in mesh.polygons:
        if poly.material_index not in wanted or poly.normal.y > -0.45:
            continue
        xs = []
        zs = []
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            xs.append(co.x)
            zs.append(co.z)
        minx, maxx = min(xs), max(xs)
        minz, maxz = min(zs), max(zs)
        dx = max(maxx - minx, 1e-6)
        dz = max(maxz - minz, 1e-6)
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            uv[li].uv = ((co.x - minx) / dx, (co.z - minz) / dz)


def finish(builder, name, col):
    mesh = bpy.data.meshes.new(name)
    bmesh.ops.recalc_face_normals(builder.bm, faces=list(builder.bm.faces))
    for edge in builder.bm.edges:
        edge.smooth = False
    builder.bm.to_mesh(mesh)
    builder.bm.free()
    mesh.update()
    for poly in mesh.polygons:
        poly.use_smooth = False
    if hasattr(mesh, "use_auto_smooth"):
        mesh.use_auto_smooth = False
    obj = bpy.data.objects.new(name, mesh)
    link(obj, col)
    for mat_name in builder.mat_names:
        mesh.materials.append(MATERIALS[mat_name])
    box_uv(mesh)
    if smart_uv(obj):
        pass
    stamp_front(obj, ("HumanEye", "NeonCyan", "NeonMagenta", "SteamOrange"))
    tris = sum(max(0, len(poly.vertices) - 2) for poly in mesh.polygons)
    dims = tuple(round(v, 3) for v in obj.dimensions)
    print(f"{name}: {tris} tris, dims {dims}")
    return obj


def empty(name, loc, parent, col):
    obj = bpy.data.objects.new(name, None)
    obj.empty_display_size = 0.04
    link(obj, col)
    obj.parent = parent
    obj.location = Vector(loc)
    return obj


def build_hamer(col):
    b = Builder()
    b.box((0.0, 0.0, 0.56), (0.4, 0.26, 0.28), "HumanSkin", 0.016)
    b.box((0.0, 0.0, 0.82), (0.3, 0.2, 0.26), "HumanSkin")
    b.box((0.0, 0.0, 1.14), (0.52, 0.3, 0.38), "HumanSkin", 0.018)
    b.box((-0.34, 0.0, 1.34), (0.28, 0.24, 0.2), "HumanSkin")
    b.box((0.34, 0.0, 1.34), (0.28, 0.24, 0.2), "HumanSkin")
    b.box((0.0, 0.0, 1.52), (0.16, 0.16, 0.34), "HumanSkin")
    b.cyl((0.0, 0.0, 1.66), 0.11, 0.04, 8, "Brass", "Z")
    b.cyl((-0.045, 0.07, 1.5), 0.016, 0.22, 5, "Brass", "Z")
    b.cyl((0.045, 0.09, 1.48), 0.014, 0.18, 5, "DarkMetal", "Z")
    b.box((0.0, -0.02, 1.84), (0.28, 0.26, 0.32), "HumanSkin", 0.014)
    b.cyl((0.07, -0.175, 1.85), 0.042, 0.02, 8, "HumanEye", "Y")
    b.box((-0.06, -0.175, 1.84), (0.06, 0.03, 0.07), "DarkMetal")
    b.box((-0.01, -0.175, 1.84), (0.012, 0.015, 0.26), "NeonCyan")
    b.box((0.0, -0.17, 1.12), (0.014, 0.016, 0.32), "NeonCyan")
    for side in (-1.0, 1.0):
        b.cyl((side * 0.46, 0.0, 1.14), 0.075, 0.32, 6, "HumanSkin", "Z")
        b.cyl((side * 0.46, 0.0, 1.0), 0.095, 0.035, 6, "Brass", "Z")
        b.cyl((side * 0.46, 0.0, 0.8), 0.058, 0.26, 6, "HumanSkin", "Z")
        b.cyl((side * 0.46, 0.0, 0.7), 0.078, 0.03, 6, "Brass", "Z")
        b.box((side * 0.46, -0.05, 0.84), (0.05, 0.016, 0.06), "NeonCyan")
        b.box((side * 0.5, -0.02, 0.76), (0.02, 0.028, 0.04), "Brass")
        b.box((side * 0.46, -0.01, 0.58), (0.09, 0.07, 0.1), "HumanSkin")
        b.box((side * 0.14, 0.0, 0.4), (0.16, 0.18, 0.38), "HumanSkin")
        b.gear((side * 0.14, -0.12, 0.24), 0.07, 0.03, 5, "Brass", "X")
        b.box((side * 0.14, 0.0, 0.13), (0.13, 0.15, 0.22), "HumanSkin")
        b.box((side * 0.14, -0.03, 0.045), (0.15, 0.26, 0.09), "Brass")
    root = finish(b, "Hamer", col)

    plates = Builder()
    plates.box((-0.075, -0.19, 1.96), (0.13, 0.02, 0.07), "Brass")
    plates.box((-0.075, -0.19, 1.72), (0.13, 0.02, 0.07), "Brass")
    plates.box((-0.125, -0.19, 1.84), (0.04, 0.02, 0.26), "Brass")
    for z in (1.96, 1.72):
        plates.cyl((-0.12, -0.205, z), 0.01, 0.01, 5, "DarkMetal", "Y")
    child = finish(plates, "HamerPlates", col)
    child.parent = root
    child.location = Vector((0.0, 0.0, 0.0))
    return root


def build_steam_worker(col):
    b = Builder()
    b.box((0.0, 0.0, 0.9), (0.68, 0.48, 1.1), "Brass", 0.03)
    b.box((0.0, -0.02, 1.62), (0.34, 0.32, 0.36), "Brass", 0.012)
    b.sphere((0.0, -0.3, 1.05), (0.22, 0.16, 0.22), "SteamOrange", 6, 4)
    b.cyl((0.0, 0.0, 1.4), 0.22, 0.045, 8, "NeonCyan", "Z")
    for side in (-1.0, 1.0):
        b.cyl((side * 0.48, 0.0, 1.12), 0.07, 0.46, 6, "DarkIron", "Z")
        b.cyl((side * 0.48, -0.18, 1.18), 0.04, 0.32, 6, "Brass", "Y")
        b.cyl((side * 0.48, 0.0, 0.92), 0.095, 0.04, 6, "Brass", "Z")
        b.box((side * 0.16, 0.0, 0.26), (0.16, 0.18, 0.52), "DarkIron")
        b.box((side * 0.16, -0.02, 0.05), (0.18, 0.24, 0.1), "Brass")
    b.box((-0.08, -0.2, 1.66), (0.06, 0.04, 0.06), "SteamOrange")
    b.box((0.08, -0.2, 1.66), (0.06, 0.04, 0.06), "SteamOrange")
    b.cyl((-0.14, 0.22, 1.15), 0.032, 0.42, 5, "Brass", "Z")
    b.cyl((0.14, 0.24, 1.02), 0.028, 0.32, 5, "DarkIron", "Z")
    b.cyl((0.0, 0.27, 1.32), 0.055, 0.02, 8, "Brass", "Y")
    b.cyl((0.0, 0.285, 1.32), 0.02, 0.012, 6, "SteamOrange", "Y")
    for x, z in ((-0.22, 1.25), (0.22, 1.25), (-0.22, 0.72), (0.22, 0.72)):
        b.sphere((x, -0.26, z), (0.028, 0.022, 0.028), "DarkMetal", 4, 3)
    b.box((0.08, -0.42, 1.22), (0.1, 0.012, 0.12), "SteamOrange")
    b.box((-0.05, -0.48, 1.32), (0.07, 0.012, 0.09), "SteamOrange")
    return finish(b, "SteamWorker", col)


def build_gear_hound(col):
    b = Builder()
    b.box((0.0, 0.0, 0.46), (0.52, 0.95, 0.32), "Brass", 0.016)
    b.cavity_box((0.0, -0.55, 0.58), (0.3, 0.28, 0.24), "Brass", "DarkIron")
    b.gear((0.0, 0.32, 0.68), 0.13, 0.045, 5, "SteamOrange", "Y")
    b.gear((0.15, 0.24, 0.58), 0.07, 0.035, 4, "SteamOrange", "Y")
    b.gear((-0.14, 0.3, 0.6), 0.055, 0.028, 4, "Brass", "Y")
    b.gear((0.02, 0.34, 0.78), 0.045, 0.022, 4, "NeonCyan", "Y")
    b.cyl((0.08, -0.62, 0.78), 0.012, 0.14, 4, "DarkIron", "Z")
    b.sphere((0.08, -0.62, 0.86), (0.02, 0.02, 0.02), "SteamOrange", 4, 3)
    for x in (-0.06, 0.0, 0.06):
        b.box((x, -0.68, 0.52), (0.022, 0.035, 0.045), "DarkMetal")
    for x, y in ((-0.18, -0.28), (0.18, -0.28), (-0.18, 0.28), (0.18, 0.28)):
        b.cyl((x, y, 0.2), 0.045, 0.34, 6, "DarkIron", "Z")
        b.gear((x, y - 0.02, 0.16), 0.065, 0.028, 4, "Brass", "X")
        b.box((x, y, 0.035), (0.08, 0.11, 0.07), "Brass")
    return finish(b, "GearHound", col)


def build_neon_soldier(col):
    b = Builder()
    b.sphere((0.0, 0.0, 0.98), (0.36, 0.26, 0.62), "DarkChrome", 8, 6)
    b.box((0.0, -0.02, 1.74), (0.32, 0.28, 0.3), "DarkChrome", 0.014)
    b.box((0.0, -0.17, 1.76), (0.18, 0.03, 0.06), "NeonCyan")
    b.box((0.0, -0.18, 1.15), (0.46, 0.04, 0.42), "DarkChrome", 0.01)
    b.box((-0.3, 0.0, 1.28), (0.14, 0.24, 0.22), "DarkChrome", 0.008)
    b.box((0.3, 0.0, 1.28), (0.14, 0.24, 0.22), "DarkChrome", 0.008)
    b.box((0.0, -0.2, 1.05), (0.03, 0.02, 0.72), "NeonCyan")
    b.box((-0.22, -0.16, 0.95), (0.025, 0.02, 0.5), "NeonMagenta")
    b.box((0.22, -0.16, 0.82), (0.025, 0.02, 0.42), "NeonCyan")
    b.cyl((0.36, -0.32, 1.15), 0.035, 0.38, 6, "NeonCyan", "Y")
    b.cyl((-0.16, -0.02, 1.1), 0.012, 0.45, 4, "NeonMagenta", "Z")
    b.cyl((0.16, 0.06, 0.95), 0.012, 0.38, 4, "NeonCyan", "Z")
    b.box((0.0, -0.2, 0.62), (0.28, 0.02, 0.08), "DarkChrome")
    for side in (-1.0, 1.0):
        b.box((side * 0.12, 0.0, 0.28), (0.14, 0.16, 0.52), "DarkChrome")
        b.box((side * 0.12, -0.02, 0.045), (0.16, 0.24, 0.09), "DarkChrome")
    root = finish(b, "NeonSoldier", col)
    empty("Barrel", (0.36, -0.52, 1.15), root, col)
    return root


def build_spark_drone(col):
    b = Builder()
    b.sphere((0.0, 0.0, 0.35), (0.22, 0.2, 0.18), "DarkChrome", 8, 5)
    for x, y in ((1.0, 1.0), (1.0, -1.0), (-1.0, 1.0), (-1.0, -1.0)):
        b.box((x * 0.32, y * 0.18, 0.38), (0.2, 0.16, 0.035), "NeonCyan")
    b.box((0.0, -0.2, 0.38), (0.1, 0.035, 0.07), "NeonCyan")
    b.cyl((0.08, 0.0, 0.54), 0.012, 0.14, 5, "DarkChrome", "Z")
    b.cyl((-0.08, 0.0, 0.54), 0.012, 0.14, 5, "DarkChrome", "Z")
    b.sphere((0.08, 0.0, 0.62), (0.028, 0.028, 0.028), "NeonMagenta", 5, 3)
    b.sphere((-0.08, 0.0, 0.62), (0.028, 0.028, 0.028), "NeonCyan", 5, 3)
    b.cyl((0.0, 0.0, 0.38), 0.008, 0.48, 4, "NeonCyan", "X")
    b.cyl((0.0, 0.0, 0.36), 0.008, 0.32, 4, "NeonMagenta", "Y")
    return finish(b, "SparkDrone", col)


def build_discharger(col):
    b = Builder()
    b.box((0.0, 0.0, 0.82), (0.62, 0.44, 1.05), "DarkChrome", 0.02)
    b.box((0.0, -0.02, 1.5), (0.3, 0.26, 0.32), "DarkChrome", 0.012)
    b.box((0.0, -0.16, 1.54), (0.14, 0.03, 0.05), "NeonCyan")
    for side, glow in ((-1.0, "NeonCyan"), (1.0, "NeonMagenta")):
        b.cyl((side * 0.5, -0.02, 1.08), 0.07, 0.42, 6, "DarkChrome", "X")
        b.sphere((side * 0.78, -0.16, 1.08), (0.12, 0.12, 0.12), glow, 6, 4)
        b.cyl((side * 0.28, 0.08, 1.38), 0.09, 0.1, 8, "DarkChrome", "Z")
        b.cyl((side * 0.28, 0.08, 1.38), 0.045, 0.14, 6, glow, "Z")
        b.box((side * 0.16, 0.0, 0.26), (0.16, 0.18, 0.52), "DarkChrome")
        b.box((side * 0.16, -0.02, 0.045), (0.18, 0.24, 0.09), "DarkChrome")
        b.cyl((side * 0.28, 0.14, 1.15), 0.012, 0.22, 4, "DarkChrome", "Z")
    b.cyl((0.0, 0.02, 1.15), 0.012, 0.7, 4, "NeonCyan", "X")
    return finish(b, "Discharger", col)


def build_pistol(col):
    b = Builder()
    b.box((0.0, 0.0, -0.02), (0.03, 0.045, 0.1), "Gunmetal")
    b.box((0.0, -0.06, 0.03), (0.034, 0.13, 0.05), "Gunmetal")
    b.box((0.0, -0.055, 0.055), (0.028, 0.11, 0.028), "Brass")
    b.cyl((0.0, -0.15, 0.032), 0.011, 0.1, 6, "Gunmetal", "Y")
    b.cyl((0.0, -0.11, 0.032), 0.017, 0.016, 8, "Brass", "Y")
    b.box((0.0, -0.02, 0.0), (0.02, 0.02, 0.03), "DarkMetal")
    b.box((0.0, -0.09, 0.075), (0.008, 0.02, 0.012), "NeonCyan")
    b.cyl((0.02, -0.05, 0.045), 0.005, 0.008, 5, "Brass", "X")
    b.cyl((-0.02, -0.09, 0.045), 0.005, 0.008, 5, "Brass", "X")
    root = finish(b, "Weapon_Pistol", col)
    empty("Muzzle", (0.0, -0.2, 0.032), root, col)
    return root


def build_rifle(col):
    b = Builder()
    b.box((0.0, -0.05, -0.04), (0.04, 0.06, 0.12), "Gunmetal")
    b.box((0.0, -0.16, 0.02), (0.06, 0.42, 0.07), "Gunmetal", 0.006)
    b.box((0.0, -0.12, 0.06), (0.045, 0.28, 0.03), "Brass")
    b.cyl((0.0, -0.42, 0.025), 0.016, 0.28, 6, "Gunmetal", "Y")
    b.cyl((0.045, -0.1, 0.0), 0.04, 0.07, 8, "Brass", "X")
    b.cyl((0.0, -0.28, 0.025), 0.028, 0.02, 8, "Brass", "Y")
    b.cyl((0.0, -0.5, 0.025), 0.022, 0.018, 8, "NeonCyan", "Y")
    b.box((0.0, -0.22, 0.075), (0.012, 0.08, 0.02), "DarkMetal")
    b.cyl((0.0, -0.16, 0.065), 0.018, 0.012, 6, "Brass", "Z")
    b.box((-0.028, -0.22, 0.035), (0.008, 0.008, 0.008), "DarkMetal")
    b.box((0.028, -0.08, 0.035), (0.008, 0.008, 0.008), "DarkMetal")
    root = finish(b, "Weapon_SteamRifle", col)
    empty("Muzzle", (0.0, -0.56, 0.025), root, col)
    return root


def build_shotgun(col):
    b = Builder()
    b.box((0.0, -0.02, -0.04), (0.04, 0.05, 0.11), "Gunmetal")
    b.box((0.0, -0.12, 0.02), (0.07, 0.22, 0.06), "Gunmetal", 0.005)
    for side in (-1.0, 1.0):
        b.cyl((side * 0.018, -0.32, 0.028), 0.013, 0.32, 6, "Gunmetal", "Y")
        b.cyl((side * 0.018, -0.22, 0.028), 0.02, 0.016, 8, "NeonCyan", "Y")
    b.box((0.0, -0.16, 0.055), (0.05, 0.1, 0.02), "Brass")
    b.cyl((0.0, -0.08, 0.055), 0.016, 0.012, 6, "Brass", "Z")
    b.box((0.03, -0.14, 0.03), (0.008, 0.008, 0.008), "DarkMetal")
    root = finish(b, "Weapon_Shotgun", col)
    empty("Muzzle", (0.0, -0.48, 0.028), root, col)
    return root


def build_rocket(col):
    b = Builder()
    b.box((0.0, -0.02, -0.06), (0.05, 0.06, 0.14), "Gunmetal")
    b.cyl((0.0, -0.28, 0.02), 0.045, 0.62, 8, "Gunmetal", "Y")
    b.cyl((0.0, -0.1, 0.02), 0.06, 0.03, 8, "Brass", "Y")
    b.cyl((0.0, -0.5, 0.02), 0.055, 0.025, 8, "NeonCyan", "Y")
    b.box((0.0, -0.16, 0.09), (0.02, 0.08, 0.05), "Brass")
    b.box((0.0, -0.2, 0.13), (0.03, 0.04, 0.03), "DarkMetal")
    b.cyl((-0.04, -0.2, 0.04), 0.008, 0.01, 5, "Brass", "X")
    b.cyl((0.04, -0.35, 0.05), 0.008, 0.01, 5, "Brass", "X")
    root = finish(b, "Weapon_RocketLauncher", col)
    empty("Muzzle", (0.0, -0.6, 0.02), root, col)
    return root


def build_blade(col):
    b = Builder()
    verts = b.box((0.0, -0.16, 0.0), (0.045, 0.36, 0.012), "NeonCyan")
    for vert in verts:
        if vert.is_valid and vert.co.y < -0.28:
            vert.co.x *= 0.15
            vert.co.z *= 0.35
    b.box((0.0, 0.02, -0.01), (0.03, 0.1, 0.04), "Brass")
    return finish(b, "Weapon_Blade", col)


def select_tree(root):
    bpy.ops.object.select_all(action="DESELECT")

    def walk(obj):
        obj.select_set(True)
        for child in obj.children:
            walk(child)

    walk(root)
    bpy.context.view_layer.objects.active = root


def export_fbx(root, filename):
    select_tree(root)
    path = os.path.join(MODEL_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH", "EMPTY"},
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
    print("exported", path)


def main():
    os.makedirs(MODEL_DIR, exist_ok=True)
    os.makedirs(TEX_DIR, exist_ok=True)
    try:
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
    except Exception:
        pass

    scene = bpy.context.scene
    old_system = scene.unit_settings.system
    old_scale = scene.unit_settings.scale_length
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    images = {
        "T_HumanSkin": make_image("T_HumanSkin", 64, lambda x, y, s: blocky(x, y, s, 4, (0.83, 0.66, 0.52), (0.1, 0.07, 0.05), 1)),
        "T_HumanEye": make_image("T_HumanEye", 32, eye_tex),
        "T_Brass": make_image("T_Brass", 64, lambda x, y, s: blocky(x, y, s, 4, (0.74, 0.52, 0.22), (0.16, 0.1, 0.06), 2)),
        "T_NeonCyan": make_image("T_NeonCyan", 64, lambda x, y, s: neon_tex(x, y, s, (0.15, 0.95, 1.0))),
        "T_NeonMagenta": make_image("T_NeonMagenta", 64, lambda x, y, s: neon_tex(x, y, s, (1.0, 0.12, 0.55))),
        "T_DarkMetal": make_image("T_DarkMetal", 64, lambda x, y, s: blocky(x, y, s, 4, (0.05, 0.05, 0.06), (0.04, 0.04, 0.04), 4)),
        "T_SteamOrange": make_image("T_SteamOrange", 64, lambda x, y, s: neon_tex(x, y, s, (1.0, 0.38, 0.08))),
        "T_DarkIron": make_image("T_DarkIron", 64, lambda x, y, s: blocky(x, y, s, 4, (0.14, 0.1, 0.08), (0.06, 0.04, 0.03), 5)),
        "T_DarkChrome": make_image("T_DarkChrome", 64, lambda x, y, s: blocky(x, y, s, 4, (0.16, 0.18, 0.2), (0.06, 0.06, 0.07), 6)),
        "T_Gunmetal": make_image("T_Gunmetal", 64, lambda x, y, s: blocky(x, y, s, 4, (0.22, 0.23, 0.25), (0.08, 0.08, 0.08), 7)),
    }
    specs = {
        "HumanSkin": ("T_HumanSkin", 0.0, 0.7, 0.0),
        "HumanEye": ("T_HumanEye", 0.0, 0.35, 0.0),
        "Brass": ("T_Brass", 0.8, 0.3, 0.0),
        "NeonCyan": ("T_NeonCyan", 0.0, 0.45, 2.0),
        "NeonMagenta": ("T_NeonMagenta", 0.0, 0.45, 2.0),
        "DarkMetal": ("T_DarkMetal", 0.7, 0.55, 0.0),
        "SteamOrange": ("T_SteamOrange", 0.1, 0.4, 1.5),
        "DarkIron": ("T_DarkIron", 0.45, 0.7, 0.0),
        "DarkChrome": ("T_DarkChrome", 0.9, 0.28, 0.0),
        "Gunmetal": ("T_Gunmetal", 0.75, 0.4, 0.0),
    }
    for name, (image, metallic, rough, emission) in specs.items():
        ensure_material(name, images[image], metallic, rough, emission)

    col = prepare_collection()
    builders = [
        ("Hamer.fbx", build_hamer),
        ("SteamWorker.fbx", build_steam_worker),
        ("GearHound.fbx", build_gear_hound),
        ("NeonSoldier.fbx", build_neon_soldier),
        ("SparkDrone.fbx", build_spark_drone),
        ("Discharger.fbx", build_discharger),
        ("Weapon_Pistol.fbx", build_pistol),
        ("Weapon_SteamRifle.fbx", build_rifle),
        ("Weapon_Shotgun.fbx", build_shotgun),
        ("Weapon_RocketLauncher.fbx", build_rocket),
        ("Weapon_Blade.fbx", build_blade),
    ]
    roots = []
    try:
        for filename, fn in builders:
            try:
                root = fn(col)
                export_fbx(root, filename)
                roots.append(root)
            except Exception:
                traceback.print_exc()
                print("FAILED", filename)
    finally:
        scene.unit_settings.system = old_system
        scene.unit_settings.scale_length = old_scale

    for index, root in enumerate(roots):
        root.location.x = 20.0 + index * 3.2
    print("done", len(roots), "of", len(builders))


main()
