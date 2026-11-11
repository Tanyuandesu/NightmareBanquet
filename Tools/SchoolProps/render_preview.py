from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np,csv,math,shutil,argparse
parser=argparse.ArgumentParser(description='CPU-only geometry preview; requires Unity Gallery CSV export, numpy and Pillow.')
parser.add_argument('--source',type=Path,default=Path('Artifacts/SchoolProps'))
parser.add_argument('--output',type=Path,default=Path('Artifacts/SchoolPropsCPU'))
args=parser.parse_args();src=args.source;dst=args.output;dst.mkdir(parents=True,exist_ok=True)
spec=list(csv.DictReader((src/'specifications.csv').open()));shutil.copy(src/'specifications.csv',dst/'specifications.csv')
kinds=list(dict.fromkeys(r['kind'] for r in spec))
def obj(kind,variant,x):
 r=next(r for r in spec if r['kind']==kind and r['variant']==str(variant) and r['profile']=='C')
 shift=np.array([x,float(r['mountMin']) if r['anchor']=='Wall' else .002,.985 if r['anchor']=='Wall' else 0])
 result=[]
 for q in csv.DictReader((src/f'{kind}-{variant}.csv').open()):
  pts=np.array([[float(q[k+c]) for c in ['x','y','z']] for k in ['a','b','c']])+shift
  result.append((pts,np.array([int(q[c]) for c in ['r','g','b']],float)))
 return result
def quad(a,b,c,d,color):return [(np.array([a,b,c],float),np.array(color,float)),(np.array([a,c,d],float),np.array(color,float))]
def render(items,name):
 W,H=960,540;f=W/(2*math.tan(math.radians(36)))
 yaw=math.radians(8);origin=np.array([-math.sin(yaw)*3.1,.7,-math.cos(yaw)*3.1])
 forward=np.array([math.sin(yaw),0,math.cos(yaw)]);right=np.array([math.cos(yaw),0,-math.sin(yaw)]);basis=np.stack([right,[0,1,0],forward]).T
 faces=quad([-4,0,-2],[-4,0,2],[4,0,2],[4,0,-2],[96,106,99])+quad([-4,0,1],[-4,1.5,1],[4,1.5,1],[4,0,1],[168,174,154])
 for i,(kind,var) in enumerate(items):faces+=obj(kind,var,(i-(len(items)-1)/2)*(1.5 if len(items)==3 else 1.15))
 rgb=np.full((H,W,3),[25,31,29],np.uint8);depth=np.full((H,W),np.inf)
 for pts,col in faces:
  normal=np.cross(pts[1]-pts[0],pts[2]-pts[0]);mag=np.linalg.norm(normal)
  if mag<1e-12:continue
  normal/=mag
  if np.dot(normal,origin-pts[0])<=0:continue
  v=(pts-origin)@basis
  if np.min(v[:,2])<=.03:continue
  screen=np.stack([W/2+f*v[:,0]/v[:,2],H/2-f*v[:,1]/v[:,2]],1)
  xmin=max(0,int(np.floor(screen[:,0].min())));xmax=min(W-1,int(np.ceil(screen[:,0].max())))
  ymin=max(0,int(np.floor(screen[:,1].min())));ymax=min(H-1,int(np.ceil(screen[:,1].max())))
  if xmin>xmax or ymin>ymax:continue
  xx,yy=np.meshgrid(np.arange(xmin,xmax+1)+.5,np.arange(ymin,ymax+1)+.5)
  a,b,c=screen;den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
  if abs(den)<1e-9:continue
  u=((b[1]-c[1])*(xx-c[0])+(c[0]-b[0])*(yy-c[1]))/den
  vv=((c[1]-a[1])*(xx-c[0])+(a[0]-c[0])*(yy-c[1]))/den;w=1-u-vv
  z=1/np.maximum(u/v[0,2]+vv/v[1,2]+w/v[2,2],1e-12);d=depth[ymin:ymax+1,xmin:xmax+1]
  mask=(u>=0)&(vv>=0)&(w>=0)&(z<d)
  color=np.clip(col*(.86+.10*normal[1]-.04*normal[0]),0,255).astype(np.uint8)
  rgb[ymin:ymax+1,xmin:xmax+1][mask]=color;d[mask]=z[mask]
 im=Image.new('RGB',(960,590),'#edf0e8');im.paste(Image.fromarray(rgb),(0,50));dr=ImageDraw.Draw(im)
 try:font=ImageFont.truetype('DejaVuSans.ttf',17)
 except OSError:font=ImageFont.load_default()
 dr.text((12,5),name+' / CPU geometry preview, NOT Unity rendering',font=font,fill='#25372d')
 dr.text((12,28),'C reference | eye 0.70 | wall 1.50 | horizontal FOV 72 | '+('variants 0/1/2' if len(items)==3 else 'isolated gallery vignette'),font=font,fill='#25372d')
 im.save(dst/(name+'.png'));return im
images=[render([(k,0),(k,1),(k,2)],k) for k in kinds]
for name,items in [('Classroom',[('Blackboard',0),('TeacherDesk',1),('StudentDesk',2),('Chair',0)]),('Corridor',[('Lockers',0),('RoomPlate',1),('Clock',2),('Noticeboard',0)]),('Utility',[('Washbasin',0),('HookRack',1),('FireCabinet',2),('Speaker',0)])]:render(items,name)
sheet=Image.new('RGB',(1440,1180),'#edf0e8')
for i,im in enumerate(images):sheet.paste(im.resize((480,295)),(i%3*480,i//3*295))
sheet.save(dst/'overview.png')
print('12 categories and 3 gallery corners rendered.')
