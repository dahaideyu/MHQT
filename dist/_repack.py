# 把 dist/Aetherwing-Demo/ 整包压成 Aetherwing-Demo.zip（临时文件写完后原子替换）
import os, zipfile

root = os.path.dirname(os.path.abspath(__file__))
src = os.path.join(root, "Aetherwing-Demo")
dst = os.path.join(root, "Aetherwing-Demo.zip")
tmp = dst + ".tmp"

count = 0
with zipfile.ZipFile(tmp, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for base, _, files in os.walk(src):
        for name in files:
            p = os.path.join(base, name)
            arc = "Aetherwing-Demo/" + os.path.relpath(p, src).replace("\\", "/")
            z.write(p, arc)
            count += 1

os.replace(tmp, dst)
import sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
print(f"{count} 项 -> {dst} ({os.path.getsize(dst)/1048576:.1f} MB)")
