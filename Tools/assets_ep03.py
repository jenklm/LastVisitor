"""EP.03 「마지막 상영」 2D + audio assets (Lumen Cinema).
python3 Tools/assets_ep03.py
  Resources/UI      thumb3_*, receipt3 (ending ticket), invitation3 (title ticket), stamp_open3, ep_03 (episode card)
  Resources/Screen  scr_* frames played on the cinema screen by ScreenPlayer
  Art/Textures      T_Poster_1..3, T_Schedule_A/B, T_FilmLeader
  Resources/Audio   sfx_projector_loop, sfx_film_snap, amb_audience_loop
numpy + PIL only (no scipy), so it also runs on the Mac."""
import math, os, random, sys, wave
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageOps

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ui_assets as U
import ui_assets2 as U2
from ui_assets import OUT, F
from ui_assets2 import paper2, typewrite, handwrite, thumb_typed, thumb_hand, seal, INK, RED_INK

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project")
TEX = os.path.join(ROOT, "Art", "Textures")
SCR = os.path.join(ROOT, "Resources", "Screen")
AUDIO = os.path.join(ROOT, "Resources", "Audio")
os.makedirs(SCR, exist_ok=True)
W, H = 360, 270


# ------------------------------------------------------------------ helpers
def film_grade(img, seed=0, sepia=0.55, scratches=14, flicker=0.0):
    """Old projected print: sepia-ish, grain, vignette, vertical scratches, dust."""
    a = np.asarray(img.convert("RGB"), float)
    h, w = a.shape[:2]
    g = a.mean(-1, keepdims=True)
    a = a * (1 - sepia) + np.concatenate([g * 1.06, g * 0.97, g * 0.84], -1) * sepia
    rng = np.random.default_rng(seed)
    a += rng.normal(0, 9, (h, w, 1))
    yy, xx = np.mgrid[0:h, 0:w]
    vig = 1 - 0.55 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    a *= np.clip(vig, 0.25, 1)[..., None] * (1 + flicker)
    out = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(out); r = random.Random(seed)
    for _ in range(scratches):
        x = r.uniform(0, w); c = r.randint(150, 230) if r.random() < 0.6 else r.randint(10, 40)
        d.line([(x, 0), (x + r.uniform(-4, 4), h)], fill=(c, c, c), width=1)
    for _ in range(scratches * 3):
        x, y, s = r.uniform(0, w), r.uniform(0, h), r.uniform(1, 3.5)
        c = r.randint(0, 30) if r.random() < 0.7 else 220
        d.ellipse([x, y, x + s, y + s * r.uniform(0.6, 1.6)], fill=(c, c, c))
    return out


def dark_photo(seed, base=(16, 14, 14), glow=((250, 60, 90, (110, 80, 40)),)):
    rng = np.random.default_rng(seed)
    arr = np.zeros((H, W, 3)); arr[:] = base
    yy, xx = np.mgrid[0:H, 0:W]
    for (cx, cy, r, col) in glow:
        arr += np.exp(-((xx - cx) ** 2 + (yy - cy) ** 2) / (2 * r * r))[..., None] * np.array(col)
    arr += (U.noise(W, H, 5, seed)[..., None] - 0.5) * 22
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.7))
    return img, ImageDraw.Draw(img)


def ticket(w, h, seed, lines, header="LUMEN CINEMA", stub=True, torn=False):
    """Paper cinema ticket (portrait), perforated stub at the bottom."""
    img = paper2(w, h, (226, 214, 186), seed=seed, age=0.35, crease=False, stain=False).convert("RGBA")
    d = ImageDraw.Draw(img)
    red = (122, 30, 34, 235)
    d.rectangle([14, 14, w - 14, h - 14], outline=red, width=3)
    d.rectangle([22, 22, w - 22, h - 22], outline=(122, 30, 34, 120), width=1)
    fT = F("display", int(w * 0.085))
    d.text(((w - d.textlength(header, font=fT)) / 2, 40), header, font=fT, fill=red)
    f2 = F("mono", int(w * 0.034))
    sub = "SINCE 1999 · 읍내 단관 극장"
    d.text(((w - d.textlength(sub, font=f2)) / 2, 40 + w * 0.11), sub, font=f2, fill=(110, 60, 50, 220))
    f = F("mono", int(w * 0.04)); y = int(h * 0.22)
    for ln in lines:
        typewrite(d, (int(w * 0.09), y), ln, f, fill=(46, 40, 38), seed=seed + y, jitter=0.35, fade=0.45); y += int(w * 0.068)
    if stub:
        py = int(h * 0.80)
        for x in range(20, w - 14, 14): d.ellipse([x, py - 3, x + 6, py + 3], fill=(30, 26, 24, 0))
        d.line([(16, py), (w - 16, py)], fill=(122, 30, 34, 60), width=1)
        fs = F("mono", int(w * 0.036))
        typewrite(d, (int(w * 0.09), py + 18), "ADMIT ONE  ·  입장권", fs, fill=(90, 40, 40), seed=seed + 7, jitter=0.3)
        typewrite(d, (int(w * 0.09), py + 18 + int(w * 0.06)), "7열 7번  ·  3회차 23:30", fs, fill=(90, 40, 40), seed=seed + 8, jitter=0.3)
    if torn:
        m = Image.new("L", (w, h), 255); dm = ImageDraw.Draw(m); r = random.Random(seed)
        dm.polygon([(0, h)] + [(x, h - 8 - r.uniform(0, 16)) for x in range(0, w + 1, 8)] + [(w, h)], fill=0)
        out = np.asarray(img).copy(); out[..., 3] = (out[..., 3] * (np.asarray(m, float) / 255)).astype(np.uint8)
        img = Image.fromarray(out, "RGBA")
    return img


# ------------------------------------------------------------------ evidence thumbnails
def thumbs():
    t = {}
    # H00 the projection booth floor
    img, d = dark_photo(51, glow=((290, 70, 80, (150, 140, 120)), (60, 200, 70, (40, 30, 20))))
    d.rectangle([230, 20, 340, 120], fill=(46, 48, 52)); d.rectangle([236, 26, 334, 114], outline=(90, 92, 96), width=2)   # cabinet
    d.polygon([(60, 210), (220, 150), (240, 172), (84, 236)], fill=(12, 10, 10)); d.ellipse([214, 130, 262, 176], fill=(12, 10, 10))
    d.ellipse([236, 112, 252, 124], fill=(110, 20, 18))
    typewrite(d, (18, 14), "VICTIM · 23:05 (추정) · 영사실", F("mono", 15), fill=(210, 200, 186), seed=3)
    t["H00"] = U.sepia(img, 0.25)
    # H01 the last 20 frames
    img = Image.new("RGB", (W, H), (20, 18, 16)); d = ImageDraw.Draw(img)
    d.rectangle([28, 0, 332, H], fill=(36, 30, 24))
    for y in range(-6, H, 22):
        d.rounded_rectangle([34, y, 46, y + 10], 2, fill=(12, 10, 8)); d.rounded_rectangle([314, y, 326, y + 10], 2, fill=(12, 10, 8))
    for i, y in enumerate((14, 98, 182)):
        fr = Image.new("RGB", (250, 76), (60, 52, 44)); fd = ImageDraw.Draw(fr)
        fd.rectangle([70, 22, 180, 70], fill=(170, 160, 140)); fd.rectangle([84, 30, 166, 62], outline=(80, 70, 60))
        fd.ellipse([8, 8, 46, 50], fill=(30, 26, 22)); fd.rectangle([14, 44, 40, 76], fill=(30, 26, 22))
        if i == 2: fd.text((60, 4), "증인은 나였다", font=F("serif", 14), fill=(230, 224, 210))
        img.paste(film_grade(fr, 60 + i, 0.8, 3), (55, y))
    t["H01"] = img
    # H02 two tickets
    bg = Image.new("RGB", (W, H), (40, 34, 30))
    for (x, y, rot, s, lines) in ((20, 30, -7, 61, ["3회차  23:30", "7열 7번", "발권 22:08", "(오늘)"]),
                                  (180, 40, 6, 62, ["3회차  23:30", "7열 7번", "발권 1999.3.2", "22:08"])):
        tk = ticket(160, 220, s, lines, stub=False, torn=True).rotate(rot, resample=Image.BICUBIC, expand=True)
        bg.paste(tk, (x, y), tk)
    t["H02"] = bg
    t["H03"] = thumb_typed("H03", "영사 일지 · 11월 23일", ["18:30  1회차    백", "20:40  2회차    백", "23:00  교대     윤  ←", "23:30  3회차    (  )"], base=(224, 220, 206), ruled=True, holes=True, seed=53)
    # H04 / H05 whiteboard (erased line, then raked light)
    for k, raked in (("H04", False), ("H05", True)):
        img = Image.new("RGB", (W, H), (226, 228, 226)); d = ImageDraw.Draw(img)
        d.rectangle([0, 0, W - 1, H - 1], outline=(70, 70, 74), width=8)
        f = F("hand", 26)
        handwrite(d, (26, 24), "오늘의 상영", F("hand", 30), fill=(40, 60, 140), seed=4)
        handwrite(d, (26, 76), "18:30  마지막 열차", f, fill=(30, 30, 40), seed=5)
        handwrite(d, (26, 116), "20:40  겨울의 손님", f, fill=(30, 30, 40), seed=6)
        handwrite(d, (26, 156), "23:30", f, fill=(30, 30, 40), seed=7)
        arr = np.asarray(img, float)
        # smeared eraser cloud on the last title
        yy, xx = np.mgrid[0:H, 0:W]
        cloud = np.exp(-(((xx - 220) / 110) ** 2 + ((yy - 170) / 22) ** 2)) * (0.5 + 0.5 * U.noise(W, H, 2, 9))
        arr = arr * (1 - cloud[..., None] * 0.22) + cloud[..., None] * np.array((170, 172, 178)) * 0.22
        img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
        if raked:
            # dark room, torch at a grazing angle: the pressed strokes catch the light
            arr = np.asarray(img, float) * 0.32
            arr += np.exp(-(((xx - 330) / 220) ** 2 + ((yy - 170) / 120) ** 2))[..., None] * np.array((120, 110, 90))
            img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
            handwrite(d, (112, 156), "증언 — 1998", f, fill=(205, 198, 170), seed=8)
            typewrite(d, (20, 236), "손전등 · 비스듬히", F("mono", 14), fill=(200, 190, 160), seed=9)
        t[k] = img
    # H06 empty can
    img, d = dark_photo(56, glow=((180, 90, 120, (120, 110, 100)),))
    d.ellipse([90, 70, 270, 210], fill=(120, 122, 126), outline=(60, 62, 66), width=4); d.ellipse([120, 98, 240, 182], fill=(70, 70, 74))
    lab = paper2(170, 46, (228, 220, 196), seed=7, age=0.4, crease=False).convert("RGB"); ld = ImageDraw.Draw(lab)
    handwrite(ld, (8, 6), "백도현 · 개인 · 폐관일 상영", F("hand", 17), fill=(20, 24, 48), seed=3)
    lab = lab.rotate(-4, expand=True, fillcolor=(0, 0, 0)); img.paste(lab, (100, 196))
    t["H06"] = img
    # H07 recorder waveform
    img = Image.new("RGB", (W, H), (22, 24, 26)); d = ImageDraw.Draw(img)
    d.rounded_rectangle([20, 20, 340, 250], 14, fill=(48, 50, 54), outline=(90, 92, 96), width=2)
    d.rectangle([40, 44, 320, 150], fill=(16, 30, 22))
    r = random.Random(57)
    for x in range(44, 316, 2):
        a = 4 + r.random() * 6
        if 150 < x < 162: a = 44
        if 220 < x < 300 and (x // 12) % 2 == 0: a = 14 + r.random() * 6
        d.line([(x, 97 - a), (x, 97 + a)], fill=(120, 240, 150))
    f = F("mono", 15)
    d.text((44, 160), "REC  23:11:40", font=f, fill=(255, 120, 110)); d.text((44, 184), "쿵 ↑     구두 소리 →", font=F("sans", 15), fill=(210, 210, 210))
    d.ellipse([280, 196, 316, 232], fill=(150, 30, 30))
    t["H07"] = img
    # H08 contract copy, 'buyer's agent'
    img = paper2(W, H, (220, 208, 180), seed=58, age=0.55, stain=True, crease=True).convert("RGBA"); d = ImageDraw.Draw(img)
    d.rectangle([12, 12, W - 12, H - 12], outline=(80, 60, 44, 160), width=1)
    tt = "매매계약서 (사본)"; fT = F("serifb", 22); d.text(((W - d.textlength(tt, font=fT)) / 2, 22), tt, font=fT, fill=INK)
    d.text(((W - d.textlength("1998. 11. 3.", font=F("serif", 14))) / 2, 52), "1998. 11. 3.", font=F("serif", 14), fill=(70, 58, 50))
    for i, ln in enumerate(["매도인  ○ ○ ○ ……………  (인)", "매수인  윤 ○ ○ (만 17세)", "매수인 대리  백 도 현 ……  (인)", "", "※ 루멘 시네마 부지 매입 1999"]):
        d.text((26, 84 + i * 26), ln, font=F("serif", 15), fill=(60, 50, 44))
    img.alpha_composite(seal("백", 40, 59), (290, 112))
    handwrite(d, (30, 222), "대리 서명 — 부탁받아서", F("hand", 19), fill=(120, 30, 30), seed=7)
    t["H08"] = img.convert("RGB")
    # H09 placeholder (the builder renders the real 1999 photograph)
    img, d = dark_photo(59, base=(60, 54, 46), glow=((180, 120, 140, (90, 80, 60)),))
    for i, x in enumerate((70, 130, 190, 250)):
        d.ellipse([x, 70, x + 34, 108], fill=(30, 26, 22)); d.rectangle([x - 6, 106, x + 40, 220], fill=(36, 30, 26))
    d.ellipse([300, 74, 330, 108], fill=(80, 84, 92)); d.rectangle([294, 106, 336, 220], fill=(44, 46, 52))
    t["H09"] = U.sepia(img, 0.8)
    t["H10"] = thumb_typed("H10", "릴 캔 라벨 — 방문자", ["방문자 — 1987. 호텔", "방문자 — 1998. 호텔", "방문자 — 2009. 식당", "방문자 — 오늘. 극장", "방문자 — (      )"], base=(206, 196, 170), seed=60)
    # N01 newspaper
    img = paper2(W, H, (226, 220, 204), seed=61, age=0.4, crease=False).convert("RGBA"); d = ImageDraw.Draw(img)
    d.text((18, 14), "루멘 시네마, 27년 만에 폐관", font=F("serifb", 22), fill=INK)
    d.text((18, 44), "세 건물 1998년 매수 자금 재조사", font=F("serif", 15), fill=(60, 50, 44))
    d.line([(18, 66), (W - 18, 66)], fill=(60, 50, 44, 200), width=1)
    for i, ln in enumerate(["읍내 유일의 단관 극장이 오늘 밤 마지막", "상영을 끝으로 문을 닫는다. 한편 당국은", "호텔 루멘 매매계약서의 서명자들을 찾고", "있다. 극장 측은 \"무관하다\"고 밝혔다. …", "", "(지역면 · 문화)"]):
        d.text((18, 76 + i * 22), ln, font=F("serif", 14), fill=(50, 44, 40))
    t["N01"] = img.convert("RGB")
    for k, im in t.items():
        im.save(os.path.join(OUT, f"thumb3_{k}.png"))
    print("thumbs", sorted(t))


# ------------------------------------------------------------------ UI props
def ui_props():
    # ending ticket (same frame as receipt: 432x702 drawn from a 480x780 sheet)
    tk = ticket(480, 780, 71, [], stub=True)
    tk.save(os.path.join(OUT, "receipt3.png"))
    # title invitation: a ticket on the 1000x640 frame
    bg = Image.new("RGBA", (1000, 640), (0, 0, 0, 0))
    t = ticket(380, 600, 72, ["초대 · INVITATION", "", "11/23 (폐관일)", "3회차  23:30", "7열 7번", "", "상영은 끝나도", "필름은 남아요.", "", "ARCHIVE No. 00 · EP.03"], stub=True)
    t = t.rotate(-5, resample=Image.BICUBIC, expand=True)
    sh = Image.new("RGBA", t.size, (0, 0, 0, 0)); sh.paste((0, 0, 0, 140), mask=t.split()[3]); sh = sh.filter(ImageFilter.GaussianBlur(10))
    x0 = (1000 - t.width) // 2
    bg.alpha_composite(sh, (x0 + 10, 14)); bg.alpha_composite(t, (x0, 4))
    U.save(bg, "invitation3")
    U.save(U2.stamp2("INVESTIGATION", "수사 개시 · 00:10", RED_INK, 720, 200, -5, 37), "stamp_open3")
    # episode card photo: a cinema frame instead of NO RECORD
    img = Image.new("RGB", (420, 300), (20, 16, 14)); d = ImageDraw.Draw(img)
    for r in range(6):
        y = 150 + r * 22; w = 120 + r * 40
        for k in range(10):
            x = 210 - w / 2 + k * w / 10
            d.rectangle([x + 2, y, x + w / 10 - 3, y + 14], fill=(70 + r * 6, 18, 22))
    d.rectangle([120, 26, 300, 124], fill=(214, 208, 190))
    d.rectangle([116, 22, 304, 128], outline=(10, 10, 10), width=4)
    d.text((158, 62), "THE  END ?", font=F("display", 22), fill=(40, 34, 30))
    img = film_grade(img, 73, 0.4, 10)
    d = ImageDraw.Draw(img)
    for x in range(26, 400, 34):
        d.rounded_rectangle([x, 4, x + 16, 10], 2, fill=(10, 10, 10)); d.rounded_rectangle([x, 290, x + 16, 296], 2, fill=(10, 10, 10))
    img.save(os.path.join(OUT, "ep_03.png"))
    print("ui props")


# ------------------------------------------------------------------ world textures
def world_textures():
    posters = [("마지막 열차", "THE LAST TRAIN", (40, 60, 90), 81), ("겨울의 손님", "THE WINTER GUEST", (120, 40, 36), 82), ("증언 — 1998", "TESTIMONY", (30, 28, 26), 83)]
    for i, (kr, en, col, s) in enumerate(posters):
        w, h = 512, 732
        rng = np.random.default_rng(s)
        arr = np.ones((h, w, 3)) * np.array(col, float)
        yy, xx = np.mgrid[0:h, 0:w]
        arr *= (0.6 + 0.6 * np.exp(-(((xx - w * 0.5) / 260) ** 2 + ((yy - h * 0.38) / 300) ** 2)))[..., None]
        arr += (U.noise(w, h, 3, s)[..., None] - 0.5) * 30
        img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
        if i == 0:
            for k in range(7): d.rectangle([60 + k * 60, 360, 104 + k * 60, 420], fill=(230, 200, 120))
            d.rectangle([40, 420, 472, 432], fill=(20, 20, 24))
        elif i == 1:
            d.ellipse([170, 150, 340, 320], fill=(236, 228, 214)); d.rectangle([150, 320, 360, 520], fill=(30, 22, 20))
            for _ in range(140):
                x, y = rng.uniform(0, w), rng.uniform(0, h); d.ellipse([x, y, x + 3, y + 3], fill=(240, 240, 250))
        else:
            d.rectangle([110, 170, 400, 520], fill=(200, 190, 168)); d.line([(130, 470), (380, 470)], fill=(40, 30, 28), width=2)
            d.text((140, 220), "매매계약서", font=F("serifb", 40), fill=(40, 30, 28))
        fT = F("display", 52); fE = F("mono", 20)
        d.text(((w - d.textlength(kr, font=fT)) / 2, 560), kr, font=fT, fill=(240, 232, 214))
        d.text(((w - d.textlength(en, font=fE)) / 2, 630), en, font=fE, fill=(220, 210, 190))
        d.text(((w - d.textlength("LUMEN CINEMA", font=F("mono", 16))) / 2, 680), "LUMEN CINEMA", font=F("mono", 16), fill=(200, 180, 150))
        img = film_grade(img, s, 0.25, 4)
        img.save(os.path.join(TEX, f"T_Poster_{i + 1}.png"))
    # schedule board A (before 23:20: the last title in a different hand) and B (erased)
    for k in ("A", "B"):
        w, h = 640, 400
        img = Image.new("RGB", (w, h), (232, 234, 232)); d = ImageDraw.Draw(img)
        arr = np.asarray(img, float) * (0.96 + 0.04 * U.noise(w, h, 4, 3)[..., None])
        img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
        handwrite(d, (36, 26), "오늘의 상영 · 폐관일", F("hand", 52), fill=(40, 60, 150), seed=1)
        handwrite(d, (36, 120), "18:30   마지막 열차", F("hand", 46), fill=(30, 30, 40), seed=2)
        handwrite(d, (36, 200), "20:40   겨울의 손님", F("hand", 46), fill=(30, 30, 40), seed=3)
        handwrite(d, (36, 280), "23:30", F("hand", 46), fill=(30, 30, 40), seed=4)
        if k == "A":
            handwrite(d, (200, 278), "증언 — 1998", F("hand", 50), fill=(150, 30, 30), seed=5, slant=0.05)
        else:
            arr = np.asarray(img, float); yy, xx = np.mgrid[0:h, 0:w]
            cloud = np.exp(-(((xx - 380) / 190) ** 2 + ((yy - 310) / 40) ** 2)) * (0.4 + 0.6 * U.noise(w, h, 2, 9))
            arr = arr * (1 - cloud[..., None] * 0.25) + cloud[..., None] * np.array((190, 160, 165)) * 0.25
            img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
        img.save(os.path.join(TEX, f"T_Schedule_{k}.png"))
    print("world textures")


# ------------------------------------------------------------------ screen frames (ScreenPlayer)
def screen_frames():
    w, h = 1024, 576
    def blank(seed, lum=12):
        return Image.new("RGB", (w, h), (lum, lum - 1, lum - 2))
    # idle white light with dust
    img = Image.new("RGB", (w, h), (196, 192, 180)); U2  # noqa
    film_grade(img, 90, 0.2, 18, -0.15).save(os.path.join(SCR, "scr_idle.png"))
    # leader 3-2-1
    for n in (3, 2, 1):
        img = Image.new("RGB", (w, h), (150, 146, 136)); d = ImageDraw.Draw(img)
        cx, cy = w // 2, h // 2
        d.ellipse([cx - 230, cy - 230, cx + 230, cy + 230], outline=(30, 30, 30), width=8)
        d.ellipse([cx - 190, cy - 190, cx + 190, cy + 190], outline=(30, 30, 30), width=4)
        d.line([(cx, 0), (cx, h)], fill=(40, 40, 40), width=4); d.line([(0, cy), (w, cy)], fill=(40, 40, 40), width=4)
        d.pieslice([cx - 600, cy - 600, cx + 600, cy + 600], -90, -90 + (4 - n) * 110, fill=(110, 106, 98))
        fT = F("display", 260); s = str(n)
        d.text((cx - d.textlength(s, font=fT) / 2, cy - 170), s, font=fT, fill=(20, 20, 20))
        film_grade(img, 91 + n, 0.3, 20).save(os.path.join(SCR, f"scr_lead_{n}.png"))
    # untitled title card: an empty title frame
    img = blank(1, 14); d = ImageDraw.Draw(img)
    d.rectangle([w * 0.25, h * 0.4, w * 0.75, h * 0.56], outline=(170, 160, 140), width=3)
    d.text((w * 0.5 - 160, h * 0.66), "루멘 시네마 제공 · 1998", font=F("serif", 28), fill=(150, 140, 120))
    film_grade(img, 95, 0.4, 16).save(os.path.join(SCR, "scr_untitled.png"))
    # fallback hall / seat frames (the builder overwrites them with renders of the real auditorium)
    for name, seed in (("scr_hall", 96), ("scr_hall77", 97)):
        img = blank(seed, 18); d = ImageDraw.Draw(img)
        for r in range(8):
            y = 250 + r * 38; ww = 300 + r * 90
            for k in range(10):
                x = w / 2 - ww / 2 + k * ww / 10
                if name == "scr_hall77" and r == 6 and k == 6:
                    continue
                d.rectangle([x + 3, y, x + ww / 10 - 4, y + 26], fill=(90, 26, 30))
        if name == "scr_hall77":
            x = w / 2 - (300 + 6 * 90) / 2 + 6 * (300 + 6 * 90) / 10
            d.rectangle([x + 3, 250 + 6 * 38, x + (300 + 540) / 10 - 4, 250 + 6 * 38 + 26], outline=(200, 190, 170), width=2)
        film_grade(img, seed, 0.6, 14).save(os.path.join(SCR, name + ".png"))
    # freeze frame: the booth window from the hall, a slumped silhouette in it
    img = blank(5, 8); d = ImageDraw.Draw(img)
    for r in range(5):
        y = 380 + r * 40; ww = 700 + r * 120
        for k in range(10):
            x = w / 2 - ww / 2 + k * ww / 10; d.rectangle([x + 4, y, x + ww / 10 - 4, y + 28], fill=(30, 12, 14))
    d.rectangle([w / 2 - 110, 110, w / 2 + 110, 230], fill=(190, 180, 150))
    d.polygon([(w / 2 - 80, 230), (w / 2 + 30, 170), (w / 2 + 60, 190), (w / 2 - 40, 230)], fill=(16, 12, 10))
    d.ellipse([w / 2 + 20, 150, w / 2 + 70, 196], fill=(16, 12, 10))
    arr = np.asarray(img, float); yy, xx = np.mgrid[0:h, 0:w]
    arr += np.exp(-(((xx - w / 2) / 160) ** 2 + ((yy - 170) / 110) ** 2))[..., None] * np.array((60, 50, 30))
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    film_grade(img, 98, 0.5, 24).save(os.path.join(SCR, "scr_freeze.png"))
    # HE1: hotel lobby / diner table 7 with the back of a figure (the player) in the foreground
    for name, src, seed in (("scr_he_hotel", "P_GroupPhoto_A.png", 99), ("scr_he_diner", "P_DinerPhoto_A.png", 100)):
        p = os.path.join(TEX, src)
        img = Image.open(p).convert("RGB").resize((w, h)) if os.path.exists(p) else blank(seed, 30)
        img = img.filter(ImageFilter.GaussianBlur(1.2))
        d = ImageDraw.Draw(img)
        d.ellipse([w * 0.62, h * 0.42, w * 0.74, h * 0.64], fill=(8, 8, 8))
        d.rounded_rectangle([w * 0.55, h * 0.6, w * 0.81, h * 1.1], 60, fill=(8, 8, 8))
        film_grade(img, seed, 0.85, 22, -0.1).save(os.path.join(SCR, name + ".png"))
    # HE4 end card
    img = blank(6, 10); d = ImageDraw.Draw(img)
    for i, (ln, fs) in enumerate((("방문 기록이 수정되었습니다.", 44), ("다음 상영 : ???", 34))):
        fT = F("serif", fs); d.text((w / 2 - d.textlength(ln, font=fT) / 2, h * 0.4 + i * 70), ln, font=fT, fill=(220, 210, 190))
    film_grade(img, 101, 0.4, 16).save(os.path.join(SCR, "scr_end.png"))
    print("screen frames")


# ------------------------------------------------------------------ audio (numpy only)
SR = 44100


def _lp(x, fc):
    a = math.exp(-2 * math.pi * fc / SR); y = np.empty_like(x); s = 0.0
    for i in range(len(x)):
        s = (1 - a) * x[i] + a * s; y[i] = s
    return y


def _save(name, x, peak=0.6):
    x = np.asarray(x, float); x = x / (np.abs(x).max() + 1e-9) * peak
    with wave.open(os.path.join(AUDIO, name + ".wav"), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((x * 32767).astype(np.int16).tobytes())


def audio():
    rng = np.random.default_rng(303)
    # projector: 24 fps shutter clatter + motor hum, 4 s seamless loop
    dur = 4.0; n = int(dur * SR); tt = np.arange(n) / SR
    x = np.sin(2 * np.pi * 50 * tt) * 0.12 + np.sin(2 * np.pi * 100 * tt) * 0.06
    click = np.zeros(n); L = int(0.012 * SR)
    burst = rng.standard_normal(L) * np.exp(-np.linspace(0, 6, L))
    for k in range(int(dur * 24)):
        s = int(k * SR / 24); click[s:s + L] += burst * (0.8 + 0.2 * rng.random())
    hiss = rng.standard_normal(n) * 0.03
    x = x + click * 0.35 + hiss
    _save("sfx_projector_loop", x, 0.5)
    # film snap: whip + flapping tail
    dur = 2.2; n = int(dur * SR); tt = np.arange(n) / SR
    x = np.zeros(n); L = int(0.05 * SR)
    x[:L] += rng.standard_normal(L) * np.exp(-np.linspace(0, 8, L))
    for k in range(30):
        s = int((0.08 + k * 0.06 * (1 + k * 0.03)) * SR)
        if s + 400 < n: x[s:s + 400] += rng.standard_normal(400) * np.exp(-np.linspace(0, 6, 400)) * (1 - k / 30)
    _save("sfx_film_snap", x, 0.7)
    # audience murmur loop: band-limited babble with slow swells, 10 s
    dur = 10.0; n = int(dur * SR); tt = np.arange(n) / SR
    noise = rng.standard_normal(n)
    babble = _lp(noise, 900) - _lp(noise, 180)
    swell = 0.6 + 0.4 * np.sin(2 * np.pi * tt / dur) ** 2
    syl = 0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 3.1 * tt + np.sin(2 * np.pi * 0.7 * tt)))
    x = babble * swell * syl
    fade = int(0.5 * SR); x[:fade] *= np.linspace(0, 1, fade); x[-fade:] *= np.linspace(1, 0, fade)
    _save("amb_audience_loop", x, 0.35)
    print("audio")


if __name__ == "__main__":
    thumbs()
    ui_props()
    world_textures()
    screen_frames()
    if "--no-audio" not in sys.argv:
        audio()
