from __future__ import annotations

import logging
from collections.abc import Mapping
from typing import Any, ClassVar

import settings
from worlds.AutoWorld import World

from . import items, locations, regions, rules
from .data import CASES, DRAGONS, GAME_NAME, MOUNT_LEVEL, SECOND_OUTLET, LevelCase
from .options import SLOT_DATA_OPTIONS, DragNWashOptions
from .web_world import DragNWashWebWorld


class DragNWashSettings(settings.Group):
    class MinimumCleanPercentStep(int):
        """Smallest clean_percent_step that players may use.
        Set it to 1 to accept everything. Warning: a small step creates many checks."""

    minimum_clean_percent_step: MinimumCleanPercentStep = MinimumCleanPercentStep(5)


class DragNWashWorld(World):
    """
    Drag'n Wash is a game about washing dragons, for adults only (18+).
    Levels, wash zones, tools and story routes are items to receive.
    """

    game = GAME_NAME
    web = DragNWashWebWorld()
    options_dataclass = DragNWashOptions
    options: DragNWashOptions
    settings_key = "dragnwash_options"
    settings: ClassVar[DragNWashSettings]

    item_name_to_id = items.ITEM_NAME_TO_ID
    location_name_to_id = locations.LOCATION_NAME_TO_ID
    item_name_groups = items.ITEM_NAME_GROUPS
    location_name_groups = locations.LOCATION_NAME_GROUPS

    starting_dragon: str
    cases: list[LevelCase]

    def generate_early(self) -> None:
        options = self.options
        self.starting_dragon = DRAGONS[options.starting_dragon.value]
        self.cases = [case for case in CASES if case.level != MOUNT_LEVEL or options.adult_content]

        minimum = max(1, min(100, int(self.settings.minimum_clean_percent_step)))
        if options.clean_checks != "zones" and options.clean_percent_step < minimum:
            self._warn(f"clean_percent_step is {options.clean_percent_step.value}, "
                       f"but the host requires at least {minimum}. Using {minimum}.")
            options.clean_percent_step.value = minimum

        level_count = len({case.level for case in self.cases})
        if options.goal == "number_levels" and options.levels_required > level_count:
            self._warn(f"levels_required is {options.levels_required.value}, "
                       f"but this game has {level_count} levels. Using {level_count}.")
            options.levels_required.value = level_count

        if options.sponge_upgrades == "per_sponge" and options.sponge_unlock == "single":
            options.sponge_upgrades.value = options.sponge_upgrades.option_shared

    def _warn(self, message: str) -> None:
        logging.warning(f"{self.game} ({self.player_name}): {message}")

    def create_regions(self) -> None:
        regions.create_all_regions(self)
        rules.create_locations_and_rules(self)

    def create_items(self) -> None:
        items.create_all_items(self)

    def create_item(self, name: str) -> items.DragNWashItem:
        return items.create_item(self, name)

    def get_filler_item_name(self) -> str:
        return items.BUCKET_REFILL

    def fill_slot_data(self) -> Mapping[str, Any]:
        return {
            "world_version": self.world_version.as_simple_string(),
            "second_outlet": SECOND_OUTLET,
            **self.options.as_dict(*SLOT_DATA_OPTIONS),
        }
