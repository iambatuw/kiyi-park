"""Package the offline report with its own screenshots, local typefaces and font licenses."""
import argparse
from base64 import b64encode
from html import escape
from pathlib import Path
import re

root = Path(__file__).resolve().parent.parent
parser = argparse.ArgumentParser()
parser.add_argument("output", type=Path, help="Destination HTML outside the source tree")
args = parser.parse_args()
source = root / "docs/Rapor.html"
html = source.read_text(encoding="utf-8-sig")
if source.resolve() == args.output.resolve():
    raise SystemExit("Choose a separate output file")
assets = {}
def embed(match):
    name = match.group(1)
    if name not in assets:
        path = (source.parent / name).resolve()
        if not path.is_relative_to(root):
            raise ValueError(name)
        mime = {".png": "image/png", ".ttf": "font/ttf"}[path.suffix]
        data = b64encode(path.read_bytes()).decode("ascii")
        assets[name] = "data:" + mime + ";base64," + data
    return '"' + assets[name] + '"'

html = re.sub(r'"((?:gorseller/|\.\./Assets/Kiyi/)[a-zA-Z0-9./_-]+\.(?:png|ttf))"', embed, html)
fonts = root / "Assets/Kiyi/Resources/Fonts"
licenses = set()
for family in ["barlow", "barlowcondensed"]:
    licenses.add((fonts / (family + "-license.txt")).read_text(encoding="utf-8-sig"))
text = escape("\n\n".join(sorted(licenses)))
notice = '<details style="padding-bottom:24px"><summary>Barlow ve Barlow Condensed · SIL OFL 1.1</summary>'
notice += '<pre style="font-size:13px;white-space:pre-wrap">' + text + '</pre></details>'
html = html.replace("</footer>", "</footer>" + notice)
if "gorseller/" in html or "../Assets/" in html:
    raise ValueError("Unresolved file detected")
args.output.write_text(html, encoding="utf-8")
print(f"Embedded {len(assets)} files. {args.output.stat().st_size:,} bytes.")
