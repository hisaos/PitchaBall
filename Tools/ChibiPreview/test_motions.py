import sys, math
import numpy as np
from PIL import Image
sys.path.insert(0, '.')
from rig import solve
from render import Camera, render
import motions as M


def sheet(name, frames, cam, cols=4):
    tiles = [render(solve(po), cam, title=t) for t, po in frames]
    W, H = tiles[0].size
    rows = (len(tiles) + cols - 1) // cols
    sh = Image.new('RGB', (W * cols, H * rows))
    for i, t in enumerate(tiles):
        sh.paste(t, ((i % cols) * W, (i // cols) * H))
    sh.save(name)
    print('saved', name)


side = Camera(eye=[4.0, 1.3, 0.6], target=[0, 0.85, 0.15], w=260, h=320)
front = Camera(eye=[0.8, 1.3, 4.0], target=[0, 0.85, 0.1], w=260, h=320)

pt = [0.0, 0.3, 0.45, 0.52, 0.62, 0.72, 0.85, 1.3]
sheet('pitch_side.png', [(f'pitch t={t:.2f}', M.pitch(t)) for t in pt], side)
tt = [0.0, 0.08, 0.2, 0.3, 0.65]
sheet('throw_side.png', [(f'throw t={t:.2f}', M.throw(t)) for t in tt], side, cols=5)
sheet('run_side.png', [(f'run ph={ph:.1f}', M.run(ph, 4.0)) for ph in np.linspace(0, 2 * math.pi, 8, endpoint=False)], side)
sheet('static_front.png', [('idle', M.idle()), ('ready', M.fielder_ready()), ('holding', M.holding_ball()),
                          ('catch t=.1', M.catch(0.1, M.holding_ball())), ('catcher', M.catcher())], front, cols=5)
