import sys, math
import numpy as np
from PIL import Image
sys.path.insert(0, '.')
from rig import batter_pose, solve, rot_euler, yaw_dir, PIVOT_H, P
from render import Camera, render, box_edges

ps = [0.0, 0.08, 0.17, 0.3, 0.5, 0.7, 0.85, 1.0]
views = {
    'front': Camera(eye=[0.3, 1.3, 4.2], target=[0, 0.9, 0], w=300, h=360),   # from the plate side
    'pitcher': Camera(eye=[4.2, 1.4, 0.4], target=[0, 0.9, 0], w=300, h=360),  # from pitcher (+X)
    'top': Camera(eye=[0.01, 6.0, 0.6], target=[0, 0.8, 0], w=300, h=360, fov=40),
}
for vname, cam in views.items():
    tiles = []
    for p in ps:
        theta = -90 + 180 * p
        po = batter_pose(p, theta)
        prims = solve(po)
        R = rot_euler(0, theta - 90, 0)
        c = np.array([0, PIVOT_H, 0]) + yaw_dir(theta) * 1.5
        lines = box_edges(c, R, [1.5, 0.6, 0.6])
        tiles.append(render(prims, cam, lines, title=f'{vname} p={p:.2f} th={theta:.0f}'))
    W, H = tiles[0].size
    sheet = Image.new('RGB', (W * 4, H * 2))
    for i, t in enumerate(tiles):
        sheet.paste(t, ((i % 4) * W, (i // 4) * H))
    sheet.save(f'swing_{vname}.png')
    print('saved', vname)
