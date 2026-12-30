from ..data import CASES
from ..items import ITEM_NAME_TO_ID
from ..locations import LOCATION_NAME_TO_ID
from .bases import DragNWashTestBase

MINIMUM = {"clean_checks": "global", "clean_percent_step": 100, "dialogue_checks": "simple"}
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
    location_count = 147
    item_count = 49


class TestMinimumAdult(CountTests, DragNWashTestBase):
    options = {**MINIMUM, "adult_content": True}
    location_count = 187
    item_count = 54


class TestMaximum(CountTests, DragNWashTestBase):
    options = MAXIMUM
    location_count = 583
    item_count = 90


class TestMaximumAdult(CountTests, DragNWashTestBase):
    options = {**MAXIMUM, "adult_content": True}
    location_count = 636
    item_count = 106


class TestRetiredCleanChecks(DragNWashTestBase):
    """Alexander 2 has no dirt that the player can see on the head and the paws."""
    options = {"paw_unlock": "split"}

    def test_names(self) -> None:
        names = {location.name for location in self.multiworld.get_locations(self.player)}
        clean = {name for name in names if name.startswith("Alexander 2 - ") and name.endswith("Clean")}
        self.assertEqual(clean, {"Alexander 2 - Belly Clean"})
        for name in ("Head Clean", "Paws Clean", "Back Left Paw Clean", "Back Right Paw Clean"):
            self.assertIn(f"Alexander 2 - {name}", self.world.location_name_to_id)  # for the older games


class TestRetiredGroupedPaws(TestRetiredCleanChecks):
    options = {"paw_unlock": "grouped"}


class TestSafe(DragNWashTestBase):
    def test_no_adult_checks(self) -> None:
        names = [location.name for location in self.multiworld.get_locations(self.player)]
        for word in ("Conrad 3", "Bonus", "Finish", "Stand", "Mount", "Private", "Genitals"):
            self.assertFalse([name for name in names if word in name], word)


class TestStepLimit(DragNWashTestBase):
    options = {"clean_checks": "global", "clean_percent_step": 1, "levels_required": 15}

    def test_limits(self) -> None:
        self.assertEqual(self.world.options.clean_percent_step.value, 5)
        self.assertEqual(self.world.options.levels_required.value, 14)
        self.assertEqual(self.world.fill_slot_data()["clean_percent_step"], 5)


class TestTables(DragNWashTestBase):
    def test_unique_ids(self) -> None:
        self.assertEqual(len(set(ITEM_NAME_TO_ID.values())), len(ITEM_NAME_TO_ID))
        self.assertEqual(len(set(LOCATION_NAME_TO_ID.values())), len(LOCATION_NAME_TO_ID))
        self.assertEqual([case.id for case in CASES], list(range(1, 23)))
