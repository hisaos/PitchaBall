import sys, math, numpy as np
from PIL import Image
sys.path.insert(0,'.')
from rig import batter_pose, solve
from render import Camera, render
import motions as M
TEAM2 = dict(cap=(0.12,0.2,0.5), shirt=(0.72,0.74,0.78), accent=(0.12,0.2,0.5), pants=(0.72,0.74,0.78), socks=(0.12,0.2,0.5))
# 1) swing GIF (3/4 view)
cam = Camera(eye=[2.6, 1.6, 3.4], target=[0.15, 0.9, 0.3], w=360, h=360, fov=40)
frames=[]
ps = list(np.linspace(0,1,26)) + [1.0]*6 + list(np.linspace(1,0,10)) + [0.0]*6
for p in ps:
    frames.append(render(solve(batter_pose(p, -90+180*p)), cam))
frames[0].save('swing.gif', save_all=True, append_images=frames[1:], duration=50, loop=0)
# 2) lineup with both uniforms
cam2 = Camera(eye=[0.6, 1.25, 3.6], target=[0, 0.85, 0], w=240, h=300, fov=38)
tiles = [
  ('Batter 1P', render(solve(batter_pose(0.0,-90)), Camera(eye=[3.0,1.3,2.4], target=[0,0.95,0], w=240, h=300, fov=40))),
  ('Runner 1P', render(solve(M.run(1.2, 3.0)), Camera(eye=[3.4,1.25,1.2], target=[0,0.85,0], w=240,h=300,fov=38))),
  ('Pitcher 2P', render(solve(M.pitch(0.45)), Camera(eye=[3.4,1.3,1.6], target=[0,0.9,0.2], w=240,h=300,fov=38), colors=TEAM2)),
  ('Fielder 2P', render(solve(M.fielder_ready()), cam2, colors=TEAM2)),
  ('Catcher 2P', render(solve(M.catcher()), cam2, colors=TEAM2)),
]
W,H = tiles[0][1].size
sheet = Image.new('RGB',(W*len(tiles),H))
from PIL import ImageDraw
for i,(name,im) in enumerate(tiles):
    d=ImageDraw.Draw(im); d.rectangle([0,0,W,16],fill=(0,0,0)); d.text((4,2),name,fill=(255,255,255))
    sheet.paste(im,(i*W,0))
sheet.save('lineup.png'); print('done')
