from __future__ import annotations

from typing import TYPE_CHECKING, NamedTuple

from BaseClasses import Item, ItemClassification

from .data import (ALEXANDER, BACK_LEFT, BACK_RIGHT, BELLY, CASES, CONRAD, DRAGONS, FRONT_LEFT, FRONT_RIGHT, GAME_NAME,
                   HEAD, MOUNT_LEVEL, PAWS, PICNIC_FOODS, ROUTES, RYAN, SINGLE_PAWS, TAIL)

if TYPE_CHECKING:
    from .world import DragNWashWorld

PROGRESSION = ItemClassification.progression
USEFUL = ItemClassification.useful
FILLER = ItemClassification.filler
TRAP = ItemClassification.trap


class DragNWashItem(Item):
    game = GAME_NAME


class ItemData(NamedTuple):
    id: int
    classification: ItemClassification
    group: str


SPONGE = "Sponge"
BUCKET = "Bucket"
WATER_GUN = "Water Gun"
FAUCET = "Faucet"
GATE = "Gate Control"
JUKEBOX = "Jukebox"
LADDER = "Step Ladder"
CROWBAR = "Crowbar"
MEDKIT = "First Aid Kit"
TRASH_CAN = "Trash Can"
CRATE = "Crate"
PHOENIX_FEATHER = "Phoenix Feather"
BUCKET_REFILL = "Bucket Refill"

# Given at the start when start_with_nothing is off, with the sponge(s).
STARTING_TOOLS = (BUCKET, WATER_GUN, FAUCET, GATE, JUKEBOX)
OTHER_TOOLS = (CROWBAR, MEDKIT, TRASH_CAN)

SPONGE_UPGRADES = ("Progressive Sponge Size", "Progressive Soap Duration", "Progressive Scrubbing Speed")
UPGRADE_COPIES = 3
OTHER_UPGRADES = {"Progressive Water Pressure": 3, "Progressive Walk Speed": 2, "Jump Boost": 1}

TRAPS = ("Hidden Sponge Trap", "Music Change Trap", "Stubborn Dragon Trap", "Teleport Trap", "Weather Trap")

# (censored, uncensored)
TRUST = ("Progressive Trust", "Progressive Arousal")
STAND = ("Stand", "Mount")
SLEEVE = ("Stand Attachment", "Mount Sleeve")
TRUST_LEVELS = 3


def for_dragon(name: str, dragon: str) -> str:
    return f"{name} ({dragon})"


def progressive_level(dragon: str) -> str:
    return f"Progressive {dragon} Level"


def level_unlock(level_name: str) -> str:
    return f"Level Unlock: {level_name}"


def zone_item(zone: str) -> str:
    return f"Wash Zone: {zone}"


def picnic_item(food: str) -> str:
    return f"Picnic {food}"


def _build_table() -> dict[str, ItemData]:
    """Every item name with its fixed ID. IDs must never change after a public release."""
    table: dict[str, ItemData] = {}

    def add(first_id: int, group: str, classification: ItemClassification, *names: str) -> None:
        for offset, name in enumerate(names):
            table[name] = ItemData(first_id + offset, classification, group)

    add(1, "Levels", PROGRESSION, *(progressive_level(dragon) for dragon in DRAGONS))
    for index, dragon in enumerate((RYAN, CONRAD, ALEXANDER)):
        add(11 + 10 * index, "Levels", PROGRESSION, *(level_unlock(f"{dragon} {n}") for n in range(1, 6)))
    add(41, "Routes", PROGRESSION, *ROUTES)

    zones = [zone_item(z) for z in (HEAD, BELLY, TAIL, PAWS, FRONT_LEFT, FRONT_RIGHT, BACK_LEFT, BACK_RIGHT)]
    adult = [name for pair in (TRUST, STAND, SLEEVE) for name in pair]
    add(101, "Zones", PROGRESSION, *zones)
    add(201, "Sponges", PROGRESSION, SPONGE)
    add(301, "Sponge Upgrades", USEFUL, *SPONGE_UPGRADES)
    add(401, "Adult", PROGRESSION, *adult)
    for index, dragon in enumerate(DRAGONS, 1):
        add(101 + 10 * index, "Zones", PROGRESSION, *(for_dragon(name, dragon) for name in zones))
        add(201 + index, "Sponges", PROGRESSION, for_dragon(SPONGE, dragon))
        add(301 + 10 * index, "Sponge Upgrades", USEFUL, *(for_dragon(name, dragon) for name in SPONGE_UPGRADES))
        add(401 + 10 * index, "Adult", PROGRESSION, *(for_dragon(name, dragon) for name in adult))

    add(501, "Tools", PROGRESSION, *STARTING_TOOLS)
    add(506, "Tools", USEFUL, LADDER)  # helps with Alexander, but the logic never asks for it
    add(507, "Tools", PROGRESSION, *OTHER_TOOLS)
    add(521, "Objects", PROGRESSION, CRATE, PHOENIX_FEATHER)
    add(531, "Picnic", PROGRESSION, *(picnic_item(food) for food in PICNIC_FOODS))
    add(601, "Player Upgrades", USEFUL, *OTHER_UPGRADES)
    add(701, "Filler", FILLER, BUCKET_REFILL)
    add(802, "Traps", TRAP, *TRAPS)  # 801 was the Sneeze Trap, removed in 0.1.15: never use this ID again
    return table


ITEM_TABLE = _build_table()
ITEM_NAME_TO_ID = {name: data.id for name, data in ITEM_TABLE.items()}
ITEM_NAME_GROUPS: dict[str, set[str]] = {}
for _name, _data in ITEM_TABLE.items():
    ITEM_NAME_GROUPS.setdefault(_data.group, set()).add(_name)


def adult_item(world: DragNWashWorld, names: tuple[str, str], dragon: str) -> str:
    """The name of an adult item for this dragon, with the player's options."""
    name = names[0] if world.options.censored_names else names[1]
    return for_dragon(name, dragon) if world.options.adult_unlock == "per_dragon" else name


def sponge_item(world: DragNWashWorld, dragon: str) -> str:
    return for_dragon(SPONGE, dragon) if world.options.sponge_unlock == "per_dragon" else SPONGE


def zone_items(world: DragNWashWorld, zones: frozenset[str], dragon: str) -> list[str]:
    """The items needed to wash these zones."""
    names = []
    for zone in (HEAD, BELLY, TAIL, *SINGLE_PAWS):
        if zone in zones:
            grouped = zone in SINGLE_PAWS and world.options.paw_unlock == "grouped"
            name = zone_item(PAWS if grouped else zone)
            if world.options.zone_unlock == "per_dragon":
                name = for_dragon(name, dragon)
            if name not in names:
                names.append(name)
    return names


def create_item(world: DragNWashWorld, name: str) -> DragNWashItem:
    data = ITEM_TABLE[name]
    return DragNWashItem(name, data.classification, data.id, world.player)


def starting_items(world: DragNWashWorld) -> list[str]:
    """The basic equipment."""
    return [*unique(sponge_item(world, dragon) for dragon in DRAGONS), *STARTING_TOOLS]


def unique(names) -> list[str]:
    return list(dict.fromkeys(names))


def progression_items(world: DragNWashWorld) -> list[str]:
    options = world.options
    names: list[str] = []

    # Levels. The first level of the starting dragon is always open.
    levels = {case.level: case for case in CASES if case.level != MOUNT_LEVEL or options.adult_content}
    for case in levels.values():
        if case.number == 1 and case.dragon == world.starting_dragon:
            continue
        names.append(progressive_level(case.dragon) if options.level_unlock == "progressive"
                     else level_unlock(case.level_name))

    names += ROUTES
    names += unique(name for dragon in DRAGONS for name in zone_items(world, frozenset((HEAD, BELLY, TAIL, *SINGLE_PAWS)),
                                                                      dragon))
    names += OTHER_TOOLS
    names += [CRATE, CRATE, PHOENIX_FEATHER]
    if options.picnic_items:
        names += [picnic_item(food) for food in PICNIC_FOODS]
    if options.adult_content:
        names += unique(adult_item(world, TRUST, dragon) for dragon in DRAGONS) * TRUST_LEVELS
        names += unique(adult_item(world, STAND, dragon) for dragon in DRAGONS)
        if options.mount_unlock == "split":
            names += unique(adult_item(world, SLEEVE, dragon) for dragon in DRAGONS)
    if options.start_with_nothing:
        names += starting_items(world)
    return names


def useful_items(world: DragNWashWorld) -> list[str]:
    names = list(SPONGE_UPGRADES)
    if world.options.sponge_upgrades == "per_sponge":
        names = [for_dragon(name, dragon) for name in SPONGE_UPGRADES for dragon in DRAGONS]
    names *= UPGRADE_COPIES
    for name, count in OTHER_UPGRADES.items():
        names += [name] * count
    return names


def create_all_items(world: DragNWashWorld) -> None:
    if not world.options.start_with_nothing:
        for name in starting_items(world):
            world.push_precollected(world.create_item(name))

    pool = [*progression_items(world), LADDER]  # the Step Ladder is a tool, so it is always in the pool
    useful = useful_items(world)
    free = len(world.multiworld.get_unfilled_locations(world.player)) - len(pool)
    if len(useful) > free:  # never happens today, see section 6.5 of the design document
        world.random.shuffle(useful)
        useful = useful[:max(0, free)]
    pool += useful

    filler = len(world.multiworld.get_unfilled_locations(world.player)) - len(pool)
    traps = filler * world.options.trap_percentage.value // 100
    pool += [world.random.choice(TRAPS) for _ in range(traps)]
    pool += [world.get_filler_item_name() for _ in range(filler - traps)]
    world.multiworld.itempool += [world.create_item(name) for name in pool]
