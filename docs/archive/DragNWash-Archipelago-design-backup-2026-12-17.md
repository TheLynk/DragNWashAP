# Drag'n Wash Archipelago : document de conception

Version du document : 18 décembre 2026
Version du jeu testée : 2026.11.13
Version du DnW Mod Loader testée : 11/04/2026 (317a98f0)
Phase : brainstorming. Aucun code n'est écrit.

Légende :

- **[Décidé]** : choix validé.
- **[Proposé]** : idée à valider.
- **[À tester]** : dépend du code du jeu.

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
| 1 | Ryan | Ryan 1 | Boue, tutoriel du téléphone | Oui |
| 2 | Conrad | Conrad 1 | Branches à jeter | Oui |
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
| 14 | Conrad | Conrad 5 | Dépend de la route | Oui |
| 15 | Alexander | Alexander 5 | Taches de couleur | Oui |

Il y a 13 niveaux avec lavage : Ryan 4, Conrad 4, Alexander 5.

Le studio prépare une mise à jour de contenu. La liste des niveaux doit donc être facile à agrandir.

---

## 3. Options YAML

```yaml
Drag'n Wash:
  # Objectif
  goal: number_levels          # number_levels, any_romance, specific_romance, all_romances
  levels_required: 10          # 1 à 15 (14 au maximum si adult_content est false)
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

  # Logique
  logic_difficulty: easy       # easy, hard

  # Checks de propreté
  clean_checks: zones          # global, zones, zones_percent
  clean_percent_step: 10       # 1 à 100, pour global et zones_percent (moins de 5 : accord de l'hôte, voir 3.1)

  # Checks de dialogue
  dialogue_checks: steps       # steps (42 checks), simple (15 checks)

  # Checks de position
  pose_checks: once            # once (7 checks), per_dragon (21 checks)

  # Contenu adulte
  adult_content: false         # true, false
  adult_unlock: shared         # shared, per_dragon (ignoré si adult_content est false)
  mount_unlock: single         # single (1 item), split (support + gaine), ignoré si adult_content est false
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

Code côté `.apworld` (non testé) :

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
2. Un niveau compte une seule fois.
3. Les niveaux 8 et 10 comptent aussi, quand ils sont présents.
4. Une fin compte au début de sa scène. Le joueur peut passer la scène.
5. Une fin vue est enregistrée pour toujours.

| Fin | Niveau de la scène | Route demandée |
|---|---|---|
| Ryan + Conrad | 11 | Route Ryan + Conrad |
| Ryan | 13 | Route Ryan |
| Conrad | 14 | Route Conrad |
| Alexander | 15 | Route Alexander |

---

## 5. Items

### 5.1 Progression

| Groupe | Items | Min. | Max. |
|---|---|---|---|
| Niveaux | 14 items, car le premier niveau du dragon de départ est ouvert | 14 | 14 |
| Routes | Ryan, Conrad, Ryan + Conrad, Alexander | 4 | 4 |
| Zones | Tête, ailes, ventre, queue, pattes groupées ou séparées | 5 | 24 |
| Éponges | Unique, ou une par dragon | 1 | 3 |
| Outils | Seau, pistolet à eau, bouton du portail, jukebox, escabeau, pied-de-biche, trousse de soins, poubelle | 8 | 8 |
| Caisses | 2 items « Caisse » identiques | 2 | 2 |
| Support | `single` : 1 item complet / `split` : support + gaine | 1 | 6 |
| Confiance progressive | 3 paliers | 3 | 9 |
| **Total, `adult_content: true`** | | **38** | **70** |

Avec `adult_content: false`, le niveau 8, le support, la gaine et la confiance progressive sont retirés. Le pied-de-biche et les caisses restent, car ils ne sont pas du contenu adulte :

| Groupe | Min. | Max. |
|---|---|---|
| Niveaux | 13 | 13 |
| Routes | 4 | 4 |
| Zones | 5 | 24 |
| Éponges | 1 | 3 |
| Outils | 8 | 8 |
| Caisses | 2 | 2 |
| **Total, `adult_content: false`** | **33** | **54** |

Le seau et le pistolet à eau sont aussi des items **[Décidé]**. Ils sont communs aux trois dragons. Avec `start_with_nothing: false`, ils sont donnés au départ, avec l'éponge.

La route Alexander contient aussi Ryan + Conrad, car le jeu le demande.

#### Nombre d'items de zone [Décidé]

| | `paw_unlock: grouped` | `paw_unlock: split` |
|---|---|---|
| `zone_unlock: shared` | 5 | 8 |
| `zone_unlock: per_dragon` | 15 | 24 |

Avec `split`, les checks de propreté par zone sont aussi séparés par patte. Seules les pattes sales du niveau comptent.

#### Support en un ou deux items [Décidé]

| `mount_unlock` | Items | Effet |
|---|---|---|
| `single` | Support | Le support est complet. Le dragon peut l'utiliser |
| `split` | Support + gaine | Le support seul se monte, mais le dragon ne peut pas l'utiliser. Il faut aussi la gaine |

Dans le jeu normal, le support et la gaine arrivent dans deux caisses différentes. Dans Archipelago, les caisses ne les contiennent plus :

- Quand le joueur reçoit « Support » ou « Gaine », l'objet apparaît **directement dans la station**, sans caisse.
- Si le joueur n'est pas dans un niveau, l'objet apparaît au prochain niveau.
- Avec `per_dragon`, l'objet apparaît seulement dans les niveaux de ce dragon.

#### Caisses [Décidé]

| Objet | Rôle |
|---|---|
| Item « Caisse » ×2 | Chaque item fait apparaître une caisse fermée dans la station |
| Item « Pied-de-biche » | Permet d'ouvrir les caisses |
| Check « Première caisse ouverte » | 1 caisse + pied-de-biche |
| Check « Deuxième caisse ouverte » | 2 caisses + pied-de-biche |

- Les caisses peuvent être ouvertes dans n'importe quel niveau. **[À tester]**
- Une caisse ouverte ne revient pas.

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
- Avec les réglages par défaut, il y en a environ 90 à 140, selon le nombre de zones sales.
- Si le joueur n'a pas de seau, ou n'est pas dans un niveau, le remplissage attend le bon moment. **[Proposé]**

### 5.4 Pièges [Décidé]

Il n'y a aucun piège par défaut (`trap_percentage: 0`). Le joueur choisit la part du remplissage qui devient des pièges.

| Piège | Effet |
|---|---|
| Éternuement | Le dragon se salit un peu |
| Éponge cachée | L'éponge disparaît, même de la main, puis revient |
| Musique accélérée | La musique passe en accéléré |
| Dragon têtu | Le dragon refuse de bouger pendant un moment |
| Téléportation | Le joueur arrive à un point au hasard, dans une liste de points sûrs |
| Météo **[Proposé]** | La météo du niveau change au hasard pendant un moment : pluie, nuit, etc. |

| Réglage | Valeur [Décidé] |
|---|---|
| Durée : éponge cachée, musique accélérée, dragon têtu | 10 secondes |
| Éternuement | 10 % de saleté en plus, une seule fois |
| Téléportation | Immédiate |
| Météo | 10 secondes, puis retour à la météo du niveau **[Proposé]** |

---

## 6. Checks

### 6.1 Checks fixes

| Check | Nombre |
|---|---|
| Niveau lancé, par exemple « Ryan 1 - Lancé » | 15 |
| Niveau terminé | 15 |
| Étapes de dialogue, avec `dialogue_checks: steps` | 42 |
| Niveau 1 : tutoriel du téléphone | 1 |
| Niveau 2 : toutes les branches jetées | 1 |
| Niveau 5 : toutes les blessures soignées | 1 |
| Niveau 6 : chaque botte jetée | 2 |
| Niveau 8 : support monté | 1 |
| Caisses ouvertes, une fois chacune dans la run | 2 |
| Niveau 9 : toutes les questions posées | 1 |
| Niveau 10 : panier, œuf, jambon, raisin, melon | 5 |
| **Total** | **86** |

Sans le niveau 8, il reste 81 checks fixes.

#### Étapes de dialogue [Décidé]

| Étape | Niveaux | Nombre |
|---|---|---|
| Introduction finie | 1 à 15 | 15 |
| Dialogue du milieu fini | Tous, sauf 8 et 10 | 13 |
| Dialogue de fin fini | Tous, sauf 10 | 14 |
| **Total** | | **42** |

- `simple` : un seul check de dialogue par niveau, donc 15.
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
| Mettre le dragon sur le dos | 1 | 3 |
| Faire baisser la tête | 1 | 3 |
| **Total** | **7** | **21** |

- `once` : une seule fois dans la run, avec n'importe quel dragon.
- `per_dragon` : une fois pour Ryan, une fois pour Conrad, une fois pour Alexander.
- Logique : accès à un niveau où le dragon accepte cette position. **[À tester]**
- Confirmé en jeu : le joueur choisit la patte que le dragon lève.
- Gauche et droite sont celles du dragon, pas celles du joueur.
- Le check part quand la position est atteinte, pas quand le joueur touche le dragon.

**Toucher [Décidé]** : toucher chaque partie de chaque dragon une première fois, avec la main (clic gauche).

| Partie | Ryan | Conrad | Alexander |
|---|---|---|---|
| Tête | 1 | 1 | 1 |
| Ailes | 1 | 1 | 1 |
| Ventre | 1 | 1 | 1 |
| Patte avant gauche | 1 | 1 | 1 |
| Patte avant droite | 1 | 1 | 1 |
| Patte arrière gauche | 1 | 1 | 1 |
| Patte arrière droite | 1 | 1 | 1 |
| Queue | 1 | 1 | 1 |
| **Total** | **8** | **8** | **8** |

- Il y a donc 24 checks, toujours séparés par dragon.
- Pour le lavage, l'option `paw_unlock` choisit entre un item pour les 4 pattes et un item par patte. Elle ne change pas les checks de toucher.
- Le check part au premier contact, dans n'importe quel niveau de ce dragon.
- Les items de zone ne bloquent pas la main. Ils bloquent seulement le lavage.
- Les parties intimes ne comptent pas.
- Un seul clic peut donner deux checks, par exemple « patte touchée » puis « patte levée ».

**Autres interactions [Décidé]**

| Check | Nombre |
|---|---|
| Caresser le visage jusqu'à l'animation de cœur, une fois par dragon | 3 |
| Changer la musique, une fois dans la run | 1 |
| Appuyer sur le bouton d'ouverture du portail, une fois dans la run | 1 |
| **Total** | **5** |

Le check du cœur part quand l'animation commence, pas au premier contact.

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
5. Seules les zones sales du niveau deviennent des checks.

Total en mode `global`, avec `pose_checks: once` et `dialogue_checks: steps`. Ajoute 14 avec `per_dragon`. Avec `simple`, retire 27, ou 26 sans le niveau 8 :

| Échelon | Paliers par niveau | `adult_content: true` | `adult_content: false` |
|---|---|---|---|
| 1 % | 100 | 1437 | 1417 |
| 5 % | 20 | 397 | 377 |
| 10 % | 10 | 267 | 247 |
| 25 % | 4 | 189 | 169 |
| 50 % | 2 | 163 | 143 |

Les totaux des modes `zones` et `zones_percent` dépendent des zones sales de chaque niveau. **[À tester]**

### 6.4 Checks adultes (`adult_content: true`)

| Check | Niveaux | Nombre |
|---|---|---|
| Finition spéciale | 2, 8, 9, 10, 11, 12, 13, 14, 15 | 9 |
| Support utilisé | 8, 10, 11, 12, 13, 15 | 6 |
| **Total** | | **15** |

- Les dragons refusent dans certains autres niveaux. Le mod ne force pas ces refus.
- Niveau 14 : les lignes du support existent, mais sont classées comme inutilisées. **[À tester]**

### 6.5 Minimum et maximum

Calcul fait sur toutes les combinaisons d'options.

**Locations**

| | `adult_content: true` | `adult_content: false` |
|---|---|---|
| **Minimum** | **123** | **104** |
| **Maximum en mode `global`** | **1451** | **1431** |
| **Maximum théorique en mode `zones_percent`** | **10551** | **10531** |

Avec la limite par défaut du `host.yaml` (5 %) :

| | `adult_content: true` | `adult_content: false` |
|---|---|---|
| Maximum en mode `global` | 411 | 391 |
| Maximum théorique en mode `zones_percent` | 2231 | 2211 |

- Minimum : `dialogue_checks: simple`, `pose_checks: once`, `clean_percent_step: 100`.
- Maximum : `dialogue_checks: steps`, `pose_checks: per_dragon`, `clean_percent_step: 1`.
- Le maximum théorique demande aussi `paw_unlock: split`. Il suppose que les 8 zones sont sales dans les 13 niveaux avec lavage. Le vrai nombre sera plus bas. **[À tester]**

**Items**

| | `adult_content: true` | `adult_content: false` |
|---|---|---|
| Progression, minimum | 38 | 33 |
| Progression, maximum | 70 | 54 |
| Useful, minimum | 15 | 15 |
| Useful, maximum | 33 | 33 |
| **Progression + useful, minimum** | **53** | **48** |
| **Progression + useful, maximum** | **103** | **87** |

- Progression, minimum : toutes les options sur `shared`, `single`, `grouped`.
- Progression, maximum : toutes les options sur `per_dragon` et `split`.
- Useful, maximum : `sponge_unlock: per_dragon` et `sponge_upgrades: per_sponge`.
- Ces nombres comptent les items donnés au départ. Avec `start_with_nothing: false`, l'équipement de base est donné dès le début : 5 items, ou 7 avec `sponge_unlock: per_dragon`. Du remplissage prend leur place.

**Remplissage et pièges au minimum**

| | `adult_content: true` | `adult_content: false` |
|---|---|---|
| Moins de locations, plus d'items | 123 − 103 = **20** | 104 − 87 = **17** |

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
| Niveaux 11 à 15 | En plus : au moins une route | En plus : au moins une route |

- Il y a toujours 14 items de niveau, ou 13 sans le niveau 8 : 4 pour le dragon de départ et 5 pour chaque autre dragon. Conrad en a un de moins sans le niveau 8.
- `random` existe déjà dans Archipelago pour ce type d'option. Il tire un des trois dragons au hasard à la génération.

Sans le niveau 8, Conrad a 4 cases : 1, 2, 4 et 5. Le troisième « Conrad progressif » ouvre Conrad 4, ou le deuxième si Conrad est le dragon de départ.

### 7.2 Checks

| Check | Condition, en plus de l'accès au niveau |
|---|---|
| Niveau lancé | Aucune |
| Introduction finie | Aucune |
| Dialogue du milieu fini | Même condition que le lavage du niveau **[À tester]** |
| Dialogue de fin fini | Même condition que « Niveau terminé » |
| Position du dragon | Aucune, si le niveau la permet |
| Animation de cœur | Accès à un niveau de ce dragon |
| Musique changée | Jukebox |
| Bouton du portail appuyé | Bouton du portail |
| Positions, toucher, cœur, lavage | En plus : bouton du portail, car le dragon doit entrer |
| Partie touchée | Accès à un niveau de ce dragon |
| Propreté d'une zone | Éponge du dragon + seau + zone |
| Propreté globale à 100 % | Éponge + seau + toutes les zones sales du niveau |
| Propreté globale, paliers plus bas | Éponge + seau + une partie des zones **[À tester]** |
| Niveau terminé, avec lavage | Éponge + seau + pistolet à eau + toutes les zones sales + outils du niveau |
| Niveaux 2 et 6, lavage et fin | Poubelle |
| Niveau 5, lavage et fin | Trousse de soins |
| Alexander, plus de 80 % | Escabeau, avec `logic_difficulty: easy` **[Décidé]** |
| Première caisse ouverte | 1 caisse + pied-de-biche, dans n'importe quel niveau |
| Deuxième caisse ouverte | 2 caisses + pied-de-biche, dans n'importe quel niveau |
| Niveau 8, support monté | Support |
| Niveau 8 terminé | Support + gaine si `split` + confiance ×3 |
| Finition spéciale | Confiance ×3 |
| Support utilisé | Support + gaine si `split` + confiance ×2 **[À tester]** |

**Confirmé en jeu :** l'éponge nettoie seulement quand elle est mouillée avec le seau. L'éponge et le seau vont donc toujours ensemble dans la logique. Le pistolet à eau seul n'enlève pas la saleté. Il rince le savon, et il faut tout rincer pour finir le niveau.

**Le jeu a deux barres :** « PROPRE » et « SAVONNEUX ». Les checks de propreté suivent la barre « PROPRE ». Le check « Niveau terminé » demande aussi le rinçage.

Le pistolet à eau est-il nécessaire pour les checks de propreté ? Cela dépend du jeu **[À tester]** :

| Si « PROPRE » monte... | Condition des checks de propreté |
|---|---|
| dès le passage de l'éponge | Éponge + seau + zone |
| seulement après le rinçage | Éponge + seau + pistolet à eau + zone |

L'escabeau n'est pas obligatoire dans le jeu : toucher Alexander le fait aussi se baisser.

### 7.3 Début de partie [Décidé]

`start_with_nothing` choisit seulement si le joueur commence avec l'équipement de base. Cette option n'a aucun lien avec les dragons ni avec les zones.

| `start_with_nothing` | Équipement au départ |
|---|---|
| `false` (par défaut) | Éponge, seau, pistolet à eau, bouton du portail, jukebox |
| `true` (run difficile) | Aucun. Ces objets sont des items à recevoir |

- `true` est un choix volontaire pour une run difficile. Le début lent est normal : il faut l'éponge, le seau et une zone avant le premier lavage.
- **Bouton du portail :** confirmé en jeu, le dragon entre seulement quand le joueur ouvre le portail. Sans cet item, le dragon reste dehors. Les positions, le toucher et le lavage sont alors impossibles.
- **Jukebox :** sans cet item, le joueur ne peut pas changer la musique.
- Avec `sponge_unlock: per_dragon` et `false`, le joueur reçoit les 3 éponges au départ.
- Les autres outils sont toujours des items : escabeau, pied-de-biche, trousse de soins, poubelle, support.
- Les zones sont toujours des items. Aucune n'est donnée au départ, dans les deux cas.

Checks accessibles au départ, sans aucun item :

| Check | Nombre |
|---|---|
| Premier niveau lancé et introduction | 2 |
| Positions | 7 |
| Parties du dragon de départ à toucher | 8 |
| Animation de cœur du dragon de départ | 1 |
| Musique et bouton du portail | 2 |
| **Total avec Conrad ou Alexander** | **20** |
| Tutoriel du téléphone, seulement à Ryan 1 | 1 |
| **Total avec Ryan** | **21** |

Ces totaux valent pour `start_with_nothing: false`. Avec `true`, le portail est fermé et le jukebox bloqué. Il reste seulement :

| Check | Nombre |
|---|---|
| Premier niveau lancé | 1 |
| Introduction, si elle part avant l'entrée du dragon | 0 ou 1 **[À tester]** |
| Tutoriel du téléphone, seulement à Ryan 1 | 0 ou 1 **[À tester]** |
| **Total** | **1 à 3** |

Le risque d'échec de génération est donc **élevé** avec `true`, surtout en solo. Voir la section 7.4.


- Ces nombres supposent que le dragon de départ accepte toutes les positions à son premier niveau. **[À tester]**
- Il n'y a pas d'autre sécurité pour l'instant : Archipelago ne place aucun item en avance.
- Ces checks devraient suffire pour éviter un échec de génération. Il faudra le vérifier avec beaucoup de générations, surtout en solo.

### 7.4 Départ avec `start_with_nothing: true`

**[Décidé] : choix A, aucune sécurité pour l'instant.** Si les générations en solo échouent trop souvent pendant les tests, on passe au choix B.

Avec 1 à 3 checks au départ, Archipelago peut échouer à placer les items. Choix possibles :

| Choix | Effet |
|---|---|
| A. Aucune sécurité | Fidèle à la run difficile. Échecs fréquents en solo |
| B. Le bouton du portail est placé tôt (`early_items`) | Le joueur le reçoit vite. Les 20 checks de départ s'ouvrent ensuite |
| C. Le bouton du portail est toujours donné | Le plus sûr. Un item de moins à attendre |

---

## 8. Menu Archipelago [Décidé]

```
 ARCHIPELAGO            Connecté : Joueur

 Ryan        [1 ✓] [2 ●] [3 ○] [4 🔒] [5 🔒]
 Conrad      [1 ●] [2 🔒] [3 🔒] [4 🔒] [5 🔒]
 Alexander   [1 🔒] [2 🔒] [3 🔒] [4 🔒] [5 🔒]

 Route : [Ryan] [Conrad 🔒] [Ryan + Conrad 🔒] [Alexander 🔒]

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
4. Un item reçu ouvre sa case tout de suite, avec un message.
5. Le choix de route du menu remplace les choix faits dans les dialogues.
6. Si la connexion est perdue, le joueur continue. Les checks partent au retour du serveur.

### 8.1 Zone bloquée en jeu [Décidé]

1. L'éponge ne nettoie pas une zone que le joueur n'a pas reçue.
2. Un message court dit quel item manque, par exemple « Zone Queue manquante ».
3. La zone est grisée sur le dragon, si c'est possible. **[À tester]** Piste : afficher une couleur par-dessus le corps, comme le fait Kobold Vision, avec notre propre code.
4. La zone redevient normale dès que l'item arrive.

### 8.2 Fenêtre Archipelago en jeu [Décidé]

Le joueur n'a pas besoin de garder le client texte ouvert. La fenêtre permet de :

- Lire les messages du serveur : items envoyés, items reçus, chat
- Écrire un message
- Demander un indice (`!hint`)
- Voir l'état de la connexion

La touche d'ouverture est réglable. Les touches du jeu sont bloquées pendant que le joueur écrit.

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

### 10.2 Cacher les parties intimes [À tester]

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
- Le chargeur utilise le `Newtonsoft.Json.dll` du jeu. `Archipelago.MultiClient.Net` en a aussi besoin. Il faut vérifier que les versions vont ensemble. **[À tester]**
- Le Drag'n Wash ModFramework n'est pas un prérequis **[Décidé]**. Il est fait pour BepInEx. Notre mod lit lui-même les sauvegardes, les drapeaux et les dialogues.

### 12.2 Identifiants des checks [Proposé]

Les identifiants sont fixes, même pour les checks inutilisés.

```
propreté = base + niveau × 1000 + zone × 100 + (pourcentage − 1)
```

- `niveau` : 1 à 15
- `zone` : 0 = global, 1 = tête, 2 = ailes, 3 = ventre, 4 = pattes groupées, 5 = queue, 6 à 9 = chaque patte
- Les autres checks commencent à `base + 20000`.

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
2. **Zones :** je n'ai vu aucune zone dans ces images. Notre mod peut les créer : chaque point du corps est lié à un os, donc on sait s'il appartient à la tête, à une aile, au ventre, à une patte ou à la queue.
3. **Reprise d'un niveau :** enregistrer `_CleaningMask` et `_RinsingMask`, puis les remettre. Il faut vérifier que l'on peut écrire dans ces images.
4. **Zone bloquée :** remettre l'ancienne image sur les zones non reçues, ou empêcher le lavage à cet endroit.

### 12.7 Piège météo et Weather Picker [Proposé]

Weather Picker change la météo du niveau. Il montre que le jeu permet de changer la météo pendant un niveau.

- On regarde comment il fait, avec la même méthode que pour le mod sandbox (voir 10.2).
- Si c'est une fonction du jeu, notre mod l'appelle avec son propre code. Weather Picker n'est alors pas un prérequis.
- À vérifier : la météo change-t-elle les dialogues ou la saleté ? Le piège doit seulement changer l'ambiance.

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

Par ordre d'importance :

1. Peut-on enregistrer et recharger la saleté exacte d'un dragon ? Piste : `_CleaningMask` et `_RinsingMask` (voir 12.6).
2. Peut-on créer les zones avec les os du modèle (voir 12.6) ?
3. Peut-on charger les niveaux dans le désordre, et commencer une run par Conrad 1 ou Alexander 1 ?
4. La barre « PROPRE » monte-t-elle avec l'éponge seule, ou après le rinçage ? Le mod peut lire cette barre ou les images de saleté (voir 12.6). Attention : des joueurs signalent une barre pleine alors qu'il reste des taches. Les paliers de 1 % demandent une mesure précise.
5. Les trois dragons ont-ils bien les 5 zones ?
6. Quelles zones sont sales dans chaque niveau ?
7. Peut-on descendre sous 0.4 pour les parties intimes ?
8. Peut-on changer de route sans casser les dialogues des niveaux 11 à 15 ?
9. Le support marche-t-il au niveau 14 ?
10. Quelles positions chaque dragon accepte-t-il, et à quels niveaux ? Surtout au premier niveau de chaque dragon, car `starting_dragon` peut choisir les trois.
11. Le dialogue du milieu part-il pendant le lavage, ou sans outil ?
12. Peut-on faire apparaître le support, la gaine et les caisses dans n'importe quel niveau ?
13. Combien de branches au niveau 2 et de blessures au niveau 5 ? Le nombre est-il toujours le même ? Cela décide si chacune peut devenir un check.
14. Le seau se vide-t-il ? Combien de temps l'éponge reste-t-elle mouillée ? À lire dans le code du jeu ou à mesurer avec un mod de test.
15. `Archipelago.MultiClient.Net` marche-t-il avec le `Newtonsoft.Json` du jeu ?

### Tests déjà réglés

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
- TomXV : Drag'n Wash Localization, source de la structure des niveaux et de la langue choisie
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
| Zones, `shared` | Wash Zone: Wings | Zone : Ailes |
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
| Pièges | Sneeze Trap | Éternuement |
| Pièges | Hidden Sponge Trap | Éponge cachée |
| Pièges | Fast Music Trap | Musique accélérée |
| Pièges | Stubborn Dragon Trap | Dragon têtu |
| Pièges | Teleport Trap | Téléportation |
| Pièges | Weather Trap | Météo |

Il y a 117 noms d'items au total, avec toutes les variantes. Une partie en utilise seulement quelques-uns.

### 16.3 Checks avec deux versions

| Censuré (`true`) | Non censuré (`false`) | Français censuré | Français non censuré |
|---|---|---|---|
| Conrad 4 - Bonus | Conrad 4 - Special Finish | Conrad 4 - Bonus | Conrad 4 - Finition spéciale |
| Conrad 4 - Stand Used | Conrad 4 - Mount Used | Conrad 4 - Support utilisé | Conrad 4 - Chevalet utilisé |
| Conrad 3 - Stand Assembled | Conrad 3 - Mount Assembled | Conrad 3 - Support monté | Conrad 3 - Chevalet monté |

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
| Ryan 1 - Phone Tutorial | Ryan 1 - Tutoriel du téléphone |
| Conrad 1 - All Sticks Thrown Away | Conrad 1 - Toutes les branches jetées |
| Conrad 2 - All Wounds Bandaged | Conrad 2 - Toutes les blessures soignées |
| Alexander 2 - First Boot Thrown Away | Alexander 2 - Première botte jetée |
| Alexander 2 - Second Boot Thrown Away | Alexander 2 - Deuxième botte jetée |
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
| Ryan - Head Touched (et les 7 autres parties) | Ryan - Tête touchée |
| Ryan - Heart Animation | Ryan - Animation de cœur |
| Music Changed | Musique changée |
| Gate Button Pressed | Bouton du portail appuyé |

---

## 17. Sources

- Structure des niveaux et dialogues : fichier `Translations/fr/strings.csv` de [dragnwash-localization](https://github.com/TomXV/dragnwash-localization)
- Contenu des niveaux et routes : [guide GG Guides](https://ggguides.com/walkthrough/dragn-wash-walkthrough-guide/)
- Limite dans le `host.yaml` : [PowerWash Simulator AP](https://github.com/SWCreeperKing/PowerwashSimAP) et [Settings API d'Archipelago](https://github.com/ArchipelagoMW/Archipelago/blob/main/docs/settings%20api.md)
- Saleté et chargeur : code source de [Kobold Vision](https://github.com/KrazenLabs/dnw-koboldvision-mod) et du [DnW Mod Loader](https://github.com/KrazenLabs/dnw-modloader)
- ModFramework : [dragnwash-modframework](https://github.com/TomXV/dragnwash-modframework)
- Réduction jusqu'à 0.4 : observation de l'auteur du projet dans le mod sandbox
