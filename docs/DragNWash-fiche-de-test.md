# Drag'n Wash Archipelago : fiche de test du jeu de base

Remplis les `____` et mets un `x` dans les `[ ]`. Laisse vide si tu ne sais pas.

## 0. Préparation

1. Utilise un emplacement de sauvegarde vide.
2. Désactive les mods qui changent le jeu (sandbox, Bathroom Break, etc.). Weather Picker peut rester : il ne fait rien sans action du joueur.
3. Tu peux garder la traduction et Kobold Vision. Kobold Vision aide à voir les zones sales.
4. Version du jeu : 2026.11.13
5. Chargeur : DnW Mod Loader 11/04/2026 (317a98f0). Mods actifs : Kobold Vision, Weather Picker, DragNWash.ModFramework (avec Assets, Saves, ToolWindow), DragNWashLocalization, DragNWashAutoTrad

Gauche et droite sont toujours celles du dragon.

## 1. Tests généraux, à faire au niveau 1

**Avant de toucher un outil**

- [x] Le bouton de musique marche tout de suite
- [x] Le bouton du portail marche tout de suite
- [x] Il faut appuyer sur le bouton du portail pour que le dragon entre
- [x] Il n'y a pas de tutoriel du téléphone
- L'introduction part-elle **avant** l'ouverture du portail ? ____

**Nettoyage**

- [x] L'éponge nettoie seulement quand elle est mouillée avec le seau
- [x] Le pistolet à eau seul n'enlève pas la saleté
- [x] Le savon dure un nombre d'utilisations
- [x] Le seau baisse d'un cran à chaque mouillage. Nombre de crans : ____
- [x] Il faut rincer tout le savon avec le pistolet à eau pour finir le niveau

**Mesure de la propreté**

Le jeu a deux barres : « PROPRE » et « SAVONNEUX ». Lave une tache avec l'éponge, **sans rincer**, et regarde-les.

- [x] « PROPRE » monte avant le rinçage
- [x] « SAVONNEUX » monte avec l'éponge mouillée, même sur une zone propre
- [x] « SAVONNEUX » descend au rinçage
- [x] « PROPRE » ne monte plus au rinçage
- [x] Aucun pourcentage écrit. Il faut un mod de test
- [x] Les dernières taches s'effacent seules au rinçage quand « PROPRE » est assez haute
- [x] À la moitié de « PROPRE », « BESOIN DE PARLER » apparaît
- [x] Le dragon repart seulement après le rinçage, avec le bouton du portail
- [x] Impossible de renvoyer un dragon sale

**Fin de niveau**

- Le niveau suivant commence-t-il tout seul ? **Oui** (confirmé par DnW AP Probe : état `WalkingToExit`, puis niveau suivant)
- Le menu permet-il de rejouer un ancien niveau ? **Non**, pas dans le jeu de base

## 2. Reprise d'un niveau, à faire au niveau 1 ou 2

1. Lave environ la moitié du dragon.
2. Retourne au menu principal.
3. Recharge la partie.

- La saleté est-elle comme avant, ou tout recommence ? ____
- Les objets sont-ils à la même place ? ____
- Le dialogue d'introduction se rejoue-t-il ? ____

## 3. Une fois par dragon, à son premier niveau

Essaie **sans aucun outil**, avec la main seulement.

| Test | Ryan 1 | Conrad 1 | Alexander 1 |
|---|---|---|---|
| Lève la patte avant gauche | [x] | [x] | [x] |
| Lève la patte avant droite | [x] | [x] | [x] |
| Lève la patte arrière gauche | [x] | [x] | [x] |
| Lève la patte arrière droite | [x] | [x] | [x] |
| Lève la queue | [x] | [x] | [x] |
| Se met sur le dos | [x] | [x] | NON |
| Baisse la tête | [x] | NON | [x] |
| Cœur quand on caresse le visage | [x] | [x] | [x] |
| Réagit quand on touche la tête | [ ] | [ ] | [ ] |
| Réagit quand on touche les ailes | [ ] | [ ] | [ ] |
| Réagit quand on touche le ventre | [ ] | [ ] | [ ] |
| Réagit quand on touche chaque patte | [ ] | [ ] | [ ] |
| Réagit quand on touche la queue | [ ] | [ ] | [ ] |

- Combien de temps faut-il caresser pour avoir le cœur ? ____
- Le toucher de chaque partie demande un mod de test pour être détecté.
- Érection à la main : impossible à Ryan 1 et Alexander 1 (histoire). Possible à Conrad 1, finition comprise.
- Un des dragons n'a-t-il pas d'ailes ou une autre partie ? ____

## 4. Niveau par niveau

**Zones sales :** regarde au début du niveau, avant de laver.

**Dialogue du milieu :** écris quand il part : `sans outil`, `pendant le lavage`, `à la fin`, ou `je ne sais pas`.

### Niveau 1 : Ryan 1

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Quand le tutoriel du téléphone part-il ? ____
- Peut-on le passer ? ____
- Quels outils sont déjà dans la station ? ____
- Remarques : ____

### Niveau 2 : Conrad 1

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- [x] Nombre de branches : 6 (barre « DÉBRIS »)
- Peut-on laver avant de jeter les branches ? ____
- Peut-on finir le niveau sans les jeter ? ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

### Niveau 3 : Alexander 1

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Peut-on tout laver sans escabeau ? ____
- Comment le faire se baisser ? ____
- Remarques : ____

### Niveau 4 : Ryan 2

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Remarques : ____

### Niveau 5 : Conrad 2

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Nombre de blessures : ____ (il y a une barre « BLESSURE »)
- Peut-on laver avant de le soigner ? ____
- Peut-on finir le niveau sans le soigner ? ____
- Remarques : ____

### Niveau 6 : Alexander 2

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Nombre de bottes : ____ (2 attendues)
- Peut-on laver avant de les jeter ? ____
- Remarques : ____

### Niveau 7 : Ryan 3

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Remarques : ____

### Niveau 8 : Conrad 3

- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Nombre de caisses : ____ (2 attendues)
- Contenu de la caisse 1 : ____
- Contenu de la caisse 2 : ____
- Où est le pied-de-biche ? ____
- Était-il déjà là dans les niveaux précédents ? ____
- Le support se monte-t-il avant la gaine ? ____
- Peut-on finir le niveau sans utiliser le support ? ____
- Choix proposés à la fin (texte exact) : ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

### Niveau 9 : Alexander 3

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Nombre de questions possibles : ____
- Peut-on toutes les poser dans le même niveau ? ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

### Niveau 10 : Ryan 4

- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Aliments du panier : œuf [ ] jambon [ ] raisin [ ] melon [ ] autre : ____
- Peut-on tous les donner dans le même niveau ? ____
- Que se passe-t-il si le panier est oublié ? ____
- Choix proposés à la fin (texte exact) : ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

### Niveau 11 : Conrad 4

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Route suivie : ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

### Niveau 12 : Alexander 4

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

### Niveau 13 : Ryan 5

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Route suivie : ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

### Niveau 14 : Conrad 5

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Le support est-il utilisable ? ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

### Niveau 15 : Alexander 5

Zones sales : Tête [ ], Ailes [ ], Ventre [ ], Patte avant gauche [ ], Patte avant droite [ ], Patte arrière gauche [ ], Patte arrière droite [ ], Queue [ ]

- Dialogue du milieu : ____
- Positions refusées à ce niveau : ____
- Outils utilisés ou obligatoires : ____
- Choix proposés (texte exact) : ____
- Support accepté [ ]   Finition spéciale possible [ ]
- Remarques : ____

## 5. Nombres fixes ou au hasard

Recharge avant de finir le niveau, ou recommence avec un autre emplacement de sauvegarde.

| Élément | Essai 1 | Essai 2 | Identique ? |
|---|---|---|---|
| Branches, niveau 2 | ____ | ____ | [ ] |
| Place des branches, niveau 2 | ____ | ____ | [ ] |
| Blessures, niveau 5 | ____ | ____ | [ ] |
| Zones sales, niveau 1 | ____ | ____ | [ ] |

## 6. Routes

Une partie suit une seule route. Les autres se testent plus tard, avec d'autres emplacements.

- Route de cette partie : ____
- Scène de fin vue au niveau : ____
- Les choix du niveau 8 et du niveau 10 changent-ils les zones sales ensuite ? ____

## 7. Ce qui demande un mod de test, à ne pas faire maintenant

- Enregistrer et recharger les images de saleté
- Créer les zones avec les os du modèle
- Charger les niveaux dans le désordre
- Faire apparaître le support, la gaine et les caisses ailleurs
- Réduire les parties intimes sous 0.4
- Bibliothèque d'Archipelago

## Résultats de DnW AP Probe 0.1.0 (Ryan 2, 18 décembre 2026)

- La barre « PROPRE » est lisible par le mod. Elle saute d'environ 86 % à 100 % pendant le rinçage.
- Noms d'animation des 7 positions de Ryan : trouvés (voir le document de conception, 6.2).
- Animation du cœur : pas trouvée. À refaire avec la version 0.1.1.
- Aucun os d'aile chez Ryan et Conrad.
- Crans du seau et savon : pas trouvés. À refaire avec la version 0.1.1.

## Prochain test avec DnW AP Probe 0.1.1 (niveau 5, Conrad 2)

1. Lave Conrad en entier. Le log écrit les zones tout seul.
2. Note le nombre de blessures : **5**
3. Fais chaque position possible une fois.
4. Caresse le visage jusqu'au cœur. Le temps exact n'est pas utile. Le nom de l'objet du cœur reste à trouver.
5. Clique avec la main sur chaque partie du corps.
6. Mouille l'éponge jusqu'à vider le seau. **Mesuré par la sonde** : demi-seau au départ, 5 éponges vides.
7. Les dragons ont-ils des ailes ? ____

## Test fait avec DnW AP Probe 0.1.3 (niveau 6, Alexander 2) : fait le 18 décembre

1. Lave Alexander en entier.
2. Fais lever chaque patte une fois, puis la queue.
3. Caresse le visage jusqu'au cœur.
4. Enlève les bottes.
5. Envoie `probe-log.txt`. Le fichier `game-types` n'est plus nécessaire.

## Test fait avec DnW AP Probe 0.1.4 (niveau 7, Ryan 3) : fait le 18 décembre. Le cœur n'est pas apparu dans le log.

1. Pendant le dialogue d'arrivée, avance quelques lignes.
2. Caresse le visage jusqu'au cœur. Note comment tu fais : clic, clic maintenu, ou frotter. ____
3. Arrose une patte avec le pistolet à eau, pour voir si elle se lève.
4. Envoie `probe-log.txt`.

- Quitter pendant un niveau : le niveau recommence à 0, avant l'arrivée du dragon. Le jeu ne garde pas la saleté.
- Cœur : frotter le visage environ 3 secondes, avec la main ou l'éponge.

## Prochain test court avec DnW AP Probe 0.1.4 (niveau en cours)

1. Frotte le visage du dragon avec la main pendant 3 secondes, jusqu'au cœur.
2. Refais-le avec l'éponge.
3. Envoie `probe-log.txt`.

