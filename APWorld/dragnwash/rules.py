"""Logic. The section numbers refer to docs/DragNWash-Archipelago-design.md."""
from __future__ import annotations

from collections.abc import Iterable
from itertools import combinations
from typing import TYPE_CHECKING

from rule_builder.rules import And, CanReachLocation, CanReachRegion, Has, HasAll, HasAny, Or, Rule, True_

from . import items as i
from . import locations as loc
from .data import (ALEXANDER, BODY_PARTS, BOOT_LEVEL, CASES_BY_ID, DIRT, DRAGONS, ENDINGS, FINISH_DIRT_PERCENT,
                   FINISH_DIRT_PERCENT_SEEN,
                   MIDDLE_DIRT_PERCENT, MIDDLE_DIRT_PERCENT_TASK, MOUNT_LEVEL,
                   PICNIC_LEVEL, POSES, QUESTION_LEVEL, STICK_LEVEL, WOUND_LEVEL, LevelCase, dragon_poses, hidden_zones)

if TYPE_CHECKING:
    from .world import DragNWashWorld

LEVEL_COMPLETED = "Level Completed"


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


def enough_zones(world: DragNWashWorld, case: LevelCase, percent: int,
                 hidden: frozenset[str] = frozenset()) -> Rule | None:
    """Any zones that hold this part of the dirt of the level (section 7.2). None if no zones are enough.

    hidden: zones that do not count.
    """
    dirt: dict[str, int] = {}  # zone item -> dirt that it opens
    for zone, amount in zip(BODY_PARTS, DIRT[case.id]):
        if amount and zone not in hidden:
            item = i.zone_items(world, frozenset((zone,)), case.dragon)[0]
            dirt[item] = dirt.get(item, 0) + amount
    enough: list[frozenset[str]] = []  # the smallest sets only
    for size in range(1, len(dirt) + 1):
        for names in map(frozenset, combinations(dirt, size)):
            if (100 * sum(dirt[name] for name in names) >= percent * sum(DIRT[case.id])
                    and not any(smaller <= names for smaller in enough)):
                enough.append(names)
    return any_of(HasAll(*sorted(names)) for names in enough) if enough else None


def half_wash(world: DragNWashWorld, case: LevelCase) -> Rule:
    """The middle dialogue opens at 50%, with the task of the level."""
    if case.id in DIRT:
        zones = enough_zones(world, case, MIDDLE_DIRT_PERCENT_TASK.get(case.id, MIDDLE_DIRT_PERCENT),
                             hidden_zones(case.id, bool(world.options.adult_content)))
        if zones is not None:
            return wash(world, case, frozenset()) & zones
    return wash(world, case, case.needed_zones)


def completed(world: DragNWashWorld, case: LevelCase) -> Rule:
    if case.level == MOUNT_LEVEL:
        return Has(i.GATE) & full_mount(world, case.dragon) & trust(world, case.dragon, 3)
    if case.level == PICNIC_LEVEL:
        return And(*(food(world, name) for name in loc.FOOD_CHECKS))
    # The game removes the last dirt itself while the player rinses, so the small zones are not needed.
    if case.id in DIRT:
        zones = enough_zones(world, case, FINISH_DIRT_PERCENT_SEEN.get(case.id, FINISH_DIRT_PERCENT))
        if zones is not None:
            return wash(world, case, frozenset()) & zones & Has(i.WATER_GUN)
    return wash(world, case, case.zones) & Has(i.WATER_GUN)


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
    for check in (*loc.STICK_CHECKS, loc.ALL_STICKS, loc.ALL_WOUNDS, *loc.WOUND_CHECKS, *loc.BOOT_CHECKS, loc.ALL_BOOTS):
        rules[loc.of(case, check)] = Has(i.GATE) & task_tool(case)
    # Only used with the per_level options.
    for check in loc.case_reactions(case):
        rules[loc.of(case, check)] = Has(i.GATE)
    rules[loc.of(case, loc.FACE_SPRAYED)] = Has(i.GATE) & Has(i.WATER_GUN)
    rules[loc.of(case, loc.MUSIC)] = Has(i.JUKEBOX)
    for hand, dry, wet in loc.OUTLET_CHECKS:
        rules[loc.of(case, hand)] = True_()
        rules[loc.of(case, dry)] = Has(i.sponge_item(world, case.dragon))
        rules[loc.of(case, wet)] = soap(world, case.dragon)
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

    for name, zone, _ in loc.clean_locations(world, case):
        if zone is None:
            zones = case.needed_zones
        elif zone in BODY_PARTS:
            zones = frozenset((zone,))
        else:  # grouped paws
            zones = case.zones.intersection(loc.SINGLE_PAWS)
        world.set_rule(loc.create_location(world, name, case.name), wash(world, case, zones))


def _create_dragon(world: DragNWashWorld, dragon: str) -> None:
    """Checks that work in any level where you can touch this dragon (section 6.2)."""
    in_reach = Has(i.GATE)
    checks: dict[str, Rule] = {}
    if world.options.reaction_checks == "per_dragon":
        checks |= {loc.of(dragon, check): in_reach for check in (*loc.TOUCHED, loc.HEART)}
        # The water reaction is only confirmed in washing levels.
        checks[loc.of(dragon, loc.FACE_SPRAYED)] = in_reach & Has(i.WATER_GUN) & any_of(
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
        loc.GATE_BUTTON: Has(i.GATE),
        loc.CRATES[0]: Has(i.CRATE) & Has(i.CROWBAR),
        loc.CRATES[1]: Has(i.CRATE, 2) & Has(i.CROWBAR),
        loc.STORE_FEATHER: HasAll(i.PHOENIX_FEATHER, i.TRASH_CAN),
    }
    if world.options.music_checks == "once":
        checks[loc.MUSIC] = Has(i.JUKEBOX)
    if world.options.outlet_checks == "once":
        for hand, dry, wet in loc.OUTLET_CHECKS:
            checks |= {hand: True_(), dry: with_sponge(False), wet: with_sponge(True)}
    if world.options.reaction_checks == "per_dragon" and world.options.pose_checks == "once":
        for pose in POSES:
            checks[pose] = Has(i.GATE) & any_of(
                CanReachRegion(dragon) for dragon in DRAGONS if pose in dragon_poses(dragon))
    for name, rule in checks.items():
        world.set_rule(loc.create_location(world, name, "Menu"), rule)


def _create_goal(world: DragNWashWorld) -> None:
    """Section 4. Each route version of a level counts."""
    options = world.options
    if options.goal == "number_levels":
        for case in world.cases:
            world.set_rule(loc.create_event(world, f"{case.name} Counted", LEVEL_COMPLETED, case.name), completed(world, case))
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
