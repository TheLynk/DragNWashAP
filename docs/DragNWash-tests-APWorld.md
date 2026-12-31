# Drag'n Wash : tests pour l'APWorld

Mise à jour : 31 décembre 2026

| Partie | Quand | Outil |
|---|---|---|
| A. Tests en jeu | Maintenant | DnW AP Probe 0.2.12 |
| B. Tests Archipelago | Maintenant | Archipelago 0.6.8, APWorld 0.1.4 |
| C. Tests en jeu avec Archipelago | Maintenant | Mod client 0.1.32, APWorld 0.1.4 à 0.1.17 |

Règles :

1. Copie ta sauvegarde avant de commencer.
2. La sonde efface `probe-log.txt` à chaque lancement du jeu. Elle garde seulement le log d'avant (`probe-log-previous.txt`).
3. Envoie donc le log avant de relancer le jeu.
4. Ne mets pas les logs dans le dépôt.

---

## A. Tests en jeu, maintenant

A1 à A8 sont faits (29 décembre 2026).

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

### A5. Caisses dans d'autres niveaux — fait

**Résultat :** les 2 caisses arrivent et s'ouvrent aux niveaux 1 et 10. Après un changement de niveau avec F1, les caisses cassées restent visibles, car F1 ne recharge pas la scène. Avec une nouvelle partie, elles sont fermées.

1. Appuie sur F1. Choisis le niveau 1.
2. Coche `DeliveredMountFrame`. Laisse `HasMountFrame` décoché.
3. Coche « Censure ». Appuie sur « Charger ».
4. Ouvre les 2 caisses avec le pied-de-biche.
5. Refais les étapes 1 à 4 au niveau 10.
6. Note le résultat. Niveau 1 : ____ Niveau 10 : ____

**Envoie :** tes notes, `probe-log.txt`, et une capture si une caisse manque.

### A5 bis. Drapeau qui cache les caisses — fait

**Résultat :** les morceaux des caisses ouvertes disparaissent au niveau 11, sans rechargement de la scène. Le drapeau est probablement `HasMountFrame`. Le menu F1 a changé 3 autres drapeaux en même temps, donc ce n'est pas prouvé.

1. Lance une partie. Appuie sur F1. Choisis le niveau 10.
2. Coche `DeliveredMountFrame`. Décoche `HasMountFrame`. Appuie sur « Charger ».
3. Ouvre les 2 caisses.
4. Appuie sur F1. Choisis le niveau 11.
5. Coche `DeliveredMountFrame` et `HasMountFrame`. Appuie sur « Charger ».
6. Note si les caisses cassées sont encore visibles : non

**Envoie :** ta note et `probe-log.txt`.

### A6. Niveaux 10 à 15 sans le niveau 8 — fait

**Résultat :** aucun blocage aux niveaux 10 à 15, route Ryan. Le générique arrive.

- Niveau 10 : aucun lavage (pique-nique).
- Niveau 12 : Alexander demande le support dans le dialogue du milieu. Ce n'est pas obligatoire. Ce dialogue est à censurer avec `adult_content: false`.
- Après le niveau 13 : la scène est passée automatiquement.

1. Appuie sur F1. Choisis le niveau 10 et la route Ryan.
2. Appuie sur « Sans niveau 8 (censure) ». Coche « Censure ».
3. Appuie sur « Charger ». Finis le niveau. F10 nettoie le dragon.
4. Refais les étapes 1 à 3 pour les niveaux 11, 12, 13, 14 et 15.
5. Note chaque blocage : aucun

**Envoie :** tes notes et `probe-log.txt`.

### A7. Souris après le menu F1 — fait

**Résultat :** la souris marche sur les choix de dialogue.

1. Ouvre un choix de dialogue.
2. Appuie sur F1 deux fois.
3. Note si la souris marche sur les choix : ____

**Envoie :** ta note.

### A8. Prises électriques — fait

**Résultat :** il y a 3 prises. Le log donne un nom différent à chacune.

| Prise | Place | Objet |
|---|---|---|
| 1 | Dans le coin de la pièce | `light_spark_1` |
| 2 | À côté du bouton du portail | `light_spark_2` |
| 3 | Derrière le rangement du support | `light_spark_3` |

L'APWorld a maintenant 9 checks : 3 prises, avec la main, l'éponge sèche et l'éponge mouillée.

---

## B. Tests Archipelago, maintenant

B1 à B6 sont faits (29 décembre 2026). Suite : la partie C, avec le mod client.

Ces tests ne demandent pas le jeu. Le client du jeu n'existe pas encore. Avant chaque livraison, Claude lance aussi les tests automatiques et beaucoup de générations.

### B1. Installation — fait

**Résultat :** le modèle YAML est complet. Il demande bien l'APWorld 0.1.4.

1. Installe Archipelago 0.6.8.
2. Fais un double-clic sur `dragnwash.apworld`.
3. Redémarre l'Archipelago Launcher.
4. Clique sur « Generate Template Options ».
5. Ouvre le dossier `Players/Templates`. Cherche le modèle « Drag'n Wash ».
6. Lis le modèle. Note chaque option absente ou peu claire : ____

**Envoie :** le modèle YAML et tes notes. En cas d'erreur, envoie le dernier fichier du dossier `logs`.

### B2. Génération par défaut — fait

**Résultat :** la génération réussit. Il y a 224 checks. Tous les noms sont corrects. Le remplissage compte 181 « Bucket Refill ».

1. Copie le modèle dans le dossier `Players`. Mets ton nom de joueur, sans espace.
2. Clique sur « Generate ».
3. Ouvre le `.zip` du dossier `output`.
4. Lis le fichier `Spoiler`. Vérifie les noms des items et des checks.
5. Vérifie la ligne « Location Count ». Le nombre attendu est 227 avec l'APWorld 0.1.12 ou 0.1.13 et `wound_checks: split` (220 avec la 0.1.11, 221 avec la 0.1.10, 222 avec la 0.1.9, 224 avant).

**Envoie :** le fichier `Spoiler`. En cas d'erreur, envoie le dernier fichier du dossier `logs`.

### B3. Générations avec d'autres options — fait par Claude

Claude a lancé ces générations avec le fichier `.apworld` 0.1.4 et Archipelago 0.6.8.

Fais une génération par ligne. Change seulement les options de la ligne.

| N° | Options | À vérifier dans le `Spoiler` | Résultat |
|---|---|---|---|
| 1 | `starting_dragon: conrad` | Conrad 1 est ouvert au départ | Réussi |
| 2 | `adult_content: false` | Aucun check Conrad 3. Aucun check adulte. Les 2 caisses existent | Réussi |
| 3 | `adult_content: true`, `censored_names: true` | Noms neutres : Stand, Progressive Trust, Bonus | Réussi, 265 checks |
| 4 | `adult_content: true`, `censored_names: false` | Noms non censurés | Réussi, 265 checks |
| 5 | `level_unlock: individual` | Items « Level Unlock: ... » | Réussi |
| 6 | Toutes les options sur `per_dragon`, `split` et `individual` | La génération réussit | Réussi, 329 checks |
| 7 | `clean_checks: global`, `clean_percent_step: 100`, `dialogue_checks: simple` | La génération réussit avec le minimum de checks | Réussi, 147 checks |
| 8 | `start_with_nothing: true`, 10 essais | Nombre d'échecs sur 10. Attendu : 0 | 0 échec |
| 9 | `trap_percentage: 100` | Le remplissage devient des pièges | Réussi, aucun « Bucket Refill » |
| 10 | Chaque `goal`, un par un | La génération réussit | Réussi, 4 sur 4 |

**Envoie :** le tableau. Pour chaque échec, envoie le YAML et le dernier fichier du dossier `logs`.

### B4. Limite du `host.yaml` — fait

**Résultat :** avec `clean_percent_step: 1`, la limite par défaut donne des checks de 5 % en 5 % (567 checks). Avec `minimum_clean_percent_step: 1`, les checks avancent de 1 % en 1 % (2167 checks).

1. Mets `clean_checks: global` et `clean_percent_step: 1`.
2. Lance une génération. Cherche l'avertissement dans la fenêtre ou dans le log.
3. Vérifie que les checks avancent de 5 % en 5 %.
4. Ouvre `host.yaml`. Mets `minimum_clean_percent_step: 1`.
5. Lance une autre génération. Vérifie que les checks avancent de 1 % en 1 %.
6. Remets la valeur 5.

**Envoie :** le texte de l'avertissement et tes notes.

### B5. Serveur, sans le jeu — fait

**Résultat :** le client se connecte. `!missing` donne 224 checks, puis 223 après l'envoi de « Ryan 1 - Started ». Les items arrivent. `!hint` a refusé, car un indice coûte 11 points et le joueur en a 1. C'est normal.

1. Clique sur « Host ». Ouvre le `.zip` de B2.
2. Ouvre « Text Client ». Connecte-toi à `localhost:38281` avec ton nom de joueur.
3. Écris `!missing` dans le client. Vérifie la liste des checks.
4. Écris `/send_location TonNom Ryan 1 - Started` dans la fenêtre du serveur.
5. Vérifie que le check disparaît de `!missing`, et qu'un item part.
6. Écris `/send TonNom Bucket Refill` dans la fenêtre du serveur.
7. Vérifie que le client affiche l'item.
8. Écris `/hint TonNom Crowbar` dans la fenêtre du serveur. Cette commande ne coûte pas de points. Vérifie la réponse.

**Envoie :** une capture du client et une capture du serveur.

Limite : ce test ne valide pas la victoire. Le mod client doit l'envoyer (partie C).

### B6. Partie à plusieurs — fait

**Résultat :** la génération réussit avec 2 joueurs Drag'n Wash et 1 joueur Luigi's Mansion (1338 checks). Les items sont mélangés entre les 3 joueurs.

1. Mets 2 YAML Drag'n Wash et 1 YAML d'un autre jeu dans `Players`.
2. Donne un nom différent à chaque joueur.
3. Lance une génération.
4. Vérifie que les items sont mélangés entre les 3 joueurs.

**Envoie :** le fichier `Spoiler`, ou le log en cas d'erreur.

---

## C. Tests en jeu avec Archipelago

Fais C1 à C3 d'abord. Les autres tests ont besoin de ces trois résultats.

Règles :

1. Désactive le mod de test « DnW AP Probe ».
2. Le mod garde seulement 2 logs : `archipelago-log.txt` et `archipelago-log-previous.txt`. Ils sont dans le dossier du mod.
3. Envoie `archipelago-log.txt` après chaque test, avant de relancer le jeu.
4. Pour recevoir un item, écris dans la fenêtre du serveur : `/send <ton nom> <item>`. Exemple : `/send TheLynkDNW Sponge`.

### C1. Connexion

1. Lance le serveur avec une génération Drag'n Wash.
2. Lance le jeu. Clique sur « Archipelago » dans le menu principal.
3. Écris le serveur (`localhost:38281`) et ton nom. Clique sur « Connexion ».
4. Vérifie que le menu des niveaux apparaît.

**Envoie :** une capture du menu des niveaux, et `archipelago-log.txt`.

**Résultat (mod 0.1.0, log) :** la connexion marche. Le `Newtonsoft.Json` du jeu convient. 224 checks lus.

### C2. Lancer un niveau

1. Clique sur la case de ton dragon de départ, puis sur « Jouer ».
2. Vérifie que le dragon arrive, et que tu peux bouger et regarder autour de toi.
3. Regarde en bas à gauche : les messages de la run. Regarde en haut à droite : le nombre de checks restants.
4. Appuie sur F1. Écris `!missing`. Clique sur « Envoyer », puis sur « Reprendre ».
5. Vérifie que la souris contrôle encore la caméra.

**Envoie :** une capture du niveau, une capture de la fenêtre F1, et `archipelago-log.txt`.

**Résultat (mod 0.1.0, log) :** le niveau 1 démarre. Le retour au menu et la relance du niveau marchent. Les checks lancé, introduction, portail, musique, positions, toucher, cœur, visage arrosé et plume partent. À confirmer par le joueur : l'affichage et la caméra.

### C3. Finir un niveau

1. Reste dans ce niveau. Reçois les items qui manquent avec `/send`.
2. Lave le dragon jusqu'à la fin. Appuie sur le bouton du portail.
3. Vérifie que tu reviens au menu Archipelago, et que le niveau suivant ne commence pas.
4. Compare le nombre de checks du menu avec le serveur.

**Envoie :** les checks qui manquent ou qui partent au mauvais moment, et `archipelago-log.txt`.

### Tests suivants

| N° | Test | À noter |
|---|---|---|
| C4 | Chaque item bloque puis débloque son outil, sa zone ou son niveau | Les objets visibles sans item, ou bloqués avec l'item |
| C5 | Chaque route se lance. La scène d'une romance passe, puis le menu revient | La route, et la scène vue |
| C6 | Avec `adult_content: false`, les scènes sont passées et la fin compte | Tout contenu adulte visible |
| C7 | Chaque goal donne la victoire. **Réussi pour le nombre de niveaux** (mod 0.1.3, 10 niveaux). Reste : les autres goals | Le message du serveur |
| C8 | Les 2 caisses arrivent une par une, avec leurs items. Le pied-de-biche les ouvre | Le niveau, et le check reçu |
| C9 | La plume arrive avec son item, dans n'importe quel niveau | Le niveau |
| C10 | Ferme le serveur pendant un niveau. Fais un check. Relance le serveur | Le check arrive-t-il ? |
| C11 | Ferme le jeu, puis relance-le. Ta vraie sauvegarde ne change pas | Le niveau de ta vraie sauvegarde, avant et après |
| C12 | Pièges (mod 0.1.23) : météo **réussie**. Téléportation, éternuement et musique accélérée : **défaut**, voir C56. Reste : éponge cachée, dragon têtu, améliorations et DeathLink | L'effet vu, ou « aucun effet » |
| C13 | Une run complète va du premier check au goal. **Réussi** : 3 runs de 10 niveaux, avec les mods 0.1.3, 0.1.6, puis 0.1.14 à 0.1.19 | Les blocages |
| C15 | « Bucket Refill » remplit le seau. **Réussi au début du niveau** (mod 0.1.2). Reste : pendant le lavage, quand le seau est à moitié vide | Le niveau de l'eau |
| C16 | Le ventre de chaque dragon donne son check de toucher. **Réussi** pour les 3 dragons (mod 0.1.6 pour Conrad) | Rien |
| C14 | Les 9 checks des prises partent, avec la main, l'éponge sèche et l'éponge mouillée. **Réussi avec le mod 0.1.1** : les 9 checks sont partis | La prise et l'outil |
| C17 | Conrad 1 (niveau 2) sans « Trash Can » : les branches restent sur le dragon. Avec l'item : la main les prend, et la poubelle les accepte | Une branche dans la main sans l'item, ou bloquée avec l'item |
| C18 | F1 pendant un niveau : la liste des checks restants, à gauche | Un nom faux, ou un check déjà fait dans la liste |
| C19 | Une zone donne son check quand il reste seulement de très petites taches (limite de 80 %) | La zone, et les taches qui restent |
| C20 | Les noms des checks et des items sont lisibles dans les messages en bas à gauche | Une couleur trop sombre |
| C21 | Niveau 6 : lance le niveau et fais entrer le dragon. Le log mesure la saleté de chaque zone au début du lavage. **Fait** pour les niveaux 5, 6 et 7 | Rien |
| C22 | Conrad avec `adult_content: false` : le bassin n'a plus de trou, debout, en marche et sur le dos. **Réussi** (mod 0.1.5) : plus aucun trou | Rien |
| C23 | Bouge la souris et appuie sur F1 en même temps : la caméra s'arrête. Elle marche encore après « Reprendre ». **Réussi** (mod 0.1.5) | Rien |
| C24 | Conrad 1 : jette 2 branches avant le début du lavage, puis les 4 autres. Les 6 checks partent. **Réussi** (mod 0.1.5) : les 6 checks sont partis | Rien |
| C25 | Niveau 12, dialogue du milieu, avec `adult_content: false` : Alexander parle de musique, pas du chevalet | Une phrase coupée ou bizarre |
| C26 | Conrad 1 avec `adult_content: false` : au milieu, Conrad parle de ses griffes. À la fin, il parle d'une serviette. Essaie aussi les autres réponses | Une phrase ou un choix du jeu qui reste. Envoie le log |
| C27 | Saleté du torse de Conrad. **Réussi** (mod 0.1.13) : Conrad 2 a 339 texels, Conrad 5 en a 0 ou 1 | Rien |
| C28 | **Réussi** pour Ryan 1 sans le ventre et Alexander 2 avec le ventre seul. Remplacé par C42 | Rien |
| C29 | Alexander 2 : enlève une botte et garde-la en main 3 secondes. Le check attend. Jette-la : le check part. Même test avec une branche de Conrad 1 | Un check qui part trop tôt, ou qui ne part pas |
| C30 | **Plus nécessaire** : la run est finie. Run créée avant l'APWorld 0.1.9. Alexander 2 sans « Zone : Ventre » : frotte la tête 2 secondes avec l'éponge mouillée, puis chaque patte arrière. « Tête : propre » et « Pattes : propre » partent | Le check qui manque |
| C31 | Finis le lavage d'un niveau sans une zone. **Réussi** (mod 0.1.14) avec Alexander 2, ventre seul : barre à 100,0 %, « Possibles maintenant : 2 » | Rien |
| C32 | Conrad 4 et Ryan 4 avec `adult_content: false` : Conrad parle de musique à l'entrée, pas du chevalet. Les choix du repas avec Ryan sont neutres | Une phrase ou un choix du jeu qui reste. Envoie le log |
| C33 | Connexion compressée. **Réussi** (mod 0.1.13) sur archipelago.gg : « Connection: compressed, TLS », sans avertissement | Rien |
| C34 | Run créée avec l'APWorld 0.1.9, mod 0.1.12, Alexander 1 avec « Zone : Ventre » : frotte le ventre 2 secondes avec l'éponge mouillée. « Alexander 1 - Ventre : propre » part | Le check qui manque. Envoie le log |
| C35 | Alexander 1 avec « Zone : Ventre » : lave la tache orange du flanc droit, entre la patte avant et la cuisse. « Ventre : propre » part | Le check qui manque. Envoie `dirt-data.txt` |
| C36 | Zones sans tache. **Fait** avec la mesure du mod 0.1.13. Résultat dans la section 6.3 du document | Rien |
| C37 | Ryan 2 avec le ventre et la queue seulement : « Dialogue du milieu » est jaune dès le début. Dans tous les niveaux, il devient jaune quand « BESOIN DE PARLER » apparaît | Un niveau où il reste gris. Envoie le log |
| C38 | Bouton « Mesurer la saleté ». **Réussi** (mod 0.1.13) : 20 niveaux sur 20, aucun check envoyé | Rien |
| C39 | Pendant un lavage, clique dans une autre fenêtre. Le jeu et la musique continuent | Une pause du jeu |
| C40 | Pourcentage dans la barre « PROPRE ». **Réussi** (mod 0.1.14) : 95,0 % puis 100,0 % | Rien |
| C41 | Conrad 5, route Ryan + Conrad, avec `adult_content: false` et « Zone : Tête » (mod 0.1.20 ou plus) : fais le dialogue du milieu, lave et rince tout ce que tu vois, puis attends 10 secondes. La barre arrive à 100 % | La barre bloquée avant 100 %. Envoie le log (ligne « Hidden dirt ») et `dirt-data.txt` |
| C42 | Règle de fin. **Réussi** : Ryan 2 sans la tête (83,4 %), Alexander 4 sans le ventre (80,8 %), Ryan 1 sans la tête, le ventre et la queue (82,1 %) | Rien |
| C43 | Conrad 1, « Toutes les branches jetées ». **Réussi** (mod 0.1.23) : le check part avec la sixième branche | Rien |
| C44 | Conrad 2, 5 blessures. **Réussi** (mod 0.1.23) : un check pour chaque bandage, puis « Toutes les blessures soignées » avec le cinquième | Rien |
| C45 | **Ouvert, pour la prochaine run** (le check est parti le 30 décembre, mais avec les pattes). Conrad 2 sans « Zone : Pattes » (mod 0.1.21 ou plus) : lave les hanches, au bord des cuisses arrière, puis la base de la queue. « Ventre : propre » part | Le check qui manque. Envoie le log et `dirt-data.txt` |
| C46 | Alexander 2, « Toutes les bottes jetées ». **Réussi** (mod 0.1.23) : le check part avec la deuxième botte | Rien |
| C47 | Conrad 1 : jette les 6 branches, puis lave doucement. Regarde la barre quand « BESOIN DE PARLER » apparaît | Envoie `dirt-data.txt` |
| C48 | Marque « FINI » dans le menu des niveaux. **Réussi** (mod 0.1.17 ou plus) : visible, ne cache pas le texte | Rien |
| C49 | Pourcentage de la barre après le dialogue de fin. Le log montre que la barre est cachée au bon moment (mod 0.1.23). Reste : confirmer à l'écran que le pourcentage disparaît aussi | Une capture, si le texte reste |
| C50 | Menu des niveaux, en haut à droite : « Checks faits » et « Checks possibles maintenant ». Le titre du panneau en bas à gauche est complet, sur 2 lignes | Une capture, si un texte est coupé ou si un nombre est faux |
| C51 | Menu F1 dans un niveau avec une route, par exemple Conrad 5 (mod 0.1.20) : le titre montre le nom complet du niveau | Une capture, si le titre est coupé |
| C52 | Débordement de l'éponge. **Réussi** (mods 0.1.23 et 0.1.31) : les zones verrouillées restent à 0 point propre, et la barre ne saute plus | Rien |
| C53 | Fin du lavage avec une zone verrouillée. **Réussi** (mod 0.1.23) dans 7 niveaux | Rien |
| C54 | Objectif par version. **Réussi** (mod 0.1.31) : objectif envoyé au 13e niveau fini. Les 3 versions de Ryan 5 sont marquées « FINI ». Reste : après un « collect » d'un autre joueur qui complète l'objectif, le chat affiche « has completed their goal » tout de suite | Un nombre faux |
| C55 | Gris plus foncé, mod 0.1.26. Lavage avec une zone verrouillée : cette zone est grise sur le dragon. Elle reprend sa couleur quand l'item arrive | Une capture et le log (ligne « Grey zones ») |
| C56 | Pièges. **Réussi** (mods 0.1.25 à 0.1.31) : 5 téléportations sur 5 et 6 changements de musique sur 6 | Rien |
| C57 | « Conrad - Sur le dos ». **Réussi** (mod 0.1.26 ou 0.1.27) | Rien |
| C58 | `mount_unlock: split`, niveaux 10 à 15. **Réussi** (mod 0.1.31) : sans la gaine, le chevalet n'est pas dans la station. Quand le dernier item arrive pendant le niveau, il apparaît et il s'utilise (Conrad 5 et Alexander 4) | Rien |
| C59 | Conrad 3. **Réussi** : une caisse avec l'item « Caisse », ouverte au pied-de-biche, avec son check (mod 0.1.28). Avec le chevalet et la gaine, le niveau se finit (mod 0.1.31) | Rien |
| C60 | Ryan 5 sans « Zone : Tête ». **Réussi** (mod 0.1.28) : barre à 82,4 %, puis le niveau se finit | Rien |
| C61 | Alexander 2, bottes jetées avant le lavage. **Réussi** : 1 botte avant et 1 pendant, les 3 checks partent (mod 0.1.30). Les 2 bottes avant : le mod compte 2 sur 2 dès le début du lavage (mod 0.1.31, checks déjà faits) | Rien |
| C62 | Alexander 5 (route Ryan + Conrad). **Réussi** (mod 0.1.31) : « Dialogue du milieu » et « Dialogue de fin » partent | Rien |
| C63 | APWorld 0.1.17, mod 0.1.32, avec les 3 options `per_level` : dans 2 niveaux différents, touche une partie, fais lever une patte, touche une prise et change la musique. Chaque check part dans chaque niveau. Dans Conrad 2, essaie aussi les positions, le cœur et le visage | Le log, surtout celui de Conrad 2 |
| C64 | Mod 0.1.32, pièges : aucun ne part dans les 3 premières secondes du lavage. La météo d'un piège reste jusqu'au prochain piège Météo ou la fin du niveau. Après un redémarrage, elle est normale | Le log, si un piège part trop tôt ou si la météo ne reste pas |
| C65 | Mod 0.1.32, run avec `adult_content: true` : dans le menu des niveaux, clique sur « Tester la scène 1 / 4 ». Va jusqu'au bout. Fais de même pour les 3 autres. F1 quitte une scène bloquée | Le log, dans tous les cas |
