import numpy as np, os
from PIL import Image, ImageDraw, ImageFont
D = os.path.dirname(os.path.abspath(__file__)) + '/tex/'
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
NUM = {'gary': '11', 'chad': '38', 'milo': '05', 'walt': '62', 'brenda': '24', 'pearl': '19', 'tina': '73'}
f = ImageFont.truetype(FONT, 330)
for n, t in NUM.items():   # white digits on black, 2:1 canvas; projected onto the suit's back in Blender
    im = Image.new('L', (1024, 512), 0); ImageDraw.Draw(im).text((512, 256), t, font=f, fill=255, anchor='mm'); im.convert('RGB').save(D + 'num_%s.png' % n)
print('ok')
