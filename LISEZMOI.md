# Pyramidiot

Un jeu d'aventure pour s'entraîner à lire, compter et réfléchir, niveau CP.
On part d'un village. D'un côté, la pyramide et ses cinq dieux. De l'autre, le donjon du chevalier et son dragon.
Les exercices font gagner l'équipement, et l'équipement ouvre le chemin.

## Jouer

Double-clic sur `Jeu/Pyramidiot.exe`.

| Touche | Ce qu'elle fait |
| --- | --- |
| Flèches | marcher (dans le village : partout ; ailleurs : gauche et droite) |
| Espace | sauter, parler, ouvrir un coffre magique, passer la bulle |
| Flèche du haut | grimper aux lianes et aux échelles, sauter |
| A | torche, puis épée |
| Z | lasso, quand un anneau brille |
| E | arc |
| Échap | pause, retour au village |

Pour répondre aux énigmes : la souris, les chiffres 1 2 3, ou les flèches puis Espace.
Le bouton jaune relit la question à voix haute. Une manette marche aussi.

Le jeu se souvient de tout : équipement, pièces, étoiles, étapes atteintes.
« Nouvelle partie » sur l'écran d'accueil efface la partie et repart de zéro.

## Le village

- **Arthur** donne l'épée, puis propose des exercices de toutes sortes.
- **Olaf** (maths), **Merlin** (lecture) et **Robin** (logique) arrivent quand on les a rencontrés dans le donjon.
  Quatre exercices donnent une étoile ; trois étoiles donnent un cadeau.
- **La boutique** vend des chapeaux, des capes et d'autres surprises. On paie le compte juste, en pièces et en billets.
- **La maison** contient l'armoire : on y change de tenue.
- **Le stand de tir** ouvre quand on a l'arc.
- **La mare** : on y pêche. Espace pour lancer, Espace encore quand le bouchon plonge.
- **La table aux puzzles** : on échange les morceaux deux par deux. Il y a six images, de plus en plus découpées.

## Les mini-jeux

Ici, rien à lire ni à compter pour gagner, sauf les scarabées. On ne perd jamais rien, et la croix rouge permet d'arrêter.

| Mini-jeu | Où | Comment on joue |
| --- | --- | --- |
| La pêche | la mare du village, le Nil | attendre que le bouchon plonge, puis Espace |
| Les puzzles | la table du village | cliquer sur deux morceaux pour les échanger |
| Le labyrinthe à la torche | la pyramide | marcher près des torches pour les allumer ; une luciole aide si on est perdu |
| Les scarabées dorés | les sarcophages de la pyramide | ranger les nombres du plus petit au plus grand |
| Les bombes, le trébuchet | le camp d'entraînement du donjon | flèches pour viser, Espace pour tirer |
| Le tir à l'arc | le village, la grosse boule, les toits | E pour tirer |

## La pyramide

| Étape | Ce qu'on y trouve | On y travaille | On y gagne |
| --- | --- | --- | --- |
| Le désert | pour commencer | | |
| 1 | Khépri | nombres jusqu'à 10, premières syllabes | lasso, chapeau |
| Le jardin du Nil | aventure | rien, on s'amuse | trésor |
| 2 | Anubis | nombres jusqu'à 20, compléments à 10 | épée plus forte, cœur |
| Le labyrinthe | dans le noir avec la torche, un sarcophage | ranger des nombres | trésor |
| 3 | Thot | dizaines et unités, doubles, sons ou, on, ch | arc, cape |
| La grosse boule | aventure, tir à l'arc, roi scorpion | rien, on s'amuse | trésor |
| 4 | Horus | nombres jusqu'à 100, petits problèmes | ailes, cœur |
| 5 | Râ | un peu de tout, et des phrases à lire | couronne, cœur |

## Le donjon

| Étape | Ce qu'on y trouve | On y travaille | On y gagne |
| --- | --- | --- | --- |
| La cour | pour commencer | | |
| 1 | Olaf | comme la salle 1, plus les formes et l'intrus | épée plus forte, casque |
| La forêt enchantée | aventure | rien, on s'amuse | trésor |
| 2 | Merlin | nombres jusqu'à 20, l'heure, les rimes | bottes, bouclier |
| Le camp d'entraînement | aventure, bombes, trébuchet | rien, on s'amuse | trésor |
| 3 | Robin | dizaines, pièces en euros, contraires | arc, cape rouge |
| Les toits du château | aventure, tir à l'arc, Gros-Os | rien, on s'amuse | trésor |
| 4 | Flamme, le dragon | un peu de tout, et des phrases à lire | couronne du roi, cœur |

L'épée, l'arc et les ailes comptent dans les deux mondes : les gagner deux fois les rend plus forts.
Chaque salle cache un trésor en hauteur. Beaucoup demandent de revenir avec les ailes ou les bottes.

La progression suit le programme de cycle 2 (Bulletin officiel du 31 octobre 2024).

## Suivre ses progrès

Chaque réponse est notée dans un fichier qui s'ouvre avec Excel :
`%USERPROFILE%\AppData\LocalLow\Pyramidiot\Pyramidiot\carnet.csv`
La dernière colonne donne le nombre d'erreurs avant la bonne réponse.

## Changer le jeu

- **Ajouter ou corriger une énigme** : `Outils/enigmes.py`, puis `python enigmes.py`.
  Le script vérifie les calculs. Pour les voix : `powershell -ExecutionPolicy Bypass -File voix.ps1`, puis `python volume.py`.
- **Changer une salle** : dans `Assets/_Pyramidiot/Editor/`, les fichiers `LevelBuilder` (pyramide),
  `LevelBuilder.Chateau`, `LevelBuilder.Village`, `LevelBuilder.Aventures` et `LevelBuilder.MiniJeux`,
  puis dans Unity le menu *Pyramidiot > 2. Construire les salles*.
  Attention, ce menu remplace les retouches faites à la main dans la scène.
- **Changer les images des puzzles** : six images au format 4:3 dans `Resources/Puzzles/`, de `puzzle_1` à `puzzle_6`.
- **Ajouter un objet à la boutique** : `Scripts/Shop/Wardrobe.cs`, puis le menu *Pyramidiot > 4. Photographier la boutique*.
- **Refaire le jeu Windows** : menu *Pyramidiot > 3. Fabriquer le jeu Windows*.

## D'où viennent les choses

- Personnages et décors : packs KayKit (Kay Lousberg), licence CC0.
- Village, bestioles, chat, dieux, sons, musiques et textures : fabriqués pour ce jeu.
- Dessins des énigmes (emojis), police Comic Sans et voix : ceux de Windows.
  Très bien pour jouer en famille ; à remplacer avant de publier ou de vendre le jeu.
