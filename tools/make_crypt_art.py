"""Draws the pictures of the Trial of Power (Content/power). Run from the repository's folder: python3 tools/make_crypt_art.py

These are the pictures of versions 0.3.3 to 0.3.5. Since 0.3.6 the pictures come from Art/power: this script overwrites them.
Since 0.3.7 the crypt uses the game's own gates, locks, switches, posts, crystals, belt, slabs, wheels, keys and gravestone: it no longer
reads those pictures."""
from PIL import Image, ImageDraw

OUT = "Content/power/"
DARK, LINE = (24, 16, 32, 255), (40, 32, 56, 255)
PALE = [(248, 240, 216, 255), (208, 192, 168, 255), (136, 120, 120, 255)]
RED = [(248, 200, 176, 255), (216, 112, 88, 255), (136, 48, 56, 255)]
BLUE = [(224, 240, 248, 255), (144, 176, 208, 255), (80, 96, 144, 255)]
GOLD = [(248, 232, 136, 255), (224, 168, 56, 255), (144, 88, 32, 255)]
STEEL = [(240, 248, 248, 255), (160, 176, 192, 255), (88, 96, 120, 255)]
WOOD = [(200, 144, 88, 255), (144, 88, 56, 255), (88, 48, 40, 255)]
STONE = [(184, 184, 192, 255), (128, 128, 144, 255), (80, 80, 104, 255)]
GREEN, EMBER = (72, 200, 120, 255), (248, 96, 48, 255)


class Cell:
    """One frame: shapes are drawn, then a dark line goes around all of them."""
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.im = Image.new("RGBA", (w, h))
        self.d = ImageDraw.Draw(self.im)

    def box(self, x, y, w, h, c): self.d.rectangle((x, y, x + w - 1, y + h - 1), fill=c)
    def dot(self, x, y, c): self.d.point((x, y), fill=c)
    def line(self, *p, c, w=1): self.d.line(p, fill=c, width=w)
    def oval(self, x, y, w, h, c): self.d.ellipse((x, y, x + w - 1, y + h - 1), fill=c)
    def poly(self, *p, c): self.d.polygon(p, fill=c)

    def outlined(self, c=DARK):
        px, out = self.im.load(), self.im.copy()
        o = out.load()
        for y in range(self.h):
            for x in range(self.w):
                if px[x, y][3]: continue
                if any(0 <= x + a < self.w and 0 <= y + b < self.h and px[x + a, y + b][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))): o[x, y] = c
        self.im = out
        self.d = ImageDraw.Draw(out)
        return self


def sheet(name, cells, columns):
    w, h = cells[0].w, cells[0].h
    im = Image.new("RGBA", (w * columns, h * -(-len(cells) // columns)))
    for i, c in enumerate(cells): im.paste(c.im, (i % columns * w, i // columns * h))
    im.save(OUT + name + ".png", optimize=True)


def skull(c, x, y, way, b, size=1):
    """12 by 11, its top left at x, y. way: 0 front, 1 back, 2 side (to the right)."""
    hi, mid, low = b
    c.oval(x, y, 12, 9, mid)
    c.box(x + 2, y + 7, 8, 4, mid)
    c.oval(x + 1, y, 9, 6, hi)
    if way == 0:
        c.box(x + 1, y + 4, 4, 3, DARK); c.box(x + 7, y + 4, 4, 3, DARK)
        c.dot(x + 3, y + 5, EMBER); c.dot(x + 8, y + 5, EMBER)
        c.dot(x + 5, y + 7, low); c.dot(x + 6, y + 7, low)
        for i in (3, 5, 7): c.dot(x + i, y + 9, LINE); c.dot(x + i + 1, y + 10, low)
    elif way == 1:
        c.box(x + 2, y + 6, 8, 2, mid); c.line(x + 5, y + 2, x + 6, y + 5, x + 5, y + 7, c=low); c.box(x + 3, y + 9, 6, 2, low)
    else:
        c.box(x + 7, y + 4, 3, 3, DARK); c.dot(x + 9, y + 5, EMBER); c.box(x + 1, y + 8, 4, 3, (0, 0, 0, 0))
        c.box(x + 5, y + 9, 6, 1, LINE); c.box(x + 5, y + 10, 5, 1, low)


def ribs(c, x, y, way, b, w=8, h=6):
    hi, mid, low = b
    c.box(x, y, w, h, LINE)
    for i in range(0, h, 2): c.box(x + (i // 2 == h // 2 - 1), y + i, w - 2 * (i // 2 == h // 2 - 1), 1, hi if i == 0 else mid)
    if way != 2: c.box(x + w // 2 - 1, y, 2, h, mid if way else low)
    else: c.box(x + 1, y, 2, h, mid)


def skeleton(b, way, step):
    c, (hi, mid, low) = Cell(24, 28), b
    top = [3, 4, 2][step]
    # legs
    hip = top + 18
    if step == 2: legs = [(9, hip, 7, 25), (14, hip, 17, 24)]
    elif way == 2: legs = [(11, hip, 8, 26), (12, hip, 15, 25)] if step else [(11, hip, 11, 26), (13, hip, 13, 26)]
    else: legs = [(9, hip, 9, 26 - 2 * step), (14, hip, 14, 24 + 2 * step)]
    for x, y, x2, y2 in legs:
        c.line(x, y, x2, y2, c=mid, w=2); c.box(x2 - 1, y2, 4 if way == 2 else 3, 1, hi)
    c.box(8, hip - 1, 8, 2, mid)
    ribs(c, 8, top + 11, way, b)
    # arms
    if step == 2: arms = [(7, top + 12, 3, top + 7), (16, top + 12, 20, top + 7)]
    elif way == 2: arms = [(12, top + 12, 15 + step, top + 17)]
    else: arms = [(6, top + 12, 5, top + 18 - step * 2), (17, top + 12, 18, top + 16 + step * 2)]
    for a in arms: c.line(*a, c=mid, w=2); c.box(a[2] - 1, a[3], 3, 2, hi)
    skull(c, 6, top, way, b)
    return c.outlined()


def heap(w, h, b, extra=None):
    c, (hi, mid, low) = Cell(w, h), b
    c.oval(2, h - 9, w - 4, 8, low)
    for x, y, x2, y2 in ((3, h - 4, 10, h - 8), (w - 5, h - 4, w - 12, h - 9), (6, h - 3, w - 8, h - 3), (4, h - 7, 8, h - 3), (w - 9, h - 3, w - 4, h - 7)):
        c.line(x, y, x2, y2, c=mid, w=2); c.box(x - 1, y - 1, 2, 2, hi); c.box(x2, y2, 2, 2, hi)
    if extra: extra(c)
    skull(c, w // 2 - 6, h - 16, 0, b)
    return c.outlined()


def weapon(c, rank, pose, way):
    """The weapon in the captain's right hand; way 2 looks to the right."""
    if rank == "sword":
        at = {0: (34, 30, 34, 12), 1: (34, 29, 34, 11), 2: (35, 20, 20, 3), 3: (33, 30, 46, 38), 4: (34, 34, 40, 46)}[pose]
        if way == 1: at = tuple(47 - v if i % 2 == 0 else v for i, v in enumerate(at))
        c.line(*at, c=STEEL[1], w=3); c.line(*at, c=STEEL[0], w=1)
        c.box(at[0] - 3, at[1] - 1, 7, 2, GOLD[1])
        if pose != 4:
            x = (6 if way == 0 else 31) if way != 2 else 24
            c.oval(x, 24, 10 if way != 2 else 7, 14, WOOD[2]); c.oval(x + 1, 25, 8 if way != 2 else 5, 12, STEEL[1]); c.box(x + 3, 28, 3, 6, GOLD[1])
    elif rank == "bow":
        x, y = (30, 18) if way == 2 else (8, 20)
        if way == 2:
            c.d.arc((x - 6, y - 4, x + 8, y + 22), -90, 90, fill=WOOD[0], width=2)
            c.line(x + 1, y - 4, x - (5 if pose == 2 else 0), y + 9, x + 1, y + 22, c=STEEL[0])
            if pose == 2: c.line(x - 5, y + 9, x + 12, y + 9, c=STEEL[1]); c.box(x + 11, y + 8, 3, 3, STEEL[0])
        else:
            lower = way == 0
            c.d.arc((12, 20, 36, 38), 0 if lower else 180, 180 if lower else 360, fill=WOOD[0], width=2)
            yy = 29
            c.line(12, yy, 24, yy - (5 if pose == 2 else 0) * (1 if lower else -1), 36, yy, c=STEEL[0])
            if pose == 2: c.line(24, yy - 4, 24, yy + (13 if lower else -14), c=STEEL[1])
    else:
        at = {0: (34, 32, 34, 12), 1: (34, 31, 34, 11), 2: (32, 18, 24, 4), 3: (30, 26, 38, 38), 4: (30, 28, 38, 40)}[pose]
        if way == 1: at = tuple(47 - v if i % 2 == 0 else v for i, v in enumerate(at))
        c.line(*at, c=WOOD[0], w=3)
        x, y = at[2], at[3]
        c.box(x - 8, y - 5 if y > 8 else 1, 16, 9, STONE[1]); c.box(x - 8, y - 5 if y > 8 else 1, 16, 3, STONE[0]); c.box(x - 8, (y - 5 if y > 8 else 1) + 7, 16, 2, STONE[2])


def captain(rank, way, pose):
    c = Cell(48, 48)
    armor, cloth = {"sword": (STEEL, (160, 40, 56, 255)), "bow": (WOOD, (48, 120, 72, 255)), "hammer": (GOLD, (88, 56, 136, 255))}[rank]
    hi, mid, low = PALE
    bob = [0, 1, 1, 0, 4][pose]
    top = 6 + bob
    behind = way == 1
    if behind: weapon(c, rank, pose, way)
    # the cape
    c.poly((15, top + 17), (32, top + 17), (35, 44), (12, 44), c=tuple(v // 2 for v in cloth[:3]) + (255,)) if way != 1 else None
    # legs
    a, b2 = (45 - 2 * (pose == 1), 45 - 2 * (pose == 0)) if pose < 2 else (45, 45)
    for x, e in ((18, a), (27, b2)):
        c.box(x, 36, 4, e - 36, mid); c.box(x - 1, e - 4, 6, 4, armor[1]); c.box(x - 1, e - 4, 6, 1, armor[0])
    # body
    ribs(c, 16, top + 15, way, PALE, 16, 12)
    c.box(15, top + 26, 18, 4, armor[1]); c.box(15, top + 26, 18, 1, armor[0])
    c.poly((20, top + 30), (28, top + 30), (26, top + 36), (22, top + 36), c=cloth)
    if way == 1: c.poly((14, top + 15), (33, top + 15), (36, 43), (11, 43), c=cloth); c.line(20, top + 20, 18, 41, c=tuple(v // 2 for v in cloth[:3]) + (255,)); c.line(28, top + 20, 30, 41, c=tuple(v // 2 for v in cloth[:3]) + (255,))
    # shoulders and arms
    for x in (10, 30): c.oval(x, top + 13, 9, 8, armor[1]); c.oval(x + 1, top + 13, 6, 4, armor[0])
    right = {2: (34, top + 18, 35, 20), 3: (34, top + 19, 33, 30), 4: (34, top + 19, 34, 34)}.get(pose, (34, top + 20, 34, 30))
    for arm in ((13, top + 20, 11, 31), right): c.line(*arm, c=mid, w=3); c.box(arm[2] - 1, arm[3] - 1, 4, 4, hi)
    # the head, 16 wide
    x, y = (16 if way != 2 else 18), top + 1
    c.oval(x, y, 16, 13, mid); c.oval(x + 1, y, 12, 8, hi); c.box(x + 3, y + 10, 10, 5, mid)
    if way == 0:
        for e in (2, 9): c.box(x + e, y + 6, 5, 4, DARK); c.box(x + e + 2, y + 7, 2, 2, EMBER)
        c.box(x + 7, y + 10, 2, 2, low); c.box(x + 3, y + 13, 10, 1, LINE)
        for i in (5, 8, 11): c.dot(x + i, y + 12, LINE); c.dot(x + i, y + 14, LINE)
    elif way == 2:
        c.box(x + 9, y + 6, 5, 4, DARK); c.box(x + 11, y + 7, 2, 2, EMBER); c.box(x + 7, y + 13, 7, 1, LINE); c.box(x + 1, y + 11, 5, 4, low)
    # helmet
    c.box(x - 1, y - 1, 18, 5, armor[1]); c.box(x, y - 2, 16, 2, armor[0])
    if rank == "sword": c.box(x + 7, y - 5, 3, 7, cloth); c.box(x + 6, y - 4, 1, 4, cloth)
    if rank == "bow": c.poly((x + 2, y - 2), (x + 8, y - 6), (x + 14, y - 2), c=armor[1])
    if rank == "hammer": c.poly((x - 1, y + 2), (x - 5, y - 5), (x + 2, y - 2), c=PALE[0]); c.poly((x + 16, y + 2), (x + 20, y - 5), (x + 13, y - 2), c=PALE[0])
    if not behind: weapon(c, rank, pose, way)
    return c.outlined()


def coffin(mark, frame):
    c = Cell(32, 40)
    shape = ((8, 3), (23, 3), (28, 12), (23, 33), (8, 33), (3, 12))
    def body(points, down, *colors):
        c.poly(*[(x, y + down) for x, y in points], c=colors[1]); c.poly(*points, c=colors[0])
    body(shape, 4, STONE[1], STONE[2])
    inner = ((10, 6), (21, 6), (25, 13), (21, 30), (10, 30), (6, 13))
    if frame < 2:
        c.poly(*inner, c=DARK); c.poly((10, 7), (21, 7), (23, 12), (8, 12), c=(56, 24, 40, 255)); c.poly((9, 14), (22, 14), (19, 28), (12, 28), c=(40, 16, 32, 255))
    if frame == 1:
        half = tuple((x, y) for x, y in ((8, 16), (27, 16), (23, 31), (8, 31), (5, 18)))
        c.poly(*half, c=STONE[0]); c.poly(*((x, y) for x, y in ((9, 18), (25, 18), (21, 29), (10, 29))), c=STONE[1])
    if frame == 2:
        body(tuple((x, y - 2) for x, y in shape), 3, STONE[0], STONE[2]); c.poly(*[(x, y - 2) for x, y in inner], c=STONE[1])
        c.line(10, 4, 21, 4, 25, 11, c=(216, 216, 224, 255))
        skull(c, 10, 6, 0, (STONE[0], STONE[0], STONE[2])); c.dot(13, 11, DARK); c.dot(18, 11, DARK)
    # whose it is, on the foot end
    y = 22 if frame == 2 else 34
    g = GOLD[0] if frame == 2 else GOLD[1]
    if mark == 1: c.line(12, y + (3 if frame == 2 else 1), 20, y + (-4 if frame == 2 else 1), c=g, w=2 if frame == 2 else 1); c.box(12, y - (0 if frame == 2 else 1), 3, 3, g)
    if mark == 2: c.d.arc((11, y - 5, 21, y + 4), 0, 180, fill=g, width=2); c.line(11, y, 21, y, c=g)
    if mark == 3: c.box(11, y - 3, 10, 4, g); c.box(15, y, 2, 5 if frame == 2 else 3, g)
    return c.outlined()


def gate(frame):
    c, high = Cell(16, 24), [2, 8, 14, 20][frame]
    for x in (1, 6, 11):
        c.box(x, 22 - high, 4, high, PALE[1]); c.box(x, 22 - high, 1, high, PALE[0]); c.box(x + 3, 22 - high, 1, high, PALE[2])
        c.poly((x, 22 - high), (x + 3, 22 - high), (x + 1, 20 - high), c=PALE[0])
        for y in range(18, 23 - high, -6): c.box(x, y, 4, 1, PALE[2])
    if frame == 3: c.box(0, 9, 16, 2, STEEL[2]); c.box(0, 9, 16, 1, STEEL[1])
    return c.outlined()


def lock(big):
    c = Cell(16, 16)
    w = 12 if big else 8
    x = 8 - w // 2
    c.d.arc((x + 1, 1, x + w - 2, 11), 180, 360, fill=STEEL[1], width=2)
    c.box(x, 6, w, 8, GOLD[1]); c.box(x, 6, w, 2, GOLD[0]); c.box(x, 13, w, 1, GOLD[2]); c.box(7, 9, 2, 3, DARK)
    return c.outlined()


def plate(down):
    c = Cell(16, 16)
    c.box(0, 0, 16, 16, STONE[2])
    c.box(1, 1, 14, 14, STONE[1] if down else STONE[0])
    if not down: c.box(1, 13, 14, 2, STONE[1]); c.box(1, 1, 14, 1, (216, 216, 224, 255))
    else: c.box(1, 1, 14, 2, DARK)
    c.oval(5, 4, 6, 5, LINE); c.box(6, 8, 4, 3, LINE); c.dot(6, 6, STONE[0]); c.dot(9, 6, STONE[0])
    return c


def post(free):
    c = Cell(16, 24)
    col = GREEN if free else EMBER
    c.box(5, 6, 6, 16, WOOD[1]); c.box(5, 6, 2, 16, WOOD[0]); c.box(10, 6, 1, 16, WOOD[2]); c.box(3, 19, 10, 3, STONE[1]); c.box(3, 19, 10, 1, STONE[0])
    c.box(4, 11, 8, 2, STEEL[1]); c.oval(3, 1, 10, 8, PALE[1]); c.box(5, 4, 2, 2, col); c.box(9, 4, 2, 2, col)
    return c.outlined()


def crystal(back):
    c = Cell(16, 24)
    hi, mid, low = ((255, 216, 200, 255), (240, 104, 72, 255), (152, 40, 48, 255)) if back else ((216, 240, 255, 255), (88, 152, 248, 255), (40, 72, 176, 255))
    c.box(3, 19, 10, 3, STONE[1]); c.box(3, 19, 10, 1, STONE[0])
    c.poly((8, 2), (13, 9), (8, 18), (3, 9), c=mid); c.poly((8, 2), (3, 9), (8, 9), c=hi); c.poly((13, 9), (8, 18), (8, 9), c=low)
    return c.outlined()


def belt(i, back):
    c = Cell(16, 16)
    c.box(0, 0, 16, 16, WOOD[2]); c.box(0, 2, 16, 12, (96, 80, 96, 255))
    for x in range(16):
        u = (x - 2 * i) % 16
        if u in (0, 8): c.box(x, 2, 1, 12, LINE)
        if u in (1, 9): c.box(x, 2, 1, 12, (136, 120, 136, 255))
        v = abs((u if not back else 15 - u) - 4)
        for y in range(4, 12):
            k = abs(y - 7.5)
            if int(k) == ((7 - (u if not back else 15 - u)) if (u if not back else 15 - u) <= 7 else -1) and k < 4: c.dot(x, y, PALE[1])
    c.box(0, 1, 16, 1, STEEL[2]); c.box(0, 14, 16, 1, STEEL[2])
    return c


def slab(k):
    c = Cell(16, 16)
    c.box(0, 0, 16, 16, (104, 96, 112, 255)); c.box(0, 0, 16, 1, (144, 136, 152, 255)); c.box(0, 0, 1, 16, (144, 136, 152, 255)); c.box(0, 15, 16, 1, LINE); c.box(15, 0, 1, 16, LINE)
    lines = [((3, 1), (6, 6), (4, 10), (8, 14)), ((12, 1), (9, 5), (11, 9), (6, 12)), ((2, 2), (7, 7), (5, 14))]
    for p in lines[:k + 1] if k < 2 else lines: c.line(*[v for q in p for v in q], c=DARK)
    if k == 2: c.line(7, 7, 14, 4, c=DARK); c.line(7, 7, 14, 12, c=DARK)
    return c


def wheel():
    c = Cell(24, 24)
    for p in (((12, 0), (9, 5), (14, 5)), ((23, 12), (18, 9), (18, 14)), ((11, 23), (9, 18), (14, 18)), ((0, 11), (5, 9), (5, 14)),
              ((20, 3), (15, 5), (18, 8)), ((20, 20), (18, 15), (15, 18)), ((3, 20), (5, 15), (8, 18)), ((3, 3), (8, 5), (5, 8))): c.poly(*p, c=STEEL[0])
    c.oval(3, 3, 18, 18, PALE[1]); c.oval(6, 6, 12, 12, LINE)
    c.line(5, 11, 18, 11, c=PALE[0], w=2); c.line(11, 5, 11, 18, c=PALE[0], w=2); c.oval(8, 8, 8, 8, PALE[1]); c.box(9, 10, 2, 2, EMBER); c.box(13, 10, 2, 2, EMBER)
    return c.outlined()


def key(big):
    c = Cell(16, 16)
    a, b, l = GOLD if big else STEEL
    if big: c.oval(3, 1, 10, 8, b); c.box(6, 3, 4, 3, DARK); c.box(7, 8, 3, 7, b); c.box(9, 11, 4, 1, b); c.box(9, 13, 4, 1, b); c.dot(4, 3, a); c.dot(5, 2, a)
    else: c.oval(5, 1, 7, 6, b); c.box(7, 3, 2, 2, DARK); c.box(7, 6, 2, 8, b); c.box(9, 10, 2, 1, b); c.box(9, 12, 2, 1, b)
    return c.outlined()


def shots():
    c = [Cell(16, 16) for _ in range(6)]
    c[0].line(4, 11, 11, 4, c=PALE[1], w=2)
    for x, y in ((2, 11), (4, 13), (11, 2), (13, 4)): c[0].box(x, y - 1, 2, 2, PALE[0])
    c[1].line(1, 8, 12, 8, c=WOOD[0]); c[1].poly((11, 6), (15, 8), (11, 10), c=STEEL[0]); c[1].box(0, 6, 3, 1, EMBER); c[1].box(0, 10, 3, 1, EMBER)
    for i in (2, 3):
        c[i].d.arc((-6, 0, 12, 15), -70, 70, fill=(160, 216, 255, 255), width=3); c[i].d.arc((-6 + i % 2, 1, 10, 14), -60, 60, fill=(255, 255, 255, 255), width=1)
    for i in (4, 5):
        r = 6 - i % 2
        c[i].oval(8 - r, 8 - r, 2 * r, 2 * r, (40, 80, 216, 255)); c[i].oval(10 - r, 10 - r, 2 * r - 4, 2 * r - 4, (96, 176, 255, 255)); c[i].oval(6, 6, 4, 4, (240, 255, 255, 255))
    for i in (0, 1): c[i].outlined()
    return c


def bow(drawn):
    c = Cell(16, 16)
    c.d.arc((1, -5, 14, 10), 0, 180, fill=WOOD[0], width=2)
    c.line(1, 3, 7, 0 if drawn else 3, 14, 3, c=STEEL[0])
    if drawn: c.line(7, 0, 7, 13, c=STEEL[1]); c.box(6, 12, 3, 2, STEEL[0])
    return c.outlined()


def hole():
    """The low hole for the belt, in the wall above it: 32 by 32, the upper half wall, the lower half open to both sides."""
    c = Cell(32, 32)
    c.box(0, 0, 32, 20, STONE[2]); c.box(0, 0, 32, 2, STONE[0]); c.box(0, 2, 32, 9, STONE[1])
    for x in (7, 15, 23): c.box(x, 2, 1, 9, STONE[2])
    c.box(0, 11, 32, 1, STONE[2])
    for x in range(1, 32, 4): c.poly((x, 17), (x + 2, 17), (x + 1, 22), c=PALE[0])
    return c


def grave(k):
    """0: the stone over the crypt's stair, with the hollow for the pendant; 1: the same with the pendant's light in it; 2: the stair."""
    c = Cell(32, 32)
    if k == 2:
        c.box(0, 12, 32, 20, LINE); c.box(2, 14, 28, 18, DARK)
        for i, y in enumerate((16, 20, 24, 28)): c.box(4 - i, y, 24 + 2 * i, 2, [STONE[2], STONE[2], STONE[1], STONE[0]][i]); c.box(4 - i, y + 2, 24 + 2 * i, 1, LINE)
        c.box(0, 12, 2, 20, STONE[1]); c.box(30, 12, 2, 20, STONE[2]); c.box(0, 11, 32, 2, STONE[1])
        return c
    c.oval(3, 1, 26, 22, STONE[1]); c.box(3, 12, 26, 15, STONE[1]); c.oval(5, 2, 20, 12, STONE[0]); c.oval(6, 4, 20, 14, STONE[1])
    c.box(3, 12, 2, 15, STONE[0]); c.box(27, 12, 2, 15, STONE[2]); c.box(1, 26, 30, 5, STONE[2]); c.box(1, 26, 30, 2, STONE[0])
    glow = [LINE, (56, 120, 248, 255)][k]
    c.poly((16, 7), (21, 12), (16, 18), (11, 12), c=glow); c.poly((16, 9), (19, 12), (16, 16), (13, 12), c=DARK if k == 0 else (184, 224, 255, 255))
    c.box(9, 21, 14, 1, STONE[2]); c.box(11, 23, 10, 1, STONE[2])
    return c.outlined()


VIOLET = [(136, 88, 184, 255), (88, 48, 136, 255), (56, 24, 88, 255)]


def king_skull(k):
    """64 by 56, the crown with it: 0 shut, 1 the jaw open and the eyes alight, 2 slumped, the ember in the brow to be seen; 3 without its crown, for the last fight and Link's hands."""
    c, (hi, mid, low) = Cell(64, 56), PALE
    jaw = [0, 7, 3, 0][k]
    # jaw
    c.box(19, 41 + jaw, 26, 9, low); c.box(20, 41 + jaw, 24, 7, mid)
    for i in range(21, 43, 4): c.box(i, 39 + jaw, 3, 4, hi)
    if jaw: c.box(20, 38, 24, jaw + 1, DARK)
    # the head
    c.oval(8, 9, 48, 34, low); c.oval(8, 8, 48, 32, mid); c.oval(11, 8, 38, 22, hi); c.box(17, 32, 30, 8, mid); c.box(17, 38, 30, 2, low)
    for i in range(19, 46, 4): c.box(i, 38, 3, 4, hi)
    # eyes and nose
    lit = k in (1, 3)
    for x in (14, 37):
        c.oval(x, 20, 13, 13, DARK)
        if k != 2: c.oval(x + 4, 24, 5, 5, (72, 136, 255, 255)); c.box(x + 5, 25, 3, 3, (216, 240, 255, 255) if lit else (144, 192, 255, 255))
    c.poly((32, 29), (28, 36), (36, 36), c=DARK)
    c.line(44, 9, 41, 14, 45, 18, c=low); c.line(12, 18, 17, 20, c=low)
    if k == 2: c.oval(26, 10, 12, 12, EMBER); c.oval(28, 12, 8, 8, (255, 208, 96, 255)); c.box(31, 14, 3, 3, (255, 255, 232, 255))
    elif k == 3: c.oval(28, 12, 8, 8, LINE); c.oval(30, 14, 4, 4, EMBER)
    if k != 3:
        c.box(13, 6, 38, 6, GOLD[1]); c.box(13, 6, 38, 2, GOLD[0]); c.box(13, 11, 38, 1, GOLD[2])
        for x in (13, 21, 29, 37, 45): c.poly((x, 6), (x + 5, 6), (x + 2, 0), c=GOLD[1]); c.line(x + 1, 5, x + 2, 1, c=GOLD[0])
        for x in (19, 30, 41): c.box(x, 7, 4, 3, (208, 48, 72, 255))
        if k == 2: c.oval(26, 10, 12, 12, EMBER); c.oval(28, 12, 8, 8, (255, 208, 96, 255)); c.box(31, 14, 3, 3, (255, 255, 232, 255))
    return c.outlined()


def king_body():
    """176 by 96: shoulders, spine and ribs, a torn cloak behind; its lower edge is the grave's."""
    c, (hi, mid, low) = Cell(176, 96), PALE
    c.poly((34, 18), (142, 18), (168, 95), (8, 95), c=VIOLET[2])
    for x in range(14, 164, 15): c.poly((x + 8, 28), (x + 13, 95), (x + 3, 95), c=VIOLET[1])
    c.box(83, 10, 10, 85, low); c.box(84, 10, 7, 85, mid)
    for y in range(12, 95, 7): c.box(82, y, 12, 4, hi); c.box(82, y + 3, 12, 1, low)
    for i, y in enumerate((30, 43, 56, 69, 82)):
        w = [46, 50, 48, 42, 34][i]
        for side in (-1, 1):
            a = (88 - w, y - 8, 88 + w, y + 18)
            start, end = (180, 265) if side < 0 else (275, 360)
            c.d.arc(a, start, end, fill=low, width=7); c.d.arc((a[0], a[1] - 1, a[2], a[3] - 1), start, end, fill=mid, width=5); c.d.arc((a[0] + 1, a[1] - 1, a[2] - 1, a[3] - 1), start, end, fill=hi, width=2)
    for x in (18, 126):
        c.oval(x, 10, 34, 26, GOLD[2]); c.oval(x, 9, 34, 23, GOLD[1]); c.oval(x + 4, 10, 22, 12, GOLD[0])
        for i in (4, 14, 24): c.poly((x + i, 12), (x + i + 6, 12), (x + i + 3, 2), c=PALE[0])
    c.box(48, 16, 80, 6, mid); c.box(48, 16, 80, 2, hi)
    return c.outlined()


def king_hand(k):
    """48 by 40, the left one (on the screen): 0 open over the floor, 1 a fist, 2 stuck in the floor, 3 reaching, palm up."""
    c, (hi, mid, low) = Cell(48, 40), PALE
    c.box(18, 0, 5, 12, mid); c.box(25, 0, 5, 12, mid); c.box(18, 0, 2, 12, hi); c.box(25, 0, 2, 12, hi)
    c.box(14, 9, 20, 5, GOLD[1]); c.box(14, 9, 20, 2, GOLD[0])
    if k == 1:
        c.oval(8, 13, 32, 24, low); c.oval(8, 12, 32, 22, mid)
        for x in (10, 17, 24, 31): c.oval(x, 20, 8, 14, low); c.oval(x, 19, 7, 12, mid); c.oval(x + 1, 19, 4, 5, hi)
        c.box(34, 16, 6, 10, mid)
    else:
        c.oval(11, 12, 26, 15, low); c.oval(11, 11, 26, 14, mid); c.oval(14, 12, 16, 7, hi)
        long = [13, 0, 8, 15][k]
        for i, x in enumerate((8, 16, 24, 32)):
            e = x + [-3, -1, 1, 3][i]
            for a, b in ((0, 0.5), (0.5, 1)):
                c.line(x + 3 + (e - x) * a, 23 + long * a, x + 3 + (e - x) * b, 23 + long * b, c=mid, w=5)
            c.box(x + (e - x) // 2 + 1, 23 + long // 2, 5, 2, hi); c.poly((e, 22 + long), (e + 6, 22 + long), (e + 3, 26 + long), c=hi)
        c.line(36, 18, 43, 26 if k != 3 else 18, c=mid, w=5); c.box(41, 25 if k != 3 else 17, 4, 4, hi)
        if k == 2: c.box(6, 33, 37, 6, (0, 0, 0, 0))
    return c.outlined()


def heap_of_hand():
    c, (hi, mid, low) = Cell(40, 28), PALE
    c.oval(3, 16, 34, 10, low)
    for p in ((4, 22, 15, 15), (12, 24, 24, 20), (35, 22, 26, 14), (20, 25, 34, 24), (16, 12, 10, 20), (24, 10, 30, 19)): c.line(*p, c=mid, w=4); c.box(p[0] - 1, p[1] - 1, 4, 4, hi); c.box(p[2] - 1, p[3] - 1, 4, 4, hi)
    c.box(12, 12, 17, 5, GOLD[1]); c.box(12, 12, 17, 2, GOLD[0])
    return c.outlined()


def king_arm():
    c = Cell(16, 16)
    c.oval(2, 2, 12, 12, PALE[2]); c.oval(2, 1, 12, 11, PALE[1]); c.oval(4, 2, 7, 5, PALE[0])
    return c.outlined()


def king_rib():
    """A rib that stands in the floor: 24 by 40."""
    c = Cell(24, 40)
    c.oval(3, 32, 18, 6, STONE[2])
    c.d.arc((-16, 2, 18, 66), 285, 360, fill=PALE[2], width=7); c.d.arc((-16, 1, 17, 66), 285, 360, fill=PALE[1], width=5); c.d.arc((-15, 1, 15, 66), 290, 355, fill=PALE[0], width=2)
    return c.outlined()


def main():
    sheet("king-skull", [king_skull(i) for i in range(4)], 4)
    sheet("king-body", [king_body()], 1)
    Image.open(OUT + "king-body.png").crop((0, 0, 176, 80)).save(OUT + "king-body.png", optimize=True)    # (the rest is in the grave)
    sheet("king-hand", [king_hand(i) for i in range(4)], 4)
    sheet("king-hand-heap", [heap_of_hand()], 1)
    sheet("king-arm", [king_arm()], 1)
    sheet("king-rib", [king_rib()], 1)
    sheet("grave", [grave(i) for i in range(3)], 3)
    sheet("skeletons", [skeleton(b, way, step) for b in (PALE, RED, BLUE) for way in range(3) for step in range(3)], 9)
    sheet("bow", [bow(0), bow(1)], 2)
    sheet("heap", [heap(24, 18, PALE), heap(24, 18, RED)], 2)
    sheet("captains-heap", [heap(32, 24, PALE, e) for e in (
        lambda c: (c.line(4, 20, 27, 8, c=STEEL[0], w=2), c.box(6, 17, 3, 3, GOLD[1])),
        lambda c: (c.d.arc((3, 2, 28, 24), 180, 300, fill=WOOD[0], width=2),),
        lambda c: (c.box(20, 5, 10, 8, STONE[1]), c.box(20, 5, 10, 2, STONE[0]), c.line(24, 12, 18, 20, c=WOOD[0], w=2)))], 3)
    for rank in ("sword", "bow", "hammer"): sheet("captain-" + rank, [captain(rank, way, pose) for way in range(3) for pose in range(5)], 5)
    sheet("shots", shots(), 6)
    sheet("gate", [gate(i) for i in range(4)], 4)
    sheet("locks", [lock(0), lock(1)], 2)
    sheet("plate", [plate(0), plate(1)], 2)
    sheet("coffin", [coffin(m, f) for m in range(4) for f in range(3)], 3)
    sheet("post", [post(0), post(1)], 2)
    sheet("crystal", [crystal(0), crystal(1)], 2)
    sheet("belt", [belt(i, b) for b in (0, 1) for i in range(8)], 8)
    sheet("belt-hole", [hole()], 1)
    sheet("slab", [slab(i) for i in range(3)], 3)
    sheet("wheel", [wheel()], 1)
    sheet("keys", [key(0), key(1)], 2)


if __name__ == "__main__": main()
