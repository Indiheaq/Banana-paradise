#!/usr/bin/env python3
"""Draws each cosmetic on the monkey (an approximation of the in-game look) into preview sheets."""
import sys, math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_cosmetics as mc

def hx(s): return np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)]) / 255
def rot(r):
    x, y, z = (math.radians(v) for v in r)
    Rx = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    Ry = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Rz = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return Ry @ Rx @ Rz    # the order Unity uses

def lathe(profile, n):
    V, F = [], []
    for h, r in profile:
        for j in range(n):
            a = 2 * math.pi * j / n
            V.append((math.cos(a) * r, h, math.sin(a) * r))
    for i in range(len(profile) - 1):
        for j in range(n):
            a, b = i * n + j, i * n + (j + 1) % n
            F += [[a, a + n, b], [b, a + n, b + n]]
    return np.array(V), np.array(F)

def cube():
    V, F = [], []
    for axis in range(3):
        for s in (-.5, .5):
            u, v = (axis + 1) % 3, (axis + 2) % 3
            base = len(V)
            for a, b in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)):
                p = [0, 0, 0]; p[axis] = s; p[u] = a; p[v] = b; V.append(p)
            F += [[base, base + 1, base + 2], [base, base + 2, base + 3]]
    return np.array(V, float), np.array(F)

def arc(a0, a1, n): return [math.radians(a0 + (a1 - a0) * i / n) for i in range(n + 1)]
MESH = {
    'S': lathe([(.5 * math.sin(t), .5 * math.cos(t)) for t in arc(-90, 90, 12)], 18),
    'D': lathe([(.5 * math.sin(t), .5 * math.cos(t)) for t in arc(0, 90, 7)], 24),
    'Y': lathe([(-1, 0), (-1, .5), (-1, .5), (1, .5), (1, .5), (1, 0)], 24),
    'K': lathe([(-1, 0), (-1, .5), (-1, .5), (1, .001)], 20),
    'T': lathe([(.05 * math.sin(t), .5 + .05 * math.cos(t)) for t in arc(0, 360, 8)], 40),
    'C': cube(),
}

# ---- the plain monkey, taken from the game's proportions ----
H = np.array([0, 1.2, 0]); TORSO = H + (0, -.35, -.05)
HANDS = [np.array([s * .36, .62, .2]) for s in (-1, 1)]
FUR, SKIN = '7a4a2a', 'f2c59a'

SLEEVES = set()
def base_monkey(hat):
    P = []     # (colour key, material, vertices, faces)
    def add(shape, o, p, s, c, r=(0, 0, 0), mat='m'):
        V, F = MESH[shape]
        P.append((c, mat, (V * np.array(s)) @ rot(r).T + np.add(o, p), F))
    def ball(o, p, s, c, r=(0, 0, 0)): add('S', o, p, s, c, r)
    def bone(a, b, w, c, mid=1.0, end=.8):
        a, b = np.array(a, float), np.array(b, float); d = b - a; L = np.linalg.norm(d); u = d / L
        V, F = lathe([(-1, .5), (-.4, mid * .5), (.4, (mid + end) * .25), (1, end * .5)], 16)
        v = np.cross((0, 1, 0), u); k = u[1]
        K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
        R = np.eye(3) + K + K @ K / (1 + k) if k > -.999 else np.diag([1, -1, -1])
        P.append((c, 'm', (V * np.array([w, L * .5, w])) @ R.T + (a + b) / 2, F))
    SLEEVES.clear()
    ball(H, (0, 0, 0), (.34, .32, .3), FUR); ball(H, (0, -.02, .1), (.26, .22, .12), SKIN); ball(H, (0, -.07, .15), (.18, .12, .1), SKIN)
    for s in (-1, 1):
        ball(H, (s * .18, .03, 0), (.13, .13, .05), FUR); ball(H, (s * .19, .03, .02), (.07, .07, .03), SKIN)
        ball(H, (s * .065, .035, .16), (.055,) * 3, 'fffffe'); ball(H, (s * .065, .035, .187), (.028,) * 3, '1d1a22')
        ball(H, (s * .058, .045, .2), (.009,) * 3, 'fffffe')
        ball(H, (s * .068, .092, .14), (.085, .024, .05), FUR, (0, 0, -s * 10))
        ball(H, (s * .022, -.045, .197), (.018, .012, .012), '1d1a22'); ball(H, (s * .11, -.04, .09), (.1, .1, .08), FUR)
        add('C', H, (s * .022, -.092, .197), (.048, .008, .008), '1d1a22', (0, 0, s * 18))
    if not hat:
        for k in (-1, 0, 1):
            ball(H, (k * .035, .17 - abs(k) * .012, .03), (.035, .09, .035), FUR, (15, 0, -k * 28))
    prof = [(-.262, 0), (-.235, .09), (-.16, .132), (-.05, .145), (.06, .185), (.11, .187), (.15, .173), (.185, .135), (.215, 0)]
    V, F = lathe(prof, 28); SLEEVES.add(len(P)); P.append((FUR, 'm', V * np.array([1, 1, .78]) + TORSO, F))
    ball(TORSO, (0, -.02, .08), (.25, .3, .14), SKIN)
    bone(TORSO + (0, .14, 0), H + (0, -.07, -.02), .14, FUR, .95, .9)
    prev = np.array([0, -.18, -.07])
    for i in range(1, 13):
        a = i * .38; r = .17 - i * .006
        nxt = np.array([0, -.2 - math.sin(a) * r * .6 + i * .012, -.07 - (1 - math.cos(a)) * r]); w = .065 - i * .0035
        bone(TORSO + prev, TORSO + nxt, w, FUR, 1, .9); ball(TORSO, nxt, (w * .92,) * 3, FUR); prev = nxt
    for i, s in enumerate((-1, 1)):
        hand = HANDS[i]; sh = TORSO + (s * .165, .09, 0); wr = hand - (0, 0, .055)
        to = wr - sh; half = np.linalg.norm(to) / 2; bn = max(.36, half)
        u = to / np.linalg.norm(to); pole = np.array([s, -.6, -.4]); pole = pole - u * np.dot(pole, u); pole /= np.linalg.norm(pole)
        el = sh + to * .5 + pole * math.sqrt(max(0, bn * bn - half * half))
        SLEEVES.update(range(len(P), len(P) + 5))    # the two arm bones and three joint balls
        bone(sh, el, .125, FUR, 1.08, .72); bone(el, wr, .095, FUR, 1.15, .62)
        ball(sh, (0, 0, 0), (.145,) * 3, FUR); ball(el, (0, 0, 0), (.09,) * 3, FUR); ball(wr, (0, 0, 0), (.075,) * 3, FUR)
        ball(hand, (0, 0, -.01), (.12, .065, .13), FUR); ball(hand, (0, -.018, -.005), (.1, .045, .11), SKIN)
        for k in (-1, 0, 1):
            a = np.array([k * .036, 0, .035]); b = a + (k * .008, .004, .045); c = b + (k * .004, -.022, .03)
            bone(hand + a, hand + b, .036, FUR); bone(hand + b, hand + c, .031, SKIN)
            ball(hand, b, (.036,) * 3, FUR); ball(hand, c, (.027,) * 3, SKIN)
        a = np.array([-s * .04, -.01, -.02]); b = np.array([-s * .08, -.015, .01])
        bone(hand + a, hand + b, .042, FUR); bone(hand + b, hand + (-s * .082, -.028, .045), .036, SKIN)
    return P

def forearm_pose():
    """Where GummyBear.Follow puts the bear: (rotation, position) for the left arm."""
    hand = HANDS[0]; sh = TORSO + (-.165, .09, 0); wr = hand - (0, 0, .055)
    to = wr - sh; half = np.linalg.norm(to) / 2; bn = max(.36, half)
    u = to / np.linalg.norm(to); pole = np.array([-1, -.6, -.4]); pole = pole - u * np.dot(pole, u); pole /= np.linalg.norm(pole)
    el = sh + to * .5 + pole * math.sqrt(max(0, bn * bn - half * half))
    along = (wr - el) / np.linalg.norm(wr - el)
    sky = np.array([0, 1., 0]) - along * along[1]; sky /= np.linalg.norm(sky)
    R = np.column_stack((np.cross(along, sky), along, sky))    # local x, y (head), z (face)
    return R, wr - along * .085 + sky * .062

def dress(item):
    P = base_monkey(item.cat == mc.HATS or item.name == 'Ape Beanie')
    hidden = False
    stack = []    # (position, anchor) of the groups we are inside
    for line in item.lines:
        t = line.split()
        if t[0] == 'g':
            here = np.array([float(v) for v in t[3:6]])
            stack.append((stack[-1][0] + here, stack[-1][1]) if stack else (here, t[2]))
            hidden = t[1] == 'peek'
        elif t[0] == 'e':
            stack.pop()
            hidden = False
        elif t[0] == 'r' and t[1] == 'suit':
            navy = '1f2a44'
            def jacket(i, c, V):
                c0 = V.mean(axis=0)
                if c == FUR and i in SLEEVES: return navy
                if c == SKIN and np.allclose(c0, TORSO + (0, -.02, .08), atol=.02): return navy
                return c
            P = [(jacket(i, c, V), m, V, F) for i, (c, m, V, F) in enumerate(P)]
        elif t[0] == 'r':
            kind = {'gold': 'g', 'diamond': 'd', 'ghost': 't'}[t[1]]
            new = {'gold': (GOLDFUR, 'ffd447'), 'diamond': ('bfefff', 'e6fbff'), 'ghost': ('8fb8ff', 'd0e2ff')}[t[1]]
            P = [(new[0] if c == FUR else new[1], kind, V, F) if c in (FUR, SKIN) else (c, m, V, F) for c, m, V, F in P]
        elif t[0] == 'p' and not hidden:
            shape, anchor = t[1], t[2]
            at = np.array([float(v) for v in t[3:6]]); size = np.array([float(v) for v in t[6:9]])
            colour, mat = t[9], t[10]; r = [float(v) for v in t[11:14]]
            if stack:
                anchor = stack[-1][1]; at = at + stack[-1][0]
            if stack and item.name == 'Gummy Bear':
                R, where = forearm_pose()
                V, F = MESH[shape]
                local = (V * size) @ rot(r).T + at - stack[0][0]
                P.append((colour, mat, local @ R.T + where, F))
                continue
            sides = [(1, HANDS[0])] if anchor == 'handL' else [(1, HANDS[1])] if anchor == 'handR' else [(-1, HANDS[0]), (1, HANDS[1])] if anchor == 'hands' else [(1, H if anchor == 'head' else TORSO)]
            for s, origin in sides:
                V, F = MESH[shape]
                v = (V * size) @ rot(r).T
                v = (v + at) * np.array([s, 1, 1]) + origin
                P.append((colour, mat, v, F))
    return P

GOLDFUR = 'ffb400'

def normals(v, F):
    fn = np.cross(v[F[:, 1]] - v[F[:, 0]], v[F[:, 2]] - v[F[:, 0]])
    n = np.zeros_like(v)
    for i in range(3):
        np.add.at(n, F[:, i], fn)
    return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]

def unit(a): a = np.array(a, float); return a / np.linalg.norm(a)
LIGHT = unit((-.4, .6, .7))

def shade(colour, mat, n):
    col = hx(colour)
    if mat == 'e':
        return np.broadcast_to(np.clip(col * 1.08, 0, 1), n.shape)
    if mat in 'gd' and mat != 't':
        r = 2 * n[:, 2:3] * n - np.array([0, 0, 1.]); y = r[:, 1]
        low = np.array([.55, .38, .2]) if mat == 'g' else np.array([.35, .55, .85])
        g = col * low + col * (1 - low) * np.clip(y * .9 + .65, 0, 1)[:, None]
        k = np.clip((y - .15) / .75, 0, 1); g = g + (1 - g) * (k * k * (3 - 2 * k) * .65)[:, None]
        gl = np.clip(r @ unit((.4, .6, .7)), 0, 1) ** 24 + np.clip(r @ unit((-.7, .3, -.5)), 0, 1) ** 32 * .7
        return np.clip(g * .9 + gl[:, None], 0, 1)
    return np.clip(col * (.55 + .5 * np.clip(n @ LIGHT, 0, 1))[:, None], 0, 1)

def render(parts, ctr, span, size, yaw=-16, ss=2, cache=None, fixed=0, pitch=.1):
    """With a cache, the first `fixed` solid parts are drawn once and reused for later frames."""
    W = size * ss
    grad = np.linspace(0, 1, W)[:, None, None]
    img = np.array([.20, .22, .36]) * (1 - grad) + np.array([.08, .08, .15]) * grad
    img = np.repeat(img, W, axis=1); zb = np.full((W, W), -1e9)
    R = rot((0, 0, 0)) @ np.array([[1, 0, 0], [0, math.cos(pitch), -math.sin(pitch)], [0, math.sin(pitch), math.cos(pitch)]]) @ rot((0, yaw, 0))
    k = W / span
    order = {'t': 1, 'a': 2}
    solid_fixed = [p for i, p in enumerate(parts) if i < fixed and p[1] not in order] if cache is not None else []
    rest = [p for i, p in enumerate(parts) if not (cache is not None and i < fixed and p[1] not in order)]
    todo = sorted(rest, key=lambda p: order.get(p[1], 0))
    if cache is not None:
        if 'img' in cache:
            img, zb = cache['img'].copy(), cache['zb'].copy()
        else:
            todo = solid_fixed + [None] + todo
    for part in todo:
        if part is None:
            cache['img'], cache['zb'] = img.copy(), zb.copy()
            continue
        colour, mat, V, F = part
        if not np.ptp(V, axis=0).any():    # hidden (scaled to nothing)
            continue
        v = (V * np.array([-1, 1, 1]) - np.array(ctr) * np.array([-1, 1, 1])) @ R.T
        X = v[:, 0] * k + W / 2; Y = W / 2 - v[:, 1] * k
        N = normals(v, F)
        layer_z = np.full((W, W), -1e9) if mat in 'ta' else zb
        layer_n = np.zeros((W, W, 3)) if mat in 'ta' else None
        for f in F:
            x = X[f]; y = Y[f]
            x0, x1 = max(int(x.min()), 0), min(int(x.max()) + 2, W); y0, y1 = max(int(y.min()), 0), min(int(y.max()) + 2, W)
            den = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
            if x1 <= x0 or y1 <= y0 or abs(den) < 1e-9:
                continue
            gx, gy = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
            a = ((y[1] - y[2]) * (gx - x[2]) + (x[2] - x[1]) * (gy - y[2])) / den
            b = ((y[2] - y[0]) * (gx - x[2]) + (x[0] - x[2]) * (gy - y[2])) / den
            c = 1 - a - b
            z = a * v[f[0], 2] + b * v[f[1], 2] + c * v[f[2], 2]
            sub = layer_z[y0:y1, x0:x1]
            hit = (a >= -1e-6) & (b >= -1e-6) & (c >= -1e-6) & (z > sub)
            if not hit.any():
                continue
            nn = a[hit][:, None] * N[f[0]] + b[hit][:, None] * N[f[1]] + c[hit][:, None] * N[f[2]]
            nn[nn[:, 2] < 0] *= -1
            nn /= np.maximum(np.linalg.norm(nn, axis=1), 1e-9)[:, None]
            sub[hit] = z[hit]
            if mat in 'ta':
                layer_n[y0:y1, x0:x1][hit] = nn
            else:
                img[y0:y1, x0:x1][hit] = shade(colour, mat, nn)
        if mat in 'ta':
            m = (layer_z > zb) & (layer_z > -1e8)
            facing = np.clip(layer_n[m][:, 2], 0, 1)
            col = hx(colour)
            if mat == 'a':
                t = np.clip(facing / .65, 0, 1)
                g = np.clip((1 - facing) ** 1.4 * t * t * (3 - 2 * t) * 1.8 * .6, 0, 1)[:, None]
                img[m] = np.clip(img[m] + col * g, 0, 1)
            else:
                alpha = (.2 + .5 * (1 - facing))[:, None]
                img[m] = img[m] * (1 - alpha) + col * alpha
    return Image.fromarray((img * 255).astype(np.uint8)).resize((size, size), Image.LANCZOS)

FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'

def view(item):
    """Camera (centre, width, turn) that shows the item well."""
    if item.cat == mc.HATS: return (0, 1.29, 0), .78, -20
    if item.cat == mc.FACE: return (0, 1.19, 0), .52, -18
    if item.cat == mc.BACK:
        if item.name in ('Jetpack', 'Rocket Backpack', 'Banana Backpack', 'Mini Monkey Backpack'): return (0, .96, -.1), 1.0, 148
        if item.name == 'Monkey Tail': return (.08, .93, -.1), 1.05, 135
        return (0, .98, -.1), 1.15, -12
    if item.cat == mc.HANDS:
        return ((.33, .76, .2), .72, -22) if item.name == 'Glowing Sword' else ((0, .68, .15), 1.0, -12)
    if item.cat == mc.GIFT:
        return {'Wind Sword': ((0, 1.02, -.15), 1.25, 150), 'Ape Beanie': ((0, 1.27, 0), .62, -14),
                'Shoulder Cat': ((-.11, 1.08, 0), .8, -12), 'Gummy Bear': ((-.32, .7, .12), .46, 25)}[item.name]
    if item.cat == mc.PET: return (-.19, 1.05, 0), 1.08, -10
    return (0, .94, 0), 1.2, -14

def panel(item, size=400):
    ctr, span, yaw = view(item)
    im = render(dress(item), ctr, span, size, yaw)
    d = ImageDraw.Draw(im)
    d.rectangle((0, size - 44, size, size), fill=(10, 10, 20))
    d.text((size / 2, size - 22), item.name, font=ImageFont.truetype(FONT, 24), fill=(255, 255, 255), anchor='mm')
    return im

SHEETS = [('Hats 1', lambda i: i.cat == mc.HATS, 0, 12), ('Hats 2', lambda i: i.cat == mc.HATS, 12, 21),
          ('Face and Hands', lambda i: i.cat in (mc.FACE, mc.HANDS), 0, 9), ('Back', lambda i: i.cat == mc.BACK, 0, 9),
          ('Auras Suits and Friends', lambda i: i.cat in (mc.AURA, mc.SUIT, mc.PET), 0, 11)]
# the order the list was asked for
ASKED = ['Banana Hat', 'Top Hat', 'Golden Crown', 'Cowboy Hat', 'Shark Hat', 'Demon Horns', 'Angel Halo', 'Banana Headphones',
         'Wizard Hat', 'Viking Helmet', 'Pirate Hat', 'Party Hat', 'Santa Hat', 'Frog Hat', 'Cat Ears', 'Duck Hat', 'Fire Crown',
         'Ice Crown', 'Galaxy Helmet', 'Diamond Crown']

def main(out, only=None):
    os.makedirs(out, exist_ok=True)
    for title, keep, a, b in SHEETS:
        if only and title not in only:
            continue
        items = [i for i in mc.ITEMS if keep(i)]
        items.sort(key=lambda i: (i.cat, ASKED.index(i.name) if i.name in ASKED else 100 + i.index))
        items = items[a:b]
        rows = (len(items) + 2) // 3
        sheet = Image.new('RGB', (1200, rows * 400), (10, 10, 20))
        for n, item in enumerate(items):
            sheet.paste(panel(item), ((n % 3) * 400, (n // 3) * 400))
        sheet.save(os.path.join(out, title + '.png'))
        print(title, len(items))

if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:])
