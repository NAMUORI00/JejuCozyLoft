from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
out=Path(__file__).resolve().parents[1]/'Assets/JejuCozyLoft/Textures'
rng=np.random.default_rng(4021)
n=512
def noise(sigma):
 a=gaussian_filter(rng.normal(size=(n,n)),sigma,mode='wrap')
 return (a-a.mean())/(a.std()+1e-6)
for name,h,metal,gloss,vary in [
 ('brushed',noise((.55,12))*.65+noise((1.1,48))*.35,.91,.58,.12),
 ('lacquer',noise(.72)*.58+noise(2.0)*.32,.0,.37,.056),
 ('kraft',noise((.8,1.7))*.65+noise(2)*.35,.0,.17,.047),
 ('woven',np.cos(np.arange(n)[None,:]*2*np.pi/8)*np.cos(np.arange(n)[:,None]*2*np.pi/12)+noise(.8)*.19,.0,.18,.06)]:
 dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5
 dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5
 v=np.stack((-dx,-dy,np.ones_like(h)),2); v/=np.linalg.norm(v,axis=2)[:,:,None]
 Image.fromarray(np.round((v*.5+.5)*255).astype('uint8')).save(out/f'finish_{name}_norm.png')
 a=np.zeros((n,n,4),dtype='uint8');a[:,:,0]=round(255*metal);a[:,:,3]=np.round(255*np.clip(gloss+h*vary,.03,.94)).astype('uint8')
 Image.fromarray(a).save(out/f'finish_{name}_metsmooth.png')


