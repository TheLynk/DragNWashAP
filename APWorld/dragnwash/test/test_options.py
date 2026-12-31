from ..data import CASES
from ..items import ITEM_NAME_TO_ID
from ..locations import LOCATION_NAME_TO_ID
from .bases import DragNWashTestBase

MINIMUM = {"wound_checks": "single", "clean_checks": "global", "clean_percent_step": 100, "dialogue_checks": "simple"}
MAXIMUM = {
    "level_unlock": "individual", "zone_unlock": "per_dragon", "paw_unlock": "split", "sponge_unlock": "per_dragon",
    "sponge_upgrades": "per_sponge", "pose_checks": "per_dragon", "wound_checks": "split", "picnic_items": True,
    "adult_unlock": "per_dragon", "mount_unlock": "split", "intimate_checks": "individual",
    "clean_checks": "global", "clean_percent_step": 5, "start_with_nothing": True,
}


class CountTests:
    location_count: int
    item_count: int  # progression and useful items, with the starting equipment

    def test_counts(self) -> None:
        locations = [location for location in self.multiworld.get_locations(self.player) if location.address]
        items = [item for item in self.multiworld.itempool + self.multiworld.precollected_items[self.player]
                 if item.advancement or item.useful]
        self.assertEqual(len(locations), self.location_count)
        self.assertEqual(len(items), self.item_count)
        self.assertEqual(len(self.multiworld.itempool), len(locations))


class TestMinimum(CountTests, DragNWashTestBase):
    options = MINIMUM
    location_count = 149
    item_count = 49


class TestMinimumAdult(CountTests, DragNWashTestBase):
    options = {**MINIMUM, "adult_content": True}
    location_count = 189
    item_count = 54


class TestMaximum(CountTests, DragNWashTestBase):
    options = MAXIMUM
    location_count = 586
    item_count = 90


class TestMaximumAdult(CountTests, DragNWashTestBase):
    options = {**MAXIMUM, "adult_content": True}
    location_count = 639
    item_count = 106


class TestRetiredCleanChecks(DragNWashTestBase):
    """The player sees no dirt on the belly in Alexander 1, and on the head and the paws in Alexander 2."""
    options = {"paw_unlock": "split"}

    def test_names(self) -> None:
        names = {location.name for location in self.multiworld.get_locations(self.player)}
        clean = {name for name in names if name.startswith("Alexander 2 - ") and name.endswith("Clean")}
        self.assertEqual(clean, {"Alexander 2 - Belly Clean"})
        for name in ("Head Clean", "Paws Clean", "Back Left Paw Clean", "Back Right Paw Clean"):
            self.assertIn(f"Alexander 2 - {name}", self.world.location_name_to_id)  # for the older games
        self.assertNotIn("Alexander 1 - Belly Clean", names)
        self.assertIn("Alexander 1 - Tail Clean", names)
        self.assertIn("Alexander 1 - Belly Clean", self.world.location_name_to_id)


class TestHiddenBellyCensored(DragNWashTestBase):
    """Conrad 5, route Ryan + Conrad: all the dirt of the belly is on a part that is hidden with adult_content off."""
    options = {"adult_content": False}
    CLEAN = "Conrad 5 (Ryan + Conrad Route) - Belly Clean"

    def test_check(self) -> None:
        names = {location.name for location in self.multiworld.get_locations(self.player)}
        self.assertEqual(self.CLEAN in names, bool(self.world.options.adult_content))
        self.assertIn(self.CLEAN, self.world.location_name_to_id)


class TestHiddenBellyAdult(TestHiddenBellyCensored):
    options = {"adult_content": True}


class TestRetiredGroupedPaws(TestRetiredCleanChecks):
    options = {"paw_unlock": "grouped"}


class TestSafe(DragNWashTestBase):
    def test_no_adult_checks(self) -> None:
        names = [location.name for location in self.multiworld.get_locations(self.player)]
        for word in ("Conrad 3", "Bonus", "Finish", "Stand", "Mount", "Private", "Genitals"):
            self.assertFalse([name for name in names if word in name], word)


class TestStepLimit(DragNWashTestBase):
    options = {"clean_checks": "global", "clean_percent_step": 1, "levels_required": 22}

    def test_limits(self) -> None:
        self.assertEqual(self.world.options.clean_percent_step.value, 5)
        self.assertEqual(self.world.options.levels_required.value, 21)
        self.assertEqual(self.world.fill_slot_data()["clean_percent_step"], 5)


class TestVersionsCount(DragNWashTestBase):
    options = {"adult_content": True, "levels_required": 22}

    def test_each_version_counts(self) -> None:
        events = [location for location in self.multiworld.get_locations(self.player) if location.name.endswith(" Counted")]
        self.assertEqual(len(events), 22)
        self.assertEqual(self.world.options.levels_required.value, 22)
        self.collect_all_but(["Unlock Story Ryan", "Level Completed"])
        self.assertTrue(self.can_reach_location("Ryan 5 (Conrad Route) Counted"))
        self.assertBeatable(False)
        self.collect_by_name("Unlock Story Ryan")
        self.assertBeatable(True)


class TestTables(DragNWashTestBase):
    def test_unique_ids(self) -> None:
        self.assertEqual(len(set(ITEM_NAME_TO_ID.values())), len(ITEM_NAME_TO_ID))
        self.assertEqual(len(set(LOCATION_NAME_TO_ID.values())), len(LOCATION_NAME_TO_ID))
        self.assertEqual([case.id for case in CASES], list(range(1, 23)))
