import os
import struct
import zlib

ROOT = r"E:\RazrabIGR\My project"


def noise(x, y, seed):
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return (n & 255) / 255.0


def clamp(v):
    return 0 if v < 0 else 255 if v > 255 else int(v)


def png(w, h, rgb):
    raw = b"".join(b"\x00" + bytes(rgb[y * w * 3:(y + 1) * w * 3]) for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")


def fill(size, fn):
    buf = []
    for y in range(size):
        for x in range(size):
            buf.extend(fn(x, y))
    return buf


def brass(x, y):
    n = noise(x, y, 3)
    if x % 16 in (0, 15) or y % 16 in (0, 15):
        return (92, 64, 26)
    if x % 16 in (2, 13) and y % 16 in (2, 13):
        return (220, 176, 78)
    return (clamp(168 + n * 24), clamp(122 + n * 14), clamp(40 + n * 8))


def copper(x, y):
    n = noise(x, y, 5)
    if x % 16 in (0, 15) or y % 16 in (0, 15):
        return (110, 48, 28)
    if noise(x // 4, y // 4, 8) > 0.82:
        return (48, 130, 72)
    return (clamp(176 + n * 28), clamp(74 + n * 16), 34)


def iron(x, y):
    n = noise(x, y, 7)
    if x % 16 == 0 or y % 16 == 0:
        return (12, 12, 14)
    if x % 16 == 1 or y % 16 == 1:
        return (78, 80, 84)
    if noise(x // 3, y // 3, 4) > 0.86:
        return (150, 54, 28)
    v = clamp(34 + n * 18)
    return (v, v, v + 2)


def wood(x, y):
    n = noise(x, y, 9)
    if y % 8 == 0:
        return (48, 28, 14)
    plank = (y // 8) % 2
    if x % 7 == 0:
        return (96 - plank * 16, 58 - plank * 8, 28)
    base = 132 - plank * 28
    return (clamp(base + n * 18), clamp(78 - plank * 10 + n * 8), clamp(36 + n * 6))


def cyan(x, y):
    on = (y // 4) % 2 == 0
    if on and x % 8 == 0:
        return (180, 255, 255)
    return (20, 240, 255) if on else (6, 8, 14)


def magenta(x, y):
    on = (y // 4) % 2 == 0
    if on and x % 8 == 0:
        return (255, 180, 220)
    return (255, 24, 140) if on else (10, 4, 10)


def steam(x, y):
    if (x + y) % 8 < 2:
        return (255, 168, 32)
    n = noise(x, y, 15)
    if n > 0.9:
        return (255, 220, 90)
    return (28, 12, 8)


def gun(x, y):
    if x % 16 == 0 or y % 16 == 0:
        return (16, 18, 22)
    if x % 16 == 1 or y % 16 == 1:
        return (90, 96, 104)
    n = noise(x, y, 6)
    v = clamp(42 + n * 14)
    return (v, v + 2, v + 6)


def concrete(x, y):
    if x % 16 == 0 or y % 16 == 0:
        return (28, 26, 24)
    n = noise(x, y, 12)
    v = clamp(78 + n * 28)
    if n < 0.08:
        v = 48
    return (v, v - 2, v - 8)


def rust(x, y):
    n = noise(x, y, 13)
    if x % 16 in (0, 15) or y % 16 in (0, 15):
        return (70, 28, 14)
    if n > 0.82:
        return (180, 70, 24)
    return (clamp(128 + n * 40), clamp(52 + n * 16), clamp(22 + n * 8))


TEXTURES = {
    "T_Brass": (64, brass),
    "T_Copper": (64, copper),
    "T_DarkIron": (64, iron),
    "T_Wood": (32, wood),
    "T_NeonCyan": (32, cyan),
    "T_NeonMagenta": (32, magenta),
    "T_SteamOrange": (32, steam),
    "T_Gunmetal": (64, gun),
    "T_Concrete": (64, concrete),
    "T_Rust": (64, rust),
}

FOLDERS = [
    os.path.join(ROOT, "Assets", "Textures", "Environment"),
    os.path.join(ROOT, "Assets", "Textures"),
    os.path.join(ROOT, "Assets", "Textures", "Blockouts"),
    os.path.join(ROOT, "Assets", "Resources", "Palette"),
]


def main():
    written = 0
    for name, (size, fn) in TEXTURES.items():
        data = png(size, size, fill(size, fn))
        for folder in FOLDERS:
            path = os.path.join(folder, name + ".png")
            if not os.path.exists(path):
                if folder.endswith("Environment"):
                    os.makedirs(folder, exist_ok=True)
                else:
                    continue
            with open(path, "wb") as handle:
                handle.write(data)
            written += 1
            print(path)
    print("wrote", written)


if __name__ == "__main__":
    main()
