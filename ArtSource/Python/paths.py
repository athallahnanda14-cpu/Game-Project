"""Folder layout of the art pipeline. Set LUMENFALL_ART to keep the working files somewhere else."""

import os

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.environ.get("LUMENFALL_ART", os.path.normpath(os.path.join(HERE, "..", "work")))
GAME = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "_Lumenfall"))
