#!/usr/bin/env python3
"""GrabPack WebGL build icin yerel sunucu.

Unity WebGL derlemesi gzip sikistirmali (.data.gz, .wasm.gz, .framework.js.gz).
Normal bir sunucu bu dosyalari "Content-Encoding: gzip" basligi olmadan servis
ederse tarayici dosyayi cozemez ve Unity su hatayi verir:

  "Unable to parse Build/....framework.js.gz!"

Bu sunucu .gz uzantili dosyalara dogru basliklari ekler, boylece build
tarayicida acilir. Kullanim:

  python serve_webgl.py           (8000 portu, tarayiciyi acar)
  python serve_webgl.py 8080      (baska port)
  python serve_webgl.py 8000 --no-browser
"""

import functools
import http.server
import os
import sys
import threading
import webbrowser

ROOT = os.path.dirname(os.path.abspath(__file__))
if not os.path.isfile(os.path.join(ROOT, "index.html")):
    # Yeni derleme varsa onu kullan, yoksa index.html olan ilk klasoru kok yap.
    preferred = os.path.join(ROOT, "WebGLBuild")
    if os.path.isfile(os.path.join(preferred, "index.html")):
        ROOT = preferred
    else:
        for name in sorted(os.listdir(ROOT)):
            candidate = os.path.join(ROOT, name)
            if os.path.isfile(os.path.join(candidate, "index.html")):
                ROOT = candidate
                break
PORT = 8000

CONTENT_TYPES = {
    ".html": "text/html; charset=utf-8",
    ".js": "text/javascript; charset=utf-8",
    ".mjs": "text/javascript; charset=utf-8",
    ".css": "text/css; charset=utf-8",
    ".json": "application/json",
    ".wasm": "application/wasm",
    ".data": "application/octet-stream",
    ".mem": "application/octet-stream",
    ".unityweb": "application/octet-stream",
    ".png": "image/png",
    ".jpg": "image/jpeg",
    ".jpeg": "image/jpeg",
    ".webp": "image/webp",
    ".ico": "image/x-icon",
    ".svg": "image/svg+xml",
    ".txt": "text/plain; charset=utf-8",
    ".woff": "font/woff",
    ".woff2": "font/woff2",
    ".mp3": "audio/mpeg",
    ".ogg": "audio/ogg",
}


class WebGLHandler(http.server.SimpleHTTPRequestHandler):
    def guess_type(self, path):
        clean = path[:-3] if path.lower().endswith(".gz") else path
        ext = os.path.splitext(clean)[1].lower()
        return CONTENT_TYPES.get(ext, "application/octet-stream")

    def end_headers(self):
        path = self.path.split("?")[0].lower()
        if path.endswith(".gz"):
            # Bu baslik olmadan Unity "Unable to parse ... .gz" hatasi verir.
            self.send_header("Content-Encoding", "gzip")
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def log_message(self, fmt, *args):
        sys.stderr.write("%s - %s\n" % (self.address_string(), fmt % args))


class Server(http.server.ThreadingHTTPServer):
    daemon_threads = True
    allow_reuse_address = True


def main():
    global PORT
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if args:
        PORT = int(args[0])
    open_browser = "--no-browser" not in sys.argv

    handler = functools.partial(WebGLHandler, directory=ROOT)
    url = "http://127.0.0.1:%d/" % PORT

    try:
        httpd = Server(("127.0.0.1", PORT), handler)
    except OSError as exc:
        print("Sunucu baslatilamadi: %s" % exc)
        print("Baska bir port deneyin, ornek: python serve_webgl.py 8080")
        return 1

    print("GrabPack WebGL sunucusu calisiyor: %s" % url)
    print("Kapatmak icin bu pencerede Ctrl+C tuslarina basin.")
    if open_browser:
        threading.Timer(0.8, lambda: webbrowser.open(url)).start()
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        print("\nSunucu kapatildi.")
    finally:
        httpd.server_close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
