"""Bake a stage's side-view strip using its zone backgrounds and existing field assets."""
import argparse
import json
import math
import random
from pathlib import Path


def bake(stage):
    rng = random.Random(stage["id"])
    left, right = math.floor(stage["xMin"]) - 20, math.ceil(stage["xMax"]) + 20
    near, far = math.floor(stage["laneZMin"]) - 10, math.ceil(stage["laneZMax"]) + 44
    back = stage["laneZMax"]
    placements, water = [], []

    def card(sprite, group, x, z):
        placements.append(dict(kind="card", sprite=sprite, prop="", group=group,
                               x=round(x, 3), y=round(z, 3), scale=1, isCastingShadow=group != "flowers"))

    def prop(name, x, z, yaw=0):
        placements.append(dict(kind="prop", prop=name, sprite="", group=name,
                               x=x, y=z, scale=1, yaw=yaw, isCastingShadow=True))

    for x in range(left, right, 2):
        card("tree_02", "tree", x + rng.random(), rng.uniform(back + 18, far - 2))
        card("grass_tuft_01", "flowers", x + rng.random(), rng.uniform(near + 1, stage["laneZMin"] - 1))
    for zone in stage["zones"]:
        x = zone["x"]
        mid = x + zone["length"] / 2
        key = zone["background"]
        if zone["order"] != 1:
            prop("flag", x, back + 1)
        if key == "stream_bridge":
            points = [dict(x=mid + dx, y=back + dz) for dx, dz in [(-7, 8), (0, 3), (7, 5), (10, 11)]]
            water.append(dict(name="stream", points=points, width=1.4, height=.03))
            prop("bridge", mid, back + 3, 5)
        elif key == "camp_flags":
            prop("tent", mid - 4, back + 4, 20)
            prop("flag", mid + 2, back + 2)
            for offset in range(5):
                card("rock_01", "wall_1", mid + 3 + offset, back + 5)
        elif key not in ("rocky_grove", "meadow_path"):
            raise ValueError(f"Unknown zone background {key}")
        for _ in range(round(zone["length"])):
            sprite, group = rng.choice([("boulder_01", "boulder"), ("rock_01", "stone")]
                                       if key == "rocky_grove" else [("tree_02", "tree"), ("bush_01", "bush")])
            card(sprite, group, rng.uniform(x, x + zone["length"]), rng.uniform(back + 8, back + 18))
    center = (back + stage["laneZMin"]) / 2
    layout = dict(seed=stage["order"], path=dict(points=[dict(x=left, y=center), dict(x=right, y=center)],
                                                  branch=[], halfWidth=1.8), banks=[], water=water, placements=placements)
    # Level footing through the lane and stream, with a shallow roll behind the trees.
    heights = [round(125 * (1 - math.cos(max(0, z - back - 12) / 9)) * (.7 + .3 * math.sin(x / 11)))
               for z in range(near, far + 1) for x in range(left, right + 1)]
    height = dict(originX=left, originZ=near, cell=1, width=right-left+1, depth=far-near+1, heightsMm=heights)
    return layout, height


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("stage", type=Path, help="Resources/Data/Stage/<stage>.json")
    args = parser.parse_args()
    stage = json.loads(args.stage.read_text())
    for key, data in zip(("layoutFile", "heightFile"), bake(stage)):
        path = (args.stage.parents[2] / stage[key]).with_suffix(".json")
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(data, separators=(",", ":")) + "\n")
