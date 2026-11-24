"""Fetch Poly Haven CC0 photogrammetry glTFs into BlenderSource/RawModels/<id>/ (layout used by import_cc0_prop)."""
import json, os, sys, urllib.request

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
RAW = os.path.join(ROOT, "BlenderSource", "RawModels")
HDR = {"User-Agent": "JejuCozyLoft-HQBuilder/1.0"}
MODELS = ["island_tree_01", "island_tree_02", "grass_medium_02"]


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=HDR), timeout=120) as r:
        return r.read()


def fetch(asset):
    meta = json.loads(get(f"https://api.polyhaven.com/files/{asset}"))
    block = meta["gltf"]
    res = "1k" if "1k" in block else "2k"
    entry = block[res]["gltf"]
    d = os.path.join(RAW, asset)
    os.makedirs(d, exist_ok=True)
    items = [(os.path.basename(entry["url"]), entry["url"], entry.get("size"))]
    items += [(rel, i["url"], i.get("size")) for rel, i in entry.get("include", {}).items()]
    for rel, url, size in items:
        path = os.path.join(d, rel.replace("/", os.sep))
        os.makedirs(os.path.dirname(path), exist_ok=True)
        if os.path.exists(path) and size and os.path.getsize(path) == size:
            continue
        with open(path, "wb") as f:
            f.write(get(url))
        print(f"  {asset}/{rel}: {os.path.getsize(path)//1024} KB")
    print(f"[{asset}] {res} OK ({len(items)} files)")


if __name__ == "__main__":
    for a in (sys.argv[1:] or MODELS):
        fetch(a)
