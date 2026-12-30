"""Makes worlds with random options and random items, and writes what the APWorld can reach.
CoreTests.exe then checks that the C# rules give the same result.
Usage: python compare_logic.py <Archipelago folder with worlds/dragnwash> <output.json>"""
import json
import random
import sys

sys.path.insert(0, sys.argv[1])
from BaseClasses import CollectionState  # noqa: E402
from Options import Choice, Range, Toggle  # noqa: E402
from test.general import setup_multiworld  # noqa: E402
from worlds.dragnwash import locations  # noqa: E402
from worlds.dragnwash.options import SLOT_DATA_OPTIONS, DragNWashOptions  # noqa: E402
from worlds.dragnwash.world import DragNWashWorld  # noqa: E402

rng = random.Random(1)
STEPS = ("generate_early", "create_regions", "create_items", "set_rules", "connect_entrances")
worlds = []
for number in range(60):
    options = {}
    for name in SLOT_DATA_OPTIONS:
        option = DragNWashOptions.type_hints[name]
        if number and issubclass(option, (Choice, Toggle)):
            options[name] = rng.choice(list(option.options.values())) if issubclass(option, Choice) else rng.randint(0, 1)
    options["clean_percent_step"] = rng.choice((10, 25, 50, 100))
    multiworld = setup_multiworld(DragNWashWorld, STEPS, options=options, seed=number)
    world = multiworld.worlds[1]
    pool = [item for item in multiworld.itempool if item.advancement]
    states = []
    for amount in (0, .2, .4, .6, .75, .85, .92, .97, 1):
        state = CollectionState(multiworld)
        for item in rng.sample(pool, int(len(pool) * amount)):
            state.collect(item, True)
        counts = {str(world.item_name_to_id[name]): count for name, count in state.prog_items[1].items()
                  if count and name in world.item_name_to_id}
        reachable = [loc.address for loc in multiworld.get_locations(1) if loc.address and loc.can_reach(state)]
        states.append({"items": counts, "reachable": reachable})
    worlds.append({"slot_data": dict(world.fill_slot_data()), "states": states,
                   "locations": [loc.address for loc in multiworld.get_locations(1) if loc.address]})
with open(sys.argv[2], "w", encoding="utf-8") as f:
    json.dump({"names": locations.LOCATION_NAME_TO_ID, "worlds": worlds}, f)
print(len(worlds), "worlds")
