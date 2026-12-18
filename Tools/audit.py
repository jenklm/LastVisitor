#!/usr/bin/env python3
"""Static audit: case data ⇄ scenes ⇄ directors. Run from the project root."""
import json, re, os, glob, sys
ROOT = sys.argv[1] if len(sys.argv) > 1 else "."
S = os.path.join(ROOT, "Assets/_Project/Scripts")
UI = os.path.join(ROOT, "Assets/_Project/Resources/UI")
src = {p: open(p, encoding="utf-8").read() for p in glob.glob(S + "/**/*.cs", recursive=True)}
allsrc = "\n".join(src.values())
EP = {"ep01": ("Case/EP01Director.cs", "Editor/HotelSceneBuilder.cs"),
      "ep02": ("Case/EP02Director.cs", "Editor/DinerSceneBuilder.cs"),
      "ep03": ("Case/EP03Director.cs", "Editor/CinemaSceneBuilder.cs")}
fb = src[os.path.join(S, "Case/FlashbackDirector.cs")]
issues = 0
def bad(msg):
    global issues; issues += 1; print("   !!", msg)
for ep, (dirf, bld) in EP.items():
    d = json.load(open(os.path.join(ROOT, f"Assets/_Project/Resources/Data/case_{ep}.json"), encoding="utf-8"))
    print(f"== {ep}  {d['title']}  items {len(d['items'])}, topics {len(d['topics'])}, interactions {len(d['interactions'])}, endings {len(d['endings'])}")
    ids = {it["id"] for it in d["items"]}
    npcs = {n["id"] for n in d["npcs"]}
    dsrc = src[os.path.join(S, dirf)]; bsrc = src[os.path.join(S, bld)]
    given = set()
    def eff(lst):
        for e in lst or []:
            if e.startswith("give:"): given.add(e[5:])
    for t in d["topics"]:
        eff(t.get("effects"))
        if t["npc"] not in npcs: bad(f"topic {t['id']}: unknown npc {t['npc']}")
        for pr in (t.get("present") or "").split("|"):
            if pr and pr not in ids: bad(f"topic {t['id']}: present {pr} not an item")
    for i in d["interactions"]:
        for c in i["cases"]: eff(c.get("effects"))
    for m in re.finditer(r'Give\("([A-Za-z0-9_]+)"\)', dsrc): given.add(m.group(1))
    for m in re.finditer(r'Give\("([A-Za-z0-9_]+)"\)', allsrc): given.add(m.group(1))
    for x in d["deductions"]:
        given.add(x["result"])
        for k in x["a"] + x["b"]:
            if k not in ids: bad(f"deduction {x['id']}: {k} not an item")
    # every condition / reference names a real item
    refs = []
    for t in d["topics"]: refs.append(("topic " + t["id"], t.get("cond", "")))
    for i in d["interactions"]:
        for c in i["cases"]: refs.append(("interaction " + i["id"], c.get("cond", "")))
    for h in d["hints"]: refs.append(("hint", h.get("cond", "")))
    for m in re.finditer(r'cond = "([^"]*)", caseId = "' + ep + '"', fb): refs.append(("flashback", m.group(1)))
    for who, cond in refs:
        for m in re.finditer(r'has:([A-Za-z0-9_]+)', cond or ""):
            if m.group(1) not in ids: bad(f"{who}: cond has:{m.group(1)} not an item")
    for k in d["coreItems"] + d["answer"]["keyEvidence"]:
        if k not in ids: bad(f"core/key {k} not an item")
    for tl in d["timeline"]:
        if tl.get("item") and tl["item"] not in ids and tl["item"] != "phase": bad(f"timeline item {tl['item']} not an item")
    never = sorted(ids - given)
    if never: bad(f"items never given anywhere: {never}")
    # thumbnails
    for it in d["items"]:
        img = it.get("image")
        if img and not os.path.exists(os.path.join(UI, img + ".png")): bad(f"item {it['id']} image {img}.png missing")
    # interactions placed in the scene
    placed = set(re.findall(r"\"(i_[A-Za-z0-9_]+)\"", bsrc + dsrc))
    defined = {i["id"] for i in d["interactions"]}
    if defined - placed: bad(f"interactions in data but not placed by the builder/director: {sorted(defined - placed)}")
    unknown = {p for p in placed - defined if not p.startswith("i_door")}
    if unknown: print(f"   (ids in code without data, may be fine): {sorted(unknown)}")
    # verdict options cover the answer
    for v in d["verdictChoices"]:
        if v["id"] in d["answer"] and d["answer"][v["id"]] not in [o["id"] for o in v["options"]]: bad(f"verdict {v['id']}: answer not among options")
    # endings referenced by code
    for e in d["endings"]:
        if f'"{e["id"]}"' not in allsrc: bad(f"ending {e['id']} never selected in code")
    # portraits / illustrations
    for n in npcs:
        pid = n if ep == "ep01" else (f"ep02_{n}" if ep == "ep02" and n in ("victim", "stranger") else (n if ep == "ep02" else f"ep03_{n}"))
        for kind in ("portrait", "ill"):
            if not os.path.exists(os.path.join(UI, f"{kind}_{pid}.png")): bad(f"{kind}_{pid}.png missing")
    # topics that can never show (cond on an item nobody gives)
    for t in d["topics"]:
        for m in re.finditer(r'has:([A-Za-z0-9_]+)', t.get("cond", "")):
            if m.group(1) in ids and m.group(1) not in given: bad(f"topic {t['id']} waits on {m.group(1)} which is never given")
print(f"\n{issues} issue(s)")
