# Drag'n Wash : tests pour l'APWorld

Mise à jour : 29 décembre 2026

| Partie | Quand | Outil |
|---|---|---|
| A. Tests en jeu | Maintenant | DnW AP Probe 0.2.12 |
| B. Tests Archipelago | Maintenant | Archipelago 0.6.8, APWorld 0.1.3 |
| C. Tests en jeu avec Archipelago | Après la livraison du mod client | Mod client |

Règles :

1. Copie ta sauvegarde avant de commencer.
2. La sonde efface `probe-log.txt` à chaque lancement du jeu. Elle garde seulement le log d'avant (`probe-log-previous.txt`).
3. Envoie donc le log avant de relancer le jeu.
4. Ne mets pas les logs dans le dépôt.

---

## A. Tests en jeu, maintenant

A1 à A4 sont faits (29 décembre 2026). Suite : A5 à A7.

### A1. Zones sales — fait

**Résultat :** les 6 niveaux sont mesurés. Voir la section 6.3 du document de conception.

1. Lance une partie. Entre dans un niveau.
2. Appuie sur F1. Choisis le niveau. Appuie sur « Charger ».
3. Fais entrer le dragon. Ne le lave pas.
4. Appuie sur F9.
5. Refais les étapes 2 à 4 pour chaque ligne.

| Niveau | Route dans F1 | Fait |
|---|---|---|
| 1 | Aucune romance | [x] |
| 2 | Aucune romance | [x] |
| 3 | Aucune romance | [x] |
| 9 | Aucune romance | [x] |
| 11 | Ryan + Conrad | [x] |
| 12 | Ryan + Conrad | [x] |

**Envoie :** `probe-log.txt`.

### A2. Introduction et portail — fait

**Résultat :** le log de A1 donne la réponse. L'introduction commence et finit avant l'appui sur le bouton du portail, aux 6 niveaux testés.

1. Appuie sur F1. Charge le niveau 1.
2. N'appuie pas sur le bouton du portail. Attends 1 minute.
3. Note si l'introduction démarre : ____
4. Si elle démarre, finis le dialogue. Note si le portail est encore fermé : ____
5. Refais les étapes 1 à 4 au niveau 2 : ____
6. Refais les étapes 1 à 4 au niveau 3 : ____

**Envoie :** tes notes et `probe-log.txt`.

### A3. Actions possibles aux premiers niveaux — fait

**Résultat :** le visage arrosé marche aux niveaux 1, 2 et 3. Alexander s'assoit au niveau 3.

Charge chaque niveau avec F1, puis fais entrer le dragon.

| Action | Niveau 1 | Niveau 2 | Niveau 3 |
|---|---|---|---|
| Arroser le visage : le dragon crache ou s'ébroue | oui | oui | oui |
| Main sur le dessus des fesses : Alexander s'assoit | non prévu | non prévu | oui |

**Envoie :** le tableau et `probe-log.txt`.

### A4. Positions au niveau 10 — fait

**Résultat :** Ryan accepte les 7 positions. Le cœur marche aussi.

1. Appuie sur F1. Charge le niveau 10.
2. Essaie les 7 positions de Ryan.
3. Frotte le visage 3 secondes. Note si le cœur arrive : ____
4. Note les positions refusées : ____

**Envoie :** tes notes et `probe-log.txt`.

### A5. Caisses dans d'autres niveaux

1. Appuie sur F1. Choisis le niveau 1.
2. Coche `DeliveredMountFrame`. Laisse `HasMountFrame` décoché.
3. Coche « Censure ». Appuie sur « Charger ».
4. Ouvre les 2 caisses avec le pied-de-biche.
5. Refais les étapes 1 à 4 au niveau 10.
6. Note le résultat. Niveau 1 : ____ Niveau 10 : ____

**Envoie :** tes notes, `probe-log.txt`, et une capture si une caisse manque.

### A6. Niveaux 10 à 15 sans le niveau 8

1. Appuie sur F1. Choisis le niveau 10 et la route Ryan.
2. Appuie sur « Sans niveau 8 (censure) ». Coche « Censure ».
3. Appuie sur « Charger ». Finis le niveau. F10 nettoie le dragon.
4. Refais les étapes 1 à 3 pour les niveaux 11, 12, 13, 14 et 15.
5. Note chaque blocage : ____

**Envoie :** tes notes et `probe-log.txt`.

### A7. Souris après le menu F1

1. Ouvre un choix de dialogue.
2. Appuie sur F1 deux fois.
3. Note si la souris marche sur les choix : ____

**Envoie :** ta note.

### A8. Seconde prise, plus tard

Ce test n'est pas nécessaire maintenant. L'APWorld a 3 checks, valables sur n'importe quelle prise.
Quand tu trouves la seconde prise : clique dessus avec la main, appuie sur F9, puis envoie `probe-log.txt` et une capture.

---

## B. Tests Archipelago, maintenant

Ces tests ne demandent pas le jeu. Le client du jeu n'existe pas encore. Avant chaque livraison, Claude lance aussi les tests automatiques et beaucoup de générations.

### B1. Installation

1. Installe Archipelago 0.6.8.
2. Fais un double-clic sur `dragnwash.apworld`.
3. Redémarre l'Archipelago Launcher.
4. Clique sur « Generate Template Options ».
5. Ouvre le dossier `Players/Templates`. Cherche le modèle « Drag'n Wash ».
6. Lis le modèle. Note chaque option absente ou peu claire : ____

**Envoie :** le modèle YAML et tes notes. En cas d'erreur, envoie le dernier fichier du dossier `logs`.

### B2. Génération par défaut

1. Copie le modèle dans le dossier `Players`. Mets ton nom de joueur, sans espace.
2. Clique sur « Generate ».
3. Ouvre le `.zip` du dossier `output`.
4. Lis le fichier `Spoiler`. Vérifie les noms des items et des checks.
5. Vérifie la ligne « Location Count ». Le nombre attendu est 218.

**Envoie :** le fichier `Spoiler`. En cas d'erreur, envoie le dernier fichier du dossier `logs`.

### B3. Générations avec d'autres options

Fais une génération par ligne. Change seulement les options de la ligne.

| N° | Options | À vérifier dans le `Spoiler` | Résultat |
|---|---|---|---|
| 1 | `starting_dragon: conrad` | Conrad 1 est ouvert au départ | ____ |
| 2 | `adult_content: false` | Aucun check Conrad 3. Aucun check adulte. Les 2 caisses existent | ____ |
| 3 | `adult_content: true`, `censored_names: true` | Noms neutres : Stand, Progressive Trust, Bonus | ____ |
| 4 | `adult_content: true`, `censored_names: false` | Noms non censurés | ____ |
| 5 | `level_unlock: individual` | Items « Level Unlock: ... » | ____ |
| 6 | Toutes les options sur `per_dragon`, `split` et `individual` | La génération réussit | ____ |
| 7 | `clean_checks: global`, `clean_percent_step: 100`, `dialogue_checks: simple` | La génération réussit avec le minimum de checks | ____ |
| 8 | `start_with_nothing: true`, 10 essais | Nombre d'échecs sur 10. Attendu : 0 | ____ |
| 9 | `trap_percentage: 100` | Le remplissage devient des pièges | ____ |
| 10 | Chaque `goal`, un par un | La génération réussit | ____ |

**Envoie :** le tableau. Pour chaque échec, envoie le YAML et le dernier fichier du dossier `logs`.

### B4. Limite du `host.yaml`

1. Mets `clean_checks: global` et `clean_percent_step: 1`.
2. Lance une génération. Cherche l'avertissement dans la fenêtre ou dans le log.
3. Vérifie que les checks avancent de 5 % en 5 %.
4. Ouvre `host.yaml`. Mets `minimum_clean_percent_step: 1`.
5. Lance une autre génération. Vérifie que les checks avancent de 1 % en 1 %.
6. Remets la valeur 5.

**Envoie :** le texte de l'avertissement et tes notes.

### B5. Serveur, sans le jeu

1. Clique sur « Host ». Ouvre le `.zip` de B2.
2. Ouvre « Text Client ». Connecte-toi à `localhost:38281` avec ton nom de joueur.
3. Écris `!missing` dans le client. Vérifie la liste des checks.
4. Écris `/send_location TonNom Ryan 1 - Started` dans la fenêtre du serveur.
5. Vérifie que le check disparaît de `!missing`, et qu'un item part.
6. Écris `/send TonNom Bucket Refill` dans la fenêtre du serveur.
7. Vérifie que le client affiche l'item.
8. Écris `!hint Crowbar` dans le client. Vérifie la réponse.

**Envoie :** une capture du client et une capture du serveur.

Limite : ce test ne valide pas la victoire. Le mod client doit l'envoyer (partie C).

### B6. Partie à plusieurs

1. Mets 2 YAML Drag'n Wash et 1 YAML d'un autre jeu dans `Players`.
2. Donne un nom différent à chaque joueur.
3. Lance une génération.
4. Vérifie que les items sont mélangés entre les 3 joueurs.

**Envoie :** le fichier `Spoiler`, ou le log en cas d'erreur.

---

## C. Tests en jeu avec Archipelago, après la livraison du mod client

Les étapes détaillées viendront avec le mod. Voici la liste.

| N° | Test |
|---|---|
| C1 | Le mod se connecte au serveur avec le `Newtonsoft.Json` du jeu |
| C2 | Le menu Archipelago lance chaque case de niveau, avec la bonne route |
| C3 | Chaque type de check part une seule fois |
| C4 | Chaque item bloque puis débloque son outil, sa zone ou son niveau |
| C5 | La fin d'un niveau ramène au menu. La scène d'une romance passe avant |
| C6 | Avec `adult_content: false`, les scènes sont passées et la fin compte |
| C7 | Chaque goal donne la victoire |
| C8 | Les 2 caisses arrivent une par une, avec leurs items |
| C9 | La plume arrive avec son item, dans n'importe quel niveau |
| C10 | Une coupure de connexion ne perd aucun check |
| C11 | La partie reprend après un redémarrage. La vraie sauvegarde ne change pas |
| C12 | Les pièges et le DeathLink marchent |
| C13 | Une run complète va du premier check au goal |
