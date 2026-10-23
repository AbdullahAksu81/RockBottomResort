import numpy as np, os
from PIL import Image
rng=np.random.default_rng(7)
D=os.path.dirname(os.path.abspath(__file__))+'/tex/'
def noise(n,s):
    a=rng.random((n//s+2,n//s+2)).astype('f4')
    return np.asarray(Image.fromarray((a*255).astype('u1')).resize((n,n),Image.BICUBIC),dtype='f4')/255
n=1024
y,x=np.mgrid[0:n,0:n]
twill=0.5+0.5*np.sin((x+y)*0.9*2)           # diagonal twill (scaled for 1024)
v=1+0.10*(twill-0.5)+0.12*(noise(n,1)-0.5)
img=np.array([196,196,196],'f4')[None,None,:]*(v*(0.9+0.2*noise(n,100))*(0.95+0.1*noise(n,30)))[...,None]
dirt=np.clip(noise(n,60)*2.4-1.55,0,1)*(0.5+0.5*noise(n,10))
img*=(1-0.40*dirt)[...,None]
Image.fromarray(np.clip(img,0,255).astype('u1')).save(D+'neutral_suit.png'); print('ok')
