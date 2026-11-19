import bpy, os
from mathutils import Vector
folder = r"E:\RazrabIGR\My project\Assets\Models\Kenney\Blasters"
for name in sorted(os.listdir(folder)):
    if not name.lower().endswith(".glb"):
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(folder, name))
    mins = Vector((1e9,1e9,1e9)); maxs = Vector((-1e9,-1e9,-1e9))
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH":
            continue
        for c in obj.bound_box:
            w = obj.matrix_world @ Vector(c)
            mins = Vector((min(mins.x,w.x), min(mins.y,w.y), min(mins.z,w.z)))
            maxs = Vector((max(maxs.x,w.x), max(maxs.y,w.y), max(maxs.z,w.z)))
    size = maxs - mins
    axes = [("X", size.x), ("Y", size.y), ("Z", size.z)]
    axes.sort(key=lambda a: -a[1])
    print(f"{name} {size.x:.3f} {size.y:.3f} {size.z:.3f} long {axes[0][0]}")
