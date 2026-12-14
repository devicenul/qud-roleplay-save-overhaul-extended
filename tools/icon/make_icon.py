"""Generate original Caves of Qud-style pixel-art icons for the mod.

Outputs:
- mod/preview.png      (500x500 RGBA PNG, matching original preview.png dimensions)
- docs/icon/icon-512.png (512x512 RGBA PNG, for Steam Workshop & README header)

Draws on a crisp 64x64 pixel grid using Qud's dark-teal/cyan/yellow UI palette
and upscales via nearest-neighbour (no blur). Uses only Python stdlib.
"""

from __future__ import annotations

import os
import struct
import zlib
from pathlib import Path

# Qud UI palette (sampled/inspired from docs/screenshots/saves-list.jpg)
BG_OUTER = (8, 28, 28, 255)        # #081c1c deep margin
BG_PANEL = (11, 42, 42, 255)       # #0b2a2a main Qud panel teal
BG_INNER = (15, 59, 58, 255)       # #0f3b3a inner panel teal

FRAME_DIM = (33, 84, 88, 255)      # #215458 muted teal border
FRAME_CYAN = (64, 164, 185, 255)   # #40a4b9 Qud UI cyan
FRAME_BRIGHT = (119, 191, 207, 255)  # #77bfcf bright cyan accent

OUTLINE = (5, 18, 20, 255)         # #051214 crisp pixel outline

# Stacked checkpoint disks (back -> middle -> front)
DISK1_BODY = (24, 74, 82, 255)     # #184a52
DISK1_HIGH = (41, 114, 126, 255)   # #29727e
DISK1_SHUTTER = (54, 132, 145, 255)

DISK2_BODY = (36, 108, 122, 255)   # #246c7a
DISK2_HIGH = (64, 164, 185, 255)   # #40a4b9
DISK2_SHUTTER = (92, 178, 196, 255)

DISK3_BODY = (64, 164, 185, 255)   # #40a4b9 hero cyan
DISK3_LIGHT = (119, 191, 207, 255) # #77bfcf bevel highlight
DISK3_SHADOW = (36, 110, 128, 255) # #246e80 bevel shadow

SHUTTER_BASE = (186, 230, 236, 255)
SHUTTER_WHITE = (242, 252, 252, 255)
SHUTTER_SHADOW = (119, 191, 207, 255)

LABEL_BG = (15, 59, 58, 255)
LABEL_CARD = (228, 244, 243, 255)
LABEL_STRIPE_CYAN = (64, 164, 185, 255)
LABEL_STRIPE_DARK = (20, 72, 76, 255)
LABEL_GOLD = (207, 192, 65, 255)

# Signature starred-checkpoint badge (Qud yellow)
STAR_BASE = (207, 192, 65, 255)    # #cfc041 Qud yellow
STAR_LIGHT = (240, 229, 118, 255)  # #f0e576 highlight facet
STAR_WHITE = (255, 252, 218, 255)  # #fffcda sparkle tip
STAR_SHADOW = (148, 130, 32, 255)  # #948220 ochre shadow facet


def make_canvas(w: int, h: int, color: tuple[int, int, int, int]) -> list[list[tuple[int, int, int, int]]]:
    return [[color for _ in range(w)] for _ in range(h)]


def set_px(canvas, x: int, y: int, color: tuple[int, int, int, int]) -> None:
    if 0 <= y < len(canvas) and 0 <= x < len(canvas[0]):
        canvas[y][x] = color


def fill_rect(canvas, x0: int, y0: int, x1: int, y1: int, color: tuple[int, int, int, int]) -> None:
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            set_px(canvas, x, y, color)


def draw_qud_frame(canvas) -> None:
    """Draw a Qud-inspired double-beveled teal/cyan UI frame with corner ticks."""
    w = len(canvas[0])
    h = len(canvas)

    # Outer dark margin (0..1 and 62..63)
    fill_rect(canvas, 0, 0, w - 1, h - 1, BG_OUTER)
    fill_rect(canvas, 2, 2, w - 3, h - 3, BG_PANEL)

    # Subtle inner radial/octagonal glow stage
    fill_rect(canvas, 7, 7, w - 8, h - 8, BG_INNER)
    # Trim 2px corners of the inner glow so it feels framed
    for cx, cy in [(7, 7), (w - 8, 7), (7, h - 8), (w - 8, h - 8)]:
        set_px(canvas, cx, cy, BG_PANEL)

    # Outer muted teal border at inset 2 (with 1px cut corners)
    for x in range(3, w - 3):
        set_px(canvas, x, 2, FRAME_DIM)
        set_px(canvas, x, h - 3, FRAME_DIM)
    for y in range(3, h - 3):
        set_px(canvas, 2, y, FRAME_DIM)
        set_px(canvas, w - 3, y, FRAME_DIM)

    # Main Qud cyan border at inset 4
    for x in range(5, w - 5):
        set_px(canvas, x, 4, FRAME_CYAN)
        set_px(canvas, x, h - 5, FRAME_CYAN)
    for y in range(5, h - 5):
        set_px(canvas, 4, y, FRAME_CYAN)
        set_px(canvas, w - 5, y, FRAME_CYAN)

    # Corner L-brackets and ticks in bright cyan (reminiscent of Qud UI chrome)
    for ox, sx in [(4, 1), (w - 5, -1)]:
        for oy, sy in [(4, 1), (h - 5, -1)]:
            set_px(canvas, ox, oy, FRAME_BRIGHT)
            set_px(canvas, ox + sx, oy, FRAME_BRIGHT)
            set_px(canvas, ox + 2 * sx, oy, FRAME_BRIGHT)
            set_px(canvas, ox, oy + sy, FRAME_BRIGHT)
            set_px(canvas, ox, oy + 2 * sy, FRAME_BRIGHT)
            # Outer corner jewel pixel
            set_px(canvas, ox - sx, oy - sy, FRAME_CYAN)

    # Subtle top & bottom center divider ticks (like Qud window headers)
    for mx in (31, 32):
        set_px(canvas, mx, 3, FRAME_BRIGHT)
        set_px(canvas, mx, 4, BG_PANEL)
        set_px(canvas, mx, h - 4, FRAME_BRIGHT)
        set_px(canvas, mx, h - 5, BG_PANEL)
    set_px(canvas, 30, 4, FRAME_BRIGHT)
    set_px(canvas, 33, 4, FRAME_BRIGHT)
    set_px(canvas, 30, h - 5, FRAME_BRIGHT)
    set_px(canvas, 33, h - 5, FRAME_BRIGHT)


def disk_mask(w: int, h: int, chamfer: int = 4) -> set[tuple[int, int]]:
    """Return local (x, y) coordinates inside a chamfered save disk."""
    pts: set[tuple[int, int]] = set()
    for y in range(h):
        for x in range(w):
            # Top-right chamfered corner
            if (w - 1 - x) + y < chamfer:
                continue
            # Slight 1px rounding on remaining 3 outer corners
            if (x, y) in {(0, 0), (0, h - 1), (w - 1, h - 1)}:
                continue
            pts.add((x, y))
    return pts


def draw_disk(
    canvas,
    ox: int,
    oy: int,
    w: int,
    h: int,
    body_col,
    high_col,
    shadow_col,
    shutter_col,
    is_hero: bool = False,
) -> None:
    """Draw a pixel-art save disk at (ox, oy) with 1px outline."""
    pts = disk_mask(w, h, chamfer=4)

    # 4-connected + diagonal dark outline around the disk body
    outline_pts: set[tuple[int, int]] = set()
    for x, y in pts:
        for dx, dy in [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (1, -1), (-1, 1), (1, 1)]:
            nb = (x + dx, y + dy)
            if nb not in pts:
                outline_pts.add(nb)

    for x, y in outline_pts:
        set_px(canvas, ox + x, oy + y, OUTLINE)

    # Fill body
    for x, y in pts:
        set_px(canvas, ox + x, oy + y, body_col)

    # Top & left bevel highlights
    for x, y in pts:
        if (x, y - 1) not in pts or (x - 1, y) not in pts:
            set_px(canvas, ox + x, oy + y, high_col)
        elif (x, y + 1) not in pts or (x + 1, y) not in pts:
            set_px(canvas, ox + x, oy + y, shadow_col)

    # Shutter on top center
    sx0, sx1 = 6, w - 8
    sy0, sy1 = 0, 9
    for y in range(sy0, sy1 + 1):
        for x in range(sx0, sx1 + 1):
            if (x, y) not in pts:
                continue
            if x == sx0 or x == sx1 or y == sy1:
                set_px(canvas, ox + x, oy + y, OUTLINE)
            else:
                set_px(canvas, ox + x, oy + y, shutter_col)

    if not is_hero:
        return

    # Hero front disk details: crisp highlights + shutter slot + checkpoint label
    set_px(canvas, ox + 1, oy + 1, SHUTTER_WHITE)

    for y in range(0, 9):
        for x in range(sx0 + 1, sx1):
            if y == 0 or x == sx0 + 1:
                set_px(canvas, ox + x, oy + y, SHUTTER_WHITE)
            elif y == 8:
                set_px(canvas, ox + x, oy + y, SHUTTER_SHADOW)
    # Shutter rectangular notch (classic save-disk cue)
    fill_rect(canvas, ox + sx1 - 4, oy + 2, ox + sx1 - 2, oy + 6, OUTLINE)
    fill_rect(canvas, ox + sx1 - 3, oy + 3, ox + sx1 - 3, oy + 5, BG_PANEL)

    # Recessed checkpoint label on bottom half of hero disk
    lx0, lx1 = 4, w - 5
    ly0, ly1 = 13, h - 2
    fill_rect(canvas, ox + lx0, oy + ly0, ox + lx1, oy + ly1, LABEL_BG)
    # Off-white label card inside
    fill_rect(canvas, ox + lx0 + 1, oy + ly0 + 1, ox + lx1 - 1, oy + ly1 - 1, LABEL_CARD)
    # Top Qud-yellow accent header strip on label
    fill_rect(canvas, ox + lx0 + 1, oy + ly0 + 1, ox + lx1 - 1, oy + ly0 + 2, LABEL_GOLD)
    # Two clean abstract data lines (no text)
    fill_rect(canvas, ox + lx0 + 3, oy + ly0 + 5, ox + lx1 - 4, oy + ly0 + 5, LABEL_STRIPE_DARK)
    fill_rect(canvas, ox + lx0 + 3, oy + ly0 + 8, ox + lx1 - 6, oy + ly0 + 8, LABEL_STRIPE_CYAN)
    fill_rect(canvas, ox + lx0 + 3, oy + ly0 + 11, ox + lx1 - 5, oy + ly0 + 11, LABEL_STRIPE_DARK)


# Hand-tuned symmetric 21x21 5-pointed star body ('.' = transparent, 'X' = star)
STAR_GRID = [
    ".....................",
    "..........X..........",
    ".........XXX.........",
    ".........XXX.........",
    "........XXXXX........",
    "........XXXXX........",
    ".XXXXXXXXXXXXXXXXXXX.",
    "XXXXXXXXXXXXXXXXXXXXX",
    ".XXXXXXXXXXXXXXXXXXX.",
    "..XXXXXXXXXXXXXXXXX..",
    "...XXXXXXXXXXXXXXX...",
    "....XXXXXXXXXXXXX....",
    "....XXXXXXXXXXXXX....",
    "...XXXXXXXXXXXXXXX...",
    "...XXXXXX...XXXXXX...",
    "..XXXXXX.....XXXXXX..",
    "..XXXXX.......XXXXX..",
    ".XXXX...........XXXX.",
    ".XXX.............XXX.",
    ".....................",
    ".....................",
]


def draw_star_badge(canvas, cx: int, cy: int) -> None:
    """Draw a bold Qud-yellow 5-pointed star badge centered at (cx, cy)."""
    h = len(STAR_GRID)
    w = len(STAR_GRID[0])
    ox = cx - w // 2
    oy = cy - h // 2

    star_pts: set[tuple[int, int]] = set()
    for y, row in enumerate(STAR_GRID):
        for x, ch in enumerate(row):
            if ch == "X":
                star_pts.add((x, y))

    # 8-connected bold dark outline so the yellow badge pops cleanly over cyan
    outline_pts: set[tuple[int, int]] = set()
    for x, y in star_pts:
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                if dx == 0 and dy == 0:
                    continue
                nb = (x + dx, y + dy)
                if nb not in star_pts:
                    outline_pts.add(nb)

    for x, y in outline_pts:
        set_px(canvas, ox + x, oy + y, OUTLINE)

    # Shade facets cleanly: upper-left light bevel, lower-right shadow bevel
    for x, y in star_pts:
        is_top_left_edge = (x - 1, y) not in star_pts or (x, y - 1) not in star_pts
        is_bottom_right_edge = (x + 1, y) not in star_pts or (x, y + 1) not in star_pts

        if (x, y) in {(10, 1), (10, 2), (1, 7), (2, 7)}:
            col = STAR_WHITE
        elif is_top_left_edge and not is_bottom_right_edge and (x + y <= 20):
            col = STAR_LIGHT
        elif is_bottom_right_edge and (x + y >= 18):
            col = STAR_SHADOW
        elif x + y <= 16:
            col = STAR_LIGHT
        elif x + y >= 25:
            col = STAR_SHADOW
        else:
            col = STAR_BASE

        set_px(canvas, ox + x, oy + y, col)


def render_base_64() -> list[list[tuple[int, int, int, int]]]:
    canvas = make_canvas(64, 64, BG_PANEL)
    draw_qud_frame(canvas)

    # Stack of 3 offset checkpoint disks (back -> middle -> front)
    draw_disk(canvas, 8, 8, 28, 30, DISK1_BODY, DISK1_HIGH, OUTLINE, DISK1_SHUTTER, is_hero=False)
    draw_disk(canvas, 13, 13, 28, 30, DISK2_BODY, DISK2_HIGH, DISK1_BODY, DISK2_SHUTTER, is_hero=False)
    draw_disk(canvas, 18, 18, 28, 30, DISK3_BODY, DISK3_LIGHT, DISK3_SHADOW, SHUTTER_BASE, is_hero=True)

    # Bold Qud-yellow star badge overlapping bottom-right of hero disk
    draw_star_badge(canvas, 45, 44)
    return canvas


def scale_nearest(
    src: list[list[tuple[int, int, int, int]]],
    dst_w: int,
    dst_h: int,
) -> list[list[tuple[int, int, int, int]]]:
    src_h = len(src)
    src_w = len(src[0])
    out = []
    for y in range(dst_h):
        sy = (y * src_h) // dst_h
        row_src = src[sy]
        out.append([row_src[(x * src_w) // dst_w] for x in range(dst_w)])
    return out


def png_chunk(tag: bytes, data: bytes) -> bytes:
    crc = zlib.crc32(tag + data) & 0xFFFFFFFF
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)


def write_png_rgba(path: Path, pixels: list[list[tuple[int, int, int, int]]]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    h = len(pixels)
    w = len(pixels[0])

    raw = bytearray()
    for row in pixels:
        raw.append(0)  # Filter type 0 (None)
        for r, g, b, a in row:
            raw.extend((r, g, b, a))

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)  # 8-bit RGBA
    idat = zlib.compress(bytes(raw), level=9)
    png_bytes = (
        b"\x89PNG\r\n\x1a\n"
        + png_chunk(b"IHDR", ihdr)
        + png_chunk(b"IDAT", idat)
        + png_chunk(b"IEND", b"")
    )
    path.write_bytes(png_bytes)


def main() -> None:
    repo_root = Path(__file__).resolve().parents[2]
    base = render_base_64()

    icon_512 = scale_nearest(base, 512, 512)
    preview_500 = scale_nearest(base, 500, 500)

    out_512 = repo_root / "docs" / "icon" / "icon-512.png"
    out_500 = repo_root / "mod" / "preview.png"

    write_png_rgba(out_512, icon_512)
    write_png_rgba(out_500, preview_500)

    print(f"Wrote {out_512} (512x512, {out_512.stat().st_size} bytes)")
    print(f"Wrote {out_500} (500x500, {out_500.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
