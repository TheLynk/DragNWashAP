from __future__ import annotations

from dataclasses import dataclass

from Options import (Choice, DeathLink, DefaultOnToggle, OptionGroup, PerGameCommonOptions, Range, StartInventoryPool,
                     Toggle)


class Goal(Choice):
    """What you must do to win.

    number_levels: complete a number of levels (see Levels Required).
    any_romance: see one romance ending.
    specific_romance: see the ending chosen in Specific Route.
    all_romances: see all four romance endings.

    With Adult Content off, the scenes are skipped, but the endings still count.
    """
    display_name = "Goal"
    option_number_levels = 0
    option_any_romance = 1
    option_specific_romance = 2
    option_all_romances = 3
    default = 0


class LevelsRequired(Range):
    """Number of levels to complete. Only used by the number_levels goal.
    Each route version of a level counts: Conrad 4, Ryan 5 and Conrad 5 have 3 versions, Alexander 5 has 2.
    The maximum is 21 when Adult Content is off."""
    display_name = "Levels Required"
    range_start = 1
    range_end = 22
    default = 10


class SpecificRoute(Choice):
    """The ending to see. Only used by the specific_romance goal."""
    display_name = "Specific Route"
    option_ryan = 0
    option_conrad = 1
    option_ryan_conrad = 2
    option_alexander = 3
    default = 0


class StartingDragon(Choice):
    """The dragon whose first level is open at the start."""
    display_name = "Starting Dragon"
    option_ryan = 0
    option_conrad = 1
    option_alexander = 2
    default = 0


class LevelUnlock(Choice):
    """How levels open.

    progressive: each dragon has a progressive item that opens the next level of this dragon.
    individual: each level has its own item.
    """
    display_name = "Level Unlock"
    option_progressive = 0
    option_individual = 1
    default = 0


class ZoneUnlock(Choice):
    """Wash zones are items. The sponge cannot clean a zone that you did not receive.

    shared: one item opens a zone for all dragons.
    per_dragon: each dragon has its own zone items.
    """
    display_name = "Zone Unlock"
    option_shared = 0
    option_per_dragon = 1
    default = 0


class PawUnlock(Choice):
    """grouped: one item for the four paws. split: one item for each paw. This also splits the paw clean checks."""
    display_name = "Paw Unlock"
    option_grouped = 0
    option_split = 1
    default = 0


class SpongeUnlock(Choice):
    """single: one sponge for all dragons. per_dragon: one sponge for each dragon."""
    display_name = "Sponge Unlock"
    option_single = 0
    option_per_dragon = 1
    default = 0


class SpongeUpgrades(Choice):
    """shared: sponge upgrades work for all sponges. per_sponge: each sponge has its own upgrades.
    per_sponge only works when Sponge Unlock is per_dragon."""
    display_name = "Sponge Upgrades"
    option_shared = 0
    option_per_sponge = 1
    default = 0


class StartWithNothing(Toggle):
    """Off: you start with the sponge, bucket, water gun, faucet, gate control and jukebox.
    On: you must find all of them. This is a hard start. A solo generation can fail, so try again if it does."""
    display_name = "Start With Nothing"


class CleanChecks(Choice):
    """global: checks for the cleanliness of the whole dragon, at each step.
    zones: one check for each dirty zone of each level.
    zones_percent: checks for each dirty zone, at each step."""
    display_name = "Clean Checks"
    option_global = 0
    option_zones = 1
    option_zones_percent = 2
    default = 1


class CleanPercentStep(Range):
    """Percentage between two clean checks. Used by global and zones_percent.
    A small step makes many checks. The host can set a minimum in host.yaml (5 by default)."""
    display_name = "Clean Percent Step"
    range_start = 1
    range_end = 100
    default = 10


class DialogueChecks(Choice):
    """steps: checks for the intro, middle and ending dialogues.
    simple: one check for each level, when the intro dialogue ends."""
    display_name = "Dialogue Checks"
    option_steps = 0
    option_simple = 1
    default = 0


class PoseChecks(Choice):
    """once: each position gives one check, with any dragon.
    per_dragon: each position gives one check for each dragon."""
    display_name = "Position Checks"
    option_once = 0
    option_per_dragon = 1
    default = 0


class ReactionChecks(Choice):
    """What the dragon does when you touch it: each body part touched, each position, the heart animation and the face sprayed.

    per_dragon: these checks count once for each dragon. The positions follow Position Checks.
    per_level: these checks count again in each level and each route version. Position Checks is ignored.
    per_level adds about 280 checks.
    """
    display_name = "Reaction Checks"
    option_per_dragon = 0
    option_per_level = 1
    default = 0


class OutletChecks(Choice):
    """The 3 outlets, each with the hand, the dry sponge and the wet sponge.

    once: 9 checks. per_level: 9 checks in each level and each route version (189, or 198 with Adult Content)."""
    display_name = "Outlet Checks"
    option_once = 0
    option_per_level = 1
    default = 0


class MusicChecks(Choice):
    """The music changed with the jukebox.

    once: 1 check. per_level: 1 check in each level and each route version (21, or 22 with Adult Content)."""
    display_name = "Music Checks"
    option_once = 0
    option_per_level = 1
    default = 0


class WoundChecks(Choice):
    """single: one check for all the wounds of Conrad 2. split: one more check for each wound."""
    display_name = "Wound Checks"
    option_single = 0
    option_split = 1
    default = 1


class PicnicItems(Toggle):
    """The four foods of the Ryan 4 picnic become items to receive."""
    display_name = "Picnic Items"


class AdultContent(Toggle):
    """Adds the adult checks and items, and Conrad 3.
    The game is for adults only, even when this option is off."""
    display_name = "Adult Content"


class AdultUnlock(Choice):
    """shared: adult items work for all dragons. per_dragon: each dragon has its own adult items.
    Ignored when Adult Content is off."""
    display_name = "Adult Unlock"
    option_shared = 0
    option_per_dragon = 1
    default = 0


class MountUnlock(Choice):
    """single: one item gives the complete mount. split: the mount and its sleeve are two items.
    Ignored when Adult Content is off."""
    display_name = "Mount Unlock"
    option_single = 0
    option_split = 1
    default = 0


class IntimateChecks(Choice):
    """unified: one touch check and one spray check for each dragon.
    individual: three touch checks and three spray checks for each dragon.
    Ignored when Adult Content is off."""
    display_name = "Intimate Checks"
    option_unified = 0
    option_individual = 1
    default = 0


class CensoredNames(DefaultOnToggle):
    """Uses neutral names for adult items and checks. Other players see these names.
    Ignored when Adult Content is off."""
    display_name = "Censored Names"


class TrapPercentage(Range):
    """Percentage of the filler items that become traps."""
    display_name = "Trap Percentage"
    range_start = 0
    range_end = 100
    default = 0


class DragNWashDeathLink(DeathLink):
    """When another player with death link dies, you go back to your start point. You never send a death."""


@dataclass
class DragNWashOptions(PerGameCommonOptions):
    goal: Goal
    levels_required: LevelsRequired
    specific_route: SpecificRoute
    starting_dragon: StartingDragon
    level_unlock: LevelUnlock
    zone_unlock: ZoneUnlock
    paw_unlock: PawUnlock
    sponge_unlock: SpongeUnlock
    sponge_upgrades: SpongeUpgrades
    start_with_nothing: StartWithNothing
    clean_checks: CleanChecks
    clean_percent_step: CleanPercentStep
    dialogue_checks: DialogueChecks
    pose_checks: PoseChecks
    reaction_checks: ReactionChecks
    outlet_checks: OutletChecks
    music_checks: MusicChecks
    wound_checks: WoundChecks
    picnic_items: PicnicItems
    adult_content: AdultContent
    adult_unlock: AdultUnlock
    mount_unlock: MountUnlock
    intimate_checks: IntimateChecks
    censored_names: CensoredNames
    trap_percentage: TrapPercentage
    death_link: DragNWashDeathLink
    start_inventory_from_pool: StartInventoryPool


# Sent to the game in slot_data.
SLOT_DATA_OPTIONS = (
    "goal", "levels_required", "specific_route", "starting_dragon", "level_unlock", "zone_unlock", "paw_unlock",
    "sponge_unlock", "sponge_upgrades", "start_with_nothing", "clean_checks",
    "clean_percent_step", "dialogue_checks", "pose_checks", "reaction_checks", "outlet_checks", "music_checks", "wound_checks", "picnic_items", "adult_content",
    "adult_unlock", "mount_unlock", "intimate_checks", "censored_names", "death_link",
)

option_groups = [
    OptionGroup("Goal", [Goal, LevelsRequired, SpecificRoute]),
    OptionGroup("Start", [StartingDragon, StartWithNothing]),
    OptionGroup("Unlocks", [LevelUnlock, ZoneUnlock, PawUnlock, SpongeUnlock, SpongeUpgrades, PicnicItems]),
    OptionGroup("Checks", [CleanChecks, CleanPercentStep, DialogueChecks, PoseChecks, ReactionChecks, OutletChecks,
                           MusicChecks, WoundChecks]),
    OptionGroup("Adult Content", [AdultContent, AdultUnlock, MountUnlock, IntimateChecks, CensoredNames]),
    OptionGroup("Traps and Death Link", [TrapPercentage, DragNWashDeathLink]),
]
