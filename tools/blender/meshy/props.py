"""One row per Meshy-made prop or decor piece (bonus sets spec). height in metres (mug = 0.35); budget = triangles
(props stay well under the prop budget); pieces = fracture chunks for <Name>_broken.fbx, 0 for none."""
import os
from collections import namedtuple

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCES = os.path.join(ROOT, "download-assets", "ai", "bonus")

Row = namedtuple("Row", "glb height budget pieces")

PROPS = {}
