"""Rebuild the face art from the original body (Pillow only, no runtime dependency).

Coordinates here are in the artist's 1120 x 1160 image, before the WPF transform.
The three non-overlapping crops keep the original edge pixels for resampling.
"""
from math import exp, sin, cos, pi
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "assets" / "character"
BODY = Image.open(ART / "body.png").convert("RGB")
LEFT = (152, 496, 352, 672)
RIGHT = (428, 420, 628, 596)
MOUTH = (352, 596, 488, 716)
SCALE = 4


def clamp(t):
    return max(0.0, min(1.0, t))


def mix(a, b, t):
    t = clamp(t)
    return tuple(c + (d - c) * t for c, d in zip(a, b))


def shade(x, y, cx, cy, rx, ry):
    return exp(-((x - cx) / rx) ** 2 - ((y - cy) / ry) ** 2)


def bezier(a, b, c, d, n=48):
    result = []
    for i in range(n + 1):
        t = i / n
        s = 1 - t
        result.append(tuple(s ** 3 * p + 3 * s * s * t * q + 3 * s * t * t * r + t ** 3 * u
                            for p, q, r, u in zip(a, b, c, d)))
    return result


def polygon(area, points, blur=0):
    x, y, end_x, end_y = area
    size = end_x - x, end_y - y
    mask = Image.new("L", (size[0] * SCALE, size[1] * SCALE))
    ImageDraw.Draw(mask).polygon([((u - x) * SCALE, (v - y) * SCALE) for u, v in points], fill=255)
    mask = mask.resize(size, Image.Resampling.LANCZOS)
    return mask.filter(ImageFilter.GaussianBlur(blur)) if blur else mask


def paint(image, area, points, color, blur=0.6, opacity=1):
    mask = polygon(area, points, blur)
    if opacity < 1:
        mask = mask.point(lambda v: round(v * opacity))
    image.paste(color, (0, 0, *image.size), mask)


# A continuous warm skin gradient with two separate cheek shadows. The cool
# outer pixels belong to bangs and side locks, never to the skin sample.
def skin(x, y):
    color = (254, 237 + (y - 570) * 0.006, 228 - (y - 570) * 0.012)
    color = mix(color, (255, 241, 226), shade(x, y, 384, 693, 49, 50))
    color = mix(color, (249, 241, 223), shade(x, y, 451, 460, 41, 37))
    color = mix(color, (255, 212, 215), 0.59 * shade(x, y, 221, 563, 29, 99))
    color = mix(color, (255, 219, 208), 0.71 * shade(x, y, 555, 514, 31, 54))
    for cx, cy in ((287, 661), (543, 600)):
        color = mix(color, (247, 181, 172),
                    0.82 * shade(x, y + (x - cx) * 0.21, cx, cy, 49, 39))
    return color


def retouch(area, outline, feather):
    layer = BODY.crop(area)
    rng = Random(42)
    texture = Image.new("RGB", layer.size)
    colors = []
    for y in range(area[1], area[3]):
        for x in range(area[0], area[2]):
            grain = rng.gauss(0, 0.75) + 0.48 * sin(0.38 * x + 0.14 * y) + 0.3 * cos(0.31 * y)
            colors.append(tuple(round(c + grain) for c in skin(x, y)))
    texture.putdata(colors)
    layer.paste(texture, (0, 0), polygon(area, outline, feather))
    return layer


def feather_side(layer, area, side, start, end):
    # Rejoin the original hair progressively above the place where it was hidden.
    base = BODY.crop(area)
    mask = Image.new("L", base.size)
    mask.putdata([round(255 * clamp((y - start) / (end - start)) * clamp((side - x) / 8))
                  for y in range(area[1], area[3]) for x in range(area[0], area[2])])
    layer.paste(base, (0, 0), mask)


def soften(layer, area, line, width):
    # Diffuse the very last pixels of the old tear highlight into the cheek.
    mask = Image.new("L", layer.size)
    ImageDraw.Draw(mask).line([(x - area[0], y - area[1]) for x, y in line], 255, width)
    mask = mask.filter(ImageFilter.GaussianBlur(2))
    layer.paste(layer.filter(ImageFilter.GaussianBlur(3)), (0, 0), mask)


def clean_left():
    # Preserve the brow and the thin point of the centre fringe.
    area = LEFT
    layer = retouch(area, [
        (202, 563), (222, 554), (239, 525), (268, 515), (293, 513),
        (309, 519), (322, 541), (337, 559), (345, 580), (346, 619),
        (324, 635), (289, 650), (267, 662), (250, 661), (239, 640),
        (219, 615), (202, 610), (206, 595)
    ], 1.65)
    # Continue the short side lock behind the outer lash, with a tapered shadow.
    outer = bezier((231, 505), (223, 546), (214, 570), (212, 606))
    hair = bezier((198, 538), (200, 564), (204, 588), (212, 606))
    paint(layer, area, outer + hair[::-1], "#efc7d4", 1.8)
    paint(layer, area, outer + bezier((212, 606), (216, 569), (231, 544), (231, 505)),
          "#ca8796", 1.7, 0.56)
    paint(layer, area, outer + bezier((212, 606), (213, 579), (220, 538), (231, 505)),
          "#8e606a", 0.85, 0.9)
    edge = bezier((197, 524), (198, 552), (205, 589), (212, 606))
    paint(layer, area, [(194, 539)] + edge + [(212, 612), (198, 610)], "#eedfee", 2)
    paint(layer, area, edge + bezier((212, 606), (202, 594), (196, 548), (197, 524)),
          "#79627e", 1)
    # The tiny flyaway ends in front of the original eye.
    paint(layer, area, bezier((243, 508), (242, 524), (246, 546), (249, 553))
          + bezier((249, 553), (242, 538), (240, 522), (243, 508)), "#aa8488", 1)
    # Reconnect the jaw outline below the tear highlight.
    contour = bezier((212, 604), (225, 620), (246, 640), (253, 664))
    paint(layer, area, contour + bezier((253, 664), (242, 643), (226, 626), (212, 604)),
          "#6e374e", 1.0)
    paint(layer, area, contour + bezier((253, 664), (242, 640), (220, 620), (212, 604)),
          "#310f23", 0.72)
    paint(layer, area, bezier((289, 488), (299, 516), (310, 527), (323, 541))
          + bezier((323, 541), (307, 528), (294, 509), (289, 488)),
          "#986f71", 0.8, 0.7)
    feather_side(layer, area, 239, 557, 531)
    soften(layer, area, [(256, 656), (278, 649), (308, 637), (338, 620)], 16)
    return layer


def clean_right():
    area = RIGHT
    layer = retouch(area, [
        (443, 494), (450, 473), (472, 460), (495, 454),
        (514, 456), (534, 468), (546, 453), (563, 462),
        (571, 473), (600, 470), (596, 494), (621, 500), (619, 514),
        (592, 528), (584, 548), (578, 580), (556, 588), (477, 584),
        (460, 560), (457, 540), (445, 527)
    ], 1.9)
    # The right bang crosses BOTH lash tips. Continue its two distinct contours.
    fringe = bezier((493, 439), (517, 464), (543, 485), (569, 493))
    rim = bezier((555, 435), (576, 471), (585, 524), (582, 559))
    paint(layer, area, fringe + [(581, 495), (582, 553), (590, 529), (620, 516),
                               (620, 495), (594, 492), (601, 463), (570, 473), (556, 451),
                               (533, 455), (518, 445)], "#f9f3fb", 3)
    paint(layer, area, fringe + bezier((569, 493), (549, 492), (522, 478), (493, 439)),
          "#edb3b7", 2.8, 0.62)
    paint(layer, area, fringe + bezier((569, 493), (543, 475), (520, 454), (493, 439)),
          "#ffe2ec", 1.1)
    paint(layer, area, fringe + bezier((569, 493), (540, 487), (506, 455), (493, 439)),
          "#9c6d76", 0.85, 0.84)
    behind = bezier((508, 437), (527, 454), (547, 466), (572, 476))
    paint(layer, area, behind + bezier((572, 476), (554, 474), (526, 457), (508, 437)),
          "#ba8f99", 1.1)
    paint(layer, area, rim + bezier((582, 559), (578, 523), (575, 471), (555, 435)),
          "#8d696c", 1.0)
    paint(layer, area, bezier((580, 493), (581, 531), (587, 557), (580, 587))
          + bezier((580, 587), (584, 558), (579, 532), (580, 493)), "#6e4649", 1.05)
    paint(layer, area, bezier((609, 438), (611, 480), (597, 563), (579, 590))
          + bezier((579, 590), (594, 550), (608, 481), (609, 438)), "#c6b4c5", 1.3)
    soften(layer, area, [(465, 562), (479, 580), (532, 584), (569, 582)], 16)
    return layer


def clean_mouth():
    return retouch(MOUTH, [
        (364, 621), (397, 608), (437, 600), (457, 603), (476, 626),
        (482, 661), (469, 697), (454, 706), (417, 711), (388, 697), (369, 665)
    ], 3.1)


# Curves go from the inner to the outer corner. Both lids move, so the last
# sliver of iris disappears without a cross-fade or a duplicate lash line.
# Each tuple contains the upper/lower rim, the relaxed lid and the smile arc.
LIDS = {
    LEFT: (
        ((337, 570), (310, 532), (252, 545), (239, 598)),
        ((337, 570), (358, 622), (265, 664), (239, 598)),
        ((336, 590), (314, 611), (266, 627), (228, 601)),
        ((336, 587), (309, 563), (269, 573), (232, 609)),
    ),
    RIGHT: (
        ((451, 521), (479, 474), (545, 477), (576, 514)),
        ((451, 521), (462, 595), (579, 591), (576, 514)),
        ((458, 551), (498, 566), (545, 553), (571, 518)),
        ((458, 554), (486, 509), (529, 494), (573, 514)),
    ),
}


def blend_curve(a, b, t):
    return [mix(p, q, t) for p, q in zip(a, b)]


def stroke(curve, thickness, offset=0):
    top, bottom = [], []
    for i, (x, y) in enumerate(curve):
        t = i / (len(curve) - 1)
        before = curve[max(0, i - 1)]
        after = curve[min(len(curve) - 1, i + 1)]
        dx, dy = after[0] - before[0], after[1] - before[1]
        size = max(0.001, (dx * dx + dy * dy) ** 0.5)
        scale = (1 if dx >= 0 else -1) / size
        nx, ny = -dy * scale, dx * scale
        r = thickness(t) * 0.5
        top.append((x + nx * (offset - r), y + ny * (offset - r)))
        bottom.append((x + nx * (offset + r), y + ny * (offset + r)))
    return top + bottom[::-1]


def eye_frame(area, base, closed, happy):
    upper, lower, rest, smile = LIDS[area]
    target = smile if happy else rest
    top = blend_curve(upper, target, closed)
    bottom = blend_curve(lower, target, closed)
    image = base.copy()
    lid = bezier(*top)
    rim = bezier(*bottom)
    if closed < 1:
        aperture = polygon(area, lid + rim[::-1], 0.9)
        # The aperture stays transparent so the original moving iris remains visible.
    else:
        aperture = Image.new("L", image.size)

    weight = 9.3 + (1 - closed) ** 2 * 11.6

    def thickness(t):
        return weight * (0.02 + sin(t * pi) ** 0.64 * (0.55 + 0.93 * t))

    offset = -0.32 * weight * (1 - closed)
    lash = stroke(lid, thickness, offset)
    ink = Image.new("RGBA", image.size)
    paint(ink, area, stroke(lid, lambda t: 1.35 * thickness(t), offset + 1.9),
          "#b35c62", 2.0, 0.29)
    if closed < 0.88:
        # Soft shadow under the lower lid, plus one small reflected light.
        alpha = clamp((0.88 - closed) * 2.8)
        paint(ink, area, stroke(rim[6:43], lambda t: 6 * sin(pi * t), 1.5),
              "#f8bdaf", 2.6, 0.48 * alpha)
        paint(ink, area, stroke(rim[27:47], lambda t: 1.9 * sin(pi * t)),
              "#844552", 0.7, 0.47 * alpha)
        paint(ink, area, stroke(rim[31:42], lambda t: 3.3 * sin(pi * t), -1.8),
              "#fffefd", 0.62, 0.97 * alpha)
    paint(ink, area, lash, "#45203d", 0.63)
    paint(ink, area, stroke(lid[8:-2], lambda t: weight * 0.28 * sin(pi * t), offset - weight * 0.12),
          "#865074", 1.04, 0.45)
    # Fine upper crease and tapered, curved outer lashes.
    paint(ink, area, stroke(lid[4:38], lambda t: 2.1 * sin(pi * t), offset - weight * 0.56 - 7),
          "#ac5d59", 1, 0.46)
    direction = -1 if area == LEFT else 1
    for anchor, length, height, width in [(41, 17, 8, 8.6), (36, 12, 12, 5.8)]:
        x, y = lid[anchor]
        y += offset
        dx = direction * (length + 7 * (1 - closed))
        dy = (-height - 6 * (1 - closed)) if happy else (closed * (height + 13) - 12)
        tip = (x + dx, y + dy)
        bend = 4.6 if happy else 4.6 - 9 * closed
        flick = stroke(bezier((x, y), (x + dx * 0.36, y + dy * 0.4 + bend),
                              (x + dx * 0.78, y + dy * 0.8 + bend * 0.6), tip),
                       lambda t: width * (1 - t) ** 0.83)
        paint(ink, area, flick, "#47203c", 0.65)

    if closed < 0.64:
        # Carry the original outer-corner reflection up with the lower lid.
        # Its mask excludes the old lashes, cheek and jaw outline.
        if area == LEFT:
            light = [(248, 631), (259, 632), (271, 627), (281, 636), (274, 648),
                     (255, 655), (249, 650)]
            pivot = (263, 640)
        else:
            light = [(537, 569), (547, 560), (565, 557), (574, 560),
                     (574, 575), (565, 578), (541, 577)]
            pivot = (557, 568)
        opacity = clamp((0.64 - closed) / 0.58)
        patch = BODY.crop(area).convert("RGBA")
        patch.putalpha(polygon(area, light, 1.2).point(lambda p: round(p * opacity)))
        cx, cy = pivot[0] - area[0], pivot[1] - area[1]
        ratio = 1 - closed * 0.9
        patch = patch.resize((round(image.width * ratio), round(image.height * ratio)),
                             Image.Resampling.LANCZOS)
        # Track the actual lower edge at each reflection instead of applying a fixed Y shift.
        x, y = min(rim, key=lambda pt: abs(pt[0] - pivot[0]))
        origin = (round(x - area[0] - cx * ratio), round(y - area[1] - cy * ratio + 3 * ratio))
        ink.alpha_composite(patch, origin)

    image = image.convert("RGBA")
    image.putalpha(aperture.point(lambda p: 255 - p))
    return Image.alpha_composite(image, ink)


def gaze_parts(area):
    """Split each eye at its own waterline. Only the middle layer can move."""
    if area == LEFT:
        edge = (bezier((240, 597), (241, 573), (273, 546), (300, 549))
                + bezier((300, 549), (333, 551), (346, 583), (341, 617))
                + bezier((341, 617), (326, 622), (306, 635), (290, 638))
                + [(274, 630), (265, 631), (255, 628), (247, 618)])
        iris = (bezier((267, 587), (264, 567), (282, 544), (300, 548))
                + bezier((300, 548), (333, 546), (349, 591), (338, 616))
                + bezier((338, 616), (327, 625), (306, 638), (294, 638))
                + bezier((294, 638), (275, 630), (264, 608), (267, 587)))
        cx, cy = 300, 593
    else:
        edge = (bezier((450, 523), (474, 492), (504, 479), (549, 496))
                + bezier((549, 496), (577, 505), (584, 523), (570, 553))
                + [(555, 558), (545, 563), (536, 576)]
                + bezier((536, 576), (507, 577), (486, 583), (472, 573))
                + bezier((472, 573), (462, 566), (452, 553), (450, 523)))
        iris = (bezier((464, 527), (463, 506), (480, 489), (498, 488))
                + bezier((498, 488), (531, 482), (559, 516), (550, 552))
                + bezier((550, 552), (547, 568), (529, 579), (504, 577))
                + bezier((504, 577), (469, 583), (460, 556), (464, 527)))
        cx, cy = 508, 534

    whites = Image.new("RGB", BODY.crop(area).size)
    pixels = []
    for y in range(area[1], area[3]):
        for x in range(area[0], area[2]):
            depth = y - cy + 0.18 * (x - cx)
            rim = abs((x - cx) / 55)
            tint = clamp(0.24 - depth / 40 + rim * rim * 0.24)
            shade_color = mix((255, 249, 251), (225, 198, 222), tint)
            shade_color = mix(shade_color, (154, 105, 149), clamp((-depth - 25) / 26) ** 2)
            shade_color = mix(shade_color, (255, 224, 209), clamp((depth - 20) / 29) ** 1.4)
            pixels.append(tuple(round(v) for v in shade_color))
    whites.putdata(pixels)
    # Preserve the painted sclera outside the original iris. Dilate the
    # replacement by a few pixels to hide the dark, antialiased outline.
    original = BODY.crop(area)
    mask = polygon(area, iris).filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(1.6))
    whites = Image.composite(whites, original, mask)
    pupil = original.convert("RGBA")
    rim = pupil.copy()
    pupil.putalpha(polygon(area, iris, 0.83))
    rim.putalpha(polygon(area, edge, 1.05).point(lambda a: 255 - a))
    return whites, pupil, rim


def gaze_art():
    art = Image.new("RGBA", (400, 528))
    for col, area in enumerate((LEFT, RIGHT)):
        for row, layer in enumerate(gaze_parts(area)):
            art.paste(layer, (200 * col, 176 * row))
    return art




def mouth_art():
    # Only the original lips shrink when the mouth closes. The surrounding
    # skin stays fixed, even for tiny shapes like a yawn finishing or a pout.
    base = clean_mouth().convert("RGBA")
    lips = BODY.crop(MOUTH).convert("RGBA")
    outline = [(372, 626), (383, 626), (399, 616), (430, 609), (441, 605),
               (445, 604), (451, 608), (461, 615), (470, 636), (473, 661),
               (470, 681), (457, 697), (440, 704), (414, 703), (395, 690),
               (384, 676), (373, 650)]
    lips.putalpha(polygon(MOUTH, outline, 1.35))
    atlas = Image.new("RGBA", (base.width * 2, base.height))
    atlas.paste(base)
    atlas.paste(lips, (base.width, 0))
    return atlas


def main():
    if BODY.size != (1120, 1160):
        raise ValueError("Expected the 1120 x 1160 character image")
    steps = 12
    # Each row contains relaxed left/right, then smiling left/right.
    atlas = Image.new("RGBA", (800, steps * 176))
    for side, (area, plate) in enumerate(((LEFT, clean_left()), (RIGHT, clean_right()))):
        for happy in (False, True):
            for row in range(steps):
                frame = eye_frame(area, plate, (row + 1) / steps, happy)
                atlas.paste(frame, (200 * (2 * int(happy) + side), 176 * row))
    atlas.save(ART / "eyes.png", optimize=True)
    gaze_art().save(ART / "gaze.png", optimize=True)
    mouth_art().save(ART / "mouth.png", optimize=True)


if __name__ == "__main__":
    main()
