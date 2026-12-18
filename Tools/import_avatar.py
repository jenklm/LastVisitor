"""Copy a Microsoft Rocketbox avatar (MIT) into Assets/_Project/Art/Characters/<id>/ in the layout CharacterRig expects.
python3 import_avatar.py <avatar_dir> <id> [<avatar_dir> <id> ...]
  npc_<id>.fbx (facial rig), <id>_body_color.png 2048, <id>_body_normal.png 1024, <id>_head_color.png 2048,
  <id>_head_normal.png 1024, <id>_opacity.png 2048 RGBA (hair cards; omitted when the avatar has none)."""
import glob, os, shutil, sys
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Art", "Characters")


def one(src, cid):
    dst = os.path.join(ROOT, cid)
    os.makedirs(dst, exist_ok=True)
    fbx = glob.glob(src + "/Export/*_facial.fbx")[0]
    shutil.copy(fbx, f"{dst}/npc_{cid}.fbx")
    def tga(kind):
        g = glob.glob(f"{src}/Textures/*_{kind}.tga")
        return g[0] if g else None
    Image.open(tga("body_color")).convert("RGB").resize((2048, 2048), Image.LANCZOS).save(f"{dst}/{cid}_body_color.png")
    Image.open(tga("body_normal")).convert("RGB").resize((1024, 1024), Image.LANCZOS).save(f"{dst}/{cid}_body_normal.png")
    Image.open(tga("head_color")).convert("RGB").resize((2048, 2048), Image.LANCZOS).save(f"{dst}/{cid}_head_color.png")
    Image.open(tga("head_normal")).convert("RGB").resize((1024, 1024), Image.LANCZOS).save(f"{dst}/{cid}_head_normal.png")
    op = tga("opacity_color")
    if op:
        im = Image.open(op)
        if im.mode != "RGBA":
            rgb = im.convert("RGB"); a = im.convert("L"); rgb.putalpha(a); im = rgb
        im.resize((2048, 2048), Image.LANCZOS).save(f"{dst}/{cid}_opacity.png")
    print(cid, "<-", os.path.basename(src), "opacity" if op else "no-opacity")


if __name__ == "__main__":
    a = sys.argv[1:]
    for i in range(0, len(a), 2):
        one(a[i], a[i + 1])
