"""Create the 1.2 review images from the released builds using Review12 and Pillow."""
import sys
import subprocess
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
QA = ROOT / "work" / "qa" / "12"
ASSETS = ROOT / "assets"
FONTS = Path("C:/Windows/Fonts")
LILAC = "#f6f3fa"
DARK = "#412e55"
MID = "#766780"
ACCENT = "#8151ac"
GOLD_FRAMES = 361
ACTIONS = [
    ("Listen", "歪头听", 2650),
    ("Glance", "左右张望", 3200),
    ("RubEye", "揉困眼", 3100),
    ("Chuckle", "捂嘴偷乐", 2550),
    ("ChaseCloud", "追云朵", 3550),
    ("HandHeart", "悄悄比心", 3000),
]


def render():
    def capture(version, output, width, frames, names):
        subprocess.run([str(QA / "Review12.exe"), str(ROOT / "releases" / f"gpt小龙娘{version}.exe"),
                        str(QA / output), str(width), str(frames), names], check=True)

    # Historical builds are optional. Keep the existing comparison if either is missing.
    if all((ROOT / "releases" / f"gpt小龙娘{v}.exe").is_file() for v in ("1.0", "1.1")):
        for v, folder in (("1.0", "old10"), ("1.1", "old11"), ("1.2", "compare12")):
            capture(v, folder, 1600, 1, "Open,Blink,Wink,Sleep,Tap,Yawn")
    capture("1.2", "stage", 520, 52, ",".join(k for k, _, _ in ACTIONS))
    capture("1.2", "blinkseq", 1280, 19, "Blink,Wink")
    capture("1.2", "glasses", 1000, 201, "Glasses")
    capture("1.2", "gold", 1000, GOLD_FRAMES, "Gold")
    capture("1.2", "typing-modes", 1000, 1, "Glasses,NoPop,Gold,GoldNoPop")


def label(im, xy, text, size=20, color=DARK, bold=True, anchor="lm"):
    font = ImageFont.truetype(str(FONTS / ("msyhbd.ttc" if bold else "msyh.ttc")), size)
    ImageDraw.Draw(im).text(xy, text, fill=color, font=font, anchor=anchor)


def tile(canvas, img, x, y, radius=15):
    mask = Image.new("L", img.size)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, img.width - 1, img.height - 1), radius, fill=255)
    canvas.paste(img, (x, y), mask)


def png(folder, name):
    with Image.open(QA / folder / f"{name}.png") as source:
        return source.convert("RGBA")


def comparison():
    columns = (("old10", "1.0"), ("old11", "1.1"), ("compare12", "1.2"))
    original = png("compare12", "Open")
    for folder, _ in columns[:2]:
        # The tail was repaired in 1.2. Compare only the shared face crop.
        face = (560, 502, 1030, 824)
        assert ImageChops.difference(original.crop(face), png(folder, "Open").crop(face)).getbbox(alpha_only=False) is None
    out = Image.new("RGB", (1432, 1062), LILAC)
    label(out, (38, 44), "霜铃   /   眼睛和嘴部细节", 33)
    label(out, (1394, 48), "同尺寸程序渲染   ·   局部放大", 20, MID, False, "rm")
    draw = ImageDraw.Draw(out)
    for col, (folder, version) in enumerate(columns):
        x = 118 + col * 434
        color = ACCENT if col == 2 else MID
        draw.rounded_rectangle((x, 94, x + 415, 142), 13, fill="#eadff7" if col == 2 else "#ebe7f0")
        label(out, (x + 208, 116), version, 25, color, True, "mm")
        for row, (key, text) in enumerate((("Sleep", "睡眠"), ("Wink", "单眼"), ("Tap", "打字"))):
            y = 158 + row * 299
            if col == 0:
                label(out, (60, y + 140), text, 23, MID, True, "mm")
            img = png(folder, key).crop((560, 502, 1030, 824)).convert("RGB")
            tile(out, img.resize((416, 285), Image.Resampling.LANCZOS), x, y)
    out.save(ASSETS / "face-1.2.png", optimize=True)


def frame(folder, key, n):
    return png(folder, f"{key}-{n:03d}")


def gif(path, frames, times, focus=None, highlights=()):
    # Shared palette keeps the skin and fine outlines stable between frames.
    thumb = (144, 114)
    sample = Image.new("RGB", (thumb[0] * 6, thumb[1] * 8), LILAC)
    for i in range(48):
        item = frames[round(i * (len(frames) - 1) / 47)]
        sample.paste(item.resize(thumb, Image.Resampling.LANCZOS), ((i % 6) * thumb[0], (i // 6) * thumb[1]))
    # Reserve colours for the violet iris and the rosy cheek. Otherwise the
    # near-white hair takes most of GIF's 256 colours.
    contrast = Image.new("RGB", (sample.width, sample.height * 2), LILAC)
    contrast.paste(sample)
    for i in range(12):
        src = frames[round(i * (len(frames) - 1) / 11)]
        area = focus or ((70, 90, 368, 320) if src.width > 800 else (122, 121, 247, 218))
        contrast.paste(src.crop(area).resize((216, 228)), ((i % 4) * 216, sample.height + i // 4 * 228))
    patch = Image.new("RGB", (216, 228), LILAC)
    chosen = sorted(sample.getcolors(sample.width * sample.height), reverse=True)
    saturated = [(n, c) for n, c in chosen if max(c) - min(c) >= 48]
    pixels = [c for n, c in saturated for _ in range(max(1, min(n, 10)))]
    if pixels:
        patch.putdata((pixels * (216 * 228 // len(pixels) + 1))[:216 * 228])
        for i in range(4):
            contrast.paste(patch, (216 * i, sample.height + 684))
    limit = 256 - len(highlights)
    pal = contrast.quantize(limit, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    if highlights:
        # Pillow's palette lookup bins RGB in steps of four. Match the bins first,
        # then write the exact warm colours to the reserved entries for playback.
        base = pal.getpalette()[:3 * limit]
        warm = [value for rgb in highlights for value in rgb]
        pal.putpalette(base + [value & 0xfc for value in warm])
    encoded = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in frames]
    if highlights:
        for item in encoded:
            item.putpalette(base + warm)
    encoded[0].save(ASSETS / path, save_all=True, append_images=encoded[1:], loop=0,
                    duration=times, disposal=1, optimize=True)


def blink_preview():
    frames, times = [], []
    for i in range(19):
        sheet = Image.new("RGB", (864, 388), LILAC)
        for col, (key, title) in enumerate((("Blink", "自然眨眼  ·  慢放"), ("Wink", "单眼眨动"))):
            x = 18 + col * 422
            label(sheet, (x + 202, 30), title, 19, DARK, True, "mm")
            face = frame("blinkseq", key, i).crop((431, 363, 835, 676)).convert("RGB")
            tile(sheet, face, x, 57, 14)
        frames.append(sheet)
        times.append(440 if i in (0, 18) else 100)
    gif("blink-1.2.gif", frames, times)


def idle_preview():
    frames, times = [], []
    for idx, (key, text, duration) in enumerate(ACTIONS):
        for i in range(38):
            back = Image.new("RGB", (540, 524), LILAC)
            label(back, (24, 32), f"0{idx + 1}   {text}", 22, DARK)
            label(back, (516, 33), "霜铃   /   1.2", 16, ACCENT, True, "rm")
            img = frame("stage", key, round(i * 51 / 37))
            back.paste(img, (10, 48), img)
            ImageDraw.Draw(back).rounded_rectangle((24, 510, 516, 513), 2, fill="#e6def0")
            ImageDraw.Draw(back).rounded_rectangle((24, 510, 24 + int(492 * (i + 1) / 38), 513),
                                                   2, fill="#ac8aca")
            frames.append(back.resize((360, 349), Image.Resampling.LANCZOS))
            ms = round((i + 1) * duration / 380) - round(i * duration / 380)
            times.append(ms * 10 + (240 if i == 37 else 0))
    gif("idle-1.2.gif", frames, times)


def typing_preview():
    sheet = Image.new("RGB", (964, 910), LILAC)
    for i, (normal, gold, caption) in enumerate((("Glasses", "Gold", "开启按键弹字"),
                                                ("NoPop", "GoldNoPop", "关闭按键弹字"))):
        x = 12 + i * 478
        label(sheet, (x + 231, 32), caption, 21, DARK, True, "mm")
        for row, key in enumerate((normal, gold)):
            img = png("typing-modes", key).resize((462, 416), Image.Resampling.LANCZOS)
            sheet.paste(img, (x, 53 + row * 424), img)
    sheet.crop((0, 0, 964, 455)).save(ASSETS / "typing-sunglasses.png", optimize=True)
    sheet.save(QA / "typing-1.2.png", optimize=True)
    # Keep a full-colour still, independent of the GIF palette.
    png("typing-modes", "Gold").save(QA / "gold-1.2.png", optimize=True)


def combo_preview(gold=False):
    action, count, title = ("Gold", GOLD_FRAMES, "特级彩蛋") if gold else ("Glasses", 201, "像素连击")
    folder = action.lower()
    sheet = Image.new("RGB", (876, 444), LILAC)
    label(sheet, (24, 29), f"霜铃 1.2   /   {title}", 22)
    frames = []
    for i in range(count):
        img = frame(folder, action, i)
        view = sheet.copy()
        if gold:
            # Seconds match the simulated strokes in Review12.Render.
            t = i * 0.04
            if t < 2.52:
                phase = "持续快打"
            elif t < 6.27:
                phase = "戴上墨镜，继续快打"
            elif t < 7.64:
                phase = "特级彩蛋  ·  360 次/分触发"
            elif t < 8.58:
                phase = "短暂停顿，保持金光"
            elif t < 9.8:
                phase = "恢复快打"
            elif t < 13.18:
                phase = "放慢速度，继续打字"
            else:
                phase = "回到普通狂暴"
        else:
            phase = "持续快打" if i < 93 else "放慢速度，继续打字"
        label(view, (854, 29), phase, 18, ACCENT, True, "rm")
        pet = img.resize((428, 385), Image.Resampling.LANCZOS)
        view.paste(pet, (6, 47), pet)
        opaque = Image.new("RGB", img.size, LILAC)
        opaque.paste(img, (0, 0), img)
        cloud = Image.new("RGB", img.size, "#282244")
        cloud.paste(img, (0, 0), img)
        cloud = cloud.crop((49, 88, 279, 330)).resize((160, 168), Image.Resampling.LANCZOS)
        tile(view, cloud, 438, 55)
        face = opaque.crop((334, 270, 686, 507)).resize((250, 168), Image.Resampling.LANCZOS)
        tile(view, face, 606, 55)
        keys = opaque.crop((201, 532, 828, 827)).resize((418, 197), Image.Resampling.LANCZOS)
        tile(view, keys, 438, 231)
        frames.append(view)
    highlights = ((255, 254, 250), (255, 253, 246), (255, 252, 242), (255, 250, 238),
                  (255, 248, 232), (255, 245, 223), (255, 241, 210), (255, 234, 188)) if gold else ()
    # The README only shows the regular tier. Keep the bonus preview in the local QA folder.
    output = (QA if gold else ASSETS) / f"{folder}-1.2.gif"
    gif(output, frames, [40] * (count - 1) + [400], (444, 65, 845, 415), highlights)


if __name__ == "__main__":
    if "--reuse" not in sys.argv:
        render()
    if all((QA / folder / "Open.png").is_file() for folder in ("old10", "old11", "compare12")):
        comparison()
    blink_preview()
    idle_preview()
    combo_preview()
    combo_preview(gold=True)
    typing_preview()
