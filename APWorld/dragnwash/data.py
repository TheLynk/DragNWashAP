"""Static game data: dragons, wash zones, positions and level cases.

This file has no Archipelago import. Update it when in-game tests give new results.
"""
from __future__ import annotations

from dataclasses import dataclass

GAME_NAME = "Drag'n Wash"

RYAN = "Ryan"
CONRAD = "Conrad"
ALEXANDER = "Alexander"
DRAGONS = (RYAN, CONRAD, ALEXANDER)

# ---------------------------------------------------------------- wash zones

HEAD = "Head"
BELLY = "Belly"
PAWS = "Paws"
TAIL = "Tail"
FRONT_LEFT = "Front Left Paw"
FRONT_RIGHT = "Front Right Paw"
BACK_LEFT = "Back Left Paw"
BACK_RIGHT = "Back Right Paw"

SINGLE_PAWS = (FRONT_LEFT, FRONT_RIGHT, BACK_LEFT, BACK_RIGHT)
FRONT_PAWS = (FRONT_LEFT, FRONT_RIGHT)
BACK_PAWS = (BACK_LEFT, BACK_RIGHT)
BODY_PARTS = (HEAD, BELLY, *SINGLE_PAWS, TAIL)
ALL_ZONES = frozenset(BODY_PARTS)

# Used in location IDs. Never change these numbers. 0 is the whole dragon, 2 is retired.
ZONE_IDS = {
    HEAD: 1,
    BELLY: 3,
    PAWS: 4,
    TAIL: 5,
    FRONT_LEFT: 6,
    FRONT_RIGHT: 7,
    BACK_LEFT: 8,
    BACK_RIGHT: 9,
}

# ---------------------------------------------------------------- positions

TAIL_RAISED = "Tail Raised"
ROLLED = "Rolled on Back"
HEAD_LOWERED = "Head Lowered"
POSES = (*(f"{paw} Raised" for paw in SINGLE_PAWS), TAIL_RAISED, ROLLED, HEAD_LOWERED)
MISSING_POSES = {RYAN: (), CONRAD: (HEAD_LOWERED,), ALEXANDER: (ROLLED,)}


def dragon_poses(dragon: str) -> tuple[str, ...]:
    return tuple(pose for pose in POSES if pose not in MISSING_POSES[dragon])


# ---------------------------------------------------------------- routes

ROUTE_RYAN = "Unlock Story Ryan"
ROUTE_CONRAD = "Unlock Story Conrad"
ROUTE_BOTH = "Unlock Story Ryan + Conrad"
ROUTE_ALEXANDER = "Unlock Story Alexander"
ROUTES = (ROUTE_RYAN, ROUTE_CONRAD, ROUTE_BOTH, ROUTE_ALEXANDER)

# The Alexander story contains the Ryan + Conrad story, so its item opens the same cases.
OPENS_BOTH = (ROUTE_BOTH, ROUTE_ALEXANDER)

# ---------------------------------------------------------------- level cases


@dataclass(frozen=True)
class LevelCase:
    """One case of the level menu: a level, or one route version of a level."""

    id: int  # used in location IDs, never change it
    level: int  # 1 to 15, story order
    dragon: str
    number: int  # 1 to 5, for this dragon
    routes: tuple[str, ...] = ()  # one of these items is needed, empty = no route needed
    suffix: str = ""
    # Zones that give clean checks (at least 1% of the dirt of the level).
    zones: frozenset[str] = frozenset()
    # Zones with less than 1% of the dirt. No check, but the logic still asks for them.
    minor_zones: frozenset[str] = frozenset()
    finish: bool = False  # adult: "Special Finish" is possible
    mount: bool = False  # adult: the mount is accepted
    adult_touch: bool = True  # adult: the private area reacts in this level

    @property
    def level_name(self) -> str:
        return f"{self.dragon} {self.number}"

    @property
    def name(self) -> str:
        return f"{self.level_name} ({self.suffix})" if self.suffix else self.level_name

    @property
    def has_wash(self) -> bool:
        return bool(self.zones)

    @property
    def accepts_touch(self) -> bool:
        """Positions, touch and heart work here. The picnic has no wash, but it accepts them."""
        return self.has_wash or self.level == PICNIC_LEVEL

    @property
    def needed_zones(self) -> frozenset[str]:
        return self.zones | self.minor_zones


def _zones(*zones: str) -> frozenset[str]:
    return frozenset(zones)


RYAN_ROUTE = "Ryan Route"
CONRAD_ROUTE = "Conrad Route"
BOTH_ROUTE = "Ryan + Conrad Route"

ZONES_11 = _zones(HEAD, *FRONT_PAWS)
MINOR_11 = _zones(*BACK_PAWS)
ZONES_13 = _zones(HEAD, *FRONT_PAWS)
ZONES_14 = _zones(HEAD, TAIL, *SINGLE_PAWS)

CASES: tuple[LevelCase, ...] = (
    LevelCase(1, 1, RYAN, 1, zones=_zones(TAIL, *SINGLE_PAWS), minor_zones=_zones(HEAD, BELLY)),
    LevelCase(2, 2, CONRAD, 1, zones=_zones(HEAD, TAIL, *FRONT_PAWS, BACK_LEFT), finish=True),
    LevelCase(3, 3, ALEXANDER, 1, zones=_zones(HEAD, BELLY, TAIL, *FRONT_PAWS, BACK_LEFT)),
    LevelCase(4, 4, RYAN, 2, zones=ALL_ZONES),
    LevelCase(5, 5, CONRAD, 2, zones=ALL_ZONES, adult_touch=False),
    LevelCase(6, 6, ALEXANDER, 2, zones=_zones(HEAD, BELLY, *BACK_PAWS)),
    LevelCase(7, 7, RYAN, 3, zones=_zones(HEAD, *FRONT_PAWS)),
    LevelCase(8, 8, CONRAD, 3, finish=True, mount=True),
    LevelCase(9, 9, ALEXANDER, 3, zones=_zones(HEAD, BELLY, *SINGLE_PAWS), finish=True),
    LevelCase(10, 10, RYAN, 4, finish=True, mount=True),
    LevelCase(11, 11, CONRAD, 4, (ROUTE_RYAN,), RYAN_ROUTE, ZONES_11, MINOR_11, finish=True, mount=True),
    LevelCase(12, 11, CONRAD, 4, (ROUTE_CONRAD,), CONRAD_ROUTE, ZONES_11, MINOR_11, finish=True, mount=True),
    LevelCase(13, 11, CONRAD, 4, OPENS_BOTH, BOTH_ROUTE, ZONES_11, MINOR_11, finish=True, mount=True),
    LevelCase(14, 12, ALEXANDER, 4, ROUTES, zones=_zones(HEAD, BELLY, FRONT_LEFT), finish=True, mount=True),
    LevelCase(15, 13, RYAN, 5, (ROUTE_RYAN,), RYAN_ROUTE, ZONES_13, _zones(BELLY), finish=True, mount=True),
    LevelCase(16, 13, RYAN, 5, (ROUTE_CONRAD,), CONRAD_ROUTE, ZONES_13, _zones(BELLY), finish=True, mount=True),
    LevelCase(17, 13, RYAN, 5, OPENS_BOTH, BOTH_ROUTE, ZONES_13, _zones(BELLY), finish=True, mount=True),
    LevelCase(18, 14, CONRAD, 5, (ROUTE_RYAN,), RYAN_ROUTE, ZONES_14, finish=True, mount=True),
    LevelCase(19, 14, CONRAD, 5, (ROUTE_CONRAD,), CONRAD_ROUTE, ZONES_14, finish=True, mount=True),
    LevelCase(20, 14, CONRAD, 5, OPENS_BOTH, BOTH_ROUTE, _zones(HEAD, BELLY, FRONT_LEFT),
              _zones(TAIL, FRONT_RIGHT), finish=True, mount=True),
    LevelCase(21, 15, ALEXANDER, 5, (ROUTE_RYAN, ROUTE_CONRAD), "Ryan/Conrad Route", ALL_ZONES,
              finish=True, mount=True),
    LevelCase(22, 15, ALEXANDER, 5, OPENS_BOTH, BOTH_ROUTE, ALL_ZONES, finish=True, mount=True),
)
CASES_BY_ID = {case.id: case for case in CASES}

# Dirt of each zone at the start of the level: number of dirty points x strength of the dirt / 100, in the order of
# BODY_PARTS. Measured in the game in all levels (section 6.3). The bar of the game follows the strength.
_DIRT_11 = (4123, 0, 1649, 2020, 3, 2, 0)
_DIRT_13 = (473, 3, 1118, 1110, 0, 0, 0)  # head: from the bar, which shows 82.4% with the two paws clean
_DIRT_14 = (1722, 0, 571, 566, 543, 540, 192)
_DIRT_15 = (477, 1799, 195, 345, 638, 820, 2678)
DIRT: dict[int, tuple[int, ...]] = {
    1: (12, 5, 4480, 4632, 7485, 7931, 650),
    2: (657, 0, 267, 299, 294, 0, 620),
    3: (8, 33, 16, 10, 19, 0, 49),
    4: (195, 577, 63, 68, 119, 113, 67),
    5: (3429, 239, 508, 352, 652, 295, 2103),
    6: (4, 2242, 0, 0, 67, 73, 0),
    7: (1033, 0, 799, 778, 0, 0, 0),
    9: (463, 32, 31, 81, 131, 144, 0),
    11: _DIRT_11,
    12: _DIRT_11,
    13: _DIRT_11,
    14: (625, 133, 136, 0, 0, 0, 0),
    15: _DIRT_13,
    16: _DIRT_13,
    17: _DIRT_13,
    18: _DIRT_14,
    19: _DIRT_14,
    20: (1030, 2119, 103, 15, 0, 0, 2),
    21: _DIRT_15,
    22: _DIRT_15,
}
# The middle dialogue opens when the game shows 50% clean. The logs show up to 3 points of difference with the table
# around this value when the zones are clean, so the logic asks for a little more.
MIDDLE_DIRT_PERCENT = 53
# With bandages (Conrad 2) or boots (Alexander 2), the task gives 25% and the wash gives the other 75%. The task is
# always possible here, because the wash needs its item too. So the dialogue opens when a third of the dirt is gone.
MIDDLE_DIRT_PERCENT_TASK: dict[int, int] = {5: 38, 6: 38}

NO_VISIBLE_DIRT: dict[int, frozenset[str]] = {
    # The game has some dirt here, but the player sees none. The zones stay in the logic to finish the level,
    # with no clean check, and they do not help to open the middle dialogue.
    3: _zones(BELLY),  # one small spot on the right side, the rest on the private part
    6: _zones(HEAD, *BACK_PAWS),
}
# The same with adult_content off: all the dirt of this zone is on a part that the mod hides.
NO_VISIBLE_DIRT_CENSORED: dict[int, frozenset[str]] = {
    20: _zones(BELLY),
}


def hidden_zones(case_id: int, adult: bool) -> frozenset[str]:
    """Zones of a level with dirt that the player does not see."""
    zones = NO_VISIBLE_DIRT.get(case_id, frozenset())
    return zones if adult else zones | NO_VISIBLE_DIRT_CENSORED.get(case_id, frozenset())


# The game removes the last dirt itself at the end of the rinse, when 20% of the dirt or less is left (limit of the
# game: 0.2). Seen in the game with 16.6% left (Ryan 2 without the head). So the open zones must hold this part.
FINISH_DIRT_PERCENT = 83
# Ryan 5: the player saw the bar at 82.4% and finished the level without the head. The number is exact, so less margin is enough.
FINISH_DIRT_PERCENT_SEEN: dict[int, int] = {15: 82, 16: 82, 17: 82}

STICK_LEVEL = 2
WOUND_LEVEL = 5
BOOT_LEVEL = 6
MOUNT_LEVEL = 8  # removed when adult_content is off
QUESTION_LEVEL = 9
PICNIC_LEVEL = 10

STICKS = 6
WOUNDS = 5
PICNIC_FOODS = ("Egg", "Ham", "Grapes", "Melon")

# ---------------------------------------------------------------- endings


@dataclass(frozen=True)
class Ending:
    event: str
    case_id: int
    extra_item: str | None = None


# Keys are the values of the specific_route option.
ENDINGS = {
    "ryan": Ending("Ryan Ending", 15),
    "conrad": Ending("Conrad Ending", 19),
    "ryan_conrad": Ending("Ryan + Conrad Ending", 13),
    "alexander": Ending("Alexander Ending", 22, ROUTE_ALEXANDER),
}

# ---------------------------------------------------------------- outlets

OUTLET_ACTIONS = ("Hand", "Dry Sponge", "Wet Sponge")
# The game has three outlets (test A8). Each outlet has its own spark effect: light_spark_1, light_spark_2, light_spark_3.
OUTLETS = ("Corner Outlet", "Gate Outlet", "Storage Outlet")
