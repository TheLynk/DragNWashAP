from __future__ import annotations

from typing import TYPE_CHECKING

from BaseClasses import Region

from . import rules
from .data import DRAGONS

if TYPE_CHECKING:
    from .world import DragNWashWorld

MENU = "Menu"


def create_all_regions(world: DragNWashWorld) -> None:
    """One region for each case of the level menu, and one region for each dragon.

    The dragon regions hold the checks that work in any level where you can touch this dragon.
    """
    names = [MENU, *DRAGONS, *(case.name for case in world.cases)]
    world.multiworld.regions += [Region(name, world.player, world.multiworld) for name in names]

    menu = world.get_region(MENU)
    for case in world.cases:
        region = world.get_region(case.name)
        world.create_entrance(menu, region, rules.case_access(world, case), f"Open {case.name}")
        if case.accepts_touch:
            region.connect(world.get_region(case.dragon), f"Meet {case.dragon} in {case.name}")
