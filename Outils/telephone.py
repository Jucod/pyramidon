"""
Ouvre la version navigateur du jeu aux téléphones de la maison.

    python telephone.py

Le téléphone doit être sur le même wifi que l'ordinateur. Rien ne part sur internet :
l'ordinateur donne le jeu directement au téléphone, tant que cette fenêtre reste ouverte.
Seul le dossier « JeuWeb » est visible.
"""
import functools
import http.server
import os
import socket
import sys

DOSSIER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "JeuWeb")
PORT = 8080


class Page(http.server.SimpleHTTPRequestHandler):
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map,
                      ".js": "text/javascript", ".wasm": "application/wasm", ".data": "application/octet-stream"}

    def guess_type(self, path):
        return super().guess_type(path[:-3] if str(path).endswith(".gz") else path)      # le vrai type du fichier rangé dedans

    def end_headers(self):
        if self.path.split("?")[0].endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")   # le téléphone le déplie tout seul en le recevant
        self.send_header("Cache-Control", "no-cache")      # après une nouvelle fabrication, le téléphone prend la bonne version
        super().end_headers()

    def log_message(self, *a):
        pass


def adresse():
    """L'adresse de cet ordinateur sur le wifi. Aucun message n'est envoyé."""
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as s:
        s.connect(("192.168.1.1", 9))
        return s.getsockname()[0]


if __name__ == "__main__":
    if not os.path.exists(os.path.join(DOSSIER, "index.html")):
        sys.exit("Il n'y a pas encore de version navigateur. Dans Unity : menu Pyramidon > 5.")
    print(f"\n  Sur le téléphone, ouvrir :  http://{adresse()}:{PORT}\n\n  Ctrl+C pour arrêter.")
    print("  Si Windows demande l'autorisation, accepter pour les réseaux privés seulement.")
    try:
        http.server.ThreadingHTTPServer(("0.0.0.0", PORT), functools.partial(Page, directory=DOSSIER)).serve_forever()
    except KeyboardInterrupt:
        print("Terminé.")
