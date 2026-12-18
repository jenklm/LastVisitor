"""v0.7 — realistic 2D UI pieces (scanned paper, rubber stamps, typed documents, tape, clips).
Replaces the flat procedural look of ui_assets.py for the pieces the player sees up close.
python3 Tools/ui_assets2.py  →  Assets/_Project/Resources/UI/*.png
"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

sys.path.insert(0, os.path.dirname(__file__))
import ui_assets as U
from ui_assets import OUT, F, save, noise, sstep_np

INK = (38, 32, 30)
TYPE_INK = (34, 30, 34)
PEN_INK = (28, 36, 70)
RED_INK = (158, 44, 40)


# ------------------------------------------------------------------ noise helpers
def fbm(w, h, seed, octaves=((3, 1.0), (12, 0.6), (40, 0.45), (140, 0.35))):
    """Multi-octave value noise in 0..1 (mean ~0.5)."""
    acc = np.zeros((h, w)); tot = 0
    for blur, amp in octaves:
        acc += (noise(w, h, blur, seed + blur) - 0.5) * amp; tot += amp
    acc /= tot
    return np.clip(acc * 2.2 + 0.5, 0, 1)


def fibers(w, h, seed, strength=0.05):
    """Anisotropic pulp fibers: white noise smeared along two directions."""
    rng = np.random.default_rng(seed)
    r = rng.random((h, w))
    im = Image.fromarray((r * 255).astype(np.uint8))
    a = im.filter(ImageFilter.GaussianBlur(0.35))
    # directional smear (box blur along x and along y)
    def smear(arr, n, axis):
        acc = np.zeros_like(arr)
        for k in range(-n // 2, n // 2 + 1): acc += np.roll(arr, k, axis)
        return acc / (n // 2 * 2 + 1)
    f1 = smear(r, 9, 1); f2 = smear(r, 9, 0)
    m = np.asarray(a, float) / 255 * 0.5 + f1 * 0.25 + f2 * 0.25
    return 1 + (m - 0.5) * 2 * strength


def edge_mask(w, h, seed, width=0.08, rough=0.5):
    yy, xx = np.mgrid[0:h, 0:w]
    dx = np.minimum(xx, w - 1 - xx) / w; dy = np.minimum(yy, h - 1 - yy) / h
    d = np.minimum(dx, dy)
    n = noise(w, h, 18, seed) - 0.5
    return np.clip(1 - (d + n * rough * width) / width, 0, 1)


def blobs(w, h, seed, count, rmin, rmax, soft=6):
    """Soft irregular blobs (foxing / stains) → alpha 0..1."""
    rng = random.Random(seed)
    m = Image.new("L", (w, h), 0); d = ImageDraw.Draw(m)
    for _ in range(count):
        cx, cy = rng.uniform(0, w), rng.uniform(0, h)
        r = rng.uniform(rmin, rmax)
        pts = []
        for k in range(14):
            a = k / 14 * math.tau; rr = r * rng.uniform(0.7, 1.3)
            pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
        d.polygon(pts, fill=int(rng.uniform(120, 255)))
    return np.asarray(m.filter(ImageFilter.GaussianBlur(soft)), float) / 255


def water_stain(w, h, seed, cx, cy, r, alpha=0.14):
    """Dried water/coffee ring: faint interior, darker irregular rim."""
    yy, xx = np.mgrid[0:h, 0:w]
    ang = np.arctan2(yy - cy, xx - cx)
    rad = np.hypot(xx - cx, yy - cy)
    n = noise(w, h, 44, seed) - 0.5
    n2 = noise(w, h, 6, seed + 3) - 0.5
    rr = r * (1 + 0.10 * np.sin(ang * 2 + seed) + 0.5 * n + 0.06 * n2)
    inside = sstep_np(rr + 6, rr - 14, rad)          # 1 inside
    rim = np.exp(-((rad - rr) ** 2) / (2 * 5.5 ** 2)) * (0.6 + 0.4 * noise(w, h, 3, seed + 5))
    # the ring is often broken (only part of the cup touched)
    arc = sstep_np(-0.7, 0.3, np.cos(ang - seed * 0.7))
    a = (inside * 0.30 + rim * 0.8) * alpha * (0.45 + 0.55 * arc)
    return np.clip(a, 0, 1)


# ------------------------------------------------------------------ paper
def paper2(w=1024, h=1024, base=(224, 214, 192), seed=1, age=0.35, stain=False, crease=True, foxing=True):
    rng = np.random.default_rng(seed)
    arr = np.ones((h, w, 3)) * np.array(base, float)
    # mottling (uneven sizing / yellowing): stronger in R,G than in B
    m = fbm(w, h, seed * 7 + 1)
    tint = np.stack([1 + (m - 0.5) * 0.10, 1 + (m - 0.5) * 0.09, 1 + (m - 0.5) * 0.04], -1)
    arr *= tint
    # fibers + grain
    arr *= fibers(w, h, seed * 7 + 2, 0.045)[..., None]
    g = noise(w, h, 0.0, seed * 7 + 3)
    arr *= (1 + (g - 0.5) * 0.035)[..., None]
    # scanner light fall-off (very slight, left → right)
    xx = np.linspace(0, 1, w)[None, :, None]
    arr *= 1.02 - 0.05 * xx
    # aged edges (yellow-brown, noisy boundary)
    e = edge_mask(w, h, seed * 7 + 4, width=0.10 + 0.06 * age, rough=0.7)
    e = e ** 1.6 * (0.35 + 0.65 * age)
    arr *= (1 - e[..., None] * np.array([0.10, 0.16, 0.28]))
    # pulp specks
    if foxing:
        sp = blobs(w, h, seed * 7 + 5, int(w * h / 6000), 0.6, 1.6, soft=0.6) * 0.35
        arr *= (1 - sp[..., None] * np.array([0.25, 0.3, 0.4]))
        fx = blobs(w, h, seed * 7 + 6, int(6 + 14 * age), 2.5, 9, soft=3) * (0.25 + 0.5 * age)
        # foxing clusters sit near one corner
        yy, xg = np.mgrid[0:h, 0:w]
        cx, cy = rng.uniform(0.1, 0.9) * w, rng.uniform(0.1, 0.9) * h
        fall = np.exp(-((xg - cx) ** 2 + (yy - cy) ** 2) / (2 * (0.35 * w) ** 2))
        fx *= fall
        arr *= (1 - fx[..., None] * np.array([0.18, 0.30, 0.45]))
    if stain:
        st = water_stain(w, h, seed * 7 + 8, rng.uniform(0.15, 0.85) * w, rng.uniform(0.15, 0.85) * h, rng.uniform(0.12, 0.2) * w, alpha=0.16 + 0.1 * age)
        arr *= (1 - st[..., None] * np.array([0.22, 0.34, 0.50]))
    if crease:
        yc = int(h * rng.uniform(0.42, 0.56))
        yy = np.arange(h)[:, None] - yc - (noise(w, 1, 20, seed * 7 + 9)[0] - 0.5) * 6
        line = np.exp(-(yy ** 2) / (2 * 1.1 ** 2)) * 0.09 - np.exp(-((yy - 2.2) ** 2) / (2 * 1.8 ** 2)) * 0.07
        vis = 0.4 + 0.6 * noise(w, 1, 60, seed * 7 + 10)[0]
        arr *= (1 + line * vis)[..., None]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))


# ------------------------------------------------------------------ stamps
def stamp2(text_en, text_kr, color=RED_INK, w=640, h=220, rot=-7, seed=1, border=True):
    S = 2
    W, H = w * S, h * S
    img = Image.new("L", (W, H), 0); d = ImageDraw.Draw(img)
    if border:
        d.rounded_rectangle([10 * S, 10 * S, W - 10 * S, H - 10 * S], radius=10 * S, outline=255, width=7 * S)
    f1 = F("bold", (int(h * 0.42) if not text_kr else int(h * 0.36)) * S)
    # letter-spaced caps
    x = 0; widths = [d.textlength(ch, font=f1) for ch in text_en]; sp = 6 * S
    tw = sum(widths) + sp * (len(text_en) - 1)
    x = (W - tw) / 2; y = (H * 0.5 - f1.size * 0.62) if not text_kr else H * 0.14
    for ch, cw in zip(text_en, widths):
        d.text((x, y), ch, font=f1, fill=255); x += cw + sp
    if text_kr:
        f2 = F("display", int(h * 0.2) * S)
        tw = d.textlength(text_kr, font=f2)
        d.text(((W - tw) / 2, H * 0.6), text_kr, font=f2, fill=255)
    a = np.asarray(img, float) / 255
    # ink: bleed a little, then lose ink where the rubber didn't press
    a = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.9)), float) / 255
    pressure = 0.55 + 0.9 * noise(W, H, 60 * S, seed)        # uneven pressure across the stamp
    pores = noise(W, H, 1.1 * S, seed + 1)
    speck = noise(W, H, 0.4, seed + 2)
    ink = a * np.clip((pores - 0.42) * 3.2 + pressure - 0.5, 0, 1) * (0.75 + 0.25 * speck)
    ink = np.asarray(Image.fromarray((np.clip(ink, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6)), float) / 255
    # ghost second impression
    ghost = np.roll(np.roll(a, 3 * S, 1), 2 * S, 0) * 0.12
    alpha = np.clip(ink + ghost, 0, 1) * 0.92
    rgba = np.zeros((H, W, 4), np.uint8)
    rgba[..., 0], rgba[..., 1], rgba[..., 2] = color
    rgba[..., 3] = (alpha * 255).astype(np.uint8)
    out = Image.fromarray(rgba, "RGBA").resize((w, h), Image.LANCZOS)
    return out.rotate(rot, expand=True, resample=Image.BICUBIC)


def seal(ch, size=40, seed=1):
    """Round red name seal with uneven ink."""
    S = 4; W = size * S
    m = Image.new("L", (W, W), 0); d = ImageDraw.Draw(m)
    d.ellipse([3 * S, 3 * S, W - 3 * S, W - 3 * S], outline=255, width=int(2.2 * S))
    f = F("serifb", int(size * 0.5) * S)
    tw = d.textlength(ch, font=f)
    d.text(((W - tw) / 2, W * 0.5 - f.size * 0.6), ch, font=f, fill=255)
    a = np.asarray(m, float) / 255
    a *= np.clip((noise(W, W, 1.2 * S, seed) - 0.35) * 3, 0, 1) * (0.6 + 0.5 * noise(W, W, 10 * S, seed + 1))
    rgba = np.zeros((W, W, 4), np.uint8); rgba[..., 0], rgba[..., 1], rgba[..., 2] = (176, 40, 36); rgba[..., 3] = (np.clip(a, 0, 1) * 235).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA").resize((size, size), Image.LANCZOS).rotate(random.Random(seed).uniform(-12, 12), resample=Image.BICUBIC)


# ------------------------------------------------------------------ typed / handwritten documents
def typewrite(d, xy, text, font, fill=TYPE_INK, seed=0, jitter=0.6, fade=0.35):
    """Draws text one glyph at a time with uneven impression (typewriter)."""
    rng = random.Random(seed + hash(text) % 1000)
    x, y = xy
    for ch in text:
        cw = d.textlength(ch, font=font)
        k = 1 - fade * rng.random() ** 2
        col = tuple(int(c * k + 200 * (1 - k)) for c in fill)
        dy = rng.uniform(-jitter, jitter); dx = rng.uniform(-jitter * 0.6, jitter * 0.6)
        d.text((x + dx, y + dy), ch, font=font, fill=col)
        if rng.random() < 0.08:  # heavier strike
            d.text((x + dx + 0.5, y + dy), ch, font=font, fill=col)
        x += cw


def handwrite(d, xy, text, font, fill=PEN_INK, seed=0, slant=0.25):
    rng = random.Random(seed + hash(text) % 1000)
    x, y = xy
    drift = 0
    for ch in text:
        cw = d.textlength(ch, font=font)
        drift += rng.uniform(-0.25, 0.25); drift *= 0.9
        d.text((x, y + drift + slant * (x - xy[0]) / 60), ch, font=font, fill=fill)
        x += cw + rng.uniform(-0.4, 0.4)


def doc_sheet(w, h, base, seed, kind="typed"):
    img = paper2(w, h, base, seed=seed, age=0.3 if kind == "typed" else 0.2, stain=False, crease=False).convert("RGBA")
    return img


def thumb_typed(item, title, lines, base=(228, 222, 206), ruled=False, holes=False, seed=1):
    w, h = 360, 270
    img = doc_sheet(w, h, base, seed)
    d = ImageDraw.Draw(img)
    if ruled:
        for y in range(62, h - 10, 22): d.line([(14, y), (w - 14, y)], fill=(150, 160, 175, 90), width=1)
        d.line([(34, 0), (34, h)], fill=(200, 120, 120, 110), width=1)
    if holes:
        for y in (60, 210):
            d.ellipse([8, y - 7, 22, y + 7], fill=(28, 26, 24, 255)); d.ellipse([9, y - 6, 21, y + 6], fill=(60, 56, 52, 255))
    x0 = 44 if holes else 24
    fT = F("mono", 20)
    typewrite(d, (x0, 14), title, fT, seed=seed, jitter=0.4)
    d.line([(x0, 42), (w - 18, 42)], fill=(90, 80, 74, 200), width=1)
    f = F("mono", 15); y = 54
    for ln in lines:
        typewrite(d, (x0, y), ln, f, seed=seed + y); y += 22
    return img.convert("RGB")


def thumb_hand(item, title, lines, base=(236, 232, 216), seed=1, ruled=True):
    w, h = 360, 270
    img = doc_sheet(w, h, base, seed, "hand")
    d = ImageDraw.Draw(img)
    if ruled:
        for y in range(50, h - 8, 24): d.line([(10, y), (w - 10, y)], fill=(120, 140, 170, 70), width=1)
    handwrite(d, (20, 10), title, F("hand", 26), fill=(20, 24, 48), seed=seed)
    d.line([(18, 44), (w - 30, 46)], fill=(20, 24, 48, 180), width=1)
    y = 52
    for ln in lines:
        handwrite(d, (24, y), ln, F("hand", 20), seed=seed + y); y += 24
    return img.convert("RGB")


def thumbs2():
    t = {
        "H01": thumb_typed("H01", "KEY LOG  2F", ["20:31  201  객실 키", "20:50  203  객실 키", "21:05  ----  ---------", "", "*  21:17 관리자 계정 수정 (HAN_SJ)"], base=(232, 228, 220), ruled=True, holes=True, seed=11),
        "H02": thumb_hand("H02", "강도윤의 수첩", ["― 한 지배인. 98년 계약서", "― 원본/사본 서명 불일치", "    → 위조?", "― 사본 보관자: H.S.J", "― 내일 오전 공개"], base=(238, 234, 218), seed=12),
        "H04": None,
        "H07": thumb_hand("H07", "근무일지 — 박미정", ["20:42 마스터키 — 지배인님", "20:55 203 수건 요청", "21:10 라운지 정리", "21:15 비상계단, 지배인님", "21:20 203 수건 전달 —"], base=(230, 226, 208), seed=13),
        "H10": thumb_typed("H10", "미등록 투숙객 명부", ["1987. ―  이현", "1998. ―  이현", "2009. ―  이현", "    …", "오늘 ―  (당신의 이름)"], base=(206, 194, 166), seed=14),
    }
    # H04 contract: serif typeset with seals
    w, h = 360, 270
    img = paper2(w, h, (218, 204, 172), seed=15, age=0.6, stain=True, crease=True).convert("RGBA"); d = ImageDraw.Draw(img)
    d.rectangle([12, 12, w - 12, h - 12], outline=(80, 60, 44, 160), width=1)
    tt = "매 매 계 약 서"; fT = F("serifb", 24)
    d.text(((w - d.textlength(tt, font=fT)) / 2, 22), tt, font=fT, fill=INK)
    d.text(((w - d.textlength("1998. 11. 3.", font=F("serif", 14))) / 2, 54), "1998. 11. 3.", font=F("serif", 14), fill=(70, 58, 50))
    f = F("serif", 15)
    for i, ln in enumerate(["양도인  ………………………  (인)", "양수인  ………………………  (인)", "", "「H.S.J 보관 — 외부 반출 금지」"]):
        d.text((26, 84 + i * 26), ln, font=f, fill=(60, 50, 44))
    # red name seals (인)
    for (cx, cy, ch, sd) in ((300, 92, "한", 21), (300, 120, "이", 22)):
        img.alpha_composite(seal(ch, 40, sd), (cx - 20, cy - 20))
    handwrite(d, (30, 200), "※ 두 사본의 서명 획이 다름", F("hand", 19), fill=(120, 30, 30), seed=5)
    t["H04"] = img.convert("RGB")
    for k, im in t.items():
        im.save(os.path.join(OUT, f"thumb_{k}.png"))
    # H00 silhouette sheet (typed label on dark photo)
    sil = Image.new("RGB", (360, 270), (40, 34, 30)); d = ImageDraw.Draw(sil)
    d.polygon([(40, 200), (300, 170), (320, 190), (60, 225)], fill=(20, 18, 16)); d.ellipse([290, 160, 335, 200], fill=(20, 18, 16))
    d.line([(20, 240), (340, 240)], fill=(90, 80, 70), width=2)
    typewrite(d, (24, 16), "VICTIM · 21:12 (추정)", F("mono", 16), fill=(190, 170, 150), seed=3)
    U.sepia(sil, 0.4).save(os.path.join(OUT, "thumb_H00.png"))


# ------------------------------------------------------------------ tape / clip / ribbon / cards
def tape2(w=240, h=72, seed=5):
    S = 3; W, H = w * S, h * S
    r = random.Random(seed)
    m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m)
    pts = []
    for x in range(0, W + 1, 5 * S): pts.append((x, r.uniform(0, 4 * S)))
    # torn ends
    for y in range(0, H + 1, 4 * S): pts.append((W - r.uniform(0, 9 * S), y))
    for x in range(W, -1, -5 * S): pts.append((x, H - r.uniform(0, 4 * S)))
    for y in range(H, -1, -4 * S): pts.append((r.uniform(0, 9 * S), y))
    d.polygon(pts, fill=255)
    a = np.asarray(m, float) / 255
    rgb = np.ones((H, W, 3)) * np.array((214, 204, 182), float)
    rgb *= fibers(W, H, seed, 0.07)[..., None]
    # crepe texture: fine horizontal crinkles
    yy = np.arange(H)[:, None]
    rgb *= (1 + 0.04 * np.sin(yy * 0.9 + noise(W, H, 3, seed + 3) * 6))[..., None]
    rgb *= (1 + 0.06 * (noise(W, H, 14, seed + 4) - 0.5))[..., None]
    alpha = a * (0.62 + 0.16 * noise(W, H, 9, seed + 5))
    rgba = np.dstack([np.clip(rgb, 0, 255), alpha * 255]).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA").resize((w, h), Image.LANCZOS)


def clip2(w=360, h=110):
    """Steel paper clip seen from above (top end over the paper edge)."""
    S = 3; W, H = w * S, h * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    def loop(box, width, col):
        d.rounded_rectangle(box, radius=box[3] - box[1] if box[3] - box[1] < box[2] - box[0] else box[2] - box[0], outline=col, width=width)
    lw = 7 * S
    # shadow
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ds = ImageDraw.Draw(sh)
    ds.rounded_rectangle([30 * S, 40 * S, W - 30 * S, H - 4 * S], radius=36 * S, outline=(0, 0, 0, 110), width=lw)
    ds.rounded_rectangle([70 * S, 14 * S, W - 70 * S, 78 * S], radius=32 * S, outline=(0, 0, 0, 110), width=lw)
    sh = sh.filter(ImageFilter.GaussianBlur(4 * S)); img.alpha_composite(sh)
    # wire with a vertical metallic gradient
    wire = Image.new("RGBA", (W, H), (0, 0, 0, 0)); dw = ImageDraw.Draw(wire)
    dw.rounded_rectangle([28 * S, 32 * S, W - 28 * S, H - 10 * S], radius=38 * S, outline=(255, 255, 255, 255), width=lw)
    dw.rounded_rectangle([68 * S, 6 * S, W - 68 * S, 70 * S], radius=32 * S, outline=(255, 255, 255, 255), width=lw)
    # open the inner loop at the bottom (a real clip's wire ends)
    dw.rectangle([W / 2 - 30 * S, 56 * S, W / 2 + 90 * S, 76 * S], fill=(0, 0, 0, 0))
    a = np.asarray(wire)[..., 3].astype(float) / 255
    yy, xx = np.mgrid[0:H, 0:W]
    shade = 0.55 + 0.45 * np.cos((yy / H) * 6.0) ** 2 + 0.25 * np.sin(xx / W * 9) * 0.2
    base = np.array((150, 153, 158), float)
    rgb = base * (0.55 + 0.75 * shade)[..., None]
    # specular highlight along the wire's top edge
    rgb += 70 * np.clip(np.roll(a, 2 * S, 0) - a, 0, 1)[..., None]
    rgba = np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8)
    img.alpha_composite(Image.fromarray(rgba, "RGBA"))
    return img.resize((w, h), Image.LANCZOS)


def ribbon2(w=900, h=90):
    img = paper2(w, h, (228, 220, 202), seed=8, age=0.25, crease=False, foxing=False).convert("RGBA")
    arr = np.asarray(img, float)
    yy = np.linspace(0, 1, h)[:, None, None]
    arr[..., :3] *= (0.93 + 0.1 * np.sin(yy * math.pi))           # slight cylinder shading
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    m = Image.new("L", (w, h), 0); d = ImageDraw.Draw(m)
    d.polygon([(0, 0), (w - 60, 0), (w, h), (0, h)], fill=255)
    img.putalpha(m)
    return img


def card_dark2(w=1024, h=1024, seed=3):
    base = np.array((34, 36, 39), float)
    arr = np.ones((h, w, 3)) * base
    arr *= (1 + (fbm(w, h, seed, ((2, 1.0), (8, 0.7), (30, 0.6), (120, 0.5))) - 0.5) * 0.35)[..., None]
    arr *= fibers(w, h, seed + 1, 0.08)[..., None]
    # worn leather creases
    rng = random.Random(seed)
    cr = Image.new("L", (w, h), 0); d = ImageDraw.Draw(cr)
    for _ in range(40):
        x, y = rng.uniform(0, w), rng.uniform(0, h); a = rng.uniform(0, math.pi); L = rng.uniform(60, 400)
        d.line([(x, y), (x + math.cos(a) * L, y + math.sin(a) * L)], fill=int(rng.uniform(60, 140)), width=1)
    cr = np.asarray(cr.filter(ImageFilter.GaussianBlur(1.2)), float) / 255
    arr *= (1 + cr * 0.35)[..., None]
    yy, xx = np.mgrid[0:h, 0:w]
    vig = 1 - 0.35 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    arr *= np.clip(vig, 0.4, 1)[..., None]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))


def board2(w=1600, h=1000, seed=11):
    """Dark cork / felt pin board."""
    base = np.array((36, 34, 31), float)
    arr = np.ones((h, w, 3)) * base
    g = noise(w, h, 0.0, seed); g2 = noise(w, h, 1.4, seed + 1)
    arr *= (0.82 + 0.36 * g * g2 * 1.4)[..., None]
    arr *= (1 + (fbm(w, h, seed + 2) - 0.5) * 0.3)[..., None]
    # cork grain (elongated cells)
    cells = blobs(w, h, seed + 3, 1400, 2, 6, soft=1.2)
    arr *= (1 + (cells - 0.3) * 0.18)[..., None] * np.array([1.0, 0.97, 0.92])
    yy, xx = np.mgrid[0:h, 0:w]
    vig = 1 - 0.5 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    arr *= np.clip(vig, 0.3, 1)[..., None]
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
    r = random.Random(seed)
    for _ in range(160):   # old pin holes
        x, y = r.uniform(0, w), r.uniform(0, h)
        d.ellipse([x - 1.6, y - 1.6, x + 1.6, y + 1.6], fill=(14, 13, 12)); d.point((x + 1, y - 1), fill=(70, 66, 60))
    return img


def invitation2():
    w, h = 1000, 640
    img = paper2(w, h, (232, 224, 206), seed=31, age=0.2, crease=False, stain=False).convert("RGBA")
    d = ImageDraw.Draw(img)
    # double rule border, letterpress (ink + faint deboss highlight)
    for off, col in ((1, (255, 255, 255, 90)), (0, (96, 74, 56, 255))):
        d.rectangle([28 + off, 28 + off, w - 28 + off, h - 28 + off], outline=col, width=2)
        d.rectangle([38 + off, 38 + off, w - 38 + off, h - 38 + off], outline=col, width=1)
    def press(xy, text, font, fill):
        d.text((xy[0] + 1, xy[1] + 1), text, font=font, fill=(255, 255, 255, 110))
        d.text(xy, text, font=font, fill=fill)
    press((70, 64), "ARCHIVE No. 00   ·   INVITATION", F("mono", 20), RED_INK)
    press((70, 98), "발신인 없음", F("mono", 20), (110, 96, 84))
    f = F("display", 58); t = "마지막 방문자가 되어 주세요."
    press(((w - d.textlength(t, font=f)) / 2, 248), t, f, INK)
    f2 = F("serif", 26)
    for i, line in enumerate(["일시  ─  11월 5일, 오후 8시 30분", "장소  ─  호텔 루멘, 프런트"]):
        press(((w - d.textlength(line, font=f2)) / 2, 376 + i * 44), line, f2, (80, 66, 56))
    # wax seal
    cx, cy, R = w - 150, h - 140, 64
    S = 4; seal = Image.new("RGBA", (R * 2 * S + 40, R * 2 * S + 40), (0, 0, 0, 0)); ds = ImageDraw.Draw(seal)
    c0 = (R * S + 20, R * S + 20)
    rng = random.Random(9)
    pts = [(c0[0] + math.cos(k / 40 * math.tau) * R * S * rng.uniform(0.9, 1.08), c0[1] + math.sin(k / 40 * math.tau) * R * S * rng.uniform(0.9, 1.08)) for k in range(40)]
    ds.polygon(pts, fill=(118, 30, 30, 255))
    sa = np.asarray(seal).astype(float)
    yy, xx = np.mgrid[0:sa.shape[0], 0:sa.shape[1]]
    rr = np.hypot(xx - c0[0], yy - c0[1]) / (R * S)
    dome = np.clip(1 - rr ** 2, 0, 1)
    light = 0.75 + 0.6 * dome * np.clip(1 - np.hypot(xx - c0[0] + R * S * 0.35, yy - c0[1] + R * S * 0.35) / (R * S * 1.3), 0, 1)
    rim = np.exp(-((rr - 0.78) ** 2) / (2 * 0.05 ** 2)) * 0.35
    sa[..., :3] = sa[..., :3] * (light - rim)[..., None]
    seal = Image.fromarray(np.clip(sa, 0, 255).astype(np.uint8), "RGBA")
    dsl = ImageDraw.Draw(seal)
    fl = F("display", 46 * S)
    dsl.text((c0[0] - dsl.textlength("L", font=fl) / 2, c0[1] - 46 * S * 0.72), "L", font=fl, fill=(70, 18, 18, 255))
    dsl.text((c0[0] - dsl.textlength("L", font=fl) / 2 - 2 * S, c0[1] - 46 * S * 0.72 - 2 * S), "L", font=fl, fill=(200, 110, 100, 120))
    seal = seal.resize((seal.width // S, seal.height // S), Image.LANCZOS)
    shadow = Image.new("RGBA", seal.size, (0, 0, 0, 0)); ImageDraw.Draw(shadow).ellipse([8, 12, seal.width - 4, seal.height], fill=(0, 0, 0, 120))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(6)), (cx - seal.width // 2, cy - seal.height // 2))
    img.alpha_composite(seal, (cx - seal.width // 2, cy - seal.height // 2))
    return img.convert("RGB")


def photo_frame(w=512, h=512):
    """White instant-photo border with slight yellowing (used behind portraits)."""
    img = paper2(w, h, (240, 236, 226), seed=41, age=0.15, crease=False, foxing=False, stain=False).convert("RGBA")
    return img


def deckle_mask(w=1024, h=1024, seed=6):
    """Alpha mask with slightly torn/deckled edges — multiply onto paper sprites."""
    m = edge_mask(w, h, seed, width=0.012, rough=1.6)
    a = (1 - m) * 255
    rgba = np.zeros((h, w, 4), np.uint8); rgba[..., :3] = 255; rgba[..., 3] = a.astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def grad_left(w=1024, h=16):
    """Horizontal shade: deep charcoal on the left fading out to the right (title screen legibility)."""
    x = np.linspace(0, 1, w)[None, :]
    a = (1 - sstep_np(0.25, 1.0, x)) ** 1.35 * 0.93
    rgba = np.zeros((h, w, 4), np.uint8); rgba[..., 0] = 0x12; rgba[..., 1] = 0x13; rgba[..., 2] = 0x15
    rgba[..., 3] = (np.repeat(a, h, 0) * 255).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def receipt(w=480, h=780, seed=17):
    """Thermal check-out receipt: pale strip, faint print banding, torn bottom, header pre-printed."""
    img = paper2(w, h, (236, 233, 226), seed=seed, age=0.08, crease=False, foxing=False, stain=False).convert("RGBA")
    arr = np.asarray(img, float)
    yy = np.arange(h)[:, None]
    arr[..., :3] *= (1 - 0.025 * (np.sin(yy * 1.7) > 0.6))[..., None]           # thermal head banding
    xx = np.linspace(-1, 1, w)[None, :]
    arr[..., :3] *= (0.90 + 0.10 * (1 - xx ** 2))[..., None]                     # slight curl shading
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(img)
    ink = (44, 42, 46, 235)
    fT = F("display", 34); tt = "HOTEL LUMEN"
    d.text(((w - d.textlength(tt, font=fT)) / 2, 44), tt, font=fT, fill=ink)
    f = F("mono", 15)
    for i, ln in enumerate(["HOTEL LUMEN · FRONT DESK", "TEL 02-xxx-1998   REG 01", "- - - - - - - - - - - - - - - - - - - - - -"]):
        typewrite(d, ((w - d.textlength(ln, font=f)) / 2, 92 + i * 22), ln, f, fill=(60, 58, 62), seed=seed + i, jitter=0.3, fade=0.5)
    typewrite(d, (36, h - 150), "- - - - - - - - - - - - - - - - - - - - - -", f, fill=(60, 58, 62), seed=3, jitter=0.3)
    typewrite(d, (36, h - 124), "THANK YOU FOR YOUR STAY.", f, fill=(60, 58, 62), seed=4, jitter=0.3, fade=0.5)
    typewrite(d, (36, h - 100), "NO. 0000 · 11/05 · 21:12", f, fill=(60, 58, 62), seed=5, jitter=0.3, fade=0.5)
    # torn edges top & bottom
    m = Image.new("L", (w, h), 255); dm = ImageDraw.Draw(m)
    r = random.Random(seed)
    top = [(0, 0)] + [(x, r.uniform(0, 10)) for x in range(0, w + 1, 7)] + [(w, 0)]
    dm.polygon(top, fill=0)
    bot = [(0, h)] + [(x, h - r.uniform(0, 14)) for x in range(0, w + 1, 9)] + [(w, h)]
    dm.polygon(bot, fill=0)
    a = np.asarray(img)[..., 3] * (np.asarray(m, float) / 255)
    out = np.asarray(img).copy(); out[..., 3] = a.astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def episode_placeholders():
    """EP.02–05 card photos: dark film-negative frames with a faint NO RECORD mark."""
    for i in range(2, 6):
        W, H = 420, 300
        base = np.ones((H, W, 3)) * np.array((38, 36, 34), float)
        base *= (0.85 + 0.3 * noise(W, H, 1.4, i))[..., None]
        base *= (1 + (fbm(W, H, 50 + i) - 0.5) * 0.4)[..., None]
        yy, xx = np.mgrid[0:H, 0:W]
        vig = 1 - 0.7 * (((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
        base *= np.clip(vig, 0.2, 1)[..., None]
        img = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8)).convert("RGBA"); d = ImageDraw.Draw(img)
        d.rectangle([14, 14, W - 14, H - 14], outline=(90, 84, 76, 120), width=1)
        f = F("mono", 22); t = "NO RECORD"
        typewrite(d, ((W - d.textlength(t, font=f)) / 2, H / 2 - 14), t, f, fill=(150, 140, 126), seed=i, jitter=0.4, fade=0.5)
        f2 = F("mono", 13); t2 = f"EP.0{i}  ·  SEALED"
        typewrite(d, ((W - d.textlength(t2, font=f2)) / 2, H / 2 + 22), t2, f2, fill=(120, 112, 100), seed=i + 9, jitter=0.3, fade=0.5)
        # sprocket holes like a film strip
        for x in range(26, W - 20, 34):
            d.rounded_rectangle([x, 4, x + 16, 10, ], radius=2, fill=(10, 10, 10, 255)); d.rounded_rectangle([x, H - 10, x + 16, H - 4], radius=2, fill=(10, 10, 10, 255))
        img.convert("RGB").save(os.path.join(OUT, f"ep_{i:02d}.png"))


if __name__ == "__main__":
    save(grad_left(), "grad_left")
    save(receipt(), "receipt")
    episode_placeholders()
    save(paper2(1024, 1024, (226, 216, 194), seed=1, age=0.3, stain=False), "paper")
    save(paper2(1024, 1024, (206, 192, 160), seed=5, age=0.8, stain=True), "paper_old")
    save(paper2(1024, 1024, (232, 226, 212), seed=9, age=0.12, stain=False, crease=False), "paper_white")
    save(card_dark2(), "card_dark")
    save(board2(), "board")
    save(tape2(), "tape")
    save(clip2(), "clip")
    save(ribbon2(), "ribbon")
    save(invitation2(), "invitation")
    save(photo_frame(), "photo_frame")
    save(stamp2("SUSPECT", "용의자", RED_INK, 560, 190, 7, 22), "stamp_suspect")
    save(stamp2("TOP SECRET", "기밀", RED_INK, 560, 190, -10, 21), "stamp_topsecret")
    save(stamp2("LOCKED", "봉인", (96, 90, 84), 560, 190, -6, 23), "stamp_locked")
    save(stamp2("COMPLETED", "수사 완료", (52, 50, 48), 560, 190, -6, 24), "stamp_completed")
    save(stamp2("CASE CLOSED", "사건 종결 · 기록 보관", RED_INK, 640, 220, -8, 2), "stamp_closed")
    save(stamp2("UNRESOLVED", "미해결 · 기록 불일치", (104, 98, 92), 640, 220, 6, 3), "stamp_unresolved")
    save(stamp2("INVESTIGATION", "수사 개시 · 21:25", RED_INK, 640, 220, -5, 4), "stamp_open")
    thumbs2()
    print("v0.7 ui assets written")
