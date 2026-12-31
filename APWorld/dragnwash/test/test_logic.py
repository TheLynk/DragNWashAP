from BaseClasses import ItemClassification

from ..data import BODY_PARTS, CASES_BY_ID, DIRT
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
        self.assertFalse(self.can_reach_location("Ryan 1 - Completed"))
        self.collect_by_name("Wash Zone: Paws")
        self.assertTrue(self.can_reach_location("Ryan 1 - Middle Dialogue"))

    def test_middle_dialogue(self) -> None:
        """Seen in the game: Belly and Tail, or Belly and Paws, are enough for the middle dialogue of Ryan 2."""
        self.collect_by_name(["Progressive Ryan Level", "Wash Zone: Belly"])
        self.assertFalse(self.can_reach_location("Ryan 2 - Middle Dialogue"))
        tail = self.get_items_by_name("Wash Zone: Tail")
        self.collect(tail)
        self.assertTrue(self.can_reach_location("Ryan 2 - Middle Dialogue"))
        self.remove(tail)
        self.assertFalse(self.can_reach_location("Ryan 2 - Middle Dialogue"))
        self.collect_by_name("Wash Zone: Paws")
        self.assertTrue(self.can_reach_location("Ryan 2 - Middle Dialogue"))
        self.assertFalse(self.can_reach_location("Ryan 2 - Completed"))

    def test_middle_dialogue_ryan_3(self) -> None:
        """Seen in the game: the paws alone open the middle dialogue of Ryan 3."""
        self.collect_by_name(["Progressive Ryan Level", "Wash Zone: Paws"])
        self.assertTrue(self.can_reach_location("Ryan 3 - Middle Dialogue"))
        self.assertFalse(self.can_reach_location("Ryan 3 - Completed"))

    def test_hidden_dirt_does_not_help(self) -> None:
        """The player sees no dirt on the belly in Alexander 1, so this zone does not open the middle dialogue."""
        self.collect_by_name(["Progressive Alexander Level", "Wash Zone: Belly", "Wash Zone: Head", "Wash Zone: Paws"])
        self.assertFalse(self.can_reach_location("Alexander 1 - Middle Dialogue"))
        self.collect_by_name("Wash Zone: Tail")
        self.assertTrue(self.can_reach_location("Alexander 1 - Middle Dialogue"))

    def test_dirt_matches_zones(self) -> None:
        for number, dirt in DIRT.items():
            zones = {zone for zone, amount in zip(BODY_PARTS, dirt) if amount}
            self.assertEqual(zones, CASES_BY_ID[number].needed_zones, number)

    def test_progressive_without_conrad_3(self) -> None:
        conrad = self.get_items_by_name("Progressive Conrad Level")
        self.assertEqual(len(conrad), 4)
        self.collect_by_name("Unlock Story Ryan")
        self.collect(conrad[:2])
        self.assertFalse(self.can_reach_region("Conrad 4 (Ryan Route)"))
        self.collect(conrad[2])
        self.assertTrue(self.can_reach_region("Conrad 4 (Ryan Route)"))
        self.assertFalse(self.can_reach_region("Conrad 4 (Conrad Route)"))

    def test_finish_without_minor_zones(self) -> None:
        """Seen in the game: Ryan 1 can be finished without the belly, which is almost clean."""
        self.collect_by_name(["Wash Zone: Tail", "Wash Zone: Paws"])
        self.assertTrue(self.can_reach_location("Ryan 1 - Completed"))
        self.assertTrue(self.can_reach_location("Ryan 1 - Ending Dialogue"))
        self.assertFalse(self.can_reach_location("Ryan 2 - Completed"))

    def test_finish_alexander_1_needs_belly(self) -> None:
        """The belly holds 24% of the dirt, and the sponge does not wash a locked zone over the edge."""
        self.collect_by_name(["Progressive Alexander Level", "Wash Zone: Tail", "Wash Zone: Paws", "Wash Zone: Head"])
        self.assertFalse(self.can_reach_location("Alexander 1 - Completed"))
        self.collect_by_name("Wash Zone: Belly")
        self.assertTrue(self.can_reach_location("Alexander 1 - Completed"))
        self.assertTrue(self.can_reach_location("Alexander 1 - Ending Dialogue"))

    def test_finish_alexander_2_with_belly_only(self) -> None:
        """Seen in the game: the belly holds 94% of the dirt, and the game removes the rest."""
        self.collect_by_name(["Progressive Alexander Level", "Trash Can"])
        self.assertFalse(self.can_reach_location("Alexander 2 - Completed"))
        self.collect_by_name("Wash Zone: Belly")
        self.assertTrue(self.can_reach_location("Alexander 2 - Middle Dialogue"))
        self.assertTrue(self.can_reach_location("Alexander 2 - Completed"))
        self.assertTrue(self.can_reach_location("Alexander 2 - Ending Dialogue"))

    def test_finish_without_head(self) -> None:
        """Seen in the game: Ryan 2 without the head (16% of the dirt). Without the head and the tail, too much is left."""
        self.collect_by_name(["Progressive Ryan Level", "Wash Zone: Belly", "Wash Zone: Paws"])
        self.assertFalse(self.can_reach_location("Ryan 2 - Completed"))
        self.collect_by_name("Wash Zone: Tail")
        self.assertTrue(self.can_reach_location("Ryan 2 - Completed"))
        self.assertFalse(self.can_reach_location("Ryan 2 - Head Clean"))

    def test_finish_without_tail(self) -> None:
        self.collect_by_name(["Progressive Ryan Level", "Wash Zone: Belly", "Wash Zone: Paws", "Wash Zone: Head"])
        self.assertTrue(self.can_reach_location("Ryan 2 - Completed"))
        self.assertFalse(self.can_reach_location("Ryan 2 - Tail Clean"))

    def test_wounds_are_separate(self) -> None:
        self.collect_by_name("Progressive Conrad Level")
        self.assertFalse(self.can_reach_location("Conrad 2 - Wound 5 Bandaged"))
        self.collect_by_name("First Aid Kit")
        for number in range(1, 6):
            self.assertTrue(self.can_reach_location(f"Conrad 2 - Wound {number} Bandaged"))
        self.assertTrue(self.can_reach_location("Conrad 2 - All Wounds Bandaged"))

    def test_middle_dialogue_conrad_2(self) -> None:
        """The bandages count for 25%, so a third of the dirt is enough. The belly and the tail hold 31%."""
        self.collect_by_name(["Progressive Conrad Level", "First Aid Kit", "Wash Zone: Tail", "Wash Zone: Belly"])
        self.assertFalse(self.can_reach_location("Conrad 2 - Middle Dialogue"))
        self.collect_by_name("Wash Zone: Paws")
        self.assertTrue(self.can_reach_location("Conrad 2 - Middle Dialogue"))
        self.assertFalse(self.can_reach_location("Conrad 2 - Completed"))

    def test_all_sticks_and_boots(self) -> None:
        self.collect_by_name("Progressive Conrad Level")
        self.assertFalse(self.can_reach_location("Conrad 1 - All Sticks Thrown Away"))
        self.collect_by_name("Trash Can")
        self.assertTrue(self.can_reach_location("Conrad 1 - All Sticks Thrown Away"))
        self.assertFalse(self.can_reach_location("Alexander 2 - All Boots Thrown Away"))
        self.collect_by_name("Progressive Alexander Level")
        self.assertTrue(self.can_reach_location("Alexander 2 - All Boots Thrown Away"))

    def test_ladder(self) -> None:
        self.collect_by_name(["Progressive Alexander Level", "Wash Zone: Head"])
        self.assertTrue(self.can_reach_location("Alexander 1 - Head Clean"))
        ladder = [item for item in self.multiworld.itempool if item.name == "Step Ladder"]
        self.assertEqual([item.classification for item in ladder], [ItemClassification.useful])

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


class TestRyan5WithoutHead(DragNWashTestBase):
    def test_paws_are_enough(self) -> None:
        """The bar shows 82.4% with the paws, and the game removes the rest from 80%."""
        self.collect_all_but(["Wash Zone: Head"])
        for route in ("Ryan Route", "Conrad Route", "Ryan + Conrad Route"):
            self.assertTrue(self.can_reach_location(f"Ryan 5 ({route}) - Middle Dialogue"), route)
            self.assertTrue(self.can_reach_location(f"Ryan 5 ({route}) - Completed"), route)
            self.assertFalse(self.can_reach_location(f"Ryan 5 ({route}) - Head Clean"), route)

    def test_paws_are_needed(self) -> None:
        self.collect_all_but(["Wash Zone: Paws"])
        self.assertFalse(self.can_reach_location("Ryan 5 (Ryan Route) - Completed"))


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
    options = {"goal": "any_romance", "adult_content": True, "censored_names": False}


class TestPerLevel(DragNWashTestBase):
    """Touch, position, outlet and music checks in each level."""
    options = {"reaction_checks": "per_level", "outlet_checks": "per_level", "music_checks": "per_level",
               "level_unlock": "individual", "sponge_unlock": "per_dragon", "pose_checks": "per_dragon"}

    def test_names(self) -> None:
        names = {location.name for location in self.multiworld.get_locations(self.player)}
        for name in ("Ryan - Head Touched", "Ryan - Tail Raised", "Tail Raised", "Make Alexander Sit", "Music Changed",
                     "Ryan - Heart Animation", "Touch the Gate Outlet (Hand)", "Ryan 4 - Face Sprayed",
                     "Conrad 2 - Tail Raised", "Conrad 1 - Head Lowered", "Alexander 1 - Rolled on Back"):
            self.assertNotIn(name, names)
        for name in ("Ryan 1 - Head Touched", "Conrad 2 - Head Touched", "Alexander 1 - Sat Down", "Ryan 4 - Music Changed",
                     "Ryan 5 (Conrad Route) - Tail Raised", "Conrad 4 (Ryan Route) - Touch the Gate Outlet (Wet Sponge)"):
            self.assertIn(name, names)

    def test_levels(self) -> None:
        for name in ("Rolled on Back", "Belly Touched", "Face Sprayed", "Music Changed", "Touch the Corner Outlet (Wet Sponge)"):
            self.assertTrue(self.can_reach_location(f"Ryan 1 - {name}"), name)
            self.assertFalse(self.can_reach_location(f"Ryan 2 - {name}"), name)
        self.collect_by_name("Level Unlock: Ryan 2")
        self.assertTrue(self.can_reach_location("Ryan 2 - Rolled on Back"))


class TestPerLevelNothing(DragNWashTestBase):
    options = {**TestPerLevel.options, "start_with_nothing": True}

    def test_start(self) -> None:
        self.assertTrue(self.can_reach_location("Ryan 1 - Touch the Gate Outlet (Hand)"))
        for name in ("Head Touched", "Music Changed", "Touch the Gate Outlet (Dry Sponge)"):
            self.assertFalse(self.can_reach_location(f"Ryan 1 - {name}"), name)
        self.collect_by_name("Sponge (Conrad)")
        self.assertFalse(self.can_reach_location("Ryan 1 - Touch the Gate Outlet (Dry Sponge)"))
        self.collect_by_name("Sponge (Ryan)")
        self.assertTrue(self.can_reach_location("Ryan 1 - Touch the Gate Outlet (Dry Sponge)"))
        self.assertFalse(self.can_reach_location("Ryan 1 - Touch the Gate Outlet (Wet Sponge)"))
