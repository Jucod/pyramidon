# -*- coding: utf-8 -*-
"""Met toutes les voix au meme volume. A lancer apres voix.ps1 (demande numpy)."""
import glob
import os
import wave

import numpy as np

VOIX = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Pyramidiot", "Resources", "Voix")
CIBLE, MAXI = .14, .92

change = 0
for f in glob.glob(os.path.join(VOIX, "*.wav")):
    with wave.open(f) as w:
        p, brut = w.getparams(), w.readframes(w.getnframes())
    a = np.frombuffer(brut, np.int16).astype(float) / 32768
    n = p.framerate // 20 * p.nchannels
    blocs = np.sort(np.mean(a[:len(a) // n * n].reshape(-1, n) ** 2, 1))
    force = np.sqrt(np.mean(blocs[len(blocs) // 2:]))           # on ignore les silences
    gain = min(CIBLE / max(force, 1e-4), MAXI / max(np.abs(a).max(), 1e-4))
    if abs(gain - 1) < .03:
        continue
    with wave.open(f, "wb") as w:
        w.setparams(p)
        w.writeframes((a * gain * 32767).round().astype(np.int16).tobytes())
    change += 1
print(change, "voix ajustees")
