#!/usr/bin/env python3
"""Designs the shop cosmetics and writes them into CosmeticData.cs.

Run from the repository root:  python3 tools/make_cosmetics.py
Line format (also read by CosmeticBuilder.cs):
  i category index price name     starts an item
  p shape anchor x y z sx sy sz colour material rx ry rz
  g animation anchor x y z side   parts until 'e' move together
  r gold|diamond|ghost            recolours the whole monkey
  l                               crackling lightning
Shapes: S ball, C box, Y cylinder, K cone, D dome, T ring.  Anchors: head, torso, hands, handR.
"""
import math, os
from collections import OrderedDict

HATS, FACE, BACK, AURA, HANDS, SUIT, PET = 0, 1, 3, 4, 5, 6, 7
ITEMS = []

class Item:
    def __init__(self, cat, index, price, name, anchor):
        self.cat, self.index, self.price, self.name, self.anchor = cat, index, price, name, anchor
        self.lines = []
        ITEMS.append(self)

    def p(self, shape, at, size, colour, mat='m', rot=(0, 0, 0), anchor=None):
        nums = lambda v: ' '.join(f'{n:.4g}' for n in v)
        self.lines.append(f'p {shape} {anchor or self.anchor} {nums(at)} {nums(size)} {colour} {mat} {nums(rot)}')

    def S(self, at, size, colour, **k): self.p('S', at, size, colour, **k)
    def C(self, at, size, colour, **k): self.p('C', at, size, colour, **k)
    def Y(self, at, size, colour, **k): self.p('Y', at, size, colour, **k)    # size y = half height
    def K(self, at, size, colour, **k): self.p('K', at, size, colour, **k)    # size y = half height
    def D(self, at, size, colour, **k): self.p('D', at, size, colour, **k)
    def T(self, at, size, colour, **k): self.p('T', at, size, colour, **k)

    def rod(self, a, b, width, colour, shape='Y', ends=True, **k):
        d = [b[i] - a[i] for i in range(3)]
        length = math.sqrt(sum(x * x for x in d))
        ux, uy, uz = (x / length for x in d)
        rx = math.degrees(math.acos(max(-1, min(1, uy))))
        ry = math.degrees(math.atan2(ux, uz)) if abs(ux) + abs(uz) > 1e-6 else 0
        self.p(shape, [(a[i] + b[i]) / 2 for i in range(3)], (width, length / 2, width), colour, rot=(rx, ry, 0), **k)
        if ends:
            self.S(a, (width,) * 3, colour, **k)
            self.S(b, (width,) * 3, colour, **k)

    def chain(self, points, widths, colour, **k):
        for i in range(len(points) - 1):
            self.rod(points[i], points[i + 1], widths[i], colour, **k)

    def group(self, anim, at, side=1, anchor=None):
        self.lines.append(f'g {anim} {anchor or self.anchor} {at[0]:.4g} {at[1]:.4g} {at[2]:.4g} {side}')

    def end(self): self.lines.append('e')

def ring(n, radius, y, start=0):
    """(angle, point) pairs around the up axis; angle 0 faces forward."""
    for i in range(n):
        a = start + i * 360 / n
        yield a, (math.sin(math.radians(a)) * radius, y, math.cos(math.radians(a)) * radius)

def banana(it, centre, length, thick, tilt=0, yaw=0, colour='ffd93b', mat='m', **k):
    """A curved banana lying across x, ends curving up, tilted around z."""
    ct, st = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
    cy, sy = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    def put(x, y, z=0):
        x, y = x * ct - y * st, x * st + y * ct
        x, z = x * cy + z * sy, -x * sy + z * cy
        return (centre[0] + x, centre[1] + y, centre[2] + z)
    pts = [put((t - .5) * length, ((t - .5) * 2) ** 2 * length * .22 - length * .07) for t in (0, .2, .4, .6, .8, 1)]
    widths = [thick * w for w in (.7, .95, 1, .95, .7)]
    it.chain(pts, widths, colour, mat=mat, **k)
    for end, sign in ((pts[0], -1), (pts[-1], 1)):
        it.S(end, (thick * .5,) * 3, '6b4a12', **k)
    it.rod(pts[-1], put(length * .56, length * .22), thick * .3, '7a5a16', **k)

# ---------------- hats (10-12 belong to the owner; 2, 3, 4 and 6 replace old hats) ----------------
def hat(index, price, name): return Item(HATS, index, price, name, 'head')
GOLD, PALE = 'ffb500', 'ffd447'

h = hat(13, 90, 'Banana Hat')
banana(h, (0, .2, 0), .36, .11, tilt=-6)
h.T((0, .135, 0), (.27, .2, .27), '7a5a16')

h = hat(2, 150, 'Top Hat')
h.Y((0, .148, 0), (.36, .011, .36), '23212b')
h.Y((0, .265, 0), (.23, .11, .23), '23212b')
h.Y((0, .18, 0), (.238, .022, .238), 'c22f3d')

h = hat(3, 400, 'Golden Crown')
h.Y((0, .16, 0), (.24, .028, .24), GOLD, mat='g')
for a, at in ring(6, .105, .215):
    h.K(at, (.058, .045, .04), GOLD, mat='g', rot=(0, a, 0))
    h.S((at[0], .262, at[2]), (.024,) * 3, PALE, mat='g')
for a, at in ring(6, .121, .16, 30):
    h.S(at, (.028, .03, .014), 'e0243a', rot=(0, a, 0))

h = hat(14, 130, 'Cowboy Hat')
h.Y((0, .14, 0), (.42, .01, .36), '8a5a2b')
for s in (-1, 1):
    h.S((s * .19, .162, 0), (.09, .03, .3), '8a5a2b', rot=(0, 0, s * 28))
h.Y((0, .2, 0), (.22, .055, .22), '8a5a2b')
h.D((0, .253, 0), (.22, .09, .22), '9a6a35')
h.Y((0, .165, 0), (.228, .018, .228), '4a2c12')
h.S((0, .165, .115), (.035, .035, .012), GOLD, mat='g')

h = hat(15, 220, 'Shark Hat')
h.D((0, .06, -.005), (.385, .34, .36), '5b7f9e')
for s in (-1, 1):
    h.S((s * .09, .165, .135), (.045, .045, .025), 'ffffff')
    h.S((s * .09, .165, .15), (.022, .022, .012), '111111')
    h.K((s * .19, .085, -.03), (.05, .06, .09), '4a6b88', rot=(0, 0, -s * 105))
for a, at in ring(9, .172, .09, 0):
    if -85 < (a + 180) % 360 - 180 < 85:
        h.K((at[0] * 1.02, .085, at[2] * .93), (.035, .025, .02), 'ffffff', rot=(180, 0, 0))
h.K((0, .275, -.05), (.035, .07, .14), '4a6b88', rot=(-22, 0, 0))

h = hat(6, 220, 'Demon Horns')
for s in (-1, 1):
    h.chain([(s * .09, .13, .03), (s * .15, .2, .03), (s * .165, .265, .02)], [.062, .045], 'b01e2c')
    h.K((s * .15, .3, .01), (.042, .045, .042), '5a0d14', rot=(-6, 0, s * 22))

h = hat(16, 250, 'Angel Halo')
h.group('bob', (0, .29, 0))
h.T((0, 0, 0), (.27, .4, .27), 'ffe873', mat='e', rot=(-20, 0, 0))
h.T((0, 0, 0), (.3, .9, .3), 'fff3a0', mat='a', rot=(-20, 0, 0))
h.end()

h = hat(17, 200, 'Banana Headphones')
pts = [(math.cos(math.radians(a)) * .2, .03 + math.sin(math.radians(a)) * .16, 0) for a in range(0, 181, 20)]
h.chain(pts, [.026] * 9, '2b2b33')
for s in (-1, 1):
    h.S((s * .185, .025, 0), (.05, .11, .1), '2b2b33')
    banana(h, (s * .225, .025, 0), .17, .062, tilt=90 * s, yaw=0)

h = hat(18, 260, 'Wizard Hat')
h.Y((0, .14, 0), (.44, .008, .44), '3a2a8c')
h.K((0, .29, 0), (.26, .15, .26), '4632a8')
h.K((.02, .455, -.012), (.085, .065, .085), '4632a8', rot=(-14, 0, -16))
h.Y((0, .163, 0), (.262, .016, .262), GOLD, mat='g')
for x, y, z, s in ((0, .26, .1, .045), (.07, .2, .095, .028), (-.065, .33, .058, .025)):
    h.C((x, y, z), (s * .7, s * .7, .01), 'ffe873', mat='e', rot=(0, 0, 45))
    h.C((x, y, z), (s * .7, s * .7, .011), 'ffe873', mat='e')

h = hat(19, 240, 'Viking Helmet')
h.D((0, .08, 0), (.37, .28, .34), '9aa3ad')
h.Y((0, .095, 0), (.375, .018, .345), '6b5a3a')
h.C((0, .21, .02), (.028, .03, .3), '6b5a3a')
for a, at in ring(10, .183, .095):
    h.S((at[0], at[1], at[2] * .93), (.018,) * 3, 'd8dde3')
for s in (-1, 1):
    h.chain([(s * .16, .14, 0), (s * .25, .17, 0), (s * .29, .245, 0)], [.075, .055], 'f2e6c9')
    h.K((s * .292, .29, 0), (.052, .045, .052), 'c9b48a', rot=(0, 0, -s * 5))

h = hat(20, 200, 'Pirate Hat')
h.S((0, .175, -.01), (.3, .14, .22), '1d1a22')
h.S((0, .19, .1), (.36, .16, .05), '1d1a22', rot=(-12, 0, 0))
h.S((0, .19, -.11), (.36, .14, .05), '1d1a22', rot=(12, 0, 0))
h.T((0, .143, 0), (.3, .24, .27), GOLD, mat='g')
h.S((0, .215, .128), (.055, .055, .018), 'f4f4f4')
h.S((0, .185, .13), (.032, .022, .012), 'f4f4f4')
for s in (-1, 1):
    h.S((s * .012, .218, .138), (.012,) * 3, '1d1a22')
    h.rod((-s * .045, .16, .128), (s * .045, .19, .13), .011, 'f4f4f4')

h = hat(4, 100, 'Party Hat')
h.K((0, .265, 0), (.21, .13, .21), 'ff5fa2')
for y, w, c in ((.19, .175, '35d0c0'), (.255, .122, 'ffd93b'), (.32, .07, '35d0c0')):
    h.T((0, y, 0), (w, .3, w), c)
h.S((0, .4, 0), (.055,) * 3, 'ffd93b')

h = hat(21, 180, 'Santa Hat')
h.K((0, .235, -.005), (.27, .095, .27), 'd4202c')
h.chain([(0, .29, -.015), (.09, .33, -.03), (.175, .285, -.04)], [.1, .065], 'd4202c')
h.S((.205, .255, -.04), (.075,) * 3, 'ffffff')
h.T((0, .145, 0), (.27, .75, .27), 'ffffff')

h = hat(22, 180, 'Frog Hat')
h.D((0, .07, -.005), (.385, .29, .36), '49b63f')
for s in (-1, 1):
    h.S((s * .095, .215, .065), (.11,) * 3, '49b63f')
    h.S((s * .095, .225, .105), (.07, .07, .045), 'ffffff')
    h.S((s * .095, .228, .127), (.034, .038, .016), '111111')
    h.S((s * .12, .12, .15), (.035, .022, .012), 'ff8fa3')
h.rod((-.055, .125, .17), (.055, .125, .17), .01, '1f5c1a')

h = hat(23, 160, 'Cat Ears')
h.T((0, .11, 0), (.31, .25, .18), '2b2b33')
for s in (-1, 1):
    h.K((s * .11, .2, 0), (.11, .062, .055), '2b2b33', rot=(0, 0, -s * 20))
    h.K((s * .11, .192, .019), (.065, .042, .025), 'ff8fb3', rot=(0, 0, -s * 20))

h = hat(24, 210, 'Duck Hat')
h.S((0, .2, -.02), (.24, .12, .22), 'ffd93b')
h.S((0, .29, .035), (.14,) * 3, 'ffd93b')
h.S((0, .275, .11), (.085, .032, .08), 'ff8a1f')
h.K((0, .235, -.135), (.075, .045, .05), 'ffd93b', rot=(-50, 0, 0))
for s in (-1, 1):
    h.S((s * .038, .315, .095), (.022,) * 3, '111111')
    h.S((s * .115, .2, -.02), (.04, .07, .13), 'f2c41f')

h = hat(25, 600, 'Fire Crown')
h.Y((0, .16, 0), (.25, .022, .25), '5a1a10')
for a, at in ring(9, .108, .215):
    tall = .075 if int(a / 40) % 2 == 0 else .05
    h.group('flicker', (at[0], .175, at[2]))
    h.K((0, tall, 0), (.055, tall, .055), 'ff4a12', mat='e')
    h.K((0, tall * .7, 0), (.033, tall * .7, .066), 'ffb21f', mat='e')
    h.S((0, tall * .6, 0), (.09, tall * 2.6, .09), 'ff7a1f', mat='a')
    h.end()

h = hat(26, 600, 'Ice Crown')
h.Y((0, .16, 0), (.25, .022, .25), '7fd4ff', mat='d')
for a, at in ring(8, .108, .22):
    tall = (.095, .05)[int(a / 45) % 2]
    h.K((at[0] * 1.03, .18 + tall, at[2] * 1.03), (.042, tall, .042), 'c8f1ff', mat='d', rot=(8, a, 0))
    h.C((at[0] * 1.12, .16, at[2] * 1.12), (.026, .026, .014), '2aa8ff', rot=(0, a, 45))

h = hat(27, 700, 'Galaxy Helmet')
h.S((0, .005, .005), (.47, .47, .47), '8a5cff', mat='t')
h.T((0, -.17, 0), (.34, 1.1, .34), '2a1d5c')
h.T((0, .01, 0), (.475, .2, .475), 'b79bff', mat='e', rot=(18, 0, 14))
h.group('spin', (0, .05, 0))
for a, at in ring(7, .255, 0):
    y = .11 * math.sin(math.radians(a * 2))
    h.S((at[0], y, at[2]), (.022,) * 3, ('ffffff', '7fe7ff', 'ff8af0')[int(a) % 3], mat='e')
h.end()

h = hat(28, 800, 'Diamond Crown')
h.Y((0, .162, 0), (.25, .03, .25), 'bfefff', mat='d')
for a, at in ring(8, .11, .225):
    h.K(at, (.055, .04, .03), 'bfefff', mat='d', rot=(0, a, 0))
    h.C((at[0], .272, at[2]), (.032, .032, .032), 'e6fbff', mat='d', rot=(45, a, 45))
for a, at in ring(8, .127, .162, 22.5):
    h.C(at, (.026, .026, .014), 'e6fbff', mat='d', rot=(0, a, 45))

h = hat(29, 1200, 'Banana King Crown')
h.Y((0, .165, 0), (.27, .032, .27), GOLD, mat='g')
h.T((0, .135, 0), (.285, .8, .285), 'f7f2e6')
h.D((0, .19, 0), (.22, .17, .22), 'b01e3c')
for a, at in ring(5, .128, .245):
    s, c = math.sin(math.radians(a)), math.cos(math.radians(a))
    h.chain([(s * .128, .19, c * .128), (s * .155, .25, c * .155), (s * .14, .31, c * .14)], [.04, .032], 'ffd93b')
    h.S((s * .14, .325, c * .14), (.022,) * 3, '6b4a12')
    h.S((s * .14, .165, c * .14), (.03, .03, .014), '7b3df0', rot=(0, a, 0))
banana(h, (0, .325, 0), .13, .042, tilt=70, colour=PALE, mat='g')

h = hat(30, 350, 'Miner Hat')
h.D((0, .125, -.005), (.34, .29, .31), 'ffc61a')
h.Y((0, .142, -.005), (.355, .037, .325), 'f2b100')
h.Y((0, .105, -.005), (.4, .007, .37), 'd99a00')                     # brim
h.C((0, .252, -.005), (.035, .03, .25), 'd99a00')                    # ridge over the top
h.Y((0, .222, .142), (.085, .025, .085), '6a737d', rot=(72, 0, 0))   # lamp
h.Y((0, .2295, .1655), (.064, .005, .064), 'fff7b0', mat='e', rot=(72, 0, 0))
h.S((0, .232, .172), (.13, .13, .06), 'fff2a0', mat='a', rot=(-18, 0, 0))
SMALL = {'n': ['000', '000', '110', '101', '101'], 'b': ['100', '100', '111', '101', '111'], 'i': ['1', '0', '1', '1', '1'],
         'z': ['0000', '1111', '0010', '0100', '1111'], 'l': ['1', '1', '1', '1', '1'], 'e': ['000', '111', '101', '110', '111']}
PIXEL = .0078
word = [SMALL[c] for c in 'nbizzle']
left = -(sum(len(g[0]) for g in word) + len(word) - 1) * PIXEL / 2
for glyph in word:
    for row, bits in enumerate(glyph):
        for col, bit in enumerate(bits):
            if bit == '1':
                x = -(left + (col + .5) * PIXEL)    # +x is on the viewer's left
                a = math.asin(x / .1775)
                h.C((x, .162 - row * PIXEL * 1.15, -.005 + math.cos(a) * .1635), (PIXEL * 1.04, PIXEL * 1.18, .006), '1d1a22', rot=(0, math.degrees(a), 0))
    left += (len(glyph[0]) + 1) * PIXEL

# ---------------- face (1-3 are the old glasses) ----------------
def face(index, price, name): return Item(FACE, index, price, name, 'head')

g = face(4, 150, 'Pixel Glasses')
rows = ['11111111111', '1w11101w111', '11w11011w11', '01110001110']
for y, row in enumerate(rows):
    for x, c in enumerate(row):
        if c != '0':
            g.C(((x - 5) * .025, .066 - y * .022, .212), (.025, .022, .012), 'ffffff' if c == 'w' else '111111')
for s in (-1, 1):
    g.rod((s * .135, .065, .205), (s * .165, .06, .04), .012, '111111')

g = face(5, 170, 'Heart Glasses')
for s in (-1, 1):
    x = s * .07
    for d in (-1, 1):
        g.S((x + d * .019, .05, .208), (.048, .046, .014), 'ff2f6d')
    g.C((x, .028, .208), (.047, .047, .012), 'ff2f6d', rot=(0, 0, 45))
    g.S((x - .022, .058, .216), (.014, .012, .006), 'ffc2d4')
    g.rod((s * .1, .05, .2), (s * .165, .055, .04), .01, 'c81852')
g.rod((-.03, .048, .212), (.03, .048, .212), .01, 'c81852')

g = face(6, 250, 'X-Ray Glasses')
for s in (-1, 1):
    x = s * .068
    g.Y((x, .037, .205), (.092, .006, .092), 'f4f4f4', rot=(90, 0, 0))
    for i, c in enumerate(('2b2b33', 'c8ff3a', '2b2b33', 'c8ff3a')):
        g.Y((x, .037, .212 + i * .002), (.078 - i * .018, .002, .078 - i * .018), c, mat='e' if c == 'c8ff3a' else 'm', rot=(90, 0, 0))
    g.rod((s * .11, .045, .2), (s * .165, .055, .04), .012, 'd4202c')
g.rod((-.025, .045, .21), (.025, .045, .21), .012, 'd4202c')

g = face(7, 130, 'Banana Mustache')
for s in (-1, 1):
    banana(g, (s * .058, -.076, .212), .12, .042, tilt=-s * 8)

g = face(8, 230, 'Gas Mask')
g.S((0, -.055, .165), (.2, .15, .11), '3f4a3a')
g.Y((0, -.085, .225), (.075, .022, .075), '2a3128', rot=(100, 0, 0))
g.Y((0, -.089, .249), (.055, .006, .055), '8c9488', rot=(100, 0, 0))
for s in (-1, 1):
    g.Y((s * .095, -.075, .185), (.072, .028, .072), '2a3128', rot=(90, s * 42, 0))
    g.Y((s * .118, -.078, .21), (.052, .006, .052), '8c9488', rot=(90, s * 42, 0))
    g.Y((s * .068, .037, .196), (.09, .008, .09), '2a3128', rot=(90, 0, 0))
    g.S((s * .068, .037, .203), (.07, .07, .012), '9fdcff', mat='t')
    g.rod((s * .1, -.03, .18), (s * .165, .02, .02), .022, '1d1a22')

g = face(9, 400, 'Glowing Eyes')
for s in (-1, 1):
    g.S((s * .065, .035, .19), (.056, .056, .024), '35f7ff', mat='e')
    g.S((s * .065, .035, .206), (.022, .022, .008), 'ffffff', mat='e')
    g.S((s * .065, .035, .196), (.13, .11, .07), '35f7ff', mat='a')

# ---------------- back ----------------
def back(index, price, name): return Item(BACK, index, price, name, 'torso')

def feathers(it, colours, mat, count, reach, spread, width, droop):
    for s in (-1, 1):
        it.group('flap', (s * .06, .08, -.15), s)
        for i in range(count):
            a = math.radians(spread[0] - i * (spread[0] - spread[1]) / (count - 1))
            length = reach - i * droop
            d = (s * math.cos(a), math.sin(a), 0)
            it.S((d[0] * length * .5, d[1] * length * .5, -i * .004), (length, width, .022), colours[i % len(colours)], mat=mat,
                 rot=(0, 0, math.degrees(math.atan2(d[1], d[0]))))
        it.S((s * .09, .07, .006), (.2, .12, .05), colours[0], mat=mat, rot=(0, 0, s * 30))
        it.end()


w = back(1, 900, 'Golden Wings')
for s in (-1, 1):    # sharp, mechanical blades (the owner's angel wings are feathered)
    w.group('flap', (s * .06, .08, -.15), s)
    for i, (a, length) in enumerate(((48, .5), (26, .46), (4, .4), (-18, .33))):
        d = (s * math.cos(math.radians(a)), math.sin(math.radians(a)), 0)
        rot = (0, 0, math.degrees(math.atan2(d[1], d[0])))
        w.C((d[0] * length * .42, d[1] * length * .42, -i * .005), (length * .84, .06, .016), GOLD, mat='g', rot=rot)
        w.C((d[0] * length * .84, d[1] * length * .84, -i * .005), (.044, .044, .016), PALE, mat='g', rot=(0, 0, rot[2] + 45))
        w.C((d[0] * length * .4, d[1] * length * .4, -i * .005 + .011), (length * .6, .012, .006), 'fff1a8', mat='e', rot=rot)
    w.S((0, 0, .01), (.11, .11, .06), PALE, mat='g')
    w.end()

def batwing(it, bone, skin):
    for s in (-1, 1):
        it.group('flap', (s * .06, .09, -.15), s)
        elbow = (s * .2, .18, -.01)
        tips = [(s * .46, .25, -.02), (s * .42, .05, -.02), (s * .3, -.09, -.02), (s * .12, -.14, -.01)]
        it.chain([(0, 0, 0), elbow, tips[0]], [.038, .028], bone)
        for t in tips[1:]:
            it.rod(elbow, t, .018, bone)
        for a, b in zip(tips, tips[1:]):
            for k in (.2, .4, .6, .8):
                end = tuple(a[i] + (b[i] - a[i]) * k for i in range(3))
                it.rod(elbow, (end[0] * .96, end[1] + .012, end[2] - .006), .05, skin, ends=False)
        for k in (.3, .65):
            p = tuple(elbow[i] * k for i in range(3))
            it.rod((p[0], p[1] - .02, -.012), tips[3], .05, skin, ends=False)
        it.K((elbow[0], elbow[1] + .045, 0), (.03, .03, .03), 'efe6d0')
        it.end()

w = back(2, 600, 'Demon Wings')
batwing(w, '2a0a10', '8c1626')

w = back(3, 600, 'Angel Wings')
feathers(w, ('ffffff', 'e6eefc'), 'm', 8, .46, (62, -43), .09, .03)

j = back(4, 700, 'Jetpack')
for s in (-1, 1):
    j.Y((s * .082, .0, -.21), (.12, .14, .12), 'b8c0c8')
    j.D((s * .082, .14, -.21), (.12, .12, .12), 'd4202c')
    j.K((s * .082, -.165, -.21), (.11, .035, .11), '4a5058')
    j.group('flicker', (s * .082, -.19, -.21))
    j.K((0, -.075, 0), (.085, .075, .085), 'ff7a1f', mat='e', rot=(180, 0, 0))
    j.K((0, -.045, 0), (.048, .045, .048), 'ffe873', mat='e', rot=(180, 0, 0))
    j.S((0, -.07, 0), (.17, .22, .17), 'ff7a1f', mat='a')
    j.end()
    j.rod((s * .09, .16, -.13), (s * .1, .15, .11), .025, '2b2b33')
    j.rod((s * .1, .15, .11), (s * .09, -.05, .13), .025, '2b2b33')
j.C((0, .02, -.17), (.09, .16, .06), '4a5058')
j.S((0, .06, -.205), (.035, .035, .02), '35f7ff', mat='e')

r = back(5, 650, 'Rocket Backpack')
r.Y((0, .02, -.245), (.19, .17, .19), 'f2f2f2')
r.K((0, .29, -.245), (.19, .1, .19), 'd4202c')
r.T((0, .12, -.245), (.195, .5, .195), 'd4202c')
r.Y((0, .05, -.34), (.085, .006, .085), '2aa8ff', rot=(90, 0, 0))
r.T((0, .05, -.342), (.095, .9, .095), '8c9488', rot=(90, 0, 0))
for a in (90, 180, 270):
    s, c = math.sin(math.radians(a)), math.cos(math.radians(a))
    r.C((s * .12, -.13, -.245 + c * .12), (.022, .15, .09), 'd4202c', rot=(0, a, 0))
r.K((0, -.175, -.245), (.11, .03, .11), '4a5058')
r.group('flicker', (0, -.2, -.245))
r.K((0, -.09, 0), (.11, .09, .11), 'ff5a12', mat='e', rot=(180, 0, 0))
r.K((0, -.055, 0), (.065, .055, .065), 'ffe873', mat='e', rot=(180, 0, 0))
r.end()
for s in (-1, 1):
    r.rod((s * .09, .15, -.15), (s * .1, .15, .11), .022, '2b2b33')
    r.rod((s * .1, .15, .11), (s * .09, -.05, .13), .022, '2b2b33')

b = back(6, 300, 'Banana Backpack')
banana(b, (0, .02, -.2), .44, .15, tilt=72, colour='ffd93b')
for s in (-1, 1):
    b.S((s * .055, .15, .015 - .2), (.09, .17, .04), 'ffe873', rot=(12, 0, -s * 40))
    b.rod((s * .08, .12, -.17), (s * .1, .15, .11), .022, '7a5a16')
    b.rod((s * .1, .15, .11), (s * .09, -.06, .13), .022, '7a5a16')

m = back(7, 500, 'Mini Monkey Backpack')
fur, skin = 'a5673a', 'f2c59a'
m.C((0, -.04, -.19), (.2, .2, .1), '3567d6')
m.C((0, -.08, -.245), (.14, .08, .02), '2a52a8')
m.S((0, .17, -.19), (.17, .16, .14), fur)
m.S((0, .155, -.245), (.12, .11, .06), skin)
for s in (-1, 1):
    m.S((s * .093, .185, -.19), (.065, .065, .03), fur)
    m.S((s * .096, .185, -.198), (.038, .038, .018), skin)
    m.S((s * .03, .18, -.276), (.026,) * 3, 'ffffff')
    m.S((s * .03, .18, -.289), (.014,) * 3, '111111')
    m.S((s * .075, .075, -.14), (.055,) * 3, fur)
    m.rod((s * .09, .05, -.16), (s * .1, .15, .11), .022, '2b2b33')
m.rod((-.022, .135, -.275), (.022, .135, -.275), .008, '5a2f1a')
# the backpack monkey looks back over your shoulder

w = back(8, 550, 'Butterfly Wings')
for s in (-1, 1):
    w.group('flap', (s * .03, .06, -.16), s)
    for at, size, angle, c in (((.2, .12), (.34, .22), 30, 'ff8a1f'), ((.16, -.1), (.25, .18), -35, '8a3df0')):
        w.S((s * at[0], at[1], 0), (size[0], size[1], .018), '1d1a22', rot=(0, 0, s * angle))
        w.S((s * at[0], at[1], 0), (size[0] * .84, size[1] * .8, .026), c, rot=(0, 0, s * angle))
        w.S((s * at[0] * 1.3, at[1] * 1.3, 0), (size[0] * .26, size[1] * .32, .034), 'ffe873')
        w.S((s * at[0] * .7, at[1] * .7, 0), (size[0] * .2, size[1] * .24, .034), '35d0ff')
    w.end()

t = back(9, 280, 'Monkey Tail')    # a long fancy tail with stripes and a tuft
pts = []
for i in range(19):
    a = i / 18 * math.pi * 1.7
    pts.append((.1 + .2 * math.sin(a) + i * .006, -.19 - .16 * math.sin(a * .9) + i * .024, -.1 - .15 * (1 - math.cos(a)) * .7))
for i in range(18):
    t.rod(pts[i], pts[i + 1], .062 - i * .0016, 'ffd93b' if i % 4 < 2 else '7a4a2a')
for k in range(5):
    t.S((pts[-1][0] + (k - 2) * .022, pts[-1][1] + .02 - abs(k - 2) * .012, pts[-1][2]), (.05, .085, .05), 'fff1a8', rot=(0, 0, -(k - 2) * 28))

# ---------------- hands ----------------
def hands(index, price, name, anchor='hands'): return Item(HANDS, index, price, name, anchor)

s_ = hands(1, 800, 'Glowing Sword', 'handR')   # a toy blade: it never hits anything
s_.rod((0, -.07, -.01), (0, .03, .015), .035, '4a2c12')
s_.S((0, -.08, -.013), (.052,) * 3, GOLD, mat='g')
s_.C((0, .045, .019), (.17, .026, .045), GOLD, mat='g', rot=(14, 0, 0))
s_.C((0, .25, .07), (.046, .38, .012), 'b8ffff', mat='e', rot=(14, 0, 0))
s_.K((0, .465, .124), (.046, .032, .012), 'b8ffff', mat='e', rot=(14, 0, 0))
s_.S((0, .26, .072), (.16, .52, .09), '35d8ff', mat='a', rot=(14, 0, 0))

g = hands(2, 650, 'Golden Gloves')
g.S((0, -.002, -.005), (.145, .088, .15), GOLD, mat='g')
g.Y((0, 0, -.082), (.11, .028, .11), PALE, mat='g', rot=(90, 0, 0))
for k in (-1, 0, 1):
    g.chain([(k * .036, 0, .035), (k * .044, .004, .08), (k * .048, -.02, .112)], [.05, .044], GOLD, mat='g')
g.chain([(-.04, -.01, -.02), (-.082, -.015, .012), (-.085, -.03, .048)], [.055, .048], GOLD, mat='g')
g.S((0, .043, 0), (.035, .016, .035), 'e0243a')

g = hands(3, 350, 'Boxing Gloves')
g.S((0, -.005, .045), (.19, .15, .2), 'd4202c')
g.S((-.085, -.02, .025), (.07, .075, .12), 'b81a26', rot=(0, -20, 0))
g.Y((0, 0, -.07), (.12, .032, .12), 'f4f4f4', rot=(90, 0, 0))
g.T((0, 0, -.07), (.127, .7, .127), 'd4202c', rot=(90, 0, 0))
g.S((.03, .055, .09), (.04, .025, .07), 'ff6a72')

# ---------------- auras ----------------
def aura(index, price, name): return Item(AURA, index, price, name, 'torso')

def sparkle(it, at, size, colour):
    it.S(at, (size, size * .17, size * .17), colour, mat='e')
    it.S(at, (size * .17, size, size * .17), colour, mat='e')

a = aura(1, 700, 'Lightning Aura')
a.S((0, .04, 0), (.85, 1.05, .72), '35a8ff', mat='a')
a.lines.append('l')
def bolt(pts):
    for i in range(len(pts) - 1):
        a.rod(pts[i], pts[i + 1], .02 - i * .003, 'd8f6ff', mat='e')
for s in (-1, 1):
    bolt([(s * .24, .32, .02), (s * .34, .22, .02), (s * .27, .17, .03), (s * .4, .04, .03)])
    bolt([(s * .2, -.12, .08), (s * .32, -.18, .08), (s * .25, -.24, .07), (s * .34, -.36, .06)])

a = aura(2, 900, 'Rainbow Aura')
rainbow = ['ff3040', 'ff8a1f', 'ffe23b', '3fd65a', '2aa8ff', '8a5cff']
for i, c in enumerate(rainbow):    # stacked rings of light, red at the top
    y = .36 - i * .125
    width = (.62, .8, .9, .92, .82, .64)[i]
    a.T((0, y, 0), (width, .55, width * .85), c, mat='e')
    a.T((0, y, 0), (width, 2.6, width * .85), c, mat='a')

a = aura(3, 800, 'Fire Aura')
a.S((0, .03, 0), (.85, 1.0, .72), 'ff5a12', mat='a')
for i, (ang, at) in enumerate(ring(14, .3, 0)):
    y = -.3 + (i * 5 % 7) * .045
    a.group('flicker', (at[0], y, at[2] * .8))
    tall = .085 + (i % 3) * .03
    a.K((0, tall, 0), (.085, tall, .06), 'ff4a12' if i % 2 else 'ff8a1f', mat='e', rot=(0, ang, 0))
    a.K((0, tall * .65, 0), (.042, tall * .65, .075), 'ffd23b', mat='e', rot=(0, ang, 0))
    a.end()

a = aura(4, 800, 'Ice Aura')
a.S((0, .03, 0), (.85, 1.05, .72), '7fd4ff', mat='a')
a.group('spin', (0, 0, 0))
for i, (ang, at) in enumerate(ring(10, .4, 0)):
    y = -.24 + (i * 3 % 10) * .065
    for flip in (0, 180):
        a.K((at[0], y + (.04 if flip == 0 else -.04), at[2]), (.05, .04, .05), 'c8f1ff', mat='d', rot=(flip, 0, 0))
    x = math.sin(math.radians(ang + 18)) * .34
    z = math.cos(math.radians(ang + 18)) * .34
    sparkle(a, (x, -y * .8, z), .06, 'ffffff')
a.end()

a = aura(5, 1000, 'Galaxy Aura')
a.S((0, .04, 0), (.95, 1.15, .8), '7a3df0', mat='a')
a.group('spin', (0, .02, 0))
for tilt in (-1, 1):
    for i, (ang, at) in enumerate(ring(22, .42, 0)):
        y = tilt * .16 * math.sin(math.radians(ang))
        a.S((at[0], y, at[2]), (.02 + (i % 5 == 0) * .028,) * 3, ('b79bff', '7fe7ff', 'ff8af0', 'ffffff')[i % 4], mat='e')
for i, (c, rg) in enumerate((('ff8a3b', False), ('35d0c0', True), ('b06cff', False))):
    at = (math.sin(i * 2.1 + 1) * .44, .26 - i * .22, math.cos(i * 2.1 + 1) * .44)
    a.S(at, (.085,) * 3, c, mat='e')
    if rg:
        a.T(at, (.15, .35, .15), 'ffffff', mat='e', rot=(22, 0, 16))
a.end()
for i in range(9):
    sparkle(a, (math.sin(i * 2.4) * .34, -.3 + i * .085, math.cos(i * 2.4) * .2 + .08), .05, 'ffffff')

# ---------------- suits ----------------
def suit(index, price, name): return Item(SUIT, index, price, name, 'torso')

u = suit(1, 1500, 'Golden Banana Suit')
u.lines.append('r gold')
u.S((0, -.02, .055), (.31, .41, .21), 'ffd93b')
for s in (-1, 0, 1):    # peel flaps folding down from the collar
    u.S((s * .105, .125, .15 - abs(s) * .03), (.085, .17, .025), 'fff1a8', rot=(-14, s * 30, -s * 28))
    u.S((s * .105, .06, .165 - abs(s) * .035), (.03, .03, .02), '7a5a16')
u.T((0, .165, 0), (.3, 1.0, .25), 'ffd93b')
u.rod((0, -.205, .09), (0, -.265, .1), .032, '7a5a16')
for i in range(3):
    u.S((0, -.035 - i * .055, .162 - i * .006), (.022,) * 3, '7a5a16')

u = suit(2, 2000, 'Diamond Body')
u.lines.append('r diamond')
for x, y, z, sz in ((-.2, .14, .1, .07), (.21, -.03, .12, .055), (.08, -.21, .13, .045), (-.1, -.05, .16, .035)):
    sparkle(u, (x, y, z), sz, 'ffffff')

u = suit(3, 1000, 'Invisible Cloak')   # looks see-through; you can still be seen and tagged
u.lines.append('r ghost')
u.S((0, .15, 0), (.4, .11, .32), '9fc8ff', mat='t')
u.K((0, -.09, -.06), (.52, .27, .36), '9fc8ff', mat='t')
u.T((0, -.355, -.06), (.52, .3, .36), 'd8ecff', mat='e')
u.T((0, .165, 0), (.36, .7, .29), 'd8ecff', mat='e')
u.S((0, .15, .15), (.045, .045, .025), GOLD, mat='g')
for x, y, z in ((-.19, -.1, .1), (.2, -.22, .09), (.14, .04, .14), (-.1, -.3, .14)):
    sparkle(u, (x, y, z), .05, 'ffffff')

u = suit(4, 1200, 'Business Suit')
u.lines.append('r suit')    # navy sleeves and jacket; head, hands and tail stay as they are
NAVY, DARK_NAVY, TIE = '1f2a44', '141b2e', 'd4202c'
u.K((0, .06, .152), (.13, .085, .022), 'ffffff', rot=(180, 0, 0))                      # shirt front
for s in (-1, 1):
    u.rod((s * .072, .146, .146), (s * .004, -.028, .163), .026, DARK_NAVY)            # lapel
    u.C((s * .036, .148, .152), (.055, .026, .012), 'ffffff', rot=(0, s * 14, -s * 28))  # collar
u.C((0, .128, .17), (.032, .028, .018), 'b0141f', rot=(0, 0, 45))                     # knot
u.K((0, .068, .17), (.046, .052, .012), TIE)                                          # tie widens downwards
u.K((0, .001, .17), (.046, .015, .012), TIE, rot=(180, 0, 0))                         # and ends in a point
for y, z in ((-.066, .152), (-.116, .14)):
    u.S((0, y, z), (.022, .022, .012), GOLD, mat='g')
u.C((-.098, .07, .132), (.036, .02, .012), 'ffffff', rot=(0, -38, 0))                 # pocket square

# ---------------- floating friends ----------------
def pet(index, price, name): return Item(PET, index, price, name, 'torso')

f = pet(1, 300, 'Floating Banana')
f.group('bob', (-.42, .36, 0))
banana(f, (0, 0, 0), .24, .085, tilt=32)
for s in (-1, 1):
    f.S((s * .028, .0, .044), (.028,) * 3, 'ffffff')
    f.S((s * .028, .0, .056), (.014,) * 3, '111111')
f.rod((-.022, -.033, .048), (.022, -.028, .048), .008, '6b4a12')
sparkle(f, (.13, .1, 0), .055, 'fff7c2')
f.end()

f = pet(2, 750, 'Mini UFO')
f.group('bob', (-.42, .42, 0))
f.S((0, 0, 0), (.28, .08, .28), 'b8c0c8')
f.T((0, 0, 0), (.285, .6, .285), '6a737d')
f.D((0, .02, 0), (.14, .15, .14), '7fe7ff', mat='t')
f.S((0, .045, 0), (.065, .075, .065), '6fe04a')
for s in (-1, 1):
    f.S((s * .014, .055, .032), (.017, .022, .01), '111111')
for ang, at in ring(8, .115, -.02):
    f.S(at, (.028,) * 3, 'ffe873' if int(ang / 45) % 2 else 'ff5fa2', mat='e')
f.K((0, -.15, 0), (.2, .12, .2), '8dffb0', mat='t')
f.end()

f = pet(3, 1100, 'Dragon Companion')
f.group('bob', (-.43, .34, -.02))
G1, G2 = '2fae6b', 'ffd47a'
f.S((0, 0, 0), (.13, .15, .12), G1)
f.S((0, -.012, .035), (.09, .11, .07), G2)
f.S((0, .115, .02), (.12, .11, .11), G1)
f.S((0, .095, .075), (.085, .06, .07), G1)
for s in (-1, 1):
    f.S((s * .03, .135, .068), (.03,) * 3, 'ffffff')
    f.S((s * .03, .135, .083), (.016,) * 3, '111111')
    f.S((s * .018, .105, .11), (.011,) * 3, '14532d')
    f.K((s * .038, .19, 0), (.028, .03, .028), 'fff1c2', rot=(-20, 0, -s * 18))
    f.S((s * .045, -.075, .03), (.045, .035, .065), G1)
    f.S((s * .06, .0, .055), (.028, .06, .028), G1, rot=(-35, 0, s * 25))
f.chain([(0, -.05, -.05), (.03, -.11, -.09), (.09, -.12, -.09), (.13, -.08, -.08)], [.05, .035, .022], G1)
f.K((.145, -.055, -.075), (.045, .03, .02), 'ff8a1f', rot=(0, 0, -35))
f.end()
for s in (-1, 1):
    f.group('flap', (-.43 + s * .05, .37, -.07), s)
    f.rod((0, 0, 0), (s * .15, .1, 0), .018, G1)
    for k in range(5):
        f.rod((0, -.005, 0), (s * (.15 - k * .018), .09 - k * .032, -.004), .034, 'ff8a1f', ends=False)
    f.end()

# A capybara plush in a Santa hat and a spotty red bow, copied from a real one.
f = pet(4, 500, 'Capybara Plush')
FUR, SNOUT, PAW, RED_, DARK = 'a8622c', '87491f', '7a3f1b', 'd4202c', '2a1208'
f.group('capy', (-.43, .2, .02))                  # hops and breathes
f.S((0, .07, 0), (.155, .15, .135), FUR)
f.S((0, .06, .03), (.105, .11, .085), 'b9763d')
for s in (-1, 1):
    f.S((s * .07, .082, .04), (.045, .058, .045), PAW, rot=(0, 0, s * 25))
    f.S((s * .045, .006, .045), (.052, .032, .062), PAW)
# the spotty bow
for s in (-1, 1):
    f.S((s * .04, .11, .075), (.075, .048, .022), RED_, rot=(0, 0, s * 16))
    for x, y in ((.028, .112), (.056, .126), (.058, .104)):
        f.S((s * x, y, .087), (.009, .009, .005), 'ffffff')
f.S((0, .11, .082), (.024, .026, .022), 'b0141f')
f.group('capyhead', (0, .135, .01))               # tilts from side to side
f.S((0, .055, 0), (.155, .132, .132), FUR)
f.S((0, .036, .05), (.112, .094, .098), SNOUT)
for s in (-1, 1):
    f.S((s * .022, .061, .094), (.013, .009, .008), DARK)
    f.S((s * .058, .038, .055), (.032, .022, .014), 'ff7d8c')            # rosy cheeks
    f.rod((0, .018, .098), (s * .016, .011, .095), .005, DARK, ends=False)
f.rod((0, .05, .1), (0, .018, .099), .005, DARK, ends=False)
f.group('shut', (0, 0, 0))                        # happy closed eyes, like the real plush
for s in (-1, 1):
    f.rod((s * .027, .08, .062), (s * .042, .09, .062), .006, DARK)
    f.rod((s * .042, .09, .062), (s * .057, .08, .056), .006, DARK)
f.end()
f.group('peek', (0, 0, 0))                        # now and then: big shiny eyes
for s in (-1, 1):
    f.S((s * .042, .084, .057), (.033, .035, .022), '180a04')
    f.S((s * .037, .092, .069), (.011, .011, .006), 'ffffff', mat='e')
    f.S((s * .047, .077, .068), (.006, .006, .004), 'ffffff', mat='e')
f.end()
for s in (-1, 1):
    f.group('ear', (s * .064, .105, -.008), s)
    f.S((0, .008, 0), (.038, .044, .024), FUR)
    f.S((0, .008, .01), (.02, .025, .01), PAW)
    f.end()
# Santa hat, flopping over to one side
f.T((0, .118, -.012), (.1, .7, .095), 'ffffff')
f.K((0, .148, -.012), (.098, .032, .093), RED_)
f.chain([(0, .172, -.014), (.04, .188, -.016), (.082, .163, -.016)], [.042, .028], RED_)
f.S((.096, .145, -.016), (.042,) * 3, 'ffffff')
f.end()
for s, phase in ((1, 0), (-1, 1)):                # little hearts float up
    f.group('heart', (s * .1, .25, .03), phase)
    for d in (-1, 1):
        f.S((d * .009, .006, 0), (.024, .023, .014), 'ff5c8a', mat='e')
    f.C((0, -.006, 0), (.022, .022, .012), 'ff5c8a', mat='e', rot=(0, 0, 45))
    f.end()
f.end()

# ---------------- owner gifts: not sold, only the owner can hand them out ----------------
GIFT = 8
def gift(index, name, anchor): return Item(GIFT, index, 0, name, anchor)

# A long sword worn across the back, with wind swirling round the blade.
sw = gift(1, 'Wind Sword', 'torso')
tilt = 38
ax = (-math.sin(math.radians(tilt)), math.cos(math.radians(tilt)), 0)
def along(d, z=-.2): return (ax[0] * d, ax[1] * d, z)
sw.rod(along(-.42), along(-.25), .042, '4a2c12')
sw.S(along(-.45), (.06,) * 3, GOLD, mat='g')
sw.C(along(-.24), (.19, .034, .05), GOLD, mat='g', rot=(0, 0, tilt))
sw.C(along(.17), (.062, .78, .016), 'e8f4ff', mat='d', rot=(0, 0, tilt))
sw.C(along(.17, -.211), (.014, .72, .004), '7fd4ff', mat='e', rot=(0, 0, tilt))
sw.K(along(.61), (.062, .05, .016), 'e8f4ff', mat='d', rot=(0, 0, tilt))
sw.group('wind', (0, 0, -.2), tilt)    # children are in the space of the upright group
for n in range(4):
    start, height, radius = n * 95, -.14 + n * .2, .12 + (n % 2) * .04
    def at(i):
        a = math.radians(start + i * 22)
        x, y, z = math.sin(a) * radius, height + i * .012, math.cos(a) * radius
        c, s = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
        return (x * c - y * s, x * s + y * c, z)
    for i in range(9):
        sw.rod(at(i), at(i + 1), .004 + .013 * math.sin(math.pi * (i + .5) / 9), 'dffaff', mat='e', ends=False)
sw.S((0, 0, 0), (.34, 1.05, .28), 'bfefff', mat='a', rot=(0, 0, tilt))
sw.end()

# A green beanie that says APE.
be = gift(2, 'Ape Beanie', 'head')
be.D((0, .125, -.005), (.34, .3, .31), '2f9e44')
be.Y((0, .142, -.005), (.355, .037, .325), '237a34')
be.S((0, .283, -.005), (.075,) * 3, '237a34')
LETTERS = {'A': ['010', '101', '111', '101', '101'], 'P': ['110', '101', '110', '100', '100'], 'E': ['111', '100', '110', '100', '111']}
for li, ch in enumerate('APE'):
    for row, bits in enumerate(LETTERS[ch]):
        for col, bit in enumerate(bits):
            if bit == '1':
                x = -((li - 1) * .056 + (col - 1) * .0135)    # +x is on the viewer's left
                a = math.asin(x / .1775)
                be.C((x, .169 - row * .0135, -.005 + math.cos(a) * .1655), (.0137, .0137, .008), 'ffffff', mat='e', rot=(0, math.degrees(a), 0))

# An orange and white cat sitting on the left shoulder.
ct = gift(3, 'Shoulder Cat', 'torso')
ORANGE, WHITE = 'f28a2e', 'fff6ea'
ct.group('bob', (-.235, .17, .01))
ct.S((0, .04, -.005), (.13, .14, .12), ORANGE)
ct.S((0, .028, .035), (.08, .1, .06), WHITE)
ct.S((0, .15, .012), (.13, .115, .11), ORANGE)
ct.S((0, .128, .055), (.07, .045, .042), WHITE)
ct.S((0, .185, .058), (.022, .05, .018), WHITE)
ct.S((0, .14, .079), (.016, .011, .01), 'ff7f9f')
for s in (-1, 1):
    ct.K((s * .045, .215, .008), (.052, .03, .032), ORANGE, rot=(0, 0, -s * 18))
    ct.K((s * .045, .21, .019), (.028, .02, .016), 'ff9fb5', rot=(0, 0, -s * 18))
    ct.S((s * .03, .162, .062), (.032, .034, .018), '8be04a')
    ct.S((s * .03, .162, .071), (.011, .026, .006), '111111')
    for k in (-1, 0, 1):
        ct.rod((s * .022, .128 + k * .006, .074), (s * .09, .128 + k * .022, .062), .003, 'ffffff', ends=False)
    ct.S((s * .033, -.022, .05), (.042, .032, .055), WHITE)
    ct.S((s * .045, .085, -.045), (.03, .05, .02), 'd96f16', rot=(0, 0, s * 30))
tail = [(0, -.005, -.055), (-.055, -.015, -.07), (-.1, .02, -.05), (-.11, .09, -.035), (-.085, .14, -.03)]
ct.chain(tail, [.034, .032, .03, .028], ORANGE)
ct.S(tail[-1], (.036,) * 3, WHITE)
ct.end()

# A gummy bear stuck on the left arm, just behind the wrist. Bring it to your mouth to eat it.
gm = gift(4, 'Gummy Bear', 'handL')
RED, LIGHT = 'e8243c', 'ff6a7a'
gm.group('gummy', (0, .075, -.11))
gm.S((0, -.005, 0), (.062, .072, .042), RED)
gm.S((0, .048, 0), (.055, .048, .042), RED)
gm.S((0, .04, .02), (.024, .018, .012), LIGHT)
for s in (-1, 1):
    gm.S((s * .02, .072, 0), (.022,) * 3, RED)
    gm.S((s * .011, .056, .02), (.008,) * 3, '3a0610')
    gm.S((s * .037, .006, .004), (.026, .036, .026), RED, rot=(0, 0, s * 40))
    gm.S((s * .024, -.038, .006), (.03, .034, .03), RED)
gm.S((-.012, .012, .02), (.01, .022, .005), 'ffc2c8', mat='e')
gm.end()

# ---------------- write the C# ----------------
CATS = {HATS: 'Hat', FACE: 'Glasses', BACK: 'Back', AURA: 'Aura', HANDS: 'Hands', SUIT: 'Suit', PET: 'Pet'}

def data():
    out = []
    for it in sorted(ITEMS, key=lambda i: (i.cat, i.index)):
        out.append(f'i {it.cat} {it.index} {it.price} {it.name}')
        out += it.lines
    return '\n'.join(out)

if __name__ == '__main__':
    assert len({(i.cat, i.index) for i in ITEMS}) == len(ITEMS)
    path = os.path.join(os.path.dirname(__file__), '..', 'unity', 'Assets', 'MonkeyGame', 'Scripts', 'Player', 'CosmeticData.cs')
    open(path, 'w').write('// Made by tools/make_cosmetics.py. Change the designs there, not here.\nnamespace Branchbound\n{\n'
        '    public static class CosmeticData\n    {\n        public const string Text = @"\n' + data() + '\n";\n    }\n}\n')
    print(len(ITEMS), 'items,', sum(len(i.lines) for i in ITEMS), 'lines')
