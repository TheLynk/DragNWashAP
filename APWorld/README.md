# APWorld Drag'n Wash

Version 0.1.17, pour Archipelago 0.6.8 ou plus. Nom de jeu Archipelago : « Drag'n Wash ».

Base : `docs/DragNWash-Archipelago-design.md`. C'est la source de vérité.

| Fichier de `dragnwash/` | Contenu | Section du document |
|---|---|---|
| `archipelago.json` | Jeu, version, auteurs | |
| `world.py` | Classe World, `host.yaml`, données envoyées au jeu | 3.1 |
| `data.py` | Cases de niveau, zones sales, routes, fins | 6.3, 8.3 |
| `options.py` | Options YAML | 3 |
| `items.py` | Items, identifiants, pièges | 5, 16 |
| `locations.py` | Checks, identifiants | 6, 12.2, 16 |
| `regions.py` | Menu, cases, dragons | 7.1 |
| `rules.py` | Logique et goals | 4, 7 |
| `web_world.py`, `docs/` | Page du jeu et guide, en anglais | |
| `test/` | Tests automatiques | |

## Créer le fichier `.apworld`

1. Copie le dossier `dragnwash` dans le dossier `worlds` du code source d'Archipelago.
2. Lance `python Launcher.py "Build APWorlds" -- "Drag'n Wash"`.
3. Prends `build/apworlds/dragnwash.apworld`.

Le `.gitignore` exclut le `.apworld`. Mets-le dans les versions publiées sur GitHub.

## Lancer les tests

1. Copie le dossier `dragnwash` dans `worlds`.
2. Lance `python -m pytest worlds/dragnwash`.
