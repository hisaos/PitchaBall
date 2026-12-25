"""Python prototype of the chibi rig + poses (mirror of the C# implementation).
Coordinates: body-local, origin at ground under player center, +Y up, +Z forward, +X right
(Unity left-handed convention; yaw rotates +Z toward +X).
"""
import math
import numpy as np

# ---------------- proportions (keep in sync with ChibiRig.cs) ----------------
P = dict(
    hipHalfWidth=0.12, hipDrop=0.06,
    thigh=0.27, shin=0.27, ankleHeight=0.06,
    waistUp=0.12, shoulderHalfWidth=0.20, shoulderUp=0.30,
    upperArm=0.27, foreArm=0.25,
    neckUp=0.36, headUp=0.33, headRadius=0.36,
    rThigh=0.085, rShin=0.075, rUpper=0.068, rFore=0.06, rHand=0.065,
    footLen=0.26, footW=0.15, footH=0.09,
)
PIVOT_H = 1.0          # player center height (gameplay bat pivot height)
BAT_TIP = 2.25         # gameplay bat collider far end from pivot
BAT_COLLIDER_NEAR = 0.75
GRIP_R = 0.42          # bottom hand distance from pivot in gameplay phase
HAND_GAP = 0.10


def smoothstep(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)


def lerp(a, b, t):
    return a + (b - a) * t


def keys(p, ks, vs):
    """piecewise smooth interpolation through keys"""
    if p <= ks[0]:
        return vs[0]
    for i in range(len(ks) - 1):
        if p <= ks[i + 1]:
            t = (p - ks[i]) / (ks[i + 1] - ks[i])
            t = t * t * (3 - 2 * t)
            a, b = np.asarray(vs[i], float), np.asarray(vs[i + 1], float)
            return a + (b - a) * t
    return vs[-1]


def rot_euler(pitch, yaw, roll):
    """Unity Quaternion.Euler(x,y,z) as matrix: applied Z, then X, then Y."""
    x, y, z = map(math.radians, (pitch, yaw, roll))
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    Rx = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
    Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    Rz = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return Ry @ Rx @ Rz


def yaw_dir(yaw, pitch_up=0.0):
    y, p = math.radians(yaw), math.radians(pitch_up)
    return np.array([math.sin(y) * math.cos(p), math.sin(p), math.cos(y) * math.cos(p)])


def solve_ik(a, c, l1, l2, pole):
    """two-bone IK. returns (shoulder_adj, mid, end_clamped)"""
    a = np.asarray(a, float); c = np.asarray(c, float)
    d = c - a
    dist = np.linalg.norm(d)
    reach = (l1 + l2) * 0.999
    if dist > reach:
        # shoulder protraction: slide root toward target up to 0.06
        shift = min(dist - reach, 0.06)
        a = a + d / dist * shift
        d = c - a
        dist = np.linalg.norm(d)
        if dist > reach:
            c = a + d / dist * reach
            dist = reach
    dist = max(dist, abs(l1 - l2) + 1e-3)
    dirv = (c - a) / max(np.linalg.norm(c - a), 1e-6)
    cos_a = np.clip((l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist), -1, 1)
    sin_a = math.sqrt(1 - cos_a * cos_a)
    pv = np.asarray(pole, float) - a
    bend = pv - dirv * np.dot(pv, dirv)
    if np.linalg.norm(bend) < 1e-6:
        bend = np.cross(dirv, [0, 1, 0])
    bend = bend / np.linalg.norm(bend)
    mid = a + dirv * (l1 * cos_a) + bend * (l1 * sin_a)
    end = a + dirv * dist
    return a, mid, end


class Pose:
    """body-local pose description (mirror of ChibiPose)"""
    def __init__(self):
        self.pelvis = np.array([0, 0.56, 0.0])
        self.pelvisEuler = np.zeros(3)   # pitch,yaw,roll
        self.chestEuler = np.zeros(3)
        self.headEuler = np.zeros(3)     # relative to chest
        self.handL = np.array([-0.25, 0.75, 0.05])
        self.handR = np.array([0.25, 0.75, 0.05])
        self.footL = np.array([-0.13, P['ankleHeight'], 0.0])
        self.footR = np.array([0.13, P['ankleHeight'], 0.0])
        self.footYawL = 0.0
        self.footYawR = 0.0
        self.heelL = 0.0   # heel lift degrees
        self.heelR = 0.0
        self.elbowOutL = 1.0  # pole hint weights
        self.elbowOutR = 1.0
        self.bat = None       # (grip, dir) in local
        self.ballInHand = None  # 'L' or 'R'
        self.gloveL = False


# ----------------------------------------------------------------------------
# Batter (left-handed stance: faces plate (+Z), pitcher on +X side)
# p: swing progress 0..1, theta: gameplay bat angle (deg)
# ----------------------------------------------------------------------------
def batter_pose(p, theta):
    po = Pose()
    w_in = smoothstep(0.0, 0.17, p)
    u_out = smoothstep(0.85, 1.0, p)
    K = [0.0, 0.08, 0.17, 0.5, 0.85, 1.0]

    px = keys(p, K, [-0.05, -0.07, -0.02, 0.05, 0.07, 0.08])
    py = keys(p, K, [0.50, 0.52, 0.48, 0.47, 0.49, 0.51])
    po.pelvis = np.array([px, py, 0.0])
    pyaw = keys(p, K, [-15, -20, -5, 35, 60, 70])
    po.pelvisEuler = np.array([6, pyaw, 0])

    chest_g = min(max(theta + 15, -70), 100)
    cyaw = lerp(-35, chest_g, w_in)
    cyaw = lerp(cyaw, 100, u_out)
    cpitch = keys(p, K, [12, 12, 15, 16, 10, 4])
    croll = keys(p, K, [-3, -3, -6, -8, 0, 6])
    po.chestEuler = np.array([cpitch, cyaw, croll])

    # head looks at pitcher (local +X => yaw 90)
    hy = min(max(90 - cyaw, -100), 100)
    po.headEuler = np.array([6, hy, 0])

    # feet: front = right (+X), back = left (-X)
    fx = keys(p, K, [0.27, 0.30, 0.36, 0.36, 0.36, 0.36])
    fy = keys(p, K, [0.0, 0.07, 0.0, 0.0, 0.0, 0.0])
    po.footR = np.array([fx, P['ankleHeight'] + fy, keys(p, K, [0.0, 0.02, 0.04, 0.04, 0.04, 0.04])])
    po.footYawR = keys(p, K, [10, 0, 20, 35, 40, 40])
    po.footL = np.array([-0.27, P['ankleHeight'], 0.0])
    po.footYawL = keys(p, K, [0, 0, 5, 40, 70, 80])
    po.heelL = keys(p, K, [0, 0, 0, 25, 55, 65])

    # bat: yaw always follows gameplay theta, plus ready / finish shaping
    grip_yaw = theta + (-20) * (1 - w_in)
    grip_r = lerp(0.22, GRIP_R, w_in)
    grip_r = lerp(grip_r, 0.24, u_out)
    grip_h = lerp(1.15, PIVOT_H, w_in)
    grip_h = lerp(grip_h, 1.20, u_out)
    bat_yaw = grip_yaw + 95 * u_out
    bat_pitch = 55 * (1 - w_in) + 30 * u_out
    gdir = yaw_dir(grip_yaw)
    grip = np.array([gdir[0] * grip_r, grip_h, gdir[2] * grip_r])
    bdir = yaw_dir(bat_yaw, bat_pitch)
    po.bat = (grip, bdir)
    po.handR = grip                    # bottom hand
    po.handL = grip + bdir * HAND_GAP  # top hand
    po.elbowOutL = 1.0
    po.elbowOutR = 1.0
    return po


# ----------------------------------------------------------------------------
# solve: produce primitive list in body-local coordinates
# ----------------------------------------------------------------------------
def solve(po):
    prims = []  # (type, params..., colorKey)
    pel_R = rot_euler(*po.pelvisEuler)
    che_R = rot_euler(*po.chestEuler)
    pel = po.pelvis
    waist = pel + pel_R @ np.array([0, P['waistUp'], 0])

    # pelvis & chest
    prims.append(('ellipsoid', pel + pel_R @ np.array([0, 0.02, 0]), pel_R, np.array([0.19, 0.13, 0.15]), 'pants'))
    prims.append(('ellipsoid', waist + che_R @ np.array([0, 0.15, 0]), che_R, np.array([0.235, 0.25, 0.175]), 'shirt'))
    prims.append(('ellipsoid', waist + che_R @ np.array([0, -0.02, 0]), che_R, np.array([0.205, 0.045, 0.16]), 'belt'))
    # head
    neck = waist + che_R @ np.array([0, P['neckUp'], 0])
    head_R = che_R @ rot_euler(*po.headEuler)
    head = neck + head_R @ np.array([0, P['headUp'], 0])
    prims.append(('ellipsoid', neck, head_R, np.array([0.07, 0.06, 0.07]), 'skin'))
    prims.append(('ellipsoid', head, head_R, np.array([P['headRadius']] * 3), 'skin'))
    prims.append(('hemi', head + head_R @ np.array([0, 0.02, 0]), head_R, np.array([0.38, 0.38, 0.38]), 'cap'))
    prims.append(('ellipsoid', head + head_R @ np.array([0, 0.06, 0.31]), head_R, np.array([0.2, 0.02, 0.14]), 'cap'))
    for s in (-1, 1):
        prims.append(('ellipsoid', head + head_R @ np.array([0.12 * s, -0.02, 0.33]), head_R, np.array([0.035, 0.055, 0.025]), 'eye'))

    # arms
    for side, hand, eo, tag in ((-1, po.handL, po.elbowOutL, 'L'), (1, po.handR, po.elbowOutR, 'R')):
        sh = waist + che_R @ np.array([side * P['shoulderHalfWidth'], P['shoulderUp'], 0])
        pole = sh + che_R @ np.array([side * 0.45 * eo, -0.55, -0.25])
        sh2, mid, end = solve_ik(sh, hand, P['upperArm'], P['foreArm'], pole)
        prims.append(('sphere', sh2, P['rUpper'] * 1.15, 'shirt'))
        prims.append(('cyl', sh2, mid, P['rUpper'], 'shirt'))
        prims.append(('sphere', mid, P['rFore'], 'accent'))
        prims.append(('cyl', mid, end, P['rFore'], 'accent'))
        if tag == 'L' and po.gloveL:
            prims.append(('ellipsoid', end, np.eye(3), np.array([0.095, 0.1, 0.07]), 'glove'))
        else:
            prims.append(('sphere', end, P['rHand'], 'skin'))
        if po.ballInHand == tag:
            fwd = che_R @ np.array([0, 0, 1.0])
            prims.append(('sphere', end + fwd * 0.07 + np.array([0, 0.03, 0]), 0.075, 'ball'))

    # legs
    for side, foot, fyaw, heel in ((-1, po.footL, po.footYawL, po.heelL), (1, po.footR, po.footYawR, po.heelR)):
        hip = pel + pel_R @ np.array([side * P['hipHalfWidth'], -P['hipDrop'], 0])
        ankle = np.array(foot, float) + np.array([0, math.sin(math.radians(heel)) * 0.12, 0])
        fwd = pel_R @ np.array([0, 0, 1.0])
        pole = hip + fwd * 0.6 + pel_R @ np.array([side * 0.15, 0, 0])
        hip2, knee, end = solve_ik(hip, ankle, P['thigh'], P['shin'], pole)
        prims.append(('cyl', hip2, knee, P['rThigh'], 'pants'))
        prims.append(('sphere', knee, P['rThigh'] * 0.98, 'pants'))
        prims.append(('cyl', knee, end, P['rShin'], 'socks'))
        fR = rot_euler(heel, fyaw, 0)
        prims.append(('box', end + fR @ np.array([0, -0.02, 0.06]), fR, np.array([P['footW'], P['footH'], P['footLen']]), 'shoes'))

    # bat
    if po.bat is not None:
        grip, bdir = po.bat
        knob = grip - bdir * 0.07
        tip = grip + bdir * (BAT_TIP - GRIP_R)
        prims.append(('bat', knob, tip, 'bat'))
    return prims
