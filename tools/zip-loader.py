import os
import sys
import zipfile

dest, root = sys.argv[1], sys.argv[2]
cfg = os.path.join(root, "override.cfg")
folder = os.path.join(root, "data_MelvorLoader_windows_x86_64")
if not os.path.isfile(cfg) or not os.path.isdir(folder):
    sys.exit("加载器产物不完整")

with zipfile.ZipFile(dest, "w", compression=zipfile.ZIP_DEFLATED) as archive:
    archive.write(cfg, "override.cfg")
    for dirpath, _, files in os.walk(folder):
        for name in files:
            full = os.path.join(dirpath, name)
            rel = os.path.relpath(full, root).replace("\\", "/")
            archive.write(full, rel)
