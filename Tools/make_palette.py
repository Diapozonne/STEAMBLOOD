import os
import struct
import zlib

ROOT = r"E:\RazrabIGR\My project"
TEMPLATE = os.path.join(ROOT, r"Assets\Textures\Blockouts\T_Brass.png.meta")
BRASS_MAT = os.path.join(ROOT, r"Assets\Materials\Blockouts\Mat_Brass.mat")

GUIDS = {
    "textures": {
        "T_Brass": "a11b045501a09a04faddb7c200f46001",
        "T_Copper": "a11b045501a09a04faddb7c200f46002",
        "T_DarkIron": "a11b045501a09a04faddb7c200f46003",
        "T_HumanSkin": "a11b045501a09a04faddb7c200f46004",
        "T_NeonCyan": "a11b045501a09a04faddb7c200f46005",
        "T_NeonMagenta": "a11b045501a09a04faddb7c200f46006",
        "T_SteamOrange": "a11b045501a09a04faddb7c200f46007",
        "T_Gunmetal": "a11b045501a09a04faddb7c200f46008",
    },
    "resources": {
        "T_Brass": "b22c045501a09a04faddb7c200f46001",
        "T_Copper": "b22c045501a09a04faddb7c200f46002",
        "T_DarkIron": "b22c045501a09a04faddb7c200f46003",
        "T_HumanSkin": "b22c045501a09a04faddb7c200f46004",
        "T_NeonCyan": "b22c045501a09a04faddb7c200f46005",
        "T_NeonMagenta": "b22c045501a09a04faddb7c200f46006",
        "T_SteamOrange": "b22c045501a09a04faddb7c200f46007",
        "T_Gunmetal": "b22c045501a09a04faddb7c200f46008",
    },
    "blockouts": {
        "T_Copper": "c33d045501a09a04faddb7c200f46002",
    },
}


def noise(x, y, seed):
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return (n & 255) / 255.0


def clamp(v):
    return max(0, min(255, int(v)))


def put(buf, w, x, y, rgb):
    if x < 0 or y < 0 or x >= w or y >= len(buf) // (w * 3):
        return
    i = (y * w + x) * 3
    buf[i:i + 3] = bytes(rgb)


def png_bytes(w, h, rgb):
    raw = b"".join(b"\x00" + rgb[y * w * 3:(y + 1) * w * 3] for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")


def brass(w=64):
    buf = bytearray(w * w * 3)
    for y in range(w):
        for x in range(w):
            n = noise(x, y, 3)
            r, g, b = 150 + n * 40, 108 + n * 24, 36 + n * 14
            if y % 9 == 0 and noise(x, 0, 9) > 0.45:
                r, g, b = r * 0.72, g * 0.72, b * 0.7
            if noise(x // 3, y // 3, 11) > 0.82:
                r, g, b = 78 + n * 20, 110, 62
            put(buf, w, x, y, (clamp(r), clamp(g), clamp(b)))
    for i in range(5):
        cx, cy = 8 + (i * 13) % 48, 10 + (i * 17) % 44
        for y in range(cy - 2, cy + 3):
            for x in range(cx - 2, cx + 3):
                if abs(x - cx) + abs(y - cy) <= 2:
                    put(buf, w, x, y, (92, 70, 32))
                if abs(x - cx) + abs(y - cy) <= 1:
                    put(buf, w, x, y, (196, 160, 70))
    return buf


def copper(w=64):
    buf = bytearray(w * w * 3)
    for y in range(w):
        for x in range(w):
            n = noise(x, y, 5)
            r, g, b = 168 + n * 30, 78 + n * 18, 36
            if noise(x // 2, y // 2, 8) > 0.72:
                r, g, b = 62, 118 + n * 30, 74
            if y % 13 == 2 and n > 0.4:
                r, g, b = r * 0.65, g * 0.7, b * 0.7
            put(buf, w, x, y, (clamp(r), clamp(g), clamp(b)))
    return buf


def iron(w=64):
    buf = bytearray(w * w * 3)
    for y in range(w):
        for x in range(w):
            n = noise(x, y, 7)
            r = g = b = 28 + n * 28
            if noise(x // 2, y // 2, 4) > 0.78:
                r, g, b = 140 + n * 40, 58, 28
            if n < 0.08:
                r, g, b = 12, 12, 12
            put(buf, w, x, y, (clamp(r), clamp(g), clamp(b)))
    return buf


def skin(w=64):
    buf = bytearray(w * w * 3)
    for y in range(w):
        for x in range(w):
            n = noise(x, y, 2)
            r, g, b = 198 + n * 24, 158 + n * 18, 124 + n * 12
            if (x + y) % 5 == 0 and n > 0.55:
                r, g, b = r - 18, g - 16, b - 12
            if 18 < y < 22 and 8 < x < 48:
                r, g, b = 150, 96, 88
            if y % 11 == 4:
                r, g, b = r - 10, g - 8, b - 6
            put(buf, w, x, y, (clamp(r), clamp(g), clamp(b)))
    return buf


def stripes(w, color, seed):
    buf = bytearray(w * w * 3)
    for y in range(w):
        for x in range(w):
            band = (y // 3) % 2 == 0 or (x // 10) == 1
            spark = noise(x, y, seed) > 0.92
            if spark:
                rgb = (255, 255, 255)
            elif band:
                rgb = color
            else:
                rgb = (8, 6, 10)
            put(buf, w, x, y, rgb)
    return buf


def steam(w=32):
    buf = bytearray(w * w * 3)
    for y in range(w):
        for x in range(w):
            n = noise(x, y, 15)
            rgb = (18, 10, 8)
            if n > 0.55:
                rgb = (210, 90 + int(n * 40), 18)
            if n > 0.9:
                rgb = (255, 210, 80)
            put(buf, w, x, y, rgb)
    return buf


def gunmetal(w=64):
    buf = bytearray(w * w * 3)
    for y in range(w):
        for x in range(w):
            n = noise(x, y, 6)
            v = 46 + n * 18
            if x % 16 == 0 or y % 16 == 0:
                v = 28
            if (x + y) % 21 == 0:
                v = 90
            put(buf, w, x, y, (clamp(v), clamp(v + 2), clamp(v + 6)))
    return buf


IMAGES = {
    "T_Brass": (64, brass()),
    "T_Copper": (64, copper()),
    "T_DarkIron": (64, iron()),
    "T_HumanSkin": (64, skin()),
    "T_NeonCyan": (32, stripes(32, (20, 240, 255), 21)),
    "T_NeonMagenta": (32, stripes(32, (255, 30, 160), 22)),
    "T_SteamOrange": (32, steam()),
    "T_Gunmetal": (64, gunmetal()),
}


def write_png(path, w, raw):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png_bytes(w, w, raw))


def meta_for(guid):
    text = open(TEMPLATE, encoding="utf-8").read()
    text = text.replace("guid: 23341df401a09a04faddb7c200f46e05", "guid: " + guid, 1)
    text = text.replace("maxTextureSize: 2048", "maxTextureSize: 64")
    text = text.replace("textureCompression: 1", "textureCompression: 0")
    text = text.replace("filterMode: 1", "filterMode: 0")
    text = text.replace("enableMipMap: 1", "enableMipMap: 0")
    return text


def ensure_meta(png_path, guid):
    meta = png_path + ".meta"
    if os.path.exists(meta):
        return
    with open(meta, "w", encoding="utf-8", newline="\n") as f:
        f.write(meta_for(guid))


def patch_texture_metas(folder):
    for name in os.listdir(folder):
        if not name.endswith(".png.meta"):
            continue
        path = os.path.join(folder, name)
        text = open(path, encoding="utf-8").read()
        text = text.replace("maxTextureSize: 2048", "maxTextureSize: 64")
        text = text.replace("textureCompression: 1", "textureCompression: 0")
        text = text.replace("filterMode: 1", "filterMode: 0")
        text = text.replace("enableMipMap: 1", "enableMipMap: 0")
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)


def patch_smoothing():
    models = os.path.join(ROOT, "Assets", "Models")
    for dirpath, _, files in os.walk(models):
        for name in files:
            if not name.endswith(".fbx.meta"):
                continue
            path = os.path.join(dirpath, name)
            text = open(path, encoding="utf-8").read()
            text = text.replace("normalSmoothAngle: 60", "normalSmoothAngle: 0")
            text = text.replace("normalImportMode: 0", "normalImportMode: 1")
            with open(path, "w", encoding="utf-8", newline="\n") as f:
                f.write(text)


def write_copper_mat():
    path = os.path.join(ROOT, r"Assets\Materials\Blockouts\Mat_Copper.mat")
    if os.path.exists(path):
        return
    text = open(BRASS_MAT, encoding="utf-8").read()
    text = text.replace("m_Name: Mat_Brass", "m_Name: Mat_Copper")
    text = text.replace("23341df401a09a04faddb7c200f46e05", GUIDS["blockouts"]["T_Copper"])
    text = text.replace("- _Metallic: 0.8", "- _Metallic: 0.7")
    text = text.replace("- _Smoothness: 0.3", "- _Smoothness: 0.35")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    meta = path + ".meta"
    if not os.path.exists(meta):
        with open(meta, "w", encoding="utf-8", newline="\n") as f:
            f.write(
                "fileFormatVersion: 2\n"
                "guid: d44e045501a09a04faddb7c200f46002\n"
                "NativeFormatImporter:\n"
                "  externalObjects: {}\n"
                "  mainObjectFileID: 2100000\n"
                "  userData: \n"
                "  assetBundleName: \n"
                "  assetBundleVariant: \n"
            )


def main():
    tex_dir = os.path.join(ROOT, "Assets", "Textures")
    res_dir = os.path.join(ROOT, "Assets", "Resources", "Palette")
    block_dir = os.path.join(ROOT, "Assets", "Textures", "Blockouts")
    for name, (w, raw) in IMAGES.items():
        write_png(os.path.join(tex_dir, name + ".png"), w, raw)
        write_png(os.path.join(res_dir, name + ".png"), w, raw)
        write_png(os.path.join(block_dir, name + ".png"), w, raw)
        ensure_meta(os.path.join(tex_dir, name + ".png"), GUIDS["textures"][name])
        ensure_meta(os.path.join(res_dir, name + ".png"), GUIDS["resources"][name])
        if name in GUIDS["blockouts"]:
            ensure_meta(os.path.join(block_dir, name + ".png"), GUIDS["blockouts"][name])
    patch_texture_metas(tex_dir)
    patch_texture_metas(res_dir)
    patch_texture_metas(block_dir)
    patch_smoothing()
    write_copper_mat()
    print("palette ok", len(IMAGES))


if __name__ == "__main__":
    main()
