"""Reads the machine prefabs and puts their Shapes components in index.html, so the prototype draws the real machines."""
import json, math, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
PREFABS = ROOT / "Assets/_Project/Prefabs/Machines"
KINDS = {
    "8dd51d29965c9d04599a2fdc8a833c6b": "disc", "08f210828086c1a4398856e1ba65627c": "rect",
    "5ad38a8f0c6def84899724d5320b316a": "line", "56df0c96eec286545998945068c17e17": "regular",
    "1cb1cf2193571cf41b51b8f61d4c9c14": "polyline", "1a1a57c335497964c8472942019dfdb0": "triangle",
    "f04f06d2d8904c44a9184b5713e53285": "polygon", "3e632fe4a0414a546a49d7431c8a118a": "quad",
}
MACHINES = {
    "red": "RedMaterialisorMachine", "blue": "BlueMachine", "click": "ClickMachine", "press": "PressMachine",
    "bumper": "Bumper", "generator": "GeneratorMachine", "centrifuge": "CentrifugeMachine", "accelerator": "AcceleratorMachine",
}

def vector(text):
    return [float(v) for v in re.findall(r"[xyzwrgba]: (-?[\d.eE+-]+)", text)]

def field(doc, name, default=None):
    found = re.search(rf"^\s+{name}: (.*)$", doc, re.M)
    if not found: return default
    value = found.group(1).strip()
    if value.startswith("{"): return vector(value)
    try: return float(value)
    except ValueError: return value

def ref(doc, name):
    found = re.search(rf"^\s+{name}: {{fileID: (-?\d+)", doc, re.M)
    return found.group(1) if found else None

def read(path):
    docs = {}
    for part in re.split(r"^--- !u!", path.read_text(encoding="utf8"), flags=re.M)[1:]:
        kind, ident = re.match(r"(\d+) &(-?\d+)", part).groups()
        docs[ident] = (kind, part)
    transforms = {ref(d, "m_GameObject"): i for i, (k, d) in docs.items() if k in ("4", "224")}
    orders = {ref(d, "m_GameObject"): field(d, "m_SortingOrder", 0) for k, d in docs.values() if k == "23"}

    def chain(transform):
        path = []
        # The transform of a nested prefab has no owner in this file: the chain stops there
        while transform in docs and ref(docs[transform][1], "m_GameObject"):
            doc = docs[transform][1]
            owner = docs[ref(doc, "m_GameObject")][1]
            father = ref(doc, "m_Father")
            x, y, z, w = field(doc, "m_LocalRotation")
            path.append({"n": field(owner, "m_Name"), "on": field(owner, "m_IsActive") == 1, "p": field(doc, "m_LocalPosition"),
                         "r": math.degrees(math.atan2(2 * (w * z + x * y), 1 - 2 * (y * y + z * z))), "s": field(doc, "m_LocalScale")})
            transform = father
        return path[::-1]

    shapes = []
    for kind, doc in docs.values():
        guid = re.search(r"m_Script: {fileID: 11500000, guid: (\w+)", doc)
        if kind != "114" or not guid or guid.group(1) not in KINDS: continue
        owner = ref(doc, "m_GameObject")
        nodes = chain(transforms[owner])
        if not all(n["on"] for n in nodes[1:]) or field(doc, "m_Enabled") != 1: continue
        shape = {"k": KINDS[guid.group(1)], "o": orders.get(owner, 0), "t": [{k: v for k, v in n.items() if k != "on"} for n in nodes[1:]]}
        for name in ("color", "blendMode", "pivot", "width", "height", "type", "cornerRadiusMode", "cornerRadii", "thickness", "dashed", "radius", "arcEndCaps",
                     "angRadiansStart", "angRadiansEnd", "start", "end", "colorEnd", "colorMode", "endCaps", "sides", "angle", "roundness", "border", "geometry",
                     "a", "b", "c", "closed", "colorOuterStart", "colorInnerEnd", "useFill"):
            value = field(doc, name)
            if value is not None: shape[name] = value
        style = re.search(r"dashStyle:\n((?:    .*\n)+)", doc)
        if style: shape["dash"] = {n: field(style.group(1), n) for n in ("type", "space", "snap", "size", "spacing", "offset")}
        points = re.search(r"\n  (?:points|_?polyPoints):\n((?:  - .*\n(?:    .*\n)*)+)", doc)
        if points: shape["points"] = [vector(p)[:2] for p in re.findall(r"(?:point|-): ?({x:[^}]*})|- ({x:[^}]*})", points.group(1)) for p in p if p]
        shapes.append(shape)
    return sorted(shapes, key=lambda s: s["o"])

if __name__ == "__main__":
    data = {name: read(PREFABS / f"{prefab}.prefab") for name, prefab in MACHINES.items()}
    page = Path(__file__).with_name("index.html")
    line = "const SHAPES = " + json.dumps(data, separators=(",", ":")) + ";"
    html, count = re.subn(r"^const SHAPES = .*;$", lambda _: line, page.read_text(encoding="utf8"), flags=re.M)
    if count != 1: sys.exit("index.html has no SHAPES line")
    page.write_text(html, encoding="utf8", newline="\n")
    print({name: len(shapes) for name, shapes in data.items()})
