"""Tiny point-splat z-buffer renderer for previewing the rig."""
import math
import numpy as np
from PIL import Image, ImageDraw

COLORS = dict(
    pants=(0.93, 0.93, 0.93), shirt=(0.96, 0.96, 0.96), accent=(0.85, 0.15, 0.15),
    socks=(0.85, 0.15, 0.15), shoes=(0.12, 0.12, 0.12), skin=(1.0, 0.84, 0.70),
    cap=(0.85, 0.15, 0.15), eye=(0.05, 0.05, 0.05), bat=(0.86, 0.66, 0.40),
    glove=(0.55, 0.33, 0.15), ball=(1, 1, 1), belt=(0.15, 0.15, 0.18),
)


def fib_sphere(n):
    i = np.arange(n) + 0.5
    phi = np.arccos(1 - 2 * i / n)
    th = math.pi * (1 + 5 ** 0.5) * i
    return np.stack([np.cos(th) * np.sin(phi), np.cos(phi), np.sin(th) * np.sin(phi)], 1)


SPH = fib_sphere(2500)
SPH_BIG = fib_sphere(16000)


def sample(prim, dens=1.0):
    t = prim[0]
    if t in ('ellipsoid', 'hemi'):
        _, c, R, rad, col = prim
        u = SPH_BIG if max(rad) > 0.2 else SPH
        if t == 'hemi':
            u = u[u[:, 1] > -0.05]
        pts = (R @ (u * rad).T).T + c
        nrm = (R @ (u / rad).T).T
        return pts, nrm, col
    if t == 'sphere':
        _, c, r, col = prim
        return SPH[::2] * r + c, SPH[::2], col
    if t in ('cyl', 'bat'):
        if t == 'cyl':
            _, a, b, r, col = prim
            prof = lambda s: np.full_like(s, r)
        else:
            _, a, b, col = prim
            def prof(s):
                return np.interp(s, [0, 0.03, 0.06, 0.32, 0.8, 0.97, 1.0], [0.05, 0.05, 0.035, 0.036, 0.12, 0.12, 0.07])
        a, b = np.asarray(a, float), np.asarray(b, float)
        ax = b - a
        L = np.linalg.norm(ax)
        ax /= L
        tmp = np.array([0, 1, 0]) if abs(ax[1]) < 0.9 else np.array([1, 0, 0])
        e1 = np.cross(ax, tmp); e1 /= np.linalg.norm(e1)
        e2 = np.cross(ax, e1)
        ns, na = max(int(L * 120), 8), 48
        s = np.repeat(np.linspace(0, 1, ns), na)
        ang = np.tile(np.linspace(0, 2 * math.pi, na, endpoint=False), ns)
        r = prof(s)
        radial = np.outer(np.cos(ang), e1) + np.outer(np.sin(ang), e2)
        pts = a + np.outer(s * L, ax) + radial * r[:, None]
        return pts, radial, col
    if t == 'box':
        _, c, R, size, col = prim
        g = np.linspace(-0.5, 0.5, 18)
        A, B = np.meshgrid(g, g)
        A, B = A.ravel(), B.ravel()
        P, N = [], []
        for axis in range(3):
            for sgn in (-1, 1):
                q = np.zeros((A.size, 3))
                o = [i for i in range(3) if i != axis]
                q[:, axis] = 0.5 * sgn
                q[:, o[0]] = A
                q[:, o[1]] = B
                n = np.zeros(3); n[axis] = sgn
                P.append(q * size); N.append(np.tile(n, (A.size, 1)))
        P = np.concatenate(P); N = np.concatenate(N)
        return (R @ P.T).T + c, (R @ N.T).T, col
    raise ValueError(t)


class Camera:
    def __init__(self, eye, target, fov=35, w=360, h=420):
        self.eye = np.asarray(eye, float)
        f = np.asarray(target, float) - self.eye
        f /= np.linalg.norm(f)
        r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r)
        u = np.cross(f, r)
        self.f, self.r, self.u = f, r, u
        self.w, self.h = w, h
        self.k = (h / 2) / math.tan(math.radians(fov) / 2)

    def project(self, pts):
        d = pts - self.eye
        z = d @ self.f
        x = d @ self.r
        y = d @ self.u
        sx = self.w / 2 + self.k * x / z
        sy = self.h / 2 - self.k * y / z
        return sx, sy, z


def render(prims, cam, extra_lines=(), bg=(0.55, 0.75, 0.45), title=None, to_world=None, colors=None):
    cmap = dict(COLORS); cmap.update(colors or {})
    W, H = cam.w, cam.h
    img = np.zeros((H, W, 3)); img[:] = bg
    sky = np.linspace(0, 1, H)[:, None]
    zbuf = np.full((H, W), np.inf)
    light = np.array([-0.4, 0.8, -0.45]); light /= np.linalg.norm(light)
    # ground plane points
    gx, gz = np.meshgrid(np.linspace(-4, 4, 500), np.linspace(-4, 4, 500))
    gp = np.stack([gx.ravel(), np.zeros(gx.size), gz.ravel()], 1)
    groups = [(gp, np.tile([0, 1, 0], (gp.shape[0], 1)), None)]
    for pr in prims:
        pts, nrm, col = sample(pr)
        if to_world is not None:
            pts, nrm = to_world(pts, nrm)
        groups.append((pts, nrm, col))
    for pts, nrm, col in groups:
        nrm = nrm / np.linalg.norm(nrm, axis=1, keepdims=True)
        sx, sy, z = cam.project(pts)
        ok = z > 0.1
        if col is None:
            c = np.where(((np.floor(pts[:, 0] * 2) + np.floor(pts[:, 2] * 2)) % 2 == 0)[:, None],
                         [0.50, 0.70, 0.42], [0.46, 0.66, 0.38])
            shade = np.ones(pts.shape[0])
        else:
            base = np.array(cmap[col])
            lam = np.clip(nrm @ light, 0, 1)
            shade = 0.45 + 0.6 * lam
            c = np.tile(base, (pts.shape[0], 1))
        cc = np.clip(c * shade[:, None], 0, 1)
        for dx in (0, 1):
            for dy in (0, 1):
                ix = (sx + dx).astype(int); iy = (sy + dy).astype(int)
                m = ok & (ix >= 0) & (ix < W) & (iy >= 0) & (iy < H)
                ix, iy, zz, c2 = ix[m], iy[m], z[m], cc[m]
                order = np.argsort(-zz)  # far to near so near wins
                ix, iy, zz, c2 = ix[order], iy[order], zz[order], c2[order]
                closer = zz < zbuf[iy, ix] + 1e-9
                ix, iy, zz, c2 = ix[closer], iy[closer], zz[closer], c2[closer]
                zbuf[iy, ix] = zz
                img[iy, ix] = c2
    im = Image.fromarray((img * 255).astype(np.uint8))
    d = ImageDraw.Draw(im)
    for (a, b, color) in extra_lines:
        sa = cam.project(np.array([a])); sb = cam.project(np.array([b]))
        d.line([(sa[0][0], sa[1][0]), (sb[0][0], sb[1][0])], fill=color, width=1)
    if title:
        d.rectangle([0, 0, W, 16], fill=(0, 0, 0))
        d.text((4, 2), title, fill=(255, 255, 255))
    return im


def box_edges(center, R, size, color=(255, 0, 255)):
    c = np.asarray(center, float)
    hs = np.asarray(size, float) / 2
    corners = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                corners.append(c + R @ (hs * np.array([sx, sy, sz])))
    edges = []
    for i in range(8):
        for j in range(i + 1, 8):
            if bin(i ^ j).count('1') == 1:
                edges.append((corners[i], corners[j], color))
    return edges
