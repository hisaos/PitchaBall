"""Other motions (mirror of ChibiMotions.cs). All right-handed thrower, facing +Z."""
import math
import numpy as np
from rig import Pose, P, keys

A = P['ankleHeight']


def make(pel, pelE, cheE, hL, hR, fL, fR, fyL=0, fyR=0, heelL=0, heelR=0):
    po = Pose()
    po.pelvis = np.array(pel, float); po.pelvisEuler = np.array(pelE, float)
    po.chestEuler = np.array(cheE, float)
    po.handL = np.array(hL, float); po.handR = np.array(hR, float)
    po.footL = np.array(fL, float); po.footR = np.array(fR, float)
    po.footYawL, po.footYawR, po.heelL, po.heelR = fyL, fyR, heelL, heelR
    po.gloveL = True
    return po


def blend(a, b, t):
    po = Pose()
    for k in ('pelvis', 'pelvisEuler', 'chestEuler', 'headEuler', 'handL', 'handR', 'footL', 'footR'):
        setattr(po, k, getattr(a, k) + (getattr(b, k) - getattr(a, k)) * t)
    for k in ('footYawL', 'footYawR', 'heelL', 'heelR', 'elbowOutL', 'elbowOutR'):
        setattr(po, k, getattr(a, k) + (getattr(b, k) - getattr(a, k)) * t)
    po.ballInHand = b.ballInHand if t > 0.5 else a.ballInHand
    po.gloveL = a.gloveL
    return po


def seq(t, times, poses):
    if t <= times[0]:
        return poses[0]
    for i in range(len(times) - 1):
        if t <= times[i + 1]:
            u = (t - times[i]) / (times[i + 1] - times[i])
            return blend(poses[i], poses[i + 1], u * u * (3 - 2 * u))
    return poses[-1]


def look_forward(po, target_yaw=0.0):
    po.headEuler = np.array([4, max(min(target_yaw - po.chestEuler[1], 95), -95), 0])
    return po


# ---- static poses ----
def idle(t=0.0):
    b = math.sin(t * 2.2) * 0.008
    po = make([0, 0.555 + b, 0], [0, 0, 0], [2 + b * 80, 0, 0],
              [-0.27, 0.6, 0.03], [0.27, 0.6, 0.03], [-0.13, A, 0], [0.13, A, 0], -8, 8)
    return look_forward(po)


def fielder_ready(t=0.0):
    b = math.sin(t * 3.0) * 0.006
    po = make([0, 0.45 + b, -0.02], [10, 0, 0], [28, 0, 0],
              [-0.17, 0.52, 0.30], [0.17, 0.52, 0.30], [-0.25, A, 0], [0.25, A, 0], -15, 15)
    po.headEuler = np.array([-22, 0, 0])
    return po


def holding_ball(t=0.0):
    po = idle(t)
    po.handL = np.array([-0.08, 0.9, 0.26]); po.handR = np.array([0.08, 0.88, 0.24])
    po.ballInHand = 'R'
    return po


def catcher(t=0.0):
    b = math.sin(t * 2.0) * 0.005
    po = make([0, 0.31 + b, -0.06], [18, 0, 0], [12, 0, 0],
              [-0.12, 0.72, 0.40], [0.24, 0.42, 0.18], [-0.31, A, 0.02], [0.31, A, 0.02], -28, 28)
    po.headEuler = np.array([-10, 0, 0])
    return po


# ---- pitching (t=0 set, RELEASE at 0.62) ----
PITCH_RELEASE = 0.62
PITCH_END = 1.3


def _pitch_keys():
    S = make([0, 0.555, 0], [0, 0, 0], [4, 0, 0], [-0.02, 0.92, 0.24], [0.04, 0.9, 0.23],
             [-0.12, A, 0], [0.12, A, 0], 0, 0)
    L = make([0, 0.585, -0.03], [0, 70, 0], [0, 80, 0], [0.18, 1.0, 0.06], [0.2, 0.98, 0.0],
             [-0.04, 0.40, 0.10], [0.12, A, 0], 60, 85)
    C = make([0, 0.50, 0.22], [0, 55, 0], [-6, 82, 10], [-0.12, 1.05, 0.42], [0.26, 1.18, -0.38],
             [-0.06, A, 0.62], [0.12, A, -0.02], 25, 80)
    R = make([0, 0.47, 0.33], [8, 0, 0], [26, -8, -6], [-0.22, 0.92, 0.16], [0.14, 1.28, 0.48],
             [-0.06, A, 0.62], [0.09, A + 0.02, 0.06], 15, 40, 0, 45)
    F = make([0, 0.46, 0.36], [14, -25, 0], [40, -32, -6], [-0.2, 0.9, 0.06], [-0.24, 0.66, 0.42],
             [-0.06, A, 0.62], [0.2, 0.15, 0.36], 10, 30, 0, 60)
    E = make([0, 0.53, 0.30], [4, -5, 0], [12, -5, 0], [-0.22, 0.65, 0.2], [0.24, 0.65, 0.25],
             [-0.10, A, 0.55], [0.16, A, 0.40], 0, 10)
    for po in (S, L, C, R, F, E):
        look_forward(po)
    S.ballInHand = L.ballInHand = C.ballInHand = 'R'
    return [0.0, 0.30, 0.52, PITCH_RELEASE, 0.85, PITCH_END], [S, L, C, R, F, E]


PT, PP = _pitch_keys()


def pitch(t):
    return seq(t, PT, PP)


# ---- fielder throw (t=0 cocked, RELEASE at 0.08) ----
THROW_RELEASE = 0.08
THROW_END = 0.65


def _throw_keys():
    C = make([0, 0.5, 0.0], [0, 55, 0], [-4, 75, 8], [-0.1, 1.02, 0.38], [0.24, 1.15, -0.36],
             [-0.06, A, 0.45], [0.12, A, -0.05], 25, 70)
    R = make([0, 0.48, 0.1], [8, 0, 0], [24, -6, -5], [-0.22, 0.9, 0.15], [0.12, 1.26, 0.46],
             [-0.06, A, 0.45], [0.1, A + 0.02, 0.0], 15, 40, 0, 40)
    F = make([0, 0.47, 0.14], [12, -20, 0], [36, -28, -5], [-0.2, 0.88, 0.05], [-0.22, 0.66, 0.38],
             [-0.06, A, 0.45], [0.18, 0.12, 0.25], 10, 30, 0, 55)
    E = fielder_ready()
    for po in (C, R, F):
        look_forward(po)
    C.ballInHand = 'R'
    return [0.0, THROW_RELEASE, 0.3, THROW_END], [C, R, F, E]


TT, TP = _throw_keys()


def throw(t):
    return seq(t, TT, TP)


# ---- catch reaction ----
def catch(t, base):
    C = make([0, 0.5, 0.02], [4, 0, 0], [6, 0, 0], [-0.1, 1.1, 0.38], [0.08, 1.02, 0.32],
             [-0.2, A, 0], [0.2, A, 0], -10, 10)
    look_forward(C); C.headEuler = np.array([-8, 0, 0])
    C.ballInHand = 'L'
    return seq(t, [0.0, 0.12, 0.45], [C, C, base])


# ---- run cycle ----
def run(phase, speed):
    stride = min(max(speed * 0.07, 0.08), 0.26)
    lift = min(max(speed * 0.04, 0.05), 0.14)
    s = math.sin(phase); c = math.cos(phase)
    bob = abs(math.cos(phase)) * 0.025
    po = make([0, 0.52 + bob, 0.02], [6, s * 8, 0], [16, -s * 10, 0],
              [-0.26, 0.72, -s * 0.22 + 0.04], [0.26, 0.72, s * 0.22 + 0.04],
              [-0.13, A + max(0, c) * lift, s * stride], [0.13, A + max(0, -c) * lift, -s * stride],
              0, 0, max(0, c) * 25, max(0, -c) * 25)
    po.elbowOutL = po.elbowOutR = 0.6
    return look_forward(po)
