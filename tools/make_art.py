"""Draws the mod's own pictures (Content/*.png) from the letters below. Run it from the repository: python tools/make_art.py"""
from pathlib import Path

from PIL import Image

CONTENT = Path(__file__).resolve().parent.parent / "Content"
CLEAR = (0, 0, 0, 0)
COLORS = {
    ".": CLEAR, "k": (24, 24, 32, 255), "b": (56, 72, 136, 255), "l": (104, 136, 208, 255), "w": (240, 248, 255, 255),
    "r": (216, 56, 48, 255), "y": (248, 208, 72, 255), "o": (240, 128, 40, 255), "p": (240, 160, 168, 255),
    "g": (24, 136, 56, 255), "G": (72, 216, 88, 255), "L": (184, 255, 160, 255),
}

# A bomb on wheels, with ears and a burning tail: from above as it goes down, and from its side.
BOMBCHU_DOWN = """
.......oy.......
.......ro.......
.......k........
..kk..kk..kk....
.kppkkkkkkppk...
.kppkbbbbkppk...
..kkbblbbbkk....
...kbllbbbk.....
.kkkblbbbbkkk...
.kykbbbbbbkyk...
.kkkbbbbbbkkk...
...kwkbbwkk.....
...kkwbbkwk.....
....kbbbbk......
.....kppk.......
......kk........
"""
BOMBCHU_SIDE = """
................
......kk........
.....kppk.......
.....kppkkkk....
.oy...kkbbbbk...
yrok.kkbllbbbk..
.o.kkkblbbbwkbk.
....kkbbbbbwkbpk
....kkbbbbbbbbpk
....kkbbbbbbbbk.
.....kkkkkkkkk..
....kyyk..kyyk..
....kyyk..kyyk..
.....kk....kk...
................
................
"""
SPARK = """
...w....
...y....
..yyy...
wyywyyw.
..yyy...
...y....
...w....
........
"""
CALL = """
..kkkk..
.kwyyok.
.kwyyok.
.kwyyok.
.kwyyok.
..kyok..
..kyok..
...kk...
..kkkk..
.kwyyok.
.kyyook.
..kkkk..
"""
TWO = """
.kkkkk.
kwwwwwk
kwkkwwk
.kkwwk.
.kwwkk.
kwwkkkk
kwwwwwk
kkkkkkk
"""


def picture(rows: str) -> Image.Image:
    lines = rows.strip("\n").splitlines()
    image = Image.new("RGBA", (len(lines[0]), len(lines)), CLEAR)
    image.putdata([COLORS[letter] for line in lines for letter in line])
    return image


def strip(frames: list[Image.Image], name: str) -> None:
    image = Image.new("RGBA", (16 * len(frames), 16), CLEAR)
    for i, frame in enumerate(frames):
        image.paste(frame, (16 * i, 0))
    CONTENT.mkdir(exist_ok=True)
    image.save(CONTENT / name)


def light() -> Image.Image:
    """The lamp's light in a dark room: a clear circle (the radius Lantern.cs knows), then darker in a few steps, slightly green."""
    size, radius, steps = 192, 64, 5
    image = Image.new("RGBA", (size, size))
    middle = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            away = (((x - middle) ** 2 + (y - middle) ** 2) ** 0.5 - radius * 0.8) / (radius * 0.6)
            step = min(max(int(away * steps) + 1, 0), steps) if away > 0 else 0
            image.putpixel((x, y), (0, 20 * (steps - step) // steps, 6 * (steps - step) // steps, 255 * step // steps))
    return image


def main() -> None:
    down, right = picture(BOMBCHU_DOWN), picture(BOMBCHU_SIDE)
    flip, mirror = Image.Transpose.FLIP_TOP_BOTTOM, Image.Transpose.FLIP_LEFT_RIGHT
    strip([down.transpose(flip), down, right.transpose(mirror), right], "bombchu.png")    # up, down, left, right
    picture(SPARK).save(CONTENT / "spark.png")
    picture(TWO).save(CONTENT / "two.png")
    picture(CALL).save(CONTENT / "call.png")
    light().save(CONTENT / "light.png")
    Image.new("RGBA", (16, 16), (0, 0, 0, 255)).save(CONTENT / "dark.png")


if __name__ == "__main__":
    main()
