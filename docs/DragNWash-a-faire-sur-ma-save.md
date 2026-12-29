# Drag'n Wash : tests à faire sur ma sauvegarde

Mise à jour : 18 décembre 2026
Sauvegarde actuelle : **histoire terminée** (générique passé)
Mod de test à utiliser : **DnW AP Probe 0.1.18**

## Règles

1. Garde DnW AP Probe actif. Le log s'écrit tout seul.
2. Finis chaque niveau avant de quitter. Un niveau quitté recommence à 0.
3. Envoie `probe-log.txt` tous les 1 ou 2 niveaux.
4. Écris tes réponses sur les lignes `____`.

## Histoire terminée sur cette sauvegarde

Route jouée : Ryan + Conrad, puis romance avec Alexander. Le générique est passé.

Les tests suivants demandent une **nouvelle partie** (ou une autre sauvegarde). Garde une copie de la sauvegarde actuelle avant de commencer.

## Tests d'écriture (sonde 0.2.12)

Avant : installe la sonde 0.2.12 et fais une copie de ta sauvegarde. Tu peux lancer une nouvelle partie et utiliser F11 (2 fois) pour aller au niveau 8.
La ligne « Tests : » du panneau montre l'état de chaque test.

### A. Outils bloqués (F6, test 4)
- [x] Chaque outil se bloque et se cache. Les caisses du niveau 8 aussi. La poubelle est bloquée.
- [x] 0.2.7 : la poubelle, le bouton rouge, les gouttes du robinet et la plume de phénix sont cachés. **Test A terminé.**

### B. Seau vide (F7, test 5)
- [x] Le seau est vide à l'écran.
- [x] L'éponge trempée dans le seau vide ne mousse pas.
- [x] Le robinet remplit le seau.

### C. Zone bloquée pour l'éponge (F4, test 3)
- [x] 0.2.4 : tête, corps, queue, pattes et intime bien bloqués. Le log ne montre aucune goutte qui passe sur la queue.
- [ ] Si tu revois de la mousse sur une zone bloquée, appuie sur F9 et dis-le-moi.

### D. Cacher les parties intimes (F2, test 9)
- [x] Les parties intimes disparaissent, sans trou. Il reste l'anus (une texture, pas un os).
- [x] Un 2e appui remet tout.

### E. Fin de niveau et retour au menu (F5, test 2)
- [x] Retour au menu après la sortie du dragon.
- [x] Le jeu n'enregistre pas le niveau fini (normal : la sauvegarde se fait au passage au niveau suivant, que F5 bloque).

### Check de la prise électrique
- [x] Éponge sèche, éponge mouillée et main nue : étincelles et fumée.

### F. Sauter le contenu adulte (F3, test 8) — sonde 0.2.5
- [x] 0.2.4, niveau 8 : rien n'est sauté (normal : F3 ne sautait que les scènes après les niveaux).
- [x] Le niveau 8 demande le chevalet **et** la finition pour finir.

**Nouveau : le menu des niveaux (F1).** Il remplace F11 et les réglages. Il marche pendant un niveau.

**G. Test du menu**
- [x] 0.2.6 : le menu marche (niveaux 2, 3 et 8 chargés).
- [x] 0.2.6, niveau 8 : **bug**. Conrad n'arrive pas. Cause : le drapeau `PlacedMount` (chevalet posé) restait vrai depuis ton ancienne partie.
- [x] 0.2.7 : niveau 8 corrigé (`PlacedMount` remis à faux, caisses ouvertes, chevalet montable).
- [x] 0.2.7, niveau 1 : **échec**. Le jeu recharge le niveau de la sauvegarde (7).
- [x] 0.2.9, niveau 1 : **échec**. Le niveau 1 démarre, mais aucun dragon n'arrive.
- [x] 0.2.10 : niveau 1 corrigé. Le dragon arrive.
- [x] 0.2.9 : un clic sur le menu ne prend plus d'objet derrière (log : aucune interaction quand le menu est ouvert).
- [ ] 0.2.8 : ouvre puis ferme le menu. La souris revient sur les choix de dialogue et sur le menu du jeu ? ...

### Nouveau check proposé : ranger la plume de phénix
- [x] Plume prise dans `PhoenixFeatureSocket`, rangée dans `PhoenixFeatureSocket (1)` (le tiroir). Le jeu met `HasPhoenixFeather` à vrai.
- [x] La plume est dans la poubelle aux niveaux 8 et 9 quand `HasPhoenixFeather` est faux.
- [x] La plume apparaît dans la poubelle **après la 1re botte jetée** (niveau 6, drapeau `DiscardedShoe`).
- [x] Idée : la plume devient un item AP. Test au niveau 3 avec `DiscardedShoe` : la plume est dans la poubelle. Confirmé.
- [x] Niveau 6 avec `DiscardedShoe` déjà vrai : aucun problème. Les bottes marchent.

**F1. Niveau 8 : dialogues adultes (F3)** : annulé. Décision : sans contenu adulte, le mod retire le niveau 8 entier.

**F1 bis. Censure : cacher le support et la gaine**
- [x] 0.2.11 : même avec les drapeaux du niveau 8 à faux, le support et la gaine sont dans le niveau 9. Décision : le mod les cache.
1. Menu F1 : niveau 9, une route, « Sans niveau 8 (censure) ».
2. Coche la case « Censure ».
3. « Charger ».
- [x] Le support et la gaine sont invisibles : oui.
- [x] Pas de collision : oui.
- [x] Les caisses : **non**, elles ne sont pas là. Normal : le jeu livre les caisses seulement au niveau 8. Le log ne montre aucun objet caché : sur une nouvelle partie, le support et la gaine ne sont pas là du tout.
- [x] Le niveau 9 se finit sans blocage : oui.

**F1 ter. Faire apparaître les caisses hors du niveau 8**
1. Menu F1 : niveau 9, une route, « Sans niveau 8 (censure) ».
2. Coche seulement `DeliveredMountFrame` (laisse `HasMountFrame` décoché).
3. Coche « Censure », puis « Charger ».
- [x] Les 2 caisses sont là, elles s'ouvrent, et le contenu reste caché : oui.
- [x] Aucune collision avec les objets cachés. Censure du support et de la gaine : terminée.

**F2. Niveau 14 : scène de Conrad (F3)** : annulé. Dans le mod final, le choix du niveau se fera par le menu principal. Ce test ne sert donc pas.

À la fin : envoie probe-log.txt.

## Route Conrad : à faire niveau par niveau

Sonde : **0.1.18** (à mettre avant de reprendre au niveau 9). Copie ta sauvegarde avant de commencer.
Rappel des touches : **F9** = copie dans le log, **F10** = nettoyage instantané, **F11 deux fois** = saut au niveau 8.

À chaque niveau avec lavage : **F9 d'abord** (saleté de départ), puis les tests, puis **F10**.

Test « positions » : essaie chaque position du dragon. Note celles qu'il refuse.
- Ryan : tête baissée, queue levée, sur le dos, 4 pattes levées une par une.
- Conrad : queue levée, sur le dos, 4 pattes (pas de tête baissée).
- Alexander : tête baissée, queue levée, assis, 4 pattes (pas de dos).

### Niveau 1 (Ryan 1)
- [x] F11 deux fois. Le vrai niveau 8 se charge (changement de jour, Conrad, caisses).

### Niveau 8 (Conrad 3)
- [x] Ouvre les 2 caisses, assemble le support, place-le, puis laisse entrer Conrad.
- [x] Support, puis finition à la main.
- [x] **Choix 1 : romance Conrad.** Choix du **bas** (`suggested_ryan_to_conrad` = faux).

### Niveau 9 (Alexander 3)
- [x] F9.
- [x] **Visage arrosé :** confirmé, réaction `ShakeWater` (« Got sprayed in face for a while »).
- [x] Positions : toutes acceptées. Support refusé (`alexander_mount_no`).
- [x] F10, puis fin du niveau.
- [x] Lecture des dialogues : marche (noms des nœuds lus).

### Niveau 10 (Ryan 4, pique-nique)
- [x] Panier, puis les 4 aliments (ordre joué : jambon, raisin, pastèque, œuf).
- [x] **Choix 2 : romance Conrad.** Choix du **bas**, dans le dialogue après le 3e aliment (`conrad_romanced` = vrai).

### Niveau 11 (Conrad 4)
- [x] F9 (saleté identique à la route Ryan).
- [x] Positions : tout accepté sauf assis et tête baissée.
- [x] **Visage arrosé :** `Sputter`, et `ShakeWater` quand le jet dure.
- [x] Support et finition : les deux possibles.
- [x] F10, puis fin. Pas de scène après le niveau. Salutation d'amitié vue.

### Niveau 12 (Alexander 4)
- [x] F9 (saleté identique à la route Ryan).
- [x] Positions : tout accepté, support et finition compris.
- [x] F10, puis fin.

### Niveau 13 (Ryan 5)
- [x] F9 (saleté identique aux autres routes).
- [x] Positions : tout accepté.
- [x] Visage arrosé : `Sputter` et `ShakeWater`.
- [x] F10, puis fin. Pas de scène après le niveau.

### Niveau 14 (Conrad 5)
- [x] F9 (saleté identique à la route Ryan, pas de saleté intime).
- [x] Positions : tout accepté.
- [x] Support, puis finition.
- [x] F10, puis fin. **Scène de Conrad vue** (`SexScene3`).

### Niveau 15 (Alexander 5)
- [x] F9 (saleté identique aux autres routes).
- [x] Positions : tout accepté.
- [x] F10, puis fin. Pas de choix de romance. Générique direct.

**Route Conrad terminée.**

## Mod Sandbox : à faire


## Routes

- [x] Ryan + Conrad, puis romance Alexander (première partie)
- [x] Route Ryan seule (une session, avec F10 et F11)
- [x] Route Conrad seule
- [ ] Sur chaque route : lave chaque dragon en entier, et va au bout du support ou d'une finition spéciale s'ils arrivent.

## À regarder sur tous les niveaux

- [ ] **Nouvelle position :** une position jamais vue ? Niveau : ____
- [ ] **Scène exclusive :** une scène spéciale entre deux niveaux ? Niveau : ____

## Déjà fait

| Date | Niveau | Résultat |
|---|---|---|
| 18 déc. | 4, Ryan 2 | Barre PROPRE lue, 7 positions de Ryan, états du dragon, noms des objets |
| 18 déc. | 5, Conrad 2 | 5 blessures, seau et éponge mesurés, positions de Conrad, zones |
| 18 déc. | 6, Alexander 2 | 2 bottes, poubelle, positions d'Alexander (dont assis), toucher de toutes les parties |
| 18 déc. | 7, Ryan 3 | Gauche et droite des pattes réglés, quitter remet le niveau à 0 |
| 18 déc. | Route Ryan (8 à 15) | Choix : haut au 8, bas au 10. Scène `SexScene1` après le 13. Saleté des niveaux 13 et 15 identique à la route Ryan + Conrad, niveau 14 différente. F11 0.1.15 : dragon du niveau 1 gardé (corrigé en 0.1.16) |
| 18 déc. | Mod Sandbox (13, 9, 14) | Gauche/droite confirmé sur les 3 dragons, main et eau : l'os latéral le plus proche donne le bon côté |
| 18 déc. | 15, Alexander 5 | Liste des 15 niveaux lue : les routes passent par les drapeaux, pas par d'autres niveaux. 8 zones sales, parties intimes comprises. Support utilisé (pas obligatoire). Romance Alexander, scène `SexScene2`, puis générique. Côté du recul (`bl`/`br`) trouvé comme signal gauche/droite |
| 18 déc. | 14, Conrad 5 | Niveau propre à la route. Dialogue unique, choix sans conséquence. Parties intimes sales. Support utilisé (pas obligatoire), finition à la main. Mesure du côté 0.1.10 inutilisable |
| 18 déc. | 13, Ryan 5 | Pistolet à eau remplit le seau sans robinet. Champ du seau trouvé. Éponge sèche au départ. Main sur le sexe et sur les testicules probables (`c_tail_00/01 .l/.r`). Eau sur le sexe. Cœur |
| 18 déc. | 12, Alexander 4 | Main et eau : sexe, testicule gauche, testicule droit détectés. Assis obtenu (dessus des fesses). Support, érection et finition possibles |
| 18 déc. | 11, Conrad 4 | Eau sur testicules et sexe détectée par os. Réaction « Got sprayed in the balls ». Salutation d'amitié à l'ouverture du portail. Scène exclusive Ryan + Conrad à la fin |
| 18 déc. | 10, Ryan 4 | Pique-nique : panier + 4 aliments, ordre libre. Pas de lavage. Finition de Ryan possible. Cœur confirmé sur Ryan. Route choisie : Ryan + Conrad |
| 18 déc. | 9, Alexander 3 | Lavé en entier. Cœur trouvé (bark « rubbed! », effet `HeartBurst`). Pattes : le bon côté se lève. L'eau ne lève pas les pattes. Assis non obtenu : il lève la queue |
| 18 déc. | 8, Conrad 3 | 2 caisses (support, gaine), assemblage avant l'arrivée de Conrad, pas de lavage, support et main obligatoires. 3 cœurs : aucun bark à part, sans doute un effet visuel |

## Ne se teste pas sur cette sauvegarde

Ces tests demandent un mod qui change le jeu. Ils se feront plus tard, sur une copie de la sauvegarde :

- sauvegarder et recharger la saleté ;
- lancer un niveau dans le désordre ;
- réduire les parties intimes sous 0.4 ;
- faire apparaître le support ou les caisses dans un autre niveau.
