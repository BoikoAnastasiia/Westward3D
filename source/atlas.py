"""Render the design map. Pass a cache directory for Natural Earth GeoJSON."""
import json,sys,math,random,urllib.request
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from math import sin,cos,radians,sqrt
cache=Path(sys.argv[1])
cache.mkdir(exist_ok=True,parents=True)
def data(layer):
    p=cache/(layer+'.json')
    name='10m_rivers_lake_centerlines' if layer=='rivers10' else '50m_'+layer
    if not p.exists():
        urllib.request.urlretrieve('https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_'+name+'.geojson',p)
    return json.loads(p.read_bytes())['features']
S=2
W,H=1900,1330
im=Image.new('RGB',(W*S,H*S),'#ece0c6')
d=ImageDraw.Draw(im)
def pt(x,y):return round(S*x),round(S*y)
def line(a,c,w):d.line([pt(*p) for p in a],fill=c,width=round(S*w),joint='curve')
def box(a,b,c):d.rectangle([pt(*a),pt(*b)],fill=c)
def dot(x,y,r,c):d.ellipse([pt(x-r,y-r),pt(x+r,y+r)],fill=c)
fonts=Path('/System/Library/Fonts/Supplemental')
def text(x,y,t,size,color,face='Arial',anchor='mm',halo=0,bg='#f6e8cd'):
    font=ImageFont.truetype(str(fonts/(face+'.ttf')),size*S)
    d.text(pt(x,y),t,font=font,anchor=anchor,fill=color,stroke_width=round(S*halo),stroke_fill=bg)
ink='#362722';paper='#f6e8cd';water='#b9d1cf';muted='#79644e'
a,b=map(radians,(29.5,45.5))
n=(sin(a)+sin(b))/2
C=cos(a)**2+2*n*sin(a)
def project(p):
    lon,lat=p[:2]
    rho=sqrt(C-2*n*sin(radians(lat)))/n
    th=n*radians(lon+96)
    return rho*sin(th),rho*cos(th)
states=[x for x in data('admin_1_states_provinces') if x['properties']['adm0_a3']=='USA' and x['properties']['postal'] not in ['AK','HI']]
def rings(f):
    g=f['geometry']
    for p in g['coordinates'] if g['type']=='MultiPolygon' else [g['coordinates']]:
        yield p[0]
xs,ys=zip(*(project(p) for f in states for r in rings(f) for p in r))
scale=min(1730/(max(xs)-min(xs)),991/(max(ys)-min(ys)))
def xy(p):
    x,y=project(p)
    return 950+(x-(max(xs)+min(xs))/2)*scale,622+(y-(max(ys)+min(ys))/2)*scale
def geo(f,c,edge):
    for r in rings(f):
        if not any(-135<x<-55 and 14<y<60 for x,y in r):continue
        d.polygon([pt(*xy(p)) for p in r],fill=c,outline=edge,width=2)
box((0,0),(W,H),water)
for f in data('admin_0_countries'):
    if f['properties']['ADM0_A3'] in ['CAN','MEX','CUB','BHS']:geo(f,'#dfd6bf','#b0aa97')
for f in states:geo(f,paper,'#bba98b')
for f in data('lakes'):geo(f,water,'#98baba')
rivers={}
for f in data('rivers10'):
    name=f['properties']['name']
    if name not in ['Missouri','Mississippi','Arkansas','Columbia','Ohio','Platte','North Platte','South Platte','Rio Grande','Hudson','Colorado','Kansas','Snake','Sacramento','Humboldt','Tennessee','Red','Yellowstone']:continue
    g=f['geometry']
    for r in g['coordinates'] if g['type']=='MultiLineString' else [g['coordinates']]:
        if not any(-130<x<-70 and 26<y<49 for x,y in r):continue
        line([xy(p) for p in r],'#79a8ae',2.4 if name in ['Mississippi','Missouri'] else 1.65)
random.seed(54)
for ridge in [[(-115,49),(-113,47),(-114,45),(-111,44),(-109,43),(-107,41),(-106,39),(-106,36),(-106,34)],[(-121.5,41),(-120,39),(-118.4,36)],[(-121.5,48.8),(-121.5,45),(-122,42)],[(-84,35),(-81,37),(-78,40),(-76,42)]]:
    for start,end in zip(ridge,ridge[1:]):
        x0,y0=xy(start);x1,y1=xy(end)
        for i in range(15):
            t=random.random()
            x=x0+(x1-x0)*t+random.uniform(-16,16);y=y0+(y1-y0)*t+random.uniform(-9,9)
            h=random.uniform(6,15)
            d.polygon([pt(x-h,y),pt(x,y-h),pt(x+h*.85,y)],fill='#d1b893')
            d.polygon([pt(x-h,y),pt(x,y-h),pt(x-h*.35,y)],fill='#b79a78')
def label(p,t,size=17,c='#9e8869',font='Arial Bold'):
    text(*xy(p),t,size,c,font)
for lon,lat,t in [(-120,47.5,'ВАШИНГТОН'),(-120,43.5,'ОРЕГОН'),(-110,47.4,'МОНТАНА'),(-100,47.4,'СЕВ. ДАКОТА'),(-100,45.05,'ЮЖ. ДАКОТА'),(-105.4,44.8,'ВАЙОМИНГ'),(-99,42.4,'НЕБРАСКА'),(-105,38.97,'КОЛОРАДО'),(-99,37.3,''),(-97,35,'ОКЛАХОМА'),(-100,31.8,'ТЕХАС'),(-112,34,'АРИЗОНА'),(-106,33.2,'НЬЮ-МЕКСИКО'),(-116.6,36.65,'НЕВАДА'),(-111.4,38.4,'ЮТА'),(-92,34.8,'АРКАНЗАС'),(-86.5,32.6,'АЛАБАМА'),(-83,32.8,'ДЖОРДЖИЯ'),(-81,27.7,'ФЛОРИДА'),(-86,36,'ТЕННЕССИ'),(-84.7,37.6,'КЕНТУККИ'),(-93.7,46.6,'МИННЕСОТА'),(-89.5,44.7,'ВИСКОНСИН'),(-81,35.6,'СЕВ. КАРОЛИНА'),(-92,37.11,'МИССУРИ')]:
    label((lon,lat),t,14)
for p,t in [((-132,37),'Тихий океан'),((-72,32),'Атлантический океан'),((-89,26.4),'Мексиканский залив')]:
    label(p,t,24,'#537f86','Georgia Italic')
label((-102,50.4),'К А Н А Д А',19)
label((-107,28.5),'М Е К С И К А',19)
label((-118.6,35.6),'КАЛИФОРНИЯ',14)
label((-89,47.5),'Великие озёра',17,'#487780','Georgia Italic')
label((-106.3,46.65),'Скалистые горы',17,'#91714f','Georgia Italic')
label((-100.4,43.7),'Великие равнины',16,'#91714f','Georgia Italic')
P={'ny':(-74,40.71),'no':(-90.07,29.95),'stl':(-90.2,38.63),'ind':(-94.42,39.09),'sj':(-94.85,39.77),'k':(-99,40.65),'lar':(-104.55,42.2),'sp':(-108.93,42.37),'hall':(-112.65,43.02),'raft':(-113.42,42.55),'or':(-122.61,45.36),'ca':(-121.47,38.57),'sl':(-111.89,40.76),'sf':(-105.94,35.69),'ia':(-91.53,41.66),'om':(-95.96,41.32),'un':(-105.01,35.9),'bent':(-103.43,38.04),'hood':(-121.7,45.3),'reno':(-118.58,39.95),'dalles':(-121.18,45.6)}
west='#67402d';oreg='#096c58';cali='#b44626';reserve='#81648a';feed='#3e6775'
def dash(points,c,width,on,off):
    left=on;show=True
    for (x,y),(xx,yy) in zip(points,points[1:]):
        dist=math.hypot(xx-x,yy-y)
        if not dist:continue
        dx,dy=(xx-x)/dist,(yy-y)/dist
        while dist>.0001:
            a=min(dist,left)
            if show:line([(x,y),(x+a*dx,y+a*dy)],c,width)
            x+=a*dx;y+=a*dy;dist-=a;left-=a
            if left<.0001:show=not show;left=on if show else off
def route(seq,c,w=7,pattern=None):
    pts=[xy(P[p] if isinstance(p,str) else p) for p in seq]
    line(pts,paper,w+3)
    if pattern:dash(pts,c,w,*pattern)
    else:line(pts,c,w)
route(['no',(-91.2,30.5),(-91.4,31.6),(-91,32.4),(-91.15,33.5),(-90.08,35.15),(-89.55,36.48),(-89.15,37.1),(-90.2,38.1),'stl',(-91.2,38.65),(-92.2,38.58),(-92.95,39.2),(-93.5,39.23),'ind'],feed,4,(8,6))
route(['ny',(-73.75,42.65),(-76.15,43.04),(-79,43.1),(-83,42.33),(-85.6,42.29),(-87.63,41.87),(-91.1,40.8),(-93.23,39.75),'sj'],feed,4,(8,6))
route(['ind',(-96.49,38.66),(-98.93,38.35),(-100,37.75),'bent',(-104.5,37), 'un','sf'],reserve,5,(13,6))
route(['ia',(-93.6,41.58),'om',(-97.4,41.43),(-99.1,40.85),(-100.8,41.2),(-103.4,41.82),'lar',(-106.3,42.84),'sp',(-110.39,41.32),(-111.42,40.95),'sl'],reserve,5,(13,6))
route(['ind',(-95.7,39.05),(-96.65,39.85),(-97.6,40.2),'k'],west)
route(['sj',(-96.65,39.85)],west)
route(['k',(-100.75,41.13),(-102.2,41.32),(-103.6,41.87),'lar',(-106.3,42.84),(-107.5,42.48),'sp',(-109.85,41.86),(-110.38,41.32),(-111.35,41.95),(-111.6,42.66),'hall','raft'],west)
route(['raft',(-114.8,42.8),(-115.5,43.04),(-116.98,43.8),(-117.8,44.77),(-118.8,45.66),'dalles','hood','or'],oreg)
route(['raft',(-113.7,42.08),(-114.45,41.98),(-115.8,40.84),(-117.75,40.98),'reno',(-118.8,39.43),(-119.8,39.04),(-119.99,38.69),(-120.8,38.73),'ca'],cali)
for k in P:
    x,y=xy(P[k])
    c={'ny':feed,'no':feed,'or':oreg,'ca':cali,'sf':reserve,'sl':reserve,'ia':reserve,'bent':reserve,'un':reserve,'stl':feed}.get(k,west)
    r=9 if k in ['ny','no','or','ca','sf','sl'] else 5
    dot(x,y,r+2,paper);dot(x,y,r,c);dot(x,y,r*.44,paper)
def tag(k,t,dx,dy,size=17,c=ink):
    x,y=xy(P[k]);xx=x+dx;yy=y+dy
    if abs(dy)>18 or abs(dx)>20:line([(x,y+(-7 if dy<0 else 7)),(xx,yy),(xx+(5 if dx>0 else -5),yy)],c,1.3)
    text(xx+(8 if dx>0 else -8),yy,t,size,c,'Arial Bold','lm' if dx>0 else 'rm',2.5)
tag('or','Орегон-Сити',8,-27,24,oreg)
tag('ca','Сакраменто',7,32,24,cali)
tag('sf','Санта-Фе',10,27,22,reserve)
tag('sl','Солт-Лейк-Сити',9,32,20,reserve)
tag('ny','Нью-Йорк',8,20,23,feed)
tag('no','Новый Орлеан',10,21,23,feed)
tag('stl','Сент-Луис',17,12,17,feed)
tag('ind','Индепенденс',12,33)
tag('sj','Сент-Джозеф',9,-42)
tag('ia','Айова-Сити',17,-38,17,reserve)
tag('k','Платт',-8,43,16,feed)
tag('lar','Форт Ларами',9,66)
tag('sp','Саут-Пасс',7,-31,16)
tag('raft','р. Рафт',-12,65,16)
tag('hall','Форт Холл',5,-39,16)
tag('bent','Форт Бента',14,25,16,reserve)
label((-88.5,34.2),'Миссисипи',17,feed,'Georgia Italic')
box((0,0),(W,108),ink)
text(60,52,'Путь на Запад',45,'#ffdea1','Georgia Bold','lm')
text(496,57,'Пути переселенцев и торговых караванов',29,'#fff2d5','Georgia','lm')
text(1838,55,'США    /    1820 – 1880',24,'#efc88d','Arial Bold','rm')
box((0,1145),(W,H),'#fff3da')
line([(0,1145),(W,1145)],'#98784e',3)
for i,(c,t) in enumerate([(feed,'Подъезд к каравану'),(west,'Общая дорога'),(oreg,'Орегон'),(cali,'Калифорния'),(reserve,'Юта и Санта-Фе • резерв')]):
    x=[58,451,808,1070,1410][i];l=[(x,1202),(x+65,1202)]
    if i in (0,4):dash(l,c,5,10,5)
    else:line(l,c,8)
    text(x+80,1202,t,23,ink,'Arial Bold','lm')
text(58,1264,'Схема по опорным точкам. Границы 48 смежных штатов показаны для ориентации по современной карте.',21,ink,'Arial','lm')
text(58,1300,'По данным Natural Earth, National Park Service и BYU Studies. Общие участки дорог показаны одной линией.',18,muted,'Arial','lm')
im.resize((W,H),Image.Resampling.LANCZOS).save(Path(__file__).resolve().parents[1]/'design'/'WESTWARD.png')
