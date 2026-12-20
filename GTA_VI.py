"""
GTA VI - just double-click this file.

It starts a tiny local server and opens the tool fullscreen using Microsoft Edge
(already on every Windows 10/11 PC) or Google Chrome. Nothing else to install.

Close the tool with Alt+F4.
Quick test (20-second download):  python GTA_VI.py --fast
"""
import os
import re
import sys
import time
import shutil
import socket
import tempfile
import threading
import subprocess
import mimetypes
import webbrowser
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from urllib.parse import urlparse, unquote

# Folder that holds index.html + assets (works normally and when built into an exe)
BASE = os.path.abspath(getattr(sys, "_MEIPASS", os.path.dirname(os.path.abspath(__file__))))
STATE = {"last_ping": 0.0, "pinged": False}
ALLOWED_ROOTS = ("assets",)


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def do_HEAD(self):
        self._safe(head=True)

    def do_GET(self):
        self._safe(head=False)

    def _safe(self, head):
        try:
            self._serve(head)
        except (BrokenPipeError, ConnectionResetError, ConnectionAbortedError, OSError):
            pass

    def _plain(self, code, body=b""):
        self.send_response(code)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Connection", "keep-alive")
        self.end_headers()
        if body:
            self.wfile.write(body)

    def _serve(self, head):
        path = unquote(urlparse(self.path).path)
        if path == "/ping":
            STATE["last_ping"] = time.time()
            STATE["pinged"] = True
            return self._plain(204)
        if path in ("/", ""):
            path = "/index.html"

        rel = path.lstrip("/").replace("\\", "/")
        top = rel.split("/")[0]
        if rel != "index.html" and top not in ALLOWED_ROOTS:
            return self._plain(404)
        full = os.path.abspath(os.path.join(BASE, rel))
        ok_index = full == os.path.join(BASE, "index.html")
        ok_assets = full.startswith(os.path.join(BASE, "assets") + os.sep)
        if not (ok_index or ok_assets) or not os.path.isfile(full):
            return self._plain(404)

        size = os.path.getsize(full)
        ctype = mimetypes.guess_type(full)[0] or "application/octet-stream"
        if full.endswith(".html"):
            ctype = "text/html; charset=utf-8"

        start, end, status = 0, size - 1, 200
        rng = self.headers.get("Range")
        if rng:
            m = re.match(r"bytes=(\d*)-(\d*)", rng.strip())
            if m:
                a, b = m.group(1), m.group(2)
                if a == "" and b != "":
                    start = max(0, size - int(b))
                elif a != "":
                    start = int(a)
                    if b != "":
                        end = min(int(b), size - 1)
                if start > end or start >= size:
                    self.send_response(416)
                    self.send_header("Content-Range", f"bytes */{size}")
                    self.send_header("Content-Length", "0")
                    self.end_headers()
                    return
                status = 206

        length = end - start + 1
        self.send_response(status)
        self.send_header("Content-Type", ctype)
        self.send_header("Accept-Ranges", "bytes")
        self.send_header("Content-Length", str(length))
        self.send_header("Cache-Control", "no-store")
        if status == 206:
            self.send_header("Content-Range", f"bytes {start}-{end}/{size}")
        self.end_headers()
        if head:
            return
        with open(full, "rb") as f:
            f.seek(start)
            remaining = length
            while remaining > 0:
                chunk = f.read(min(65536, remaining))
                if not chunk:
                    break
                self.wfile.write(chunk)
                remaining -= len(chunk)


def find_browser():
    cands = []
    for var in ("ProgramFiles", "ProgramFiles(x86)", "LocalAppData"):
        root = os.environ.get(var)
        if root:
            cands.append(("edge", os.path.join(root, "Microsoft", "Edge", "Application", "msedge.exe")))
            cands.append(("chrome", os.path.join(root, "Google", "Chrome", "Application", "chrome.exe")))
    for name, kind in (("msedge", "edge"), ("microsoft-edge", "edge"),
                       ("google-chrome", "chrome"), ("chromium", "chrome"), ("chrome", "chrome")):
        p = shutil.which(name)
        if p:
            cands.append((kind, p))
    for kind, p in cands:
        if os.path.isfile(p):
            return kind, p
    return None, None


def hide_console():
    if os.name == "nt":
        try:
            import ctypes
            hwnd = ctypes.windll.kernel32.GetConsoleWindow()
            if hwnd:
                ctypes.windll.user32.ShowWindow(hwnd, 0)
        except Exception:
            pass


def main():
    fast = "--fast" in sys.argv

    for needed in ("index.html", os.path.join("assets", "first_intro.mp4"),
                   os.path.join("assets", "second_intro.mp4"), os.path.join("assets", "bg.png")):
        if not os.path.isfile(os.path.join(BASE, needed)):
            print(f"Missing file: {needed}\nKeep GTA_VI.py in the same folder as index.html and the assets folder.")
            input("Press Enter to close...")
            return

    # free port
    s = socket.socket()
    s.bind(("127.0.0.1", 0))
    port = s.getsockname()[1]
    s.close()

    server = ThreadingHTTPServer(("127.0.0.1", port), Handler)
    server.daemon_threads = True
    threading.Thread(target=server.serve_forever, daemon=True).start()

    url = f"http://127.0.0.1:{port}/index.html" + ("?fast=1" if fast else "?fast=0")
    kind, exe = find_browser()
    profile = tempfile.mkdtemp(prefix="gtavi_profile_")
    proc = None

    if exe:
        args = [exe,
                "--autoplay-policy=no-user-gesture-required",
                "--no-first-run", "--no-default-browser-check",
                "--user-data-dir=" + profile,
                "--disable-session-crashed-bubble", "--disable-infobars",
                "--overscroll-history-navigation=0",
                "--kiosk"]
        if kind == "edge":
            args.append("--edge-kiosk-type=fullscreen")
        args.append(url)
        proc = subprocess.Popen(args)
        time.sleep(2)
        hide_console()
    else:
        print("Edge/Chrome not found - opening your default browser. Press F11 for fullscreen.")
        webbrowser.open(url)

    started = time.time()
    try:
        while True:
            time.sleep(1)
            now = time.time()
            if STATE["pinged"]:
                if now - STATE["last_ping"] > 12:      # window closed
                    break
            elif now - started > 40:                    # never opened
                break
            if proc is not None and proc.poll() is not None and not STATE["pinged"] and now - started > 15:
                break
    except KeyboardInterrupt:
        pass
    finally:
        try:
            server.shutdown()
        except Exception:
            pass
        if proc is not None and proc.poll() is None:
            try:
                proc.terminate()
            except Exception:
                pass
        shutil.rmtree(profile, ignore_errors=True)


if __name__ == "__main__":
    main()
