"""Bake local ground occlusion from the stationary, translation-only Mesa GLB."""
from pathlib import Path
import struct
import json
from PIL import Image, ImageDraw, ImageFilter, ImageChops

art = Path(__file__).resolve().parents[1] / 'art'
import sys
battle = '--battle' in sys.argv
data = (art/('battle.glb' if battle else 'mesa.glb')).read_bytes()
length, = struct.unpack_from('<I', data, 12)
doc = json.loads(data[20:20+length])
size = 2048
ppm = size / 32
# Height cutoff, diffusion radius in metres, strength.
bands = [(.105,.052,.44), (.45,.155,.27), (1.45,.435,.22), (3.1,.94,.13)]
masks = [Image.new('L',(size,size)) for _ in bands]
pens = [ImageDraw.Draw(mask) for mask in masks]

def project(index, parent=(0,0,0)):
    node = doc['nodes'][index]
    if node['name'] in ('Guard','Guide','Traveler','Settler','Bandit','Raider'):
        return
    x,y,z = origin = tuple(a+b for a,b in zip(parent,node['translation']))
    for child in node.get('children',[]):
        project(child, origin)
    if 'mesh' not in node:return
    for part in doc['meshes'][node['mesh']]['primitives']:
        pos = doc['accessors'][part['attributes']['POSITION']]
        offset = 28+length+doc['bufferViews'][pos['bufferView']]['byteOffset']
        for i in range(0,pos['count'],3):
            tri = struct.unpack_from('<9f', data, offset+i*12)
            height = y+sum(tri[1::3])/3
            points = [((a+x+16)*ppm,(b+z+16)*ppm) for a,b in zip(tri[::3],tri[2::3])]
            for pen,(limit,_,_) in zip(pens,bands):
                if height <= limit:
                    pen.polygon(points,255)

for root in doc['scenes'][0]['nodes']:
    project(root)
result = Image.new('L',(size,size))
for mask,(_,radius,strength) in zip(masks,bands):
    soft = mask.filter(ImageFilter.GaussianBlur(radius*ppm))
    result = ImageChops.add(result,soft.point(lambda v:v*strength))
result.save(art/('battle_contact.png' if battle else 'contact.png'))
