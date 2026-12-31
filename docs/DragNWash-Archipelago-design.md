# Drag'n Wash Archipelago : document de conception

Version du document : 30 décembre 2026
Version du jeu testée : 2026.11.13
Version du DnW Mod Loader testée : 11/04/2026 (317a98f0)
Phase : APWorld 0.1.17 écrit (`APWorld/dragnwash`, Archipelago 0.6.8). Mod client 0.1.32 (`Plugin/DnWArchipelago`) : tests en jeu commencés.

Légende :

- **[Décidé]** : choix validé.
- **[Proposé]** : idée à valider.
- **[À tester]** : dépend du code du jeu.
- **[Décidé, à confirmer en jeu]** : valeur utilisée dans l'APWorld. Un test peut la corriger.

---

## 1. Résumé

- Le joueur lave des dragons. Chaque progrès envoie un check.
- Les niveaux, zones, éponges, outils et routes sont des items à recevoir.
- Un menu de sélection remplace l'ordre normal de l'histoire.
- Le contenu adulte est désactivé par défaut.

Le projet a deux parties :

1. Un mod pour le DnW Mod Loader, côté jeu.
2. Un `.apworld` en Python pour Archipelago.

---

## 2. Niveaux du jeu

Chaque dragon a 5 niveaux, donc 15 au total.

| Niveau | Dragon | Case du menu | Contenu | Lavage |
|---|---|---|---|---|
| 1 | Ryan | Ryan 1 | Boue | Oui |
| 2 | Conrad | Conrad 1 | 6 branches à jeter | Oui |
| 3 | Alexander | Alexander 1 | Taches noires | Oui |
| 4 | Ryan | Ryan 2 | Dessins et écritures | Oui |
| 5 | Conrad | Conrad 2 | Blessures à soigner | Oui |
| 6 | Alexander | Alexander 2 | Deux bottes à jeter, taches noires | Oui |
| 7 | Ryan | Ryan 3 | Visage et pattes avant | Oui |
| 8 | Conrad | Conrad 3 | Caisse à ouvrir, support à monter | **Non** |
| 9 | Alexander | Alexander 3 | Encre, questions | Oui |
| 10 | Ryan | Ryan 4 | Pique-nique | **Non** |
| 11 | Conrad | Conrad 4 | Baies | Oui |
| 12 | Alexander | Alexander 4 | Cou et visage | Oui |
| 13 | Ryan | Ryan 5 | Pâtisserie | Oui |
| 14 | Conrad | Conrad 5 | Dépend de la route (une version par route, voir 8.3) | Oui |
| 15 | Alexander | Alexander 5 | Taches de couleur | Oui |

Il y a 13 niveaux avec lavage : Ryan 4, Conrad 4, Alexander 5.

Le studio prépare une mise à jour de contenu. La liste des niveaux doit donc être facile à agrandir.

---

## 3. Options YAML

```yaml
Drag'n Wash:
  # Objectif
  goal: number_levels          # number_levels, any_romance, specific_romance, all_romances
  levels_required: 10          # 1 à 22 (21 au maximum si adult_content est false). Chaque version de route compte
  specific_route: ryan         # ryan, conrad, ryan_conrad, alexander

  # Départ
  starting_dragon: ryan        # ryan, conrad, alexander, ou random

  # Déblocages
  level_unlock: progressive    # progressive, individual
  zone_unlock: shared          # shared (items communs), per_dragon (items par dragon)
  paw_unlock: grouped          # grouped (1 item pour les 4 pattes), split (1 item par patte)
  sponge_unlock: single        # single (1 éponge), per_dragon (3 éponges)
  sponge_upgrades: shared      # shared, per_sponge (utile seulement avec per_dragon)
  start_with_nothing: false    # false = équipement de base au départ, true = aucun équipement (run difficile)

  # Checks de propreté
  clean_checks: zones          # global, zones, zones_percent
  clean_percent_step: 10       # 1 à 100, pour global et zones_percent (moins de 5 : accord de l'hôte, voir 3.1)

  # Checks de dialogue
  dialogue_checks: steps       # steps (42 checks), simple (15 checks)

  # Checks de position
  pose_checks: once            # once (7 checks), per_dragon (19 checks)

  # Checks qui comptent de nouveau dans chaque niveau
  reaction_checks: per_dragon  # per_dragon, per_level (toucher, positions, cœur, visage ; pose_checks est alors ignoré)
  outlet_checks: once          # once (9 checks), per_level (9 par niveau)
  music_checks: once           # once (1 check), per_level (1 par niveau)

  # Checks de tâches
  wound_checks: split          # split (1 check par blessure, 5 checks, et 1 pour toutes), single (seulement 1 pour toutes)
  picnic_items: false          # false = aliments dans le panier, true = 4 items à recevoir

  # Contenu adulte
  adult_content: false         # true, false
  adult_unlock: shared         # shared, per_dragon (ignoré si adult_content est false)
  mount_unlock: single         # single (1 item), split (support + gaine), ignoré si adult_content est false
  intimate_checks: unified     # unified (6 checks), individual (18 checks), ignoré si adult_content est false
  censored_names: true         # utile seulement si adult_content est true

  # Pièges et multijoueur
  trap_percentage: 0           # 0 à 100
  death_link: false            # réception seule
```

`adult_content: false` par défaut est **[Décidé]**. Les autres valeurs par défaut sont aussi **[Décidé]**.

### 3.1 Sécurité dans le `host.yaml` [Décidé]

Le joueur choisit librement son échelon dans son YAML. La personne qui génère la partie fixe la limite dans son `host.yaml`. L'idée vient de l'apworld de PowerWash Simulator, qui bloque par défaut les échelons sous 7 %.

```yaml
dragnwash_options:
  # Plus petit échelon de propreté accepté, en pourcentage.
  # Mets 1 pour tout accepter. Attention : un petit échelon crée beaucoup de checks.
  minimum_clean_percent_step: 5
```

| `clean_percent_step` du joueur | `host.yaml` par défaut (5) | `host.yaml` à 1 |
|---|---|---|
| 1 à 4 | Remonté à 5 | Accepté |
| 5 à 100 | Accepté | Accepté |

Règles :

1. La limite vaut pour `global` et `zones_percent`. Elle est ignorée avec `zones`.
2. Si l'échelon est trop petit, l'apworld le remonte à la limite et affiche un avertissement. La génération continue, comme dans la version PowerWash Simulator 2.
3. L'apworld envoie au jeu l'échelon corrigé, pas celui du YAML.
4. Seul le `host.yaml` de la personne qui génère compte. Celui des autres joueurs ne change rien.

Message proposé :

> Drag'n Wash (NomDuJoueur) : clean_percent_step vaut 1, mais l'hôte demande au moins 5. La valeur 5 est utilisée.

Code côté `.apworld` : voir `APWorld/dragnwash/world.py` (testé avec Archipelago 0.6.8). Première idée du code :

```python
import logging

import settings
from worlds.AutoWorld import World


class DragNWashSettings(settings.Group):
    class MinimumCleanPercentStep(int):
        """Smallest clean_percent_step players may use. Set to 1 to allow everything."""

    minimum_clean_percent_step: MinimumCleanPercentStep = MinimumCleanPercentStep(5)


class DragNWashWorld(World):
    game = "Drag'n Wash"
    settings_key = "dragnwash_options"
    settings: DragNWashSettings

    def generate_early(self) -> None:
        step = self.options.clean_percent_step.value
        minimum = max(1, min(100, int(self.settings.minimum_clean_percent_step)))
        if self.options.clean_checks != "zones" and step < minimum:
            logging.warning(
                f"Drag'n Wash ({self.player_name}): clean_percent_step is {step}, "
                f"but the host requires at least {minimum}. Using {minimum}."
            )
            self.options.clean_percent_step.value = minimum
```

---

## 4. Goals [Décidé]

| Goal | Condition |
|---|---|
| `number_levels` | Terminer `levels_required` niveaux |
| `any_romance` | Voir 1 fin de romance |
| `specific_romance` | Voir la fin choisie dans `specific_route` |
| `all_romances` | Voir les 4 fins de romance |

Règles :

1. Un niveau compte quand le dragon part satisfait.
2. Une même version de niveau compte une seule fois, même si le joueur la recommence.
3. Les niveaux 8 et 10 comptent aussi, quand ils sont présents.
   - Chaque version de route d'un niveau compte **[Décidé, 30 décembre 2026, demande du joueur]** (APWorld 0.1.14, mod 0.1.21). Avant, deux versions du même niveau comptaient une seule fois. Total : 22 niveaux avec le contenu adulte, 21 sans.
4. Une fin compte au début de sa scène. Le joueur peut passer la scène.
5. Une fin vue est enregistrée pour toujours.
6. Un niveau coché par le serveur compte aussi, par exemple après le « collect » d'un autre joueur **[Décidé, 30 décembre 2026, réponse du joueur]** (mod 0.1.24). Le mod envoie l'objectif dès que le total est atteint. La fin de partie d'un autre joueur peut donc donner la victoire. Avant, le menu affichait « Objectif atteint ! », mais le mod n'envoyait rien avant la prochaine connexion.

| Fin | Niveau de la scène | Route demandée |
|---|---|---|
| Ryan + Conrad | 11 | Route Ryan + Conrad |
| Ryan | 13 | Route Ryan |
| Conrad | 14 | Route Conrad |
| Alexander | 15 | Route Alexander |

**Détection des fins [Proposé] :** par les drapeaux de l'histoire (lus par DnW AP Probe 0.1.12).

| Fin | Drapeau du choix | Drapeau de la scène | Scène |
|---|---|---|---|
| Ryan + Conrad | `ryan_conrad_romanced` | `ryan_conrad_sex_scene`, puis `finished_watching_conrad_ryan_sex_scene` | `SexSceneRyanConrad`, après le niveau 11 |
| Alexander | `alexander_romanced` (pendant le dialogue du niveau 15) | `alexander_sex_scene`, puis `finished_watching_alexander_sex_scene` | `SexScene2`, après le niveau 15, puis le générique (`EndScene`) |
| Ryan | `ryan_romanced` (choix du bas, fin du niveau 10) | `ryan_sex_scene`, puis `finished_watching_ryan_sex_scene` | `SexScene1`, après le niveau 13 (confirmé) |
| Conrad | `conrad_romanced` (choix du bas, après le 3e aliment du niveau 10) | `conrad_sex_scene` (mis pendant `Conrad_5_outro_conrad_romanced`), puis `finished_watching_conrad_sex_scene` (au retour en jeu) | `SexScene3`, après le niveau 14 (confirmé). Dialogues `Conrad_SexScene`, `Conrad_SexScene_Loop`, `Conrad_SexScene_Cum`. Après le niveau 15 : générique direct (`EndScene`) |
| Conrad | ? | ? | **[À tester]** |

**Scènes à débloquer (`adult_content: true` seulement) [Décidé, idée du joueur, 31 décembre 2026] :**

- 4 nouveaux items, un par scène de fin. Avec l'item, la scène se lance depuis le menu Archipelago.
- 8 nouveaux checks : pour chaque scène, un à la fin du dialogue et un à la fin de la scène.
- Une scène vue après son niveau donne aussi ses 2 checks **[Proposé]**.
- Noms **[Proposé]** : « Bonus Scene: Ryan » avec `censored_names: true`, « Romance Scene: Ryan » sans.
- Une scène lancée depuis le menu ne compte pas pour les objectifs de romance **[Décidé, réponse du joueur]**. Une fin compte seulement après son niveau, sur la bonne route.
- **[À tester]** (C65) : le mod 0.1.32 a un bouton temporaire, « Tester la scène ». Il lance une scène seule et écrit ses dialogues dans le log. Il n'envoie aucun check et ne compte pas pour l'objectif. Les noms des dialogues sont connus seulement pour Conrad.

Après le niveau 15, le jeu charge la scène, puis le générique. Le mod doit revenir au menu Archipelago après la scène, sans forcer le générique. **[Proposé]**

---

## 5. Items

### 5.1 Progression

| Groupe | Items | Min. | Max. |
|---|---|---|---|
| Niveaux | 14 items, car le premier niveau du dragon de départ est ouvert | 14 | 14 |
| Routes | Ryan, Conrad, Ryan + Conrad, Alexander | 4 | 4 |
| Zones | Tête, ventre, queue, pattes groupées ou séparées | 4 | 21 |
| Éponges | Unique, ou une par dragon | 1 | 3 |
| Outils | Seau, pistolet à eau, robinet, bouton du portail, jukebox, escabeau, pied-de-biche, trousse de soins, poubelle | 9 | 9 |
| Plume | Phoenix Feather | 1 | 1 |
| Pique-nique | 4 aliments, avec `picnic_items: true` | 0 | 4 |
| Caisses | 2 items « Caisse » identiques | 2 | 2 |
| Support | `single` : 1 item complet / `split` : support + gaine | 1 | 6 |
| Confiance progressive | 3 paliers | 3 | 9 |
| **Total, `adult_content: true`** | | **39** | **73** |

Avec `adult_content: false`, le niveau 8, le support, la gaine et la confiance progressive sont retirés. Le pied-de-biche et les caisses restent, car ils ne sont pas du contenu adulte :

| Groupe | Min. | Max. |
|---|---|---|
| Niveaux | 13 | 13 |
| Routes | 4 | 4 |
| Zones | 4 | 21 |
| Éponges | 1 | 3 |
| Outils | 9 | 9 |
| Plume | 1 | 1 |
| Pique-nique | 0 | 4 |
| Caisses | 2 | 2 |
| **Total, `adult_content: false`** | **34** | **57** |

**Robinet [Décidé, idée du joueur] :** le robinet (`Interactables/WaterSource`) devient un item, « Faucet ». Il sert à remplir le seau. Dans la logique, remplir le seau demande **le robinet ou le pistolet à eau**, car le pistolet à eau peut aussi remplir le seau (vu en jeu). Avec `start_with_nothing: false`, le robinet est donné au départ.

Le seau et le pistolet à eau sont aussi des items **[Décidé]**. Ils sont communs aux trois dragons. Avec `start_with_nothing: false`, ils sont donnés au départ, avec l'éponge.

La route Alexander contient aussi Ryan + Conrad, car le jeu le demande. Son item ouvre donc aussi les cases 11-3, 13-3, 14-3 et 15-3. La fin Alexander demande cet item **[Décidé]**.

#### Nombre d'items de zone [Décidé]

| | `paw_unlock: grouped` | `paw_unlock: split` |
|---|---|---|
| `zone_unlock: shared` | 4 | 7 |
| `zone_unlock: per_dragon` | 12 | 21 |

**Zone « Ailes » retirée [Décidé] :** aucun des trois dragons n'a d'os d'aile, et le joueur n'a jamais pu toucher d'aile en jeu.

Avec `split`, les checks de propreté par zone sont aussi séparés par patte. Seules les pattes sales du niveau comptent.

#### Support en un ou deux items [Décidé]

| `mount_unlock` | Items | Effet |
|---|---|---|
| `single` | Support | Le support est complet. Le dragon peut l'utiliser |
| `split` | Support + gaine | Il faut les 2 items du dragon. Avant, rien du support n'est visible ni utilisable **[Décidé, demande du joueur, 31 décembre]** Confirmé en jeu (mod 0.1.27) |

**Niveau 8, Conrad 3 (mod 0.1.28) [Décidé, demande du joueur, 31 décembre ; confirmé en jeu, C59] :** ce niveau garde les 2 caisses du jeu, avec le support et la gaine dedans.

| Le joueur a | Ce qu'il voit |
|---|---|
| Ni support, ni item « Caisse » | Aucune caisse |
| Un item « Caisse », sans support | Une caisse fermée. Elle s'ouvre au pied-de-biche et donne son check. Son contenu reste caché et bloqué |
| Le support, sans la gaine | La caisse du support, ouverte par le mod. La gaine reste cachée |
| Le support et la gaine | Les 2 caisses, ouvertes par le mod |

- Les caisses de l'item et celles du support sont les mêmes objets. Si une caisse sert aux deux, le joueur l'ouvre avec le pied-de-biche : il a le check et le contenu. Sans pied-de-biche, le mod l'ouvre, sans check. La caisse de l'item reste alors à ouvrir, ici ou dans un autre niveau.
- « Conrad 3 - Support monté » demande seulement le support. Sans la gaine, le mod valide ce check quand le joueur prend le support, car le jeu ne peut peut-être pas finir le montage.
- La logique de l'APWorld ne change pas : elle acceptait déjà les caisses dans tous les niveaux. Le compteur du mod les compte maintenant aussi dans Conrad 3.

Dans le jeu normal, le support et la gaine arrivent dans deux caisses différentes. Dans Archipelago, les caisses ne les contiennent plus :

- Quand le joueur a le support complet (1 item avec `single`, 2 avec `split`), il apparaît **directement dans la station**, sans caisse. Avec le mod 0.1.27, il apparaît aussi pendant un niveau **[Confirmé en jeu, 2 fois]** (C58). Avant, il fallait relancer le niveau.
- Si le joueur n'est pas dans un niveau, l'objet apparaît au prochain niveau.
- Avec `per_dragon`, l'objet apparaît seulement dans les niveaux de ce dragon.

#### Caisses [Décidé]

| Objet | Rôle |
|---|---|
| Item « Caisse » ×2 | Chaque item fait apparaître une caisse fermée dans la station |
| Item « Pied-de-biche » | Permet d'ouvrir les caisses |
| Check « Première caisse ouverte » | 1 caisse + pied-de-biche |
| Check « Deuxième caisse ouverte » | 2 caisses + pied-de-biche |

- Les caisses peuvent être ouvertes dans n'importe quel niveau. **[Décidé]** Confirmé aux niveaux 1 et 10 (test A5) et 9 (14.2.0). Le drapeau `DeliveredMountFrame` suffit : `HasMountFrame` reste faux.
- Une caisse ouverte ne revient pas.
- **Caisses cassées qui restent (test A5) :** les caisses ouvertes au niveau 1 restent cassées et visibles au niveau 10. Le menu F1 change de niveau sans recharger la scène. L'état « ouverte » est dans l'objet (`InteractableCrate.opened`), pas dans un drapeau. Avec une scène neuve, les 2 caisses sont de nouveau fermées au niveau 10 (confirmé).
- **Règles pour le mod client [Proposé] :** (1) recharger la scène `PlayGame` à chaque niveau ; (2) garder lui-même la liste des caisses ouvertes ; (3) cacher une caisse déjà ouverte au début du niveau.
- **Second drapeau (test A5 bis) :** le jeu peut cacher les caisses cassées dans la même scène. Test : niveau 10, 2 caisses ouvertes, puis niveau 11 avec F1. Les morceaux ont disparu, sans rechargement de la scène. 4 drapeaux sont passés à vrai en même temps : `HasMountFrame`, `BuiltMount`, `PicnicCompleted`, `PicnicPlaced`. `HasMountFrame` est le plus probable (champs `completedFlag` et `hides` de `FlagDelivery`), mais le test ne l'isole pas. Conséquence pour le mod **[Proposé]** : garder `HasMountFrame` et `BuiltMount` à faux tant qu'une caisse reste à ouvrir. Sinon, le jeu peut cacher les caisses, et leurs checks seraient bloqués. Exception **[À tester]** : le niveau 8 utilise `HasMountFrame`.

**Vu en jeu (niveau 8, Conrad 3) :**

1. Au début du niveau, 2 caisses attendent dans la station (`ShipmentCrateMountFrame` et `ShipmentCrateMountFrame (1)`, classe `InteractableCrate`). Dans le jeu de base, la main les ouvre.
2. Caisse 1 = support. Caisse 2 = gaine.
3. Le joueur assemble le support et la gaine, puis range le support à sa place.
4. **Conrad n'arrive qu'après ça.** Le niveau a sans doute un drapeau d'apparition (`LevelConfiguration.dragonSpawnFlag`).
5. Il n'y a aucun lavage. Le niveau demande d'utiliser le support (`usedOnaholeEvaluation`), puis la main jusqu'au bout (`jerkedOffEvaluation`), avec sa barre. Classe : `LevelEvaluatorUseMountAndJerkOff`.

**Conséquence pour la logique [Proposé] :** le niveau 8 ne peut avancer qu'avec le support et la gaine assemblés. « Level Completed » du niveau 8 demande donc les items Support et Gaine (ou Mount avec `mount_unlock: single`). Si les caisses donnent ces objets, il faut aussi les 2 caisses et le pied-de-biche.

Avec `adult_unlock: per_dragon`, chaque dragon a ses propres items : 3 avec `single`, 6 avec `split`.

### 5.2 Améliorations (useful) [Décidé]

| Amélioration | Nombre | Copiée par éponge avec `per_sponge` |
|---|---|---|
| Éponge plus large | 3 | Oui |
| Savon qui dure | 3 | Oui |
| Nettoyage plus rapide | 3 | Oui |
| Jet plus puissant | 3 | Non |
| Vitesse de marche | 2 | Non |
| Saut | 1 | Non |
| **Total `shared`** | **15** | |
| **Total `per_sponge`** | **33** | |

Il y a toujours assez de checks pour tous ces items (voir 6.5). Si cela change un jour, la génération retire des améliorations, jamais un item de progression.

### 5.3 Remplissage [Décidé]

Un seul item : **Seau rempli**. Il remplit le seau du joueur.

- Le nombre d'items doit être égal au nombre de checks. Le remplissage ne peut donc pas disparaître.
- Avec les réglages par défaut, il y en a **184** sur 227 checks (APWorld 0.1.13).
- Si le joueur n'a pas de seau, ou n'est pas dans un niveau, le remplissage attend le bon moment. **[Proposé]**
- Le mod utilise un remplissage quand le seau est à moitié vide, ou moins. Le seau commence à 0,5, donc le premier part au début du niveau. Les autres attendent. **[Proposé, à tester]** Défaut du mod 0.1.1 : il attendait un seau presque vide, et il lisait aussi les autres seaux de la scène, qui restent à 0,5.

### 5.4 Pièges [Décidé]

Il n'y a aucun piège par défaut (`trap_percentage: 0`). Le joueur choisit la part du remplissage qui devient des pièges.

| Piège | Effet |
|---|---|
| Éponge cachée | L'éponge disparaît, même de la main, puis revient |
| Changement de musique | Une autre musique du jeu commence, et elle reste. Si la musique est arrêtée, elle démarre |
| Dragon têtu | Le dragon refuse de bouger pendant un moment |
| Téléportation | Le joueur arrive à un point au hasard, dans une liste de points sûrs |
| Météo **[Décidé]** | La météo du niveau change au hasard : pluie, nuit, etc. Elle reste |

| Réglage | Valeur [Décidé] |
|---|---|
| Durée : éponge cachée, dragon têtu | 10 secondes |
| Téléportation | Immédiate, à 4 mètres ou plus du joueur **[Confirmé en jeu]** |
| Météo | Jusqu'au prochain piège Météo, la fin du niveau ou son redémarrage (mod 0.1.32) **[À tester]** (C64) |
| Délai au début | 3 secondes après le début du lavage (mod 0.1.32) **[À tester]** (C64) |

**Changements du 30 décembre 2026 [Décidé, demande du joueur]** (APWorld 0.1.15, mod 0.1.25) :

- Le piège Éternuement est retiré. Son ID, 801, ne sert plus. Avec une ancienne run, le mod l'ignore.
- La musique accélérée n'avait pas d'effet. Le changement de musique la remplace, avec le même ID (803). Le mod arrête puis relance la musique avec `MusicManager.SetMusicEnabled()`, et le jeu prend un autre morceau. Le mod PartyTime de KrazenLabs a montré que cette méthode marche. Ce mod n'a pas de licence : aucun code n'est repris.
- La plupart des téléportations n'avaient pas d'effet. Cause probable : le mod notait les points sûrs seulement pendant le lavage. La liste était donc vide ou très courte au moment du piège. Maintenant, il les note dès le début du niveau, là où le joueur a marché.
- Un piège qui n'est pas possible tout de suite attend. Il n'est plus perdu.
- **Vu dans le log du 31 décembre (mod 0.1.25) :** 2 téléportations sur 2 ont déplacé le joueur, de 5,3 et 6,4 mètres. 1 changement de musique sur 1 a lancé un autre morceau.

**Changements du 31 décembre 2026 [Décidé, demande du joueur]** (mod 0.1.32) : les pièges attendaient déjà le lavage, mais ils partaient 0 ou 1 seconde après son début. Maintenant, ils attendent 3 secondes de plus. Un piège reçu avant n'est pas perdu. La météo d'un piège ne s'arrête plus après 10 secondes.

---

## 6. Checks

### 6.1 Checks fixes

| Check | Nombre |
|---|---|
| Niveau lancé, par exemple « Ryan 1 - Lancé » | 15 |
| Niveau terminé | 15 |
| Étapes de dialogue, avec `dialogue_checks: steps` | 42 |
| Niveau 2 : chaque branche jetée, puis toutes les branches | 7 |
| Niveau 5 : chaque blessure soignée, puis toutes les blessures (`wound_checks: split`) | 6 |
| Niveau 6 : chaque botte jetée, puis toutes les bottes | 3 |
| Niveau 8 : support monté | 1 |
| Caisses ouvertes, une fois chacune dans la run | 2 |
| Niveau 9 : toutes les questions posées | 1 |
| Niveau 10 : panier, œuf, jambon, raisin, melon | 5 |
| **Total, une seule version par niveau** | **97** |

Les 7 cases de route en plus (8.3) ajoutent 35 checks avec `steps` : lancé, terminé et 3 dialogues par case. Elles en ajoutent 21 avec `simple`.

**Option `wound_checks` [Décidé, changé le 30 décembre 2026, demande du joueur] :** `split` est maintenant le défaut. Il donne 1 check par blessure (5) et « All Wounds Bandaged ». `single` donne seulement « All Wounds Bandaged ». L'item demandé est la Trousse de soins (First Aid Kit). Les logs montrent 5 blessures : le compteur passe de 1 à 0 par pas de 0,2, quand un bandage est posé.

**Toutes les branches de Conrad 1 (APWorld 0.1.12, mod 0.1.15) [Décidé, demande du joueur] :** « All Sticks Thrown Away » part avec la sixième branche. Il s'ajoute aux 6 checks des branches. Il demande la Poubelle.

**Toutes les bottes d'Alexander 2 (mêmes versions) [Décidé, demande du joueur] :** « All Boots Thrown Away » part avec la deuxième botte. Il s'ajoute aux 2 checks des bottes. Il demande la Poubelle.

**Bottes jetées avant le lavage (mod 0.1.30) [Confirmé en jeu] (C61) :** le jeu donne le nombre de bottes seulement à partir du lavage. Si le joueur jette les 2 bottes avant, le jeu donne 0 dès la première lecture. Le mod prenait ce 0 pour une valeur absente, et aucun check ne partait (vu avec les mods 0.1.6 et 0.1.28). Maintenant, si le joueur a la Poubelle, le mod accepte ce 0 quand il a vu une botte quitter la main, ou après 3 secondes de lavage. Les branches de Conrad 1 et les blessures de Conrad 2 n'ont pas ce défaut.

**Niveau 10 vu en jeu :** pas de lavage (`LevelEvaluatorNone`). Le panier lance le dialogue `Ryan_grab_basket`. Il y a 4 aliments, donnés dans n'importe quel ordre : œuf (`Ryan_egg`), melon (`Ryan_melon`), raisin (`Ryan_grapes`), jambon (`Ryan_ham`). Le jeu lance le bark « Player put egg » pour chaque aliment. Les 5 checks prévus sont donc justes. Ryan peut aussi être excité jusqu'au bout dans ce niveau (animation `Ryan-rollover-Loop.edging`) : le check adulte « Special Finish » du niveau 10 existe bien.

**Option `picnic_items` [Décidé, idée du joueur, défaut `false`] :** chaque aliment devient un item Archipelago (« Picnic Egg », « Picnic Melon », « Picnic Grapes », « Picnic Ham »). Le joueur doit recevoir l'aliment pour le donner à Ryan. Le check « Egg Given » demande donc « Picnic Egg ».

| Valeur | Effet |
|---|---|
| `false` (défaut) | Les 4 aliments sont dans le panier, comme dans le jeu de base |
| `true` | 4 items de progression en plus. Les aliments absents ne sont pas dans le panier |

Les maximums d'items de 6.5 comptent ces 4 items.

Sans le niveau 8, il reste 85 checks fixes.

Le jeu n'a pas de tutoriel du téléphone (vérifié en jeu). Ce check est retiré.

Conrad 1 a une barre « DÉBRIS », et Conrad 2 une barre « BESOIN DE BANDAGES ». Le mod peut les lire. Conrad 2 a **5 blessures** (vu en jeu). La barre baisse de 20 % à chaque bandage. Elle s'appelle `ProgressBarNeedsBandages` dans le jeu. Le premier objet jeté donne la branche 1, le deuxième la branche 2, etc. Le joueur peut jeter des branches avant le début du lavage. Le mod 0.1.5 les compte aussi. **Confirmé en jeu (30 décembre).**

#### Étapes de dialogue [Décidé]

| Étape | Niveaux | Nombre |
|---|---|---|
| Introduction finie | 1 à 15 | 15 |
| Dialogue du milieu fini | Tous, sauf 8 et 10 | 13 |

Le dialogue du milieu s'ouvre quand la barre « PROPRE » arrive à la moitié. Le jeu affiche alors « BESOIN DE PARLER », et le joueur parle au dragon.
| Dialogue de fin fini | Tous, sauf 10 | 14 |
| **Total** | | **42** |

- `simple` : un seul check de dialogue par niveau, donc 15. Il part à la fin de l'introduction **[Décidé]**.
- Sans le niveau 8 : 40 checks avec `steps`, 14 avec `simple`.
- Le niveau 10 a ses dialogues dans les aliments du pique-nique. Ils ont déjà leurs checks.
- Certains dialogues changent selon la route. N'importe quelle version donne le check.
- Un dialogue passé rapidement compte aussi.

Le check « Niveau lancé » part au premier lancement du niveau. Il demande seulement l'accès au niveau.

### 6.2 Checks de position, de toucher et interactions de départ

Ces checks marchent sans aucun outil. Ils sont donc accessibles dès le premier niveau.

**Positions [Décidé]** : le check part la première fois dans la run.

| Check | `once` | `per_dragon` |
|---|---|---|
| Faire lever la patte avant gauche | 1 | 3 |
| Faire lever la patte avant droite | 1 | 3 |
| Faire lever la patte arrière gauche | 1 | 3 |
| Faire lever la patte arrière droite | 1 | 3 |
| Faire lever la queue | 1 | 3 |
| Mettre le dragon sur le dos | 1 | 2 (pas Alexander) |
| Faire baisser la tête | 1 | 2 (pas Conrad) |
| **Total** | **7** | **19** |

Conrad n'a pas d'animation pour baisser la tête, et Alexander pas d'animation sur le dos (vérifié en jeu). Ces deux checks n'existent pas **[Décidé]**.

- `once` : une seule fois dans la run, avec n'importe quel dragon.
- `per_dragon` : une fois pour Ryan, une fois pour Conrad, une fois pour Alexander.
- Logique : accès à un niveau avec lavage de ce dragon, ou au niveau 10 pour Ryan (7 positions et cœur confirmés, test A4). Le niveau 8 ne compte pas. **[Décidé]** Le visage arrosé demande un niveau avec lavage. « Make Alexander Sit » suit la même règle : Alexander s'assoit dès le niveau 3 (confirmé, test A3).
- Confirmé en jeu : le joueur choisit la patte que le dragon lève.
- Gauche et droite sont celles du dragon, pas celles du joueur.
- Le check part quand la position est atteinte, pas quand le joueur touche le dragon.

Noms d'animation lus par DnW AP Probe (Ryan 2). Couche « Base Layer » de l'Animator :

| Position | Animation de Ryan |
|---|---|
| Patte avant gauche | `Dragon-LeftFront-Lift` |
| Patte avant droite | `Dragon-RightFront-Lift` |
| Patte arrière gauche | `Dragon-LeftBack-Lift` |
| Patte arrière droite | `Dragon-RightBack-Lift` |
| Queue levée | `dragon-tailraised-headforward` |
| Tête baissée | `root|Dragon-HeadDown_Dragon_rig` |
| Sur le dos | `root|Ryan-rollover-enter`, puis `-Loop`, puis `-Exit` |

| Position | Animation de Conrad |
|---|---|
| Patte avant gauche, avant droite | `root|conrad_pawraise-fl`, `root|conrad_pawraise-fr` |
| Patte arrière gauche, arrière droite | `root|conrad_pawraise-bl`, `root|conrad_pawraise-br` |
| Queue levée | `root|conrad_pose-tailraise_enter`, puis `_loop`, puis `_exit` |
| Sur le dos | `root|conrad-rollover`, puis `-rollover-idle`, puis `-rollover-exit` |
| Tête baissée | Aucune (confirmé) |

**« Sur le dos » de Conrad (mod 0.1.26) [Confirmé en jeu] :** Conrad 4 route Conrad, mod 0.1.25 : Conrad était sur le dos, mais le check n'est pas parti. Le mod attendait le bark `rollover`, vu seulement chez Ryan. Le nom du bark de Conrad n'est pas connu. Le mod lit donc aussi l'animation : un nom avec `rollover`, sauf la sortie, valide la position. Cette règle marche dans tous les niveaux de Ryan et de Conrad. Le log note maintenant chaque nouveau bark (ligne « Bark »).

**Attention à gauche et droite.** Les noms ne suivent pas toujours le côté touché. Exemple vu : toucher la patte avant gauche de Conrad lance `conrad_pawraise-fr`. Chez Ryan, une réaction de la jambe droite lance `Dragon-LeftBack-Lift`. DnW AP Probe 0.1.2 mesure quelle patte monte vraiment. Le mod suivra cette mesure, pas le nom. **[À tester]**

| Position | Animation d'Alexander | Déclencheur (« bark » du jeu) |
|---|---|---|
| Tête baissée (à genoux) | `root|pose-headLower_rig`, `.loop`, `-exit` | Main sur le cou : `Kneel` |
| Queue levée | `root|pose-tailraise_rig`, `.loop`, `.exit` | Main sur les fesses : `TailRaise` |
| Assis | `root|pose-sit_rig`, `-loop`, `sit-exit` | Main sur le haut des fesses : `SitDown` |
| Patte levée | Pas d'animation sur la couche principale | Main sur la patte : `footraise/LeftFront`, `RightFront`, `LeftBack`, `RightBack` (confirmé, niveau 9). L'eau ne fait pas lever la patte |
| Sur le dos | Aucune (confirmé) | — |

**Gauche et droite réglés (Ryan 3) :** une main sur la cuisse arrière gauche donne le bark `footraise/LeftBack`, puis l'animation `Dragon-LeftBack-Lift`. Le côté du bark suit donc la partie touchée. Les erreurs vues avant venaient de la sonde : elle prenait le centre de l'écran, pas la vraie position de la main. Le mod se basera sur le `boolName` du bark. Attention : la description du bark dit « Got sprayed on paw! » même quand la main touche. Seul le `boolName` compte.

Barks de Ryan vus aussi : `rollover` (« got plapped on the backish- rolling over »), `faceTouch.L`, `faceTouch.R`, `Flinch/torso/bl`, `Flinch/torso/br`.

Alexander a une position en plus : **assis** (bark `SitDown`, animations `root|pose-sit_rig`, `pose-sit-loop_rig`, `sit-exit_rig`). Confirmé aux niveaux 6 et 12 : main sur le dessus des fesses. Au niveau 9, la main a levé la queue : il faut viser plus haut. Check « Make Alexander Sit » **[Décidé : oui]**. Il compte comme une position de plus pour Alexander (1 location avec `pose_checks: once`).

Barks d'Alexander vus aussi : « my left eye! » [`Flinch/Eye/EyeCloseLeft`], « OOh! Got sprayed in the balls. » [`BallsCold`].

**Barks du jeu.** Chaque réaction du dragon a une description en clair. Exemples lus : « Neck got papped, gonna kneel. » [`Kneel`], « Got plapped on the butt, going to lift tail. » [`TailRaise`], « Got sprayed on paw! » [`footraise/LeftBack`], « Got touched in face, ACK » [`faceTouch.R`], « flinched » [`Flinch/leg/fl`]. Le mod peut baser les checks de position sur ces noms (`boolName`). C'est plus sûr que les noms d'animation, qui changent d'un dragon à l'autre.

**Toucher [Décidé]** : toucher chaque partie de chaque dragon une première fois, avec la main (clic gauche).

| Partie | Ryan | Conrad | Alexander |
|---|---|---|---|
| Tête | 1 | 1 | 1 |
| Ventre | 1 | 1 | 1 |
| Patte avant gauche | 1 | 1 | 1 |
| Patte avant droite | 1 | 1 | 1 |
| Patte arrière gauche | 1 | 1 | 1 |
| Patte arrière droite | 1 | 1 | 1 |
| Queue | 1 | 1 | 1 |
| **Total** | **7** | **7** | **7** |

- Il y a donc 21 checks, toujours séparés par dragon.
- Pour le lavage, l'option `paw_unlock` choisit entre un item pour les 4 pattes et un item par patte. Elle ne change pas les checks de toucher.
- Le check part au premier contact, dans n'importe quel niveau de ce dragon.
- **Détection :** le point de peau le plus proche de la main donne la partie. L'os le plus proche ne suffit pas : dans le test A4, 10 touches sur Ryan étaient à plus de 0,5 m de tout os. Défaut du mod 0.1.1 : « Ryan - Belly Touched » ne partait pas. Corrigé en 0.1.2. **Confirmé en jeu** pour Ryan, Conrad et Alexander.
- Les items de zone ne bloquent pas la main. Ils bloquent seulement le lavage.
- Les parties intimes ont leurs propres checks, seulement avec `adult_content: true` (voir 6.4).
- Un seul clic peut donner deux checks, par exemple « patte touchée » puis « patte levée ».
- Le jeu a déjà ses propres réactions au toucher, sur la couche « Flinches ». Ryan : `Flinch-ArmF-L`, `Flinch-ArmF-R`, `Flinch-BL.1`, `Flinch-BR.1`. Conrad : `root|conrad_flinch-fl`, `-fr`, `-bl`, `-br`. Piste : utiliser ces réactions, ou la position de la main sur les os (DnW AP Probe le fait déjà).
- Les os des trois dragons n'ont **aucun os d'aile**. Alexander a des nageoires (`HeadFin`, `BackFin`, `ForearmFin`, `TailFin`). La zone et le toucher « Ailes » sont retirés **[Décidé]**.

**Autres interactions [Décidé]**

| Check | Nombre |
|---|---|
| Caresser le visage jusqu'à l'animation de cœur, une fois par dragon | 3 |
| Changer la musique, une fois dans la run | 1 |
| Appuyer sur le bouton d'ouverture du portail, une fois dans la run | 1 |
| **Total** | **5** |

Le check du cœur part quand l'animation commence, pas au premier contact.

**Déclencheur du cœur (vu en jeu) :** frotter le visage environ 3 secondes, avec la main ou avec l'éponge. Un simple clic donne seulement la réaction « Got touched in face ». La main suffit, donc ce check ne demande aucun item. Dans le code, c'est sans doute une réaction de toucher avec `requiresSustain` (`DragonBarkFeaturePlapResponse`). Vu au niveau 8 (3 cœurs, copie F9 à chaque fois) : le cœur ne lance **aucun bark à part** et ne change aucune animation. Avant chaque cœur, le log montre seulement une série rapide de réactions « Got touched in face » (`faceTouch.L` et `faceTouch.R`). Le cœur est donc sans doute un effet visuel (VFX) lancé quand le contact dure. DnW AP Probe 0.1.5 lit ces effets.

**Trouvé (niveau 9, Alexander 3) :** le cœur est le bark `DragonBarkAnimationPlayVFX` « rubbed! », sur la 2e machine de réactions (`flinch1`). Il lance l'effet visuel **`HeartBurst`**. Le check « Heart » se base sur ce bark **[Décidé]**.

**Visage arrosé [Proposé, idée du joueur] :** un jet du pistolet à eau sur le visage lance le bark `DragonBarkAnimationToggleBool` « Got sprayed in face, ACK », avec l'animation `Sputter` (le dragon crache). Vu dans les logs : Ryan (niveaux 7 et 13) et Conrad (niveau 14). **Alexander (niveau 9, confirmé) :** réaction différente, « Got sprayed in face for a while AGH », animation `ShakeWater` (il s'ébroue). Le mod accepte donc `Sputter` **ou** `ShakeWater`. Niveau 11 (Conrad) : `Sputter` à chaque jet court, `ShakeWater` quand le jet dure. **Test A3 :** le visage arrosé marche dès les niveaux 1 (Ryan), 2 (Conrad) et 3 (Alexander). Ryan a aussi les deux réactions. Les deux réactions existent donc chez Conrad ; chez Alexander, seul `ShakeWater` a été vu. Ce n'est pas un dialogue : il n'y a aucune ligne de texte pour cette réaction. Check « Face Sprayed » par dragon **[Décidé : oui]** : 3 locations, qui demandent le pistolet à eau dans la logique.

**Éponge sur la prise électrique [Proposé, idée du joueur] :** l'éponge, mouillée ou sèche, frottée sur la prise du mur (`map_prefab/colliders/flat_walls_collider`) lance l'effet `particles/light_spark_2/sparks` et `smoke_puff` (étincelles et fumée). Vu au niveau 1 avec une éponge sèche (`fillAmount` 0). Détection : l'effet visuel `light_spark_2/sparks` démarre pendant que le joueur tient l'éponge. **Plume de phénix [Proposé, idée du joueur] :** la plume est dans la poubelle (`Interactables/PhoenixFeatureSocket`, tool `PhoenixFeather`). Le joueur la range dans le tiroir (`PhoenixFeatureSocket (1)`). Le jeu met alors le drapeau `HasPhoenixFeather` à vrai : c'est la détection. Effet visuel : `phoenix_feather/phoenix_feather_armature/phoenix_embers`. Check « Store the Phoenix Feather » : 1 location, sans objet requis. **Apparition (confirmé par le joueur) :** la plume arrive dans la poubelle après la 1re botte jetée au niveau 6 (`DiscardedShoe` passe à vrai). Elle reste ensuite dans la poubelle aux niveaux suivants tant que `HasPhoenixFeather` est faux. ~~**Logique :** le check demande l'accès au niveau 6…~~ Remplacé par l'idée du joueur ci-dessous.

**Moment du check d'une branche ou d'une botte (mod 0.1.9) :** le compteur du jeu change quand l'objet quitte le dragon, pas quand il va dans la poubelle. Le check partait donc trop tôt. Le mod attend maintenant que l'objet quitte aussi la main. Les bandages ne changent pas : leur compteur change quand le bandage est posé. **[À tester]**

**Branches et bottes sans la poubelle [Décidé, demande du joueur] :** sans l'item « Trash Can », le mod refuse de prendre une branche ou une botte sur le dragon. Sinon, le joueur garde l'objet en main et reste bloqué. L'objet reste visible. **[À tester]** avec le mod 0.1.3.

**Dialogue du milieu avant la logique (mod 0.1.2) :** le dialogue de Ryan 2 est parti à 70 % de la barre, avec la tête et la queue à 0 %. Le joueur avait seulement le ventre et les pattes. La logique demandait toutes les zones. La règle a changé dans l'APWorld 0.1.5 (7.2).

**Item « Phoenix Feather » [Décidé, idée du joueur] :** la plume devient un item AP (classe : progression, 1 exemplaire). Règles :
1. Sans l'item, le mod bloque et cache la plume (`PhoenixFeatureSocket`, comme F6), même après les bottes.
2. Quand l'item arrive, le mod montre la plume dans la poubelle, dans n'importe quel niveau.
3. Le check « Store the Phoenix Feather » (plume rangée dans le tiroir, `HasPhoenixFeather` vrai) demande l'item **et la poubelle** (« Trash Can »), car la plume est dedans.
**Confirmé (sonde 0.2.12) :** mettre `DiscardedShoe` à vrai fait apparaître la plume hors du niveau 6 (niveau 3, plume prise puis rangée, `HasPhoenixFeather` vrai). Le mod peut donc donner la plume quand l'item arrive. **Confirmé (0.2.12)** : le niveau 6 avec `DiscardedShoe` déjà vrai marche. Les 2 bottes s'enlèvent et vont à la poubelle, la barre des bottes avance. La plume est déjà dans la poubelle au niveau 6. Donner la plume tôt ne casse donc pas le niveau 6.

**Prises électriques [Décidé, idée du joueur] :** la station a **3 prises** (test A8). Chaque prise donne 3 checks, donc **9** au total. Ils ne dépendent pas du niveau.

| Prise | Place dans la station | Objet du jeu |
|---|---|---|
| Corner Outlet | Dans le coin de la pièce | `map_prefab/particles/light_spark_1` |
| Gate Outlet | À côté du bouton du portail | `map_prefab/particles/light_spark_2` |
| Storage Outlet | Derrière le rangement du support | `map_prefab/particles/light_spark_3` |

| Check, par prise | Condition |
|---|---|
| Touch the ... (Hand) | Aucune |
| Touch the ... (Dry Sponge) | Éponge |
| Touch the ... (Wet Sponge) | Éponge + seau + robinet ou pistolet à eau |

- **Détection :** l'effet `light_spark_N/sparks` démarre. C'est un `VisualEffect` (VFX Graph) : le mod lit `aliveParticleCount`. Ce n'est pas un `ParticleSystem` (défaut du mod 0.1.0, corrigé en 0.1.1). Le numéro N donne la prise. Le mod n'a pas besoin de la position du joueur, ni d'une zone invisible.
- Main, éponge sèche et éponge mouillée : confirmées sur les 3 prises (test C14, mod 0.1.1).
- Les noms anglais des 3 prises sont **[Décidé]**.

**Checks par niveau [Décidé, demande du joueur, 31 décembre 2026]** (APWorld 0.1.17, mod 0.1.32) **[À tester]** (C63). Trois options séparées. Le défaut garde le fonctionnement d'avant. Avec `per_level`, ces checks remplacent ceux de la run ou du dragon. Chaque version de route compte, comme pour l'objectif.

| Option | Checks par niveau | Ajout, `adult_content: true` | Ajout, `false` |
|---|---|---|---|
| `reaction_checks` | 7 parties touchées, 6 ou 7 positions, cœur, visage arrosé | +284 | +284 |
| `outlet_checks` | 3 prises × main, éponge sèche, éponge mouillée | +189 | +180 |
| `music_checks` | Musique changée | +21 | +20 |
| Les trois | | +494 | +484 |

- L'ajout est calculé avec les options par défaut (`pose_checks: once`).
- Conrad 3 n'a pas de check de toucher ni de position. Il a les prises et la musique.
- Ryan 4 n'a pas le visage arrosé.
- Conrad 2 a seulement les 7 parties touchées. Les positions de Conrad blessé ne sont pas confirmées **[À tester]**.
- Les checks intimes restent par dragon.
- Logique : le niveau ouvert, et les mêmes outils qu'avant. Les éponges sont celles du dragon du niveau.

### 6.3 Checks de propreté

| Mode | Exemple |
|---|---|
| `global` | Ryan 1 : propre à 20 % |
| `zones` | Ryan 1 : queue propre |
| `zones_percent` | Ryan 1 : queue propre à 20 % |

Règles :

1. Le palier 100 % existe toujours.
2. Si le joueur passe plusieurs paliers d'un coup, le mod les envoie tous.
3. Le mod garde le meilleur pourcentage.
4. Si le niveau se termine avant 100 %, le mod envoie les paliers restants **[Décidé]**. Exemple : le niveau finit à 95 %, donc le joueur reçoit aussi les checks jusqu'à 100 %.
   - Cela vaut pour toutes les zones déjà débloquées.
   - Une zone encore bloquée ne donne rien. Le joueur la fera en rejouant le niveau. **[Proposé]**
5. Seules les zones sales du niveau deviennent des checks. Une zone avec moins de 1 % de la saleté du niveau ne donne pas de check. **[Décidé, remplace la règle des 50 texels]** La logique ne la demande plus pour finir le niveau **[Décidé, 30 décembre 2026, demande du joueur]** : le joueur finit Ryan 1 sans la zone « Ventre », et le jeu efface les dernières taches pendant le rinçage (point 7). Raison : le niveau 3 a 114 texels sales en tout. La règle des 50 texels lui enlève tous ses checks de zone.
6. **Barre utilisée [Proposé] :** la barre « PROPRE » à l'écran (`ProgressBarClean` dans le jeu), pas `GetCleanPercentage()`. Raison : au niveau de Conrad 2, `GetCleanPercentage()` compte aussi les bandages. Chaque bandage ajoute 5 %, donc 25 % pour les 5. Ensuite, le lavage compte pour les 75 % restants. Les tâches ont déjà leurs propres checks.
7. Vu avec DnW AP Probe : pendant le rinçage, la barre saute d'environ 86 % à 100 % en une fois. Les derniers paliers partent donc ensemble. C'est normal, la règle 2 le prévoit.
8. Le mod compte encore des taches après ce saut, par exemple dans la bouche. Une zone compte donc comme propre à 100 % quand la barre du jeu atteint 100 %. Le mod client compte aussi 100 % quand 80 % de la zone est propre (réglage `ZoneCleanPercent`). **[À tester]** Avant le mod 0.1.3, la limite était 90 %. En jeu, elle était trop haute : le ventre de Ryan 2 restait à 88 % avec de très petites taches. Le joueur a demandé plus de marge.
9. **Saleté sur les parties intimes :** vue au niveau 14 (Conrad 5, route Ryan + Conrad) et au niveau 15 (Alexander 5, un peu). Au niveau 15, elle existe avant le choix de romance : elle ne dépend donc pas seulement de la route. **[Proposé]** : compter cette saleté dans la zone **Corps**. Pas de nouvel item de zone, et pas de nom adulte quand le contenu adulte est désactivé.

Total en mode `global`, avec `pose_checks: once` et `dialogue_checks: steps`. Ajoute 12 avec `per_dragon`. Avec `simple`, retire 41, ou 40 sans le niveau 8 :

| Échelon | Paliers par case | `adult_content: true` | `adult_content: false` |
|---|---|---|---|
| 1 % | 100 | 2208 | 2167 |
| 5 % | 20 | 608 | 567 |
| 10 % | 10 | 408 | 367 |
| 25 % | 4 | 288 | 247 |
| 50 % | 2 | 248 | 207 |

Zones qui donnent des checks (`data.py`). Test A1 du 29 décembre 2026, sonde 0.2.12 :

| Case | Zones avec un check | Zones presque propres, sans check |
|---|---|---|
| 1 | Queue 329, pattes avant 1809 / 1871, pattes arrière 3035 / 3170 | Tête 5, ventre 2 |
| 2 | Tête 333, queue 334, pattes avant 130 / 161, patte arrière gauche 151 | |
| 3 | Tête 7, queue 37, pattes avant 13 / 11, patte arrière gauche 17 | Ventre 29, dont 18 sur le flanc droit **[À décider]** |
| 4 | Tête 203, ventre 541, queue 81, pattes avant 61 / 62, pattes arrière 97 / 94 | |
| 5 | Tête 2459, ventre 215, queue 1583, pattes avant 396 / 327, pattes arrière 466 / 273 | |
| 6 | Ventre 1404 (log du 30 décembre 2026) | Tête 2, pattes arrière 54 / 77 : saleté invisible pour le joueur |
| 7 | Tête 644, pattes avant 375 / 348 | |
| 9 | Tête 321, ventre 24, pattes avant 25 / 75, pattes arrière 92 / 92 | |
| 11-1, 11-2, 11-3 | Tête 1858, pattes avant 691 / 856 | Pattes arrière 1 / 1 |
| 12 | Tête 432, ventre 90, patte avant gauche 94 | |
| 13-1, 13-2, 13-3 | Tête 887, pattes avant 1738 / 1785 | Ventre 9 |
| 14-1, 14-2 | Tête 893, queue 106, 4 pattes (213 à 225) | |
| 14-3 | Tête 860, ventre 1614, patte avant gauche 67 | Queue 1, patte avant droite 10 |
| 15-1/2, 15-3 | Tête 328, ventre 962, queue 1293, pattes avant 105 / 188, pattes arrière 296 / 417 | |

**Alexander 2, tête et pattes (mod 0.1.9) :** ces 2 checks existent, mais le joueur ne voit rien à laver. Sans l'item du ventre, il ne pouvait pas les faire, alors que la logique les disait possibles. Le mod envoie maintenant le check quand l'éponge mouillée frotte la zone environ 1 seconde (chaque patte arrière pour les pattes). L'item de la zone reste demandé. **[À tester]** L'APWorld 0.1.9 ne crée plus ces 2 checks **[Décidé, 30 décembre 2026]**. Avec `paw_unlock: split`, il retire 3 checks (tête et 2 pattes arrière). La logique garde les pattes pour finir le niveau. Les identifiants restent réservés : une run créée avant garde ses checks. Dans la run du 30 décembre, les checks de nettoyage des autres niveaux finis sont tous partis. Conrad 5 et Alexander 5 restent **[À tester]**.

**Mesure complète des 20 cases avec lavage (mod 0.1.13, 30 décembre 2026) :** la saleté de chaque case est la même que dans le tableau. La mesure donne aussi la force (0 à 255), la surface et la place de chaque tache.

**Alexander 1, ventre [À décider] :** « Alexander 1 - Belly Clean » n'est plus créé depuis l'APWorld 0.1.10, car le joueur ne voyait aucune tache. La mesure montre pourtant une vraie tache sur le **flanc droit** (18 texels, os `spine_02.x`, force 255), entre la patte avant et la cuisse. Elle est aussi forte que celle de l'épaule droite. Les 11 autres texels sont sur la zone intime. Dans une run créée avant, le check part quand le flanc est propre, ou quand l'éponge mouillée frotte le ventre environ 1 seconde.

**Conrad 5, route Ryan + Conrad, avec `adult_content: false` (APWorld 0.1.11, mod 0.1.14) [Décidé, demande du joueur : aucun check sans vraie tache] :** toute la saleté du ventre (1614 texels) est sur la zone intime, que le mod cache. « Belly Clean » n'est donc plus créé. Le niveau demande toujours l'item du ventre, car la barre compte cette saleté. Dans une run avec la 0.1.19, la barre est montée à 50,5 % avec les pattes et la zone cachée, sans « Zone : Tête ». Calcul : avec la tête, elle arrive à 82 % environ, et la limite du jeu est à 80 %. C'est trop juste. Le mod 0.1.20 aide donc le joueur **[Proposé]** : quand le dialogue du milieu est fait, que la logique permet de finir et que toutes les autres zones ouvertes sont propres, il attend 10 secondes. Si la barre ne se remplit pas seule, il lance le nettoyage instantané du jeu. **[À tester]** (C41)

**Saleté intime avec `adult_content: false` (mod 0.1.14) :** elle ne compte plus pour le check du ventre, si le ventre a une autre tache. Cela concerne Alexander 1 (11 texels), Ryan 2 (53) et Alexander 5 (86).

**Tache au bord d'une zone verrouillée (mod 0.1.15) :** dans Conrad 2, la saleté du ventre (215 texels) n'est pas sous le ventre. Elle est sur les hanches et à la base de la queue. 94 texels font partie de la tache de la cuisse gauche, et 45 de la tache de la cuisse droite. Sans l'item des pattes, le mod refusait l'éponge sur ces cuisses. Le ventre restait donc à 89 texels propres sur 215, et « Belly Clean » ne partait pas. Le mod 0.1.15 change 3 choses, seulement quand une zone du niveau est verrouillée :

1. L'éponge marche aussi à moins de 12 cm d'une zone ouverte.
2. Une zone est propre à 60 % de saleté enlevée, au lieu de 80 %.
3. Si le joueur frotte la zone environ 4 secondes et que rien ne part plus, la zone compte comme propre. Il faut au moins un tiers de la zone propre.

**Pas de débordement sur une zone verrouillée (mod 0.1.21) [Décidé, 30 décembre 2026, demande du joueur] :** l'éponge du jeu peint aussi autour du point touché. Le joueur a donc fini Ryan 5 sans « Zone : Tête » : tête lavée à 412 points sur 887, barre à 92,5 % avant le rinçage. Avant la 0.1.15, le débordement existait déjà, avec la seule taille de l'éponge (Conrad 2 : patte avant droite lavée à 255 points sur 327 sans l'item).

- Après chaque passage de l'éponge, le mod remet les zones verrouillées dans leur premier état : sales et sans savon. Il écrit pour cela dans `_CleaningMask` et `_RinsingMask`.
- L'éponge marche toujours à moins de 12 cm d'une zone ouverte. Le joueur peut donc laver toute la zone ouverte, jusqu'au bord. « Conrad 2 - Belly Clean » reste possible sans les pattes.
- Avant la première écriture, le mod peint une image de contrôle et la compare avec la carte des zones. Si elle est fausse, il n'écrit rien et le log le dit.
- Le mod n'écrit plus quand la barre est pleine. Le jeu peut donc effacer le reste de la saleté à la fin du niveau.

**[À tester]** (test C45)

**Règle pour les zones sans tache visible :** elles ne donnent pas de check et n'aident pas à ouvrir le dialogue du milieu.

**Autres petites zones, confirmées par la mesure :** tête d'Alexander 1 (cou, force 228), ventre et patte avant gauche d'Alexander 3 (bord d'une grande tache du cou et de l'épaule, force 229 et 247). Toutes les zones de Conrad 5 et d'Alexander 5 ont une tache forte (force 255). Leurs checks restent.

Les nombres sont les texels sales au début du niveau. Le ventre contient la saleté intime (règle 9).

**Torse de Conrad :** les os `c_spline_01.x` et `c_spline_02.x` sont le torse de Conrad, entre le bassin et le cou. Confirmé par leur position dans le log du 30 décembre. Le mod les rangeait dans la queue. Un toucher du ventre comptait donc souvent comme un toucher de la queue.

- **Toucher (mod 0.1.6) :** ces os comptent maintenant comme le ventre. **Confirmé en jeu (30 décembre).**
- **Lavage :** rien ne change. Le torse de Conrad reste dans la zone « queue », car les checks de l'APWorld utilisent ces mesures.
- **Suite :** le mod 0.1.6 écrit dans son log la saleté du torse, de la queue seule et du ventre. Conrad 1 : torse 0, queue seule 334, ventre 0. Ce niveau est donc correct. Conrad 2 (log du 30 décembre) : torse **339**, queue seule 1244, ventre 215. Au niveau 5, 21 % de la « queue » est donc en fait le torse. Conrad 4 : 0 partout. Reste le niveau 14 **[À tester]**. Ces nombres serviront à choisir si le torse doit passer dans la zone « ventre ».

- Le niveau 11 a la même saleté sur les 3 routes. Le niveau 12 aussi : sa fusion en une case est confirmée.
- Total des zones : **54** avec `paw_unlock: grouped`, **89** avec `split`. Avec `adult_content: false` : 53 et 88.

### 6.4 Checks adultes (`adult_content: true`)

| Check | Niveaux | Nombre |
|---|---|---|
| Finition spéciale | 2 (confirmé en jeu), 8, 9, 10, 11 (×3), 12, 13 (×3), 14 (×3), 15 (×2) | 16 |
| Support utilisé | 8, 10, 11 (×3), 12, 13 (×3), 14 (×3), 15 (×2) | 14 |
| Zone intime touchée et arrosée (`intimate_checks: unified`) | Tous, sauf 5 | 6 |
| **Total** | | **36** |

Le nombre entre parenthèses compte les versions de route (8.3).

**Checks intimes [Décidé] :** toucher avec la main et arroser au pistolet à eau la zone intime de chaque dragon, une première fois. Ces checks existent seulement avec `adult_content: true`. Option `intimate_checks` :

| Check, par dragon | `unified` (défaut) | `individual` |
|---|---|---|
| Zone intime touchée | 1 | 3 : sexe, testicule gauche, testicule droit |
| Zone intime arrosée | 1 | 3 : sexe, testicule gauche, testicule droit |
| **Par dragon** | **2** | **6** |
| **Total, 3 dragons** | **6** | **18** |

Détection :

- **Main :** os de la zone « Intime » (voir 10.2), ou objet `DragonDick/DickApprox`. Le jeu réagit avec le bark « touchin my dick! » [`ignore`].
- **Eau :** point touché par le jet (`WalkNWashParticleSpline.splashHit`), puis os le plus proche. **Confirmé (Conrad 4, DnW AP Probe 0.1.7) :** le log a vu l'eau sur `Ball.R`, `Balls`, `Dick`, `Dick.001`, `Dick.003`. Le jeu réagit aussi : bark « OOh! Got sprayed in the balls. » [`BallsCold`] et animation `root|conrad-shrinkballs-pose` chez Conrad, `BallsClench` chez Ryan, `BallsCold` chez Alexander.
- **Sexe, testicule gauche, testicule droit :** Conrad a `Dick...`, `Ball.L`, `Ball.R` (et `Balls` au centre). Alexander a `Dick.x...`, `Sheathe.x`, `Balls.l`, `Balls.r` (et `Balls.x` au centre). Un contact sur l'os du centre (`Balls`, `Balls.x`) ne compte pour aucun côté. Il compte seulement pour le check unifié « testicules ». Le côté vient de l'os latéral le plus proche (confirmé au Mod Sandbox). Chez Ryan, le sexe est `c_tail_00_dupli_001` et la chaîne `spline_twist`. Ses testicules sont probablement `c_tail_00.l`/`c_tail_01.l` (gauche) et `c_tail_00.r`/`c_tail_01.r` (droit) : ces os sont à côté du sexe dans le squelette, et la main les a touchés pendant le test des testicules au niveau 13. **[Probable]**
  - **Limite :** le joueur a touché plusieurs fois le même côté, puis l'autre. Le log montre pourtant `.l` et `.r` mélangés. L'os le plus proche ne donne donc pas le bon côté chez Ryan.
  - **Piste 1 :** la position du point touché dans le repère du dragon (x). Au niveau 15, la séparation existe, mais elle est décalée (vers x = 0,22) et change avec la pose. Peu fiable seule.
- **Piste 2 [Proposé] :** le jeu choisit lui-même un côté pour la réaction de recul (`Flinch/leg/bl` ou `br` chez Alexander, `Flinch/torso/bl` ou `br` chez Ryan). Ce côté suit bien la valeur x au niveau 15. Au niveau 13, il suit aussi l'os (`.l` → `br`, `.r` → `bl`). C'est le meilleur signal pour la main. **[À confirmer]** : savoir quel côté du dragon est `bl`. Au niveau 15, le joueur a touché le gauche puis le droit (presque sûr). Les premières touches donnent surtout `bl`, mais la suite est mélangée (5 `bl` / 3 `br`, puis 3 / 3). Piste faible : `bl` = gauche du dragon. **Mais** au niveau 13, chez Ryan, la main sur `.l` (= gauche, confirmé par l'eau) donnait le recul `br`. Les deux indices se contredisent. À refaire à la main au Mod Sandbox, avec F9 après chaque toucher.
- **Eau sur Ryan (test au Mod Sandbox, niveau 13) :** 6 jets. L'os et la valeur x sont d'accord à chaque fois : `c_tail_01.l` avec x négatif (−0,19 ; −0,12), `c_tail_01.r` avec x positif (0,02 ; 0,32 ; 0,26 ; 0,22). Ordre : `.r`, `.l`, `.l`, `.r`, `.r`, `.r`. Le joueur a visé 3 fois le testicule gauche, puis 3 fois le droit. Le 1er jet est passé à travers (x presque 0). **Confirmé : chez Ryan, `c_tail_01.l` = testicule gauche, `c_tail_01.r` = testicule droit, x négatif = gauche.** Le check `individual` marche donc pour l'eau chez Ryan. Règle pour le mod : un point trop près du milieu (|x| < 0,05) ne compte pour aucun côté. **[Proposé]**
- **Test complet au Mod Sandbox (3 dragons, gauche puis droite) — Confirmé :**

| Dragon | Moyen | Gauche (os, x) | Droite (os, x) | Recul du jeu à gauche |
|---|---|---|---|---|
| Ryan | Main | `c_tail_01.l`, x de −0,40 à −0,08 (5 touches) | `c_tail_01.r`, x de 0,07 à 0,26 (3 touches) | `br` |
| Ryan | Eau | `c_tail_01.l`, x < 0 | `c_tail_01.r`, x > 0 | aucun |
| Alexander | Main | `Balls.l.001`, x de 0,14 à 0,20 | `Balls.r.001`, x vers 0,78 | `bl` |
| Alexander | Eau | `Balls.l.001`, x vers 0,13 | `Balls.r.001`, x de 0,67 à 0,78 | aucun |
| Conrad | Main | `Ball.L`, x < 0 | `Ball.R`, x > 0 | aucun |
| Conrad | Eau | `Ball.L`, x < 0 | `Ball.R`, x > 0 | aucun |

  **Conclusions [Décidé] :**
  1. **L'os le plus proche donne le bon côté pour les 3 dragons**, à la main et à l'eau. Les noms `.l` / `.L` = gauche du dragon.
  2. La valeur x ne sert pas : chez Alexander, le milieu est décalé (gauche et droite ont tous les deux un x positif).
  3. Le recul du jeu (`bl` / `br`) ne sert pas : il veut dire gauche chez Alexander et droite chez Ryan.
  4. Chaque série d'eau commence souvent par un jet de l'autre côté (le jet part avant que la visée soit stable). Sans gravité : le check du bon côté arrive au jet suivant.
  5. Le check `individual` marche donc pour les 3 dragons. Main sur Conrad confirmée ensuite : `Ball.L` (x de −0,24 à −0,18), `Ball.R` (x de 0,04 à 0,08).
- **Nettoyage instantané (F10) :** marche, même avant l'entrée du dragon. La barre du jeu passe à 100 % ; la mesure du mod reste entre 80 et 100 % par zone (texels hors carte). Le niveau se termine normalement.
- **Mod Sandbox :** il lance un niveau directement (ici le niveau 13 après la fin de l'histoire). Les drapeaux de la sauvegarde restent. Le dragon n'a pas de saleté (0 texel sale). Utile pour tester les touches, pas le lavage.
- **Eau :** pas de recul avec côté. Le bark « Got sprayed in the balls » n'a pas de côté. Chez Alexander, l'os le plus proche (`Balls.r` / `Balls.l`) semble correct pour l'eau. Chez Ryan, à tester. Si Ryan ne permet pas de séparer gauche et droite, ses checks `individual` restent « sexe » et « testicules ».

**Logique [Décidé] :** les checks « touché » ne demandent aucun item, comme le toucher des autres parties. Les checks « arrosé » demandent le **pistolet à eau**. Ils donnent donc plus de checks liés au pistolet à eau. Avec `individual`, les 3 checks de main et les 3 checks d'eau restent séparés.

**Confirmé (Alexander 4) :** main et eau sur le sexe (`Dick.x...`), le testicule gauche (`Balls.l.001`) et le testicule droit (`Balls.r`, `Balls.r.001`). Le centre (`Balls.x`) est aussi touché.

Les totaux de ce document utilisent `unified`. Avec `individual`, ajoute 12 locations.

- Les dragons refusent dans certains autres niveaux. Le mod ne force pas ces refus.
- Niveau 14 : le support marche (vu au niveau 14, route Ryan + Conrad). Le jeu réutilise les dialogues du support du niveau 11.

### 6.5 Minimum et maximum

Recalculé le 30 décembre 2026 (APWorld 0.1.13), avec les cases de route. Les tests de l'APWorld vérifient les minimums, et les maximums à 5 %.

Règle de comptage **[Décidé]** : une version de route a ses propres checks « lancé », « terminé », dialogues, propreté, finition et support. Les positions et le toucher comptent une fois par run (6.2).

**Locations** (`true` et `false` = `adult_content`)

| Groupe | Min. `true` | Min. `false` | Max. `true` | Max. `false` |
|---|---|---|---|---|
| Lancé + terminé (22 ou 21 cases) | 44 | 42 | 44 | 42 |
| Dialogues (`simple` / `steps`) | 22 | 21 | 63 | 61 |
| Tâches (max. : `wound_checks: split`) | 20 | 19 | 25 | 24 |
| Positions, avec « Make Alexander Sit » | 8 | 8 | 20 | 20 |
| Toucher | 21 | 21 | 21 | 21 |
| Cœur, musique, portail | 5 | 5 | 5 | 5 |
| Visage arrosé (3), prises (9), plume (1) | 13 | 13 | 13 | 13 |
| Checks adultes (max. : `intimate_checks: individual`) | 36 | 0 | 48 | 0 |
| Propreté, 20 cases avec lavage, mode `global` | 20 | 20 | 2000 | 2000 |
| **Total** | **189** | **149** | **2239** | **2186** |

| Autres totaux | `true` | `false` |
|---|---|---|
| Options par défaut | 269 | 227 |
| Maximum `global`, limite de l'hôte à 5 % | 639 | 586 |
| Maximum `zones_percent` à 1 % | 9139 | 8986 |
| Maximum `zones_percent`, limite de l'hôte à 5 % | 2019 | 1946 |

- Minimum : `dialogue_checks: simple`, `pose_checks: once`, `wound_checks: single`, `clean_checks: global`, `clean_percent_step: 100`.
- Les totaux avec des zones utilisent la table de 6.3 (test A1 fait).

Avec `reaction_checks`, `outlet_checks` et `music_checks` sur `per_level` (APWorld 0.1.17), les options par défaut donnent **763** checks avec le contenu adulte, et **711** sans. Le maximum à 5 % passe à 2501 et 2418. Il y a seulement plus de remplissage, donc toujours assez de place.

**Items**

| | Min. `true` | Min. `false` | Max. `true` | Max. `false` |
|---|---|---|---|---|
| Progression | 39 | 34 | 73 | 57 |
| Useful | 15 | 15 | 33 | 33 |
| **Total** | **54** | **49** | **106** | **90** |

- Progression, minimum : toutes les options sur `shared`, `single`, `grouped`, et `picnic_items: false`.
- Progression, maximum : toutes les options sur `per_dragon` et `split`, et `picnic_items: true`.
- Useful, maximum : `sponge_unlock: per_dragon` et `sponge_upgrades: per_sponge`.
- Ces nombres comptent les items donnés au départ. Avec `start_with_nothing: false`, l'équipement de base est donné dès le début : 6 items, ou 8 avec `sponge_unlock: per_dragon`. Du remplissage prend leur place.

**Remplissage et pièges au minimum**

| | `adult_content: true` | `adult_content: false` |
|---|---|---|
| Moins de locations, plus d'items | 189 − 106 = **83** | 149 − 90 = **59** |

Il y a donc toujours assez de locations. Aucune combinaison n'oblige à retirer des améliorations.

---

## 7. Logique

### 7.1 Accès aux niveaux

`starting_dragon` choisit le dragon de départ **[Décidé]**. Son premier niveau est ouvert dès le début de la run. Les deux autres dragons sont fermés.

| Niveau | `progressive` | `individual` |
|---|---|---|
| Niveau 1 du dragon de départ | Aucune condition | Aucune condition |
| Niveau N du dragon de départ | N − 1 items progressifs de ce dragon | Item du niveau |
| Niveau N d'un autre dragon | N items progressifs de ce dragon | Item du niveau |
| Niveau 12 | En plus : au moins une route | En plus : au moins une route |
| Cases 11, 13, 14 et 15 | En plus : la route de la case (8.3) | En plus : la route de la case (8.3) |

- Il y a toujours 14 items de niveau, ou 13 sans le niveau 8 : 4 pour le dragon de départ et 5 pour chaque autre dragon. Conrad en a un de moins sans le niveau 8.
- `random` existe déjà dans Archipelago pour ce type d'option. Il tire un des trois dragons au hasard à la génération.

Sans le niveau 8, Conrad a 4 cases : 1, 2, 4 et 5. Le troisième « Conrad progressif » ouvre Conrad 4, ou le deuxième si Conrad est le dragon de départ.

### 7.2 Checks

| Check | Condition, en plus de l'accès au niveau |
|---|---|
| Niveau lancé | Aucune |
| Introduction finie | Aucune. Le joueur parle au dragon à la fenêtre (`InteractableDragonWindow`), avant d'ouvrir le portail (confirmé aux niveaux 1, 2, 3, 9, 11 et 12). Niveau 8 : support, et gaine si `split`, car Conrad arrive après le montage |
| Dialogue du milieu fini, questions du niveau 9 | Bouton du portail + éponge + seau + robinet ou pistolet à eau + outils du niveau + **assez de zones pour la moitié du lavage** (voir la règle à la fin de 7.2) **[Décidé, 29 décembre 2026, remplace « toutes les zones sales »]** |
| Dialogue de fin fini | Même condition que « Niveau terminé » |
| Position du dragon | Aucune, si le niveau la permet |
| Animation de cœur | Accès à un niveau de ce dragon |
| Musique changée | Jukebox |
| Bouton du portail appuyé | Bouton du portail |
| Positions, toucher, cœur, lavage | En plus : bouton du portail, car le dragon doit entrer |
| Partie touchée | Accès à un niveau de ce dragon |
| Propreté d'une zone | Éponge du dragon + seau + robinet ou pistolet à eau + zone |
| Propreté globale à 100 % | Éponge + seau + toutes les zones sales du niveau |
| Propreté globale, paliers plus bas | Même condition que 100 % : toutes les zones sales **[Décidé, 29 décembre 2026]** |
| Niveau terminé, avec lavage | Éponge + seau + pistolet à eau + toutes les zones qui donnent un check (6.3) + outils du niveau. Les zones presque propres ne sont pas demandées **[Décidé, 30 décembre 2026]**, ni le ventre d'Alexander 1 (demande du joueur) |
| Niveaux 2 et 6, lavage et fin | Poubelle |
| Niveau 5, lavage et fin | Trousse de soins |
| Première caisse ouverte | 1 caisse + pied-de-biche, dans n'importe quel niveau |
| Deuxième caisse ouverte | 2 caisses + pied-de-biche, dans n'importe quel niveau |
| Niveau 8, support monté | Support |
| Niveau 8 terminé | Support + gaine si `split` + confiance ×3 |
| Finition spéciale | Confiance ×3 |
| Support utilisé | Support + gaine si `split` + confiance ×2 **[Décidé, à confirmer en jeu]** |
| Visage arrosé | Bouton du portail + pistolet à eau |
| Plume rangée | Phoenix Feather + poubelle |
| Prises | Voir 6.2 |

**Confirmé en jeu :** l'éponge nettoie seulement quand elle est mouillée avec le seau. L'éponge et le seau vont donc toujours ensemble dans la logique. Le pistolet à eau seul n'enlève pas la saleté. Il rince le savon, et il faut tout rincer pour finir le niveau.

**Le jeu a deux barres :** « PROPRE » et « SAVONNEUX ». Les checks de propreté suivent la barre « PROPRE ». Le check « Niveau terminé » demande aussi le rinçage.

**Confirmé en jeu :**

- « PROPRE » monte dès le passage de l'éponge. Le rinçage ne la fait plus monter.
- « SAVONNEUX » monte avec l'éponge mouillée, même sur une zone déjà propre. Elle descend au rinçage.
- Le savon dure un certain nombre d'utilisations, pas un temps.
- Chaque mouillage de l'éponge fait baisser le seau d'un cran. L'item « Seau rempli » a donc un vrai effet.
- Le jeu n'affiche aucun pourcentage. Le mod doit le calculer.
- Quand « PROPRE » est assez haute, les dernières taches s'effacent seules au rinçage. Cela suit la règle des paliers restants (6.3).
- Le dragon repart seulement après le rinçage complet, et quand le joueur appuie sur le bouton du portail. On ne peut pas renvoyer un dragon sale.

Donc **[Décidé]** :

| Check | Condition, en plus de l'accès au niveau |
|---|---|
| Propreté | Bouton du portail + éponge + seau + zone. Pas de pistolet à eau |
| Niveau terminé | En plus : pistolet à eau |

**Fin d'un niveau :** quand le dragon repart par le portail, le mod envoie « Niveau terminé », puis ramène le joueur au menu Archipelago.

**Escabeau [Décidé, 29 décembre] :** il n'est plus dans la logique. Son item est de classe « useful ». L'escabeau n'est pas obligatoire dans le jeu : toucher Alexander le fait aussi se baisser. L'option `logic_difficulty` est retirée, car elle réglait seulement l'escabeau. Dans la run du joueur, Alexander 4 se finissait sans l'escabeau, alors que l'ancienne logique le demandait.

**Règle de la moitié du lavage [Décidé] (APWorld 0.1.5, mod 0.1.4) :**

- Le jeu ouvre le dialogue du milieu à 50 % de la barre, dans un niveau sans tâche.
- **Conrad 2 et Alexander 2 (APWorld 0.1.12, mod 0.1.15) :** la tâche du niveau donne 25 % et le lavage 75 %. Quand les 5 bandages ou les 2 bottes sont faits, le dialogue s'ouvre donc à **33,3 %** de la barre. Confirmé en jeu : Conrad 2 l'ouvre entre 33,1 % et 34,1 % (30 décembre). La logique demande 38 % dans ces 2 niveaux.
- Conrad 2 avec le ventre et la queue n'est plus accepté (APWorld 0.1.14). Ces 2 zones contiennent 30,9 % de la saleté. La barre arrivait à 38,8 % seulement avec le débordement.
- **[À tester]** Conrad 1 a peut-être la même règle avec les branches. La logique garde 53 % pour ce niveau.
- La barre du jeu suit la **force** de la saleté, pas seulement le nombre de texels. Exemple : les pattes de Ryan 3 ont 52,9 % des texels, mais 60,4 % de la force. Le log montre une barre à 60,3 %.
- La logique demande des zones qui contiennent au moins **53 %** de la force de la saleté du niveau (APWorld 0.1.13, mod 0.1.16, 55 % avant) **[Proposé]**. Les relevés d'une seconde confirment la limite de 50 % : Ryan 1 entre 34,2 et 50,5 %, Ryan 2 entre 49,5 et 57,6 %, Conrad 5 entre 45,6 et 52,1 %. Près de 50 %, la barre du jeu et ce calcul ont au plus 3 points d'écart dans les logs, quand les zones sont propres.
- Une combinaison plus basse est acceptée, car le joueur l'a vue en jeu : Ryan 2 avec le ventre et la queue (53,6 %, barre à environ 52 %).
- Ces combinaisons restent refusées, car elles sont trop près de 50 % : Ryan 2 avec la tête, la queue et les pattes (52,0 %), Alexander 3 avec la tête (52,5 %), Conrad 4 avec la tête (52,9 %). Sont maintenant acceptées : Conrad 5 routes Ryan et Conrad avec les pattes (53,7 %) et Alexander 5 avec le ventre et les pattes (54,6 %). **[À tester]**
- **Compteur en direct (mod 0.1.12) :** quand le jeu affiche « BESOIN DE PARLER », le mod compte le dialogue du milieu comme possible, dans tous les niveaux. Il écrit « The dragon wants to talk » dans le log, avec les zones propres.
- Raison de la marge : le joueur ne nettoie pas une zone à 100 %. Au niveau 3, la barre était à 45 % quand la mesure donnait environ 52 %.
- Exemple, Ryan 2 : ventre et pattes suffisent (75 %).
- Tous les niveaux avec lavage sont mesurés : 5 et 7 avec le mod 0.1.3, 6 avec le log du 30 décembre 2026. Au niveau 6, le ventre suffit pour le dialogue du milieu (91 %).
- Les paliers de propreté globale demandent toujours toutes les zones sales, même les zones presque propres.
- **Règle de fin, la même pour tous les niveaux (APWorld 0.1.13, mod 0.1.16) [Proposé] :** quand il n'y a plus de savon, le jeu efface la saleté qui reste, s'il en reste 20 % ou moins. La barre doit donc arriver à **80 %**. Cela va avec la limite du jeu `allCleanThreshold` (0,2). Le sens de `lazyCleaned` (0,3) n'est pas connu.
- **Relevés, barre juste avant la fin :** Ryan 2 sans la tête 83,4 %, Alexander 1 sans le ventre environ 90 %, Alexander 2 avec le ventre seul 95,1 %, Ryan 1 95,6 % et 96,6 %. La barre passe à 100 % quand le savon arrive à 0.
- **Cas contraire :** aucun relevé ne montre une barre au-dessus de 80 %, sans savon, qui reste bloquée. Conrad 2 reste à 38,8 % puis, dans un autre lavage, à 74,9 % avec presque plus de savon (0,03 %). C'est normal sous 80 %. Aucun relevé n'existe entre 75 % et 83 %.
- **Logique :** les zones ouvertes doivent contenir au moins **83 %** de la force de la saleté du niveau. La marge est de 3 points, car le joueur ne lave pas chaque zone à 100 %.
- **Zones qui ne sont pas demandées pour finir** (`paw_unlock: grouped`) : Ryan 1 tête, ventre et queue (2,6 % ensemble), Alexander 1 tête (5,6 %), Ryan 2 tête (16,3 %) **ou** queue (5,6 %), Conrad 2 ventre (3,2 %), Alexander 2 tête et pattes (6,0 %), Alexander 3 ventre (3,6 %), Alexander 4 pattes (15,2 %) **ou** ventre (14,9 %), Ryan 5 ventre (0,1 %), Conrad 5 routes Ryan et Conrad queue (4,6 %), Conrad 5 route Ryan + Conrad pattes et queue (3,7 %), Alexander 5 tête (6,9 %).
- Avec `paw_unlock: split`, une ou plusieurs pattes peuvent aussi manquer, si toutes les zones qui manquent contiennent 17 % ou moins ensemble.
- Conrad 1 et Ryan 3 demandent toutes leurs zones. Conrad 4 demande la tête et les pattes avant.
- **Plus d'exception (APWorld 0.1.14, mod 0.1.21) :** l'éponge ne déborde plus sur une zone verrouillée. Alexander 1 demande de nouveau le ventre (24 % de la saleté) pour finir.
- **Ryan 5 sans la tête, les 3 versions (APWorld 0.1.16, mod 0.1.29) [Confirmé en jeu, 31 décembre] :** le calcul donnait 79,1 % pour les 2 pattes avant. La barre du jeu montre **82,4 %** avec le mod 0.1.28, la tête à 0 point propre sur 887 et les pattes à 100 %. Ce n'est donc pas un débordement : le calcul comptait trop de saleté sur la tête. Après le rinçage, la barre passe de 82,4 % à 100 % et le niveau se finit sans cet item. La table utilise maintenant la valeur de la barre (tête 473 au lieu de 585), et la limite de Ryan 5 est 82 %, car la valeur est exacte.
- Les autres niveaux gardent la limite de 83 %. Dans le même log, la barre et le calcul ont au plus 0,2 point d'écart pour Ryan 2, Ryan 3 et Conrad 4, avec des zones entières.
- **[À tester]** Alexander 4 sans les pattes ou sans le ventre (test C42).
- Le mod 0.1.15 écrit la barre lue juste avant la fin dans la ligne « Bar full ». Il écrit aussi la barre quand elle change de 1 point.
- **Run finie le 30 décembre (mod 0.1.6, goal atteint) :** Conrad 4 (3 routes), Ryan 5 (route Ryan) et Alexander 2 se finissent, mais le joueur avait tous les items de zone utiles. La règle sans les zones presque propres reste donc **[À tester]** pour ces niveaux. Dernières barres lues avant 100 % : 95,6 % (Conrad 2), 96,7 % (Ryan 2), 96,8 % (Alexander 2), 99,2 % (Ryan 5).
- **Deuxième run finie le 30 décembre (APWorld 0.1.9, mods 0.1.14 à 0.1.19, goal atteint à 10 niveaux) :** nouvelles barres lues juste avant 100 %, sans « Zone : Tête » : Ryan 5 route Ryan 92,5 %, Ryan 5 route Ryan + Conrad 93,8 %. La tête a débordé dans les deux cas. Aucun cas contraire à la limite de 80 %. Toujours aucun relevé entre 75 % et 83 %. Conrad 5 route Ryan + Conrad n'a pas été relancé avec la tête : l'aide du mod 0.1.20 et le blocage du débordement du mod 0.1.21 restent **[À tester]**.
- **Troisième run, 30 décembre (APWorld 0.1.14, mod 0.1.23) :** 9 niveaux finis, tous avec une zone verrouillée au début ou au moment de la fin, sauf Conrad 1 et Ryan 3. Barres lues juste avant 100 % : Alexander 4 80,8 % (sans le ventre), Ryan 1 82,1 % (sans la tête, le ventre et la queue), Conrad 2 84,0 % (sans le ventre), Ryan 5 85,4 %, 86,8 % et 89,8 %, Conrad 1 87,2 %, Alexander 3 89,6 % (sans le ventre), Ryan 3 94,6 %. La limite de 80 % du jeu est donc confirmée. Avec la table de la section 6.3, une limite de 81 % à la place de 83 % n'ouvre aucun groupe de zones en plus : la logique reste à 83 %.
- **Blocage du débordement, confirmé (mod 0.1.23) :** les zones verrouillées restent à 0 point propre dans tous les lavages, jusqu'à la fin du niveau. **Défaut vu :** la barre du jeu compte le débordement pendant un court moment. Elle monte puis redescend, de 34 points au maximum (Ryan 2 : 84,9 % puis 50,8 %). Le dialogue du milieu peut donc s'ouvrir trop tôt. Correction du mod 0.1.24 : le mod remet la saleté juste avant la mesure du jeu. Le joueur a confirmé que la barre monte et descend sans arrêt. Le mod 0.1.25 ajoute donc une protection sur la valeur elle-même : près d'une zone verrouillée, la barre monte seulement quand la nouvelle valeur reste 1 seconde. Elle descend tout de suite. Les checks et le dialogue du milieu utilisent cette valeur. **[À tester]** (C52)
- **Quatrième run, 31 décembre (APWorld 0.1.15, mods 0.1.25 à 0.1.31, objectif atteint avec 13 niveaux) :** aucune ligne d'erreur dans les logs. Barres lues juste avant 100 %, avec une zone sale verrouillée : Alexander 4 80,2 % et Alexander 3 90,8 % (sans le ventre). Aucun niveau n'a contredit la logique depuis la correction de Ryan 5. **À surveiller :** Alexander 4 sans le ventre passe avec peu de marge (80,8 % puis 80,2 %, limite du jeu 80 %). Barre : aucune baisse dans les relevés, mais le log lit la barre une fois toutes les 10 secondes. Le joueur confirme : aucun saut vu.
- **Compteur en direct (mod 0.1.9) :** quand la barre du jeu est pleine, le mod compte « Terminé » et « Dialogue de fin » comme possibles, dans tous les niveaux.
- Une run créée avec l'APWorld 0.1.4 garde l'ancienne logique. Elle marche avec les mods 0.1.4 et suivants, car les identifiants n'ont pas changé.

### 7.3 Début de partie [Décidé]

`start_with_nothing` choisit seulement si le joueur commence avec l'équipement de base. Cette option n'a aucun lien avec les dragons ni avec les zones.

| `start_with_nothing` | Équipement au départ |
|---|---|
| `false` (par défaut) | Éponge, seau, pistolet à eau, robinet, bouton du portail, jukebox |
| `true` (run difficile) | Aucun. Ces objets sont des items à recevoir |

- `true` est un choix volontaire pour une run difficile. Le début lent est normal : il faut l'éponge, le seau et une zone avant le premier lavage.
- **Bouton du portail :** confirmé en jeu, le dragon entre seulement quand le joueur ouvre le portail. Sans cet item, le dragon reste dehors. Les positions, le toucher et le lavage sont alors impossibles.
- **Jukebox :** sans cet item, le joueur ne peut pas changer la musique.
- **Robinet :** sans cet item, le seau se remplit seulement avec le pistolet à eau.
- **Seau vide sans source d'eau [Décidé, idée du joueur] :** le jeu remplit le seau à moitié au début de chaque niveau. Si le joueur n'a ni le robinet ni le pistolet à eau, le mod AP met le seau à 0 au début du niveau. Ainsi, le lavage demande vraiment une source d'eau, comme le dit la logique.
  - Champ trouvé (niveau 13) : `ToolModelBucket.fillAmount` vaut 0.5 au début. L'affichage suit `BucketWaterLevel.fillAmountTarget`. Le mod met les deux à 0.
  - L'éponge commence sèche (`ToolModelSponge.fillAmount` = 0). Le mod n'a pas besoin de la vider.
  - Confirmé (niveau 13) : un jet du pistolet à eau dans le seau le remplit de 0.5 à 1, sans le robinet.
  - Dès que le joueur reçoit une des deux sources, le mod ne vide plus rien.
- Avec `sponge_unlock: per_dragon` et `false`, le joueur reçoit les 3 éponges au départ.
- Les autres outils sont toujours des items : escabeau, pied-de-biche, trousse de soins, poubelle, support.
- Les zones sont toujours des items. Aucune n'est donnée au départ, dans les deux cas.

Checks accessibles au départ, avec `start_with_nothing: false` et `pose_checks: once` :

| Check | Ryan | Conrad | Alexander |
|---|---|---|---|
| Premier niveau lancé et introduction | 2 | 2 | 2 |
| Positions, avec « Make Alexander Sit » | 7 | 6 | 7 |
| Parties du dragon à toucher | 7 | 7 | 7 |
| Cœur et visage arrosé | 2 | 2 | 2 |
| Musique et bouton du portail | 2 | 2 | 2 |
| Prises | 9 | 9 | 9 |
| **Total** | **29** | **28** | **29** |

Au premier niveau, Conrad refuse de baisser la tête, et Alexander refuse de se mettre sur le dos (vérifié en jeu). Ryan fait les 7 positions.

Avec `start_with_nothing: true`, il reste **5** checks : le premier niveau lancé, l'introduction, et les 3 prises avec la main.

### 7.4 Départ avec `start_with_nothing: true`

**[Décidé] : choix A, aucune sécurité pour l'instant.** Si les générations en solo échouent trop souvent pendant les tests, on passe au choix B.

**Mesure (APWorld 0.1.7) :**

| Partie | Échecs |
|---|---|
| Solo, `true`, autres options par défaut | 0 sur 300 |
| Solo, `true`, autres options au hasard | 0 sur 300 |
| 3 joueurs Drag'n Wash, `true` | 0 sur 100 |
| `false` ou hasard, solo et 3 joueurs | 0 sur 1100 |

Avec 5 checks au départ, Archipelago peut échouer à placer les items. Choix possibles :

| Choix | Effet |
|---|---|
| A. Aucune sécurité | Fidèle à la run difficile. Échecs fréquents en solo |
| B. Le bouton du portail est placé tôt (`early_items`) | Le joueur le reçoit vite. Les checks de départ s'ouvrent ensuite |
| C. Le bouton du portail est toujours donné | Le plus sûr. Un item de moins à attendre |

---

## 8. Menu Archipelago [Décidé]

```
 ARCHIPELAGO            Connecté : Joueur

 Ryan        [1 ✓] [2 ●] [3 ○] [4 🔒] [5 🔒]
 Conrad      [1 ●] [2 🔒] [3 🔒] [4 🔒] [5 🔒]
 Alexander   [1 🔒] [2 🔒] [3 🔒] [4 🔒] [5 🔒]

 Conrad 5 : [14-1 Ryan 🔒] [14-2 Conrad ●] [14-3 Ryan + Conrad 🔒]

 Objectif : 6 / 10 niveaux
 Ryan 2 : 4 / 12 checks. Manque : zone Queue

 [Options]  [Déconnexion]  [Quitter]
```

| Case | Sens |
|---|---|
| 🔒 | Pas encore reçu |
| ○ | Ouvert, aucun check possible maintenant |
| ● | Ouvert, avec des checks possibles |
| ✓ | Tous les checks sont faits |

Comportement :

1. Avant la connexion, le menu normal a un bouton « Archipelago » en plus.
2. Après la connexion, « Nouvelle partie » et « Charger » disparaissent.
3. À la fin d'un niveau, le joueur revient à ce menu.
   - Dans le jeu de base, le niveau suivant commence tout seul (vu en test). Notre mod doit donc arrêter le jeu à l'état `WalkingToExit`, avant le chargement du niveau suivant.
   - Le jeu de base ne permet pas de rejouer un ancien niveau. Notre menu doit donc lancer lui-même le niveau choisi, avec `currentLevel` et `StartCurrentLevel()`. **[À tester]**
4. Un item reçu ouvre sa case tout de suite, avec un message.
5. Le joueur choisit la version de route de chaque niveau dans le menu (8.3). Ce choix remplace les choix faits dans les dialogues.
6. Si la connexion est perdue, le joueur continue. Les checks partent au retour du serveur.
7. Un niveau terminé porte la marque « FINI » (« COMPLETED » en anglais), même s'il reste des checks (mod 0.1.17) **[Décidé, demande du joueur]**. Le texte est blanc sur un fond magenta, une couleur que les autres états n'utilisent pas. Chaque version de route a sa propre marque. Elle vient du check « Completed » de la run, donc elle reste après un redémarrage. Affichage confirmé en jeu.
8. En haut à droite, le menu montre 2 compteurs pour toute la run : les checks faits sur le total, et les checks possibles maintenant (mod 0.1.19) **[Décidé, demande du joueur]**. Le total vient du serveur. Un check commun à plusieurs niveaux compte une seule fois.

### 8.3 Versions de route des niveaux [Décidé, idée du joueur]

Certains niveaux changent selon la route de l'histoire. Exemples vus en jeu :

- niveau 11, route Ryan + Conrad : `DragonConrad_4_11_MET_RYAN`, salutation d'amitié, scène `SexSceneRyanConrad` à la fin ;
- niveau 14 : `DragonConrad_5_FORK`, dialogue unique à la route, saleté intime sur la route Ryan + Conrad.

Le sélecteur de niveau montre une case par version :

| Case | Route | Exemple de contenu |
|---|---|---|
| 14-1 | Ryan | Version de la route Ryan |
| 14-2 | Conrad | Le joueur a un rendez-vous avec Conrad (souvenir) |
| 14-3 | Ryan + Conrad | Conrad avec Ryan, saleté intime |

Règles :

1. Une version s'ouvre avec l'item du niveau **et** l'item de sa route (« Unlock Story Ryan », etc.).
2. Le mod met les drapeaux de l'histoire de cette version avant le lancement (`LevelConfiguration.setFlags`).
3. Avec `adult_content: false`, les versions avec du contenu adulte obligatoire sont retirées de la génération. Leurs checks n'existent pas. C'est plus simple que de couper le contenu dans le niveau.
4. Si toutes les versions d'une route sont retirées, l'item de cette route est retiré aussi.

**Comment le jeu fait les versions (vu avec DnW AP Probe 0.1.12) :**

- La liste des niveaux (`LevelFlow`) a **15 niveaux seulement**. Il n'y a pas de fichier de niveau à part pour chaque route.
- La version vient des **drapeaux de l'histoire**. Le même niveau lit les drapeaux et change ses dialogues, ses scènes et sa saleté.
- Drapeaux de route vus : `has_talked_to_ryan`, `suggested_ryan_to_conrad`, `ryan_conrad_romanced`, `ryan_conrad_sex_scene`, `finished_watching_conrad_ryan_sex_scene`, `alexander_romanced`, `alexander_sex_scene`, `finished_watching_alexander_sex_scene`.
- **Conséquence pour le mod :** pour lancer une version, il met les drapeaux de sa route avec `Flags.Set`, puis lance le niveau. **[À tester]** avec un mod qui écrit.
- **Choix de route (confirmés) :** fin du niveau 8, choix du **haut** = `suggested_ryan_to_conrad` vrai (ouvre la romance Ryan seul ou Ryan + Conrad). Choix du **bas** = `suggested_ryan_to_conrad` faux (route Conrad). Fin du niveau 10 : le choix 2 arrive dans le dialogue `ryan_food_dialogue` **après le 3e aliment donné**, quel qu'il soit. Route Conrad : choix du **bas** = `conrad_romanced`. Fin du niveau 10, choix du **bas** = `ryan_romanced` (romance Ryan). Le choix du niveau 8 est dans le dialogue de fin du niveau (`Conrad_Outro_3`).

**Comparaison des versions : route Ryan + Conrad / route Ryan** (saleté de départ, en texels, mesurée par DnW AP Probe) :

| Niveau | Route Ryan + Conrad | Route Ryan | Même saleté ? | Autres différences |
|---|---|---|---|---|
| 11 | non mesurée | Tête 1858, pattes avant 691 / 856 (identique sur la route Conrad) | Oui (Ryan = Conrad) | Salutation d'amitié (`conrad_dapup`) **sur les deux routes**. Scène `SexSceneRyanConrad` seulement sur Ryan + Conrad |
| 12 | non mesurée | Tête 432, corps 90, patte avant G 94 (identique sur la route Conrad) | Oui (Ryan = Conrad) | Aucun dialogue propre à une route |
| 13 | Tête 887, corps 9, pattes avant 1738 / 1785 | identique (Conrad aussi) | **Oui** (3 routes) | Scène `SexScene1` après le niveau sur la route Ryan seulement |
| 14 | Tête 860, queue 1, pattes avant 67 / 10, **intime 1614** | Tête 893, queue 106, 4 pattes (225 / 223 / 214 / 213), pas d'intime (identique sur la route Conrad) | **Non** (Ryan = Conrad ≠ Ryan + Conrad) | Dialogue propre à la route |
| 15 | 8 zones (tête 328 … intime 86) | identique (Conrad aussi) | **Oui** (3 routes) | Choix de romance Alexander et scène `SexScene2` seulement sur Ryan + Conrad. Route Ryan : générique direct |

**Versions réelles, d'après les dialogues du jeu (confirmé par le joueur) [Décidé] :** chaque nœud de dialogue Yarn dépend, ou non, des drapeaux de route.

| Niveau | Nœuds qui dépendent de la route | Versions | Cases dans le sélecteur |
|---|---|---|---|
| 8 | Aucun (le choix 1 est dans `Conrad_Outro_3`) | 1 | 8 |
| 10 | Aucun (dialogues selon `$food_number`, le choix 2 est dedans) | 1 | 10 |
| 11 | `Conrad_4_*_Romanced` (progrès) et `Conrad_Outro_4_*_Romanced` (fin) | 3 : Ryan, Conrad, Ryan + Conrad | 11-1, 11-2, 11-3 |
| 12 | **Aucun** | 1 | 12 (fusionné) |
| 13 | `Ryan_5_intro_ryan_romanced`, `Ryan_5_Required_*`, `Ryan_5_Outro_*` | 3 | 13-1, 13-2, 13-3 |
| 14 | `Conrad_5_intro_*`, `Conrad_5_required_*`, `Conrad_5_outro_*` | 3 | 14-1, 14-2, 14-3 |
| 15 | `Alexander_5_romance_route` seulement si `$ryan_conrad_romanced` | 2 : Ryan + Conrad (avec le choix de romance Alexander), et Ryan / Conrad (fusionnés) | 15-1/2, 15-3 |

**Dialogue du milieu d'Alexander 5 (route Ryan + Conrad) (mod 0.1.31) [Confirmé en jeu] (C62) :** le jeu lance `Alexander_5_romance_route`, sans `Alexander_5_required` visible. Le mod cherchait seulement « required » dans le nom, donc « Middle Dialogue » ne partait pas. Il accepte maintenant aussi ce nom. Dans les relevés, les autres niveaux avec ce check ont un nom avec « required ».

Total pour les niveaux 11 à 15 : **12 cases** au lieu de 5 (7 en plus). La saleté confirme : les niveaux 13 et 15 ont la même saleté sur deux routes, mais leurs dialogues changent (sauf 15 entre Ryan et Conrad). Les totaux de 6.5 comptent ces 7 cases.

**Noms anglais des cases [Décidé, à relire] :** `Conrad 4 (Ryan Route)`, `Conrad 4 (Conrad Route)`, `Conrad 4 (Ryan + Conrad Route)`, et la même forme pour Ryan 5 et Conrad 5. Pour le niveau 15 : `Alexander 5 (Ryan/Conrad Route)` et `Alexander 5 (Ryan + Conrad Route)`.

**Route Conrad, confirmée par le joueur (niveaux 13 à 15) :**
- Niveau 13 : dialogues `Ryan_5_Required_conrad_romanced` et `Ryan_5_Outro_conrad_romanced`. Pas de scène après le niveau. Toutes les positions acceptées. Visage arrosé : `Sputter` et `ShakeWater` (comme Conrad).
- Niveau 14 : dialogues `Conrad_5_intro_conrad_romanced`, `Conrad_5_required_conrad_romanced`, `Conrad_5_outro_conrad_romanced`. Le support réutilise le dialogue `Conrad_4_Mount_Start` / `Conrad_4_Mount_Finish` (nom du niveau 11). Finition : `Conrad_5_JerkOff_Start`, `Conrad_5_Cum`. Toutes les positions acceptées. Scène `SexScene3` après le niveau.
- Niveau 15 : dialogues `Alexander_5_intro`, `Alexander_5_required`, `Alexander_5_Outro` (sans suffixe de route). Pas de choix de romance. Toutes les positions acceptées. Générique direct, sans scène.
- **Conséquence pour les checks de dialogue :** le mod ne doit pas déduire le niveau du nom d'un dialogue (exemple : `Conrad_4_Mount_Start` au niveau 14). Il utilise le numéro du niveau en cours (`WalkNWashSceneState.currentLevel`).

**Drapeaux de la route Conrad :** `conrad_romanced`, `conrad_sex_scene`, `finished_watching_conrad_sex_scene`. Le jeu a 4 scènes de fin : `ryan`, `conrad`, `ryan_conrad`, `alexander` (variables `$..._sexscene_loops`).

**Contenu adulte par niveau (confirmé par le joueur) :** les dialogues `*_jerk_off_no` et `*_mount_no` disent que le dragon refuse.
- Finition à la main possible : niveaux 2 (Conrad 1), 8, 9, 10, 11 à 15. Refusée : 1, 3, 4, 5, 6, 7.
- Support possible : niveaux 8, 10, 11 à 15 (le niveau 14 réutilise les dialogues `Conrad_4_Mount_*`). Refusé : 1 à 7, 9.
- **Conséquence pour les doublons :** les noms de niveau ne suffisent pas. Il faut jouer chaque route et comparer dialogues, saleté et scènes. Les drapeaux des autres routes restent à trouver.

**Checks par version [Décidé : choix B] :**

1. Chaque version a ses propres checks : lancé, terminé, dialogues, propreté, finition et support. Les positions et le toucher comptent une fois par run (6.2).
2. Le système vaut pour **chaque niveau où la route change quelque chose**, pas seulement le niveau 14.
3. **Fusion des doublons :** si deux versions d'un niveau sont identiques (même fichier de niveau, mêmes dialogues, même saleté), elles forment une seule case. Elle s'ouvre avec l'une ou l'autre des routes concernées.
4. Un niveau que la route ne change pas garde une seule case, comme avant.
5. Pour finir tous les checks, il faut jouer chaque route.

**Effet sur les totaux :** fait, voir 6.5.

Méthode pour trouver les doublons :

1. Lire `LevelFlow.levels` : un nom de niveau différent veut dire une version différente.
2. Comparer `dialogIntro`, `dialogOutro`, `setFlags` et `levelEvaluationType`.
3. Comparer la saleté : même zones sales, même tâches.
4. Si tout est pareil, fusionner.

### 8.1 Zone bloquée en jeu [Décidé]

1. L'éponge ne nettoie pas une zone que le joueur n'a pas reçue.
2. Un message court dit quel item manque, par exemple « Zone Queue manquante ».
3. La zone est grisée sur le dragon (mod 0.1.23). Vu en jeu sur Conrad (mod 0.1.25) : seules les zones ouvertes gardent leur couleur, mais le gris paraît rose-beige clair. Le joueur demande un gris plus foncé **[Décidé]**. Le mod 0.1.26 utilise un gris foncé et garde seulement 3 % de la couleur normale, au lieu de 20 %. **[À tester]** (C55) Le mod peint les zones verrouillées en gris dans une copie de la texture de couleur du dragon. La lumière et la saleté du jeu restent normales. L'idée de changer cette texture vient du mod Recolor de KrazenLabs (licence MIT), le code est le nôtre. Si la texture ne peut pas être changée, le mod affiche une deuxième peau grise à 3 mm au-dessus du corps (méthode du mod 0.1.22). Le gris est visible quand le dragon va au lavage et pendant le lavage. Il disparaît quand la barre est pleine. Le réglage `GreyLockedZones` l'arrête.
4. La zone redevient normale dès que l'item arrive.

### 8.2 Fenêtre Archipelago en jeu [Décidé]

Le joueur n'a pas besoin de garder le client texte ouvert. La fenêtre permet de :

- Lire les messages du serveur : items envoyés, items reçus, chat
- Écrire un message
- Demander un indice (`!hint`)
- Voir l'état de la connexion

La touche d'ouverture est réglable. Les touches du jeu sont bloquées pendant que le joueur écrit.

Dans le mod client, la touche est F1. Le jeu est en pause quand la fenêtre est ouverte. La caméra s'arrête aussi, même si la souris bouge pendant l'appui sur F1 (mod 0.1.5). **Confirmé en jeu (30 décembre).**

**Liste des checks restants [Décidé, demande du joueur] :** pendant un niveau, la fenêtre montre à gauche le nom de chaque check restant. Les checks possibles maintenant sont en jaune et en premier. Les autres sont en gris. Les items qui manquent sont au-dessus.

**Toujours à l'écran [Décidé, demande du joueur] :**

| Place | Contenu |
|---|---|
| En bas à gauche | Messages de la run, en lecture seule : items envoyés, items reçus, chat. 8 lignes par défaut |
| En haut à droite, pendant un niveau | Nombre de checks restants dans ce niveau. Dessous : nombre de checks possibles maintenant |

Le compteur contient les checks du niveau, et aussi les checks de la run et du dragon que ce niveau permet. Deux réglages permettent de cacher ces éléments : `ShowLog` et `ShowCounter`.

**Pourcentage de propreté [Décidé, demande du joueur] (mod 0.1.13) :** le mod affiche le pourcentage à droite dans la barre « PROPRE ». C'est la valeur de la barre du jeu, pas la mesure du mod par zone. Les deux peuvent différer. Réglage : `ShowCleanPercent`. Affichage confirmé en jeu. Le jeu cache la barre en la déplaçant au-dessus de l'écran. Depuis le mod 0.1.18, le texte suit la place de la barre et disparaît avec elle **[À tester]**.

**Jeu en arrière-plan [Décidé, demande du joueur] (mod 0.1.13) :** le jeu continue quand sa fenêtre perd le focus (`Application.runInBackground`). La liste des classes du jeu ne contient aucune fonction de pause à la perte du focus. Réglage : `RunInBackground`. **[À tester]**

**Outil temporaire de mesure [Décidé, demande du joueur] (mod 0.1.13) :** le bouton « Mesurer la saleté » du menu Archipelago charge les 20 cases avec lavage, une par une. Il ne demande aucun item. Il n'envoie aucun check et ne change pas la run. Il écrit `dirt-data.txt` : saleté de chaque zone, force, surface, position et couleur de chaque tache. Pendant un lavage normal, le même fichier reçoit la barre et la propreté de chaque zone. **[À tester]** Avant la publication : supprimer `src/Game/Measure.cs` et `src/Game/MeasureBody.cs`, puis les lignes marquées `// Measure`.

---

## 9. Sauvegardes [Décidé]

### 9.1 Une sauvegarde par partie

Nom : `AP_<seed>_<slot>`

Le slot est nécessaire, car deux joueurs du même multiworld ont la même seed.

1. À la connexion, le mod lit la seed et le slot.
2. Il reprend la sauvegarde, ou la crée.
3. Il redemande au serveur les items reçus et les checks faits. Le serveur a toujours raison.
4. La sauvegarde normale du joueur n'est jamais touchée.

### 9.2 Reprise d'un niveau

**Fait connu (jeu de base) :** le jeu ne garde pas la saleté. Si le joueur quitte pendant un niveau, le niveau recommence à 0, avant l'arrivée du dragon. Le seau revient aussi à moitié plein. Vu par le joueur et confirmé par DnW AP Probe (Ryan 3). **[Décidé : choix B pour la première version]** : un niveau quitté recommence à 0, comme dans le jeu de base. Les checks déjà envoyés restent acquis. La reprise avec la saleté gardée (ci-dessous) est une idée pour une version future.

Le joueur peut quitter un niveau, en lancer un autre, puis reprendre le premier au même point.

Données à garder pour **chaque** niveau :

- Saleté et savon de chaque zone
- Objets et outils
- Avancée des dialogues
- Meilleur pourcentage

Règles :

1. Le menu pause a un bouton « Retour au menu Archipelago ».
2. Un message apparaît quand il ne reste plus de check possible.
3. Le menu propose « Reprendre » ou « Recommencer ».
4. Quitter pendant un dialogue reprend au début de ce dialogue.

---

## 10. Contenu adulte

### 10.1 `adult_content: false` [Décidé]

| Élément | Résultat |
|---|---|
| Niveau 8 | Retiré |
| Checks et items adultes | Retirés |
| Interactions adultes | Bloquées par le mod |
| Scènes de romance | Passées par le mod. La fin compte quand même |
| Modèles des dragons | Parties intimes cachées |
| Dialogues adultes | Coupés ou remplacés |

**Partie sans le niveau 8 (test A6, route Ryan) :** les niveaux 10 à 15 se finissent avec tous les drapeaux du niveau 8 à faux et la censure active. Le générique arrive après le niveau 15. Aucun blocage.

**Scène après le niveau 13 (`SexScene1`) :** `EndSexScene()` la passe, `finished_watching_ryan_sex_scene` devient vrai, et le niveau 14 se charge. Le mod de test attend 1,5 s avant l'appel. Le mod client doit cacher l'écran pendant ce temps **[Proposé]**.

**Dialogue du milieu, niveau 12 (Alexander 4) :** vers 50 % de propreté, Alexander demande le support (nœud `Alexander_4_required`). Le support n'est pas obligatoire. Avec `adult_content: false`, le mod doit censurer cette demande **[Décidé, idée du joueur]**. Le filtre par nom de nœud du mod de test ne la voit pas, car le nom ne contient aucun mot adulte. Technique **[Proposé]** : garder le nœud, car le check du milieu en dépend, et remplacer seulement les phrases sur le support. Phrases exactes : **[À tester]**. Les autres nœuds `*_required` sont aussi à relire. Phrases trouvées dans le log : 2, 3 et 9 du dialogue. **État du mod 0.1.5 :** le mod remplace ces 3 phrases par une demande de musique (`censor/Alexander_4_required/` dans `lang/`) **[À tester]**. Il choisit les phrases par leur numéro.

**Dialogue de Conrad sur la « finition spéciale » [Décidé, idée du joueur] :** Conrad en parle au milieu de Conrad 1 (nœud `Conrad_required_1`). À la fin du niveau, il demande un chevalet (nœud `Conrad_Outro_1`). Avec `adult_content: false`, le mod 0.1.7 remplace toutes les phrases et tous les choix de ces 2 dialogues **[À tester]**. Conrad parle alors de ses griffes et d'une serviette. Les 2 dialogues restent, car des checks en dépendent.

**Autres phrases censurées (mod 0.1.10) [Proposé] :** trouvées dans le log du 30 décembre, avec `adult_content: false`. **[À tester]**

| Niveau | Dialogue | Phrase du jeu | Remplacement |
|---|---|---|---|
| 11, les 3 routes | `Conrad_Intro_4` | Conrad demande le chevalet | Il demande un peu de musique |
| 11, route Ryan + Conrad | `Conrad_Intro_4` | Il veut « s'entraîner » pour Ryan | Il veut être impeccable pour Ryan |
| 10 | `ryan_food_dialogue` | Un choix du joueur sur Conrad | « SUPER drôle » |
| 10 | `Ryan_ham_dialog` | Un choix du joueur sur l'os | « impressionnant » |

Ces dialogues gardent leurs autres phrases. Le mod cherche un mot dans la phrase (`word1`), puis met le texte `text1`. Les mots sont en français et en anglais. Les mots anglais ne sont pas vérifiés en jeu. Aucune autre phrase à censurer dans Conrad 2, Conrad 4 (milieu et fin), Ryan 2, Ryan 3, Alexander 2 et Ryan 5 (route Ryan), pour les réponses choisies.

Technique : les textes sont dans `lang/`, sous le nom `censor/<dialogue>/<numéro>`. Le nom `other` sert pour toute autre phrase, car une autre réponse du joueur peut changer le numéro des phrases. Le mod écrit toujours les phrases et les choix du jeu dans son log (`Line … of …` et `Choice in …`), pour trouver d'autres phrases à censurer.

### 10.2 Cacher les parties intimes [À tester]

**Conrad (vu en jeu, mod 0.1.3) :** les os réduits à 0,01 laissent un trou dans le bassin. Le mod 0.1.5 crée une copie du modèle et ferme le trou avec une surface plate (`MeshCap.cs`). Le calcul marche sur des formes de test. **Confirmé en jeu (30 décembre) :** Conrad n'a plus de trou.

Un mod sandbox existant permet de réduire ces parties jusqu'à 0.4. Le réglage existe donc déjà. Essais à faire, dans cet ordre :

1. **Descendre sous 0.4, jusqu'à 0.** La limite vient peut-être seulement de l'interface du mod sandbox.
2. **Cacher la pièce**, si c'est un objet séparé du corps.
3. **Mettre la forme à zéro**, si le modèle a un réglage prévu pour cela.
4. **Remplacer le modèle** par une version modifiée. C'est le dernier recours.

À vérifier pendant l'essai 1 :

- Reste-t-il un trou, un point ou une ombre sur le corps ?
- La physique devient-elle instable à 0 ? Si oui, essayer 0.01.
- Une animation remet-elle la taille normale ?
- Les zones de contact sont-elles aussi désactivées ?
- La saleté de cette partie compte-t-elle dans le pourcentage ? Si oui, le 100 % peut devenir impossible.

Os des parties intimes, lus par DnW AP Probe. Réduire ces os est une piste pour les cacher :

| Dragon | Os |
|---|---|
| Ryan | `c_tail_00_dupli_001.x` et la chaîne `spline_twist_01.x` à `_07.x` (le jeu y met un déclencheur `boner trigger`). Testicules probables : `c_tail_00.l`, `c_tail_01.l`, `c_tail_00.r`, `c_tail_01.r` |
| Conrad | `Dick`, `Dick.001` à `Dick.005`, `Balls`, `Ball.L`, `Ball.R` |
| Alexander | `Sheathe.x`, `Dick.x.001` à `.004`, `Dick.x.head`, `Balls.x`, `Balls.l`, `Balls.r` (et leurs `.001`) |

#### Méthode pour le mod sandbox [Décidé]

On regarde d'abord comment il change la taille, puis on choisit :

| Ce que l'on trouve | Ce que l'on fait |
|---|---|
| Il utilise une fonction ou un réglage du jeu | On utilise la même fonction du jeu, avec notre propre code |
| Il change directement le modèle avec Unity (os, forme, objet) | On écrit notre propre version |
| Il a son propre système, difficile à refaire | Le mod sandbox devient un prérequis, indiqué dans le setup guide |

Règles :

1. On ne copie pas son code, même en partie, sans l'accord de l'auteur.
2. S'il devient un prérequis, on donne un lien vers sa page officielle. On ne met pas son fichier dans notre zip.
3. Le prérequis vaut seulement pour `adult_content: false`. Le `mod.json` le déclare comme dépendance facultative (`"optional": true`).
4. Si le mod manque, le plugin affiche un message clair avant de lancer la partie.
5. Le setup guide indique la version testée. Confirmé par l'auteur du projet : le mod sandbox marche avec le DnW Mod Loader.
6. On crédite l'auteur dans les trois cas.

### 10.3 Noms censurés [Décidé]

| `censored_names: true` | `censored_names: false` |
|---|---|
| Confiance progressive | Excitation progressive |
| Support | Chevalet |
| Accessoire du support | Gaine du chevalet |
| Conrad 4 - Bonus | Conrad 4 - Finition spéciale |
| Conrad 4 - Support utilisé | Conrad 4 - Chevalet utilisé |

Archipelago demande une liste de noms fixe par jeu. Les deux versions existent donc, avec deux identifiants différents. Le YAML choisit celle qui entre dans la partie.

---

## 11. DeathLink [Décidé]

- Réception seule : le joueur n'envoie jamais de mort.
- Quand une mort arrive, le joueur retourne à son point de départ.

---

## 12. Technique

### 12.1 Mod du jeu

- **Chargeur : DnW Mod Loader [Décidé].** C'est le plus simple pour les joueurs.
- **Forme : mod natif [Décidé]**, avec un fichier `mod.json` et une classe `Mod`. Il ne passe pas par la couche de compatibilité BepInEx.
- Bibliothèques : Harmony, fourni par le chargeur, et `Archipelago.MultiClient.Net`.
- Le chargeur utilise le `Newtonsoft.Json.dll` du jeu. `Archipelago.MultiClient.Net` en a aussi besoin. **Confirmé en jeu (mod 0.1.0) :** les versions vont ensemble, et la connexion marche. Version choisie : `Archipelago.MultiClient.Net` 6.7.1, net45.
- **Connexion compressée (mod 0.1.11) [Décidé, demande du joueur] :** le protocole Archipelago demande la compression `permessage-deflate`. Une connexion sans compression peut s'arrêter de marcher dans une version future du serveur. `Archipelago.MultiClient.Net` a la compression seulement pour .NET 6, pas pour le Mono de Unity. Le mod a donc sa propre connexion (`src/Core/CompressedSocket.cs`), sans nouvelle bibliothèque. Il lit les messages compressés du serveur. Il envoie ses messages courts sans compression, ce que le standard permet (RFC 7692). Si la connexion compressée échoue, le mod prend celle de la bibliothèque. Le log dit laquelle est utilisée (ligne « Connection: »). Testé avec un serveur 0.6.8 sans le jeu, avec et sans TLS. En jeu : **[À tester]**
- **Lancement d'un niveau [Proposé] :** le mod met les drapeaux de l'histoire, donne au jeu une sauvegarde temporaire, puis charge `PlayGame`. Si le niveau n'est pas le bon, il utilise la méthode du mod de test : `SetLevel(n − 2)`, puis `SkipLevel()`.
- **Fin d'un niveau [Proposé] :** le mod laisse `NextLevel()` choisir la scène de romance. Il bloque ensuite le niveau suivant et revient au menu.
- **Sauvegarde de la run :** fichier `AP_<seed>_<slot>.json` dans le dossier `Archipelago`, à côté des sauvegardes du jeu. Le mod bloque `SaveManager.Save`, `DeleteSave`, `Flags.Save` et `_ForceSave` pendant une run.
- **Niveau 8 [Proposé] :** le niveau utilise les 2 caisses du jeu. Le mod les ouvre seul quand le joueur a le support. Les 2 checks de caisse se font dans les autres niveaux.
- **Mod de test :** il faut le désactiver. Il utilise la même touche F1 et les mêmes objets.
- Le Drag'n Wash ModFramework n'est pas un prérequis **[Décidé]**. Il est fait pour BepInEx. Notre mod lit lui-même les sauvegardes, les drapeaux et les dialogues.

### 12.2 Identifiants des checks [Décidé]

Les identifiants sont fixes, même pour les checks inutilisés. Le code est dans `APWorld/dragnwash/locations.py`.

```
propreté = case × 1000 + zone × 100 + (pourcentage − 1)
```

- `zone` : 0 = global, 1 = tête, 3 = ventre, 4 = pattes groupées, 5 = queue, 6 à 9 = chaque patte (2 = ailes, retiré)
- « Tail Clean » est le palier 100 % de la zone. Il n'a pas d'autre nom.

| `case` | Niveau | | `case` | Niveau |
|---|---|---|---|---|
| 1 à 10 | Niveaux 1 à 10 | | 17 | 13-3 |
| 11 | 11-1 | | 18 | 14-1 |
| 12 | 11-2 | | 19 | 14-2 |
| 13 | 11-3 | | 20 | 14-3 |
| 14 | 12 | | 21 | 15-1/2 |
| 15 | 13-1 | | 22 | 15-3 |
| 16 | 13-2 | | 23 à 29 | Libres |

| Plage | Checks |
|---|---|
| 1000 à 29999 | Propreté |
| 30000 + case × 100 | Lancé, terminé, dialogues, finition, support. Tâches à partir de + 50. Options `per_level` : positions + 10, assis + 17, cœur + 18, visage + 19, toucher + 20, musique + 27, prises + 30 |
| 40000 | Checks de la run : musique, portail, caisses, plume, assis, prise, positions `once` |
| 41000, 42000, 43000 | Ryan, Conrad, Alexander : positions, toucher, cœur, visage, zone intime |

### 12.3 Mods conseillés

Ces mods ne sont pas obligatoires. Le mod Archipelago doit marcher sans eux.

| Mod | Pourquoi | Lien | Version testée |
|---|---|---|---|
| DragNWashLocalization (TomXV) | Traduit le jeu. Notre mod prend la même langue (voir 12.5) | [Dépôt](https://github.com/TomXV/dragnwash-localization) | Marche avec le DnW Mod Loader. Version à noter |
| Kobold Vision (KrazenLabs) | La touche V met en surbrillance la saleté et le savon oubliés, pendant quelques secondes. Très utile pour les checks de propreté | [Dépôt](https://github.com/KrazenLabs/dnw-koboldvision-mod), installation avec le [DnW Mod Manager](https://github.com/KrazenLabs/dnw-modmanager) | [à tester], version 1.2.0 ou plus |

Règles :

1. Le setup guide donne un lien vers la page officielle. Notre zip ne contient pas ces mods.
2. Chaque mod est testé avec une partie Archipelago avant d'être conseillé.
3. Vérifier qu'il n'envoie pas de check par erreur et qu'il n'ouvre pas une zone bloquée.

### 12.4 Installation pour les joueurs [Décidé : DnW Mod Loader]

1. Télécharger le [DnW Mod Manager](https://github.com/KrazenLabs/dnw-modmanager).
2. Installer le DnW Mod Loader depuis le manager.
3. Télécharger le `.zip` du mod Archipelago, puis l'installer avec « Install from zip... » dans le manager.
4. Installer Kobold Vision (conseillé).
5. Lancer le jeu, puis se connecter dans le menu Archipelago.

**Distribution [Décidé] :** un `.zip` publié sur la page des versions du dépôt. Il contient un dossier avec le `mod.json`, le `.dll`, les bibliothèques et le dossier `lang`. Le `.apworld` et un modèle de YAML sont publiés à côté.

Plus tard, un dépôt de mods pour le manager est possible. Il donnerait les mises à jour automatiques, mais il n'est pas nécessaire au début.

À écrire dans le setup guide :

- Ne pas garder BepInEx ou MelonLoader à côté. Le DnW Mod Loader demande de les retirer.
- Les plugins BepInEx 5 peuvent marcher avec sa couche de compatibilité. Il faut les installer avec le manager.
- Le chargeur conseille l'option de lancement `-force-d3d11`, car Direct3D 12 peut faire planter le jeu.

### 12.5 Plusieurs langues [Décidé]

Si DragNWashLocalization est présent, le mod Archipelago utilise la même langue. Le joueur n'a rien à régler.

| Situation | Langue du mod |
|---|---|
| DragNWashLocalization présent | Sa langue (`TargetLocale`), même si elle change en jeu |
| Langue pas encore traduite chez nous | Anglais |
| DragNWashLocalization absent | Anglais, ou le choix du joueur dans les réglages du mod |

**Confirmé en jeu :** DragNWashLocalization marche avec le DnW Mod Loader. Notre addon de traduction DragNWashAutoTrad y lit bien la langue choisie (français).

Méthode à reprendre :

1. Chercher `com.tomxv.dragnwash.localization` dans `Chainloader.PluginInfos`.
2. Lire son réglage `General` / `TargetLocale`.
3. Comparer la valeur pendant le jeu, pour suivre un changement de langue.

Réglage : `Language` = `auto` (par défaut), `en`, `fr`, etc.

**Textes à traduire :**

- Menu de niveaux, routes, objectif et boutons
- Messages : item reçu, check envoyé, connexion perdue, piège
- Noms des items et des checks de Drag'n Wash, seulement à l'écran

**Fichiers :** un fichier par langue dans le dossier du mod, par exemple `lang/en.json` et `lang/fr.json`. Tout le monde peut en ajouter un. Premières langues : anglais et français **[Décidé]**.

**Règles importantes :**

1. Les noms officiels dans l'`.apworld` sont en **anglais** et ne changent jamais. Les autres joueurs, les indices et le tracker les utilisent. Les noms français de ce document sont des noms de travail.
2. Le mod traduit avec l'identifiant de l'item ou du check, pas avec son nom.
3. Les items des autres jeux gardent leur nom d'origine.
4. `censored_names` vaut aussi pour les traductions.
5. Le mod ne détecte jamais un check avec le texte affiché. Il utilise le nom interne du dialogue, comme `Ryan_1_intro`. Sinon, une traduction casserait les checks.
6. DragNWashLocalization est une dépendance facultative. Le mod marche sans lui.

### 12.6 Comment le jeu garde la saleté

Lu dans le code source de Kobold Vision (licence MIT). À confirmer dans le jeu.

| Élément | Rôle |
|---|---|
| `WalkNWashSceneState.TryGetActiveDragon` | Donne le dragon présent |
| `dragon.skin` | Le corps du dragon (`SkinnedMeshRenderer`) |
| `_DirtyMap` | Image de la saleté de départ, sur le matériau |
| `_CleaningMask` | Image des endroits déjà nettoyés |
| `_RinsingMask` | Image du savon restant |
| `CleaningEvaluateBlit` | Shader du jeu qui mesure ces images |

Conséquences pour notre mod :

1. **Pourcentage :** comparer `_DirtyMap` et `_CleaningMask`. Un pourcentage précis semble possible.
2. **Zones :** je n'ai vu aucune zone dans ces images. Notre mod peut les créer : chaque point du corps est lié à un os, donc on sait s'il appartient à la tête, au ventre, à une patte ou à la queue.
3. **Reprise d'un niveau :** enregistrer `_CleaningMask` et `_RinsingMask`, puis les remettre. Il faut vérifier que l'on peut écrire dans ces images.
4. **Zone bloquée :** remettre l'ancienne image sur les zones non reçues, ou empêcher le lavage à cet endroit.

### 12.7 Piège météo et Weather Picker [Proposé]

Weather Picker change la météo du niveau. Il montre que le jeu permet de changer la météo pendant un niveau.

- On regarde comment il fait, avec la même méthode que pour le mod sandbox (voir 10.2).
- Si c'est une fonction du jeu, notre mod l'appelle avec son propre code. Weather Picker n'est alors pas un prérequis.
- **Trouvé :** le jeu a `WalkNWashSceneState.SetWeatherState(Sunny / Rainy / Night)`. Notre mod peut l'appeler lui-même. Weather Picker n'est donc pas un prérequis.
- À vérifier : la météo change-t-elle les dialogues ou la saleté ? Le piège doit seulement changer l'ambiance.

### 12.8 Ce que l'on sait déjà du code du jeu

**Liste des niveaux (`LevelFlow`, lue par DnW AP Probe 0.1.12) :**

| N° | Nom | Dragon (`dragonDescriptor`) | Tâche | Météo | Drapeaux au début | Drapeaux à la fin |
|---|---|---|---|---|---|---|
| 1 | `Ryan_1_1 (Tutorial)` | `DragonRyanA` | WASH_AND_RINSE | Sunny | `level_1` | `level_1_complete` |
| 2 | `Conrad_1_2` | `DragonConrad_1_2_Foresty` | WASH_AND_REMOVE_STICKS | Sunny | | |
| 3 | `Alexander_1_3` | `DragonAlexander_1` | WASH_AND_RINSE | Sunny | | |
| 4 | `Ryan_2_4` | `DragonRyan2_4` | WASH_AND_RINSE | Sunny | | |
| 5 | `Conrad_2_5` | `DragonConrad_3_8_BEATUP` | WASH_AND_ADD_BANDAGES | Rainy | `level_5` | `MedkitCompleted`, `level_5_complete` |
| 6 | `Alexander_2_6` | `DragonAlexanderWizardBootVariant` | WASH_AND_REMOVE_BOOTS | Night | `level_6_started` | |
| 7 | `Ryan_3_7` | `DragonRyan3_7` | WASH_AND_RINSE | Sunny | | |
| 8 | `Conrad_3_8` | `DragonConrad_2_5` | USE_MOUNT_AND_JERKOFF | Sunny | `DeliveredMountFrame` (apparition : `HasMountFrame`) | |
| 9 | `Alexander_3_9` | `DragonAlexander_3` | WASH_AND_RINSE | Sunny | | |
| 10 | `Ryan_4_10` | `DragonRyanDate` | NONE | Sunny | | `PicnicCompleted` |
| 11 | `Conrad_4_11` | `DragonConrad_4_11_MET_RYAN` | WASH_AND_RINSE | Sunny | `DapUpCutscene` | `DapUpCutsceneDone` |
| 12 | `Alexander_4_12` | `DragonAlexander_4` | WASH_AND_RINSE | Rainy | | |
| 13 | `Ryan_5_13` | `DragonRyan5_13` | WASH_AND_RINSE | Sunny | | |
| 14 | `conrad_5` | `DragonConrad_5_FORK` | WASH_AND_RINSE | Night | | |
| 15 | `Alexander_5` | `DragonAlexander_5` | WASH_AND_RINSE | Sunny | | |

Les dialogues d'intro et de fin suivent le même modèle : `Ryan_1_intro`, `Conrad_Intro_1`, `Alexander_1_intro`, etc. Le niveau 10 n'a pas de dialogue de fin.

**Réglé :** le niveau 11 utilise `DragonConrad_4_11_MET_RYAN` sur la route Ryan + Conrad et sur la route Ryan. Le nom ne dépend pas de la route.


Lu dans le code source du ModFramework Inspector (TomXV) et de Kobold Vision. À confirmer avec le mod de test.

| Élément du jeu | Rôle pour notre mod |
|---|---|
| `WalkNWashSceneState.instance` | Le niveau en cours |
| `currentLevel` | Numéro du niveau (0 = niveau 1) |
| `GetCleanPercentage()` | Valeur de la barre « PROPRE » : base des checks en % |
| `GetDragonState()` | État du dragon : il attend, il est lavé, il est sorti... Sert pour « Niveau terminé » |
| `StartCurrentLevel()` | Lance le niveau de `currentLevel` sur place : base du menu de niveaux |
| `LevelFlow.GetDragonDescriptor(n)`, `GetWeatherState(n)` | Dragon et météo de chaque niveau. La météo sert au piège météo |
| `SaveManager.Save`, `Flags.Save`, `WalkNWashSceneState.ForceSave` | Sauvegarde du jeu (noms corrigés avec la liste des classes). Notre mod doit la bloquer pendant une partie Archipelago, pour ne pas toucher la vraie sauvegarde |
| `SkipLevel()`, `SparkleClean()` | Triches du jeu. Utiles pour les tests |

**Confirmé en jeu avec DnW AP Probe** (Ryan 2, 18 décembre 2026) : `currentLevel`, `GetCleanPercentage()`, `GetDragonState()`, `GetDragonDescriptor()`, `GetWeatherState()` et `TryGetActiveDragon()` marchent. `GetCleanPercentage()` suit la barre « PROPRE ».

États du dragon, dans l'ordre d'un niveau :

| État | Moment |
|---|---|
| `WaitingToAppear` | Début du niveau |
| `WalkingToWindow` | Le dragon arrive |
| `WaitingToBeLetIn` | Il attend devant le portail |
| `WaitingOnIntroDialogue` | Dialogue d'arrivée |
| `WalkingToWash` | Le joueur a appuyé sur le bouton du portail |
| `WaitingOnBeingWashed` | Lavage |
| `WaitingOnExitButton` | Lavage fini, dialogue de fin |
| `WalkingToExit` | Le joueur a rappuyé sur le bouton : le dragon part. Le niveau suivant se charge ensuite tout seul |

Objets du jeu, vus aux clics :

| Objet | Nom dans le jeu | Check ou item lié |
|---|---|---|
| Bouton du portail | `Interactables/DoneButton` | Gate Control, « Gate Button Pressed » |
| Juke-box | `map_dynamic/jukebox/jukebox_collider` | Jukebox |
| Éponge | `Interactables/sponge_socket`, classe `ToolModelSponge` | Sponge |
| Seau (mouiller l'éponge) | `bucket_socket/Bucket/InteractableBucketWetSponger` | Bucket |
| Robinet (remplir le seau) | `Interactables/WaterSource` | Bucket Refill |
| Pistolet à eau | `Interactables/power_washer_socket`, classe `WalkNWashSplineSprayer` (`wantFire`) | Water Gun |
| Escabeau | `Interactables/FootstoolSocket` | Step Ladder |
| Établi | `map_dynamic/workbench` | Aucun pour l'instant |
| Support | classe `DragonPerformanceTriggerDragonMount`, déjà présente au niveau 4 | Mount |
| Barres « PROPRE », « SAVONNEUX »... | classe `UiProgressBar` (6 barres) | Base des checks |

Valeurs lues par DnW AP Probe 0.1.1 (Conrad 2) :

| Valeur du jeu | Ce qu'elle dit |
|---|---|
| `ToolModelBucket.fillAmount` | Eau du seau, de 0 à 1. Le niveau commence à 0,5 |
| `ToolModelSponge.fillAmount` | Eau de l'éponge, de 0 à 1. Elle baisse d'environ 0,1 par seconde de frottage. Une éponge pleine dure donc environ 10 secondes |
| Mouillage de l'éponge | L'éponge se remplit à 1. Le seau perd 0,1 × l'eau ajoutée. Une éponge vide coûte donc 0,1 au seau. Un seau plein donne 10 éponges pleines, un demi-seau en donne 5 |
| `InteractableJukebox.lastInteractTime` | Change à chaque appui sur le juke-box : base du check « musique changée » |
| Barres `UiProgressBar` | `ProgressBarClean` (PROPRE), `ProgressBarSoapy` (SAVONNEUX), `ProgressBarNeedsTalk`, `ProgressBarNeedsBandages`. Valeur : `_progressTarget`, de 0 à 1 |
| `ProgressBarNeedsTalk` | Passe à 1 quand `GetCleanPercentage()` atteint 50 %, puis à 100 % pour le dialogue de fin |

Au début d'Alexander 2 (niveau 6), `GetCleanPercentage()` vaut déjà 25 %. Cause inconnue : peut-être la tâche des bottes. **[À tester]**

Noms des corps : Ryan `DERG_BOD_NSFW` (260 os), Conrad `CONRAD_BOD_NSFW` (143 os), Alexander `ALEXANDER_BOD_NSFW` (235 os). Les pattes avant de Conrad ont des noms de pattes arrière avec `_dupli_001`.

Quand l'eau touche la zone intime de Ryan, le jeu joue `BallsClench` et une expression triste. Le jeu sait donc quelle partie l'eau touche.

L'Inspector signale un point : lancer un niveau sans les précédents ne met pas les drapeaux de l'histoire. Certains dialogues peuvent donc changer. Notre mod devra mettre les bons drapeaux selon la route choisie.

### 12.8.1 Fonctions du jeu trouvées dans la liste des classes

Source : `game-types-11-4-2026_317a98f0.txt`, écrit par DnW AP Probe. Ce sont des noms seulement, sans le code. Chaque piste reste à tester.

| Besoin du mod | Élément du jeu | Piste |
|---|---|---|
| Barre PROPRE réelle | `WalkNWashCleanEvaluate.CleanEvaluation.cleanPercentage` et `soapPercentage` | Base des checks en %. Lue par la sonde 0.1.3 |
| Saut final à 100 % | `LevelEvaluator.allCleanThreshold`, `lazyCleaned` | Seuil de l'effacement automatique |
| Tâches du niveau | `LevelConfiguration.LevelEvaluationType` : `WASH_AND_RINSE`, `WASH_AND_REMOVE_STICKS`, `WASH_AND_ADD_BANDAGES`, `WASH_AND_REMOVE_BOOTS`, `WASH_AND_JERKOFF`, `USE_MOUNT_AND_JERKOFF`, `NONE` | Confirme les tâches de 6.1. `GetCleanPercentage()` mélange lavage et tâche |
| Bandages, branches, bottes | `LevelEvaluatorWashAndBandage.BANDAGES_REQUIRED`, `...RemoveSticks.sticks`, `...RemoveBoots.boots` | Checks « Stick », « Wound », « Boot » |
| Changer de niveau | `WalkNWashSceneState.SetLevel(n)`, `StartCurrentLevel()`, `NextLevel()` | Menu Archipelago. Bloquer `NextLevel()` pour revenir au menu |
| Histoire et routes | `WalkNWash.Flags.Flags` : `Set`, `Get`, `IsSet`, `ClearAll`. `LevelConfiguration.setFlags`, `endFlags` | Mettre les bons drapeaux avant chaque niveau (routes, niveaux dans le désordre) |
| Outils bloqués | `InteractableToolEquip` : `requiredFlag`, `obtainFlag`, `placeFlag`. `Interactable.CanInteract(Tool)` | Le jeu bloque déjà des outils avec des drapeaux. Base des items d'outil |
| Support, gaine, caisses | `FlagDelivery` (`deliveryFlag`, `payloads`), `InteractableCrate.opened`, `DragonPerformanceTriggerDragonMount` | Faire apparaître les objets avec des drapeaux |
| Positions, réactions, cœur | `DragonBarker`, `DragonBarkMachine.currentBark`, `DragonBarkAnimationPlayVFX` | Le cœur est sans doute un `VisualEffect` lancé par un « bark ». Lu par la sonde 0.1.3. Vu en jeu : les barks marchent |
| Toucher | `PlapperHand.PlapEvent`, `lastPlapTime`, `plapPosition`, `plapCollider` | Checks de toucher. Lu par la sonde 0.1.3 |
| Étapes de dialogue | `DialogLineLibrary.dialogLineStartedEvent`, `_currentLineKey` | Checks de dialogue par identifiant de ligne. La sonde n'a rien lu par ces deux chemins. Piste suivante : le lecteur Yarn, comme DragNWashLocalization, qui lit déjà les identifiants (`line:933efa6d`) |
| Finition (adulte) | `WalkNWashDragonBoner.cummed`, `GetCumProgress()` | Check « Special Finish » |
| Saleté à garder | `WalkNWashMaskGenerator.GetMask(Renderer)`, `WalkNWashCleanState.CleanStateQuery` (`CleaningMask`, `RinsingMask`, `DirtyMask`) | Test 1 : reprise d'un niveau |
| DeathLink, piège Téléportation | `WalkNWashSceneState.UnstickPlayer()`, `WalkNWashSceneDescription.RespawnPlayer()`, `LocomotionController.Teleport()` | Retour au point de départ |
| Piège Changement de musique | `MusicManager.productiveMusic`, `musicSource`, `SetMusicEnabled()` | Confirmé en jeu, 6 fois sur 6 (C56) |
| Piège Météo | `WalkNWashSceneState.SetWeatherState()` | Voir 12.7 |
| Triches de test | `InstantCleanDragonCheat`, `InstantSkipLevelCheat`, `SparkleClean()` | Pour tester vite |

Rien dans la liste ne parle d'ailes.

### 12.9 Mod de test : DnW AP Probe

Mod pour le DnW Mod Loader. Il lit seulement le jeu : aucun patch, aucune écriture dans le jeu ou la sauvegarde.

| Il affiche | Test concerné |
|---|---|
| Niveau, dragon, météo, état, barre « PROPRE » du jeu en % | 4 |
| Saleté par zone, avec les os du modèle | 2, 5, 6 |
| Partie visée, et partie cliquée avec la main | 11 |
| Animations du dragon | 10 |
| Valeurs du seau, de l'éponge, du portail, des caisses, etc. | 14 |

Fichiers produits : `probe-log.txt` et `game-types-<version>.txt` (liste des classes du jeu, sans le code).

| Version | Changements |
|---|---|
| 0.1.0 | Premier test, Ryan 2. Le mod a bien marché. Deux défauts : la liste des classes n'a pas été écrite (« / » dans le nom de version), et le clic touchait souvent le corps du joueur |
| 0.2.9 | Menu, niveau 1 : `SetLevel(0)` puis `StartCurrentLevel()` (0.2.7 : le rechargement de `PlayGame` relançait le niveau sauvegardé, `SetLevel(6)` au chargement de la scène). Menu ouvert : `Interact` et `CanInteract` refusés (les clics passaient au jeu) |
| 0.2.10 | Menu, niveau 1 : `SetLevel(-1)` puis `SkipLevel()`, comme les autres niveaux (0.2.9 : `StartCurrentLevel()` démarrait le niveau 1 sans dragon ; le jeu est à l'index -1 avant `PlayGame`). Clics bloqués sous le menu : confirmé |
| 0.2.11 | Menu : les drapeaux automatiques vont dans les cases au choix du niveau ou de la route ; le chargement utilise seulement les cases (0.2.10 rajoutait les drapeaux décochés). Bouton « Sans niveau 8 (censure) ». 0.2.10 : niveau 1 confirmé |
| 0.2.12 | Menu : case « Censure » : renderers et colliders du support (`MountFrame*`, outil `Mount`) et de la gaine (`Onahole*`) coupés chaque seconde, `Interact`/`CanInteract` refusés. Les caisses (`ShipmentCrate*`) restent. Résultat : plume dans la poubelle au niveau 3 avec `DiscardedShoe` (item Phoenix Feather faisable). Nouvelle partie : niveau 9 sans support, sans gaine, sans caisses, fini sans blocage |
| 0.2.8 | Menu : à la fermeture, remet `Cursor.lockState` et `Cursor.visible` d'avant l'ouverture (avant : verrouillé et caché, la souris ne revenait plus) |
| 0.2.7 | Menu : gère aussi `PlacedMount`, `PlacedMountForUse`, `PicnicPlaced`, `HasPhoenixFeather`, `DragonDenyMount` (bug du niveau 8 : `PlacedMount` vrai d'une ancienne partie, Conrad restait en `WaitingToAppear`). F6 : cache la poubelle (parent `DiscardBin`), le bouton rouge (champ `buttonAnimator`), les gouttes `water_drip` ; bloque la plume |
| 0.2.6 | **Menu des niveaux (F1)** : fenêtre IMGUI, jeu en pause (`Time.timeScale` 0), souris libre. Niveau 1 à 15, route (Ryan, Conrad, Ryan + Conrad, aucune), drapeaux cochables, option « drapeaux des niveaux d'avant ». Chargement : `SetFlag` vrai/faux, puis `SetLevel(n−2)` + `SkipLevel()` (niveau 1 : `SetLevel(0)` + rechargement de `PlayGame`, pas testé). Base possible pour le sélecteur de niveaux du mod AP. **Constat (0.2.7)** : le saut reste dans la même scène, donc les objets d'un niveau restent (ex. : caisses et chevalet du niveau 8 encore là au niveau 5). Le mod final devra remettre la scène à zéro ou recharger `PlayGame` |
| 0.2.5 | F3 : nœuds de dialogue adultes refusés ou arrêtés (liste `AdultDialogueWords`). F6 : poubelle bloquée ; l'outil tenu n'entre plus dans le test de blocage |
| 0.2.4 | F4 : maillage cuit toutes les 0.03 s, recherche plus large, repli sur l'os le plus proche sans limite |
| 0.2.3 | F4 : zone du point = zone du sommet de peau le plus proche (maillage cuit toutes les 0.2 s, grille de 8 cm) |
| 0.2.2 | F4 refait : préfixe sur `OnFluidCollision` du savon et de l'eau (position lue dans `ParticleCollision`), log « Fluid ... hit ». Défaut de F2 corrigé |
| 0.2.1 | F6 bloque **et cache** tous les outils d'un coup (renderers de l'objet, de l'outil posé, sinon du parent), un 2e appui rend tout. Composants de la poubelle écrits au clic |
| 0.2.0 | **Tests d'écriture** (Harmony trouvé à l'exécution, ou `0Harmony.dll` du dossier) : F2 cacher les os intimes (échelle 0.01, `LateUpdate`), F3 sauter les scènes (`YarnArbitraryCutsceneEnabler.EndSexScene()`), F4 zone bloquée pour l'éponge (préfixe sur `ToolModelSponge.UseContinuous`), F5 bloquer `NextLevel()` puis `SceneLoader.LoadScene(StartScene)`, F6 bloquer un objet (préfixes sur tous les `Interact(Tool)` et `CanInteract(Tool)`), F7 vider le seau (`ToolModelBucket.SetFillAmount(0)`, `BucketWaterLevel.SetWaterLevel(0)`). Trace des appels de niveau et de scène. Zone frottée par l'éponge (`spongeRubbed`) |
| 0.1.18 | Le jeu tourne quand la fenêtre perd le focus (`Application.runInBackground`). Lecture du dialogue refaite (0.1.17 ne lisait rien) |
| 0.1.17 | Nom du dialogue en cours (nœud Yarn) et clés des lignes dites |
| 0.1.16 | F11 corrigé : `SetLevel(niveau − 1)` puis `SkipLevel()`. En 0.1.15, `SetLevel` seul gardait le dragon du niveau 1, avec la fin (et le choix) du niveau 8 |
| 0.1.15 | F11 pose aussi `has_talked_to_ryan` (dialogue du niveau 1). F10 confirmé : la triche est sur `Menu_Main/Container/Panel` |
| 0.1.14 | F11 deux fois : drapeaux des niveaux 1 à 7, puis `SetLevel(7)` (niveau 8). F10 utilise `SparkleClean()` si la triche manque |
| 0.1.13 | F10 : nettoyage instantané avec la triche du jeu (`InstantCleanDragonCheat.OnClicked`). Première fonction qui change le jeu |
| 0.1.12 | Liste des niveaux du jeu (`LevelFlow`) et drapeaux de l'histoire (lecture seule) |
| 0.1.11 | Côté mesuré depuis l'os racine du dragon (x, y, z) |
| 0.1.10 | Zone Intime : côté du point touché (x dans le repère du dragon) |
| 0.1.9 | Os `c_tail_00/01 .l/.r` de Ryan comptés en zone Intime (testicules probables) |
| 0.1.8 | Effets d'ambiance retirés du log (goutte du robinet, pluie, poussière, fumée) |
| 0.1.7 | Jets d'eau sur le dragon, avec la partie touchée (écoute l'événement `splashHit` du jeu, sans rien changer) |
| 0.1.6 | Le log repart à zéro à chaque lancement. Log des animations allégé |
| 0.1.5 | Effets visuels (VFX) : a trouvé le cœur (`HeartBurst`) |
| 0.1.4 | Autres chemins pour les lignes de dialogue (sans résultat) |
| 0.1.3 | Vraie barre PROPRE. « Barks » du dragon (positions, réactions, cœur). Touchers de la main. Identifiants des lignes de dialogue. Tâches du niveau |
| 0.1.2 | Zones d'Alexander. Texels hors du corps retirés de « Autre ». Mesure de la patte qui monte vraiment. Objets visibles « heart », « love »... |
| 0.1.1 | Défauts corrigés. Zones corrigées avec les os réels. Zones écrites seules à chaque palier de 5 % et à chaque état. Valeurs à virgule suivies (seau, barres). Effets visuels suivis (pour le cœur) |

---

## 13. Idées refusées

- Défis inventés
- Objets cachés
- Pourcentage de propreté maximum
- EnergyLink
- Éponges par type de saleté
- Remplissage : savon gratuit, fidget spinner, couleurs d'éponge

---

## 14. Tests à faire avant de coder

Mise à jour : 19 décembre 2026. La plupart des tests de **lecture** sont faits. Il reste surtout des tests qui **changent le jeu** : il faut un mod de test qui écrit (comme F10 et F11 de la sonde), sur une copie de sauvegarde.

### 14.1 Bloquants (le mod ne peut pas marcher sans)

| N° | Test | Pourquoi | Comment |
|---|---|---|---|
| 1 | Lancer n'importe quel niveau depuis notre menu, avec les drapeaux d'une route | Sélecteur de niveaux et versions de route (8, 8.3) | **En partie confirmé :** `SetLevel(n − 1)` + `SkipLevel()` charge bien le niveau voulu (F11, sonde 0.1.16). Reste : depuis notre menu, avec `Flags.Set` |
| 2 | ~~Arrêter le jeu à la fin d'un niveau et revenir au menu~~ **Fait (0.2.3)** : préfixe sur `NextLevel()` (appelé après `TriggerExitAfterDelay`, état `Exited`), puis `SceneLoader.LoadScene(StartScene)`. Retour au menu sans erreur. **Le jeu n'enregistre pas le niveau fini** : la sauvegarde se fait dans `NextLevel()`. Le mod AP garde donc lui-même la liste des niveaux finis (voulu : le sélecteur de niveaux est celui du mod) | | |
| 3 | Empêcher l'éponge de nettoyer une zone non reçue (0.2.1 : bloquer `ToolModelSponge.UseContinuous` **ne marche pas**, la mousse continue ; 0.2.2 : préfixe sur `WalkNWashParticleSystemSoap/Water.OnFluidCollision` (`FluidRenderingForGames.FluidParticleSystem+ParticleCollision.position`) → **marche** : pas de mousse, et une zone savonneuse bloquée ne se rince pas. Défauts : zone par os le plus proche, corps et queue mal reconnus, lèvres moussent. 0.2.3 : zone du sommet de peau le plus proche → tête, corps, 4 pattes et intime OK. **Reste un défaut sur la queue** : mousse sur la courbe de la queue, qui bouge sans cesse. Cause probable : maillage cuit trop rarement (0.2 s) et recherche trop courte ; la goutte sans zone passait sans log. 0.2.4 : cuisson toutes les 0.03 s, recherche sur 5 cases, sinon os le plus proche sans limite | Items de zone (8.1) | Mod de test : agir sur le masque de saleté pendant le frottement |
| 4 | Bloquer un outil non reçu (éponge, seau, pistolet, robinet, portail, jukebox, escabeau, pied-de-biche, trousse, poubelle) | Tous les items d'outil (5.1) | Mod de test : bloquer `Interactable.Interact` selon l'objet |
|   | ↳ **Confirmé (sonde 0.2.0) :** le préfixe sur `CanInteract(Tool)` bloque chaque outil testé : éponge, seau, pistolet, robinet, jukebox, escabeau (`FootstoolSocket`, 8 supports), bouton du portail (`InteractableDismissButton` sur `Interactables/DoneButton`), trousse (`Medkit_Socket`, tool `Medkit`), pied-de-biche (`crowbar_socket`, tool `Crowbar`). La poubelle (`Interactables/DiscardBin`) : ses supports sont des `InteractableToolEquip` (`DiscardDebris`, tool `ForestDebris` ; `DiscardShoes`, tool `Shoes`) ; bloquables par le nom de l'outil. Caisses du niveau 8 (`Interactables/Delivery/ShipmentCrateMountFrame` et `(1)`, `InteractableCrate`) : bloquées et cachées (0.2.4). Caisse : pas testée (niveau 8). **Cacher (0.2.1)** : 77 renderers cachés, tout revient au 2e appui. Restent visibles : le bouton rouge du portail (son modèle n'est pas sous `Interactables/DoneButton` ; piste : le champ `buttonAnimator`) et la poubelle. Noms vus : `Interactables/sponge_socket` et `sponge_socket (1)` (tool `Sponge`), `bucket_socket` à `bucket_socket (4)` (tool `Bucket`), `power_washer_socket` (tool `Sprayer`), `FootstoolSocket_start` (tool `Footstool`), `Interactables/WaterSource` (robinet), `map_dynamic/jukebox/jukebox_collider`, `Bucket/InteractableBucketWetSponger` (tremper l'éponge). Main vide = tool `EmptyHands`. Le mod final bloquera par le champ `tool` (nom exact), pas par le chemin. Idée du joueur : **cacher le modèle de l'outil bloqué** dans son support [Proposé] | | |
| 5 | ~~Vider le seau au début du niveau~~ **Fait (sonde 0.2.1)** : `ToolModelBucket.SetFillAmount(0)` et `BucketWaterLevel.SetWaterLevel(0)` vident le seau à l'écran. L'éponge trempée ne mousse plus. Le robinet le remplit ensuite. Il y a 5 seaux dans la scène | Règle « pas de source d'eau » (7.3) | Mettre `ToolModelBucket.fillAmount` et `BucketWaterLevel.fillAmountTarget` à 0 |
| 6 | `Archipelago.MultiClient.Net` avec le `Newtonsoft.Json` du jeu | Connexion au serveur | Compiler un petit mod qui se connecte |

### 14.2 Importants (une option ou un goal en dépend)

| N° | Test | Option ou partie concernée |
|---|---|---|
| 7 | ~~Route Conrad complète~~ **Fait (19 déc.)** : `conrad_romanced`, `SexScene3` après le niveau 14, générique après le 15 | Goals de romance (4), versions 11-2 à 14-2 |
| 8 | Sauter une scène adulte (`SexScene1`, `SexScene2`, `SexSceneRyanConrad`, scène Conrad) | `adult_content: false` (10) |
| 9 | ~~Cacher les parties intimes~~ **Fait (0.2.1)** : os de la zone Intime à l'échelle 0.01 dans `LateUpdate`. Rien ne reste, pas de trou. L'anus reste (texture) | `adult_content: false` (10.2) |
| 10 | ~~Lire le nom du dialogue en cours~~ **Fait (0.1.18)** : `Yarn.Unity.DialogueRunner` (un seul dans la scène), propriété `Dialogue.CurrentNode`. Le log montre `Alexander_3_intro`, `Alexander_3_required`, `Alexander_questions`, `Alexander_3_Outro`, `Alexander_3_JerkOff_Start`, `Alexander_3_Cum`, `alexander_mount_no`. Les lignes une par une (`dialogLineStartedEvent`) ne sont pas annoncées : le niveau du nœud suffit pour `dialogue_checks` | `dialogue_checks` |
| 11 | ~~Visage arrosé sur Alexander~~ **Fait** : `ShakeWater` | Check « Face Sprayed » (6.2) |
| 12 | Positions acceptées par chaque dragon à chaque niveau | `pose_checks` et logique (6.2). Fait pour la route Conrad (niveaux 8 à 15). Exception : niveau 5, aucune interaction adulte |

### 14.2.0 Niveau 8 sans contenu adulte

**Infos (0.2.4)** : le niveau 8 (`USE_MOUNT_AND_JERKOFF`) exige le chevalet **et** la finition. Dialogues adultes vus : `Conrad_placed_mount_3`, `Conrad_finished_mount_3`, `Conrad_idle_3_1`, `Conrad_idle_3_2`, `Conrad_finished_jerkoff_3`. Drapeaux : `conrad_used_mount_3`, `conrad_jerked_off_3`. **Sans contenu adulte, le niveau 8 ne peut pas se finir** : le mod doit soit poser ces 2 drapeaux lui-même, soit retirer le niveau 8. **[Décidé, idée du joueur]** : avec `adult_content: false`, le mod retire le niveau 8 entier (cela confirme la règle de la section des totaux). Technique : à la fin du niveau 7, le mod charge le niveau 9 (`SetLevel(7)` puis `SkipLevel()`). Le niveau 8 n'a pas de check et ne compte pas dans `levels_required`. **Support et gaine [Décidé, idée du joueur]** : 0.2.11 montre que le support et la gaine restent dans les niveaux suivants, même avec les drapeaux du niveau 8 à faux (ils viennent de l'état de la scène). Donc, avec `adult_content: false`, le mod cache le support et la gaine dans tous les niveaux, coupe leurs collisions et refuse leur interaction. Les caisses de livraison restent. **Résultat (0.2.12, nouvelle partie)** : au niveau 9, pas de support, pas de gaine, et le niveau se finit. Mais il n'y a pas non plus de caisses : le jeu livre les caisses seulement au niveau 8 (`DeliveredMountFrame`). La case « Censure » n'a rien eu à cacher (aucune ligne « Censure » dans le log). Elle reste utile pour une vieille sauvegarde. **Conséquence** : le mod doit faire apparaître les caisses lui-même (items « Caisse », voir 5.1). **Confirmé (0.2.12)** : poser `DeliveredMountFrame` seul au niveau 9 fait apparaître les 2 caisses (`Interactables/Delivery/ShipmentCrateMountFrame` et `(1)`). Elles s'ouvrent au pied-de-biche (`InteractableCrate.opened` passe à vrai). Avec la censure, leur contenu reste caché (17 renderers coupés : `crate/Contents/MountFrame_Socket*`, `crate/Contents/Onahole_Socket`, `Interactables/MountFrame_Socket*`, `Interactables/Onahole_Socket`) et `CanInteract` refuse de les prendre. Le mod peut donc faire apparaître les caisses avec ce drapeau, dans n'importe quel niveau. **Reste à vérifier** : le log indique « 0 collider(s) » coupés. Les objets cachés n'ont donc pas de collider sous eux, ou il est ailleurs. L'interaction est bloquée. **Confirmé par le joueur** : aucune collision avec les objets cachés (la main ne bute sur rien). La censure du support et de la gaine est donc complète : cacher les renderers et refuser `CanInteract` suffit. **Confirmé** (niveau 9 en 0.2.12, niveaux 10 à 15 au test A6, route Ryan) : les niveaux 9 à 15 marchent sans les drapeaux du niveau 8 (`DeliveredMountFrame`, `HasMountFrame`, `PlacedMount`, `conrad_used_mount_3`, `conrad_jerked_off_3` à faux). 0.2.5 : F3 refuse `DialogueRunner.StartDialogue` pour les nœuds adultes, et arrête un nœud adulte atteint en cours.

### 14.2.1 Idée notée : le téléphone

`InteractablePhone` (`Interactables/Phone`) lance un dialogue (`Ryan_1_PhoneTutorial` au niveau 1). Le jeu a `WalkNWashSceneState.GetPhoneDialog()`. Le joueur note que ce dialogue arrive tard si on ne parle pas à Ryan. Piste : un check « Answer the phone » par niveau, ou le téléphone comme objet bloquable. **[Décidé]** : pas dans la première version.

### 14.3 Choix faits (19 décembre 2026)

- Reprise d'un niveau quitté : **B**, recommencer à 0 (première version simple). Le test « enregistrer et recharger la saleté » n'est plus utile pour l'instant.
- Check « Make Alexander Sit » : **oui** (+1 location).
- Check « Face Sprayed » : **oui** (+3 locations).
- Check « Touch the Outlet » : proposé par le joueur.

**Choix du 29 décembre 2026 :**

- Paliers bas : la logique demande toutes les zones sales (7.2).
- Dialogue du milieu : la logique demande assez de zones pour la moitié du lavage (7.2). Ce choix remplace « toutes les zones sales ».
- Escabeau : hors logique, classe « useful ». L'option `logic_difficulty` est retirée (7.2).
- Prises : 3 prises, 3 checks par prise, donc 9 (test A8, 6.2).
- Téléphone : pas dans la première version.
- Route Alexander : son item ouvre aussi les cases Ryan + Conrad. La fin Alexander demande cet item.
- Totaux : recalculés (6.5).
- Les tests à faire sont dans `docs/DragNWash-tests-APWorld.md`.

### 14.4 Facultatifs

- Saleté des niveaux 11 et 12 sur la route Ryan + Conrad (les dialogues du 12 sont déjà identiques).
- Faire apparaître le support, la gaine et les caisses dans un autre niveau.
- Griser une zone bloquée sur le dragon (8.1).

### Tests déjà réglés

- Il n'y a pas de tutoriel du téléphone.
- Conrad 1 : 6 branches, avec une barre « DÉBRIS ». Conrad 2 a une barre « BLESSURE ».
- « PROPRE » monte avec l'éponge, pas avec le rinçage. Exception : le saut final à 100 % arrive pendant le rinçage. « SAVONNEUX » monte avec l'éponge et descend au rinçage.
- Le savon dure un nombre d'utilisations. Le seau baisse d'un cran à chaque mouillage.
- Aucun pourcentage à l'écran. Les dernières taches s'effacent seules quand « PROPRE » est assez haute.
- Le dragon repart seulement après le rinçage et l'appui sur le bouton du portail.
- Le dialogue du milieu s'ouvre à la moitié de « PROPRE » (« BESOIN DE PARLER »).
- Positions au premier niveau : Ryan fait les 7. Conrad refuse de baisser la tête. Alexander refuse de se mettre sur le dos.
- Le cœur marche au premier niveau des trois dragons.
- Contenu adulte au premier niveau : impossible avec Ryan et Alexander (lié à l'histoire). Possible avec Conrad, finition comprise.
- Weather Picker ne fait rien tant que le joueur ne l'utilise pas. Il change seulement la météo du niveau.
- Le bouton de musique et le bouton du portail marchent dès le début.
- Le dragon entre seulement quand le joueur ouvre le portail.
- Le ModFramework (TomXV) marche avec le DnW Mod Loader : il est actif dans l'installation de test.
- Le jeu a deux barres séparées, propreté et savon. Sources : textes du jeu et commentaires de joueurs sur itch.io. À confirmer à l'écran.
- L'éponge nettoie seulement quand elle est mouillée avec le seau.
- Le pistolet à eau seul n'enlève pas la saleté.
- Il faut rincer tout le savon avec le pistolet à eau pour finir le niveau.
- Le support et la gaine sont deux objets séparés. Le joueur les reçoit dans deux caisses différentes.
- Le joueur choisit la patte que le dragon lève.
- Le mod sandbox marche avec le DnW Mod Loader.
- Le niveau suivant commence tout seul à la fin d'un niveau.
- Conrad 2 a 5 blessures.
- Le seau commence le niveau à moitié plein. Un demi-seau remplit 5 éponges vides. Une éponge pleine frotte environ 10 secondes.
- Conrad se met sur le dos et lève les 4 pattes et la queue.
- Alexander 2 a **2 bottes**. La main les enlève. Chacune compte pour 12,5 % dans `GetCleanPercentage()`. Le joueur les jette dans la poubelle (`Interactables/DiscardBin`), donc l'item « Trash Can » existe bien dans le jeu.
- La vraie barre PROPRE (`CleanEvaluation.cleanPercentage`) suit la barre à l'écran. La valeur SAVONNEUX peut dépasser 100 %.
- Zones sales lues au début du niveau : Alexander 2 = tête, corps, pattes arrière. Ryan 3 = tête, pattes avant. Ryan 2 et Conrad 2 = toutes les zones.
- Ryan 3 (niveau 7) : tâche `WASH_AND_RINSE` normale. Niveau 8 (`DragonConrad_2_5`) : tâche `USE_MOUNT_AND_JERKOFF`, avec `usedOnaholeEvaluation` et `jerkedOffEvaluation`. Cela confirme que le niveau 8 est le niveau du support.
- Quitter pendant un niveau le remet à 0 (voir 9.2).
- Niveau 8 : 2 caisses (support, gaine), assemblage obligatoire avant l'arrivée de Conrad, pas de lavage, support puis main obligatoires (voir 5.1 « Caisses »). Bark du support : `DragonBarkSexAct` « Gonna hump this! ». Animations : `root|conrad_mount-hump`, `root|Edging`.
- Niveau 9 (`DragonAlexander_3`) : lavage normal, les 6 zones sont sales.
- Niveau 13 (`DragonRyan5_13`, beau temps) : lavage normal. Zones sales : tête, corps (très peu), pattes avant. Barre de discussion vers 55 %. Ryan se met en érection (`Dragon-Edging`), sans finition obligatoire. Cœur obtenu.
- Niveau 14 (`DragonConrad_5_FORK`, de nuit) : niveau propre à la route choisie (« FORK »). Dialogue unique à cette route. Les choix de dialogue n'ont aucune conséquence sur cette route. Zones sales : tête, queue, pattes avant, **parties intimes**. Le support est utilisable sans être obligatoire. Finition à la main possible. Cœur possible pendant le support.
- Niveau 15 (`Alexander_5`, beau temps) : les 8 zones sont sales, **parties intimes comprises** (peu : 86 texels). Le support est utilisable sans être obligatoire (`alexander-mount-Enter`, `-hump`, `-Exit`). Le choix de romance avec Alexander se fait dans un dialogue pendant le niveau (drapeau `alexander_romanced`). Après le niveau : scène `SexScene2` (animations `playerXalexander-...`), puis le générique (`EndScene`).
- **Drapeaux utiles pour les checks adultes :** `DragonOnaholeSexCompleted` passe à vrai quand le support est utilisé jusqu'au bout. `DragonFinishedFromHandJob` vaut vrai après une finition à la main. Le jeu remet ces drapeaux à faux au début du niveau. Ce sont de bons signaux pour « Support utilisé » et « Finition spéciale ». **[Proposé]**
- Niveau 12 (`DragonAlexander_4`) : premier niveau où Alexander accepte le support, l'érection et la finition à la main. Cela confirme les checks adultes du niveau 12 (6.4).
- Cœur : bark « rubbed! », effet visuel `HeartBurst`. Confirmé aussi sur Ryan (niveau 10).
- **Niveau 11 :** à l'ouverture du portail, Conrad fait une salutation d'amitié (vue sur la route Ryan + Conrad **et** sur la route Ryan : elle n'est donc pas exclusive) (animation `root|conrad_dapup`, classe `DapUpCutsceneStarter`). Elle se lance seule : elle ne donne pas de check à part, car le joueur n'a rien à faire.
- **Fin du niveau 11, route Ryan + Conrad :** le jeu charge une scène exclusive, `SexSceneRyanConrad` (animations `RyanXConrad-...`), avant le niveau 12. **Conséquences pour le mod :** (1) le retour au menu Archipelago doit attendre la fin de cette scène ; (2) avec `adult_content: false`, le mod doit sauter cette scène **[Proposé]** ; (3) cette scène prouve que la route est prise, ce qui peut servir aux goals de romance **[Proposé]**.
- Choix de route au niveau 10 : le joueur a choisi « Ryan + Conrad ». Le niveau 11 est alors `DragonConrad_4_11_MET_RYAN`. Le nom du niveau dépend donc de la route.
- Toucher intime : Ryan n'a pas d'os nommé « ball » pour les testicules, ni d'os pour l'anus. Ses testicules sont probablement les os `c_tail_00/01 .l/.r` (niveau 13). Son toucher intime passe par `spline_twist` et par l'objet `DragonDick/DickApprox/PillShape`. Conrad et Alexander ont des os `Balls`. Ces touchers ne donnent pas de check (voir 6.2).
- Pattes d'Alexander : le côté du bark `footraise/...` suit la patte touchée, dans l'ordre vu par le joueur.
- Autres effets visuels lus : `PlapVFX` (main), `SplashVFX`, `SprayVFX`, `Bubbles`, `Sparkles` (fin du lavage), `DragonWantTalk` (le dragon veut parler).
- **Pique-nique (niveau 10), dialogues lus :** `Ryan_4_intro`, `Ryan_grab_basket` (panier), puis pour chaque aliment `Ryan_ham` / `Ryan_grapes` / `Ryan_melon` / `Ryan_egg`, suivi de `Ryan_<aliment>_dialog` et `ryan_food_dialogue`. Le mod peut donc détecter chaque aliment donné par le nom du dialogue (checks « Give ... to Ryan »). Le bark `DragonBarkOviposition` « Player put egg » marque aussi chaque aliment posé.
- **Niveau 11 sur la route Conrad :** le dragon reste `DragonConrad_4_11_MET_RYAN`. Saleté identique à la route Ryan (tête 1858, pattes avant 691 / 856). Dialogues propres à la route : `Conrad_4_Conrad_Romanced`, `Conrad_Outro_4_Conrad_Romanced`. Salutation d'amitié aussi présente. Pas de scène après le niveau. Positions : tout sauf assis et tête baissée. Support (`Conrad_4_Mount_Start` / `_Finish`) et finition (`Conrad_4_JerkOff_Start`, `Conrad_4_Cum`) possibles.
- **Niveau 12 sur la route Conrad :** saleté identique à la route Ryan (tête 432, corps 90, patte avant G 94). Dialogues lus : `Alexander_4_intro`, `Alexander_4_required`, `Alexander_4_Outro`, `Alexander_4_JerkOff_Start`, `Alexander_4_Cum`, `Alexander_4_Mount_Start` / `_Finish`. Aucun dialogue propre à une route : la fusion du niveau 12 en 1 version est confirmée. Toutes les positions et le support sont acceptés.
- **Règle d'acceptation des positions (observée par le joueur) :** une position acceptée par un dragon reste acceptée aux niveaux suivants. Un niveau suivant peut en rendre une nouvelle acceptable (exemple : Alexander refuse le support au niveau 9, l'accepte au niveau 12). **Exception : niveau 5 (Conrad blessé).** Ce niveau n'a aucune interaction adulte, alors que Conrad accepte la finition au niveau 2. La règle n'est donc pas toujours vraie. Conséquence pour la logique : le mod ne déduit pas l'accès d'un niveau à partir des niveaux précédents. Il utilise une table fixe, niveau par niveau, des actions possibles (voir « Adulte par niveau » en 8.3). [Proposé]
- **Refus du support (niveau 9) :** le dialogue `alexander_mount_no` se lance et le drapeau `DragonDenyMount` passe à vrai. Le mod peut lire un refus par le nom du dialogue `*_mount_no` (et `*_jerk_off_no` pour la main).
- Niveau 9, positions d'Alexander : toutes acceptées (tête baissée `Kneel`, queue levée, assis, 4 pattes). Support refusé.
- Le toucher marche sur toutes les parties d'Alexander : nageoires, crête de la tête (`HeadCrestCollision`), queue, zone intime.
- Le jeu de base ne permet pas de rejouer un ancien niveau.
- `GetCleanPercentage()` suit la barre « PROPRE » (DnW AP Probe).
- Pendant le rinçage, la barre saute d'environ 86 % à 100 % : c'est l'effacement automatique des dernières taches.
- DragNWashLocalization marche avec le DnW Mod Loader, et sa langue est lisible.

---

## 15. Publication

Cible : le serveur Discord **AP After Dark**, réservé aux personnes de 18 ans ou plus.

### 15.1 Règles du serveur qui touchent ce projet

Résumé des captures du 17 décembre 2026.

| Règle | Ce que le projet doit faire |
|---|---|
| Le développeur est responsable de tout ce qu'il publie, même du code écrit par une IA ou copié | Relire et tester tout le code avant de le publier |
| Il doit comprendre son code et pouvoir aider les joueurs | Savoir expliquer chaque partie du plugin et de l'apworld |
| Il doit dire d'où vient le code et ce qu'il fait | Écrire une déclaration d'usage de l'IA, honnête et à jour |
| Le code source doit être public, sauf très bonne raison | Publier un dépôt, par exemple sur GitHub |
| Le dépôt doit correspondre aux versions publiées | Compiler chaque version depuis un tag du dépôt |
| Le projet doit avoir une licence claire | Ajouter un fichier `LICENSE` : licence MIT **[Décidé]** |
| Il faut créditer le travail des autres | Ajouter une section « Crédits » |
| Ne pas utiliser le code des autres d'une façon qui peut les fâcher, même si c'est permis | Écrire notre propre code, ou demander le mod sandbox comme prérequis (voir 10.2) |
| Pas de contenu protégé ni de piratage | Ne publier aucun fichier du jeu |

### 15.2 Passer d'un fil à un salon

1. Épingler une version publiée, de préférence avec le code source visible.
2. Épingler une déclaration d'usage de l'IA, ou la mettre dans le dépôt.
3. Contacter les modérateurs, ou ouvrir une demande dans `#mod-contact`.

### 15.3 Déclaration d'usage de l'IA (brouillon)

À mettre à jour avant chaque version. Elle doit rester vraie.

> **AI disclosure**
> - Design: the game design decisions are mine. The design document was written with Claude (Anthropic), which also proposed some of the options, names and default values.
> - Code: [to fill in: which parts were written or assisted by AI, and which were not]
> - Review and testing: [to fill in: what I reviewed and tested myself]
> - Art and text: [to fill in: AI-made or not]

### 15.4 Crédits à prévoir

- Gator Dragon Games : le jeu
- TomXV : Drag'n Wash Localization (mod compatible, langue choisie)
- SWCreeperKing : idée de la limite dans le `host.yaml` (PowerWash Simulator AP)
- L'auteur du mod sandbox, pour l'idée de la réduction ou comme prérequis
- KrazenLabs : DnW Mod Loader, DnW Mod Manager et Kobold Vision, dont le code montre comment le jeu garde la saleté
- Les auteurs d'Archipelago et de `Archipelago.MultiClient.Net`

### 15.5 À écrire dans la description

1. Le jeu est réservé aux adultes, même avec `adult_content: false`. Cette option réduit le contenu, elle ne crée pas une version tout public.
2. Le mod n'est pas officiel.
3. Il faut posséder le jeu.

### 15.6 Pages à lire avant de publier

Les captures montrent ces liens, mais pas leur contenu :

- NSFW Content Policy
- Content and Copyright Rules
- Strike Policy
- Host and Player Expectations

---

## 16. Noms officiels en anglais

**[À relire]** pendant les tests. À fixer avant la première version publique.

- Ces noms sont fixes dans l'`.apworld`. Le mod les traduit seulement à l'écran.
- `(Ryan)` existe aussi avec `(Conrad)` et `(Alexander)`.
- Une seule version, censurée ou non, entre dans la partie. `censored_names` choisit laquelle.

### 16.1 Items avec deux versions

| Censuré (`true`) | Non censuré (`false`) | Français censuré | Français non censuré |
|---|---|---|---|
| Progressive Trust | Progressive Arousal | Confiance progressive | Excitation progressive |
| Progressive Trust (Ryan) | Progressive Arousal (Ryan) | Confiance progressive (Ryan) | Excitation progressive (Ryan) |
| Stand | Mount | Support | Chevalet |
| Stand (Ryan) | Mount (Ryan) | Support (Ryan) | Chevalet (Ryan) |
| Stand Attachment | Mount Sleeve | Accessoire du support | Gaine du chevalet |
| Stand Attachment (Ryan) | Mount Sleeve (Ryan) | Accessoire du support (Ryan) | Gaine du chevalet (Ryan) |

### 16.2 Items avec un seul nom

Ces noms sont déjà neutres. Ils sont identiques avec et sans censure.

| Groupe | Nom anglais | Nom français |
|---|---|---|
| Niveaux, `progressive` | Progressive Ryan Level | Ryan progressif |
| Niveaux, `progressive` | Progressive Conrad Level | Conrad progressif |
| Niveaux, `progressive` | Progressive Alexander Level | Alexander progressif |
| Niveaux, `individual` | Level Unlock: Ryan 1 à Ryan 5 | Niveau Ryan 1 à Ryan 5 |
| Niveaux, `individual` | Level Unlock: Conrad 1 à Conrad 5 | Niveau Conrad 1 à Conrad 5 |
| Niveaux, `individual` | Level Unlock: Alexander 1 à Alexander 5 | Niveau Alexander 1 à Alexander 5 |
| Routes | Unlock Story Ryan | Histoire de Ryan débloquée |
| Routes | Unlock Story Conrad | Histoire de Conrad débloquée |
| Routes | Unlock Story Ryan + Conrad | Histoire de Ryan + Conrad débloquée |
| Routes | Unlock Story Alexander | Histoire d'Alexander débloquée |
| Zones, `shared` | Wash Zone: Head | Zone : Tête |
| Zones, `shared` | Wash Zone: Belly | Zone : Ventre |
| Zones, `shared` | Wash Zone: Tail | Zone : Queue |
| Zones, `shared` | Wash Zone: Paws | Zone : Pattes |
| Zones, `shared` | Wash Zone: Front Left Paw | Zone : Patte avant gauche |
| Zones, `shared` | Wash Zone: Front Right Paw | Zone : Patte avant droite |
| Zones, `shared` | Wash Zone: Back Left Paw | Zone : Patte arrière gauche |
| Zones, `shared` | Wash Zone: Back Right Paw | Zone : Patte arrière droite |
| Zones, `per_dragon` | Wash Zone: Head (Ryan), etc. | Zone : Tête (Ryan), etc. |
| Éponges, `single` | Sponge | Éponge |
| Éponges, `per_dragon` | Sponge (Ryan) | Éponge (Ryan) |
| Outils | Bucket | Seau |
| Outils | Water Gun | Pistolet à eau |
| Outils | Step Ladder | Escabeau |
| Outils | Crowbar | Pied-de-biche |
| Caisses | Crate | Caisse |
| Outils | First Aid Kit | Trousse de soins |
| Outils | Trash Can | Poubelle |
| Outils | Gate Control | Bouton du portail |
| Outils | Jukebox | Jukebox |
| Outils | Faucet | Robinet |
| Objets | Phoenix Feather | Plume de phénix |
| Pique-nique | Picnic Egg, Picnic Ham, Picnic Grapes, Picnic Melon | Œuf, jambon, raisin, melon du pique-nique |
| Améliorations, `shared` | Progressive Sponge Size | Éponge plus large |
| Améliorations, `per_sponge` | Progressive Sponge Size (Ryan) | Éponge plus large (Ryan) |
| Améliorations, `shared` | Progressive Soap Duration | Savon qui dure |
| Améliorations, `per_sponge` | Progressive Soap Duration (Ryan) | Savon qui dure (Ryan) |
| Améliorations, `shared` | Progressive Scrubbing Speed | Nettoyage plus rapide |
| Améliorations, `per_sponge` | Progressive Scrubbing Speed (Ryan) | Nettoyage plus rapide (Ryan) |
| Améliorations | Progressive Water Pressure | Jet plus puissant |
| Améliorations | Progressive Walk Speed | Vitesse de marche |
| Améliorations | Jump Boost | Saut |
| Remplissage | Bucket Refill | Seau rempli |
| Pièges | Hidden Sponge Trap | Éponge cachée |
| Pièges | Music Change Trap | Changement de musique |
| Pièges | Stubborn Dragon Trap | Dragon têtu |
| Pièges | Teleport Trap | Téléportation |
| Pièges | Weather Trap | Météo |

Il y a 119 noms d'items au total, avec toutes les variantes. Une partie en utilise seulement quelques-uns.

### 16.3 Checks avec deux versions

| Censuré (`true`) | Non censuré (`false`) | Français censuré | Français non censuré |
|---|---|---|---|
| Conrad 4 - Bonus | Conrad 4 - Special Finish | Conrad 4 - Bonus | Conrad 4 - Finition spéciale |
| Conrad 4 - Stand Used | Conrad 4 - Mount Used | Conrad 4 - Support utilisé | Conrad 4 - Chevalet utilisé |
| Conrad 3 - Stand Assembled | Conrad 3 - Mount Assembled | Conrad 3 - Support monté | Conrad 3 - Chevalet monté |
| Ryan - Private Area Touched (`unified`) | Ryan - Genitals Touched | Ryan - Zone intime touchée | Ryan - Parties génitales touchées |
| Ryan - Private Area Sprayed (`unified`) | Ryan - Genitals Sprayed | Ryan - Zone intime arrosée | Ryan - Parties génitales arrosées |
| Ryan - Private Area A Touched (`individual`) | Ryan - Dick Touched | Ryan - Zone intime A touchée | Ryan - Sexe touché |
| Ryan - Private Area B Touched (`individual`) | Ryan - Left Ball Touched | Ryan - Zone intime B touchée | Ryan - Testicule gauche touché |
| Ryan - Private Area C Touched (`individual`) | Ryan - Right Ball Touched | Ryan - Zone intime C touchée | Ryan - Testicule droit touché |
| Ryan - Private Area A Sprayed (`individual`) | Ryan - Dick Sprayed | Ryan - Zone intime A arrosée | Ryan - Sexe arrosé |
| Ryan - Private Area B Sprayed (`individual`) | Ryan - Left Ball Sprayed | Ryan - Zone intime B arrosée | Ryan - Testicule gauche arrosé |
| Ryan - Private Area C Sprayed (`individual`) | Ryan - Right Ball Sprayed | Ryan - Zone intime C arrosée | Ryan - Testicule droit arrosé |

`Conrad 4` est un exemple. Les niveaux concernés sont dans la section 6.4.

### 16.4 Checks avec un seul nom

`Ryan 1` est un exemple de niveau, `Ryan` un exemple de dragon.

| Nom anglais | Nom français |
|---|---|
| Ryan 1 - Started | Ryan 1 - Lancé |
| Ryan 1 - Completed | Ryan 1 - Terminé |
| Ryan 1 - Intro Dialogue | Ryan 1 - Introduction |
| Ryan 1 - Middle Dialogue | Ryan 1 - Dialogue du milieu |
| Ryan 1 - Ending Dialogue | Ryan 1 - Dialogue de fin |
| Ryan 1 - Dialogue (mode `simple`) | Ryan 1 - Dialogue |
| Ryan 1 - 20% Clean | Ryan 1 - Propre à 20 % |
| Ryan 1 - Tail Clean | Ryan 1 - Queue propre |
| Ryan 1 - Tail 20% Clean | Ryan 1 - Queue propre à 20 % |
| Conrad 1 - Stick 1 Thrown Away (jusqu'à 6) | Conrad 1 - Branche 1 jetée (jusqu'à 6) |
| Conrad 1 - All Sticks Thrown Away | Conrad 1 - Toutes les branches jetées |
| Conrad 2 - All Wounds Bandaged | Conrad 2 - Toutes les blessures soignées |
| Conrad 2 - Wound 1 Bandaged (jusqu'à 5, `wound_checks: split`) | Conrad 2 - Blessure 1 soignée (jusqu'à 5) |
| Alexander 2 - First Boot Thrown Away | Alexander 2 - Première botte jetée |
| Alexander 2 - Second Boot Thrown Away | Alexander 2 - Deuxième botte jetée |
| Alexander 2 - All Boots Thrown Away | Alexander 2 - Toutes les bottes jetées |
| First Crate Opened | Première caisse ouverte |
| Second Crate Opened | Deuxième caisse ouverte |
| Alexander 3 - All Questions Asked | Alexander 3 - Toutes les questions posées |
| Ryan 4 - Picnic Basket Picked Up | Ryan 4 - Panier pris |
| Ryan 4 - Egg Given | Ryan 4 - Œuf donné |
| Ryan 4 - Ham Given | Ryan 4 - Jambon donné |
| Ryan 4 - Grapes Given | Ryan 4 - Raisin donné |
| Ryan 4 - Melon Given | Ryan 4 - Melon donné |
| Front Left Paw Raised (et les 3 autres pattes) | Patte avant gauche levée |
| Tail Raised | Queue levée |
| Rolled on Back | Sur le dos |
| Head Lowered | Tête baissée |
| Ryan - Tail Raised (mode `per_dragon`) | Ryan - Queue levée |
| Ryan - Head Touched (et les 6 autres parties) | Ryan - Tête touchée |
| Ryan - Heart Animation | Ryan - Animation de cœur |
| Music Changed | Musique changée |
| Gate Button Pressed | Bouton du portail appuyé |
| Make Alexander Sit | Faire asseoir Alexander |
| Alexander 1 - Sat Down (`reaction_checks: per_level`) | Alexander 1 - Assis |
| Ryan 1 - Head Touched, Ryan 1 - Tail Raised (`reaction_checks: per_level`) | Ryan 1 - Tête touchée, Ryan 1 - Queue levée |
| Ryan 1 - Touch the Corner Outlet (Hand) (`outlet_checks: per_level`) | Ryan 1 - Toucher la prise du coin (main) |
| Ryan 1 - Music Changed (`music_checks: per_level`) | Ryan 1 - Musique changée |
| Ryan - Face Sprayed | Ryan - Visage arrosé |
| Touch the Corner Outlet (Hand) | Toucher la prise du coin (main) |
| Touch the Corner Outlet (Dry Sponge) | Toucher la prise du coin (éponge sèche) |
| Touch the Corner Outlet (Wet Sponge) | Toucher la prise du coin (éponge mouillée) |
| Touch the Gate Outlet (Hand) | Toucher la prise du portail (main) |
| Touch the Gate Outlet (Dry Sponge) | Toucher la prise du portail (éponge sèche) |
| Touch the Gate Outlet (Wet Sponge) | Toucher la prise du portail (éponge mouillée) |
| Touch the Storage Outlet (Hand) | Toucher la prise du rangement (main) |
| Touch the Storage Outlet (Dry Sponge) | Toucher la prise du rangement (éponge sèche) |
| Touch the Storage Outlet (Wet Sponge) | Toucher la prise du rangement (éponge mouillée) |
| Store the Phoenix Feather | Ranger la plume de phénix |
| Conrad 4 (Ryan Route) - Completed, etc. | Conrad 4 (route Ryan) - Terminé, etc. |

---

## 17. Sources

- Contenu des niveaux et routes : [guide GG Guides](https://ggguides.com/walkthrough/dragn-wash-walkthrough-guide/)
- Limite dans le `host.yaml` : [PowerWash Simulator AP](https://github.com/SWCreeperKing/PowerwashSimAP) et [Settings API d'Archipelago](https://github.com/ArchipelagoMW/Archipelago/blob/main/docs/settings%20api.md)
- Saleté et chargeur : code source de [Kobold Vision](https://github.com/KrazenLabs/dnw-koboldvision-mod) et du [DnW Mod Loader](https://github.com/KrazenLabs/dnw-modloader)
- ModFramework : [dragnwash-modframework](https://github.com/TomXV/dragnwash-modframework)
- Réduction jusqu'à 0.4 : observation de l'auteur du projet dans le mod sandbox
