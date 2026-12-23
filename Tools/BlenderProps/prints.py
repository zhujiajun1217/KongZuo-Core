"""Prepare the Blender print layers for Unity's sRGB Lit shader and HUD."""
from pathlib import Path
from PIL import Image
import json
import numpy as np
import cv2

root = Path(__file__).resolve().parents[2]
stage = root/'Logs/PropsExport'
target = root/'Assets/KongZuo/Art/MainlineProps/Prints'
target.mkdir(exist_ok=True, parents=True)
for i,item in enumerate(json.loads((stage/'props.json').read_text('utf8'))['items']):
    for j,key in enumerate([item['front'],item['back'],item['id']+'_map' if item['id']=='c2.life' else '']):
        if not key: continue
        im = Image.open(stage/(key+'.src'))
        if item['atlas']:
            y = j * 1024
            im = im.crop((0,y,2048,y+1024))
            # The original atlas has a transparent gutter with black RGB.
            paper = Image.new('RGB',im.size,(160,124,81))
            paper.paste(im,mask=im.getchannel('A'))
            im = paper.crop((70,60,1978,965))
        im.thumbnail((1536,1536),Image.Resampling.LANCZOS)
        data = np.asarray(im.convert('RGB'),dtype=np.float32)
        h,w = data.shape[:2]
        # Convert the warm noise layer to print-space color for both the world and UI.
        rng = np.random.default_rng(132+i)
        def clouds(n):
            return cv2.resize(rng.standard_normal((n,n)).astype('f'),(w,h),interpolation=cv2.INTER_CUBIC)
        y,x = np.mgrid[:h,:w].astype('f')
        x/=w
        y/=h
        edge = np.minimum(np.minimum(x,1-x),np.minimum(y,1-y))
        grain = clouds(8)*.022 + clouds(35)*.012 + clouds(128)*.008
        fade = .14*np.exp(-edge*29) + .025 + grain
        if item['atlas'] or key in ('evidence.ticket_front','evidence.workrecord_front'):
            ring = np.hypot(x-(i%2), (y-(i%3)*.5)*.72) + grain*.53
            fade += .105*(ring<.29) + .095*np.exp(-abs(ring-.29)*120)
            fade += .055*np.exp(-abs(y-.51-grain*.04)*240)
        if key == 'evidence.ticket_front':
            wet = cv2.GaussianBlur(data,(0,0),2.3)
            data = .24*data + .76*wet
        data *= 1-np.clip(fade,-.03,.44)[:,:,None]*np.array([.52,.92,1.38],dtype='f')
        Image.fromarray(data.clip(0,255).astype('uint8')).save(target/(key+'.png'))
print('Unity print faces',len(list(target.glob('*.png'))))

