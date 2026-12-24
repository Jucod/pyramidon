# -*- coding: utf-8 -*-
"""
Banque d'enigmes de CP pour Pyramidon.

La progression suit le programme de cycle 2 (BO du 31 octobre 2024) :
  salle 1 : periode 1   - nombres jusqu'a 10, premieres syllabes
  salle 2 : periode 2   - nombres jusqu'a 20, complements a 10, suites
  salle 3 : periode 2-3 - dizaines et unites jusqu'a 59, doubles, sons ou/on/an/ch
  salle 4 : periode 3-4 - nombres jusqu'a 100, comparer, petits problemes
  salle 5 : periode 4-5 - tout melanger, lire des phrases
Le donjon du chevalier refait ce chemin en 4 salles (11 a 14), avec en plus
l'heure, les formes, les pieces en euros, les rimes, les contraires et l'intrus.

Lancer :  python enigmes.py
Produit :  Assets/_Pyramidon/Resources/Enigmes/enigmes.json
           Outils/_genere/voix.json   (liste des phrases a dire)

Pour ajouter une enigme : copier une ligne, changer les mots. Le script refuse
d'ecrire le fichier si une reponse de calcul est fausse ou si un choix manque.
"""
import json
import os
import random
import re
import sys

ICI = os.path.dirname(os.path.abspath(__file__))
PROJET = os.path.join(ICI, "..", "Assets", "_Pyramidon", "Resources")
random.seed(2026)

exercices = []
voix = {}


def dire(cle, texte, qui="bastet"):
    voix[cle] = {"cle": cle, "texte": texte, "qui": qui}
    return cle


def ajoute(salle, genre, consigne, choix, bonne, visuel="", objets=None, texte="",
           nombre=0, nombre2=0, parle=None, indice=""):
    """bonne = la bonne reponse elle-meme (pas son rang)."""
    rang = sum(1 for e in exercices if e["salle"] == salle) + 1
    ident = f"s{salle}_{rang:02d}"
    choix = [str(c) for c in choix]
    bonne = str(bonne)
    assert bonne in choix, f"{ident}: la bonne reponse {bonne} manque dans {choix}"
    assert len(set(choix)) == len(choix), f"{ident}: choix en double {choix}"
    assert 2 <= len(choix) <= 4, f"{ident}: il faut 2 a 4 choix"
    melange = choix[:]
    random.shuffle(melange)
    dire("q_" + ident, parle or consigne)
    exercices.append({
        "id": ident, "salle": salle, "genre": genre, "consigne": consigne,
        "voix": "q_" + ident, "visuel": visuel, "objets": objets or [],
        "texte": texte, "nombre": nombre, "nombre2": nombre2,
        "choix": melange, "bonne": melange.index(bonne), "indice": indice,
    })


# ---------------------------------------------------------------- fabriques

def de(nom):
    """« de » devient « d' » devant une voyelle."""
    return ("d'" if nom[0].lower() in "aàâeéèêiîoôuûhy" else "de ") + nom


def compter(salle, objet, n, choix, nom):
    ajoute(salle, "maths", f"Combien {de(nom)} ?", choix, n, "objets", [objet], nombre=n,
           indice="Compte avec ton doigt.")


def addition(salle, a, b, choix, objet=None):
    ajoute(salle, "maths", "Combien en tout ?" if objet else "Calcule.", choix, a + b,
           "addition" if objet else "operation", [objet] if objet else [],
           f"{a} + {b} = ?", a, b,
           parle=f"Combien font {a} plus {b} ?",
           indice="Compte tout." if objet else "Ajoute d'abord les dizaines." if min(a, b) > 10
           else f"Pars de {max(a, b)} et avance de {min(a, b)}.")


def soustraction(salle, a, b, choix):
    assert a >= b
    ajoute(salle, "maths", "Calcule.", choix, a - b, "operation", [], f"{a} - {b} = ?", a, b,
           parle=f"Combien font {a} moins {b} ?", 
           indice=f"Enlève {b // 10} dizaines." if b > 10 else f"Pars de {a} et recule de {b}.")


def complement(salle, a, total, choix, objet="scarabee"):
    ajoute(salle, "maths", f"Pour faire {total}, il manque...", choix, total - a, "complement", [objet],
           f"{a} + ? = {total}", a, total,
           parle=f"{a} plus combien, pour faire {total} ?", indice="Compte les cases vides.")


def double(salle, a, choix):
    ajoute(salle, "maths", f"Le double de {a} ?", choix, 2 * a, "operation", [], f"{a} + {a} = ?", a, a,
           parle=f"Quel est le double de {a} ?", indice=f"C'est {a} et encore {a}.")


def dizaines(salle, n, choix):
    ajoute(salle, "maths", "Quel est ce nombre ?", choix, n, "dizaines", [], "", n // 10, n % 10,
           indice="Une barre, c'est 10.")


def suite_nombres(salle, montre, bonne, choix, indice):
    """montre : liste avec '?' a la place du nombre cherche."""
    pleine = [bonne if x == "?" else x for x in montre]
    pas = {pleine[i + 1] - pleine[i] for i in range(len(pleine) - 1)}
    assert len(pas) == 1, f"suite irreguliere {pleine}"
    ajoute(salle, "logique", "Quel nombre manque ?", choix, bonne, "suite", [str(x) for x in montre],
           indice=indice)


def suite_images(salle, motif, longueur, choix):
    """Le motif se repete ; la derniere case est a trouver."""
    pleine = [motif[i % len(motif)] for i in range(longueur)]
    ajoute(salle, "logique", "Que vient après ?", ["img:" + c for c in choix], "img:" + pleine[-1],
           "suite", ["img:" + x for x in pleine[:-1]] + ["?"], indice="Dis les dessins à voix haute.")


def plus_grand(salle, nombres, petit=False):
    b = min(nombres) if petit else max(nombres)
    mot = "petit" if petit else "grand"
    ajoute(salle, "maths", f"Touche le plus {mot} nombre.", nombres, b, "operation", [], f"le plus {mot}",
           indice="Regarde d'abord les dizaines.")


def comparer(salle, a, b):
    bonne = "<" if a < b else ">" if a > b else "="
    ajoute(salle, "maths", "Quel signe va ici ?", ["<", ">", "="], bonne, "operation", [], f"{a} ? {b}",
           parle=f"{a}, et {b}. Quel signe va ici ?", indice="C'est le même nombre ?" if a == b else "Le bec s'ouvre vers le plus grand.")


def mot_efface(salle, image, mot, trou, bonne, choix):
    """mot : 'moto', trou : 'm_to' avec '_' pour la partie effacee."""
    assert trou.replace("_", bonne, 1) == mot, f"{trou} + {bonne} != {mot}"
    ajoute(salle, "lecture", "Le mot est effacé !", choix, bonne, "mot", [image], trou,
           parle=f"Oh ! Le mot est effacé. Que manque-t-il dans : {mot} ?", indice="Dis le mot tout doucement.")


def lire_mot(salle, mot, image, autres):
    ajoute(salle, "lecture", "Lis et touche l'image.", ["img:" + i for i in [image] + autres], "img:" + image,
           "texte", [], mot, parle="Lis le mot. Puis touche la bonne image.", indice="Lis le début du mot.")


def lire_phrase(salle, phrase, image, autres):
    ajoute(salle, "lecture", "Lis et touche l'image.", ["img:" + i for i in [image] + autres], "img:" + image,
           "texte", [], phrase, parle="Lis la phrase. Puis touche la bonne image.", indice="Lis chaque mot, sans te presser.")


def syllabe(salle, image, mot, choix):
    """Quelle syllabe entend-on au debut ?"""
    bonne = next(c for c in choix if mot.startswith(c))
    ajoute(salle, "lecture", "Quel est le début du mot ?", choix, bonne, "image", [image], "",
           parle=f"{mot}. Quel est le début du mot : {mot} ?", indice="Dis le mot et tape dans tes mains.")


def probleme(salle, texte, parle, bonne, choix, objet, a, b, indice):
    ajoute(salle, "maths", texte, choix, bonne, "probleme", [objet], "", a, b, parle=parle, indice=indice)


def heure(salle, h, choix, demie=False):
    """choix : les heures proposees, en chiffres."""
    def dit(x):
        return f"{x} h 30" if demie else f"{x} heures"
    ajoute(salle, "maths", "Quelle heure est-il ?", [dit(x) for x in choix], dit(h), "image",
           [f"heure_{h}" + ("_30" if demie else "")], nombre=h, nombre2=30 if demie else 0,
           indice="La grande aiguille est en bas : et demie." if demie else "Regarde la petite aiguille.")


FORMES = {"carre": ("un carré", "Il a 4 côtés pareils."), "triangle": ("un triangle", "Il a 3 côtés."),
          "rond": ("un rond", "Il n'a pas de coin."), "rectangle": ("un rectangle", "Il a 2 grands côtés et 2 petits.")}


def forme(salle, nom, autres):
    mot, indice = FORMES[nom]
    ajoute(salle, "maths", "Lis et touche la forme.", ["img:" + x for x in [nom] + autres], "img:" + nom,
           "texte", [], mot, parle="Lis le mot. Puis touche la bonne forme.", indice=indice)


def monnaie(salle, pieces, choix):
    ajoute(salle, "maths", "Combien d'euros ?", choix, sum(pieces), "pieces", [f"euro{x}" for x in pieces], nombre=sum(pieces),
           parle="Combien d'euros y a-t-il en tout ?", indice="La grosse pièce vaut 2.")


def intrus(salle, famille, autre, indice):
    ajoute(salle, "logique", "Touche l'intrus !", ["img:" + x for x in famille + [autre]], "img:" + autre,
           "texte", [], "Qui est différent ?", parle="Trois vont ensemble. Touche celui qui est différent.", indice=indice)


def rime(salle, image, mot, bonne, autres):
    ajoute(salle, "lecture", "Quel mot finit pareil ?", [bonne] + autres, bonne, "mot", [image], mot,
           parle=f"{mot}. Quel mot finit comme : {mot} ?", indice="Écoute la fin du mot.")


def phrase_trou(salle, phrase, bonne, autres):
    """phrase : « Je dors dans mon _. »"""
    assert phrase.count("_") == 1, phrase
    ajoute(salle, "lecture", "Quel mot va ici ?", [bonne] + autres, bonne, "texte", [], phrase,
           parle="Lis la phrase. Quel mot manque ?", indice="Essaie chaque mot dans la phrase.")


def contraire(salle, mot, bonne, autres):
    ajoute(salle, "lecture", "Quel est le contraire ?", [bonne] + autres, bonne, "texte", [], mot,
           parle=f"Quel est le contraire de : {mot} ?", indice="Lis chaque mot, sans te presser.")


# ================================================================= salle 1
compter(1, "scarabee", 4, [3, 4, 5], "scarabées")
compter(1, "etoile", 6, [5, 6, 7], "étoiles")
compter(1, "cle", 5, [4, 5, 6], "clés")
compter(1, "diamant", 8, [7, 8, 9], "diamants")
addition(1, 2, 1, [2, 3, 4], "scarabee")
addition(1, 3, 2, [4, 5, 6], "pomme")
addition(1, 4, 2, [5, 6, 7], "etoile")
suite_images(1, ["soleil", "lune"], 6, ["soleil", "lune"])
suite_images(1, ["chat", "chat", "souris"], 6, ["chat", "souris"])
suite_nombres(1, [1, 2, 3, "?", 5], 4, [4, 6, 2], "Compte : un, deux, trois...")
mot_efface(1, "moto", "moto", "m_to", "o", ["o", "a", "i"])
mot_efface(1, "robe", "robe", "r_be", "o", ["o", "u", "i"])
mot_efface(1, "velo", "vélo", "vé_o", "l", ["l", "r", "m"])
syllabe(1, "lapin", "lapin", ["la", "ma", "ra"])
syllabe(1, "robot", "robot", ["ro", "lo", "mo"])
syllabe(1, "vase", "vase", ["va", "sa", "la"])
lire_mot(1, "lune", "lune", ["robot", "moto"])
lire_mot(1, "vélo", "velo", ["robe", "lune"])

# ================================================================= salle 2
complement(2, 7, 10, [2, 3, 4])
complement(2, 6, 10, [3, 4, 5])
complement(2, 8, 10, [1, 2, 3])
complement(2, 5, 10, [4, 5, 6])
addition(2, 5, 3, [7, 8, 9])
addition(2, 6, 4, [9, 10, 11])
addition(2, 10, 3, [12, 13, 14])
soustraction(2, 6, 1, [4, 5, 7])
dizaines(2, 14, [4, 14, 41])
dizaines(2, 17, [17, 16, 71])
suite_nombres(2, [10, 11, 12, "?", 14], 13, [13, 15, 11], "Compte après douze.")
suite_nombres(2, [2, 4, 6, "?"], 8, [7, 8, 9], "On avance de 2.")
suite_images(2, ["soleil", "lune", "etoile"], 6, ["soleil", "lune", "etoile"])
suite_images(2, ["scarabee", "serpent", "serpent"], 7, ["scarabee", "serpent", "chat"])
mot_efface(2, "tomate", "tomate", "to_te", "ma", ["ma", "ra", "pa"])
mot_efface(2, "banane", "banane", "ba_ne", "na", ["na", "la", "ta"])
mot_efface(2, "tortue", "tortue", "tor_e", "tu", ["tu", "ta", "ti"])
lire_mot(2, "tulipe", "tulipe", ["tomate", "tortue"])
lire_mot(2, "canard", "canard", ["cadeau", "tomate"])
syllabe(2, "papillon", "papillon", ["pa", "ba", "ta"])

# ================================================================= salle 3
dizaines(3, 23, [23, 32, 13])
dizaines(3, 35, [35, 53, 25])
dizaines(3, 41, [41, 14, 51])
dizaines(3, 56, [56, 65, 46])
double(3, 4, [6, 8, 10])
double(3, 5, [10, 15, 7])
double(3, 6, [10, 12, 14])
addition(3, 7, 4, [10, 11, 12])
addition(3, 8, 5, [12, 13, 14])
addition(3, 30, 4, [34, 43, 70])
soustraction(3, 10, 4, [5, 6, 7])
suite_nombres(3, [27, 28, 29, "?", 31], 30, [30, 40, 20], "Après vingt-neuf...")
suite_nombres(3, [10, 20, 30, "?"], 40, [40, 31, 50], "On avance de 10.")
plus_grand(3, [24, 42, 39])
suite_images(3, ["pyramide", "soleil", "soleil", "scarabee"], 8, ["pyramide", "soleil", "scarabee"])
mot_efface(3, "mouton", "mouton", "m_ton", "ou", ["ou", "an", "oi"])
mot_efface(3, "ballon", "ballon", "ball_", "on", ["on", "an", "ou"])
mot_efface(3, "cheval", "cheval", "_eval", "ch", ["ch", "f", "v"])
mot_efface(3, "loup", "loup", "l_p", "ou", ["ou", "on", "a"])
lire_mot(3, "poule", "poule", ["poisson", "loup"])
lire_mot(3, "mouche", "mouche", ["mouton", "loup"])

# ================================================================= salle 4
comparer(4, 49, 53)
comparer(4, 72, 27)
comparer(4, 60, 60)
plus_grand(4, [67, 76, 70])
plus_grand(4, [58, 85, 80], petit=True)
dizaines(4, 74, [74, 47, 64])
dizaines(4, 92, [92, 29, 82])
addition(4, 37, 10, [47, 38, 57])
addition(4, 26, 3, [29, 56, 28])
addition(4, 9, 6, [14, 15, 16])
soustraction(4, 17, 2, [15, 19, 14])
soustraction(4, 45, 10, [35, 44, 55])
double(4, 20, [40, 22, 30])
suite_nombres(4, [68, 69, "?", 71], 70, [70, 80, 60], "Après soixante-neuf...")
suite_nombres(4, [50, 60, 70, "?"], 80, [80, 71, 90], "On avance de 10.")
probleme(4, "Tu as 5 diamants. Tu trouves 3 diamants. Combien en tout ?",
         "Tu as 5 diamants. Tu trouves 3 diamants. Combien en as-tu en tout ?", 8, [7, 8, 9], "diamant", 5, 3,
         "Compte tous les diamants.")
probleme(4, "Il y a 9 momies. 4 dorment. Combien jouent ?",
         "Il y a 9 momies. 4 momies dorment. Combien de momies jouent ?", 5, [4, 5, 6], "fantome", 9, -4,
         "Enlève celles qui dorment.")
mot_efface(4, "chapeau", "chapeau", "chap_", "eau", ["eau", "ou", "in"])
mot_efface(4, "poisson", "poisson", "p_sson", "oi", ["oi", "ou", "an"])
mot_efface(4, "singe", "singe", "s_ge", "in", ["in", "on", "ou"])
lire_phrase(4, "Il nage dans l'eau.", "poisson", ["poule", "cheval"])
lire_phrase(4, "Elle brille la nuit.", "lune", ["tomate", "robe"])

# ================================================================= salle 5
addition(5, 25, 30, [55, 28, 45])
addition(5, 34, 9, [43, 44, 33])
addition(5, 47, 8, [54, 55, 65])
addition(5, 23, 14, [37, 36, 47])
soustraction(5, 50, 6, [44, 46, 56])
soustraction(5, 76, 30, [46, 73, 36])
complement(5, 14, 20, [6, 4, 7])
double(5, 9, [18, 16, 19])
comparer(5, 89, 98)
suite_nombres(5, [85, 80, 75, "?"], 70, [70, 65, 74], "On recule de 5.")
suite_nombres(5, [97, 98, 99, "?"], 100, [100, 110, 90], "C'est un nombre à 3 chiffres !")
probleme(5, "3 coffres. 5 diamants dans chaque coffre. Combien de diamants ?",
         "Il y a 3 coffres. Il y a 5 diamants dans chaque coffre. Combien de diamants en tout ?", 15, [8, 15, 10],
         "diamant", 5, 103, "5 et 5 et encore 5.")
probleme(5, "Tu as 20 pièces. Tu en donnes 6. Combien en reste-t-il ?",
         "Tu as 20 pièces. Tu en donnes 6. Combien en reste-t-il ?", 14, [14, 16, 26], "piece", 20, -6,
         "20, c'est 10 et 10.")
mot_efface(5, "abeille", "abeille", "ab_e", "eill", ["eill", "ail", "ouill"])
mot_efface(5, "bateau", "bateau", "bat_", "eau", ["eau", "eu", "oi"])
mot_efface(5, "etoile", "étoile", "ét_le", "oi", ["oi", "ou", "on"])
lire_phrase(5, "Il a huit pattes et une toile.", "araignee", ["serpent", "abeille"])
lire_phrase(5, "Le roi la porte sur la tête.", "couronne", ["cle", "ballon"])
lire_phrase(5, "Elle a une carapace verte.", "tortue", ["souris", "abeille"])
lire_phrase(5, "Il miaule et il aime le lait.", "chat", ["loup", "canard"])

# ================================================================= donjon, salle 1 : les caves
compter(11, "bougie", 5, [4, 5, 6], "bougies")
compter(11, "fromage", 7, [6, 7, 8], "fromages")
compter(11, "bouclier", 9, [8, 9, 10], "boucliers")
addition(11, 3, 3, [5, 6, 7], "fraise")
addition(11, 5, 2, [6, 7, 8], "cle")
forme(11, "rond", ["carre", "triangle"])
forme(11, "carre", ["rond", "triangle"])
forme(11, "triangle", ["rectangle", "rond"])
suite_images(11, ["epee", "bouclier"], 6, ["epee", "bouclier"])
suite_images(11, ["bougie", "bougie", "livre"], 6, ["bougie", "livre"])
suite_nombres(11, [4, 5, 6, "?", 8], 7, [7, 9, 5], "Compte : quatre, cinq, six...")
intrus(11, ["pomme", "fraise", "cerise"], "moto", "Trois se mangent.")
intrus(11, ["chat", "lapin", "souris"], "robe", "Trois sont des animaux.")
mot_efface(11, "lit", "lit", "l_t", "i", ["i", "a", "o"])
mot_efface(11, "livre", "livre", "_vre", "li", ["li", "lo", "la"])
mot_efface(11, "epee", "épée", "é_ée", "p", ["p", "t", "m"])
syllabe(11, "magicien", "magicien", ["ma", "la", "na"])
syllabe(11, "potion", "potion", ["po", "to", "bo"])
lire_mot(11, "roi", "roi", ["lit", "livre"])
lire_mot(11, "lit", "lit", ["roi", "pomme"])

# ================================================================= donjon, salle 2 : la bibliotheque
complement(12, 9, 10, [1, 2, 3], "livre")
complement(12, 4, 10, [5, 6, 7], "bougie")
complement(12, 7, 10, [3, 4, 2], "potion")
addition(12, 7, 3, [9, 10, 11])
addition(12, 10, 6, [15, 16, 17])
soustraction(12, 8, 3, [4, 5, 6])
dizaines(12, 16, [16, 15, 61])
heure(12, 3, [3, 12, 9])
heure(12, 6, [6, 12, 5])
heure(12, 10, [10, 12, 2])
monnaie(12, [2, 1], [3, 2, 4])
monnaie(12, [2, 2], [4, 2, 5])
suite_nombres(12, [16, 17, 18, "?", 20], 19, [19, 21, 17], "Compte après dix-huit.")
suite_nombres(12, [5, 10, 15, "?"], 20, [20, 16, 25], "On avance de 5.")
suite_images(12, ["livre", "potion", "hibou"], 6, ["livre", "potion", "hibou"])
intrus(12, ["vache", "cochon", "cheval"], "balai", "Trois sont des animaux.")
mot_efface(12, "vache", "vache", "va_e", "ch", ["ch", "t", "l"])
mot_efface(12, "balai", "balai", "ba_ai", "l", ["l", "r", "n"])
mot_efface(12, "porte", "porte", "por_", "te", ["te", "la", "mi"])
rime(12, "chat", "chat", "rat", ["loup", "lune"])
lire_mot(12, "dragon", "dragon", ["grenouille", "renard"])
lire_mot(12, "livre", "livre", ["lit", "loup"])

# ================================================================= donjon, salle 3 : les remparts
dizaines(13, 28, [28, 82, 38])
dizaines(13, 47, [47, 74, 37])
dizaines(13, 52, [52, 25, 62])
double(13, 7, [14, 12, 16])
double(13, 8, [16, 18, 14])
addition(13, 9, 4, [12, 13, 14])
addition(13, 20, 7, [27, 72, 28])
soustraction(13, 12, 3, [9, 8, 10])
plus_grand(13, [35, 53, 50])
comparer(13, 38, 41)
heure(13, 7, [7, 12, 8])
heure(13, 11, [11, 12, 1])
monnaie(13, [2, 2, 1], [5, 3, 6])
monnaie(13, [2, 2, 2, 1], [7, 4, 8])
forme(13, "rectangle", ["carre", "triangle"])
suite_nombres(13, [38, 39, "?", 41], 40, [40, 50, 30], "Après trente-neuf...")
suite_images(13, ["roi", "reine", "dragon", "dragon"], 8, ["roi", "reine", "dragon"])
intrus(13, ["poule", "canard", "hibou"], "cochon", "Trois ont des plumes.")
mot_efface(13, "hibou", "hibou", "hib_", "ou", ["ou", "on", "oi"])
mot_efface(13, "champignon", "champignon", "_ampignon", "ch", ["ch", "j", "s"])
mot_efface(13, "cochon", "cochon", "coch_", "on", ["on", "an", "ou"])
rime(13, "mouton", "mouton", "ballon", ["tortue", "lapin"])
phrase_trou(13, "Je dors dans mon _.", "lit", ["feu", "pain"])
contraire(13, "grand", "petit", ["rouge", "gentil"])

# ================================================================= donjon, salle 4 : la tour du dragon
comparer(14, 66, 76)
comparer(14, 91, 19)
dizaines(14, 83, [83, 38, 73])
dizaines(14, 97, [97, 79, 87])
addition(14, 45, 10, [55, 46, 65])
addition(14, 32, 25, [57, 55, 67])
addition(14, 28, 5, [33, 32, 78])
soustraction(14, 60, 20, [40, 80, 30])
soustraction(14, 15, 6, [9, 8, 11])
double(14, 15, [30, 20, 25])
complement(14, 13, 20, [7, 6, 8], "epee")
heure(14, 4, [4, 6, 10], demie=True)
heure(14, 9, [9, 6, 3], demie=True)
monnaie(14, [2, 2, 2, 2, 1], [9, 5, 10])
suite_nombres(14, [79, 80, 81, "?"], 82, [82, 90, 28], "Compte après quatre-vingt-un.")
suite_nombres(14, [100, 90, 80, "?"], 70, [70, 60, 79], "On recule de 10.")
intrus(14, ["dragon", "hibou", "abeille"], "cochon", "Trois savent voler.")
probleme(14, "Tu as 7 clés. Tu trouves 4 clés. Combien en tout ?",
         "Tu as 7 clés. Tu trouves 4 clés. Combien en as-tu en tout ?", 11, [10, 11, 12], "cle", 7, 4,
         "Compte toutes les clés.")
probleme(14, "Le dragon a 12 pièces. Il en donne 4. Combien en reste-t-il ?",
         "Le dragon a 12 pièces. Il en donne 4. Combien en reste-t-il ?", 8, [7, 8, 16], "piece", 12, -4,
         "Pars de 12 et recule de 4.")
probleme(14, "2 coffres. 6 pièces dans chaque coffre. Combien de pièces ?",
         "Il y a 2 coffres. Il y a 6 pièces dans chaque coffre. Combien de pièces en tout ?", 12, [8, 12, 26],
         "piece", 6, 102, "C'est 6 et encore 6.")
mot_efface(14, "gateau", "gâteau", "gât_", "eau", ["eau", "ou", "on"])
mot_efface(14, "reine", "reine", "r_ne", "ei", ["ei", "oi", "ou"])
mot_efface(14, "grenouille", "grenouille", "gren_", "ouille", ["ouille", "eille", "aille"])
rime(14, "roi", "roi", "trois", ["lune", "loup"])
phrase_trou(14, "Le dragon crache du _.", "feu", ["lit", "roi"])
phrase_trou(14, "Le chevalier monte sur son _.", "cheval", ["pain", "feu"])
contraire(14, "ouvert", "fermé", ["petit", "rapide"])
lire_phrase(14, "Il dort le jour et vole la nuit.", "hibou", ["poule", "vache"])
lire_phrase(14, "On la tourne pour ouvrir la porte.", "cle", ["lit", "pomme"])

# ================================================================= dialogues
dialogues = {}


def scene(cle, *lignes):
    """Une ligne : (qui, texte), ou (qui, texte, ce que dit la voix)."""
    sortie = []
    pareil = {l["texte"]: l["voix"] for l in dialogues.get(cle.replace("_doigts", ""), [])}
    for i, (qui, texte, *parle) in enumerate(lignes):
        assert len(texte) <= 52, f"bulle trop longue ({len(texte)}) : {texte}"
        k = pareil.get(texte) or dire(f"d_{cle}_{i + 1}", parle[0] if parle else texte, qui)
        sortie.append({"qui": qui, "texte": texte, "voix": k})
    dialogues[cle] = sortie


def doigts(cle, *lignes):
    """La meme scene quand on joue au doigt, sans clavier."""
    assert len(lignes) == len(dialogues[cle]), cle
    scene(cle + "_doigts", *lignes)


# ---- le village
scene("village", ("bastet", "Miaou ! Je suis Bastet."), ("bastet", "Voici notre village."),
      ("bastet", "Avance avec les flèches."), ("bastet", "Va parler à Arthur, le chevalier !"))
doigts("village", ("bastet", "Miaou ! Je suis Bastet."), ("bastet", "Voici notre village."),
       ("bastet", "Avance avec le pouce gauche."), ("bastet", "Va parler à Arthur, le chevalier !"))
scene("arthur_epee", ("arthur", "Bonjour ! Je suis Arthur."), ("arthur", "Un dragon a pris la couronne du roi !"),
      ("arthur", "Trois énigmes, et tu as une épée !"))
scene("arthur_merci", ("arthur", "Bravo ! Appuie sur Ctrl pour frapper.", "Bravo ! Appuie sur contrôle pour frapper."),
      ("arthur", "Va voir la pyramide et le donjon !"))
doigts("arthur_merci", ("arthur", "Bravo ! Frappe avec le bouton rouge."), ("arthur", "Va voir la pyramide et le donjon !"))
scene("classe_arthur", ("arthur", "On fait un peu de tout ?"), ("arthur", "Trois étoiles, et tu gagnes un cœur !"))
scene("classe_olaf", ("olaf", "Bienvenue à ma forge !"), ("olaf", "Ici, on compte. Tu es prêt ?"),
      ("olaf", "Trois étoiles, et tu as un cadeau !"))
scene("classe_merlin", ("merlin", "Bienvenue dans mon école !"), ("merlin", "Ici, on lit des mots magiques."),
      ("merlin", "Trois étoiles, et tu as un cadeau !"))
scene("classe_robin", ("robin", "Bienvenue dans mon camp !"), ("robin", "Ici, on réfléchit. C'est rigolo !"),
      ("robin", "Trois étoiles, et tu as un cadeau !"))
scene("etoile1", ("bastet", "Une étoile ! Encore deux !"))
scene("etoile2", ("bastet", "Deux étoiles ! Encore une !"))
scene("etoile3", ("bastet", "Trois étoiles ! Tu es un champion !"))
scene("etoile_plus", ("bastet", "Encore une étoile ! Bravo !"))
scene("tenues", ("bastet", "Garde bien tes étoiles !"), ("bastet", "À la boutique, elles donnent des tenues !"))
scene("champion", ("bastet", "Tu es trop beau ! Miaou !"))
scene("maison_vide", ("bastet", "Personne ! Cherche dans le donjon."))
scene("stand_ferme", ("bastet", "Il te faut un arc pour jouer ici."))
scene("cadeau", ("bastet", "Un cadeau ! Joyeux Noël !"))

# ---- les petits conseils
scene("desert", ("bastet", "Cinq dieux vivent dans la pyramide."), ("bastet", "Ils ont des cadeaux pour toi !"))
scene("chateau", ("bastet", "Voici le donjon du chevalier."), ("bastet", "Des amis nous attendent. On y va !"))
scene("sauter", ("bastet", "Saute avec la flèche du haut !"))
doigts("sauter", ("bastet", "Saute avec le bouton vert !"))
scene("torche", ("bastet", "Une petite bête ! Appuie sur Ctrl !", "Une petite bête ! Appuie sur contrôle !"))
doigts("torche", ("bastet", "Une petite bête ! Vite, le bouton rouge !"))
scene("enigme", ("bastet", "Un coffre magique !"), ("bastet", "Réponds et il va s'ouvrir."))
scene("lasso", ("bastet", "Tu vois l'anneau ? Appuie sur 0 !", "Tu vois l'anneau ? Appuie sur zéro !"))
doigts("lasso", ("bastet", "Tu vois l'anneau ? Appuie sur le lasso !"))
scene("epee", ("bastet", "Un squelette ! Appuie sur Ctrl !", "Un squelette ! Appuie sur contrôle !"))
doigts("epee", ("bastet", "Un squelette ! Vite, le bouton rouge !"))
scene("arc", ("bastet", "Vise la cible ! Appuie sur 1 !", "Vise la cible ! Appuie sur un !"))
doigts("arc", ("bastet", "Vise la cible ! Appuie sur l'arc !"))
scene("ailes", ("bastet", "Saute deux fois : tu voles !"))
scene("bottes", ("bastet", "Saute deux fois : hop, hop !"))
scene("coeurs", ("bastet", "Ce n'est rien. On recommence !"))
scene("vide", ("bastet", "Oups ! Je te rattrape."))
scene("secret", ("bastet", "Un trésor caché ! Bravo !"))
scene("tresor", ("bastet", "Le grand trésor ! Miaou !"))

# ---- les aventures
scene("aventure", ("bastet", "Pas d'énigme ici : on s'amuse !"))
scene("grimper", ("bastet", "Monte avec la flèche du haut !"))
doigts("grimper", ("bastet", "Pousse le pouce vers le haut pour monter !"))
scene("rebond", ("bastet", "Saute dessus : ça rebondit !"))
scene("boule", ("bastet", "Cours ! Cours !"))
scene("boule_oups", ("bastet", "Oups ! On recommence."))
scene("tir", ("bastet", "Le tir à l'arc !"), ("bastet", "Vise avec les flèches haut et bas."),
      ("bastet", "Appuie sur espace pour tirer !"))
doigts("tir", ("bastet", "Le tir à l'arc !"), ("bastet", "Vise avec le pouce gauche."), ("bastet", "Tire avec le bouton vert !"))
scene("tir_vague1", ("bastet", "Des ballons ! Vise bien !"))
scene("tir_vague2", ("bastet", "Attention, elles bougent !"))
scene("tir_fini", ("bastet", "Bravo ! Quel bel archer !"))
scene("scorpion", ("scorpion", "Je suis le roi des scorpions !"), ("scorpion", "Tu veux passer ? Attrape-moi !"),
      ("bastet", "Saute ! Et tape quand il voit des étoiles !"))
scene("scorpion_fini", ("scorpion", "Aïe, aïe, aïe ! Tu as gagné !"))
scene("grosos", ("grosos", "Je suis Gros-Os !"), ("grosos", "Personne ne passe !"),
      ("bastet", "Saute ! Et tape quand il voit des étoiles !"))
scene("grosos_fini", ("grosos", "Oh non ! J'ai perdu mes os !"))

# ---- la pyramide
scene("dieu1", ("khepri", "Je suis Khépri, le scarabée."), ("khepri", "Trois énigmes, et le lasso est à toi !"))
scene("don1", ("khepri", "Bravo ! Voici le lasso."))
scene("dieu2", ("anubis", "Je suis Anubis, le chacal."), ("anubis", "Trois énigmes pour une super épée !"))
scene("don2", ("anubis", "Bravo ! Regarde ton épée !"))
scene("dieu3", ("thot", "Je suis Thot, l'ibis."), ("thot", "Trois énigmes pour un super arc !"))
scene("don3", ("thot", "Bravo ! Regarde ton arc !"))
scene("dieu4", ("horus", "Je suis Horus, le faucon."), ("horus", "Trois énigmes, et tu auras mes ailes !"))
scene("don4", ("horus", "Bravo ! Voici mes ailes."))
scene("dieu5", ("ra", "Je suis Râ, le soleil."), ("ra", "Tu es arrivé tout en haut !"), ("ra", "Encore trois énigmes !"))
scene("don5", ("ra", "Bravo ! Tu es le roi du soleil !"), ("ra", "Voici la couronne de pharaon."))
scene("fin", ("bastet", "Tu as réussi ! Miaou !"), ("bastet", "Tu es le roi de la pyramide !"))

# ---- le donjon du chevalier
scene("dieu11", ("olaf", "Je suis Olaf, le costaud."), ("olaf", "Trois énigmes pour une super épée !"))
scene("don11", ("olaf", "Bravo ! Regarde ton épée !"), ("olaf", "Viens me voir au village !"))
scene("dieu12", ("merlin", "Je suis Merlin, le magicien."), ("merlin", "Trois énigmes, et tu auras mes bottes !"))
scene("don12", ("merlin", "Bravo ! Voici mes bottes magiques."), ("merlin", "Viens me voir au village !"))
scene("dieu13", ("robin", "Je suis Robin, l'archer."), ("robin", "Trois énigmes pour un super arc !"))
scene("don13", ("robin", "Bravo ! Regarde ton arc !"), ("robin", "Viens me voir au village !"))
scene("dieu14", ("dragon", "Rrrr ! Qui me réveille ?"), ("dragon", "Je suis Flamme, le dragon."),
      ("dragon", "Je suis tout seul. Tu joues avec moi ?"))
scene("don14", ("dragon", "Merci ! Je me suis bien amusé !"), ("dragon", "Tiens, voici la couronne du roi."))
scene("fin_chateau", ("bastet", "Le dragon est ton ami ! Miaou !"), ("bastet", "Tu es le roi du donjon !"))

# ---- la boutique
dire("qui_es_tu", "Qui es-tu ? Choisis ton héros !")
dire("tenues_bonjour", "Voici les tenues ! Elles s'achètent avec des étoiles.")
dire("tenues_manque", "Il te manque des étoiles. Va faire des exercices avec tes amis !")
dire("question_recommencer", "Tu veux tout recommencer ?")
dire("boutique_bonjour", "Bienvenue à la boutique ! Choisis ce qui te plaît.")
dire("armoire_bonjour", "Voici ton armoire. Choisis tes habits !")
dire("boutique_plein", "Tu as déjà tous les cœurs !")
dire("boutique_verrou", "Gagne d'abord l'épée !")
dire("boutique_manque", "Il te manque des pièces. Reviens bientôt !")
dire("boutique_trop", "Oh, c'est trop ! Regarde bien le prix.")
dire("boutique_bravo", "Merci ! C'est à toi !")
for objet, nom, prix in (
        ("noeud", "Le nœud du chat", 5), ("casquette", "La casquette", 8), ("fleurs", "La couronne de fleurs", 10),
        ("lapin", "Les oreilles de lapin", 12), ("pirate", "Le chapeau de pirate", 15), ("coeur", "Un cœur en plus", 18),
        ("cape_etoiles", "La cape étoilée", 22), ("cape_arc", "La cape arc-en-ciel", 30), ("laser", "L'épée laser", 35),
        ("etoiles", "Les pas d'étoiles", 40), ("chapeau", "Le chapeau d'explorateur", 0), ("cape", "La cape dorée", 0),
        ("nemes", "La couronne de pharaon", 0), ("casque", "Le casque de chevalier", 0), ("cape_rouge", "La cape rouge", 0),
        ("couronne_roi", "La couronne du roi", 0), ("viking", "Le casque viking", 0), ("magicien", "Le chapeau magique", 0),
        ("plume", "Le chapeau à plume", 0), ("garcon", "Un garçon", 0), ("fille", "Une fille", 0)):
    dire("objet_" + objet, nom + ".")
    if prix:
        dire(f"prix_{prix}", f"Ça coûte {prix} euros. Donne la bonne somme !")
for objet, nom, prix in (("archer", "La tenue d'archer", 5), ("mage", "La robe de mage", 6), ("fee", "La robe de fée", 7), ("ninja", "La tenue de ninja", 8),
                         ("viking", "La tenue de viking", 10), ("chevalier", "L'armure d'Arthur", 12), ("dragon", "L'armure du dragon", 15), ("or", "L'armure en or", 20)):
    dire("objet_tenue_" + objet, nom + ".")
    dire(f"etoiles_{prix}", f"Ça coûte {prix} étoiles. Donne le bon nombre !")

for cle, texte in {
    "casque": "Oh ! Un beau casque de chevalier !",
    "bouclier": "Tu as gagné le bouclier ! Il te protège tout seul.",
    "bottes": "Tu as gagné les bottes magiques ! Saute deux fois.",
    "cape_rouge": "Waouh ! Une cape rouge !",
    "couronne_roi": "Tu as gagné la couronne du roi !",
    "lasso": "Tu as gagné le lasso ! Appuie sur la touche zéro pour le lancer.",
    "lasso_doigts": "Tu as gagné le lasso ! Appuie dessus pour le lancer.",
    "epee2": "Waouh ! L'épée de feu ! Elle tape plus fort.",
    "epee3": "Incroyable ! L'épée d'or ! C'est la plus forte.",
    "arc2": "Waouh ! Des flèches de feu !",
    "ailes2": "Tu as gagné les ailes d'Horus ! Saute trois fois !",
    "bottes2": "Tu as gagné les bottes magiques ! Saute trois fois !",
    "viking": "Bravo, champion des maths ! Voici le casque viking !",
    "magicien": "Bravo, champion de lecture ! Voici le chapeau magique !",
    "plume": "Bravo, champion de logique ! Voici le chapeau à plume !",
    "epee": "Tu as gagné l'épée ! Appuie sur la touche contrôle pour frapper.",
    "epee_doigts": "Tu as gagné l'épée ! Appuie sur le bouton rouge pour frapper.",
    "arc": "Tu as gagné l'arc ! Appuie sur la touche un pour tirer.",
    "arc_doigts": "Tu as gagné l'arc ! Appuie dessus pour tirer.",
    "ailes": "Tu as gagné les ailes d'Horus ! Saute deux fois pour voler.",
    "chapeau": "Oh ! Un beau chapeau d'explorateur !",
    "cape": "Waouh ! Une cape dorée !",
    "couronne": "Tu as gagné la couronne de pharaon !",
    "coeur": "Tu as gagné un cœur en plus !",
}.items():
    dire("gain_" + cle, texte)

# ---- les mini-jeux
scene("sarcophage", ("bastet", "Oh ! Un sarcophage fermé !"), ("bastet", "Range les scarabées du plus petit au plus grand."))
scene("momie", ("momie", "Ouah ! J'ai bien dormi !"), ("momie", "Merci ! Voici mon trésor."))
scene("passage", ("bastet", "Un passage secret ! Entre vite !"))
scene("puzzle", ("bastet", "Une image va se casser en morceaux !"), ("bastet", "Choisis deux morceaux : ils changent de place."))
scene("peche", ("bastet", "Miam, des poissons !"), ("bastet", "Quand le bouchon plonge, appuie vite sur espace !"))
doigts("peche", ("bastet", "Miam, des poissons !"), ("bastet", "Quand le bouchon plonge, vite, le bouton vert !"))
scene("peche_rate", ("bastet", "Il est parti ! Essaie encore."))
for cle, texte in (("sardine", "Une sardine !"), ("carpe", "Une belle carpe !"), ("lune", "Un poisson-lune !"), ("chat", "Un poisson-chat !"),
                   ("etoile", "Une étoile de mer !"), ("botte", "Oh ! Une vieille botte !"), ("canard", "Un canard de bain !"), ("or", "Un poisson d'or !")):
    scene("poisson_" + cle, ("bastet", texte))
scene("labyrinthe", ("bastet", "Il fait noir ! Allume les torches."))
scene("laby_aide", ("bastet", "Suis la luciole !"))
scene("laby_toutes", ("bastet", "Toutes les torches brillent !"))
scene("camp", ("bastet", "Voici le camp des chevaliers !"))
scene("bombes", ("robin", "Fais tomber mes cartons !"), ("robin", "Vise avec les flèches, puis lance avec espace."))
doigts("bombes", ("robin", "Fais tomber mes cartons !"), ("robin", "Vise avec le pouce, lance avec le bouton vert."))
scene("trebuchet", ("olaf", "Voici mon trébuchet ! Il lance des citrouilles."), ("olaf", "Vise avec les flèches, puis tire avec espace."))
doigts("trebuchet", ("olaf", "Voici mon trébuchet ! Il lance des citrouilles."), ("olaf", "Vise avec le pouce, tire avec le bouton vert."))
scene("siege_vague1", ("bastet", "Encore ! Vise plus loin."))
scene("siege_vague2", ("bastet", "Un château en carton !"))
# ---- le mode record
dire("records_choix", "Tu joues pour t'amuser, ou pour battre le record ?")
dire("records_nouveau", "Nouveau record ! Tu es le meilleur !")
dire("records_bravo", "Bien joué ! Tu recommences ?")
scene("tir_record", ("bastet", "Ne laisse aucun ballon s'envoler !"))
scene("peche_record", ("bastet", "Attends le grand plouf, puis tire vite !"))
scene("bombes_record", ("bastet", "Arrête les chariots avant la ligne !"))
dire("jeu_ranger", "Range les scarabées, du plus petit au plus grand !")
dire("jeu_regarde", "Regarde bien l'image !")
dire("jeu_puzzle", "Refais l'image !")
for i in range(1, 101):
    dire(f"nombre_{i}", str(i))

bravos = ["Bravo !", "Super !", "Oui, c'est ça !", "Génial !", "Bien joué !", "Tu es très fort !"]
essais = ["Presque ! Essaie encore.", "Pas tout à fait. Regarde bien.", "Tu y es presque !"]
for i, t in enumerate(bravos):
    dire(f"bravo_{i + 1}", t)
for i, t in enumerate(essais):
    dire(f"essai_{i + 1}", t)


# ================================================================= controles
FAUTE = re.compile(r"\b(de|le|la|je|que|se|ne|me|te)\s+[aàâeéèêiîoôuûœ]", re.I)


def relit(texte, ou):
    """Attrape les élisions oubliées (« de étoiles »)."""
    faute = FAUTE.search(texte)
    if faute:
        raise SystemExit(f"Faute dans {ou} : « {texte} »")


SALLES = [1, 2, 3, 4, 5, 11, 12, 13, 14]


def verifie():
    for e in exercices:
        for champ in ("consigne", "indice", "texte"):
            relit(e[champ], e["id"])
    for v in voix.values():
        relit(v["texte"], v["cle"])
    for e in exercices:
        t = e["texte"]
        bonne = e["choix"][e["bonne"]]
        m = re.fullmatch(r"(\d+) ([+-]) (\d+) = \?", t)
        if m:
            a, op, b = int(m[1]), m[2], int(m[3])
            assert int(bonne) == (a + b if op == "+" else a - b), e["id"]
            assert 0 <= int(bonne) <= 100, f"{e['id']} sort du programme"
        if e["visuel"] == "dizaines":
            assert int(bonne) == e["nombre"] * 10 + e["nombre2"], e["id"]
        if e["visuel"] == "complement":
            assert e["nombre"] + int(bonne) == e["nombre2"], e["id"]
        if e["visuel"] == "probleme":
            a, b = e["nombre"], e["nombre2"]
            attendu = a * (b - 100) if b > 100 else a + b
            assert int(bonne) == attendu, e["id"]
        if e["visuel"] == "pieces":
            assert int(bonne) == sum(int(o[-1]) for o in e["objets"]), e["id"]
    for s in SALLES:
        n = [e for e in exercices if e["salle"] == s]
        genres = {e["genre"] for e in n}
        assert len(n) >= 15 and genres == {"maths", "logique", "lecture"}, (s, len(n), genres)


verifie()

images = sorted({o[4:] if o.startswith("img:") else o
                 for e in exercices for o in e["objets"] + e["choix"]
                 if o.startswith("img:") or (o in e["objets"] and not re.fullmatch(r"[\d?]+", o))})

os.makedirs(os.path.join(PROJET, "Enigmes"), exist_ok=True)
os.makedirs(os.path.join(ICI, "_genere"), exist_ok=True)
with open(os.path.join(PROJET, "Enigmes", "enigmes.json"), "w", encoding="utf-8", newline="\n") as f:
    json.dump({"exercices": exercices,
               "scenes": [{"cle": k, "lignes": v} for k, v in dialogues.items()],
               "nbBravos": len(bravos), "bravos": bravos, "essais": essais}, f, ensure_ascii=False, indent=1)
with open(os.path.join(ICI, "_genere", "voix.json"), "w", encoding="utf-8", newline="\n") as f:
    json.dump(list(voix.values()), f, ensure_ascii=False, indent=1)
with open(os.path.join(ICI, "_genere", "images.json"), "w", encoding="utf-8", newline="\n") as f:
    json.dump(images, f, ensure_ascii=False)

print(f"{len(exercices)} enigmes, {len(voix)} phrases a dire, {len(images)} images")
for s in SALLES:
    print(f"  salle {s} : {sum(e['salle'] == s for e in exercices)}")
print(images)
sys.exit(0)
