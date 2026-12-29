from test.bases import WorldTestBase

from ..data import GAME_NAME
from ..world import DragNWashWorld


class DragNWashTestBase(WorldTestBase):
    game = GAME_NAME
    world: DragNWashWorld
