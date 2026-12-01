# FEAS02 static file server that hosts a site under a repository-relative subpath,
# mimicking GitHub Pages project hosting (e.g. http://host/<sub>/).
# usage: python serve_subpath.py <site-root> <port> <subpath>
#   site-root must contain <subpath>/ as the published wwwroot directory.
import http.server
import os
import socketserver
import sys

ROOT = os.path.abspath(sys.argv[1])
PORT = int(sys.argv[2])
SUB = sys.argv[3].strip("/")
PREFIX = "/" + SUB
BASE = os.path.normpath(os.path.join(ROOT, SUB))


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=ROOT, **kwargs)

    def do_GET(self):
        # GitHub-Pages-style precompressed negotiation: if Accept-Encoding allows and a
        # .br/.gz sibling exists, serve it with the matching Content-Encoding header.
        enc = self.headers.get("Accept-Encoding", "")
        p = self.translate_path(self.path)
        if os.path.isfile(p):
            cand = None
            if "br" in enc and os.path.isfile(p + ".br"):
                cand = (p + ".br", "br")
            elif "gzip" in enc and os.path.isfile(p + ".gz"):
                cand = (p + ".gz", "gzip")
            if cand:
                self.send_response(200)
                ctype = self.guess_type(p)
                self.send_header("Content-Type", ctype)
                self.send_header("Content-Encoding", cand[1])
                self.send_header("Vary", "Accept-Encoding")
                self.send_header("Content-Length", str(os.path.getsize(cand[0])))
                self.end_headers()
                with open(cand[0], "rb") as f:
                    self.wfile.write(f.read())
                return
        return super().do_GET()

    def translate_path(self, path):
        path = path.split("?", 1)[0].split("#", 1)[0]
        if path == PREFIX or path == PREFIX + "/":
            rel = "index.html"
        elif path.startswith(PREFIX + "/"):
            rel = path[len(PREFIX) + 1:]
        else:
            rel = path.lstrip("/")
        p = os.path.normpath(os.path.join(BASE, rel))
        # containment: never escape the subpath directory
        if p != BASE and not p.startswith(BASE + os.sep):
            p = os.path.join(BASE, "index.html")
        # SPA fallback inside the subpath: unknown paths get index.html
        if not os.path.exists(p) or os.path.isdir(p):
            p = os.path.join(BASE, "index.html")
        return p

    def log_message(self, fmt, *args):
        sys.stderr.write("%s - %s\n" % (self.address_string(), fmt % args))


class Server(socketserver.ThreadingTCPServer):
    daemon_threads = True
    allow_reuse_address = True


with Server(("127.0.0.1", PORT), Handler) as httpd:
    httpd.serve_forever()
