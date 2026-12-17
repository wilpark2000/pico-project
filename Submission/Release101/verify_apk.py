"""Verify the delivered APK against the persisted CLI icon resources (Pillow required)."""
import argparse
import hashlib
import io
import json
import re
import zipfile
from pathlib import Path
from PIL import Image

parser = argparse.ArgumentParser()
parser.add_argument("--apk", required=True)
parser.add_argument("--manifest", required=True)
parser.add_argument("--resources", required=True)
parser.add_argument("--source", required=True)
parser.add_argument("--output", required=True)
args = parser.parse_args()
apk = Path(args.apk)
manifest = Path(args.manifest).read_text(encoding="utf-8-sig")
resources = Path(args.resources).read_text(encoding="utf-8-sig")
source = Path(args.source)
headers = list(re.finditer(r"resource\s+(0x[0-9a-f]+)\s+(\w+/\w+)", resources))
entries = {}
for index, match in enumerate(headers):
    block = resources[match.end():headers[index + 1].start() if index + 1 < len(headers) else len(resources)]
    entries[match[2]] = {"id": match[1], "block": block}

assert 'versionName(0x0101021c)="1.0.1"' in manifest
assert re.search(r"versionCode\([^)]*\)=2\b", manifest)
for name, array in (("icon.3d.list", "icon_3d_list"), ("icon.sdf.list", "icon_sdf_list")):
    match = re.search(re.escape('="' + name + '"') + r".*?:resource\([^)]*\)=@(0x[0-9a-f]+)", manifest, re.S)
    assert match and match[1] == entries["array/" + array]["id"], name
for attribute in ("icon", "roundIcon"):
    match = re.search(":" + attribute + r"\([^)]*\)=@(0x[0-9a-f]+)", manifest)
    assert match and match[1] == entries["mipmap/ic_spatial_launcher"]["id"], attribute
for array, kind in (("icon_3d_list", "layer"), ("icon_sdf_list", "sdf")):
    refs = re.findall(r"@drawable/(icon_3d_\w+_\d)", entries["array/" + array]["block"])
    assert refs == [f"icon_3d_{kind}_{i}" for i in (2, 1, 0)], refs

checks = []
with zipfile.ZipFile(apk) as package:
    assert "lib/arm64-v8a/libunity.so" in package.namelist()
    assert "lib/arm64-v8a/libil2cpp.so" in package.namelist()
    targets = [(f"drawable/icon_3d_{kind}_{i}", f"drawable/icon_3d_{kind}_{i}.png")
               for kind in ("layer", "sdf") for i in range(3)]
    targets.append(("mipmap/ic_spatial_launcher", "mipmap-xxxhdpi/ic_spatial_launcher.png"))
    for resource, relative in targets:
        match = re.search(r"\(file\)\s+(res/\S+\.png)", entries[resource]["block"])
        assert match, resource
        packaged = Image.open(io.BytesIO(package.read(match[1]))).convert("RGBA")
        original = Image.open(source / relative).convert("RGBA")
        assert packaged.size == original.size == (1024, 1024), resource
        assert packaged.tobytes() == original.tobytes(), f"Pixel mismatch: {resource}"
        checks.append({"resource": resource, "apk_path": match[1], "size": list(packaged.size),
                       "rgba_sha256": hashlib.sha256(packaged.tobytes()).hexdigest(), "pixels_match_source": True})

report = {"status": "PASS", "apk": apk.name, "version": "1.0.1", "version_code": 2,
          "size_bytes": apk.stat().st_size, "sha256": hashlib.file_digest(apk.open("rb"), "sha256").hexdigest(),
          "abi": "arm64-v8a", "layer_order": [2, 1, 0], "metadata_resolves": True,
          "fallback_icon_resolves": True, "resources": checks,
          "headset_parallax_verified": False}
Path(args.output).write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
print(json.dumps(report, indent=2))
