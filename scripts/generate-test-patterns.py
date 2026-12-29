from __future__ import annotations

import math
import struct
from pathlib import Path

WIDTH, HEIGHT = 1920, 1080
OUT = Path("test-assets")


def write_bmp(path: Path, pixels: bytearray, width: int = WIDTH, height: int = HEIGHT) -> None:
    row_bytes = width * 3
    stride = (row_bytes + 3) & ~3
    padding = b"\x00" * (stride - row_bytes)
    pixel_bytes = bytearray()
    for y in range(height - 1, -1, -1):
        row = pixels[y * row_bytes:(y + 1) * row_bytes]
        # BMP stores pixels in BGR order.
        for x in range(0, len(row), 3):
            pixel_bytes.extend((row[x + 2], row[x + 1], row[x]))
        pixel_bytes.extend(padding)

    file_size = 14 + 40 + len(pixel_bytes)
    header = struct.pack("<2sIHHI", b"BM", file_size, 0, 0, 54)
    dib = struct.pack("<IIIHHIIIIII", 40, width, height, 1, 24, 0, len(pixel_bytes), 2835, 2835, 0, 0)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(header + dib + pixel_bytes)


def set_pixel(buf: bytearray, x: int, y: int, rgb: tuple[int, int, int]) -> None:
    i = (y * WIDTH + x) * 3
    buf[i:i + 3] = bytes(rgb)


def colorbars_ramp() -> bytearray:
    buf = bytearray(WIDTH * HEIGHT * 3)
    bars = [(235, 235, 235), (235, 235, 16), (16, 235, 235), (16, 235, 16),
            (235, 16, 235), (235, 16, 16), (16, 16, 235), (16, 16, 16)]
    for y in range(HEIGHT):
        for x in range(WIDTH):
            if y < HEIGHT // 2:
                rgb = bars[min(7, x * 8 // WIDTH)]
            else:
                v = int(255 * x / (WIDTH - 1))
                rgb = (v, v, v)
            set_pixel(buf, x, y, rgb)
    return buf


def fine_detail() -> bytearray:
    buf = bytearray(WIDTH * HEIGHT * 3)
    for y in range(HEIGHT):
        for x in range(WIDTH):
            band = y // (HEIGHT // 4)
            if band == 0:
                v = 255 if (x % 2) == 0 else 0
            elif band == 1:
                v = 255 if (x % 4) < 2 else 0
            elif band == 2:
                v = 255 if ((x // 2) + (y // 2)) % 2 == 0 else 0
            else:
                v = 255 if ((x + y) % 8) < 4 else 0
            set_pixel(buf, x, y, (v, v, v))
    return buf


def geometry() -> bytearray:
    buf = bytearray(WIDTH * HEIGHT * 3)
    cx, cy = WIDTH // 2, HEIGHT // 2
    for y in range(HEIGHT):
        for x in range(WIDTH):
            rgb = (24, 24, 24)
            if x % 64 == 0 or y % 64 == 0:
                rgb = (70, 70, 70)
            if abs(x - y * WIDTH / HEIGHT) < 1.5:
                rgb = (255, 255, 255)
            if abs(x - (WIDTH - 1 - y * WIDTH / HEIGHT)) < 1.5:
                rgb = (255, 220, 32)
            radius = math.hypot(x - cx, y - cy)
            if abs(radius - 260) < 2.0 or abs(radius - 130) < 2.0:
                rgb = (32, 220, 255)
            if 160 < x < 1760 and 160 < y < 920 and (x % 320 < 2 or y % 190 < 2):
                rgb = (255, 64, 64)
            set_pixel(buf, x, y, rgb)
    return buf


def smooth_gradient_noise() -> bytearray:
    buf = bytearray(WIDTH * HEIGHT * 3)
    for y in range(HEIGHT):
        for x in range(WIDTH):
            fx, fy = x / WIDTH, y / HEIGHT
            grain = (((x * 1103515245 + y * 12345) >> 16) & 31) - 15
            r = int(max(0, min(255, 35 + 175 * fx + 20 * math.sin(fy * 18) + grain)))
            g = int(max(0, min(255, 45 + 150 * fy + 18 * math.sin(fx * 13) + grain)))
            b = int(max(0, min(255, 80 + 120 * (1 - fx) + 15 * math.cos((fx + fy) * 22) + grain)))
            set_pixel(buf, x, y, (r, g, b))
    return buf


def main() -> None:
    OUT.mkdir(exist_ok=True)
    patterns = {
        "colorbars_ramp.bmp": colorbars_ramp,
        "fine_detail.bmp": fine_detail,
        "geometry.bmp": geometry,
        "smooth_gradient_noise.bmp": smooth_gradient_noise,
    }
    for filename, render in patterns.items():
        write_bmp(OUT / filename, render())
        print(f"created {OUT / filename}")


if __name__ == "__main__":
    main()
