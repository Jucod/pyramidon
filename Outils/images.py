# -*- coding: utf-8 -*-
"""
Fabrique les images du jeu : dessins des enigmes, hieroglyphes, papyrus, icones.
Les dessins viennent des emojis de Windows (usage familial) ; pyramide et momie
sont dessinees ici.

Lancer :  python images.py     (demande Pillow et numpy)
"""
import json
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ICI = os.path.dirname(os.path.abspath(__file__))
RACINE = os.path.join(ICI, "..", "Assets", "_Pyramidiot")
DESSINS = os.path.join(RACINE, "Resources", "Dessins")
TEXTURES = os.path.join(RACINE, "Art", "Textures")
UI = os.path.join(RACINE, "Resources", "UI")
for d in (DESSINS, TEXTURES, UI):
    os.makedirs(d, exist_ok=True)

EMOJI = {
    "abeille": "🐝", "araignee": "🕷️", "ballon": "⚽", "banane": "🍌", "bateau": "⛵", "cadeau": "🎁",
    "canard": "🦆", "chapeau": "🎩", "chat": "🐱", "cheval": "🐴", "cle": "🔑", "couronne": "👑",
    "diamant": "💎", "etoile": "⭐", "lapin": "🐰", "loup": "🐺", "lune": "🌙", "moto": "🏍️",
    "mouche": "🪰", "mouton": "🐑", "papillon": "🦋", "piece": "🪙", "poisson": "🐟", "pomme": "🍎",
    "poule": "🐔", "robe": "👗", "robot": "🤖", "scarabee": "🪲", "serpent": "🐍", "singe": "🐵",
    "soleil": "☀️", "souris": "🐭", "tomate": "🍅", "tortue": "🐢", "tulipe": "🌷", "vase": "🏺", "velo": "🚲",
    # le donjon du chevalier
    "chateau": "🏰", "dragon": "🐉", "epee": "🗡️", "bouclier": "🛡️", "roi": "🤴", "reine": "👸", "livre": "📖",
    "bougie": "🕯️", "fromage": "🧀", "hibou": "🦉", "lit": "🛏️", "porte": "🚪", "vache": "🐮", "cochon": "🐷",
    "grenouille": "🐸", "fraise": "🍓", "gateau": "🎂", "renard": "🦊", "cerise": "🍒", "balai": "🧹",
    "potion": "🧪", "magicien": "🧙", "champignon": "🍄",
}
police = ImageFont.truetype("C:/Windows/Fonts/seguiemj.ttf", 220)


def cadre(im, taille=256, marge=14):
    b = im.getbbox()
    im = im.crop(b)
    k = (taille - 2 * marge) / max(im.size)
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    out = Image.new("RGBA", (taille, taille), (0, 0, 0, 0))
    out.alpha_composite(im, ((taille - im.width) // 2, (taille - im.height) // 2))
    return out


def emoji(c):
    im = Image.new("RGBA", (420, 420), (0, 0, 0, 0))
    ImageDraw.Draw(im).text((60, 60), c, font=police, embedded_color=True, fill=(60, 40, 30, 255))
    return cadre(im)


def dessine(fn, n=1024):
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    fn(ImageDraw.Draw(im), n)
    return cadre(im)


def pyramide(d, n):
    d.polygon([(n * .5, n * .16), (n * .04, n * .86), (n * .62, n * .86)], fill="#F6C65B")
    d.polygon([(n * .5, n * .16), (n * .62, n * .86), (n * .96, n * .78)], fill="#C98A2E")
    for k in (.35, .52, .69):
        y = n * (.16 + k * .7)
        d.line([(n * (.5 - .46 * k), y), (n * (.5 + .12 * k), y)], fill="#D9A23F", width=int(n * .012))
    d.polygon([(n * .3, n * .86), (n * .3, n * .7), (n * .36, n * .64), (n * .42, n * .7), (n * .42, n * .86)], fill="#6B3E1B")


def momie(d, n):
    d.rounded_rectangle([n * .3, n * .46, n * .7, n * .97], n * .16, fill="#E9DFC3")
    d.ellipse([n * .2, n * .04, n * .8, n * .6], fill="#F5EDD6")
    for y0, y1 in ((.16, .10), (.24, .20), (.44, .48), (.52, .50), (.64, .60), (.74, .77), (.86, .82)):
        x = .27 if y0 < .55 else .32
        d.line([(n * x, n * y0), (n * (1 - x), n * y1)], fill="#CDBB8C", width=int(n * .018))
    d.rounded_rectangle([n * .25, n * .27, n * .75, n * .42], n * .06, fill="#4A3524")
    for cx in (.39, .61):
        d.ellipse([n * (cx - .055), n * .29, n * (cx + .055), n * .40], fill="#FFFFFF")
        d.ellipse([n * (cx - .02), n * .32, n * (cx + .035), n * .385], fill="#22150C")


for nom, c in EMOJI.items():
    emoji(c).save(os.path.join(DESSINS, nom + ".png"))
dessine(pyramide).save(os.path.join(DESSINS, "pyramide.png"))
dessine(momie).save(os.path.join(DESSINS, "fantome.png"))



def horloge(h, m=0):
    def f(d, n):
        c = n * .5
        d.ellipse([n * .02, n * .02, n * .98, n * .98], fill="#8A5327")
        d.ellipse([n * .07, n * .07, n * .93, n * .93], fill="#FFFDF5")
        for i in range(60):
            a = i * math.pi / 30
            if i % 5:
                d.ellipse([c + math.sin(a) * n * .40 - 3, c - math.cos(a) * n * .40 - 3, c + math.sin(a) * n * .40 + 3, c - math.cos(a) * n * .40 + 3], fill="#B79A78")
        chiffres = ImageFont.truetype("C:/Windows/Fonts/comicbd.ttf", int(n * .115))
        for i in range(1, 13):
            a = i * math.pi / 6
            d.text((c + math.sin(a) * n * .345, c - math.cos(a) * n * .345), str(i), font=chiffres, fill="#3B2412", anchor="mm")
        # petite aiguille rouge pour les heures, grande aiguille bleue pour les minutes
        for angle, l, w, col in ((m * 6, .29, .035, "#1F6F8B"), ((h % 12) * 30 + m * .5, .19, .06, "#D9402E")):
            a = math.radians(angle)
            x, y = c + math.sin(a) * n * l, c - math.cos(a) * n * l
            d.line([(c, c), (x, y)], fill=col, width=int(n * w))
            d.ellipse([x - n * w / 2, y - n * w / 2, x + n * w / 2, y + n * w / 2], fill=col)
        d.ellipse([c - n * .045, c - n * .045, c + n * .045, c + n * .045], fill="#3B2412")
    return f


def euro(v):
    def f(d, n):
        g = 0 if v == 2 else .09                               # la piece de 1 euro est plus petite
        dehors, dedans = ("#D9DDE2", "#E8BC4A") if v == 2 else ("#E8BC4A", "#D9DDE2")
        d.rectangle([0, 0, n - 1, n - 1], fill=(0, 0, 0, 1))      # garde la taille relative des pieces
        d.ellipse([n * g, n * g, n * (1 - g), n * (1 - g)], fill="#8C8F96" if v == 2 else "#A97C22")
        d.ellipse([n * (g + .02), n * (g + .02), n * (.98 - g), n * (.98 - g)], fill=dehors)
        d.ellipse([n * (g + .13), n * (g + .13), n * (.87 - g), n * (.87 - g)], fill=dedans)
        d.text((n * .5, n * .40), str(v), font=ImageFont.truetype("C:/Windows/Fonts/comicbd.ttf", int(n * .46)), fill="#3B2412", anchor="mm")
        d.text((n * .5, n * .70), "euro" if v == 1 else "euros", font=ImageFont.truetype("C:/Windows/Fonts/comicbd.ttf", int(n * .14)), fill="#3B2412", anchor="mm")
    return f


def forme(nom, col):
    def f(d, n):
        w = int(n * .035)
        if nom == "carre":
            d.rounded_rectangle([n * .1, n * .1, n * .9, n * .9], n * .02, fill=col, outline="#3B2412", width=w)
        elif nom == "rectangle":
            d.rounded_rectangle([0, n * .25, n - 1, n * .75], n * .02, fill=col, outline="#3B2412", width=w)
        elif nom == "rond":
            d.ellipse([n * .06, n * .06, n * .94, n * .94], fill=col, outline="#3B2412", width=w)
        else:
            d.polygon([(n * .5, n * .05), (n * .02, n * .92), (n * .98, n * .92)], fill="#3B2412")
            d.polygon([(n * .5, n * .125), (n * .08, n * .885), (n * .92, n * .885)], fill=col)
    return f


for x in range(1, 13):
    dessine(horloge(x)).save(os.path.join(DESSINS, f"heure_{x}.png"))
    dessine(horloge(x, 30)).save(os.path.join(DESSINS, f"heure_{x}_30.png"))
for x in (1, 2):
    dessine(euro(x)).save(os.path.join(DESSINS, f"euro{x}.png"))
for x, col in (("carre", "#2FA7B8"), ("rectangle", "#F2B632"), ("rond", "#D9402E"), ("triangle", "#3FA65A")):
    dessine(forme(x, col)).save(os.path.join(DESSINS, x + ".png"))

besoin = json.load(open(os.path.join(ICI, "_genere", "images.json"), encoding="utf-8"))
manque = [b for b in besoin if not os.path.exists(os.path.join(DESSINS, b + ".png"))]
assert not manque, f"images manquantes : {manque}"


# ---------------------------------------------------------------- textures 3D
def bruit(n, octaves=(4, 8, 16, 32, 64), graine=1):
    """Bruit doux qui se raccorde sur les bords."""
    r = np.random.default_rng(graine)
    s = np.zeros((n, n))
    for i, o in enumerate(octaves):
        g = r.random((o, o))
        g = np.pad(g, ((0, 1), (0, 1)), mode="wrap")
        x = np.linspace(0, o, n, endpoint=False)
        xi = x.astype(int)
        f = x - xi
        f = f * f * (3 - 2 * f)
        a = g[xi][:, xi] * (1 - f) + g[xi][:, xi + 1] * f
        b = g[xi + 1][:, xi] * (1 - f) + g[xi + 1][:, xi + 1] * f
        s += (a * (1 - f[:, None]) + b * f[:, None]) / (i + 1.4)
    s -= s.min()
    return s / s.max()


def normale(h, force):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * force
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * force
    z = np.ones_like(h)
    l = np.sqrt(dx * dx + dy * dy + 1)
    n = np.stack([-dx / l, dy / l, z / l], -1)
    return Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8), "RGB")


def blocs(n=1024, rangs=4, graine=3):
    """Mur en gros blocs de gres, avec joints creux."""
    rnd = random.Random(graine)
    h = Image.new("L", (n, n), 40)
    teinte = Image.new("L", (n, n), 128)
    d, t = ImageDraw.Draw(h), ImageDraw.Draw(teinte)
    hr = n // rangs
    for r in range(rangs):
        dec = (hr // 2) if r % 2 else 0
        larg = [hr * 2] * (n // (hr * 2))
        x = dec
        for w in larg:
            v, c = rnd.randint(196, 232), rnd.randint(104, 152)
            for ox in (0, -n):
                box = [x + 7 + ox, r * hr + 7, x + w - 7 + ox, (r + 1) * hr - 7]
                d.rounded_rectangle(box, 20, fill=v)
                t.rounded_rectangle(box, 20, fill=c)
            x += w
    h = h.filter(ImageFilter.GaussianBlur(4))
    return np.asarray(h) / 255., np.asarray(teinte.filter(ImageFilter.GaussianBlur(2))) / 255.


def couleur(base, h, t, grain, ombre=.55):
    base = np.array(base) / 255.
    lum = (ombre + (1 - ombre) * np.clip((h - .15) / .7, 0, 1)) * (.86 + .28 * t) * (.90 + .20 * grain)
    im = np.clip(base[None, None] * lum[..., None], 0, 1)
    return (im * 255).astype(np.uint8)


def moellons(n=1024, rangs=6, graine=4):
    """Mur de chateau : pierres de tailles variees, bien rondes."""
    rnd = random.Random(graine)
    h, teinte = Image.new("L", (n, n), 30), Image.new("L", (n, n), 128)
    d, t = ImageDraw.Draw(h), ImageDraw.Draw(teinte)
    hr = n / rangs
    for r in range(rangs):
        parts = [rnd.uniform(.8, 1.7) for _ in range(5)]
        x = rnd.uniform(0, n / 5)
        for w in (p / sum(parts) * n for p in parts):
            v, c = rnd.randint(180, 235), rnd.randint(88, 168)
            for ox in (0, -n):
                box = [x + 7 + ox, r * hr + 7, x + w - 7 + ox, (r + 1) * hr - 7]
                d.rounded_rectangle(box, 34, fill=v)
                t.rounded_rectangle(box, 34, fill=c)
            x += w
    return (np.asarray(h.filter(ImageFilter.GaussianBlur(6))) / 255., np.asarray(teinte.filter(ImageFilter.GaussianBlur(2))) / 255.)


def planches(n=1024, nb=5, graine=6):
    """Plancher et portes de bois."""
    rnd = random.Random(graine)
    h, teinte = np.zeros((n, n)), np.zeros((n, n))
    veines = bruit(n, (3, 6, 12), graine)
    y, x = np.mgrid[0:n, 0:n]
    for i in range(nb):
        a, b = round(i * n / nb), round((i + 1) * n / nb)
        bord = np.clip(np.minimum(y - a, b - 1 - y) / 12, 0, 1)[a:b]
        fil = np.sin((y[a:b] / n * 46 + veines[a:b] * 5 + i * 1.7) * 2 * math.pi) * .5 + .5
        h[a:b] = bord * (.80 + .14 * fil)
        teinte[a:b] = rnd.uniform(.35, .65) + fil * .12
    return h, teinte


g1, g2 = bruit(1024, graine=5), bruit(1024, (16, 32, 64, 128), graine=9)
h, t = blocs()
Image.fromarray(couleur((232, 186, 120), h, t, g1 * .6 + g2 * .4)).save(os.path.join(TEXTURES, "mur.png"))
normale(h * .9 + g2 * .10, 7).save(os.path.join(TEXTURES, "mur_n.png"))

h2, t2 = blocs(rangs=2, graine=8)
Image.fromarray(couleur((244, 204, 140), h2, t2, g1 * .5 + g2 * .5, .62)).save(os.path.join(TEXTURES, "sol.png"))
normale(h2 * .8 + g2 * .10, 6).save(os.path.join(TEXTURES, "sol_n.png"))

rides = (np.sin((np.linspace(0, 1, 1024)[:, None] * 14 + bruit(1024, (3, 6), 21) * 1.6) * 2 * math.pi) * .5 + .5)
sable = np.array((246, 208, 138)) / 255.
Image.fromarray((np.clip(sable * (.88 + .10 * rides + .08 * g2)[..., None], 0, 1) * 255).astype(np.uint8)).save(
    os.path.join(TEXTURES, "sable.png"))
normale(rides * .35 + g2 * .1, 5).save(os.path.join(TEXTURES, "sable_n.png"))

# Le donjon : pierre grise, dalles, bois, herbe, eau et bandeau aux couleurs du roi
def pose(nom, h, t, base, grain, ombre, relief, force):
    Image.fromarray(couleur(base, h, t, grain, ombre)).save(os.path.join(TEXTURES, nom + ".png"))
    normale(h * relief + g2 * .10, force).save(os.path.join(TEXTURES, nom + "_n.png"))


hm, tm = moellons()
pose("mur_chateau", hm, tm, (176, 180, 196), g1 * .6 + g2 * .4, .42, .9, 7)
hd, td = blocs(rangs=2, graine=15)
pose("sol_chateau", hd, td, (214, 214, 222), g1 * .5 + g2 * .5, .55, .8, 6)
hb, tb = planches()
pose("bois", hb, tb, (178, 116, 66), g2, .35, .8, 5)
brins = bruit(1024, (32, 64, 128, 256), 31)
herbe = np.array((116, 190, 84)) / 255. * (.74 + .26 * brins + .16 * g1)[..., None]
Image.fromarray((np.clip(herbe, 0, 1) * 255).astype(np.uint8)).save(os.path.join(TEXTURES, "herbe.png"))
normale(brins * .5, 5).save(os.path.join(TEXTURES, "herbe_n.png"))
vagues = np.abs(bruit(1024, (4, 8, 16), 41) - .5) * 2
eau = np.array((52, 132, 178)) / 255. * (.8 + .2 * g1)[..., None] + (np.clip(1 - vagues * 3, 0, 1) ** 2 * .16)[..., None]
Image.fromarray((np.clip(eau, 0, 1) * 255).astype(np.uint8)).save(os.path.join(TEXTURES, "eau.png"))
normale(vagues * .6, 4).save(os.path.join(TEXTURES, "eau_n.png"))


def bandeau():
    """Quatre ecussons, un par carreau de 512."""
    im = Image.new("RGB", (2048, 512), "#8E1F2B")
    d = ImageDraw.Draw(im)
    for y0, y1, col in ((0, 46, "#E5B22E"), (46, 64, "#5E1019"), (448, 466, "#5E1019"), (466, 512, "#E5B22E")):
        d.rectangle([0, y0, 2048, y1], fill=col)
    for i in range(4):
        cx, a, b = i * 512 + 256, *(("#1F4F8B", "#F5EDD6") if i % 2 == 0 else ("#E5B22E", "#8E1F2B"))
        ecu = [(cx - 110, 110), (cx + 110, 110), (cx + 110, 270), (cx + 70, 350), (cx, 408), (cx - 70, 350), (cx - 110, 270)]
        d.polygon([(cx + (x - cx) * 1.13, 256 + (y - 256) * 1.1) for x, y in ecu], fill="#F2D27A")
        d.polygon(ecu, fill=a)
        if i % 2 == 0:
            d.rectangle([cx - 22, 110, cx + 22, 398], fill=b)
            d.rectangle([cx - 110, 196, cx + 110, 240], fill=b)
        else:
            d.polygon([(cx - 78, 290), (cx - 90, 170), (cx - 40, 226), (cx, 150), (cx + 40, 226), (cx + 90, 170), (cx + 78, 290)], fill=b)
        for s in (-1, 1):
            d.polygon([(cx + s * 196, 256), (cx + s * 226, 216), (cx + s * 256, 256), (cx + s * 226, 296)], fill="#E5B22E")
    im.resize((1024, 256), Image.LANCZOS).save(os.path.join(TEXTURES, "bandeau.png"))


bandeau()


def tapisserie(nom, fond, motif):
    """Grande tapisserie : un animal brode, avec un bord dore."""
    n = 1024
    im = Image.new("RGBA", (n, n), fond)
    sombre = tuple(int(int(fond[i:i + 2], 16) * .78) for i in (1, 3, 5)) + (255,)
    d = ImageDraw.Draw(im)
    for i in range(-8, 16):
        for j in range(-1, 10):
            x, y = i * 128 + (j % 2) * 64, j * 128
            d.polygon([(x, y - 22), (x + 16, y), (x, y + 22), (x - 16, y)], fill=sombre)
    d.rectangle([0, 0, n - 1, n - 1], outline="#E5B22E", width=54)
    d.rectangle([70, 70, n - 71, n - 71], outline="#F2D27A", width=10)
    m = emoji(motif).resize((640, 640), Image.LANCZOS)
    gris = np.asarray(m).astype(float)
    k = (gris[..., :3] @ np.array([.3, .59, .11]) / 255)[..., None]
    or_ = np.concatenate([np.array((120, 70, 20)) * (1 - k) + np.array((255, 222, 130)) * k, gris[..., 3:]], -1)
    im.alpha_composite(Image.fromarray(or_.astype(np.uint8), "RGBA"), (192, 192))
    tissu = (.90 + .10 * np.sin(np.arange(n) * 2 * math.pi / 8))[:, None, None]
    a = np.asarray(im.convert("RGB")) * tissu * (.86 + .2 * g1)[..., None]
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(TEXTURES, nom + ".png"))


tapisserie("tapisserie_a", "#8E1F2B", "🦁")
tapisserie("tapisserie_b", "#1F4F8B", "🐉")

# Fresques : hieroglyphes graves, avec une bande de couleur en haut et en bas
hiero = ImageFont.truetype("C:/Windows/Fonts/seguihis.ttf", 150)
SIGNES = [chr(c) for c in (0x13000, 0x13080, 0x13153, 0x1313F, 0x13171, 0x131CB, 0x131F3, 0x13216, 0x13254, 0x1328B,
                           0x132F4, 0x13302, 0x1330B, 0x13191, 0x1319B, 0x130ED, 0x130C0, 0x130E0, 0x13182, 0x131A3)]
PEINT = ["#1F6F8B", "#B5432E", "#2E7D5B", "#7A4A1E", "#C98A12"]


def fresque(nom, graine, colonnes=6, lignes=5, n=1024):
    rnd = random.Random(graine)
    fond = couleur((238, 200, 138), np.full((n, n), .85), np.full((n, n), .5), g1 * .5 + g2 * .5)
    im = Image.fromarray(fond).convert("RGBA")
    creux = Image.new("L", (n, n), 0)
    d, c = ImageDraw.Draw(im), ImageDraw.Draw(creux)
    for y0, y1, col in ((0, 26, "#1F6F8B"), (26, 48, "#D9A021"), (48, 66, "#B5432E"),
                        (n - 66, n - 48, "#B5432E"), (n - 48, n - 26, "#D9A021"), (n - 26, n, "#1F6F8B")):
        d.rectangle([0, y0, n, y1], fill=col)
    lw, lh = n / colonnes, (n - 160) / lignes
    for i in range(colonnes):
        d.line([(i * lw, 70), (i * lw, n - 70)], fill="#A9742F", width=5)
        c.line([(i * lw, 70), (i * lw, n - 70)], fill=150, width=5)
        for j in range(lignes):
            s = rnd.choice(SIGNES)
            b = d.textbbox((0, 0), s, font=hiero)
            x = i * lw + (lw - (b[2] - b[0])) / 2 - b[0]
            y = 80 + j * lh + (lh - (b[3] - b[1])) / 2 - b[1]
            d.text((x, y), s, font=hiero, fill=rnd.choice(PEINT), stroke_width=2, stroke_fill=None)
            c.text((x, y), s, font=hiero, fill=255, stroke_width=2)
    im.convert("RGB").save(os.path.join(TEXTURES, nom + ".png"))
    creux = np.asarray(creux.filter(ImageFilter.GaussianBlur(2))) / 255.
    normale(1 - creux * .8 + g2 * .08, 5).save(os.path.join(TEXTURES, nom + "_n.png"))
    Image.fromarray((creux * 255).astype(np.uint8)).save(os.path.join(TEXTURES, nom + "_e.png"))


fresque("fresque_a", 4)
fresque("fresque_b", 12, colonnes=5)


# ---------------------------------------------------------------- interface
def carte(nom, taille, rayon, fond, bord, epais, lueur=True):
    k = 4
    w = taille * k
    im = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([0, 0, w - 1, w - 1], rayon * k, fill=bord)
    e = epais * k
    d.rounded_rectangle([e, e, w - 1 - e, w - 1 - e], (rayon - epais) * k, fill=fond)
    im.resize((taille, taille), Image.LANCZOS).save(os.path.join(UI, nom + ".png"))


carte("rond", 128, 40, "#FFFFFF", "#FFFFFF", 0)           # teinte dans Unity
carte("rond_bord", 128, 40, "#FFFFFF", "#FFFFFF", 0)
im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
d.rounded_rectangle([0, 0, 511, 511], 160, fill="#FFFFFF")
d.rounded_rectangle([34, 34, 477, 477], 126, fill=(0, 0, 0, 0))
im.resize((128, 128), Image.LANCZOS).save(os.path.join(UI, "rond_bord.png"))

im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
ImageDraw.Draw(im).ellipse([4, 4, 507, 507], fill="#FFFFFF")
im.resize((256, 256), Image.LANCZOS).save(os.path.join(UI, "disque.png"))

im = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
ImageDraw.Draw(im).polygon([(28, 20), (228, 20), (110, 236)], fill="#FFFFFF")
im.resize((64, 64), Image.LANCZOS).save(os.path.join(UI, "queue.png"))

y, x = np.mgrid[0:256, 0:256]
r = np.clip(1 - np.hypot(x - 127.5, y - 127.5) / 127.5, 0, 1)
halo = np.zeros((256, 256, 4), np.uint8)
halo[..., :3] = 255
halo[..., 3] = (r ** 2.2 * 255).astype(np.uint8)
Image.fromarray(halo, "RGBA").save(os.path.join(UI, "halo.png"))
Image.fromarray(halo, "RGBA").save(os.path.join(TEXTURES, "halo.png"))

ang = np.arctan2(y - 127.5, x - 127.5)
rayons = (np.cos(ang * 12) * .5 + .5) ** 1.5 * np.clip(1 - np.hypot(x - 127.5, y - 127.5) / 127.5, 0, 1) ** .8
ray = np.zeros((256, 256, 4), np.uint8)
ray[..., :3] = 255
ray[..., 3] = (rayons * 255).astype(np.uint8)
Image.fromarray(ray, "RGBA").resize((512, 512), Image.BICUBIC).save(os.path.join(UI, "rayons.png"))


def coeur(d, n):
    r = n * .235
    d.ellipse([n * .5 - 2 * r, n * .16, n * .5, n * .16 + 2 * r], fill="#FFFFFF")
    d.ellipse([n * .5, n * .16, n * .5 + 2 * r, n * .16 + 2 * r], fill="#FFFFFF")
    d.polygon([(n * .5 - 1.86 * r, n * .16 + 1.5 * r), (n * .5 + 1.86 * r, n * .16 + 1.5 * r), (n * .5, n * .88)], fill="#FFFFFF")
    d.rectangle([n * .5 - .6 * r, n * .16 + r, n * .5 + .6 * r, n * .16 + 1.7 * r], fill="#FFFFFF")


def flamme(d, n):
    d.polygon([(n * .42, n * .5), (n * .58, n * .5), (n * .54, n * .97), (n * .46, n * .97)], fill="#8A5327")
    d.rounded_rectangle([n * .37, n * .46, n * .63, n * .56], n * .03, fill="#D9A021")
    d.ellipse([n * .3, n * .14, n * .7, n * .5], fill="#FF8A1F")
    d.polygon([(n * .32, n * .25), (n * .5, n * .0), (n * .68, n * .25)], fill="#FF8A1F")
    d.ellipse([n * .39, n * .24, n * .61, n * .48], fill="#FFE066")


def lasso(d, n):
    w = int(n * .075)
    d.ellipse([n * .12, n * .06, n * .88, n * .56], outline="#C98A3C", width=w)
    d.arc([n * .2, n * .28, n * 1.0, n * 1.1], 175, 268, fill="#C98A3C", width=w)
    d.line([(n * .235, n * .66), (n * .3, n * .95)], fill="#C98A3C", width=w)
    d.ellipse([n * .40, n * .49, n * .56, n * .64], fill="#8A5327")


def epee(d, n):
    d.polygon([(n * .5, n * .0), (n * .59, n * .12), (n * .59, n * .64), (n * .41, n * .64), (n * .41, n * .12)], fill="#DCE8F2")
    d.polygon([(n * .5, n * .0), (n * .59, n * .12), (n * .59, n * .64), (n * .5, n * .64)], fill="#AFC4D6")
    d.rounded_rectangle([n * .27, n * .62, n * .73, n * .71], n * .04, fill="#E5B22E")
    d.rectangle([n * .455, n * .70, n * .545, n * .9], fill="#8A5327")
    d.ellipse([n * .43, n * .87, n * .57, n * 1.0], fill="#E5B22E")


def arc(d, n):
    d.arc([n * -.2, n * .04, n * .66, n * .96], -78, 78, fill="#A8652A", width=int(n * .08))
    d.line([(n * .31, n * .06), (n * .31, n * .94)], fill="#F5EDD6", width=int(n * .022))
    d.line([(n * .12, n * .5), (n * .86, n * .5)], fill="#8A5327", width=int(n * .04))
    d.polygon([(n * .84, n * .41), (n * 1.0, n * .5), (n * .84, n * .59)], fill="#DCE8F2")
    d.polygon([(n * .08, n * .42), (n * .22, n * .5), (n * .08, n * .58)], fill="#D9402E")


def ailes(d, n):
    for s in (-1, 1):
        for i, c in enumerate(("#1F6F8B", "#2FA7B8", "#F2C230", "#D9402E")):
            a = 1 - i * .2
            cx = n * .5 + s * n * .02
            d.pieslice([cx - n * .48 * a, n * .5 - n * .42 * a, cx + n * .48 * a, n * .5 + n * .42 * a],
                       *((-62, 38) if s > 0 else (142, 242)), fill=c)
    d.ellipse([n * .42, n * .40, n * .58, n * .62], fill="#E5B22E")


def soleil(d, n):
    for i in range(12):
        a = i * math.pi / 6
        p = [(n * .5 + math.cos(a + k) * n * r, n * .5 + math.sin(a + k) * n * r) for k, r in ((-.16, .33), (0, .5), (.16, .33))]
        d.polygon(p, fill="#FF9F1C")
    d.ellipse([n * .2, n * .2, n * .8, n * .8], fill="#FFD23F")


def chapeau(d, n):
    d.ellipse([n * .02, n * .56, n * .98, n * .84], fill="#7C4A20")
    d.ellipse([n * .02, n * .53, n * .98, n * .78], fill="#A8692F")
    d.polygon([(n * .27, n * .64), (n * .32, n * .28), (n * .41, n * .2), (n * .5, n * .26), (n * .59, n * .2), (n * .68, n * .28), (n * .73, n * .64)], fill="#B87838")
    d.pieslice([n * .27, n * .54, n * .73, n * .74], 0, 180, fill="#B87838")
    d.polygon([(n * .285, n * .53), (n * .715, n * .53), (n * .73, n * .64), (n * .27, n * .64)], fill="#4A2A14")
    d.pieslice([n * .27, n * .56, n * .73, n * .73], 0, 180, fill="#4A2A14")


def cape(d, n):
    d.polygon([(n * .34, n * .1), (n * .66, n * .1), (n * .92, n * .92), (n * .7, n * .86), (n * .5, n * .94), (n * .3, n * .86), (n * .08, n * .92)], fill="#F2B632")
    for a, b in ((.42, .3), (.5, .5), (.58, .7)):
        d.line([(n * a, n * .18), (n * b, n * .88)], fill="#C98A12", width=int(n * .025))
    d.rounded_rectangle([n * .3, n * .05, n * .7, n * .17], n * .05, fill="#1F6F8B")
    d.ellipse([n * .43, n * .04, n * .57, n * .18], fill="#D9402E")


def nemes(d, n):
    d.pieslice([n * .14, n * .04, n * .86, n * .84], 180, 360, fill="#F2B632")
    for s in (0, 1):
        x = (lambda v: n * v) if s == 0 else (lambda v: n * (1 - v))
        d.polygon([(x(.14), n * .43), (x(.33), n * .43), (x(.36), n * .96), (x(.04), n * .9)], fill="#F2B632")
        for i in range(4):
            y = .50 + i * .115
            d.polygon([(x(.13 - i * .022), n * y), (x(.335 + i * .006), n * y), (x(.337 + i * .006), n * (y + .055)), (x(.12 - i * .022), n * (y + .055))], fill="#1F5FA8")
    for r in (.31, .22, .13):
        d.arc([n * (.5 - r), n * (.44 - r), n * (.5 + r), n * (.44 + r)], 180, 360, fill="#1F5FA8", width=int(n * .045))
    d.rectangle([n * .16, n * .40, n * .84, n * .47], fill="#D9402E")
    d.ellipse([n * .43, n * .27, n * .57, n * .46], fill="#FFE066")


def casque(d, n):
    d.pieslice([n * .16, n * .10, n * .84, n * .86], 180, 360, fill="#C9D3DE")
    d.rounded_rectangle([n * .16, n * .46, n * .84, n * .90], n * .08, fill="#C9D3DE")
    d.pieslice([n * .5, n * .10, n * .84, n * .86], 270, 360, fill="#A3B2C2")
    d.polygon([(n * .5, n * .46), (n * .84, n * .46), (n * .84, n * .84), (n * .78, n * .90), (n * .5, n * .90)], fill="#A3B2C2")
    d.rounded_rectangle([n * .24, n * .44, n * .76, n * .54], n * .04, fill="#2A2F3A")
    d.rectangle([n * .46, n * .12, n * .54, n * .90], fill="#E5B22E")
    for y in (.63, .71, .79):
        for x in (.30, .37, .63, .70):
            d.ellipse([n * (x - .017), n * (y - .017), n * (x + .017), n * (y + .017)], fill="#2A2F3A")
    d.polygon([(n * .48, n * .13), (n * .30, n * .10), (n * .16, n * .0), (n * .42, n * .0), (n * .60, n * .03), (n * .54, n * .13)], fill="#D9402E")


def bouclier(d, n):
    def ecu(k, col):
        p = [(-.40, -.44), (.40, -.44), (.40, .06), (.26, .32), (0, .50), (-.26, .32), (-.40, .06)]
        d.polygon([(n * (.5 + x * k), n * (.5 + y * k)) for x, y in p], fill=col)
    ecu(1, "#E5B22E"); ecu(.84, "#1F4F8B")
    d.rectangle([n * .45, n * .13, n * .55, n * .90], fill="#F5EDD6")
    d.rectangle([n * .165, n * .36, n * .835, n * .46], fill="#F5EDD6")
    d.ellipse([n * .40, n * .31, n * .60, n * .51], fill="#E5B22E")


def bottes(d, n):
    for dx, col, fonce in ((.40, "#B8842E", "#8A5F1C"), (.0, "#E5B22E", "#B8842E")):
        d.rounded_rectangle([n * (.12 + dx), n * .18, n * (.40 + dx), n * .80], n * .05, fill=col)
        d.pieslice([n * (.10 + dx), n * .56, n * (.62 + dx), n * 1.0], 180, 360, fill=col)
        d.rectangle([n * (.12 + dx), n * .77, n * (.62 + dx), n * .82], fill="#5A3A1E")
        d.rounded_rectangle([n * (.09 + dx), n * .14, n * (.43 + dx), n * .27], n * .04, fill="#D9402E")
        for i in range(3):
            d.polygon([(n * (.14 + dx), n * (.36 + i * .08)), (n * (-.08 + dx + i * .05), n * (.28 + i * .09)), (n * (.14 + dx), n * (.43 + i * .08))], fill="#F5FAFF")


def cape_rouge(d, n):
    d.polygon([(n * .34, n * .1), (n * .66, n * .1), (n * .92, n * .92), (n * .7, n * .86), (n * .5, n * .94), (n * .3, n * .86), (n * .08, n * .92)], fill="#D9402E")
    for a, b in ((.42, .3), (.5, .5), (.58, .7)):
        d.line([(n * a, n * .18), (n * b, n * .88)], fill="#9E2418", width=int(n * .025))
    d.rounded_rectangle([n * .3, n * .05, n * .7, n * .17], n * .05, fill="#F5EDD6")
    d.ellipse([n * .43, n * .04, n * .57, n * .18], fill="#E5B22E")


def couronne_roi(d, n):
    d.polygon([(n * .10, n * .80), (n * .02, n * .28), (n * .28, n * .50), (n * .5, n * .12), (n * .72, n * .50), (n * .98, n * .28), (n * .90, n * .80)], fill="#FFC93C")
    d.rounded_rectangle([n * .08, n * .74, n * .92, n * .92], n * .04, fill="#E09F1F")
    for x, y, c in ((.02, .26, "#D9402E"), (.5, .10, "#2FA7B8"), (.98, .26, "#D9402E")):
        x = min(max(x, .06), .94)
        d.ellipse([n * (x - .06), n * (y - .06), n * (x + .06), n * (y + .06)], fill=c)
    for x, c in ((.25, "#2FA7B8"), (.5, "#D9402E"), (.75, "#2FA7B8")):
        d.ellipse([n * (x - .055), n * .775, n * (x + .055), n * .885], fill=c)


for nom, fn in (("casque", casque), ("bouclier", bouclier), ("bottes", bottes), ("cape_rouge", cape_rouge), ("couronne_roi", couronne_roi), ("chapeau", chapeau), ("cape", cape), ("nemes", nemes), ("coeur", coeur), ("torche", flamme), ("lasso", lasso), ("epee", epee), ("arc", arc), ("ailes", ailes), ("soleil", soleil)):
    dessine(fn).save(os.path.join(UI, nom + ".png"))


def hautparleur(d, n):
    d.polygon([(n * .08, n * .36), (n * .27, n * .36), (n * .5, n * .15), (n * .5, n * .85), (n * .27, n * .64), (n * .08, n * .64)], fill="#FFFFFF")
    for r in (.16, .29, .42):
        d.arc([n * (.52 - r), n * (.5 - r), n * (.52 + r), n * (.5 + r)], -48, 48, fill="#FFFFFF", width=int(n * .06))


def cadenas(d, n):
    d.arc([n * .28, n * .06, n * .72, n * .66], 180, 360, fill="#FFFFFF", width=int(n * .09))
    d.rounded_rectangle([n * .18, n * .4, n * .82, n * .94], n * .1, fill="#FFFFFF")


def piece_or(d, n):
    d.ellipse([n * .03, n * .03, n * .97, n * .97], fill="#B97A12")
    d.ellipse([n * .07, n * .05, n * .93, n * .91], fill="#FFC42E")
    d.ellipse([n * .16, n * .14, n * .84, n * .82], fill="#E9A41C")
    d.ellipse([n * .18, n * .17, n * .84, n * .83], fill="#FFD85A")
    d.polygon([(n * .5, n * .24), (n * .73, n * .68), (n * .27, n * .68)], fill="#E9A41C")
    d.polygon([(n * .5, n * .24), (n * .5, n * .68), (n * .27, n * .68)], fill="#FFF0A8")


def fleche(d, n):
    d.polygon([(n * .5, n * .08), (n * .94, n * .56), (n * .67, n * .56), (n * .67, n * .92), (n * .33, n * .92), (n * .33, n * .56), (n * .06, n * .56)], fill="#FFFFFF")


def saut(d, n):
    """Une flèche qui bondit au-dessus d'un petit sol."""
    d.polygon([(n * .5, n * .04), (n * .88, n * .44), (n * .64, n * .44), (n * .64, n * .72), (n * .36, n * .72), (n * .36, n * .44), (n * .12, n * .44)], fill="#FFFFFF")
    d.rounded_rectangle([n * .16, n * .82, n * .84, n * .94], n * .06, fill="#FFFFFF")


def bulle(d, n):
    d.polygon([(n * .28, n * .6), (n * .52, n * .66), (n * .22, n * .94)], fill="#3B2412")
    d.rounded_rectangle([n * .03, n * .1, n * .97, n * .74], n * .24, fill="#3B2412")
    d.rounded_rectangle([n * .08, n * .15, n * .92, n * .69], n * .2, fill="#FFFFFF")
    d.polygon([(n * .33, n * .6), (n * .46, n * .66), (n * .29, n * .83)], fill="#FFFFFF")
    for i in range(3):
        d.ellipse([n * (.24 + i * .2), n * .35, n * (.36 + i * .2), n * .47], fill="#E8593A")


def coche(d, n):
    d.line([(n * .14, n * .54), (n * .4, n * .8), (n * .88, n * .22)], fill="#FFFFFF", width=int(n * .17), joint="curve")
    for x, y in ((.14, .54), (.88, .22)):
        d.ellipse([n * (x - .085), n * (y - .085), n * (x + .085), n * (y + .085)], fill="#FFFFFF")


def coffre(d, n):
    d.pieslice([n * .06, n * .12, n * .94, n * .92], 180, 360, fill="#6B3E1C")
    d.pieslice([n * .11, n * .17, n * .89, n * .87], 180, 360, fill="#B56F32")
    d.rounded_rectangle([n * .06, n * .5, n * .94, n * .9], n * .05, fill="#6B3E1C")
    d.rectangle([n * .11, n * .55, n * .89, n * .85], fill="#A0602A")
    for x in (.2, .7):
        d.rectangle([n * x, n * .2 + abs(x - .45) * n * .06, n * (x + .1), n * .88], fill="#FFC42E")
    d.rectangle([n * .06, n * .48, n * .94, n * .56], fill="#FFC42E")
    d.rounded_rectangle([n * .4, n * .42, n * .6, n * .68], n * .04, fill="#FFE27A")
    d.ellipse([n * .455, n * .48, n * .545, n * .57], fill="#5A3212")


def lame(clair, fonce, garde, feu=False):
    def f(d, n):
        if feu:
            for x, y, r in ((.5, .16, .24), (.4, .32, .22), (.6, .36, .22), (.5, .52, .24)):
                d.ellipse([n * (x - r), n * (y - r * .9), n * (x + r), n * (y + r)], fill="#FF8A1F")
            d.polygon([(n * .3, n * .14), (n * .5, n * -.1), (n * .7, n * .14)], fill="#FF8A1F")
            for x, y, r in ((.5, .2, .15), (.5, .38, .17), (.5, .54, .15)):
                d.ellipse([n * (x - r), n * (y - r), n * (x + r), n * (y + r)], fill="#FFD84A")
        d.polygon([(n * .5, n * .0), (n * .59, n * .12), (n * .59, n * .64), (n * .41, n * .64), (n * .41, n * .12)], fill=clair)
        d.polygon([(n * .5, n * .0), (n * .59, n * .12), (n * .59, n * .64), (n * .5, n * .64)], fill=fonce)
        d.rounded_rectangle([n * .27, n * .62, n * .73, n * .71], n * .04, fill=garde)
        d.rectangle([n * .455, n * .70, n * .545, n * .9], fill="#8A5327")
        d.ellipse([n * .43, n * .87, n * .57, n * 1.0], fill=garde)
        if not feu:
            for x, y in ((.24, .18), (.78, .34), (.2, .48)):
                d.polygon([(n * x, n * (y - .1)), (n * (x + .03), n * (y - .03)), (n * (x + .1), n * y), (n * (x + .03), n * (y + .03)), (n * x, n * (y + .1)), (n * (x - .03), n * (y + .03)), (n * (x - .1), n * y), (n * (x - .03), n * (y - .03))], fill="#FFF3B0")
    return f


def arc_feu(d, n):
    for x, y, r in ((.9, .5, .13), (.78, .47, .1), (.8, .56, .09)):
        d.ellipse([n * (x - r), n * (y - r), n * (x + r), n * (y + r)], fill="#FF8A1F")
    arc(d, n)
    d.ellipse([n * .82, n * .42, n * .98, n * .58], fill="#FFD84A")


def billet(valeur, fond, bord):
    """Un billet pour jouer : rose pour 10, gris-bleu pour 5."""
    def f(d, n):
        d.rounded_rectangle([0, n * .22, n - 1, n * .78], n * .04, fill=bord)
        d.rounded_rectangle([n * .025, n * .245, n * .975, n * .755], n * .03, fill=fond)
        d.ellipse([n * .6, n * .3, n * .92, n * .7], outline=bord, width=int(n * .02))
        d.arc([n * .67, n * .4, n * .85, n * .74], 180, 360, fill=bord, width=int(n * .025))
        d.text((n * .31, n * .47), str(valeur), font=ImageFont.truetype("C:/Windows/Fonts/comicbd.ttf", int(n * .34)), fill="#3B2412", anchor="mm")
        d.text((n * .31, n * .68), "euros", font=ImageFont.truetype("C:/Windows/Fonts/comicbd.ttf", int(n * .1)), fill="#3B2412", anchor="mm")
    return f


def etoiles(d, n):
    for x, y, r, c in ((.36, .6, .33, "#FFC93C"), (.74, .3, .23, "#F2385A"), (.8, .76, .17, "#3FA9F5"), (.26, .17, .15, "#58B368")):
        p = [(n * (x + math.sin(k * math.pi / 5) * r * (1 if k % 2 == 0 else .48)), n * (y - math.cos(k * math.pi / 5) * r * (1 if k % 2 == 0 else .48))) for k in range(10)]
        d.polygon(p, fill=c)


def scarabee_or(d, n):
    sombre, clair, moyen = "#9A6410", "#FFE08A", "#FFC02E"
    for s in (-1, 1):
        for y0, y1, y2 in ((.36, .24, .1), (.52, .5, .44), (.66, .78, .92)):
            d.line([(n * (.5 + s * .26), n * y0), (n * (.5 + s * .4), n * y1), (n * (.5 + s * .47), n * y2)], fill=sombre, width=int(n * .045), joint="curve")
    d.ellipse([n * .33, n * .05, n * .67, n * .3], fill=sombre)
    d.ellipse([n * .355, n * .075, n * .645, n * .29], fill=moyen)
    d.ellipse([n * .19, n * .17, n * .81, n * .96], fill=sombre)
    d.ellipse([n * .22, n * .2, n * .78, n * .93], fill=moyen)
    d.pieslice([n * .22, n * .2, n * .78, n * .93], 200, 340, fill=clair)
    d.line([(n * .23, n * .38), (n * .77, n * .38)], fill=sombre, width=int(n * .022))
    d.line([(n * .5, n * .2), (n * .5, n * .38)], fill=sombre, width=int(n * .018))


def hamecon(d, n):
    d.line([(n * .16, n * .9), (n * .72, n * .1)], fill="#A86F3A", width=int(n * .07))
    d.line([(n * .16, n * .9), (n * .3, n * .7)], fill="#5B3A1E", width=int(n * .11))
    d.line([(n * .72, n * .1), (n * .8, n * .52)], fill="#FFFFFF", width=int(n * .024))
    d.pieslice([n * .66, n * .5, n * .94, n * .78], 180, 360, fill="#F23B3B")
    d.pieslice([n * .66, n * .5, n * .94, n * .78], 0, 180, fill="#FFFFFF")


def exclame(d, n):
    for k, c in ((0, "#FFFFFF"), (.035, "#F2385A")):
        d.rounded_rectangle([n * (.38 + k), n * (.06 + k), n * (.62 - k), n * (.66 - k)], n * .1, fill=c)
        d.ellipse([n * (.38 + k), n * (.72 + k), n * (.62 - k), n * (.96 - k)], fill=c)


def bombe(d, n):
    d.line([(n * .62, n * .28), (n * .74, n * .12), (n * .86, n * .18)], fill="#E8D2A0", width=int(n * .045), joint="curve")
    for k in range(8):
        a = k * math.pi / 4
        d.line([(n * .88, n * .18), (n * (.88 + math.cos(a) * .11), n * (.18 + math.sin(a) * .11))], fill="#FFC93C", width=int(n * .025))
    d.ellipse([n * .1, n * .24, n * .8, n * .94], fill="#2B2F45")
    d.ellipse([n * .2, n * .33, n * .38, n * .49], fill="#7C86A8")
    for x in (.36, .56):
        d.ellipse([n * (x - .08), n * .48, n * (x + .08), n * .68], fill="#FFFFFF")
        d.ellipse([n * (x - .03), n * .54, n * (x + .055), n * .65], fill="#141018")


def citrouille(d, n):
    d.line([(n * .5, n * .3), (n * .56, n * .08)], fill="#5C8A4A", width=int(n * .09))
    for x, w, c in ((.24, .4, "#D96E1F"), (.76, .4, "#D96E1F"), (.36, .42, "#E8792A"), (.64, .42, "#E8792A"), (.5, .4, "#F79A45")):
        d.ellipse([n * (x - w / 2), n * .24, n * (x + w / 2), n * .92], fill=c)


def puzzle(d, n):
    for x, y, c in ((.06, .06, "#F2585A"), (.52, .06, "#3FA9F5"), (.06, .52, "#FFC93C"), (.52, .52, "#5CC24A")):
        d.rounded_rectangle([n * x, n * y, n * (x + .43), n * (y + .43)], n * .03, fill=c)
    d.ellipse([n * .45, n * .2, n * .6, n * .35], fill="#F2585A")
    d.ellipse([n * .2, n * .45, n * .35, n * .6], fill="#F2585A")
    d.ellipse([n * .4, n * .66, n * .55, n * .81], fill="#5CC24A")
    d.ellipse([n * .66, n * .4, n * .81, n * .55], fill="#5CC24A")


for nom, fn in (("scarabee_or", scarabee_or), ("hamecon", hamecon), ("exclame", exclame), ("bombe", bombe), ("citrouille", citrouille), ("puzzle", puzzle)):
    dessine(fn).save(os.path.join(UI, nom + ".png"))

for nom, fn in (("objet_etoiles", etoiles), ("piece_or", piece_or), ("fleche", fleche), ("saut", saut), ("bulle", bulle), ("coche", coche), ("coffre", coffre),
                ("epee2", lame("#FFE9C8", "#FFB35A", "#D9402E", True)), ("epee3", lame("#FFE27A", "#F0B020", "#E0503F")), ("arc2", arc_feu)):
    dessine(fn).save(os.path.join(UI, nom + ".png"))
for v, fond, bord in ((5, "#CFDCE0", "#6E8790"), (10, "#F3C9C4", "#B5574C")):
    dessine(billet(v, fond, bord)).save(os.path.join(DESSINS, f"billet{v}.png"))
dessine(hautparleur).save(os.path.join(UI, "son.png"))
dessine(cadenas).save(os.path.join(UI, "cadenas.png"))

# ------------------------------------------------- recoloration des modeles KayKit
def recolore(source, cible, cases, gris=None):
    """La texture KayKit est une palette de 8 x 4 cases. cases = {(colonne, ligne): (clair, fonce)}."""
    a = np.asarray(Image.open(source).convert("RGB")).astype(float) / 255
    out = a.copy()
    c = a.shape[0] // 8
    lum = a @ np.array([.3, .59, .11])
    if gris:                                               # tous les gris deviennent du gres
        froid = (a.max(-1) - a.min(-1) < .16) | (a[..., 2] >= a[..., 0])
        haut = np.zeros_like(froid)
        haut[:2 * c * 2] = True
        k = np.clip(lum * 1.25, 0, 1)[..., None]
        out = np.where((froid & haut)[..., None], np.array(gris[1]) / 255 * (1 - k) + np.array(gris[0]) / 255 * k, out)
    for (x, y), (clair, fonce) in cases.items():
        z = lum[y * 2 * c:(y + 1) * 2 * c, x * c:(x + 1) * c]
        k = ((z - z.min()) / (z.max() - z.min() + 1e-6))[..., None]
        out[y * 2 * c:(y + 1) * 2 * c, x * c:(x + 1) * c] = np.array(fonce) / 255 * (1 - k) + np.array(clair) / 255 * k
    Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(cible)


KAY = os.path.join(RACINE, "Art", "KayKit")
recolore(os.path.join(KAY, "Heros", "rogue_texture.png"), os.path.join(KAY, "Heros", "explorateur_texture.png"), {
    (0, 1): ((226, 190, 128), (150, 108, 62)),             # chemise kaki
    (1, 1): ((222, 72, 48), (140, 34, 30)),                # foulard rouge
    (1, 2): ((222, 72, 48), (140, 34, 30)),
    (2, 2): ((240, 206, 140), (170, 122, 70)),
})
recolore(os.path.join(KAY, "Donjon", "dungeon_texture.png"), os.path.join(KAY, "Donjon", "temple_texture.png"), {},
         gris=((250, 214, 150), (112, 70, 36)))

# Planche de controle
noms = sorted(os.listdir(DESSINS))
noms = [x for x in noms if x.endswith(".png")]
ui = [x for x in sorted(os.listdir(UI)) if x.endswith(".png")]
planche = Image.new("RGB", (13 * 130, ((len(noms) + len(ui)) // 13 + 1) * 130), "#7A5A3A")
for i, x in enumerate(noms + ui):
    s = Image.open(os.path.join(DESSINS if i < len(noms) else UI, x)).convert("RGBA").resize((120, 120))
    planche.paste(s, ((i % 13) * 130 + 5, (i // 13) * 130 + 5), s)
planche.save(os.path.join(ICI, "_genere", "planche.png"))
print(len(noms), "dessins,", len(ui), "images d'interface")
