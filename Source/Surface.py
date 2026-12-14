"""Bake original Veil material maps. Python with Pillow and numpy."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
import numpy as np
dest=Path(__file__).resolve().parents[1]/'Surface'
dest.mkdir(exist_ok=True)
w,h=1536,2048
# Half-hull atlas. One pixel is roughly seven millimetres.
def xy(p):return round(p[0]*140),round(1024-p[1]*140)
def lay(base):
 im=Image.new('L',(w//2,h),base);return im,ImageDraw.Draw(im)
color,C=lay(132);height,H=lay(134);rough,R=lay(100);emit,E=lay(0)
def stroke(d,p,t,v):d.line(list(map(xy,p)),fill=v,width=t,joint='curve')
def cut(p,size=4):
 stroke(H,p,size+4,165);stroke(H,p,size,65);stroke(C,p,size+2,173);stroke(C,p,size,54);stroke(R,p,size,184)
def plate(p,v,r):
 t=list(map(xy,p));C.polygon(t,v);R.polygon(t,r);cut(p+[p[0]])
def channel(p):
 stroke(C,p,12,64);stroke(H,p,12,72);stroke(H,p,6,122);stroke(C,p,6,101);stroke(E,p,3,201)
def port(x,z,r):
 for f,v,k in [(1,46,70),(.85,178,175),(.71,87,92),(.45,41,70),(.25,167,132)]:
  q=[(x+r*f*np.cos(i*np.pi/3),z+r*f*np.sin(i*np.pi/3)) for i in range(6)]
  C.polygon(list(map(xy,q)),v);H.polygon(list(map(xy,q)),k)
def rib(x,z,n,dx,dz):
 for i in range(n):
  X=x+dx*i;Z=z+dz*i
  cut([(X,Z),(X+.12,Z-.069),(X+.21,Z-.06)],3)
for pts,c,r in [
 ([(0,6.96),(.37,6.56),(.92,4.76),(.81,4.3),(.38,3.98),(0,4.22)],152,65),
 ([(.31,4.39),(.74,4.55),(1.17,3.82),(1.49,2.56),(.78,1.03),(.49,1.47)],104,87),
 ([(0,2.38),(.46,2.03),(.63,1.25),(.34,.61),(.34,-.32),(0,-.72)],156,90),
 ([(0,-.82),(.42,-.39),(.51,.48),(.99,1.39),(1.48,.44),(1.06,-1.55),(.48,-2.23),(0,-1.96)],118,117),
 ([(.53,-2.38),(1.18,-1.56),(1.55,-1.87),(1.47,-3.49),(.82,-4.12)],164,67),
 ([(.04,-2.42),(.42,-2.7),(.74,-4.14),(.56,-5.38),(.17,-5.83),(.04,-5.79)],99,119),
 ([(1.01,5.7),(1.43,4.64),(2.18,3.57),(2.56,2.54),(2.27,2.69),(1.65,3.42)],159,85),
 ([(1.22,3.41),(1.82,3.79),(2.28,2.31),(2.02,.63),(1.44,1.21)],142,86),
 ([(1.33,.72),(1.85,.33),(2.61,1.7),(2.88,.38),(2.48,-.48),(1.73,-1.34)],111,101),
 ([(1.74,-1.51),(2.52,-.67),(2.88,-.97),(2.34,-2.78),(1.63,-3.41)],147,68),
 ([(1.67,-3.65),(2.69,-2.66),(2.44,-4.37),(2.12,-5.95),(1.75,-4.96)],94,111),
 ([(2.66,2.52),(3.34,.61),(3.07,-.58),(2.69,-.33),(3.02,.44)],168,62),
 ([(3.48,.16),(4.26,-1.91),(3.73,-2.62),(3.11,-2.21),(2.93,-1.18)],140,94),
 ([(2.91,-1.64),(3.82,-2.96),(3.33,-3.36),(2.82,-3.88),(2.61,-2.81)],98,120),
 ([(4.43,-2),(4.74,-3.04),(4.63,-3.88),(4.12,-3.17),(3.91,-2.76)],175,72)
]:plate(pts,c,r)
for q in [[(.14,6.42),(.43,5.71),(.62,4.71),(.95,4.03)],[(.85,3.66),(1.21,2.63),(.64,1.29),(.29,.52),(.28,-.29)],[(.13,-1.14),(.71,-.48),(.73,-.16),(1.11,.61)],[(1.22,-1.8),(.71,-2.5),(.85,-3.4)],[(1.79,3.37),(2.23,2.16),(1.79,1.23)],[(2.76,1.6),(3.11,.53),(2.47,-.91),(2.01,-1.72)],[(3.54,-.58),(3.22,-1.33),(3.75,-2.13),(4.12,-2.36)],[(1.91,-3.79),(2.05,-4.12),(2.09,-5.13)],[(.13,-3.68),(.47,-4.26),(.32,-5.34)]]:channel(q)
for x,z,r in [(.16,.85,.08),(.32,-1.22,.165),(1.23,1.99,.068),(2.46,-1.52,.118),(3.61,-1.63,.087),(2,-3.58,.07),(.3,-3.22,.098),(4.39,-2.83,.072),(1.71,2.62,.084)]:port(x,z,r)
for args in [(.06,1.8,7,.009,-.084),(.6,-.81,6,-.029,-.087),(1.42,.34,8,.036,-.078),(2.09,.11,5,.018,-.082),(3.43,-1.89,6,-.05,-.066),(.84,-2.91,7,.042,-.082),(.19,-4.45,8,0,-.085),(1.85,-4.26,6,0,-.074)]:rib(*args)
rng=np.random.default_rng(47)
def full(im):
 a=np.asarray(im,dtype=np.float32);return np.hstack([a[:,::-1],a])
def grain(n):
 a=Image.fromarray(rng.normal(0,1,(n,n)).astype('f'));return np.array(a.resize((w,h),Image.Resampling.BICUBIC))
def save(x,n):Image.fromarray(np.clip(x,0,255).astype('uint8')).save(dest/(n+'.png'))
fine=grain(1450);cloud=grain(23)*3+grain(120)*1.8
# Longitudinal inlays follow the shoulders and secondary drive vanes.
for path in [[(.62,5.33),(.97,4.47),(1.4,3.5),(1.85,2.49),(1.68,1.92)],[(2.16,2.81),(2.31,1.57),(2.51,.34),(2.35,-.59),(2.31,-1.39)],[(2.14,-2.52),(2.04,-3.43),(2.28,-4.43),(2.3,-5.32)],[(2.76,2.33),(3.41,.39),(4.06,-1.39),(4.49,-2.71)],[(.32,-2.76),(.53,-3.42),(.68,-4.61)],[(.13,2.33),(.28,1.94),(.33,1.63)]]:
 stroke(C,path,20,49);stroke(H,path,18,50);stroke(R,path,17,36)
 stroke(C,path,10,71);stroke(E,path,6,225)
 cut([(x+.089,z) for x,z in path],2)
for sideX,z,size in [(1.24,.24,.16),(.63,-1.31,.19),(1.86,-2.18,.18),(2.9,.5,.13),(3.96,-2.14,.15),(1.3,3.39,.12),(.53,2.71,.09),(1.08,-3.41,.11),(2.16,-4.31,.13)]:
 for i in range(3):
  v=size*(1-i*.26)
  path=[(sideX+v*np.cos(j*np.pi/3),z+1.72*v*np.sin(j*np.pi/3)) for j in range(7)]
  cut(path,2)
  if i==1:stroke(E,path[:4],2,156)
for i in range(18):
 x=.73+i*.196;z=5.66-2*(x-.73)
 for k in range(4):
  dx=.012*k
  cut([(x+dx,z),(x+dx+.05,z-.12)],1)
for x,z in [(1.25,2.44),(.73,.33),(2.69,-1.38),(1.53,-2.91),(3.29,-2.26),(.24,5.98),(1.65,1.65),(.72,-4.62),(2.29,-5.41)]:
 for i in range(5):
  X=x+.049*i;Z=z-.04*i
  path=[(X,Z),(X-.08,Z-.18),(X-.08,Z-.26-(i%2)*.1)]
  cut(path,2)
  if i==2:stroke(E,path,2,203)
# low contrast anisotropic grain and broad iridescent cast
v=full(color)*.86+cloud+fine*1.8
save(np.stack([v*.968+grain(9)*2,v*.959,v*1.008+1],axis=2),'Alloy')
b=full(height.filter(ImageFilter.GaussianBlur(1.3)))+.95*fine
dy,dx=np.gradient(b);d=np.sqrt(dx*dx+dy*dy+34**2)
save(np.stack([127.5-127*dx/d,127.5+127*dy/d,127.5+127*34/d,255+dx*0],axis=2),'Relief')
r=full(rough)
save(np.stack([np.clip(290-1.65*r+cloud*2,35,235),229+1.54*np.minimum(0,b-132),r,236-r+cloud*2+fine*3],axis=2),'Finish')
v=full(emit);save(np.stack([v*.82,v*.65,v],axis=2),'Flux')
