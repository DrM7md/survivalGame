#!/usr/bin/env python3
"""Remove the GPOS table from the UI font (requires `pip install fonttools`).

Unity 6.0's legacy text generator applies the font's pair-adjustment records to
text it has mirrored for right-to-left display, which pushes some Arabic letters
(most visibly reh) out of view. The game shapes Arabic itself, so the table is
not needed. Run this once on any replacement font:

    python Tools/strip-font-positioning.py Assets/Wildhaven/Resources/Arabic.ttf
"""
import sys
from fontTools.ttLib import TTFont

path = sys.argv[1]
font = TTFont(path)
if 'GPOS' in font:
    del font['GPOS']
    font.save(path)
    print('Removed GPOS from', path)
else:
    print('No GPOS table in', path)
