"""One row per Meshy-made prop or decor piece (bonus sets spec). height in metres (mug = 0.35); budget = triangles
(props stay well under the prop budget); pieces = fracture chunks for <Name>_broken.fbx, 0 for none; keep = share of
the model's height kept (1 = all; a gift box drops its bow so its top is flat)."""
import os
from collections import namedtuple

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCES = os.path.join(ROOT, "download-assets", "ai", "bonus")

Row = namedtuple("Row", "glb height budget pieces keep", defaults=(1.0,))

# Birthday Bash (download-assets/ai/bonus/birthday/<Name>/model.glb; prompts and task ids in PROMPT.md)
_BB = "birthday/{}/model.glb"
PROPS = {
    "GiftBoxSmall": Row(_BB.format("GiftBoxSmall"), 0.22, 600, 0, 0.78),
    "GiftBoxTall": Row(_BB.format("GiftBoxTall"), 0.40, 600, 0, 0.9),
    "CakeBig": Row(_BB.format("CakeBig"), 0.22, 600, 5),
    "CakeSmall": Row(_BB.format("CakeSmall"), 0.16, 600, 5),
    "PartyCup": Row(_BB.format("PartyCup"), 0.30, 600, 0),
    "PartyHat": Row(_BB.format("PartyHat"), 0.34, 600, 0),
    "Pinata": Row(_BB.format("Pinata"), 0.45, 450, 5),
    "Bunting": Row(_BB.format("Bunting"), 0.30, 1200, 0),
    "BalloonCluster": Row(_BB.format("BalloonCluster"), 0.80, 1500, 0),
}
