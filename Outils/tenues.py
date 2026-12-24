# -*- coding: utf-8 -*-
# Recolorie les palettes KayKit (8 colonnes x 4 lignes de degrades) pour en faire de nouvelles tenues.
import os
import sys

import numpy as np
from PIL import Image
K = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Pyramidon", "Art", "KayKit", "")
OUT = os.path.join(sys.argv[1] if len(sys.argv) > 1 else K + "Tenues", "")
os.makedirs(OUT, exist_ok=True)
def hexa(h): return np.array([int(h[i:i+2], 16) for i in (1, 3, 5)], float) / 255
def recolor(src, dst, cells):
    a = np.asarray(Image.open(K + src).convert("RGB")).astype(float) / 255
    for cell, stops in cells.items():
        r, c = cell
        z = a[r*256:(r+1)*256, c*128:(c+1)*128]
        v = z.max(2); lo, hi = np.percentile(v, 2), np.percentile(v, 98)
        k = np.clip((v - lo) / max(hi - lo, .02), 0, 1)[..., None]
        s = [hexa(h) for h in stops]                       # sombre, moyen, clair
        z[:] = np.where(k < .5, s[0] + (s[1]-s[0]) * k * 2, s[1] + (s[2]-s[1]) * (k*2-1))
    Image.fromarray((a * 255).round().astype(np.uint8)).save(OUT + dst + ".png", optimize=True)
STEEL = [(0,3),(0,4),(0,7),(1,2),(1,3),(1,7)]
def same(cells, ramp): return {c: ramp for c in cells}
recolor("Gardiens/knight_texture.png", "or", {**same(STEEL, ("#A8611A","#F2B02E","#FFE98A")), (1,1):("#D8892A","#FFD45C","#FFF3B8"), (2,0):("#D8892A","#FFD45C","#FFF3B8"), (1,0):("#1B2A6B","#2F55C8","#6E9BFF"), (2,2):("#1B2A6B","#2F55C8","#6E9BFF"), (1,4):("#B8C4D6","#E8F0FA","#FFFFFF")})
recolor("Gardiens/knight_texture.png", "dragon", {**same(STEEL, ("#4A0F18","#B3202C","#F2604A")), (1,1):("#2A1418","#5A2228","#8A3A38"), (2,0):("#2A1418","#5A2228","#8A3A38"), (1,0):("#14202A","#1F5A4A","#4FC08A"), (2,2):("#14202A","#1F5A4A","#4FC08A"), (1,4):("#C26A14","#FFB02E","#FFE98A")})
recolor("Gardiens/rogue_texture.png", "ninja", {(1,0):("#0E1018","#1E2230","#343A4E"), (1,1):("#14161F","#262B3B","#3E4560"), (2,1):("#7A1020","#D8283A","#FF6A5E"), (0,5):("#1A1C26","#2E3344","#4A5168"), (0,6):("#1A1C26","#2E3344","#4A5168"), (1,5):("#7A1020","#D8283A","#FF6A5E"), (1,6):("#1A1C26","#2A2E3E","#444B62"), (2,3):("#1A1C26","#2A2E3E","#444B62")})
recolor("Gardiens/mage_texture.png", "fee", {(1,0):("#B0438E","#F07FC0","#FFC2E4"), (1,1):("#B0438E","#F07FC0","#FFC2E4"), (1,2):("#7A5AD0","#A98BF2","#DCCBFF"), (2,1):("#7A5AD0","#A98BF2","#DCCBFF"), (1,7):("#8A2F7C","#D45AA8","#F596CE"), (2,2):("#4FA8C8","#8ADCF0","#D0F6FF"), (0,1):("#8A5A20","#E0A040","#FFD98A")})
recolor("Heros/explorateur_texture.png", "fille", {(1,0):("#4A3A8A","#8A6FD0","#B9A2F0"), (2,2):("#4A3A8A","#8A6FD0","#B9A2F0"), (1,1):("#E08A1E","#FFC93C","#FFE98A"), (2,1):("#E08A1E","#FFC93C","#FFE98A"), (0,1):("#8A3E1A","#C8682E","#E89A54")})
