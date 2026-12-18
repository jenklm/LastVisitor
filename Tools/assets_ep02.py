"""EP.02 「마지막 주문」 2D assets: snowy window texture, evidence thumbnails (thumb2_*), diner receipt, audio.
python3 Tools/assets_ep02.py
"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ui_assets as U
import ui_assets2 as U2
from ui_assets import OUT, F
from ui_assets2 import paper2, typewrite, handwrite, thumb_typed, thumb_hand, seal, INK, TYPE_INK

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project")
TEX = os.path.join(ROOT, "Art", "Textures")
AUDIO = os.path.join(ROOT, "Resources", "Audio")


# ------------------------------------------------------------------ window with snow
def window_snow():
    S = 512
    rng = np.random.default_rng(21)
    arr = np.zeros((S, S, 3)); arr[:] = (6, 9, 16)
    # distant road lamp bokeh + faint neon red reflection on the glass
    yy, xx = np.mgrid[0:S, 0:S]
    for (cx, cy, r, col) in ((120, 300, 70, (120, 90, 40)), (400, 330, 50, (70, 60, 40)), (300, 120, 160, (40, 12, 14))):
        g = np.exp(-((xx - cx) ** 2 + (yy - cy) ** 2) / (2 * r * r))
        arr += g[..., None] * np.array(col)
    # falling snow: streaks (motion) and soft flakes at several depths
    for _ in range(260):
        x = rng.integers(0, S); y = rng.integers(0, S); L = rng.integers(3, 14); b = rng.uniform(60, 190)
        for k in range(L):
            yy2 = (y + k) % S; xx2 = int(x + k * 0.35) % S
            arr[yy2, xx2] += b * (1 - k / L)
    flakes = np.zeros((S, S))
    for _ in range(90):
        x = rng.integers(0, S); y = rng.integers(0, S); r = rng.uniform(1.5, 4.5)
        g = np.exp(-((xx - x) ** 2 + (yy - y) ** 2) / (2 * r * r)); flakes += g * rng.uniform(0.4, 1.0)
    arr += (flakes * 170)[..., None]
    # frost at the bottom and corners, snow piled on the outside sill
    frost = np.clip((yy - S * 0.62) / (S * 0.38), 0, 1) ** 2.2 * 0.9
    corner = np.exp(-((xx) ** 2 + (yy - S) ** 2) / (2 * 150 ** 2)) + np.exp(-((xx - S) ** 2 + (yy - S) ** 2) / (2 * 150 ** 2))
    fr = np.clip(frost + corner * 0.8, 0, 1)
    fr_n = fr * (0.7 + 0.3 * U.noise(S, S, 4, 9))
    arr = arr * (1 - fr_n[..., None] * 0.85) + fr_n[..., None] * np.array((205, 214, 228))
    arr += (U.noise(S, S, 3, 10)[..., None] - 0.5) * 10
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))
    img.save(os.path.join(TEX, "T_WindowSnow.png"))


# ------------------------------------------------------------------ thumbnails
def thumb_receipt(no, lines, reissue=False, seed=31):
    w, h = 360, 270
    img = paper2(w, h, (238, 236, 230), seed=seed, age=0.06, crease=False, foxing=False, stain=False).convert("RGBA")
    arr = np.asarray(img, float); yy = np.arange(h)[:, None]
    arr[..., :3] *= (1 - 0.03 * (np.sin(yy * 1.9) > 0.6))[..., None]
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA"); d = ImageDraw.Draw(img)
    f = F("mono", 15); fT = F("display", 22)
    tt = "LUMEN DINER"; d.text(((w - d.textlength(tt, font=fT)) / 2, 14), tt, font=fT, fill=(50, 48, 52))
    typewrite(d, (40, 46), f"NO. {no}   TABLE 7" if not reissue else f"NO. {no}  *REISSUE*  TBL 7", f, fill=(60, 58, 62), seed=seed, jitter=0.3, fade=0.5)
    typewrite(d, (40, 66), "- - - - - - - - - - - - - - - - - - -", f, fill=(80, 78, 82), seed=seed + 1, jitter=0.2)
    y = 90
    for ln in lines:
        typewrite(d, (40, y), ln, f, fill=(50, 48, 52), seed=seed + y, jitter=0.35, fade=0.45); y += 24
    typewrite(d, (40, h - 54), "- - - - - - - - - - - - - - - - - - -", f, fill=(80, 78, 82), seed=seed + 2, jitter=0.2)
    typewrite(d, (40, h - 32), "THANK YOU · 24H", f, fill=(90, 88, 92), seed=seed + 3, jitter=0.3, fade=0.6)
    # torn top edge
    m = Image.new("L", (w, h), 255); dm = ImageDraw.Draw(m); r = random.Random(seed)
    dm.polygon([(0, 0)] + [(x, r.uniform(0, 8)) for x in range(0, w + 1, 7)] + [(w, 0)], fill=0)
    out = np.asarray(img).copy(); out[..., 3] = (out[..., 3] * (np.asarray(m, float) / 255)).astype(np.uint8)
    bg = Image.new("RGB", (w, h), (52, 46, 44)); bg.paste(Image.fromarray(out, "RGBA"), (0, 0), Image.fromarray(out, "RGBA"))
    return bg


def thumb_photo_dark(title, seed, snow=False):
    w, h = 360, 270
    rng = np.random.default_rng(seed)
    arr = np.zeros((h, w, 3)); arr[:] = (18, 20, 26)
    yy, xx = np.mgrid[0:h, 0:w]
    arr += np.exp(-((xx - 250) ** 2 + (yy - 60) ** 2) / (2 * 90 ** 2))[..., None] * np.array((110, 80, 40))
    if snow:
        arr[yy > 170] = arr[yy > 170] * 0.3 + np.array((200, 206, 218)) * 0.7
        for _ in range(120):
            x = rng.integers(0, w); y = rng.integers(0, h); arr[y, x] += 150
    arr += (U.noise(w, h, 5, seed)[..., None] - 0.5) * 24
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8))
    d = ImageDraw.Draw(img)
    return img, d


def thumbs():
    t = {}
    t["H01"] = thumb_receipt("0417", ["01:12  해장국 ........  1", "00:45  커피 ..........  1", "", "01:52 재발행 (관리자)"], reissue=True, seed=31)
    t["H02"] = thumb_hand("H02", "노민기의 수첩", ["― 매달 15일. 다이너. 봉투.", "― 98년 증인 서명. 호텔 루멘", "― 호텔이 문 닫음. 다음 달은?", "― 서 사장 아들에게 말하자", "    '마지막 경고'"], base=(236, 230, 212), seed=32)
    t["H03"] = thumb_typed("H03", "냉동창고 온도 점검표", ["00:30  -18℃  (서)", "01:00  -18℃  (서)", "01:30  -18℃  (서)  ←", "01:50  -17℃  (서)  ←", "02:00  -12℃  (하)"], base=(228, 230, 226), ruled=True, holes=True, seed=33)
    # H04 POS log: dark screen look
    w, h = 360, 270
    scr = Image.new("RGB", (w, h), (14, 18, 20)); d = ImageDraw.Draw(scr)
    d.rectangle([8, 8, w - 8, h - 8], outline=(60, 80, 70), width=2)
    f = F("mono", 15)
    for i, ln in enumerate(["POS  >  ADMIN  >  HISTORY", "", "01:12  #0417  NEW   TBL 3  해장국 1", "01:52  #0417  EDIT  TBL 3 -> 7", "01:52  #0417  REPRINT", "", "PIN: ****  (OWNER)"]):
        col = (120, 230, 150) if i != 3 else (255, 200, 90)
        d.text((22, 20 + i * 24), ln, font=f, fill=col)
    arr = np.asarray(scr, float); yy = np.arange(h)[:, None]
    arr *= (1 - 0.18 * (yy % 3 == 0))[..., None]
    t["H04"] = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.5))
    # H05 bowl residue (photo-ish)
    img, d = thumb_photo_dark("H05", 35)
    d.ellipse([90, 60, 270, 220], fill=(214, 208, 196), outline=(120, 110, 100), width=3)
    d.ellipse([112, 82, 248, 198], fill=(150, 120, 86))
    for _ in range(40):
        x = random.Random(35 + _).uniform(130, 230); y = random.Random(70 + _).uniform(100, 180)
        d.ellipse([x, y, x + 3, y + 3], fill=(236, 232, 224))
    typewrite(d, (20, 14), "TABLE 3 · 그릇 바닥", F("mono", 16), fill=(200, 190, 170), seed=5)
    t["H05"] = img
    # H06 footprints in snow
    img, d = thumb_photo_dark("H06", 36, snow=True)
    r = random.Random(36)
    for i in range(6):
        x = 60 + i * 42; y = 200 + (i % 2) * 14
        d.ellipse([x, y, x + 22, y + 34], fill=(150, 158, 172))
        d.ellipse([x + 10, y - 2, x + 34, y + 32], fill=(150, 158, 172)) if i % 2 else None
    for i in range(5):
        x = 80 + i * 46; y = 180 - i * 4
        d.ellipse([x, y, x + 18, y + 28], fill=(165, 172, 186))
    typewrite(d, (20, 14), "뒷문 → 냉동창고  01:25", F("mono", 16), fill=(230, 230, 240), seed=6)
    t["H06"] = img
    # H07 phone selfie
    img, d = thumb_photo_dark("H07", 37)
    d.rectangle([40, 30, 320, 240], fill=(30, 28, 34))
    d.rectangle([200, 60, 300, 170], fill=(90, 80, 60))             # lit kitchen window
    d.rectangle([236, 90, 262, 170], fill=(40, 36, 34))             # the owner's silhouette carrying a tray
    d.rectangle([228, 112, 272, 118], fill=(180, 170, 150))
    d.ellipse([60, 70, 150, 200], fill=(70, 56, 50))                # selfie face (dark)
    d.text((48, 214), "01:17", font=F("mono", 16), fill=(240, 240, 240))
    t["H07"] = img
    # H08 contract witness copy with seals
    img = paper2(w, h, (220, 208, 180), seed=38, age=0.55, stain=True, crease=True).convert("RGBA"); d = ImageDraw.Draw(img)
    d.rectangle([12, 12, w - 12, h - 12], outline=(80, 60, 44, 160), width=1)
    tt = "매매계약서 (사본)"; fT = F("serifb", 22)
    d.text(((w - d.textlength(tt, font=fT)) / 2, 22), tt, font=fT, fill=INK)
    d.text(((w - d.textlength("1998. 11. 3.", font=F("serif", 14))) / 2, 52), "1998. 11. 3.", font=F("serif", 14), fill=(70, 58, 50))
    f = F("serif", 15)
    for i, ln in enumerate(["증  인  노 민 기 ……………  (인)", "중개인  서 ○ ○ ……………  (인)", "", "현금 수령증 25년분 동봉"]):
        d.text((26, 84 + i * 26), ln, font=f, fill=(60, 50, 44))
    for (cx, cy, ch, sd) in ((300, 92, "노", 41), (300, 118, "서", 42)):
        img.alpha_composite(seal(ch, 40, sd), (cx - 20, cy - 20))
    handwrite(d, (30, 200), "※ 매달 15일 — 25년", F("hand", 19), fill=(120, 30, 30), seed=7)
    t["H08"] = img.convert("RGB")
    # H10 order slips
    t["H10"] = thumb_typed("H10", "주문표 — 7번 테이블", ["7번  커피 1    1999. 3.", "7번  커피 1    2009. 11.", "7번  커피 1    오늘", "", "7번  해장국 1   (     )"], base=(206, 196, 170), seed=40)
    # N01 newspaper clipping
    img = paper2(w, h, (226, 220, 204), seed=41, age=0.4, crease=False).convert("RGBA"); d = ImageDraw.Draw(img)
    tt = "호텔 루멘 폐업…"; fT = F("serifb", 24); d.text((18, 14), tt, font=fT, fill=INK)
    d.text((18, 44), "1998년 소유권 이전 서류 재조사", font=F("serif", 15), fill=(60, 50, 44))
    d.line([(18, 66), (w - 18, 66)], fill=(60, 50, 44, 200), width=1)
    body = ["인수사 측은 당시 계약의 증인과 중개", "인을 찾고 있다고 밝혔다. 중개인은 2011", "년 사망했으며, 유족은 국도변에서 식당", "을 운영 중인 것으로 알려졌다. …", "", "(지역면 · 사회)"]
    for i, ln in enumerate(body): d.text((18, 76 + i * 22), ln, font=F("serif", 14), fill=(50, 44, 40))
    t["N01"] = img.convert("RGB")
    # H00 victim (dark sheet)
    sil = Image.new("RGB", (w, h), (30, 36, 46)); d = ImageDraw.Draw(sil)
    d.rectangle([30, 90, 330, 230], fill=(22, 26, 34))
    d.polygon([(80, 190), (250, 140), (280, 165), (110, 215)], fill=(14, 16, 22)); d.ellipse([255, 128, 300, 170], fill=(14, 16, 22))
    for i in range(3): d.rectangle([40 + i * 100, 100, 120 + i * 100, 150], outline=(60, 66, 80), width=2)
    typewrite(d, (24, 16), "VICTIM · 01:40 (추정) · 냉동창고", F("mono", 16), fill=(190, 200, 220), seed=3)
    t["H00"] = U.sepia(sil, 0.2)
    for k, im in t.items():
        im.save(os.path.join(OUT, f"thumb2_{k}.png"))
    print("thumbs", sorted(t))


# ------------------------------------------------------------------ diner receipt (ending)
def receipt2(w=480, h=780, seed=18):
    img = U2.receipt(w, h, seed)
    # repaint the header strip
    d = ImageDraw.Draw(img)
    d.rectangle([20, 30, w - 20, 160], fill=(236, 233, 226, 255))
    ink = (44, 42, 46, 235)
    fT = F("display", 34); tt = "LUMEN DINER"
    d.text(((w - d.textlength(tt, font=fT)) / 2, 44), tt, font=fT, fill=ink)
    f = F("mono", 15)
    for i, ln in enumerate(["LUMEN DINER · OPEN 24H", "ROUTE 7 · SINCE 1999", "- - - - - - - - - - - - - - - - - - - - - -"]):
        typewrite(d, ((w - d.textlength(ln, font=f)) / 2, 92 + i * 22), ln, f, fill=(60, 58, 62), seed=seed + i, jitter=0.3, fade=0.5)
    d.rectangle([20, h - 160, w - 20, h - 60], fill=(236, 233, 226, 255))
    typewrite(d, (36, h - 150), "- - - - - - - - - - - - - - - - - - - - - -", f, fill=(60, 58, 62), seed=3, jitter=0.3)
    typewrite(d, (36, h - 124), "THANK YOU. COME AGAIN.", f, fill=(60, 58, 62), seed=4, jitter=0.3, fade=0.5)
    typewrite(d, (36, h - 100), "NO. 0417 · 11/16 · 01:52", f, fill=(60, 58, 62), seed=5, jitter=0.3, fade=0.5)
    img.save(os.path.join(OUT, "receipt2.png"))


# ------------------------------------------------------------------ audio
def audio():
    sys.argv = [sys.argv[0], AUDIO]
    import audio as A
    SR = A.SR; rng = np.random.default_rng(1102)
    # thermal receipt printer: stepper buzz with paper feed, ~1.6 s, then a tear
    dur = 1.7; n = int(dur * SR); x = np.zeros(n); tt = A.t(dur)
    step = (np.sin(2 * np.pi * 180 * tt) > 0.92).astype(float) * 0.7
    buzz = A.bp(rng.standard_normal(n), 2500, 7000) * 0.15 + np.sin(2 * np.pi * 95 * tt) * 0.12
    gate = (tt > 0.08) & (tt < 1.35)
    x += (step * A.bp(rng.standard_normal(n), 3000, 9000) + buzz) * gate
    m = int(0.18 * SR); p = int(1.42 * SR)
    x[p:p + m] += A.hp(rng.standard_normal(m), 1500) * A.env(m, 0.002, 0.05) * 0.9     # tear
    A.save("sfx_printer", A.reverb(x, 0.15, 0.15, 0.4), 0.55)
    # POS confirmation beep (two short tones)
    dur = 0.32; n = int(dur * SR); x = np.zeros(n); tt = A.t(dur)
    for (t0, f0) in ((0.0, 1760), (0.14, 2093)):
        s0 = int(t0 * SR); m = int(0.1 * SR)
        x[s0:s0 + m] += np.sin(2 * np.pi * f0 * tt[:m]) * A.env(m, 0.003, 0.05) * 0.6
    A.save("sfx_pos_beep", x, 0.4)
    # blizzard wind loop
    n = int(16 * SR); w = rng.standard_normal(n)
    slow = A.lp(rng.standard_normal(n), 0.35, 1); slow = slow / (np.abs(slow).max() + 1e-6)
    body = A.lp(A.hp(w, 120), 1400) * (0.5 + 0.5 * slow) + A.bp(w, 400, 2200) * (0.25 + 0.35 * np.clip(slow, 0, 1))
    whistle = np.sin(2 * np.pi * (600 + 250 * slow) * A.t(16)) * np.clip(slow, 0, 1) ** 2 * 0.08
    A.save("amb_wind_loop", A.loopify(body * 0.6 + whistle, 1.5), 0.6)
    print("audio ok")


if __name__ == "__main__":
    window_snow(); print("T_WindowSnow")
    thumbs()
    receipt2(); print("receipt2")
    audio()


def stamp_open2():
    from ui_assets import save
    save(U2.stamp2("INVESTIGATION", "수사 개시 · 02:10", U2.RED_INK, 720, 200, -5, 27), "stamp_open2")
    print("stamp_open2")


if __name__ == "__main__" and "--stamp" in sys.argv:
    stamp_open2()


def invitation_ep02():
    """EP.02 title prop: a thermal receipt that doubles as the invitation (same 1000x640 frame as 'invitation')."""
    from ui_assets import save
    w, h = 1000, 640
    bg = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    rec = U2.receipt(400, 640, seed=19)
    # repaint header & footer for the diner
    d = ImageDraw.Draw(rec)
    d.rectangle([16, 24, 384, 170], fill=(236, 233, 226, 255))
    fT = F("display", 30); tt = "LUMEN DINER"
    d.text(((400 - d.textlength(tt, font=fT)) / 2, 40), tt, font=fT, fill=(44, 42, 46, 235))
    f = F("mono", 14)
    for i, ln in enumerate(["ROUTE 7 · OPEN 24H", "- - - - - - - - - - - - - - - - - - -"]):
        typewrite(d, ((400 - d.textlength(ln, font=f)) / 2, 84 + i * 22), ln, f, fill=(60, 58, 62), seed=i, jitter=0.3, fade=0.5)
    y = 150
    for ln in ["TABLE 7        11/16  00:40", "", "INVITATION ........... 1", "GUEST ........ (무기명)", "", "주문은 기억보다", "오래 남아요.", "", "ARCHIVE No. 00 · EP.02"]:
        typewrite(d, (40, y), ln, f, fill=(50, 48, 52), seed=y, jitter=0.35, fade=0.45); y += 26
    d.rectangle([16, 640 - 150, 384, 640 - 60], fill=(236, 233, 226, 255))
    typewrite(d, (40, 640 - 140), "- - - - - - - - - - - - - - - - - - -", f, fill=(60, 58, 62), seed=3, jitter=0.3)
    typewrite(d, (40, 640 - 114), "NO. 0000  ·  REISSUE", f, fill=(60, 58, 62), seed=4, jitter=0.3, fade=0.5)
    rec = rec.rotate(-4, resample=Image.BICUBIC, expand=True)
    sh = Image.new("RGBA", rec.size, (0, 0, 0, 0)); a = rec.split()[3]
    sh.paste((0, 0, 0, 140), mask=a); sh = sh.filter(ImageFilter.GaussianBlur(10))
    x0 = (w - rec.width) // 2
    bg.alpha_composite(sh, (x0 + 10, 14)); bg.alpha_composite(rec, (x0, 0))
    save(bg, "invitation2")
    print("invitation2")


if __name__ == "__main__" and "--inv" in sys.argv:
    invitation_ep02()
