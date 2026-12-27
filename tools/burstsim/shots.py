import sys, numpy as np
from look import frame, sheet
b=dict(np.load(sys.argv[1])); out=sys.argv[2]
fs=[]
for a in sys.argv[3:]:
    i,sun,az=(float(x) for x in a.split(':')); fs.append(frame(b,int(i),560,620,sun_deg=sun,around=az,steps=160,samples=3))
sheet(fs,len(fs) if len(fs)<4 else (len(fs)+1)//2).save(out,quality=92)
