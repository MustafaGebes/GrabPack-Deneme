#!/usr/bin/env python3
"""WebGL wasm dosyasindaki bellek ayarini yamalar.

Unity WebGL derlemesindeki bellek miktari (min/max pages) wasm icinde yazar.
Bu betik o degeri degistirir. Amac: "OOM" hatasini onlemek icin baslangic
bellegini buyutmek.

Kullanim:
  python patch_wasm_memory.py <wasm.gz|wasm> <min_MB> [max_MB]

Ornek:
  python patch_wasm_memory.py Build/GrabPackWeb0.1.wasm.gz 1024 2048

Dosya .gz ise tekrar gzip olarak yazilir. Once .bak yedegi alinir.
"""

import gzip
import os
import shutil
import sys

PAGE = 65536


def read_leb(b, i):
    result = 0
    shift = 0
    while True:
        x = b[i]
        i += 1
        result |= (x & 0x7F) << shift
        if not x & 0x80:
            return result, i
        shift += 7


def write_leb(value):
    out = bytearray()
    while True:
        byte = value & 0x7F
        value >>= 7
        if value:
            out.append(byte | 0x80)
        else:
            out.append(byte)
            return bytes(out)


def patch(blob, min_pages, max_pages):
    assert blob[:4] == b"\0asm", "wasm dosyasi degil"
    out = bytearray(blob[:8])
    i = 8
    found = False
    while i < len(blob):
        sid = blob[i]
        i += 1
        size, after_size = read_leb(blob, i)
        body_start = after_size
        body_end = body_start + size
        body = blob[body_start:body_end]

        if sid == 5:
            count, j = read_leb(body, 0)
            parts = [write_leb(count)]
            for _ in range(count):
                flags, j = read_leb(body, j)
                mn, j = read_leb(body, j)
                mx = None
                if flags & 1:
                    mx, j = read_leb(body, j)
                mn = min_pages
                if mx is not None and max_pages:
                    mx = max_pages
                parts.append(write_leb(flags))
                parts.append(write_leb(mn))
                if mx is not None:
                    parts.append(write_leb(mx))
            body = b"".join(parts)
            found = True

        out.append(sid)
        out += write_leb(len(body))
        out += body
        i = body_end

    if not found:
        raise SystemExit("memory bolumu bulunamadi")
    return bytes(out)


def main():
    if len(sys.argv) < 3:
        print(__doc__)
        return 1

    path = sys.argv[1]
    min_pages = int(int(sys.argv[2]) * 1024 * 1024 / PAGE)
    max_pages = int(int(sys.argv[3]) * 1024 * 1024 / PAGE) if len(sys.argv) > 3 else None

    gz = path.lower().endswith(".gz")
    if gz:
        with gzip.open(path, "rb") as f:
            blob = f.read()
    else:
        with open(path, "rb") as f:
            blob = f.read()

    new_blob = patch(blob, min_pages, max_pages)

    backup = path + ".bak"
    if not os.path.exists(backup):
        shutil.copy2(path, backup)

    if gz:
        with gzip.GzipFile(path, "wb", mtime=0) as f:
            f.write(new_blob)
    else:
        with open(path, "wb") as f:
            f.write(new_blob)

    print("Yamalandi: %s (min %d MB, max %s MB)" % (path, min_pages * PAGE // 1048576,
                                                    "ayni" if not max_pages else max_pages * PAGE // 1048576))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
