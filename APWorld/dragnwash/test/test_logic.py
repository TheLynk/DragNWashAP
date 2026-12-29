from .bases import DragNWashTestBase


class TestStart(DragNWashTestBase):
    def test_first_level(self) -> None:
        for name in ("Ryan 1 - Started", "Ryan 1 - Intro Dialogue", "Ryan - Head Touched", "Rolled on Back",
                     "Ryan - Face Sprayed", "Touch the Storage Outlet (Wet Sponge)"):
            self.assertTrue(self.can_reach_location(name), name)
        for name in ("Ryan 1 - Tail Clean", "Ryan 1 - Completed", "Ryan 2 - Started", "Conrad 1 - Started",
                     "First Crate Opened", "Make Alexander Sit"):
            self.assertFalse(self.can_reach_location(name), name)

    def test_wash(self) -> None:
        self.collect_by_name("Wash Zone: Tail")
        self.assertTrue(self.can_reach_location("Ryan 1 - Tail Clean"))
        self.assertFalse(self.can_reach_location("Ryan 1 - Middle Dialogue"))
        self.collect_by_name(["Wash Zone: Belly", "Wash Zone: Head", "Wash Zone: Paws"])
        self.assertTrue(self.can_reach_location("Ryan 1 - Middle Dialogue"))
        self.assertTrue(self.can_reach_location("Ryan 1 - Completed"))

    def test_progressive_without_conrad_3(self) -> None:
        conrad = self.get_items_by_name("Progressive Conrad Level")
        self.assertEqual(len(conrad), 4)
        self.collect_by_name("Unlock Story Ryan")
        self.collect(conrad[:2])
        self.assertFalse(self.can_reach_region("Conrad 4 (Ryan Route)"))
        self.collect(conrad[2])
        self.assertTrue(self.can_reach_region("Conrad 4 (Ryan Route)"))
        self.assertFalse(self.can_reach_region("Conrad 4 (Conrad Route)"))

    def test_ladder(self) -> None:
        self.collect_by_name(["Progressive Alexander Level", "Wash Zone: Head"])
        self.assertFalse(self.can_reach_location("Alexander 1 - Head Clean"))
        self.collect_by_name("Step Ladder")
        self.assertTrue(self.can_reach_location("Alexander 1 - Head Clean"))

    def test_feather_and_crates(self) -> None:
        self.collect_by_name("Phoenix Feather")
        self.assertFalse(self.can_reach_location("Store the Phoenix Feather"))
        self.collect_by_name(["Trash Can", "Crowbar"])
        self.assertTrue(self.can_reach_location("Store the Phoenix Feather"))
        self.collect(self.get_items_by_name("Crate")[0])
        self.assertTrue(self.can_reach_location("First Crate Opened"))
        self.assertFalse(self.can_reach_location("Second Crate Opened"))


class TestStartAlexander(DragNWashTestBase):
    options = {"starting_dragon": "alexander"}

    def test_first_level(self) -> None:
        for name in ("Make Alexander Sit", "Alexander - Face Sprayed", "Head Lowered"):
            self.assertTrue(self.can_reach_location(name), name)
        self.assertFalse(self.can_reach_location("Rolled on Back"))


class TestNothing(DragNWashTestBase):
    options = {"start_with_nothing": True, "accessibility": "full"}
    run_default_tests = False  # a solo game can fail with this option, this is accepted (section 7.4)

    def test_start(self) -> None:
        reachable = {location.name for location in self.multiworld.get_reachable_locations(self.multiworld.state, 1)}
        self.assertEqual(reachable, {
            "Ryan 1 - Started", "Ryan 1 - Intro Dialogue", "Touch the Corner Outlet (Hand)",
            "Touch the Gate Outlet (Hand)", "Touch the Storage Outlet (Hand)"})

    def test_water_source(self) -> None:
        self.collect_by_name(["Sponge", "Bucket", "Gate Control", "Wash Zone: Tail"])
        self.assertFalse(self.can_reach_location("Ryan 1 - Tail Clean"))
        self.collect_by_name("Faucet")
        self.assertTrue(self.can_reach_location("Ryan 1 - Tail Clean"))


class TestMountLevel(DragNWashTestBase):
    options = {"adult_content": True, "mount_unlock": "split", "level_unlock": "individual"}

    def test_conrad_3(self) -> None:
        self.collect_by_name(["Level Unlock: Conrad 3", "Stand"])
        self.assertTrue(self.can_reach_location("Conrad 3 - Stand Assembled"))
        self.assertFalse(self.can_reach_location("Conrad 3 - Intro Dialogue"))
        self.collect_by_name("Stand Attachment")
        self.assertTrue(self.can_reach_location("Conrad 3 - Intro Dialogue"))
        self.assertFalse(self.can_reach_location("Conrad 3 - Completed"))
        self.collect_by_name("Progressive Trust")
        self.assertTrue(self.can_reach_location("Conrad 3 - Completed"))

    def test_conrad_2_has_no_adult_touch(self) -> None:
        self.collect_by_name("Level Unlock: Conrad 2")
        self.assertTrue(self.can_reach_location("Conrad - Head Touched"))
        self.assertFalse(self.can_reach_location("Conrad - Private Area Touched"))


class TestPicnicLevel(DragNWashTestBase):
    options = {"starting_dragon": "conrad", "level_unlock": "individual"}

    def test_touch_without_wash(self) -> None:
        self.assertFalse(self.can_reach_location("Head Lowered"))  # Conrad has no such position
        self.collect_by_name("Level Unlock: Ryan 4")
        for name in ("Head Lowered", "Ryan - Head Touched", "Ryan - Heart Animation"):
            self.assertTrue(self.can_reach_location(name), name)
        self.assertFalse(self.can_reach_location("Ryan - Face Sprayed"))


class TestAlexanderEnding(DragNWashTestBase):
    options = {"goal": "specific_romance", "specific_route": "alexander"}

    def test_route_item(self) -> None:
        self.collect_all_but(["Unlock Story Alexander", "Alexander Ending"])
        self.assertTrue(self.can_reach_region("Alexander 5 (Ryan + Conrad Route)"))
        self.assertBeatable(False)
        self.collect_by_name("Unlock Story Alexander")
        self.assertTrue(self.can_reach_location("Alexander Ending Seen"))
        self.assertBeatable(True)

    def test_opens_ryan_conrad_cases(self) -> None:
        self.collect_all_but("Unlock Story Ryan + Conrad")
        for name in ("Conrad 4", "Ryan 5", "Conrad 5", "Alexander 5"):
            self.assertTrue(self.can_reach_region(f"{name} (Ryan + Conrad Route)"))


class TestAllRomances(DragNWashTestBase):
    options = {"goal": "all_romances", "sponge_unlock": "per_dragon", "zone_unlock": "per_dragon"}


class TestAnyRomance(DragNWashTestBase):
    options = {"goal": "any_romance", "adult_content": True, "censored_names": False, "logic_difficulty": "hard"}
