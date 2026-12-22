"""Reduce Graphify's C# AST export to a local, script-level navigation page."""
import argparse
from collections import Counter, defaultdict
import json
from pathlib import Path

groups = {
    "Oyun": ["KiyiGame", "DriveSession", "Controls", "Recovery", "CoastAudio"],
    "Sürüş": ["Driving", "Curriculum", "Instructor", "Traffic", "SportsCar"],
    "Şehir": ["City", "Geo", "Architecture", "Seafront", "Promenade"],
    "Kokpit": ["Cockpit", "CabinBody", "CabinSeats", "CabinTrim", "CabinDisplays", "Mirrors", "SteeringWheel"],
    "Ekranlar": ["Dashboard", "Menus", "Panels", "Instruments", "ReportCard"]
}
root = Path(__file__).resolve().parent.parent
folder = root / "Assets/Kiyi/Scripts"
files = {p.stem: p for p in folder.glob("*.cs")}
for key in sorted(files.keys() - {k for g in groups.values() for k in g}):
    groups["Ekranlar"].append(key)
parser = argparse.ArgumentParser()
parser.add_argument("graph", type=Path, help="Graphify graph.json")
args = parser.parse_args()
graph = json.loads(args.graph.read_text(encoding="utf-8"))
nodes = graph["nodes"]
pairs = Counter()
labels = defaultdict(list)
lookup = {}
for n in nodes:
    file = Path(n.get("source_file") or "").stem
    if file not in files:
        continue
    lookup[n["id"]] = file
    location = (n.get("source_location") or "").split(":")[0].lstrip("L")
    label = n["label"]
    if location.isdecimal() and label.endswith("()"):
        labels[file].append((int(location), label))
for e in graph["links"]:
    src = lookup.get(e["source"])
    target = lookup.get(e["target"])
    if src and target and src != target:
        pairs[src,target] += 1
missing = set(files) - set(lookup.values())
assert not missing, "Regenerate Graphify data: " + str(missing)
meta = {"groups": groups, "relations": [(a,b,n) for (a,b),n in pairs.most_common()],
        "lines": {k: len(f.read_text(encoding="utf-8-sig").splitlines()) for k,f in files.items()},
        "methods": {k: sorted(set(v)) for k,v in labels.items()},
        "nodes": len(nodes), "edges": len(graph["links"])}
html = (root/"Tools/map.template.html").read_text(encoding="utf-8")
out = root / "docs/kod-haritasi.html"
out.write_text(html.replace("/*INSERT*/null", json.dumps(meta, ensure_ascii=False).replace("</", "<\\/")),encoding="utf-8")
print(f"{len(files)} files, {len(nodes)} nodes, {len(graph['links'])} edges, {len(pairs)} file pairs")
