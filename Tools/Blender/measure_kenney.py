import bpy

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=r"E:\RazrabIGR\My project\Assets\Models\Kenney\Blasters\blaster-b.fbx")
print("--- BLASTER B ---")
for o in bpy.context.scene.objects:
    if o.type != "MESH":
        print(o.name, o.type, "loc", tuple(round(c, 3) for c in o.location), "scale", tuple(round(c, 3) for c in o.scale))
        continue
    xs = [v.co.x for v in o.data.vertices]
    ys = [v.co.y for v in o.data.vertices]
    zs = [v.co.z for v in o.data.vertices]
    print(o.name, "verts", len(xs),
          "x", round(min(xs), 3), round(max(xs), 3),
          "y", round(min(ys), 3), round(max(ys), 3),
          "z", round(min(zs), 3), round(max(zs), 3),
          "worldscale", tuple(round(c, 3) for c in o.matrix_world.to_scale()))

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=r"E:\RazrabIGR\My project\Assets\Models\Kenney\Characters\characterMedium.fbx")
print("--- CHARACTER ---")
mn = [1e9, 1e9, 1e9]
mx = [-1e9, -1e9, -1e9]
meshes = 0
for o in bpy.context.scene.objects:
    if o.type != "MESH":
        continue
    meshes += 1
    for v in o.data.vertices:
        w = o.matrix_world @ v.co
        mn[0] = min(mn[0], w.x); mn[1] = min(mn[1], w.y); mn[2] = min(mn[2], w.z)
        mx[0] = max(mx[0], w.x); mx[1] = max(mx[1], w.y); mx[2] = max(mx[2], w.z)
print("meshes", meshes, "min", [round(c, 3) for c in mn], "max", [round(c, 3) for c in mx])
