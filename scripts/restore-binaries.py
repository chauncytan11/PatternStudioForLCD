#!/usr/bin/env python3
"""Restore prebuilt executables from binaries/*.b64 into dist/."""
import base64
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
SRC = ROOT / "binaries"
DST = ROOT / "dist"
DST.mkdir(exist_ok=True)

FILES = {
    "PatternStudio_net8.exe.b64": "PatternStudio.exe",
    "PatternStudio_net45.exe.b64": "PatternStudio_net45.exe",
    "PatternStudio_net45.exe.config.b64": "PatternStudio_net45.exe.config",
    "app.ico.b64": "app.ico",
}

for src_name, dst_name in FILES.items():
    src = SRC / src_name
    if not src.exists():
        print(f"skip missing: {src_name}", file=sys.stderr)
        continue
    data = base64.b64decode("".join(src.read_text(encoding="ascii").split()))
    (DST / dst_name).write_bytes(data)
    print(f"restored: dist/{dst_name} ({len(data)} bytes)")

# Also place app.ico where the csproj expects it
ico = DST / "app.ico"
if ico.exists():
    (ROOT / "PatternStudio" / "app.ico").write_bytes(ico.read_bytes())
    print("restored: PatternStudio/app.ico")
