"""CPU plan overlays only, never Unity screenshots. Requires Pillow."""
from pathlib import Path
import argparse, shutil, xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont
p=argparse.ArgumentParser();p.add_argument('--source',type=Path,default=Path('Artifacts/SchoolPlacementHost'));p.add_argument('--output',type=Path,default=Path('Artifacts/SchoolPlacementCPU'));a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True)
for name in ['36-672368043','50-3235421126','36-1150508477','50-317089695','72-840118659','72-607727843']:
 for suffix in ['.svg','.csv','-rejections.txt','-cameras.csv']:shutil.copy(a.source/(name+suffix),a.output/(name+suffix))
 root=ET.parse(a.source/(name+'.svg')).getroot();scale=800/int(name.split('-')[0]);im=Image.new('RGB',(840,900),'#202829');d=ImageDraw.Draw(im)
 try:font=ImageFont.truetype('DejaVuSans.ttf',16)
 except OSError:font=ImageFont.load_default()
 d.text((20,12),'CPU placement plan / NOT UNITY '+name,font=font,fill='white');d.text((20,36),'C profile / green: blackboard / orange: school signs',font=font,fill='white')
 for e in root:
  t=e.tag.split('}')[-1]
  if t=='rect' and e.get('fill')=='#c4c8b4':
   x=float(e.get('x'));y=float(e.get('y'));d.rectangle((20+x*scale,80+y*scale,20+(x+1)*scale,80+(y+1)*scale),fill=e.get('fill'))
  elif t=='circle':
   x=20+float(e.get('cx'))*scale;y=80+float(e.get('cy'))*scale;r=max(3,scale*.2);d.ellipse((x-r,y-r,x+r,y+r),fill=e.get('fill'))
 im.save(a.output/(name+'.png'))
shutil.copy(a.source/'audit.csv',a.output/'audit.csv')
