from BaseClasses import Tutorial
from worlds.AutoWorld import WebWorld

from .data import GAME_NAME
from .options import option_groups


class DragNWashWebWorld(WebWorld):
    game = GAME_NAME
    theme = "ocean"
    option_groups = option_groups
    tutorials = [Tutorial(
        "Multiworld Setup Guide",
        "A guide to setting up Drag'n Wash for Archipelago.",
        "English",
        "setup_en.md",
        "setup/en",
        ["TheLynk"],
    )]
