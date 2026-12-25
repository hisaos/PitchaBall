import sys, numpy as np
from PIL import Image
sys.path.insert(0,'.')
from rig import batter_pose, solve
from render import Camera, render
cam = Camera(eye=[-4.0, 4.0, 1.0], target=[0.33, 1.5, 1.0], fov=60, w=420, h=300)
tiles=[]
for p in [0.0, 0.17, 0.4, 0.5, 0.6, 1.0]:
    th=-90+180*p
    tiles.append(render(solve(batter_pose(p,th)), cam, title=f'game cam p={p:.2f}'))
W,H=tiles[0].size
sh=Image.new('RGB',(W*3,H*2))
for i,t in enumerate(tiles): sh.paste(t,((i%3)*W,(i//3)*H))
sh.save('swing_gamecam.png'); print('ok')
