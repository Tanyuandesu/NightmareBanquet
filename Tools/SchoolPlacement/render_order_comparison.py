"""Render paired CPU Zone/Anchor plans, NOT Unity screenshots. Requires Pillow."""
from pathlib import Path
import argparse, csv, shutil, xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont
p=argparse.ArgumentParser();p.add_argument('--source',type=Path,default=Path('Artifacts/SchoolPlacementOrderHost'));p.add_argument('--output',type=Path,default=Path('Artifacts/SchoolPlacementOrderCPU'));a=p.parse_args();a.output.mkdir(parents=True,exist_ok=True)
try:font=ImageFont.truetype('DejaVuSans.ttf',15);small=ImageFont.truetype('DejaVuSans.ttf',10)
except OSError:font=small=ImageFont.load_default()
for name in ['36-672368043','50-3235421126','36-1150508477','50-317089695','72-840118659','72-607727843']:
 canvas=Image.new('RGB',(1500,880),'#202829');scale=700/int(name.split('-')[0]);d=ImageDraw.Draw(canvas)
 for col,algorithm in enumerate(['Legacy','Ordered']):
  base=name+'-'+algorithm;root=ET.parse(a.source/(base+'.svg')).getroot();rows=list(csv.DictReader((a.source/(base+'.csv')).open()));x0=col*750+20
  d.text((x0,12),name+' / '+algorithm+' / '+str(len(rows))+' props',font=font,fill='white')
  d.text((x0,34),'CPU plan, NOT Unity | C profile | identical map scale',font=font,fill='white')
  d.text((x0,56),'Green classroom / blue passage / amber node / grey quiet',font=small,fill='white')
  for e in root:
   tag=e.tag.split('}')[-1]
   if tag=='rect' and e.get('width')=='1':
    x=float(e.get('x'));y=float(e.get('y'));d.rectangle((x0+x*scale,90+y*scale,x0+(x+1)*scale,90+(y+1)*scale),fill=e.get('fill'))
   elif tag=='circle':
    x=x0+float(e.get('cx'))*scale;y=90+float(e.get('cy'))*scale;r=max(3,scale*.2);d.ellipse((x-r,y-r,x+r,y+r),fill=e.get('fill'))
   elif tag=='text' and (e.text or '').startswith('Z'):
    d.text((x0+float(e.get('x'))*scale,85+float(e.get('y'))*scale),e.text,font=small,fill='#172328')
  d.text((x0,808),'Red: wall prop / green: blackboard / Z: shared zone ID',font=small,fill='white')
  for suffix in ['.csv','-rejections.txt','-cameras.csv']:shutil.copy(a.source/(base+suffix),a.output/(base+suffix))
 canvas.save(a.output/(name+'-comparison.png'))
for name in ['audit.csv','zones.csv','anchors.csv']:shutil.copy(a.source/name,a.output/name)
