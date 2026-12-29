"""Logic. The section numbers refer to docs/DragNWash-Archipelago-design.md."""
from __future__ import annotations

from collections.abc import Iterable
from typing import TYPE_CHECKING

from rule_builder.rules import And, CanReachLocation, CanReachRegion, Has, HasAll, HasAny, Or, Rule, True_

from . import items as i
from . import locations as loc
from .data import (ALEXANDER, BODY_PARTS, BOOT_LEVEL, CASES_BY_ID, DRAGONS, ENDINGS, MOUNT_LEVEL, PICNIC_LEVEL, POSES,
                   QUESTION_LEVEL, STICK_LEVEL, WOUND_LEVEL, LevelCase, dragon_poses)

if TYPE_CHECKING:
    from .world import DragNWashWorld

LEVEL_COMPLETED = "Level Completed"
LADDER_PERCENT = 80


def any_of(rules: Iterable[Rule]) -> Rule:
    return Or(*rules)


# ---------------------------------------------------------------- building blocks


def case_access(world: DragNWashWorld, case: LevelCase) -> Rule:
    """Section 7.1."""
    rule: Rule = True_()
    starts_here = case.dragon == world.starting_dragon
    if world.options.level_unlock == "individual":
        if not (starts_here and case.number == 1):
            rule = Has(i.level_unlock(case.level_name))
    else:
        numbers = sorted({other.number for other in world.cases if other.dragon == case.dragon})
        count = numbers.index(case.number) + (0 if starts_here else 1)
        if count:
            rule = Has(i.progressive_level(case.dragon), count)
    if case.routes:
        rule = rule & HasAny(*case.routes)
    return rule


def water_source() -> Rule:
    return HasAny(i.FAUCET, i.WATER_GUN)


def soap(world: DragNWashWorld, dragon: str) -> Rule:
    """The sponge only works when it is wet, so it needs the bucket and a source of water."""
    return HasAll(i.sponge_item(world, dragon), i.BUCKET) & water_source()


def ladder(world: DragNWashWorld, dragon: str) -> Rule:
    if dragon == ALEXANDER and world.options.logic_difficulty == "easy":
        return Has(i.LADDER)
    return True_()


def task_tool(case: LevelCase) -> Rule:
    if case.level in (STICK_LEVEL, BOOT_LEVEL):
        return Has(i.TRASH_CAN)
    if case.level == WOUND_LEVEL:
        return Has(i.MEDKIT)
    return True_()


def wash(world: DragNWashWorld, case: LevelCase, zones: frozenset[str]) -> Rule:
    return (Has(i.GATE) & soap(world, case.dragon) & task_tool(case)
            & HasAll(*i.zone_items(world, zones, case.dragon)))


def trust(world: DragNWashWorld, dragon: str, count: int) -> Rule:
    return Has(i.adult_item(world, i.TRUST, dragon), count)


def full_mount(world: DragNWashWorld, dragon: str) -> Rule:
    rule: Rule = Has(i.adult_item(world, i.STAND, dragon))
    if world.options.mount_unlock == "split":
        rule = rule & Has(i.adult_item(world, i.SLEEVE, dragon))
    return rule


def intro(world: DragNWashWorld, case: LevelCase) -> Rule:
    # The dragon talks at the window, before the gate opens. So the intro needs no item.
    if case.level == MOUNT_LEVEL:
        return full_mount(world, case.dragon)  # Conrad comes only after the mount is ready
    return True_()


def food(world: DragNWashWorld, name: str) -> Rule:
    rule: Rule = Has(i.GATE)
    if world.options.picnic_items:
        rule = rule & Has(i.picnic_item(name))
    return rule


def half_wash(world: DragNWashWorld, case: LevelCase) -> Rule:
    """The middle dialogue opens at 50%. The logic asks for every dirty zone."""
    return wash(world, case, case.needed_zones)


def completed(world: DragNWashWorld, case: LevelCase) -> Rule:
    if case.level == MOUNT_LEVEL:
        return Has(i.GATE) & full_mount(world, case.dragon) & trust(world, case.dragon, 3)
    if case.level == PICNIC_LEVEL:
        return And(*(food(world, name) for name in loc.FOOD_CHECKS))
    return half_wash(world, case) & Has(i.WATER_GUN) & ladder(world, case.dragon)


# ---------------------------------------------------------------- locations


def create_locations_and_rules(world: DragNWashWorld) -> None:
    for case in world.cases:
        _create_case(world, case)
    for dragon in DRAGONS:
        _create_dragon(world, dragon)
    _create_run(world)
    _create_goal(world)


def _create_case(world: DragNWashWorld, case: LevelCase) -> None:
    rules: dict[str, Rule] = {
        loc.of(case, loc.INTRO): intro(world, case),
        loc.of(case, loc.SIMPLE_DIALOGUE): intro(world, case),
        loc.of(case, loc.COMPLETED): completed(world, case),
        loc.of(case, loc.ENDING): completed(world, case),
        loc.of(case, loc.BASKET): Has(i.GATE),
    }
    if case.has_wash:
        rules[loc.of(case, loc.MIDDLE)] = half_wash(world, case)
    if case.level == QUESTION_LEVEL:
        rules[loc.of(case, loc.QUESTIONS)] = half_wash(world, case)  # asked in the middle dialogue
    for check in (*loc.STICK_CHECKS, loc.ALL_WOUNDS, *loc.WOUND_CHECKS, *loc.BOOT_CHECKS):
        rules[loc.of(case, check)] = Has(i.GATE) & task_tool(case)
    for name, check in loc.FOOD_CHECKS.items():
        rules[loc.of(case, check)] = food(world, name)
    if world.options.adult_content:
        mount = full_mount(world, case.dragon)
        finish = Has(i.GATE) & trust(world, case.dragon, 3)
        if case.level == MOUNT_LEVEL:
            finish = finish & mount
        rules[loc.of(case, loc.adult_name(world, loc.FINISH))] = finish
        rules[loc.of(case, loc.adult_name(world, loc.MOUNT_USED))] = (
            Has(i.GATE) & mount & trust(world, case.dragon, 2))
        rules[loc.of(case, loc.adult_name(world, loc.MOUNT_ASSEMBLED))] = Has(
            i.adult_item(world, i.STAND, case.dragon))

    for name in loc.case_locations(world, case):
        location = loc.create_location(world, name, case.name)
        if name != loc.of(case, loc.STARTED):  # the only check that needs nothing more
            world.set_rule(location, rules[name])

    for name, zone, percent in loc.clean_locations(world, case):
        if zone is None:
            zones = case.needed_zones
        elif zone in BODY_PARTS:
            zones = frozenset((zone,))
        else:  # grouped paws
            zones = case.zones.intersection(loc.SINGLE_PAWS)
        rule = wash(world, case, zones)
        if percent > LADDER_PERCENT:
            rule = rule & ladder(world, case.dragon)
        world.set_rule(loc.create_location(world, name, case.name), rule)


def _create_dragon(world: DragNWashWorld, dragon: str) -> None:
    """Checks that work in any level where you can touch this dragon (section 6.2)."""
    in_reach = Has(i.GATE)
    checks: dict[str, Rule] = {loc.of(dragon, f"{part} Touched"): in_reach for part in BODY_PARTS}
    checks[loc.of(dragon, "Heart Animation")] = in_reach
    # The water reaction is only confirmed in washing levels.
    checks[loc.of(dragon, "Face Sprayed")] = in_reach & Has(i.WATER_GUN) & any_of(
        CanReachRegion(case.name) for case in world.cases if case.dragon == dragon and case.has_wash)
    if world.options.pose_checks == "per_dragon":
        checks |= {loc.of(dragon, pose): in_reach for pose in dragon_poses(dragon)}
    if dragon == ALEXANDER:
        checks[loc.SIT] = in_reach

    adult_level = any_of(CanReachRegion(case.name) for case in world.cases
                         if case.dragon == dragon and case.has_wash and case.adult_touch)
    for name in loc.intimate_locations(world, dragon, "Touched"):
        checks[name] = in_reach & adult_level
    for name in loc.intimate_locations(world, dragon, "Sprayed"):
        checks[name] = in_reach & adult_level & Has(i.WATER_GUN)

    for name, rule in checks.items():
        world.set_rule(loc.create_location(world, name, dragon), rule)


def _create_run(world: DragNWashWorld) -> None:
    """Checks that count once in the run. One level is always open, so they are in the menu region."""
    per_dragon_sponge = world.options.sponge_unlock == "per_dragon"

    def with_sponge(wet: bool) -> Rule:
        def one(dragon: str) -> Rule:
            rule = soap(world, dragon) if wet else Has(i.sponge_item(world, dragon))
            return rule & CanReachRegion(dragon) if per_dragon_sponge else rule
        return any_of(one(dragon) for dragon in DRAGONS) if per_dragon_sponge else one(world.starting_dragon)

    checks: dict[str, Rule] = {
        loc.MUSIC: Has(i.JUKEBOX),
        loc.GATE_BUTTON: Has(i.GATE),
        loc.CRATES[0]: Has(i.CRATE) & Has(i.CROWBAR),
        loc.CRATES[1]: Has(i.CRATE, 2) & Has(i.CROWBAR),
        loc.STORE_FEATHER: HasAll(i.PHOENIX_FEATHER, i.TRASH_CAN),
    }
    for hand, dry, wet in loc.active_outlets():
        checks |= {hand: True_(), dry: with_sponge(False), wet: with_sponge(True)}
    if world.options.pose_checks == "once":
        for pose in POSES:
            checks[pose] = Has(i.GATE) & any_of(
                CanReachRegion(dragon) for dragon in DRAGONS if pose in dragon_poses(dragon))
    for name, rule in checks.items():
        world.set_rule(loc.create_location(world, name, "Menu"), rule)


def _create_goal(world: DragNWashWorld) -> None:
    """Section 4. A level counts once, with any of its route versions."""
    options = world.options
    if options.goal == "number_levels":
        for level_name in dict.fromkeys(case.level_name for case in world.cases):
            event = loc.create_event(world, f"{level_name} Counted", LEVEL_COMPLETED, "Menu")
            world.set_rule(event, any_of(CanReachLocation(loc.of(case, loc.COMPLETED), case.name)
                                         for case in world.cases if case.level_name == level_name))
        world.set_completion_rule(Has(LEVEL_COMPLETED, options.levels_required.value))
        return

    for ending in ENDINGS.values():
        case = CASES_BY_ID[ending.case_id]
        rule = completed(world, case)
        if ending.extra_item:
            rule = rule & Has(ending.extra_item)
        world.set_rule(loc.create_event(world, f"{ending.event} Seen", ending.event, case.name), rule)
    endings = [ending.event for ending in ENDINGS.values()]
    if options.goal == "any_romance":
        world.set_completion_rule(HasAny(*endings))
    elif options.goal == "all_romances":
        world.set_completion_rule(HasAll(*endings))
    else:
        world.set_completion_rule(Has(ENDINGS[options.specific_route.current_key].event))
