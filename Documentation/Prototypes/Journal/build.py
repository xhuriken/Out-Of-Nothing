"""Fills the DATA line of index.html with the real items, texts, recipes, machine shapes and font of the project."""
import base64, json, re, sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "BeatPorthole"))
from extract_shapes import ROOT, read

ASSETS = ROOT / "Assets/_Project"
DATA = ASSETS / "Scripts/Data"
KEPT = ("k", "t", "color", "width", "height", "type", "cornerRadii", "thickness", "radius", "angRadiansStart", "angRadiansEnd",
        "start", "end", "sides", "angle", "roundness", "border", "a", "b", "c", "points", "closed")

def guid_of(path):
    return re.search(r"guid: (\w+)", Path(f"{path}.meta").read_text(encoding="utf8")).group(1)

def text(doc, name):
    """A YAML string, that Unity can cut over several lines."""
    found = re.search(rf"^(\s*)(?:- )?{name}: (.*(?:\n\1 {{2,}}(?!- )[^\n:]*$)*)", doc, re.M)
    value = re.sub(r"\s*\n\s*", " ", found.group(2)).strip() if found else ""
    if value.startswith('"'): return json.loads(value)
    return value[1:-1].replace("''", "'") if value.startswith("'") else value

def tidy(value):
    if isinstance(value, float): return int(value) if value == int(value) else round(value, 3)
    if isinstance(value, list): return [tidy(v) for v in value]
    if isinstance(value, dict): return {k: tidy(v) for k, v in value.items()}
    return value

def read_whole(path):
    """The shapes of a variant are the ones of its base, then its own."""
    base = re.search(r"^PrefabInstance:(?:.*\n)*?  m_SourcePrefab: .*guid: (\w+)", path.read_text(encoding="utf8"), re.M)
    own = read(path)
    return (read_whole(prefabs[base.group(1)]) if base and base.group(1) in prefabs else []) + own

prefabs = {guid_of(p): p for p in (ASSETS / "Prefabs").rglob("*.prefab")}
balls = {guid_of(p): p.stem for p in ASSETS.rglob("*.asset")}
recipes = {}
for path in (DATA / "CraftData").glob("*.asset"):
    doc = path.read_text(encoding="utf8")
    made = re.search(r"resultPrefab: .*guid: (\w+)", doc)
    if made: recipes[made.group(1)] = [[balls[g], int(n)] for g, n in re.findall(r"ballData: .*guid: (\w+).*\n\s+count: (\d+)", doc)]

items, shapes = [], {}
canvas = (ASSETS / "Prefabs/Canvas.prefab").read_text(encoding="utf8")
order = re.findall(r"guid: (\w+)", re.search(r"\n  _items:\n((?:  - .*\n)+)", canvas).group(1))
files = {guid_of(p): p for p in (DATA / "ItemData").rglob("*.asset")}
for guid in order:
    doc = files[guid].read_text(encoding="utf8")
    prefab = re.search(r"previewPrefab: .*guid: (\w+)", doc).group(1)
    is_machine = "\n  type: 1" in doc
    if is_machine: shapes[prefabs[prefab].stem] = [tidy({k: v for k, v in s.items() if k in KEPT}) for s in read_whole(prefabs[prefab])]
    pages = []
    for part in re.split(r"\n  - title:", doc)[1:]:
        part = "    title:" + part
        side = lambda name: [balls[g] for g in re.findall(r"guid: (\w+)", (re.search(rf"\n    {name}:\n((?:    - .*\n?)+)", part) or [0, ""])[1])]
        pages.append({"title": text(part, "title"), "text": text(part, "text"), "enter": side("enter"), "leave": side("leave")})
    items.append({"name": text(doc, "itemName"), "about": text(doc, "description"), "machine": is_machine, "look": prefabs[prefab].stem,
                  "needs": recipes.get(prefab, []), "pages": pages})

font = base64.b64encode((ASSETS / "Fonts/Mocha Choco.otf").read_bytes()).decode()
line = "const DATA = " + json.dumps({"items": items, "shapes": shapes, "font": font}, separators=(",", ":"), ensure_ascii=False) + ";"
if __name__ == "__main__":
    page = HERE / "index.html"
    html, count = re.subn(r"^const DATA = .*;$", lambda _: line, page.read_text(encoding="utf8"), flags=re.M)
    if count != 1: sys.exit("index.html has no DATA line")
    page.write_text(html, encoding="utf8", newline="\n")
    print(len(items), "items,", len(shapes), "machines,", len(html) // 1024, "KB")
