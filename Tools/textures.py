"""Procedural textures for Hotel Lumen. python3 textures.py <out_dir>"""
import math, os, sys, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = sys.argv[1] if len(sys.argv) > 1 else "tex"
os.makedirs(OUT, exist_ok=True)
SANS = "/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc"
SERIF = "/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc"
SERIF_R = "/usr/share/fonts/opentype/noto/NotoSerifCJK-Regular.ttc"
KR = 1  # KR face index in the TTC


def font(path, size):
    return ImageFont.truetype(path, size, index=KR)


def noise(w, h, scale=1.0, seed=0):
    rng = np.random.default_rng(seed)
    n = rng.random((h, w))
    img = Image.fromarray((n * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(scale))
    return np.asarray(img) / 255.0


def save(img, name):
    img.save(os.path.join(OUT, name + ".png"))


def wallpaper():
    S = 512
    base = np.array([28, 52, 42], float)
    img = Image.new("RGB", (S, S), tuple(base.astype(int)))
    d = ImageDraw.Draw(img)
    gold = (78, 86, 58)
    for cx in (0, S // 2, S):
        for cy in (0, S // 2, S):
            for r in range(6):
                rr = 40 + r * 14
                d.ellipse([cx - rr * 0.6, cy - rr, cx + rr * 0.6, cy + rr], outline=gold, width=3)
            d.polygon([(cx, cy - 30), (cx + 18, cy), (cx, cy + 30), (cx - 18, cy)], fill=gold)
    for x in range(0, S, 64):
        d.line([(x + 32, 0), (x + 32, S)], fill=(34, 60, 48), width=2)
    arr = np.asarray(img, float) * (0.85 + 0.25 * noise(S, S, 2, 1)[..., None])
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "T_Wallpaper")


def carpet():
    S = 512
    arr = np.zeros((S, S, 3))
    arr[:] = (92, 14, 18)
    img = Image.fromarray(arr.astype(np.uint8))
    d = ImageDraw.Draw(img)
    gold = (150, 110, 50)
    for k in range(2):
        o = k * S // 2
        d.rectangle([o + 40, 40, o + S // 2 - 40, S - 40], outline=gold, width=4)
    for cx in (S // 4, 3 * S // 4):
        for cy in (S // 4, 3 * S // 4):
            d.regular_polygon((cx, cy, 46), 8, outline=gold, width=4)
            d.regular_polygon((cx, cy, 18), 4, fill=(60, 8, 12))
    arr = np.asarray(img, float) * (0.75 + 0.4 * noise(S, S, 0.6, 2)[..., None])
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "T_Carpet")


def lobby_tile():
    S = 512
    n = noise(S, S, 6, 3)
    arr = np.zeros((S, S, 3))
    t = S // 4
    for i in range(4):
        for j in range(4):
            dark = (i + j) % 2
            col = np.array((30, 28, 28)) if dark else np.array((200, 190, 168))
            arr[j * t:(j + 1) * t, i * t:(i + 1) * t] = col
    veins = noise(S, S, 8, 4)
    arr *= (0.85 + 0.3 * n[..., None])
    arr += (np.abs(np.sin(veins * 60)) > 0.985)[..., None] * 18
    arr[::t, :] = (90, 80, 60); arr[:, ::t] = (90, 80, 60)
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "T_LobbyTile")


def wood_floor():
    S = 512
    rng = random.Random(5)
    arr = np.zeros((S, S, 3))
    g = noise(S, S, 1.2, 6)
    for row in range(8):
        y0 = row * 64
        tone = rng.uniform(0.75, 1.1)
        for y in range(y0, y0 + 64):
            arr[y, :] = np.array((86, 52, 30)) * tone
        off = rng.randint(0, 300)
        arr[y0:y0 + 2, :] = (30, 18, 10)
        for x in (off % S, (off + 256) % S):
            arr[y0:y0 + 64, x:x + 2] = (30, 18, 10)
    stripe = (np.sin(np.arange(S) / 3.0 + g * 8) * 0.08)[..., None]
    arr = arr * (0.9 + stripe + 0.15 * g[..., None])
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "T_WoodFloor")


def plaster():
    S = 256
    n = noise(S, S, 2, 7)
    arr = np.stack([n * 30 + 150, n * 28 + 140, n * 24 + 122], -1)
    save(Image.fromarray(arr.astype(np.uint8)), "T_Ceiling")


def wainscot():
    S = 512
    img = Image.new("RGB", (S, S), (58, 34, 20))
    d = ImageDraw.Draw(img)
    for x in (16, 272):
        d.rectangle([x, 40, x + 224, S - 40], outline=(36, 20, 12), width=10)
        d.rectangle([x + 14, 54, x + 210, S - 54], outline=(80, 50, 30), width=3)
    arr = np.asarray(img, float) * (0.85 + 0.2 * noise(S, S, 1, 8)[..., None])
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "T_Wainscot")


def window_night():
    S = 256
    rng = np.random.default_rng(9)
    arr = np.zeros((S, S, 3)); arr[:] = (8, 12, 22)
    for _ in range(140):
        x = rng.integers(0, S); y = rng.integers(0, S); L = rng.integers(8, 40)
        arr[y:y + L, x] += 40
    arr += noise(S, S, 6, 10)[..., None] * 18
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "T_WindowRain")


def sepia(arr):
    g = arr.mean(-1, keepdims=True)
    return np.concatenate([g * 1.07, g * 0.92, g * 0.72], -1)


def group_photo(with_stranger):
    W, H = 800, 600
    img = Image.new("RGB", (W, H), (120, 110, 95))
    d = ImageDraw.Draw(img)
    # facade
    d.rectangle([0, 0, W, 380], fill=(150, 140, 120))
    for i in range(6):
        x = 40 + i * 125
        d.rectangle([x, 60, x + 70, 160], fill=(70, 66, 60))
        d.rectangle([x, 210, x + 70, 310], fill=(70, 66, 60))
    d.rectangle([310, 220, 490, 380], fill=(55, 50, 45))  # entrance
    d.rectangle([250, 170, 550, 205], fill=(90, 82, 70))
    d.text((282, 168), "HOTEL LUMEN", fill=(220, 210, 190), font=font(SERIF, 30))
    d.rectangle([0, 380, W, H], fill=(105, 98, 88))
    people = [(200, 1.0), (320, 1.05), (460, 0.98), (590, 0.92)]
    if with_stranger:
        people.append((715, 1.08))
    for i, (x, s) in enumerate(people):
        pale = with_stranger and i == 4
        body = (35, 32, 30) if not pale else (25, 25, 28)
        skin = (180, 160, 140) if not pale else (225, 222, 218)
        top = 330 - 70 * s
        d.polygon([(x - 50 * s, top + 78 * s), (x + 50 * s, top + 78 * s), (x + 60 * s, 600), (x - 60 * s, 600)], fill=body)
        d.rectangle([x - 9 * s, top + 60 * s, x + 9 * s, top + 82 * s], fill=skin)
        d.ellipse([x - 30 * s, top, x + 30 * s, top + 72 * s], fill=skin)
        d.chord([x - 32 * s, top - 6, x + 32 * s, top + 40 * s], 180, 360, fill=(20, 18, 16))
        if pale:  # no face features: just dark eye sockets
            d.ellipse([x - 16, top + 30, x - 5, top + 40], fill=(40, 40, 40))
            d.ellipse([x + 5, top + 30, x + 16, top + 40], fill=(40, 40, 40))
    arr = sepia(np.asarray(img, float))
    arr = arr * (0.8 + 0.35 * noise(W, H, 0.8, 11)[..., None])
    yy, xx = np.mgrid[0:H, 0:W]
    vig = 1 - 0.55 * (((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
    arr *= np.clip(vig, 0.2, 1)[..., None]
    im = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(im)
    d.text((24, H - 46), "1998. 11. 호텔 루멘 직원 일동", fill=(235, 225, 200), font=font(SERIF_R, 24))
    save(im, "P_GroupPhoto_B" if with_stranger else "P_GroupPhoto_A")


def plate(text, name, w=256, h=128, sub=None):
    img = Image.new("RGB", (w, h), (40, 26, 16))
    d = ImageDraw.Draw(img)
    d.rectangle([4, 4, w - 5, h - 5], outline=(190, 150, 80), width=4)
    f = font(SERIF, int(h * (0.45 if sub is None else 0.36)))
    tw = d.textlength(text, font=f)
    d.text(((w - tw) / 2, h * (0.18 if sub is None else 0.1)), text, fill=(220, 180, 100), font=f)
    if sub:
        f2 = font(SANS, int(h * 0.16))
        tw = d.textlength(sub, font=f2)
        d.text(((w - tw) / 2, h * 0.64), sub, fill=(200, 170, 110), font=f2)
    save(img, name)


def hotel_sign():
    w, h = 1024, 232
    img = Image.new("RGB", (w, h), (30, 18, 10))
    d = ImageDraw.Draw(img)
    f = font(SERIF, 110)
    t = "HOTEL LUMEN"
    d.text(((w - d.textlength(t, font=f)) / 2, 8), t, fill=(214, 172, 92), font=f)
    f2 = font(SERIF_R, 34)
    t2 = "호텔 루멘 · SINCE 1987"
    d.text(((w - d.textlength(t2, font=f2)) / 2, 160), t2, fill=(190, 150, 90), font=f2)
    save(img, "T_HotelSign")


def notice():
    w, h = 600, 840
    img = Image.new("RGB", (w, h), (228, 220, 198))
    d = ImageDraw.Draw(img)
    d.rectangle([20, 20, w - 20, h - 20], outline=(60, 40, 30), width=4)
    f = font(SERIF, 52)
    t = "영업 종료 안내"
    d.text(((w - d.textlength(t, font=f)) / 2, 70), t, fill=(40, 20, 15), font=f)
    body = ["호텔 루멘은 1987년 개관 이래", "많은 분들의 사랑을 받아 왔습니다.", "",
            "소유권 이전에 따라", "오늘 밤을 마지막으로", "영업을 종료합니다.", "",
            "마지막 밤을 함께해 주신", "모든 방문자께 감사드립니다.", "", "— 지배인 한서진"]
    f2 = font(SERIF_R, 30)
    y = 200
    for line in body:
        d.text(((w - d.textlength(line, font=f2)) / 2, y), line, fill=(50, 30, 25), font=f2)
        y += 48
    arr = np.asarray(img, float) * (0.88 + 0.15 * noise(w, h, 1.5, 12)[..., None])
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "T_Notice")


def blood_decal():
    S = 256
    rng = np.random.default_rng(13)
    a = np.zeros((S, S))
    yy, xx = np.mgrid[0:S, 0:S]
    for _ in range(9):
        cx, cy = rng.normal(S / 2, 30, 2)
        r = rng.uniform(15, 55)
        a = np.maximum(a, np.clip(1 - np.hypot(xx - cx, yy - cy) / r, 0, 1))
    a = np.clip(a * 2.2, 0, 1) * (0.7 + 0.3 * noise(S, S, 2, 14))
    rgba = np.zeros((S, S, 4)); rgba[..., 0] = 70; rgba[..., 1] = 6; rgba[..., 2] = 6
    rgba[..., 3] = a * 210
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(os.path.join(OUT, "T_StainDecal.png"))


def dust_ring():
    """Clean ring on a dusty shelf where the ornament used to stand (H03)."""
    S = 256
    yy, xx = np.mgrid[0:S, 0:S]
    r = np.hypot(xx - S / 2, yy - S / 2)
    dust = 0.55 + 0.25 * noise(S, S, 1, 15)
    a = np.where(r < 70, 0.0, dust)
    a = np.where(r > 120, dust * np.clip(1 - (r - 120) / 8, 0, 1), a)
    rgba = np.zeros((S, S, 4)); rgba[..., :3] = (170, 160, 140); rgba[..., 3] = a * 200
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(os.path.join(OUT, "T_DustRing.png"))


def indicator(label, name, arrow):
    W, H = 256, 128
    img = Image.new("RGB", (W, H), (14, 10, 8))
    d = ImageDraw.Draw(img)
    f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf", 78)
    glow = Image.new("RGB", (W, H), (0, 0, 0)); g = ImageDraw.Draw(glow)
    g.text((38, 18), label, font=f, fill=(255, 150, 50))
    g.polygon([(206, 40), (226, 76), (186, 76)] if arrow > 0 else [(186, 52), (226, 52), (206, 88)], fill=(255, 150, 50))
    img = Image.blend(img, glow.filter(ImageFilter.GaussianBlur(6)), 0.6)
    img.paste(glow, (0, 0), glow.convert("L"))
    save(img, name)


def cab_wall():
    S = 256
    base = np.array([150, 112, 62], float)
    n = noise(S, 4, 0.0, 31)
    stripes = np.repeat(np.asarray(Image.fromarray((n * 255).astype(np.uint8)).resize((S, S), Image.BILINEAR)) / 255.0, 1, 0)
    arr = base * (0.75 + 0.35 * stripes[..., None])
    arr[:, ::64] *= 0.55  # panel seams
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), "T_CabWall")


def painting(name, kind):
    W, H = 512, 384
    yy, xx = np.mgrid[0:H, 0:W] / np.array([H, W])[:, None, None]
    rng = np.random.default_rng(hash(name) % 1000)
    if kind == "lighthouse":
        sky = np.stack([30 + 40 * yy, 40 + 50 * yy, 52 + 40 * yy], -1)
        sea = (yy > 0.62)[..., None]
        arr = np.where(sea, np.stack([18 + 30 * (1 - yy), 32 + 34 * (1 - yy), 38 + 30 * (1 - yy)], -1), sky)
        img = Image.fromarray(arr.astype(np.uint8)); d = ImageDraw.Draw(img)
        d.polygon([(300, 236), (512, 190), (512, 384), (260, 384)], fill=(26, 24, 22))
        d.polygon([(380, 205), (398, 205), (404, 96), (374, 96)], fill=(176, 160, 128))
        for y0 in (130, 170): d.rectangle([370, y0, 408, y0 + 12], fill=(110, 40, 36))
        d.rectangle([376, 78, 402, 96], fill=(240, 200, 120))
        d.polygon([(372, 78), (406, 78), (389, 62)], fill=(40, 34, 30))
        beam = Image.new("L", (W, H)); bd = ImageDraw.Draw(beam)
        bd.polygon([(389, 86), (0, 40), (0, 120)], fill=90)
        img = Image.composite(Image.new("RGB", (W, H), (230, 200, 140)), img, beam.filter(ImageFilter.GaussianBlur(14)))
        d = ImageDraw.Draw(img)
        for i in range(60):
            x = rng.integers(0, 300); y = rng.integers(245, 384)
            d.line([(x, y), (x + rng.integers(10, 40), y)], fill=(70, 86, 90), width=1)
    else:  # hotel facade at dusk
        sky = np.stack([70 + 60 * yy, 56 + 40 * yy, 60 + 20 * yy], -1)
        img = Image.fromarray(sky.astype(np.uint8)); d = ImageDraw.Draw(img)
        d.rectangle([120, 90, 392, 384], fill=(58, 44, 38))
        d.polygon([(110, 92), (402, 92), (256, 40)], fill=(40, 30, 28))
        for r in range(5):
            for c in range(6):
                x0 = 140 + c * 42; y0 = 120 + r * 48
                lit = rng.random() < 0.35
                d.rectangle([x0, y0, x0 + 22, y0 + 28], fill=(230, 180, 100) if lit else (30, 28, 30))
        d.rectangle([232, 330, 280, 384], fill=(200, 150, 80))
        d.rectangle([0, 360, 512, 384], fill=(30, 26, 24))
    arr = np.asarray(img).astype(float)
    arr = arr * (0.85 + 0.3 * noise(W, H, 1.5, 3)[..., None])  # brush texture
    arr = np.asarray(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).filter(ImageFilter.ModeFilter(5)).filter(ImageFilter.SMOOTH)).astype(float)
    arr = arr * np.array([1.05, 0.97, 0.85])  # varnish yellowing
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), name)


def dust_mote():
    S = 64
    yy, xx = np.mgrid[0:S, 0:S]
    r = np.hypot(xx - S / 2, yy - S / 2) / (S / 2)
    a = np.clip(1 - r, 0, 1) ** 2
    rgba = np.zeros((S, S, 4)); rgba[..., :3] = 255; rgba[..., 3] = a * 255
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(os.path.join(OUT, "T_Mote.png"))


def light_spill():
    """Soft blue strip of light leaking under a door."""
    W, H = 256, 64
    yy, xx = np.mgrid[0:H, 0:W]
    a = np.exp(-((yy - 0) / 30.0) ** 2) * np.clip(np.minimum(xx, W - xx) / 40.0, 0, 1)
    rgba = np.zeros((H, W, 4)); rgba[..., 0] = 150; rgba[..., 1] = 180; rgba[..., 2] = 255; rgba[..., 3] = a * 200
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(os.path.join(OUT, "T_LightSpill.png"))


def rain_streaks():
    """Tileable droplets + running streaks (RGBA, additive on glass)."""
    W, H = 256, 512
    rng = np.random.default_rng(77)
    a = np.zeros((H, W))
    for i in range(90):
        x = rng.integers(0, W); y0 = rng.integers(0, H); L = rng.integers(20, 160)
        wob = rng.uniform(0, 6)
        for k in range(L):
            yy = (y0 + k) % H; xx = int(x + math.sin(k * 0.08 + wob) * 1.5) % W
            a[yy, xx] = max(a[yy, xx], 0.5 * (k / L))
        r = rng.integers(2, 4); yy = (y0 + L) % H
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                if dx * dx + dy * dy <= r * r: a[(yy + dy) % H, (x + dx) % W] = 0.85
    for i in range(500):
        x = rng.integers(0, W); y = rng.integers(0, H); a[y, x] = max(a[y, x], rng.uniform(0.3, 0.8))
    a = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.7))) / 255.0
    rgba = np.zeros((H, W, 4)); rgba[..., 0] = 190; rgba[..., 1] = 205; rgba[..., 2] = 225; rgba[..., 3] = np.clip(a * 1.6, 0, 1) * 255
    Image.fromarray(rgba.astype(np.uint8), "RGBA").save(os.path.join(OUT, "T_RainStreaks.png"))


if __name__ == "__main__":
    wallpaper(); carpet(); lobby_tile(); wood_floor(); plaster(); wainscot(); window_night()
    group_photo(False); group_photo(True)
    for n in ("201", "202", "203", "204"):
        plate(n, "T_Plate_" + n)
    plate("사무실", "T_Plate_Office", sub="STAFF ONLY")
    plate("린넨실", "T_Plate_Linen", sub="STAFF ONLY")
    plate("비상계단", "T_Plate_Stairs", sub="SERVICE")
    plate("라운지", "T_Plate_Lounge", sub="LOUNGE")
    plate("???", "T_Plate_Unknown", sub="ARCHIVE")
    hotel_sign(); notice(); blood_decal(); dust_ring()
    indicator("1F", "T_Ind_1F", -1); indicator("2F", "T_Ind_2F", 1); cab_wall()
    painting("T_Painting_Lighthouse", "lighthouse"); painting("T_Painting_Hotel", "hotel"); dust_mote(); light_spill(); rain_streaks()
    print("textures ok")
