"""Cuts the game's four fonts out of the open fonts on Google Fonts.

    uv run --with fonttools python tools/fonts.py

Reads every character in the files of WORDS, so run it again after a text changes. The downloads stay in the system temp folder.
"""

import re
import tempfile
import urllib.parse
import urllib.request
from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets/LaserDefender/Fonts"
WORDS = [
    ROOT / "Assets/LaserDefender/Rules/Words.cs",
    ROOT / "Assets/Kit/Core/PauseWords.cs",
]
SOURCE = "https://raw.githubusercontent.com/google/fonts/main/ofl/"
CACHE = Path(tempfile.gettempdir()) / "laser-defender-fonts"

LATIN = "".join(chr(code) for code in range(0x20, 0x7F))
FONTS = {
    "AnybodyWide-ExtraBold": (
        "anybody",
        "Anybody[wdth,wght].ttf",
        {"wdth": 118, "wght": 800},
        False,
    ),
    "Anybody-ExtraBold": (
        "anybody",
        "Anybody[wdth,wght].ttf",
        {"wdth": 100, "wght": 800},
        False,
    ),
    "NotoSerifTC-Black": ("notoseriftc", "NotoSerifTC[wght].ttf", {"wght": 900}, True),
    "NotoSansTC-Regular": ("notosanstc", "NotoSansTC[wght].ttf", {"wght": 400}, True),
}


def fetch(folder: str, name: str) -> Path:
    path = CACHE / folder / name
    if not path.exists():
        path.parent.mkdir(parents=True, exist_ok=True)
        with urllib.request.urlopen(
            f"{SOURCE}{folder}/{urllib.parse.quote(name)}"
        ) as response:
            path.write_bytes(response.read())
    return path


def words() -> str:
    source = "\n".join(path.read_text(encoding="utf-8") for path in WORDS)
    texts = re.findall(r'"((?:[^"\\]|\\.)*)"', source)
    return "".join(sorted(set("".join(texts))))


def cut(font: TTFont, axes: dict[str, int], characters: str, family: str) -> TTFont:
    font = instancer.instantiateVariableFont(font, axes)
    options = subset.Options()
    options.layout_features = ["kern", "mark", "mkmk", "ccmp", "locl"]
    options.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14]
    options.notdef_outline = True
    cutter = subset.Subsetter(options)
    cutter.populate(text=characters)
    cutter.subset(font)
    for record in font["name"].names:
        if record.nameID in (1, 4, 6):
            record.string = family
    return font


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    for name, (folder, source, axes, with_words) in FONTS.items():
        font = cut(
            TTFont(fetch(folder, source)),
            axes,
            LATIN + (words() if with_words else ""),
            name,
        )
        font["head"].modified = font["head"].created
        font.recalcTimestamp = False
        font.save(OUT / f"{name}.ttf")
        licence = OUT / f"OFL-{folder}.txt"
        licence.write_bytes(fetch(folder, "OFL.txt").read_bytes())
        print(
            f"{name}.ttf  {(OUT / f'{name}.ttf').stat().st_size // 1024} KB  {len(font.getBestCmap())} characters"
        )


if __name__ == "__main__":
    main()
