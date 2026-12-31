"""Writes lang/en.json and lang/fr.json: names come from the APWorld (English) and from the tables below (French).
Usage: python make_lang.py <Archipelago folder with worlds/dragnwash> <lang folder>"""
import json
import sys

sys.path.insert(0, sys.argv[1])
from worlds.dragnwash import data, items, locations  # noqa: E402

TEXTS = {
    # key: (English, French)
    "title": ("Archipelago", "Archipelago"),
    "host": ("Server", "Serveur"),
    "name": ("Slot name", "Nom du joueur"),
    "password": ("Password", "Mot de passe"),
    "paste": ("Paste", "Coller"),
    "connect": ("Connect", "Connexion"),
    "connecting": ("Connecting...", "Connexion en cours..."),
    "disconnect": ("Disconnect", "Déconnexion"),
    "close": ("Close", "Fermer"),
    "quit": ("Quit", "Quitter"),
    "online": ("Connected: {0}", "Connecté : {0}"),
    "waiting": ("Connection lost. The mod tries again. You can continue to play.", "Connexion perdue. Le mod réessaie. Tu peux continuer à jouer."),
    "offline": ("Not connected", "Pas connecté"),
    "goal_levels": ("Goal: {0} / {1} levels", "Objectif : {0} / {1} niveaux"),
    "goal_any": ("Goal: see one romance ending ({0} / {1})", "Objectif : voir une fin de romance ({0} / {1})"),
    "goal_all": ("Goal: see the romance endings ({0} / {1})", "Objectif : voir les fins de romance ({0} / {1})"),
    "goal_one": ("Goal: see the ending of {2} ({0} / {1})", "Objectif : voir la fin de {2} ({0} / {1})"),
    "goal_done": ("Goal complete!", "Objectif atteint !"),
    "play": ("Play", "Jouer"),
    "restart": ("Restart this level", "Recommencer ce niveau"),
    "run_checks": ("Checks done: {0} / {1}", "Checks faits : {0} / {1}"),
    "run_possible": ("Checks possible now: {0}", "Checks possibles maintenant : {0}"),
    "finished": ("COMPLETED", "FINI"),
    "choose": ("Choose a level.", "Choisis un niveau."),
    "case_checks": ("{0} / {1} checks", "{0} / {1} checks"),
    "case_possible": ("{0} possible now", "{0} possibles maintenant"),
    "case_missing": ("Missing: {0}", "Manque : {0}"),
    "locked": ("Locked", "Bloqué"),
    "legend": ("Grey: locked. White: open, nothing to do now. Yellow: checks possible. Green: all done. COMPLETED: you finished the level.",
               "Gris : bloqué. Blanc : ouvert, rien à faire maintenant. Jaune : checks possibles. Vert : tout est fait. FINI : tu as terminé le niveau."),
    "back": ("Back to the Archipelago menu", "Retour au menu Archipelago"),
    "back_info": ("The level starts again from 0. The checks stay done.", "Le niveau recommencera à 0. Les checks restent faits."),
    "resume": ("Resume", "Reprendre"),
    "send": ("Send", "Envoyer"),
    "hint": ("Hint", "Indice"),
    "say_info": ("Message or command (!hint)", "Message ou commande (!hint)"),
    "remaining": ("Checks left in this level: {0}", "Checks restants dans ce niveau : {0}"),
    "remaining_possible": ("Possible now: {0}", "Possibles maintenant : {0}"),
    "remaining_none": ("All checks of this level are done", "Tous les checks de ce niveau sont faits"),
    "nothing_left": ("No more checks are possible here now.", "Plus aucun check possible ici pour l'instant."),
    "litter_locked": ("{0} is missing: sticks and boots stay on the dragon", "{0} : il te manque cet item. Les branches et les bottes restent sur le dragon"),
    "list_info": ("Checks left. Yellow: possible now. Grey: an item is missing.", "Checks restants. Jaune : possible maintenant. Gris : il manque un item."),
    "censor/Alexander_4_required/2": ("I could not help but notice the... device, over there.", "Je n'ai pu m'empêcher de remarquer l'... appareil, là-bas."),
    "censor/Alexander_4_required/3": ("It is a jukebox, is it not?", "C'est un jukebox, n'est-ce pas ?"),
    "censor/Alexander_4_required/9": ("I think I would like to pick a song?", "Je crois que j'aimerais choisir une chanson ?"),
    "censor/Conrad_required_1/1": ("Sooo... I was wondering", "Alors... Je me demandais"),
    "censor/Conrad_required_1/2": ("You do the claws here too, yeah?", "Vous faites aussi les griffes ici, ouais ?"),
    "censor/Conrad_required_1/3": ("Nice. That's what I like to hear.", "Cool. C'est ce que je veux entendre."),
    "censor/Conrad_required_1/4": ("And the scales? They have to shine.", "Et les écailles ? Faut que ça brille."),
    "censor/Conrad_required_1/5": ("Great! Other washes always forget the claws.", "Nickel ! Les autres lavages oublient toujours les griffes."),
    "censor/Conrad_required_1/6": ("Take your time, yeah?", "Prends ton temps, ouais ?"),
    "censor/Conrad_required_1/other": ("You're doing fine so far. Heh heh.", "Tu t'en sors bien pour l'instant. Hé hé."),
    "censor/Conrad_required_1/choice1": ("Of course!", "Bien sûr !"),
    "censor/Conrad_required_1/choice2": ("Um... I think so.", "Euh... je crois."),
    "censor/Conrad_required_1/only": ("Got it.", "Compris."),
    "censor/Conrad_Intro_4/word1": ("chevalet|\\bmount\\b|\\bstand\\b|\\brack\\b", "chevalet|\\bmount\\b|\\bstand\\b|\\brack\\b"),
    "censor/Conrad_Intro_4/text1": ("I just need a good wash. And some music would be nice too.", "J'ai juste besoin d'un bon lavage. Et un peu de musique, ça me dirait bien aussi."),
    "censor/Conrad_Intro_4/word2": ("m'entraîne|practi[cs]e|\\btrain", "m'entraîne|practi[cs]e|\\btrain"),
    "censor/Conrad_Intro_4/text2": ("I want to look perfect for Ryan.", "Faut que je sois impeccable pour Ryan."),
    "censor/ryan_food_dialogue/word1": ("bien monté|\\bhung\\b|well.endowed|\\bpacking\\b", "bien monté|\\bhung\\b|well.endowed|\\bpacking\\b"),
    "censor/ryan_food_dialogue/text1": ("He is, like. SUPER funny.", "Il est genre. SUPER drôle."),
    "censor/Ryan_ham_dialog/word1": ("c'est chaud|that'?s hot|\\bhot\\b", "c'est chaud|that'?s hot|\\bhot\\b"),
    "censor/Ryan_ham_dialog/text1": ("<size=60%> impressive.", "<size=60%> impressionnant."),
    "censor/Conrad_Outro_1/1": ("The wash was okay.", "Le lavage, ça allait."),
    "censor/Conrad_Outro_1/2": ("But every other wash I went to had a big towel.", "Mais tous les autres lavages où je suis allé avaient une grande serviette."),
    "censor/Conrad_Outro_1/3": ("No big deal! Just get a towel!", "C'est pas grave ! Trouve une serviette !"),
    "censor/Conrad_Outro_1/4": ("Any good washer has a towel for dragons.", "Tout bon laveur a une serviette pour les dragons."),
    "censor/Conrad_Outro_1/other": ("Good. Now let me out.", "Bien. Allez, laisse-moi sortir."),
    "censor/Conrad_Outro_1/choice1": ("I'll order one, promise!", "Je vais en commander une, promis !"),
    "censor/Conrad_Outro_1/choice2": ("Sorry...", "Désolé..."),
    "censor/Conrad_Outro_1/only": ("Okay. I'll order a towel.", "D'accord. Je vais commander une serviette."),
    "zone_locked": ("{0} is missing", "{0} : il te manque cet item"),
    "item_locked": ("{0} is missing", "{0} : il te manque cet item"),
    "level_done": ("Level completed!", "Niveau terminé !"),
    "sponge_hidden": ("The sponge is hidden!", "L'éponge est cachée !"),
    "trap": ("Trap: {0}", "Piège : {0}"),
    "death": ("{0} died. Back to the start point.", "{0} est mort. Retour au point de départ."),
    "refill_wait": ("Bucket Refill waiting: {0}", "Seaux remplis en attente : {0}"),
    "load_failed": ("The level did not start. See archipelago-log.txt.", "Le niveau n'a pas démarré. Voir archipelago-log.txt."),
    "game_options": ("Game menu", "Menu du jeu"),
    "probe_on": ("Turn off the test mod (DnW AP Probe).", "Désactive le mod de test (DnW AP Probe)."),
    "clean_all": ("{0}% Clean", "Propre à {0} %"),
    "clean_zone": ("{0} Clean", "{0} : propre"),
    "clean_zone_percent": ("{0} {1}% Clean", "{0} : propre à {1} %"),
}

ZONES = {"Head": "Tête", "Belly": "Ventre", "Tail": "Queue", "Paws": "Pattes", "Front Left Paw": "Patte avant gauche",
         "Front Right Paw": "Patte avant droite", "Back Left Paw": "Patte arrière gauche", "Back Right Paw": "Patte arrière droite"}
MASCULINE = {"Ventre"}

ITEMS = {
    "Unlock Story Ryan": "Histoire de Ryan débloquée", "Unlock Story Conrad": "Histoire de Conrad débloquée",
    "Unlock Story Ryan + Conrad": "Histoire de Ryan + Conrad débloquée", "Unlock Story Alexander": "Histoire d'Alexander débloquée",
    "Sponge": "Éponge", "Bucket": "Seau", "Water Gun": "Pistolet à eau", "Step Ladder": "Escabeau", "Crowbar": "Pied-de-biche",
    "Crate": "Caisse", "First Aid Kit": "Trousse de soins", "Trash Can": "Poubelle", "Gate Control": "Bouton du portail",
    "Jukebox": "Jukebox", "Faucet": "Robinet", "Phoenix Feather": "Plume de phénix", "Picnic Egg": "Œuf du pique-nique",
    "Picnic Ham": "Jambon du pique-nique", "Picnic Grapes": "Raisin du pique-nique", "Picnic Melon": "Melon du pique-nique",
    "Progressive Sponge Size": "Éponge plus large", "Progressive Soap Duration": "Savon qui dure",
    "Progressive Scrubbing Speed": "Nettoyage plus rapide", "Progressive Water Pressure": "Jet plus puissant",
    "Progressive Walk Speed": "Vitesse de marche", "Jump Boost": "Saut", "Bucket Refill": "Seau rempli",
    "Hidden Sponge Trap": "Éponge cachée", "Music Change Trap": "Changement de musique", "Stubborn Dragon Trap": "Dragon têtu",
    "Teleport Trap": "Téléportation", "Weather Trap": "Météo", "Progressive Trust": "Confiance progressive",
    "Progressive Arousal": "Excitation progressive", "Stand": "Support", "Mount": "Chevalet",
    "Stand Attachment": "Accessoire du support", "Mount Sleeve": "Gaine du chevalet",
}

CHECKS = {
    "Started": "Lancé", "Completed": "Terminé", "Intro Dialogue": "Introduction", "Middle Dialogue": "Dialogue du milieu",
    "Ending Dialogue": "Dialogue de fin", "Dialogue": "Dialogue", "Bonus": "Bonus", "Special Finish": "Finition spéciale",
    "Stand Used": "Support utilisé", "Mount Used": "Chevalet utilisé", "Stand Assembled": "Support monté",
    "Mount Assembled": "Chevalet monté", "All Wounds Bandaged": "Toutes les blessures soignées",
    "All Sticks Thrown Away": "Toutes les branches jetées", "All Boots Thrown Away": "Toutes les bottes jetées",
    "First Boot Thrown Away": "Première botte jetée", "Second Boot Thrown Away": "Deuxième botte jetée",
    "All Questions Asked": "Toutes les questions posées", "Picnic Basket Picked Up": "Panier pris", "Egg Given": "Œuf donné",
    "Ham Given": "Jambon donné", "Grapes Given": "Raisin donné", "Melon Given": "Melon donné", "Tail Raised": "Queue levée",
    "Rolled on Back": "Sur le dos", "Head Lowered": "Tête baissée", "Sat Down": "Assis", "Heart Animation": "Animation de cœur",
    "Face Sprayed": "Visage arrosé", "Music Changed": "Musique changée", "Gate Button Pressed": "Bouton du portail appuyé",
    "First Crate Opened": "Première caisse ouverte", "Second Crate Opened": "Deuxième caisse ouverte",
    "Store the Phoenix Feather": "Ranger la plume de phénix", "Make Alexander Sit": "Faire asseoir Alexander",
}
for number in range(1, 7):
    CHECKS[f"Stick {number} Thrown Away"] = f"Branche {number} jetée"
    CHECKS[f"Wound {number} Bandaged"] = f"Blessure {number} soignée"
for zone, french in ZONES.items():
    CHECKS[f"{zone} Raised"] = f"{french} levée"
    CHECKS[f"{zone} Touched"] = f"{french} {'touché' if french in MASCULINE else 'touchée'}"
CHECKS["Tail Raised"] = "Queue levée"
for name, french, end in (("Private Area", "Zone intime", "ée"), ("Private Area A", "Zone intime A", "ée"), ("Private Area B", "Zone intime B", "ée"),
                          ("Private Area C", "Zone intime C", "ée"), ("Genitals", "Parties génitales", "ées"), ("Dick", "Sexe", "é"),
                          ("Left Ball", "Testicule gauche", "é"), ("Right Ball", "Testicule droit", "é")):
    CHECKS[f"{name} Touched"] = f"{french} touch{end}"
    CHECKS[f"{name} Sprayed"] = f"{french} arros{end}"
for outlet, place in (("Corner", "du coin"), ("Gate", "du portail"), ("Storage", "du rangement")):
    for action, french in (("Hand", "main"), ("Dry Sponge", "éponge sèche"), ("Wet Sponge", "éponge mouillée")):
        CHECKS[f"Touch the {outlet} Outlet ({action})"] = f"Toucher la prise {place} ({french})"


def case_name(name: str) -> str:
    for old, new in (("(Ryan Route)", "(route Ryan)"), ("(Conrad Route)", "(route Conrad)"),
                     ("(Ryan + Conrad Route)", "(route Ryan + Conrad)"), ("(Ryan/Conrad Route)", "(route Ryan/Conrad)")):
        name = name.replace(old, new)
    return name


def item_name(name: str) -> str:
    base, dragon = name, ""
    for d in data.DRAGONS:
        if name.endswith(f" ({d})"):
            base, dragon = name[:-len(d) - 3], f" ({d})"
        if name == f"Progressive {d} Level":
            return f"{d} progressif"
    if base.startswith("Level Unlock: "):
        return "Niveau " + base[14:]
    if base.startswith("Wash Zone: "):
        return "Zone : " + ZONES[base[11:]] + dragon
    return ITEMS[base] + dragon


def check_name(name: str) -> str:
    if " - " not in name:
        return CHECKS[name]
    owner, check = name.split(" - ", 1)
    return f"{case_name(owner)} - {CHECKS[check]}"


named = {name: i for name, i in locations.LOCATION_NAME_TO_ID.items() if i >= 30000}
zone_ids = {str(i): name for name, i in data.ZONE_IDS.items()}
english = {
    "texts": {k: v[0] for k, v in TEXTS.items()},
    "zones": zone_ids,
    "cases": {str(c.id): c.name for c in data.CASES},
    "items": {str(i): name for name, i in items.ITEM_NAME_TO_ID.items()},
    "locations": {str(i): name for name, i in named.items()},
}
french = {
    "texts": {k: v[1] for k, v in TEXTS.items()},
    "zones": {i: ZONES[name] for i, name in zone_ids.items()},
    "cases": {str(c.id): case_name(c.name) for c in data.CASES},
    "items": {str(i): item_name(name) for name, i in items.ITEM_NAME_TO_ID.items()},
    "locations": {str(i): check_name(name) for name, i in named.items()},
}
for code, content in (("en", english), ("fr", french)):
    with open(f"{sys.argv[2]}/{code}.json", "w", encoding="utf-8", newline="\n") as f:
        json.dump(content, f, ensure_ascii=False, indent=1)
        f.write("\n")
print(len(english["items"]), "items,", len(named), "checks")
