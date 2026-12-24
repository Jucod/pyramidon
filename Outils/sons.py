# -*- coding: utf-8 -*-
"""
Fabrique les bruitages et les musiques du jeu (synthese pure, rien a telecharger).
Lancer :  python sons.py      (demande numpy)
"""
import os
import wave

import numpy as np

ICI = os.path.dirname(os.path.abspath(__file__))
SORTIE = os.path.join(ICI, "..", "Assets", "_Pyramidiot", "Resources", "Sons")
os.makedirs(SORTIE, exist_ok=True)
SR = 44100
rng = np.random.default_rng(7)


def t(d):
    return np.arange(int(SR * d)) / SR


def env(n, attaque=.005, chute=None):
    x = np.arange(n) / SR
    d = n / SR
    chute = chute or d / 4
    return np.minimum(1, x / attaque) * np.exp(-x / chute) * np.minimum(1, (d - x) / .01).clip(0)


def balaye(f0, f1, d, forme="sin"):
    x = t(d)
    f = f0 * (f1 / f0) ** (x / d)
    p = 2 * np.pi * np.cumsum(f) / SR
    s = np.sin(p)
    return s if forme == "sin" else s + np.sin(2 * p) * .35 + np.sin(3 * p) * .2


def filtre(x, coupe):
    """Passe-bas par fenetre de Fourier, coupe douce."""
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(X / (1 + (f / coupe) ** 4), len(x))


def souffle(d, bas, haut):
    x = rng.standard_normal(int(SR * d))
    return filtre(x, haut) - filtre(x, bas)


def corde(f, d, brillance=.5, tenue=.996):
    """Corde pincee (Karplus-Strong), facon oud."""
    n = int(SR * d)
    p = int(SR / f)
    b = rng.uniform(-1, 1, p)
    for _ in range(int(6 * (1 - brillance)) + 1):
        b = (b + np.roll(b, 1)) / 2
    out = np.empty(n)
    blocs = n // p + 1
    morceaux = []
    for _ in range(blocs):
        morceaux.append(b)
        b = tenue * (b + np.roll(b, 1)) / 2
    out = np.concatenate(morceaux)[:n]
    return out * np.minimum(1, (n - np.arange(n)) / (SR * .03)) / (np.abs(out).max() + 1e-9)


def cloche(f, d, partiels=((1, 1), (2.76, .45), (5.4, .22), (8.9, .1))):
    x = t(d)
    return sum(a * np.sin(2 * np.pi * f * k * x) * np.exp(-x * (2.2 + k) / d) for k, a in partiels) * np.minimum(1, x / .003)


def pose(piste, son, quand, vol=1.):
    i = int(quand * SR)
    fin = min(len(piste), i + len(son))
    if i < len(piste):
        piste[i:fin] += son[:fin - i] * vol


def ecrit(nom, x, vol=.8, stereo=None):
    x = np.asarray(x)
    m = np.abs(x).max() + 1e-9
    x = np.tanh(x / m * 1.15) / np.tanh(1.15) * vol
    donnees = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(SORTIE, nom + ".wav"), "wb") as w:
        w.setnchannels(1 if x.ndim == 1 else 2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(donnees.tobytes())


# ------------------------------------------------------------- bruitages
n = lambda d: int(SR * d)
ecrit("saut", balaye(260, 620, .2) * env(n(.2), chute=.09), .45)
ecrit("saut2", balaye(420, 980, .28) * env(n(.28), chute=.12) + souffle(.28, 1500, 7000) * env(n(.28), .03, .1) * .25, .5)
ecrit("atterrit", balaye(150, 60, .16) * env(n(.16), chute=.05) + souffle(.16, 200, 1500) * env(n(.16), chute=.03) * .4, .5)
for i in range(3):
    ecrit(f"pas{i + 1}", souffle(.09, 300 + 90 * i, 2200 + 300 * i) * env(n(.09), .002, .02), .22)
ecrit("torche", souffle(.42, 200, 2600) * env(n(.42), .05, .14) + balaye(180, 90, .42) * env(n(.42), .03, .1) * .3, .6)
ecrit("epee", souffle(.26, 2200, 9000) * env(n(.26), .03, .07) + cloche(1900, .26) * .12, .5)
ecrit("arc", corde(150, .35, .9, .97) * env(n(.35), .001, .08) + souffle(.35, 1800, 8000) * env(n(.35), .01, .08) * .5, .6)
ecrit("lasso", souffle(.5, 700, 4200) * env(n(.5), .1, .16) * (1 + .6 * np.sin(2 * np.pi * 13 * t(.5))), .5)
ecrit("accroche", cloche(720, .35) * .6 + balaye(300, 150, .35) * env(n(.35), chute=.06), .55)
ecrit("pouf", balaye(520, 130, .3) * env(n(.3), chute=.09) + souffle(.3, 500, 5000) * env(n(.3), .01, .08) * .5, .6)
ecrit("touche", balaye(300, 170, .22, "riche") * env(n(.22), chute=.07), .5)
ecrit("cri", np.sin(2 * np.pi * np.cumsum(900 + 260 * np.sin(2 * np.pi * 22 * t(.3))) / SR) * env(n(.3), .02, .1), .35)
ecrit("os", sum(np.pad(cloche(f, .16, ((1, 1), (2.3, .5))), (n(d), n(.5) - n(.16) - n(d))) for f, d in ((620, 0), (820, .08), (540, .15), (980, .24))), .5)
g = np.zeros(n(.5))
pose(g, cloche(1318, .4), 0); pose(g, cloche(1976, .4), .07, .9)
ecrit("rubis", g, .4)
g = np.zeros(n(.9))
for i, f in enumerate((659, 831, 988, 1319)):
    pose(g, cloche(f, .6), i * .085)
ecrit("juste", g, .55)
g = np.zeros(n(.5))
pose(g, balaye(330, 290, .2) * env(n(.2), .01, .09), 0); pose(g, balaye(262, 235, .28) * env(n(.28), .01, .12), .17)
ecrit("faux", g, .42)
ecrit("clic", cloche(900, .09, ((1, 1), (2, .3))) , .3)
ecrit("porte", filtre(rng.standard_normal(n(1.5)), 240) * (.7 + .3 * np.sin(2 * np.pi * 17 * t(1.5))) * np.minimum(1, t(1.5) / .1) * np.minimum(1, (1.5 - t(1.5)) / .3), .7)
ecrit("cible", cloche(980, .5) + souffle(.5, 300, 3000) * env(n(.5), .001, .03), .55)
ecrit("coeur", np.concatenate([cloche(784, .16), cloche(1175, .4)]), .45)
g = np.zeros(n(3.4))
for i, (f, q) in enumerate(((440, 0), (554, .16), (659, .32), (880, .48), (831, .80), (880, .96), (1109, 1.12), (1319, 1.28))):
    pose(g, cloche(f, 1.6), q, .8); pose(g, corde(f / 2, 1.4, .7), q, .7)
for f in (220, 277, 330, 440):
    pose(g, corde(f, 1.9, .5), 1.45, .8); pose(g, np.sin(2 * np.pi * f * t(1.9)) * env(n(1.9), .08, .8), 1.45, .35)
pose(g, souffle(1.6, 5000, 14000) * env(n(1.6), .02, .5), 1.45, .3)
ecrit("fanfare", g, .7)
g = np.zeros(n(2.2))
for i in range(16):
    pose(g, cloche(880 * 2 ** ([0, 1, 4, 5, 7, 8, 11, 12][i % 8] / 12) * (1 if i < 8 else 2), .7), i * .07, .5 + i * .02)
ecrit("magie", g, .5)


# ------------------------------------------------------------- musiques
HIJAZ = [0, 1, 4, 5, 7, 8, 10]          # la gamme orientale


CHATEAU = [0, 2, 4, 5, 7, 9, 10]        # la gamme des troubadours


def note(deg, base=146.83, gamme=HIJAZ):
    o, d = divmod(deg, 7)
    return base * 2 ** (o + gamme[d] / 12)


def pipeau(f, d):
    x = t(d)
    p = 2 * np.pi * f * x + .09 * np.sin(2 * np.pi * 5.2 * x) * np.minimum(1, x / .25) * 3
    s = np.sin(p) + .18 * np.sin(2 * p) + .06 * np.sin(3 * p) + filtre(rng.standard_normal(len(x)), 3000) * .05
    return s * np.minimum(1, x / .04) * np.minimum(1, (d - x) / .06).clip(0) * .5


def tambour(grave=True):
    d = .35 if grave else .12
    s = balaye(135 if grave else 330, 62 if grave else 210, d) * env(n(d), .002, .1 if grave else .03)
    return s + souffle(d, 800, 5000) * env(n(d), .001, .015) * (.15 if grave else .5)


def musique(nom, melodie, bpm, mesures, basse, rythme, vol, densite=1., gamme=HIJAZ, flute=0.):
    noire = 60 / bpm
    duree = mesures * 4 * noire
    N = int(duree * SR)
    queue = n(3)
    g, d = np.zeros(N + queue), np.zeros(N + queue)
    x = np.arange(N) / SR
    # bourdon grave, accorde pour boucler sans clic
    for f, a in ((73.42, .5), (110.0, .28), (146.83, .16)):
        f = round(f * duree) / duree
        lfo = .75 + .25 * np.sin(2 * np.pi * x * round(duree / 8) / duree + f)
        g[:N] += np.sin(2 * np.pi * f * x) * a * lfo * .35
        d[:N] += np.sin(2 * np.pi * f * x + .7) * a * lfo * .35
    for q, deg, lon in melodie:
        s = corde(note(deg, gamme=gamme), min(2.4, lon * noire + 1.1), .62, .9955)
        pose(g, s, q * noire, .55); pose(d, s, q * noire + .012, .42)
        if flute:                                              # une petite flute double le luth
            s = pipeau(note(deg + 7, gamme=gamme), lon * noire * .95)
            pose(g, s, q * noire, flute); pose(d, s, q * noire + .006, flute)
        e = s * .22                                            # echo
        pose(d, e, (q + .75) * noire, 1); pose(g, e, (q + 1.5) * noire, .6)
    for m in range(mesures):
        b = basse[m % len(basse)]
        for q in (0, 2.5):
            s = corde(note(b, 73.42, gamme), 1.7, .25, .997)
            pose(g, s, (m * 4 + q) * noire, .5); pose(d, s, (m * 4 + q) * noire, .5)
        for q, grave, v in rythme:
            s = tambour(grave)
            pose(g, s, (m * 4 + q) * noire, v * densite); pose(d, s, (m * 4 + q) * noire + .004, v * densite * .85)
    for c in (g, d):                                           # la fin se replie sur le debut
        c[:queue] += c[N:N + queue]
    ecrit(nom, np.stack([g[:N], d[:N]], 1), vol)


phrase_a = [(0, 7, 1), (1, 8, .5), (1.5, 9, .5), (2, 8, 1), (3, 7, 1), (4, 5, 1.5), (5.5, 6, .5), (6, 7, 2)]
phrase_b = [(0, 9, 1), (1, 10, .5), (1.5, 9, .5), (2, 8, .5), (2.5, 9, .5), (3, 8, 1), (4, 7, 1), (5, 5, 1), (6, 4, 2)]
phrase_c = [(0, 4, .5), (.5, 5, .5), (1, 7, 1), (2, 8, .5), (2.5, 7, .5), (3, 5, 1), (4, 4, 1), (5, 2, .5), (5.5, 1, .5), (6, 0, 2)]


def colle(*phrases):
    return [(q + i * 8, d, l) for i, p in enumerate(phrases) for q, d, l in p]


maqsum = [(0, True, .5), (.5, False, .22), (1.5, False, .22), (2, True, .42), (3, False, .26)]
vif = maqsum + [(1, False, .12), (2.5, False, .14), (3.5, False, .2)]
musique("musique_pyramide", colle(phrase_a, phrase_b, phrase_a, phrase_c, [], phrase_c, phrase_b, phrase_c), 92, 16,
        [0, 0, 4, 0, 3, 3, 0, 0], maqsum, .5)
musique("musique_enigme", [(q * 1.0, d, 2) for q, d in ((0, 7), (3, 9), (6, 8), (8, 5), (11, 7), (14, 4), (16, 9), (19, 11), (22, 10), (24, 8), (27, 7), (30, 7))],
        76, 8, [0, 3, 0, 4], [(0, True, .2), (2, False, .08)], .38)
musique("musique_soleil", colle(phrase_b, phrase_a, phrase_b, phrase_c), 116, 8, [0, 4, 3, 0], vif, .55, 1.2)

# ------------------------------------------------------------- le chateau
danse_a = [(0, 7, 1), (1, 9, .5), (1.5, 8, .5), (2, 7, .5), (2.5, 8, .5), (3, 9, 1), (4, 11, 1), (5, 9, .5), (5.5, 8, .5), (6, 7, 2)]
danse_b = [(0, 11, .5), (.5, 12, .5), (1, 13, 1), (2, 12, .5), (2.5, 11, .5), (3, 9, 1), (4, 8, .5), (4.5, 9, .5), (5, 11, 1), (6, 8, 2)]
danse_c = [(0, 9, .5), (.5, 8, .5), (1, 7, .5), (1.5, 6, .5), (2, 5, 1), (3, 6, 1), (4, 7, .5), (4.5, 8, .5), (5, 6, 1), (6, 7, 2)]
calme_a = [(0, 4, 1.5), (1.5, 5, .5), (2, 7, 2), (4, 6, 1), (5, 5, 1), (6, 4, 2)]
calme_b = [(0, 2, 1), (1, 4, 1), (2, 5, 1), (3, 4, 1), (4, 3, 1), (5, 1, 1), (6, 0, 2)]
tambourin = [(0, True, .5), (1, False, .22), (1.5, False, .16), (2, True, .36), (3, False, .22), (3.5, False, .16)]
musique("musique_chateau", colle(calme_a, danse_a, calme_a, danse_c, [], calme_b, danse_a, calme_b), 88, 16,
        [0, 3, 4, 0, 5, 3, 4, 0], tambourin, .5, .8, CHATEAU, .05)
musique("musique_troubadour", colle(danse_a, danse_b, danse_a, danse_c), 120, 8, [0, 4, 3, 4, 0, 4, 3, 0], tambourin, .55, 1.1, CHATEAU, .13)
x = t(1.7)
grogne = 72 + 26 * np.sin(np.pi * x / 1.7) + 5 * np.sin(2 * np.pi * 21 * x)
p = 2 * np.pi * np.cumsum(grogne) / SR
ecrit("dragon", (sum(np.sin(k * p) / k for k in range(1, 9)) * (.75 + .25 * np.sin(2 * np.pi * 27 * x)) + souffle(1.7, 200, 1400) * .5)
      * np.minimum(1, x / .18) * np.minimum(1, (1.7 - x) / .6), .6)

# ------------------------------------------------------------- le village et les aventures
g = np.zeros(n(.42))
pose(g, cloche(1568, .3), 0, .8); pose(g, cloche(2093, .36), .055)
ecrit("piece", g, .34)
x = t(.5)
ecrit("boing", np.sin(2 * np.pi * np.cumsum(190 + 520 * x + 70 * np.sin(2 * np.pi * 17 * x) * np.exp(-x * 5)) / SR) * env(n(.5), .004, .16), .55)
g = np.zeros(n(.7))
for i, q in enumerate((0, .09, .16, .27, .4)):
    pose(g, souffle(.12, 300 + i * 60, 2600) * env(n(.12), .001, .025), q, 1 - i * .13)
ecrit("craque", g + filtre(rng.standard_normal(n(.7)), 300) * env(n(.7), .02, .2) * .5, .5)
x = t(.42)
ecrit("roule", filtre(rng.standard_normal(n(.42)), 130) * np.sin(np.pi * x / .42) * (1 + .5 * np.sin(2 * np.pi * 11 * x)), .6)
ecrit("ballon", souffle(.2, 500, 9000) * env(n(.2), .001, .03) + balaye(700, 200, .2) * env(n(.2), .001, .03), .6)
ecrit("herbe", souffle(.24, 2500, 9500) * env(n(.24), .012, .05) + np.roll(souffle(.24, 1800, 7000) * env(n(.24), .01, .04), n(.06)) * .6, .36)
g = np.zeros(n(1.1))
pose(g, souffle(.12, 800, 5000) * env(n(.12), .002, .03), 0, .7)
for i, f in enumerate((1319, 1661, 1976, 2637)):
    pose(g, cloche(f, .7), .1 + i * .06, .7)
ecrit("caisse", g, .45)

place_a = [(0, 4, 1), (1, 7, 1), (2, 8, .5), (2.5, 7, .5), (3, 5, 1), (4, 4, 1), (5, 5, .5), (5.5, 7, .5), (6, 4, 2)]
place_b = [(0, 9, 1), (1, 8, .5), (1.5, 7, .5), (2, 8, 1), (3, 5, 1), (4, 7, .5), (4.5, 5, .5), (5, 4, .5), (5.5, 2, .5), (6, 4, 2)]
place_c = [(0, 11, 1.5), (1.5, 9, .5), (2, 8, 1), (3, 9, 1), (4, 7, 1.5), (5.5, 8, .5), (6, 7, 2)]
grelots = [(0, True, .3), (1, False, .16), (2, True, .22), (3, False, .16)]
musique("musique_village", colle(place_a, place_b, place_a, place_c, [], place_c, place_b, place_a), 96, 16,
        [0, 3, 0, 4, 5, 3, 4, 0], grelots, .48, .9, CHATEAU, .12)
galop = [(0, True, .5), (.5, False, .2), (.75, False, .2), (1, True, .36), (1.5, False, .2), (1.75, False, .2),
         (2, True, .5), (2.5, False, .2), (2.75, False, .2), (3, True, .36), (3.5, False, .24)]
cours_a = [(0, 7, .5), (.5, 7, .5), (1, 9, .5), (1.5, 11, .5), (2, 9, 1), (3, 7, 1), (4, 8, .5), (4.5, 8, .5), (5, 9, .5), (5.5, 8, .5), (6, 7, 2)]
cours_b = [(0, 11, .5), (.5, 11, .5), (1, 12, .5), (1.5, 13, .5), (2, 14, 1), (3, 11, 1), (4, 12, .5), (4.5, 11, .5), (5, 9, .5), (5.5, 8, .5), (6, 9, 2)]
musique("musique_aventure", colle(cours_a, cours_b, cours_a, danse_b), 132, 8, [0, 5, 3, 4, 0, 5, 4, 0], galop, .55, 1.2, CHATEAU, .1)

# ------------------------------------------------------------- les mini-jeux
g = np.zeros(n(.6))
pose(g, souffle(.3, 400, 3200) * env(n(.3), .004, .07), 0, .9)
for q, f in ((.07, 420), (.16, 610), (.23, 520), (.31, 760)):
    pose(g, balaye(f, f * 1.9, .1) * env(n(.1), .004, .03), q, .5)
ecrit("plouf", g, .5)
g = np.zeros(n(.5))
pose(g, balaye(500, 1100, .12) * env(n(.12), .004, .05), 0, .8); pose(g, balaye(500, 1300, .16) * env(n(.16), .004, .06), .13)
pose(g, souffle(.25, 500, 3500) * env(n(.25), .004, .06), .05, .5)
ecrit("mord", g, .55)
x = t(1.1)
ecrit("boum", np.sin(2 * np.pi * np.cumsum(38 + 120 * np.exp(-x * 9)) / SR) * env(n(1.1), .003, .24) + filtre(rng.standard_normal(n(1.1)), 700) * env(n(1.1), .002, .13) * 1.2
      + souffle(1.1, 1500, 6000) * env(n(1.1), .002, .03) * .4, .62)
print(len(os.listdir(SORTIE)), "fichiers")
