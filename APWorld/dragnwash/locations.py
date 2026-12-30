from __future__ import annotations

from collections.abc import Iterator
from typing import TYPE_CHECKING

from BaseClasses import Location

from .data import (ALEXANDER, BODY_PARTS, BOOT_LEVEL, CASES, DRAGONS, GAME_NAME, MOUNT_LEVEL, NO_VISIBLE_DIRT, OUTLET_ACTIONS,
                   OUTLETS, PAWS, PICNIC_FOODS, PICNIC_LEVEL, POSES, QUESTION_LEVEL, SINGLE_PAWS, STICK_LEVEL, STICKS,
                   WOUND_LEVEL, WOUNDS, ZONE_IDS, LevelCase, dragon_poses)

if TYPE_CHECKING:
    from .world import DragNWashWorld


class DragNWashLocation(Location):
    game = GAME_NAME


MUSIC = "Music Changed"
GATE_BUTTON = "Gate Button Pressed"
CRATES = ("First Crate Opened", "Second Crate Opened")
STORE_FEATHER = "Store the Phoenix Feather"
SIT = "Make Alexander Sit"
OUTLET_CHECKS = tuple(tuple(f"Touch the {outlet} ({action})" for action in OUTLET_ACTIONS) for outlet in OUTLETS)

STARTED = "Started"
COMPLETED = "Completed"
INTRO = "Intro Dialogue"
MIDDLE = "Middle Dialogue"
ENDING = "Ending Dialogue"
SIMPLE_DIALOGUE = "Dialogue"

# (censored, uncensored)
FINISH = ("Bonus", "Special Finish")
MOUNT_USED = ("Stand Used", "Mount Used")
MOUNT_ASSEMBLED = ("Stand Assembled", "Mount Assembled")
INTIMATE_UNIFIED = ("Private Area", "Genitals")
INTIMATE_PARTS = (("Private Area A", "Dick"), ("Private Area B", "Left Ball"), ("Private Area C", "Right Ball"))

STICK_CHECKS = tuple(f"Stick {n} Thrown Away" for n in range(1, STICKS + 1))
ALL_WOUNDS = "All Wounds Bandaged"
WOUND_CHECKS = tuple(f"Wound {n} Bandaged" for n in range(1, WOUNDS + 1))
BOOT_CHECKS = ("First Boot Thrown Away", "Second Boot Thrown Away")
QUESTIONS = "All Questions Asked"
BASKET = "Picnic Basket Picked Up"
FOOD_CHECKS = {food: f"{food} Given" for food in PICNIC_FOODS}

# Checks that a case can have, in ID order. Only add new names at the end.
_CASE_CHECKS = (STARTED, COMPLETED, INTRO, MIDDLE, ENDING, SIMPLE_DIALOGUE, *FINISH, *MOUNT_USED)


def of(owner: LevelCase | str, check: str) -> str:
    return f"{owner.name if isinstance(owner, LevelCase) else owner} - {check}"


def clean_name(case: LevelCase, zone: str | None, percent: int) -> str:
    if zone is None:
        return of(case, f"{percent}% Clean")
    return of(case, f"{zone} Clean" if percent == 100 else f"{zone} {percent}% Clean")


def clean_id(case: LevelCase, zone: str | None, percent: int) -> int:
    return case.id * 1000 + (ZONE_IDS[zone] if zone else 0) * 100 + percent - 1


def check_zones(case: LevelCase, grouped: bool) -> list[str]:
    """Zones that have clean checks in the ID table. Some of them are retired, see clean_locations."""
    zones = [part for part in BODY_PARTS if part in case.zones and not (grouped and part in SINGLE_PAWS)]
    if grouped and case.zones.intersection(SINGLE_PAWS):
        zones.append(PAWS)
    return zones


def percents(step: int) -> list[int]:
    """All steps, and always 100."""
    return [*range(step, 100, step), 100]


def case_check_exists(case: LevelCase, check: str) -> bool:
    if check == MIDDLE:
        return case.has_wash
    if check == ENDING:
        return case.level != PICNIC_LEVEL
    if check in FINISH:
        return case.finish
    if check in MOUNT_USED:
        return case.mount
    return True


def _build_table() -> dict[str, int]:
    """Every location name with its fixed ID. IDs must never change after a public release.

    Clean checks: case x 1000 + zone x 100 + (percent - 1). The other checks start at 30000.
    """
    table: dict[str, int] = {}

    def add(first_id: int, *names: str) -> None:
        for offset, name in enumerate(names):
            table[name] = first_id + offset

    for case in CASES:
        if case.has_wash:
            zones = [None, *dict.fromkeys(check_zones(case, True) + check_zones(case, False))]
            for zone in zones:
                for percent in range(1, 101):
                    table[clean_name(case, zone, percent)] = clean_id(case, zone, percent)

    # Checks of each case: 30000 + case x 100
    for case in CASES:
        first_id = 30000 + case.id * 100
        for offset, check in enumerate(_CASE_CHECKS):
            if case_check_exists(case, check):
                table[of(case, check)] = first_id + offset
        tasks = {
            STICK_LEVEL: STICK_CHECKS,
            WOUND_LEVEL: (ALL_WOUNDS, *WOUND_CHECKS),
            BOOT_LEVEL: BOOT_CHECKS,
            MOUNT_LEVEL: MOUNT_ASSEMBLED,
            QUESTION_LEVEL: (QUESTIONS,),
            PICNIC_LEVEL: (BASKET, *FOOD_CHECKS.values()),
        }.get(case.level, ())
        add(first_id + 50, *(of(case, task) for task in tasks))

    # Checks of the run: 40000
    add(40000, MUSIC, GATE_BUTTON, *CRATES, STORE_FEATHER, SIT)
    add(40010, *(name for names in OUTLET_CHECKS for name in names))
    add(40020, *POSES)

    # Checks of each dragon: 41000, 42000, 43000
    for index, dragon in enumerate(DRAGONS, 1):
        first_id = 40000 + index * 1000
        for offset, pose in enumerate(POSES):
            if pose in dragon_poses(dragon):
                table[of(dragon, pose)] = first_id + offset
        add(first_id + 20, *(of(dragon, f"{part} Touched") for part in BODY_PARTS))
        add(first_id + 40, of(dragon, "Heart Animation"), of(dragon, "Face Sprayed"))
        for offset, action in enumerate(("Touched", "Sprayed")):
            for part_offset, names in enumerate((INTIMATE_UNIFIED, *INTIMATE_PARTS)):
                add(first_id + 60 + 10 * offset + 2 * part_offset, *(of(dragon, f"{name} {action}") for name in names))
    return table


LOCATION_NAME_TO_ID = _build_table()


def _build_groups() -> dict[str, set[str]]:
    groups: dict[str, set[str]] = {}
    for name in LOCATION_NAME_TO_ID:
        owner = name.split(" - ")[0] if " - " in name else ""
        for dragon in DRAGONS:
            if owner.startswith(dragon):
                groups.setdefault(dragon, set()).add(name)
        for case in CASES:
            if owner == case.name:
                groups.setdefault(case.level_name, set()).add(name)
    return groups


LOCATION_NAME_GROUPS = _build_groups()


def adult_name(world: DragNWashWorld, names: tuple[str, str]) -> str:
    return names[0] if world.options.censored_names else names[1]


def case_locations(world: DragNWashWorld, case: LevelCase) -> Iterator[str]:
    """Checks inside a level case, except the clean checks."""
    options = world.options
    yield of(case, STARTED)
    yield of(case, COMPLETED)
    dialogues = (INTRO, MIDDLE, ENDING) if options.dialogue_checks == "steps" else (SIMPLE_DIALOGUE,)
    for dialogue in dialogues:
        if case_check_exists(case, dialogue):
            yield of(case, dialogue)

    if case.level == STICK_LEVEL:
        yield from (of(case, check) for check in STICK_CHECKS)
    elif case.level == WOUND_LEVEL:
        checks = WOUND_CHECKS if options.wound_checks == "split" else (ALL_WOUNDS,)
        yield from (of(case, check) for check in checks)
    elif case.level == BOOT_LEVEL:
        yield from (of(case, check) for check in BOOT_CHECKS)
    elif case.level == MOUNT_LEVEL:
        yield of(case, adult_name(world, MOUNT_ASSEMBLED))
    elif case.level == QUESTION_LEVEL:
        yield of(case, QUESTIONS)
    elif case.level == PICNIC_LEVEL:
        yield of(case, BASKET)
        yield from (of(case, check) for check in FOOD_CHECKS.values())

    if options.adult_content:
        if case.finish:
            yield of(case, adult_name(world, FINISH))
        if case.mount:
            yield of(case, adult_name(world, MOUNT_USED))


def clean_locations(world: DragNWashWorld, case: LevelCase) -> Iterator[tuple[str, str | None, int]]:
    """Clean checks of a case: name, zone (None = whole dragon), percentage."""
    if not case.has_wash:
        return
    options = world.options
    steps = [100] if options.clean_checks == "zones" else percents(options.clean_percent_step.value)
    grouped = options.paw_unlock == "grouped"
    zones = [None] if options.clean_checks == "global" else check_zones(case, grouped)
    # Retired in 0.1.9. The names stay in the ID table for the older games.
    retired = NO_VISIBLE_DIRT.get(case.id, frozenset())
    if grouped and retired.issuperset(case.zones.intersection(SINGLE_PAWS)):
        retired |= {PAWS}
    zones = [zone for zone in zones if zone not in retired]
    for zone in zones:
        for percent in steps:
            yield clean_name(case, zone, percent), zone, percent


def intimate_locations(world: DragNWashWorld, dragon: str, action: str) -> Iterator[str]:
    if world.options.adult_content:
        parts = INTIMATE_PARTS if world.options.intimate_checks == "individual" else (INTIMATE_UNIFIED,)
        for names in parts:
            yield of(dragon, f"{adult_name(world, names)} {action}")


def create_location(world: DragNWashWorld, name: str, region_name: str) -> DragNWashLocation:
    region = world.get_region(region_name)
    location = DragNWashLocation(world.player, name, LOCATION_NAME_TO_ID[name], region)
    region.locations.append(location)
    return location


def create_event(world: DragNWashWorld, name: str, item: str, region_name: str) -> DragNWashLocation:
    from BaseClasses import ItemClassification
    from .items import DragNWashItem

    region = world.get_region(region_name)
    location = DragNWashLocation(world.player, name, None, region)
    location.place_locked_item(DragNWashItem(item, ItemClassification.progression, None, world.player))
    region.locations.append(location)
    return location
