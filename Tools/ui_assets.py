"""UI theme assets — 'ARCHIVE NO. 00' (Analog / Archival / Minimal / Uncanny / Cinematic).
Colors: charcoal #17191B · paper #D8D1C3 · red #9A4140 · gray-teal #607B79
python3 ui_assets.py  →  Assets/_Project/Resources/UI/*.png
"""
import json, math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

ROOT = os.path.join(os.path.dirname(__file__), "..")
OUT = os.path.join(ROOT, "Assets", "_Project", "Resources", "UI")
os.makedirs(OUT, exist_ok=True)
CJK = "/usr/share/fonts/opentype/noto/"
FONTS = os.path.join(ROOT, "Tools", "fonts")
def F(kind, size):
    name = {"sans": "LV-Sans", "bold": "LV-SansBold", "serif": "LV-Serif", "serifb": "LV-SerifBold", "display": "LV-Display",
            "brush": "LV-Brush", "hand": "LV-Hand", "mono": "LV-Mono"}[kind]
    full = os.path.join(FONTS, name + "-full.ttf")
    if not os.path.exists(full):   # Mac checkout: fall back to the subset fonts the game ships
        full = os.path.join(ROOT, "Assets", "_Project", "Resources", "Fonts", name + ".ttf")
    return ImageFont.truetype(full, size)

CHAR = (0x17, 0x19, 0x1B); PAPER = (0xD8, 0xD1, 0xC3); RED = (0x9A, 0x41, 0x40); TEAL = (0x60, 0x7B, 0x79)
INK = (0x2A, 0x25, 0x22)
rng = np.random.default_rng(7)


def noise(w, h, blur=1.0, seed=0):
    r = np.random.default_rng(seed).random((h, w))
    return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(blur)), float) / 255


def save(img, name):
    img.save(os.path.join(OUT, name + ".png"))


def paper(w=512, h=512, base=PAPER, seed=1, stains=True):
    n1, n2, n3 = noise(w, h, 0.6, seed), noise(w, h, 6, seed + 1), noise(w, h, 30, seed + 2)
    arr = np.ones((h, w, 3)) * np.array(base, float)
    arr *= (0.93 + 0.07 * n1[..., None]) * (0.95 + 0.08 * n2[..., None]) * (0.92 + 0.1 * n3[..., None])
    # fibers
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    r = random.Random(seed)
    for _ in range(int(w * h / 900)):
        x, y = r.uniform(0, w), r.uniform(0, h)
        a = r.uniform(0, math.pi)
        L = r.uniform(4, 14)
        c = tuple(int(v * r.uniform(0.86, 0.97)) for v in base)
        d.line([(x, y), (x + math.cos(a) * L, y + math.sin(a) * L)], fill=c, width=1)
    if stains:
        for _ in range(3):
            x, y, rad = r.uniform(0, w), r.uniform(0, h), r.uniform(w * 0.05, w * 0.18)
            d.ellipse([x - rad, y - rad, x + rad, y + rad], outline=tuple(int(v * 0.88) for v in base), width=2)
    return img


def dark_card(w=512, h=512, seed=3):
    n1, n2 = noise(w, h, 0.5, seed), noise(w, h, 12, seed + 1)
    base = np.array((0x22, 0x25, 0x28), float)
    arr = base * (0.9 + 0.12 * n1[..., None]) * (0.92 + 0.12 * n2[..., None])
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))


def board(w=1600, h=1000):
    n1, n2, n3 = noise(w, h, 0.7, 11), noise(w, h, 3, 12), noise(w, h, 40, 13)
    base = np.array((0x20, 0x21, 0x22), float)
    arr = base * (0.86 + 0.2 * n1[..., None]) * (0.9 + 0.15 * n2[..., None]) * (0.85 + 0.25 * n3[..., None])
    yy, xx = np.mgrid[0:h, 0:w]
    vig = 1 - 0.45 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    arr *= np.clip(vig, 0.35, 1)[..., None]
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    r = random.Random(4)
    for _ in range(140):   # old pin holes
        x, y = r.uniform(0, w), r.uniform(0, h)
        d.ellipse([x - 1.5, y - 1.5, x + 1.5, y + 1.5], fill=(12, 12, 12))
    for _ in range(10):    # faded tape marks
        x, y = r.uniform(0, w), r.uniform(0, h)
        d.rectangle([x, y, x + r.uniform(40, 90), y + 18], fill=(40, 40, 38))
    return img.filter(ImageFilter.GaussianBlur(0.4))


def grain(s=256):
    n = np.random.default_rng(21).random((s, s))
    rgba = np.zeros((s, s, 4)); rgba[..., :3] = (n[..., None] * 255)
    rgba[..., 3] = np.abs(n - 0.5) * 2 * 40
    return Image.fromarray(rgba.astype(np.uint8), "RGBA")


def scanlines(w=8, h=256):
    rgba = np.zeros((h, w, 4)); rgba[..., :3] = 0
    rgba[::3, :, 3] = 26
    return Image.fromarray(rgba.astype(np.uint8), "RGBA")


def vignette(s=512):
    yy, xx = np.mgrid[0:s, 0:s]
    r = np.hypot(xx - s / 2, yy - s / 2) / (s / 2)
    a = np.clip((r - 0.45) / 0.6, 0, 1) ** 1.6 * 255
    rgba = np.zeros((s, s, 4)); rgba[..., 3] = a
    return Image.fromarray(rgba.astype(np.uint8), "RGBA")


def tape(w=180, h=54):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    r = random.Random(5)
    pts = [(0, r.uniform(0, 6))]
    for x in range(0, w + 1, 9):
        pts.append((x, r.uniform(0, 6)))
    for x in range(w, -1, -9):
        pts.append((x, h - r.uniform(0, 6)))
    d.polygon(pts, fill=(205, 198, 178, 170))
    n = noise(w, h, 0.8, 9)
    arr = np.asarray(img).astype(float)
    arr[..., :3] *= (0.92 + 0.1 * n[..., None])
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


def pin(s=56):
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([s * 0.3, s * 0.38, s * 0.86, s * 0.94], fill=(0, 0, 0, 90))      # shadow
    d.ellipse([s * 0.18, s * 0.18, s * 0.78, s * 0.78], fill=RED + (255,))
    d.ellipse([s * 0.3, s * 0.26, s * 0.48, s * 0.42], fill=(210, 140, 135, 255))
    return img.filter(ImageFilter.GaussianBlur(0.5))


def ring(s=64, w=3):
    img = Image.new("RGBA", (s * 4, s * 4), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([w * 4, w * 4, s * 4 - w * 4, s * 4 - w * 4], outline=(255, 255, 255, 255), width=w * 4)
    return img.resize((s, s), Image.LANCZOS)


def dot(s=32):
    img = Image.new("RGBA", (s * 4, s * 4), (0, 0, 0, 0))
    ImageDraw.Draw(img).ellipse([0, 0, s * 4 - 1, s * 4 - 1], fill=(255, 255, 255, 255))
    return img.resize((s, s), Image.LANCZOS)


def stamp(text_en, text_kr, color=RED, w=560, h=200, rot=-8, seed=1):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([8, 8, w - 8, h - 8], radius=14, outline=color + (255,), width=8)
    d.rounded_rectangle([22, 22, w - 22, h - 22], radius=8, outline=color + (255,), width=3)
    f1, f2 = F("bold", 60), F("brush", 46)
    tw = d.textlength(text_en, font=f1)
    d.text(((w - tw) / 2, 26), text_en, font=f1, fill=color + (255,))
    tw = d.textlength(text_kr, font=f2)
    d.text(((w - tw) / 2, 108), text_kr, font=f2, fill=color + (255,))
    # ink wear
    n = noise(w, h, 1.2, seed)
    a = np.asarray(img).astype(float)
    a[..., 3] *= np.clip((n - 0.18) * 2.2, 0, 1)
    img = Image.fromarray(a.astype(np.uint8), "RGBA").rotate(rot, expand=True, resample=Image.BICUBIC)
    return img


def invitation():
    w, h = 1000, 640
    img = paper(w, h, (226, 219, 203), seed=31, stains=False)
    d = ImageDraw.Draw(img)
    d.rectangle([26, 26, w - 26, h - 26], outline=(120, 96, 70), width=2)
    d.rectangle([36, 36, w - 36, h - 36], outline=(160, 136, 104), width=1)
    d.text((70, 66), "ARCHIVE NO. 00  ·  INVITATION", font=F("mono", 22), fill=RED)
    d.text((70, 104), "발신인 없음", font=F("mono", 22), fill=(110, 96, 84))
    f = F("display", 58)
    t = "마지막 방문자가 되어 주세요."
    d.text(((w - d.textlength(t, font=f)) / 2, 260), t, font=f, fill=INK)
    f2 = F("serif", 26)
    for i, line in enumerate(["일시  ─  11월 5일, 오후 8시 30분", "장소  ─  호텔 루멘, 프런트"]):
        d.text(((w - d.textlength(line, font=f2)) / 2, 380 + i * 44), line, font=f2, fill=(80, 66, 56))
    # wax seal
    cx, cy = w - 150, h - 140
    for rr, col in ((62, (110, 30, 30)), (52, (140, 44, 42)), (40, (120, 36, 36))):
        d.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], fill=col)
    fl = F("serifb", 40)
    d.text((cx - d.textlength("L", font=fl) / 2, cy - 30), "L", font=fl, fill=(190, 110, 100))
    return img


def clip():
    w, h = 360, 110
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([20, 30, w - 20, h - 8], radius=14, fill=(120, 122, 124, 255))
    d.rounded_rectangle([90, 6, w - 90, 62], radius=18, fill=(150, 152, 154, 255))
    d.rounded_rectangle([120, 18, w - 120, 44], radius=10, fill=(60, 62, 64, 255))
    d.rectangle([20, h - 30, w - 20, h - 20], fill=(90, 92, 94, 255))
    return img


def icon(kind, s=64):
    S = s * 4
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    W = (255, 255, 255, 255); lw = 10
    if kind == "evidence":
        d.ellipse([40, 40, 160, 160], outline=W, width=lw); d.line([(150, 150), (215, 215)], fill=W, width=lw + 4)
    elif kind == "statement":
        d.rounded_rectangle([30, 50, 226, 170], radius=30, outline=W, width=lw); d.polygon([(70, 165), (60, 215), (115, 168)], outline=W, fill=None, width=lw)
    elif kind == "eye":
        d.arc([20, 70, 236, 230], 200, 340, fill=W, width=lw); d.arc([20, 26, 236, 186], 20, 160, fill=W, width=lw); d.ellipse([98, 98, 158, 158], outline=W, width=lw)
    elif kind == "link":
        d.rounded_rectangle([30, 90, 140, 166], radius=38, outline=W, width=lw); d.rounded_rectangle([116, 90, 226, 166], radius=38, outline=W, width=lw)
    elif kind == "clock":
        d.ellipse([30, 30, 226, 226], outline=W, width=lw); d.line([(128, 128), (128, 70)], fill=W, width=lw); d.line([(128, 128), (172, 150)], fill=W, width=lw)
    elif kind == "person":
        d.ellipse([88, 34, 168, 114], outline=W, width=lw); d.arc([40, 130, 216, 300], 180, 360, fill=W, width=lw)
    elif kind == "doc":
        d.polygon([(60, 30), (160, 30), (200, 70), (200, 226), (60, 226)], outline=W, width=lw)
        for y in (100, 140, 180): d.line([(90, y), (170, y)], fill=W, width=lw - 3)
    elif kind == "board":
        d.rectangle([30, 50, 226, 206], outline=W, width=lw); d.line([(70, 90), (180, 170)], fill=W, width=lw - 3); d.ellipse([60, 80, 84, 104], fill=W); d.ellipse([168, 158, 192, 182], fill=W)
    elif kind == "hint":
        d.ellipse([70, 30, 186, 150], outline=W, width=lw); d.rectangle([100, 150, 156, 200], outline=W, width=lw); d.line([(108, 222), (148, 222)], fill=W, width=lw)
    return img.resize((s, s), Image.LANCZOS)


# ------------------------------------------------------------------ renders (portraits / thumbnails)
def sepia(img, strength=1.0, seed=0):
    a = np.asarray(img.convert("RGB"), float)
    g = a.mean(-1, keepdims=True)
    sep = np.concatenate([g * 1.08, g * 0.95, g * 0.78], -1)
    a = a * (1 - strength) + sep * strength
    h, w = a.shape[:2]
    a *= (0.88 + 0.2 * noise(w, h, 0.7, seed)[..., None])
    yy, xx = np.mgrid[0:h, 0:w]
    vig = 1 - 0.5 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    a *= np.clip(vig, 0.3, 1)[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def portraits():
    import sys
    sys.path.insert(0, os.path.dirname(__file__))
    from pose_preview import assemble
    from preview import render
    J = os.path.join(ROOT, "Build", "models", "json")
    rigs = {r["id"]: r for r in json.load(open(os.path.join(J, "_rig.json")))["rigs"]}
    sys.path.insert(0, os.path.join(os.path.dirname(__file__), "mh"))
    from preview_mh import load as load_mh
    from raster import render as rrender
    for k in ("manager", "guest", "cleaner", "stranger", "victim"):
        T, N, UV, M, tx = load_mh(k)
        rig = {r["id"]: r for r in json.load(open(os.path.join(os.environ["MHOUT"], "_rig_mh.json")))["rigs"]}[k]
        ey = rig["neck"][1] + rig["eyes"][1]
        im = rrender(T, N, M, (380, 480), cam=(0.22, ey + 0.0, 1.0), target=(0, ey - 0.08, 0), fov=22, bg=(150, 145, 135), uvs=UV, texs=tx)
        im = sepia(im, 0.72 if k != "stranger" else 0.92, seed=hash(k) % 100)
        im.save(os.path.join(OUT, f"portrait_{k}.png"))
    # 3D object thumbnails
    for item, model, yaw, pitch in (("H06", "lighter", 30, 25), ("H08", "ornament_wrapped", 30, 35), ("W4", "ornament", 25, 12)):
        from preview import load
        tr = load(os.path.join(J, model + ".json"))
        im = render(tr, 420, yaw=yaw, pitch=pitch, bg=(60, 58, 56)).resize((360, 360))
        im = sepia(im, 0.35, seed=3)
        im.crop((0, 45, 360, 315)).save(os.path.join(OUT, f"thumb_{item}.png"))


def doc_thumb(item, title, lines, mono=False, w=360, h=270, base=(222, 214, 196), hand=False, rot=0):
    img = paper(w, h, base, seed=hash(item) % 97, stains=False)
    d = ImageDraw.Draw(img)
    d.text((18, 14), title, font=F("hand" if hand else "display", 24 if hand else 22), fill=INK)
    d.line([(18, 46), (w - 18, 46)], fill=(120, 100, 84), width=1)
    f = F("mono" if mono else ("hand" if hand else "sans"), 19 if hand else 15)
    y = 56
    for ln in lines:
        d.text((18, y), ln, font=f, fill=(70, 58, 50) if not hand else (40, 48, 90))
        y += 22
    return img.rotate(rot, expand=False, fillcolor=(0, 0, 0))


def thumbs():
    t = {
        "H01": doc_thumb("H01", "KEY LOG · 2F", ["20:31  201  객실 키", "20:50  203  객실 키", "21:05  ----  ---------", "", "※ 21:17 관리자 계정 수정 (HAN_SJ)"], mono=True, base=(232, 228, 218)),
        "H02": doc_thumb("H02", "강도윤의 수첩", ["― 한 지배인. 98년 계약서", "― 원본/사본 서명 불일치", "   → 위조?", "― 사본 보관자: H.S.J", "― 내일 오전 공개"], hand=True, base=(236, 232, 214)),
        "H04": doc_thumb("H04", "매매계약서 (1998.11.3)", ["양도인 ………… (서명)", "양수인 ………… (서명)", "", "「H.S.J 보관 — 외부 반출 금지」", "※ 두 사본의 서명 획이 다름"], base=(214, 200, 168)),
        "H07": doc_thumb("H07", "근무일지 — 박미정", ["20:42 마스터키 — 지배인님", "20:55 203 수건 요청", "21:10 라운지 정리", "21:15 비상계단, 지배인님", "21:20 203 수건 전달 —"], hand=True, base=(230, 226, 206)),
        "H10": doc_thumb("H10", "미등록 투숙객 명부", ["1987. ―  이현", "1998. ―  이현", "2009. ―  이현", "   …", "오늘 ―  (당신의 이름)"], mono=True, base=(200, 188, 160)),
        "N01": doc_thumb("N01", "호텔 루멘, 오늘 밤 마지막 영업", ["30여 년 역사의 호텔 루멘이…", "인수사 실사 책임자 강도윤 이사는", "\"과거 거래의 권리관계까지", "철저히 검증하겠다\"고…", "1998년 소유권 이전 서류는 '확인 중'"], base=(226, 222, 210)),
    }
    for k, im in t.items():
        im.save(os.path.join(OUT, f"thumb_{k}.png"))
    # H03 dust ring / H09 photo / H00 silhouette
    tex = os.path.join(ROOT, "Assets", "_Project", "Art", "Textures")
    dust = Image.open(os.path.join(tex, "T_DustRing.png")).convert("RGBA").resize((270, 270))
    bg = Image.new("RGBA", (360, 270), (52, 36, 26, 255))
    bg.alpha_composite(dust, (45, 0))
    sepia(bg.convert("RGB"), 0.3).save(os.path.join(OUT, "thumb_H03.png"))
    ph = Image.open(os.path.join(tex, "P_GroupPhoto_B.png")).convert("RGB").resize((360, 270))
    ph.save(os.path.join(OUT, "thumb_H09.png"))
    sil = Image.new("RGB", (360, 270), (40, 34, 30))
    d = ImageDraw.Draw(sil)
    d.polygon([(40, 200), (300, 170), (320, 190), (60, 225)], fill=(20, 18, 16))
    d.ellipse([290, 160, 335, 200], fill=(20, 18, 16))
    d.line([(20, 240), (340, 240)], fill=(90, 80, 70), width=2)
    d.text((24, 16), "VICTIM · 21:12 (추정)", font=F("mono", 16), fill=(170, 150, 130))
    sepia(sil, 0.4).save(os.path.join(OUT, "thumb_H00.png"))


# ------------------------------------------------------------------ v0.5: reference-style UI pieces
def brush_banner(w=1200, h=260, seed=4):
    """Dry-brush stroke (white, alpha) for big titles like '수사 완료'."""
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:h, 0:w] / np.array([h, w])[:, None, None]
    a = np.zeros((h, w))
    for k in range(5):
        yc = 0.5 + rng.uniform(-0.12, 0.12); th = rng.uniform(0.18, 0.3)
        x0 = rng.uniform(0.0, 0.1); x1 = rng.uniform(0.82, 1.0); tilt = rng.uniform(-0.08, 0.08)
        yl = (yy - yc - tilt * (xx - 0.5)) / th
        body = (np.abs(yl) < 1) * sstep_np(x0, x0 + 0.06, xx) * (1 - sstep_np(x1 - 0.1, x1, xx))
        # bristles: per-row strength, slowly varying along x
        rows = rng.random(h)
        rows = np.asarray(Image.fromarray((rows * 255).astype(np.uint8)[:, None].repeat(8, 1)).resize((w, h), Image.BILINEAR)) / 255.0
        drift = noise(w, h, 6.0, seed + k)
        br = np.clip(rows * 1.3 - 0.25 + 0.4 * (drift - 0.5), 0, 1)
        dry = (xx > x1 - 0.25) * sstep_np(x1 - 0.25, x1, xx)
        st = body * np.where(br > 0.25 + 0.6 * dry, 1.0, 0.0) * (1 - 0.6 * (np.abs(yl) > 0.8))
        a = np.maximum(a, st * rng.uniform(0.75, 1.0))
    a = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))) / 255.0
    rgba = np.zeros((h, w, 4), np.uint8); rgba[..., :3] = 234; rgba[..., 3] = (np.clip(a, 0, 1) * 235).astype(np.uint8)
    Image.fromarray(rgba, "RGBA").save(os.path.join(OUT, "brush_banner.png"))


def glow(s=512):
    yy, xx = np.mgrid[0:s, 0:s]
    r = np.hypot(xx - s / 2, yy - s / 2) / (s / 2)
    a = np.clip(1 - r, 0, 1) ** 2.2
    rgba = np.zeros((s, s, 4), np.uint8); rgba[..., :3] = 255; rgba[..., 3] = (a * 255).astype(np.uint8)
    Image.fromarray(rgba, "RGBA").save(os.path.join(OUT, "glow.png"))


def sstep_np(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def ribbon(w=900, h=90):
    """Paper strip with a slanted right end (chapter label under the big title)."""
    img = paper(w, h, (226, 220, 206), seed=8, stains=False).convert("RGBA")
    m = Image.new("L", (w, h), 0); d = ImageDraw.Draw(m)
    d.polygon([(0, 0), (w - 60, 0), (w, h), (0, h)], fill=255)
    img.putalpha(m)
    save(img, "ribbon")


def line_icon(kind, s=96, col=(232, 226, 214)):
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    w = max(3, s // 22)
    c = col + (255,)
    if kind == "check":
        d.ellipse([4, 4, s - 4, s - 4], fill=(200, 176, 90, 255))
        d.line([(s * 0.28, s * 0.52), (s * 0.44, s * 0.68), (s * 0.74, s * 0.34)], fill=(40, 36, 30, 255), width=w + 3)
    elif kind == "lock":
        d.rounded_rectangle([s * 0.22, s * 0.45, s * 0.78, s * 0.88], radius=6, outline=c, width=w)
        d.arc([s * 0.3, s * 0.14, s * 0.7, s * 0.62], 180, 360, fill=c, width=w)
        d.ellipse([s * 0.46, s * 0.6, s * 0.54, s * 0.68], fill=c)
    elif kind == "star":
        pts = []
        for i in range(10):
            r = s * (0.44 if i % 2 == 0 else 0.19); a = -math.pi / 2 + i * math.pi / 5
            pts.append((s / 2 + r * math.cos(a), s / 2 + r * math.sin(a)))
        d.polygon(pts, fill=(214, 182, 92, 255))
    elif kind == "search":
        d.ellipse([s * 0.14, s * 0.14, s * 0.64, s * 0.64], outline=c, width=w)
        d.line([(s * 0.58, s * 0.58), (s * 0.86, s * 0.86)], fill=c, width=w + 2)
    elif kind == "map":
        d.polygon([(s * 0.12, s * 0.22), (s * 0.38, s * 0.12), (s * 0.62, s * 0.22), (s * 0.88, s * 0.12), (s * 0.88, s * 0.78), (s * 0.62, s * 0.88), (s * 0.38, s * 0.78), (s * 0.12, s * 0.88)], outline=c, width=w)
        d.line([(s * 0.38, s * 0.12), (s * 0.38, s * 0.78)], fill=c, width=w); d.line([(s * 0.62, s * 0.22), (s * 0.62, s * 0.88)], fill=c, width=w)
    elif kind == "chain":
        for i in range(4):
            x = s * 0.1 + i * s * 0.2
            d.rounded_rectangle([x, s * 0.4, x + s * 0.3, s * 0.6], radius=int(s * 0.1), outline=c, width=w)
    img.save(os.path.join(OUT, f"icon_{kind}.png"))


def badge_new(w=110, h=40):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.text((6, 2), "New!", font=F("bold", 26), fill=(222, 206, 120, 255))
    img.save(os.path.join(OUT, "badge_new.png"))


def map_board(w=1600, h=1000, seed=12):
    """Dark worn city-map paper for the investigation board (reference: 내부기록 화면)."""
    rng = np.random.default_rng(seed)
    base = np.asarray(paper(w, h, (112, 104, 92), seed=seed, stains=True).convert("RGB"), float)
    img = Image.fromarray(base.astype(np.uint8)); d = ImageDraw.Draw(img)
    for i in range(46):
        x = rng.uniform(0, w); y = rng.uniform(0, h); ang = rng.uniform(0, math.pi)
        L = rng.uniform(200, 900)
        d.line([(x, y), (x + math.cos(ang) * L, y + math.sin(ang) * L)], fill=(84, 78, 68), width=int(rng.uniform(2, 9)))
    for i in range(120):
        x = rng.uniform(0, w); y = rng.uniform(0, h)
        d.rectangle([x, y, x + rng.uniform(20, 70), y + rng.uniform(14, 50)], outline=(92, 86, 76), width=1)
    for i in range(30):
        x = rng.uniform(0, w); y = rng.uniform(0, h)
        d.text((x, y), rng.choice(["ST.", "AVE", "No.", "LUMEN", "7", "12", "B"]), font=F("serif", int(rng.uniform(12, 22))), fill=(70, 64, 56))
    a = np.asarray(img, float) * 0.62
    a *= (0.8 + 0.3 * noise(w, h, 2.0, seed + 1)[..., None])
    yy, xx = np.mgrid[0:h, 0:w]
    vig = 1 - 0.65 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    a *= np.clip(vig, 0.25, 1)[..., None]
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "board_map.png"))


def episode_cards():
    """Chapter cards (EP.01 open, EP.02-05 locked)."""
    shot = "/mnt/user-data/uploads/Unity.SWU/LastVisitor/Playtest/02_lobby_desk.png"
    for i, (title, sub) in enumerate([("마지막 체크인", "HOTEL LUMEN"), ("마지막 주문", "DINER"), ("???", "NO RECORD"), ("???", "NO RECORD"), ("???", "NO RECORD")]):
        W_, H_ = 420, 300
        if i == 0 and os.path.exists(shot):
            ph = Image.open(shot).convert("RGB")
            ph = ph.crop((ph.width * 0.15, ph.height * 0.08, ph.width * 0.85, ph.height * 0.92)).resize((W_, H_))
            ph = sepia(ph, 0.55, seed=5)
        else:
            a = (np.ones((H_, W_, 3)) * np.array([40, 36, 34])) * (0.8 + 0.4 * noise(W_, H_, 2.0, i)[..., None])
            ph = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
            d = ImageDraw.Draw(ph)
            d.text((W_ / 2 - 60, H_ / 2 - 40), "?", font=F("serifb", 90), fill=(90, 82, 74))
        ph.save(os.path.join(OUT, f"ep_{i + 1:02d}.png"))


def stamps_v5():
    stamp("TOP SECRET", "기밀", RED, 520, 170, -10, 21).save(os.path.join(OUT, "stamp_topsecret.png"))
    stamp("SUSPECT", "용의자", RED, 520, 170, 7, 22).save(os.path.join(OUT, "stamp_suspect.png"))
    stamp("LOCKED", "봉인", (120, 112, 100), 520, 170, -6, 23).save(os.path.join(OUT, "stamp_locked.png"))
    stamp("COMPLETED", "수사 완료", (60, 60, 56), 520, 170, -6, 24).save(os.path.join(OUT, "stamp_completed.png"))


def illustrations():
    """Full-body character art (alpha) for the dossier / result screens."""
    sys.path.insert(0, os.path.join(os.path.dirname(__file__), "mh"))
    os.environ.setdefault("MHOUT", os.path.join(ROOT, "Build", "mh5"))
    import importlib, preview_mh
    importlib.reload(preview_mh)
    from raster import render as rrender
    for k in ("manager", "guest", "cleaner", "stranger", "victim"):
        T, N, UV, M, tx = preview_mh.load(k)
        H = T.reshape(-1, 3)[:, 1].max()
        im = rrender(T, N, M, (560, 1120), cam=(0.9, H * 0.62, 3.5), target=(0, H * 0.52, 0), fov=31 * H / 1.8, bg=(0, 0, 0), uvs=UV, texs=tx, alpha=True)
        rgb = np.asarray(im.convert("RGB"), float); a = np.asarray(im)[..., 3]
        rgb = rgb * (0.92 + 0.12 * noise(560, 1120, 0.8, 3)[..., None])        # painterly grain
        out = Image.fromarray(np.dstack([np.clip(rgb, 0, 255).astype(np.uint8), a]), "RGBA")
        out.save(os.path.join(OUT, f"ill_{k}.png"))


if __name__ == "__main__":
    import sys
    os.environ["MHOUT"] = os.path.join(ROOT, "Build", "mh5")
    glow(); brush_banner(); ribbon(); badge_new(); map_board(); episode_cards(); stamps_v5()
    for k_ in ("check", "lock", "star", "search", "map", "chain"): line_icon(k_)
    save(paper(), "paper")
    save(paper(512, 512, (188, 180, 164), seed=5), "paper_old")
    save(dark_card(), "card_dark")
    save(board(), "board")
    save(grain(), "grain")
    save(scanlines(), "scan")
    save(vignette(), "vignette")
    save(tape(), "tape")
    save(pin(), "pin")
    save(ring(), "ring")
    save(dot(), "dot")
    save(clip(), "clip")
    save(invitation(), "invitation")
    save(stamp("CASE CLOSED", "사건 종결 · 기록 보관", seed=2), "stamp_closed")
    save(stamp("UNRESOLVED", "미해결 · 기록 불일치", (120, 112, 104), seed=3, rot=6), "stamp_unresolved")
    save(stamp("INVESTIGATION", "수사 개시 · 21:25", seed=4, rot=-5), "stamp_open")
    for k in ("evidence", "statement", "eye", "link", "clock", "person", "doc", "board", "hint"):
        save(icon(k), "icon_" + k)
    thumbs()   # portraits / illustrations are rendered by Unity (CharacterPortraits.cs)
    print("ui assets:", len(os.listdir(OUT)))
