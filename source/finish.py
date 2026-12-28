"""Smooth adjoining faces while retaining hard edges at joinery and hems."""
from math import sqrt
from collections import defaultdict
from random import Random
from PIL import Image,ImageChops

def soften(rows,name):
    cliff = name == 'Canyon'
    groups = defaultdict(list)
    for i,v in enumerate(rows):
        groups[tuple(round(x,5) for x in v[:3])].append(i)
    for group in groups.values():
        distinct = {rows[i][3:6]:rows[i][6:] for i in group}
        if len(distinct)<2:continue
        mapping={}
        for n in distinct:
            blend=[(*other,*rgb) for other,rgb in distinct.items()
                   if sum(a*b for a,b in zip(n,other)) > (-.14 if cliff else .24)]
            x,y,z,r,g,b=map(sum,zip(*blend))
            length=sqrt(x*x+y*y+z*z)
            mapping[n]=(x/length,y/length,z/length,r/len(blend),g/len(blend),b/len(blend))
        for i in group:
            v=rows[i]
            rows[i]=(*v[:3],*mapping[v[3:6]])

def stone_grain():
    # Periodic multiscale grain with continuous edges for triplanar mapping.
    rng=Random(601)
    out=Image.new('L',(512,512),128)
    for size,weight in [(5,.18),(11,.19),(25,.18),(54,.16),(121,.15),(250,.16),(512,.19)]:
        a=Image.frombytes('L',(size,size),rng.randbytes(size*size))
        tile=Image.new('L',(size*3,size*3))
        for y in range(3):
            for x in range(3):tile.paste(a,(x*size,y*size))
        noise=tile.resize((1536,1536),Image.Resampling.BICUBIC).crop((512,512,1024,1024))
        out=ImageChops.add(out,noise.point(lambda v:128+weight*(v-128)),1,-128)
    out.save('grain.png')
