# Drag'n Wash Archipelago

Randomizer Archipelago pour le jeu Drag'n Wash (contenu 18+, publication prévue sur le Discord AP After Dark).
Licence prévue : MIT. Code source public. Projet fait avec l'aide d'une IA (voir docs, section 15.3).

## Structure

| Dossier | Contenu |
|---|---|
| `docs/` | Documents du projet (en français) |
| `docs/DragNWash-Archipelago-design.md` | Document de conception : options, goals, items, checks, logique, technique, tests. **Source de vérité.** |
| `docs/DragNWash-a-faire-sur-ma-save.md` | Liste des tests en jeu, avec les résultats |
| `docs/DragNWash-fiche-de-test.md` | Ancienne fiche de test (début du projet) |
| `docs/archive/` | Ancienne copie du document de conception (17 décembre 2026) |
| `Plugin/DnWAPProbe/` | Mod de test « DnW AP Probe » 0.2.12 pour le DnW Mod Loader (source C#, stub, script de build, paquet zip) |
| `Plugin/DnWArchipelago/` | Mod client Archipelago 0.1.32 pour le DnW Mod Loader (source C#, langues, tests) |
| `Plugin/reference/` | Liste des classes du jeu (version 11/4/2026_317a98f0) |
| `docs/DragNWash-tests-APWorld.md` | Tests à faire pour l'APWorld, en jeu et côté Archipelago |
| `APWorld/dragnwash/` | APWorld Archipelago 0.1.17 (Python) |

## État (30 décembre 2026)

- Design : presque complet. Les totaux de la section 6.5 sont à jour. Reste : les points [À tester].
- Mod de test : lecture du jeu, blocage et masquage des outils, zones bloquées, menu des niveaux (F1), censure. Tout est confirmé en jeu.
- APWorld : version 0.1.17 écrite pour Archipelago 0.6.8. La génération marche. Les zones sales sont mesurées. Les tests en jeu (partie A) et les tests Archipelago (partie B) sont faits. Reste : les tests avec le mod client (partie C).
- Mod client 0.1.32 : 3 runs de 10 niveaux sont allées jusqu'au goal en jeu (la dernière avec les mods 0.1.14 à 0.1.19). Reste : la suite des tests en jeu (partie C).

## Légende du document de conception

- **[Décidé]** : choix fait.
- **[Proposé]** : idée acceptée en principe, à valider.
- **[À décider]** : question ouverte.
- **[À tester]** : dépend d'un test en jeu.
