# DnW Archipelago : mod client 0.1.32

Client Archipelago pour Drag'n Wash, pour le DnW Mod Loader. Contenu 18+.

## Installer

1. Désactive le mod de test « DnW AP Probe ». Les deux mods utilisent F1 et bloquent les mêmes objets.
2. Dans le DnW Mod Manager, choisis « Install from zip... ». Prends le zip du mod.
3. Lance le jeu. Clique sur le bouton « Archipelago » du menu principal.
4. Écris le serveur, ton nom et le mot de passe. Clique sur « Connexion ».

## Utiliser

| Action | Comment |
|---|---|
| Lancer un niveau | Clique sur une case, puis sur « Jouer » |
| Ouvrir la fenêtre pendant un niveau | F1. Le jeu est en pause |
| Écrire un message ou demander un indice | Dans la fenêtre, champ du bas |
| Lire les messages | En bas à gauche de l'écran, lecture seule |
| Voir le nombre de checks restants | En haut à droite de l'écran |
| Voir le nom des checks restants | F1 pendant un niveau, liste de gauche. Jaune : possible maintenant |
| Voir le pourcentage de propreté | Sur la barre « PROPRE » du jeu |
| Mesurer la saleté (outil temporaire) | Menu Archipelago, bouton « Mesurer la saleté ». Le résultat est dans `dirt-data.txt`, dans le dossier du mod |

- Un niveau quitté recommence à 0. Les checks envoyés restent faits.
- Le mod n'écrit jamais dans la sauvegarde du jeu. La run est dans le dossier `Archipelago`, à côté des sauvegardes.
- Les zones verrouillées du dragon sont grises pendant le lavage. Réglage : `GreyLockedZones`.
- Le jeu continue de tourner quand sa fenêtre perd le focus. Réglage : `RunInBackground`.
- Le réglage `Language` vaut `auto` : langue de DragNWashLocalization, sinon anglais.

En cas de problème, envoie `archipelago-log.txt`. Il est dans le dossier du mod. Il ne contient pas le mot de passe, mais il contient l'adresse du serveur et les messages de la partie.

## Compiler

`build.sh` utilise Mono (`mcs`). Donne deux dossiers : `UNITY` (modules `UnityEngine.*`) et `MULTICLIENT` (Archipelago.MultiClient.Net 6.7.1, version net45). Le résultat est dans `bin/`.

| Dossier | Contenu |
|---|---|
| `src/Core/` | Règles, options, sauvegarde de la run, connexion. Aucun code Unity |
| `src/Game/` | Niveaux, blocages, checks, pièges, interface |
| `lang/` | Textes. Un fichier par langue |
| `tests/` | Comparaison des règles avec l'APWorld, test avec un vrai serveur, création des fichiers `lang` |

Bibliothèque utilisée : [Archipelago.MultiClient.Net](https://github.com/ArchipelagoMW/Archipelago.MultiClient.Net), licence MIT.
