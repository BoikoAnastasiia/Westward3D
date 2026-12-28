"""Rebuild the original Canyon meshes and painted textures with Python 3 and Pillow.
Coordinates in metres, Z up. Each named part retains its own local pivot."""
from math import *
from random import seed,uniform as U,choice as pick,random as R
import struct,json,os
from PIL import Image,ImageDraw,ImageFilter
os.chdir(os.path.dirname(os.path.abspath(__file__))+'/../art')
import sys, random
battle = "--battle" in sys.argv
soft = battle or "--soft" in sys.argv
seed(815)
nodes=[]; data=bytearray(); views=[]; acc=[]; meshes=[]
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def mul(a,s):return tuple(x*s for x in a)
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(a):return mul(a,1/sqrt(sum(x*x for x in a)))
def xyz(a):return (a[0],a[2],-a[1])
def node(name,pos=(0,0,0),parent=None):
    global current
    current=len(nodes)
    nodes.append(dict(name=name,translation=xyz(pos),verts=[],children=[]))
    if parent!=None:nodes[parent]['children'].append(current)
    return current
def tint(c,f):return tuple(min(255,max(0,int(v*f))) for v in (bytes.fromhex(c) if isinstance(c,str) else c))
def face(ps,c):
    tag=0
    if isinstance(c,str) and ':' in c:
        c,tag=c.split(':')
        tag=int(tag)
    if soft and nodes[current]['name'].startswith(('Guide','Guard','Bandit','Raider','Miner','Traveler','Settler','Horse','Ear','Eye','Neck','Dock','Tail')):
        nodes[current].setdefault('tags',[]).extend([(tag,0)]*(3*(len(ps)-2)))
    normal=xyz(unit(cross(sub(ps[1],ps[0]),sub(ps[2],ps[0]))))
    col=tuple((v/255.)**2.2 for v in tint(c,U(.973,1.027)))
    for i in range(2,len(ps)):
        for p in (ps[0],ps[i-1],ps[i]):nodes[current]['verts'].append((*xyz(p),*normal,*col))
def bridge(a,b,c):
    for i in range(len(a)):face([a[i-1],a[i],b[i],b[i-1]],c)
def lathe(p,profile,c,n=12):
    if soft and n>=10:n=max(n,20)
    # height, width radius, depth radius, optional horizontal offsets
    for j,row in enumerate(profile):
        z,w,h,x,y=(*row,0,0)[:5]
        ring=[add(p,(x+w*cos(i*tau/n),y+h*sin(i*tau/n),z)) for i in range(n)]
        color=c if isinstance(c,str) or isinstance(c,tuple) else c[max(0,j-1)]
        if j:bridge(prev,ring,color)
        else:face(ring[::-1],color)
        prev=ring
    face(prev,color)
def blob(p,w,h,d,c,n=10):
    if soft and max(w,h,d)>.09:
        lathe(p,[(d*sin(a),w*cos(a),h*cos(a)) for a in (i*pi/14 for i in range(-6,7))],c,20)
        return
    lathe(p,[(d*sin(a),w*cos(a),h*cos(a)) for a in [-1.4,-.79,-.23,.32,.88,1.4]],c,n)
def rod(a,b,r,c,s=None,n=8):
    if soft and r>.05:n=max(n,16)
    v=unit(sub(b,a));u=unit(cross(v,(0,0,1) if abs(v[2])<.9 else (0,1,0)));w=cross(v,u)
    def loop(p,r):return [add(p,add(mul(u,r*cos(i*tau/n)),mul(w,r*sin(i*tau/n)))) for i in range(n)]
    l=loop(a,r);h=loop(b,s or r);bridge(l,h,c);face(l[::-1],c);face(h,c)
def box(p,w,d,h,c):
    a,b=w/2,d/2
    if soft:
        # Rounded bevel along each edge of timber and crates.
        e=min(.018,min(w,d,h)*.18)
        for j,(z,t) in enumerate([(-h/2,.8),(-h/2+e,0),(h/2-e,0),(h/2,.8)]):
            ring=[]
            for k,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
                for i in range(4):
                    angle=k*pi/2+i*pi/6
                    ring.append(add(p,(sx*(a-e)+e*(1-t)*cos(angle),sy*(b-e)+e*(1-t)*sin(angle),z)))
            if j:bridge(prev,ring,c)
            else:face(ring[::-1],c)
            prev=ring
        face(prev,c)
        return
    rings=[[add(p,(x,y,z)) for x,y in [(-a,-b),(a,-b),(a,b),(-a,b)]] for z in [-h/2,h/2]]
    bridge(*rings,c);face(rings[0][::-1],c);face(rings[1],c)
def hoop(p,r,t,c,axis=1,n=32):
    def at(i):
        x,z=r*cos(i*tau/n),r*sin(i*tau/n)
        return add(p,(x,0,z) if axis else (x,z,0))
    for i in range(n):rod(at(i),at(i+1),t,c,n=6)
iron='403337'; leather='57332b'; gold='d59951'; red='883c29'; oak='ae6139'; bone='f3d9ac'; coal='31242a'
def crate(p,w=.65):
    box(p,w,.51,.45,'744428')
    for s in [-1,1]:
        for i in range(5):box(add(p,((i-2)*w/5,.26*s,0)),w/5-.009,.03,.43,pick([oak,'b17649','c68b56']))
        for z in [-.2,.2]:box(add(p,(0,.28*s,z)),w+.04,.04,.05,'d79d61')
        for x in [-1,1]:box(add(p,(x*w*.46,.288*s,0)),.05,.04,.44,'cd9059')
    for j in range(5):box(add(p,(0,.105*(j-2),.23)),w,.099,.025,'bd8050')
def barrel(p):
    lathe(p,[(0,.245,.245),(.36,.29,.29),(.71,.25,.25)],'975533',16)
    for z,r in [(.05,.256),(.2,.276),(.53,.276),(.68,.255)]:hoop(add(p,(0,0,z)),r,.021,iron,0,16)
    for i in range(12):
        t=tau*i/12
        for z in [0,.71]:rod(add(p,(.25*cos(t),.25*sin(t),z)),add(p,(.29*cos(t),.29*sin(t),.36)),.006,leather)
wagon=node('Wagon',(1,2,0))
box((0,0,.91),3.7,1.57,.18,leather)
for s in [-1,1]:
    box((0,.63*s,.72),3.81,.12,.19,red)
    for i in range(4):box((0,s*.789,1.058+i*.144),3.74,.083,.138,[red,'99432c','a34b30','803729'][i])
    for x in [-1.8,-1.15,-.48,.27,.98,1.8]:
        box((x,s*.85,1.25),.082,.064,.75,leather)
        for z in [1.01,1.5]:blob((x,.89*s,z),.019,.015,.019,gold,6)
    box((0,.84*s,1.61),3.94,.13,.084,'b55b33')
    for i in range(2 if s<0 else 4):box((s*1.85,0,1.06+i*.144),.09,1.6,.137,red)
    if not soft:rod((-1.4,.74*s,.74),(-5.41,.74*s,.94),.055,oak,.037)
if soft:
    rod((-1.4,0,.74),(-5.14,0,1.1),.065,oak,.048)
    rod((-3.19,-1.11,1.014),(-3.19,1.11,1.014),.049,oak)
    rod((-3.19,0,.88),(-3.19,0,1.03),.058,iron)
for x,r in [(-1.22,.56),(1.2,.735)]:
    rod((x,-1.15,r),(x,1.15,r),.092,iron)
    for side in [-1,1]:
        node('Wheel'+str(len(nodes)),(x,side*1.018,r),wagon)
        hoop((0,0,0),r-.05,.057,red)
        hoop((0,0,0),r-.006,.029,iron)
        for s in [-1,1]:hoop((0,s*.044,0),r-.045,.012,'ca8150')
        for i in range(14):rod((0,0,0),((r-.07)*cos(tau*i/14),0,(r-.07)*sin(tau*i/14)),.034,oak,.02)
        rod((0,-.16,0),(0,.16,0),.115,red)
        rod((0,-.17,0),(0,.17,0),.073,iron)
        rod((0,-.18,0),(0,.18,0),.032,gold)
node('Canvas',(0,0,0),wagon)
def arch(x,a,r):
    return (x,r*cos(a),1.6+(r+.26)*sin(a)**.68)
for j in range(6):
    for k in range(6):
        x=-1.98+(6*j+k)*.11
        d=.029*sin(pi*k/6)
        c=['cd9e71','ecd1ab','efd3ad','f2d8af','eac89e','ddba91'][k]
        if soft:c=['d0ad82','e3c697','e9cfa7','ebd3af','e6cba3','dcbb93'][k]
        for i in range(22):
            a=pi*i/22;b=pi*(i+1)/22
            face([arch(x,a,.91+d),arch(x,b,.91+d),arch(x+.11,b,.91+.029*sin(pi*(k+1)/6)),arch(x+.11,a,.91+.029*sin(pi*(k+1)/6))],c)
for x in [-1.98,1.98]:
    for i in range(22):rod(arch(x,pi*i/22,.91),arch(x,pi*(i+1)/22,.91),.032,bone)
    for s in [-1,1]:rod((x,s*.87,1.6),(x,s*.74,1.16),.017,gold)
barrel((-1.47,-.35,1));crate((-1.52,.34,1.28))
for s in [-1,1]:
    rod((1.56,s*.88,1.58),(1.56,s*1.02,1.3),.028,leather)
    blob((1.56,s*1.02,1.23),.19,.13,.245,'bf8856')
for idx,y in enumerate([1.32,2.68]):
    body=['a54f26','713622'][idx]
    horse=node(['Horse_A','Horse_B'][idx],(-3.43,y,0))
    if soft:
        from horses import build
        build(globals(),idx,horse)
        continue
    blob((0,0,1.14),.88,.327,.402,body,16)
    for x in [-.51,.53]:
        blob((x,0,1.16),.38,.33,.447,body)
        for s in [-1,1]:
            a=(x,s*.192,1.22);b=(x+(.17 if x>0 else -.05)+s*.084,s*.216,.59)
            d=(x+s*.165,s*.223,.17)
            rod(a,b,.148,body,.073);blob(b,.085,.081,.09,body)
            rod(b,d,.066,leather,.045);blob(d,.067,.06,.073,coal)
            rod(add(d,(-.065,0,-.165)),d,.088,coal,.048)
    rod((.78,0,1.39),(1,.02,.69),.087,coal,.123)
    rod((1,.02,.69),(1.06,0,.24),.123,coal,.032)
    node('Neck'+str(idx),(-.53,0,1.28),horse)
    rod((0,0,0),(-.48,0,.691),.317,body,.156,12)
    rod((.217,0,.216),(-.39,0,.83),.09,coal,.068)
    blob((-.565,0,.646),.223,.169,.207,body)
    rod((-.602,0,.708),(-.973,0,.318),.167,body,.114)
    blob((-.966,0,.308),.148,.123,.119,'523335')
    rod((-.754,0,.693),(-1.04,0,.411),.031,'edca98',.02)
    for s in [-1,1]:
        rod((-.49,s*.089,.773),(-.56,s*.114,1.024),.063,body,.012)
        blob((-.68,s*.151,.665),.044,.023,.039,coal)
        blob((-.694,s*.172,.677),.009,.008,.009,bone,6)
        rod((-.47,s*.14,.786),(-.927,s*.136,.256),.024,leather)
        rod((-.943,s*.121,.28),(.36,s*.36,-.16),.014,coal)
        rod((.36,s*.36,-.16),(1.19,s*.31,-.018),.015,coal)
        blob((-.761,s*.167,.46),.037,.018,.036,gold)
    rod((-.948,-.135,.391),(-.948,.135,.391),.023,leather)
    current=horse
    for x in [-.51,.03]:
        for i in range(24):
            def strap(a):return (x+.118*cos(a),.345*sin(a),1.145+.46*cos(a))
            rod(strap(i*tau/24),strap((i+1)*tau/24),.041,coal)
    for s in [-1,1]:
        rod((-.68,s*.33,1.09),(.84,s*.31,1.12),.03,leather)
        box((-.49,s*.375,1.104),.075,.022,.09,gold)
# Costumes and joint pivots. Faces look down the local negative Y axis.
for k,(name,pos,jacket,hat,skin) in enumerate([
    ('Guide',(-2,-3,0),'353342','f5d6a0','b87149'),('Guard',(3,-1,0),'634339','633922','975336'),
    ('Settler',(-2,-1,0),'f1d4a3','63351f','cc855b'),('Traveler',(1,-3,0),'a13722','8d552f','c07c52')]):
    if battle:
        name,pos,jacket,hat,skin=[
            ('Guide',(-4,-3,0),'344956','f5d6a0','b87149'),
            ('Guard',(1,-4,0),'385859','614334','975336'),
            ('Bandit',(-3,3,0),'7c3228','302227','c99163'),
            ('Raider',(3,3,0),'a13722','8d552f','c07c52')][k]
        if k==2:k=1
    root=node(name,pos)
    female=k==2
    trousers=['423338','554038','354659','70513c'][k]
    if soft:
        from wardrobe import costume
        costume(globals(),k,name,root,jacket,hat,skin,trousers)
        continue
    lathe((0,0,0),[(.805,.215,.159),(.98,.173,.129),(1.215,.218,.153),(1.37,.26,.135),(1.443,.105,.093)],jacket)
    if k==0 or female:
        lathe((0,0,0),[(.116 if female else .51,.399 if female else .294,.332 if female else .239),(.83,.22,.167),(.993,.177,.14)],trousers if female else jacket,16)
    lathe((0,0,0),[(.928,.202,.155),(1.001,.188,.144)],leather)
    box((0,-.153,.966),.093,.025,.059,gold)
    for z in [1.078,1.177,1.266]:blob((.021,-.156,z),.014,.011,.014,gold,6)
    if k in [1,3]:
        for s in [-1,1]:rod((s*.115,-.119,.99),(s*.157,-.116,1.39),.024,leather)
    if k==1:rod((-.316,.18,.62),(.356,.18,1.81),.035,iron,.019);rod((-.32,.18,.61),(.019,.18,1.213),.068,oak,.037)
    for s in [-1,1]:
        side='L' if s<0 else 'R'
        node(name+'Leg'+side,(s*.109,0,.852),root)
        rod((0,0,0),(s*.012,0,-.416),.109,trousers,.083)
        rod((s*.012,0,-.415),(s*.027,.014,-.763),.088,trousers,.06)
        rod((s*.026,0,-.534),(s*.027,0,-.777),.088,leather,.072)
        blob((s*.026,-.058,-.779),.087,.162,.076,'432a26')
        node(name+'Arm'+side,(s*.217,0,1.313),root)
        blob((0,0,0),.09,.098,.095,jacket)
        rod((0,0,0),(s*.086,.036,-.289),.095,jacket,.074)
        elbow=(s*.086,.036,-.289)
        wrist=(s*.067,-.124,-.518)
        if female or (k==0 and s==1):wrist=(-s*.129,-.208,-.201)
        if k==1 and s<0:wrist=(-s*.117,-.122,-.399)
        rod(elbow,wrist,.079,jacket,.059)
        delta=unit(sub(wrist,elbow))
        hand=add(wrist,mul(delta,.058))
        blob(hand,.062,.07,.078,skin)
        rod(add(wrist,mul(delta,-.032)),wrist,.065,leather)
        if female and s<0:
            rod(add(hand,(.06,-.06,-.023)),add(hand,(.06,-.06,.105)),.064,iron)
            hoop(add(hand,(.06,-.06,.105)),.064,.009,bone,0,12)
        if k==0 and s==1:
            rod(add(hand,(0,-.046,-1.13)),add(hand,(0,-.046,.134)),.022,oak,.032)
    current=root
    rod((0,0,1.375),(0,0,1.55),.091,skin)
    scarf=['b8341b','bb864f','784635','482824'][k]
    blob((0,0,1.423),.156,.155,.066,scarf)
    rod((0,-.121,1.427),(.036,-.183,1.26),.086,scarf,.009)
    lathe((0,-.018,1.63),[(-.154,.071,.089,0,-.026),(-.077,.125,.129),(.081,.138,.152),(.168,.103,.119)],skin)
    blob((0,.048,1.71),.155,.141,.15,coal)
    blob((0,-.152,1.603),.032,.043,.039,skin)
    for s in [-1,1]:
        blob((s*.054,-.154,1.649),.018,.009,.012,coal,6)
        rod((s*.026,-.163,1.677),(s*.094,-.132,1.682),.012,coal)
        blob((s*.133,0,1.609),.029,.026,.046,skin)
    if female:
        blob((0,.177,1.631),.119,.106,.114,'472822')
        for side in (-1,1):
            blob((side*.127,.015,1.69),.047,.125,.095,'56301e')
        blob((0,-.067,1.771),.144,.113,.055,'63381f')
        blob((0,.019,1.776),.161,.163,.089,'583222')
    else:
        blob((0,-.069,1.51),.124,.113,.087 if k==1 else .043,coal)
        blob((0,-.161,1.551),.084,.034,.026,coal)
        lathe((0,0,0),[(1.712,.309,.291),(1.739,.322,.296),(1.759,.183,.185),(1.889,.142,.156),(1.906,.105,.125)],hat,24)
        rod((0,0,1.754),(0,0,1.799),.19,leather,.177,20)
if battle:
    worker=node('Miner',(-1,3,0))
    costume(globals(),3,'Miner',worker,'e3c28d','bd9159','af704e','554638')
node('Camp',(0,-1.22,0))
for i in range(13):
    a=tau*i/13;blob((.48*cos(a),.48*sin(a),.071),.133,.118,U(.091,.157),pick(['905b45','b77855','835447']),6)
for i in range(6):
    a=tau*i/6;rod((.39*cos(a),.39*sin(a),.075),(0,0,.24),.078,leather)
for i in range(3):rod((.667*cos(tau*i/3),.667*sin(tau*i/3),0),(0,0,1.261),.029,leather)
rod((0,0,1.246),(0,0,.837),.011,iron)
lathe((0,0,0),[(.569,.112,.112),(.643,.209,.209),(.793,.221,.221),(.85,.193,.193)],coal)
hoop((0,0,.85),.2,.018,'775247',0,20)
if soft:node('Crate',(0,-1.22,0))
crate((2.87,-1.52,.244))
if soft:node('Water',(0,-1.22,0))
barrel((3.57,-1.04,0))
if soft:node('Roll',(0,-1.22,0))
rod((1.52,-2.16,.193),(2.43,-2.16,.193),.185,'b5885d',n=16)
for x in [1.71,2.24]:rod((x,-2.16,.193),(x+.045,-2.16,.193),.193,leather,n=16)
if soft:seed(9471)
node('Canyon')
def rock(x,y,r,h):
    if y < -4:h *= .57
    n=pick([6,7,8]);outline=[(r*U(.82,1.2)*cos(i*tau/n),r*U(.73,1.12)*sin(i*tau/n)) for i in range(n)]
    if soft:
        # Cut each sharp corner to round the sandstone silhouette.
        for _ in range(2):
            outline=[add(mul(outline[i-1],1-t),mul(p,t)) for i,p in enumerate(outline) for t in (.215,.785)]
        slope=U(-.24,.24)
        tone=U(.81,1.08)
        for j,(scale,z,col) in enumerate([(1,-.12,'955444'),(.94,.16,'ac664f'),(.87,.41,'ac614a'),(.83,.57,'b66a52'),(.8,.68,'ad614a'),(.75,.8,'b8694b'),(.67,.89,'c87953'),(.55,.957,'d0845d'),(.38,.99,'db9064'),(.18,1,'df9b75')]):
            ring=[(x+a*scale*(1+.06*sin(b*3+z*6))+z*r*(.11+.54*slope),y+b*scale*(1+.055*cos(a*3+z*4)),h*(z+scale*(slope*a/r+.06*b/r+.052*sin(a/r*4+b/r*3)))) for a,b in outline]
            if j:bridge(prev,ring,tint(col,tone))
            prev=ring
        state=random.getstate()
        summit=(x+r*(.11+.54*slope),y,h*1.006)
        for k in range(len(prev)):
            face([prev[k-1],prev[k],summit],tint('df9b75',tone))
        random.setstate(state)
        R()
        return
    tone=U(.79,1.1)
    for j,(scale,z,col) in enumerate([(1,-.12,'813d30'),(.94,.16,'954532'),(.81,.59,'ad5036'),(.83,.63,'d78054'),(.76,.68,'a54934'),(.73,.92,'ba6342'),(.63,1,'e79761')]):
        ring=[(x+a*scale+z*r*.28,y+b*scale,h*(z+U(-.032,.032)+.12*a/r+.057*b/r)) for a,b in outline]
        if j:bridge(prev,ring,tint(col,tone*.94))
        prev=ring
    face(prev,tint('e59a65',tone))
for i in range(84):
    t=tau*i/84;r=U(10.6,14.4);x=r*cos(t);y=r*sin(t)*.84
    if abs(y-2)<2.2 or (abs(x+3)<2 and y<0):continue
    rock(x,y,U(1.2,2.6),U(1.9,4.4) if y>2 else U(.72,2.4))
for x,y,s in [(-7,4,1.7),(-5,6.6,1.5),(1,7,1.9),(5.9,5,1.65),(7,3,1.2),(6,-3,1.45),(3,-6,1.15),(-7,-3,1.1)]:
    rock(x,y,s,s*U(.65,1.65))
    for j in range(11):rock(x+U(-1.6,1.6),y+U(-1.5,1.5),U(.17,.61),U(.16,.61))
if soft:scrub=node('Scrub')
def cactus(x,y,h):
    c='666439'
    if soft:
        for side in (-1,1):
            z=h*(.34 if side<0 else .54)
            # Swept arms with rounded elbows and tapered tips.
            for i in range(13):
                a=(i/12)*pi/2
                center=(x+side*(.04+.37*sin(a)),y+.1*side*sin(a),z+.34*(1-cos(a)))
                ring=[add(center,(side*.086*sin(a)*cos(j*pi/8),.085*sin(j*pi/8),-.086*cos(a)*cos(j*pi/8))) for j in range(16)]
                if side<0:ring.reverse()
                if i:bridge(prev,ring,c)
                prev=ring
            tip=add(center,(0,0,h*.19))
            rod(center,tip,.086,c,.071)
            blob(tip,.071,.071,.079,c)
        rod((x,y,0),(x,y,h),.146,c,.112,20)
        blob((x,y,h),.112,.112,.129,c)
        for i in range(12):
            a=tau*i/12
            rod((x+.145*cos(a),y+.145*sin(a),0),(x+.11*cos(a),y+.11*sin(a),h),.008,'979454',n=5)
        return
    rod((x,y,0),(x,y,h),.127,c,.109,10);blob((x,y,h),.11,.11,.136,c)
    for i in range(9):
        a=tau*i/9;rod((x+.123*cos(a),y+.123*sin(a),0),(x+.108*cos(a),y+.108*sin(a),h),.012,'999055')
    for s,z in [(-1,h*.35),(1,h*.59)]:
        end=(x+s*.43,y+.132*s,z+.12)
        rod((x,y,z),end,.085,c);rod(end,add(end,(0,0,.51)),.088,c,.078)
        blob(add(end,(0,0,.51)),.078,.078,.099,c)
for p in [(-5.6,4.34,2.21),(4.85,3.8,1.74),(6,-1.47,2.52),(-6.34,-2,1.72),(2.81,-5.43,1.26),(-8,.28,2.22)]:cactus(*p)
if soft:grass=node('Grass')
for i in range(480):
    x=U(-11,11);y=U(-10,10)
    if soft and (R()<.52 or hypot(x,y)<5.1):continue
    if hypot(x,y)<4.35 or abs(y-2)<1:continue
    if i%4==0:
        for j in range(6):
            a=tau*j/6;b=(x+.23*cos(a),y+.23*sin(a),U(.16,.46))
            rod((x,y,0),b,.027,'664530',.014,5)
            for s in [-1,1]:rod(b,add(b,(s*.11,U(-.09,.09),U(.09,.24))),.016,'785338',.003,4)
    else:
        for j in range(9):
            a=U(0,tau);h=U(.09,.38)
            face([(x-.036,y,0),(x+.036,y,0),(x+h*cos(a),y+h*sin(a),h)],pick(['bc773d','ebae5a','805632','8d743c']))
for i in range(125):
    x=U(-9,9);y=U(-8,8)
    if hypot(x,y)<5.3 or abs(y-2)<1:continue
    for j in range(15):
        a=U(0,tau);h=U(.12,.42)
        rod((x,y,0),(x+cos(a)*h,y+sin(a)*h,h*U(.67,1.36)),.046,pick(['666035','868348','74683f','d6a25f']),.004,4)
if soft:current=scrub
for i in range(480):
    x=U(-10,10);y=U(-8,8);r=U(.018,.119)
    if hypot(x,y)<4:r*=.48
    stones=['b57949','ae6943','ce905e'] if soft else ['c97d58','a96546','f4b77a']
    blob((x,y,0),r*1.35,r,r*.79,pick(stones),5)
if soft:
    current=grass
    # Bunches of desert grass and small yellow flowering stems on the outer bank.
    seed(742)
    for x,y in [(-5.22,3.8),(4.73,3.28),(5.16,2.95),(4.7,-3.93),(-6.14,-1.88),(-6.48,-1.45),(3.44,-5.24),(-4.52,-4.71),(1.6,5.04),(-.83,5.58),(6.09,-.36),(-5.9,.12)]:
        for i in range(55):
            a=U(0,tau)
            length=U(.12,.42)
            dx,dy=cos(a),sin(a)
            start=(x+U(-.19,.19),y+U(-.19,.19),.008)
            mid=add(start,(dx*length*.46,dy*length*.46,length*.76))
            end=add(start,(dx*length,dy*length,length*U(.48,1.08)))
            side=(dy*.018,-dx*.018,0)
            face([sub(start,side),add(start,side),add(mid,side),sub(mid,side)],pick(['4a5329','777539','586438']))
            face([sub(mid,side),add(mid,side),end],pick(['bab065','a8a14f','838946']))
        for i in range(7):
            tip=(x+U(-.31,.31),y+U(-.31,.31),U(.31,.59))
            rod((x,y,0),tip,.009,'798140',.005,4)
            blob(tip,.023,.023,.052,'ebb545',5)
if soft:
    if battle:
        from battlefield import build
        build(globals())
    from finish import soften,stone_grain
    if not battle:stone_grain()
    from wardrobe import textiles
    if not battle:textiles()
    for obj in nodes:soften(obj['verts'],obj['name'])
    # Preserve smoothed normals at ground level before pruning buried faces.
    rows=nodes[scrub]['verts']
    nodes[scrub]['verts']=[v for i in range(0,len(rows),3)
        if max(rows[i][1],rows[i+1][1],rows[i+2][1])>=0 for v in rows[i:i+3]]

if battle:
    # Retain only the fighters, worker, canyon and mine.
    start=next(i for i,n in enumerate(nodes) if n['name']=='Guide')
    nodes=[n for n in nodes[start:] if n['name'] not in ('Camp','Crate','Water','Roll')]
    for n in nodes:n['children']=[i-start for i in n['children']]

def accessor(vals):
    j=len(acc);size=len(vals[0]);start=len(data)
    for row in vals:data.extend(struct.pack('<%df'%size,*row))
    views.append(dict(buffer=0,byteOffset=start,byteLength=len(data)-start))
    acc.append(dict(bufferView=j,componentType=5126,count=len(vals),type='VEC%d'%size,min=list(map(min,zip(*vals))),max=list(map(max,zip(*vals)))))
    return j
for obj in nodes:
    vs=obj.pop('verts')
    if not obj['children']:del obj['children']
    if not vs:continue
    attrs={key:accessor([row[i:i+3] for row in vs]) for key,i in [('POSITION',0),('NORMAL',3),('COLOR_0',6)]}
    if 'tags' in obj:attrs['TEXCOORD_0']=accessor(obj.pop('tags'))
    obj['mesh']=len(meshes);meshes.append(dict(primitives=[dict(attributes=attrs,material=0)]))
roots=[i for i in range(len(nodes)) if not any(i in n.get('children',[]) for n in nodes)]
doc=dict(asset=dict(version='2.0'),scene=0,scenes=[dict(nodes=roots)],nodes=nodes,meshes=meshes,materials=[dict(doubleSided=True)],buffers=[dict(byteLength=len(data))],bufferViews=views,accessors=acc)
js=json.dumps(doc).encode()
js+=b' '*(-len(js)%4)
open('battle.glb' if battle else 'mesa.glb' if soft else 'canyon.glb','wb').write(struct.pack('<4s4I',b'glTF',2,len(js)+len(data)+28,len(js),0x4e4f534a)+js+struct.pack('<2I',len(data),0x004e4942)+data)
if soft:sys.exit(0)
# Paint the ground in world coordinates with broken dry strokes, ruts and contact shade.
N=2048
im=Image.new('RGB',(N,N),'#cf8c6b')
draw=ImageDraw.Draw(im,'RGBA')
def xy(x,y):return (1024+64*x,1024-64*y)
for i in range(27000):
    x,y=U(-16,16),U(-16,16);r=U(.08,.98)
    col=pick([(255,219,165),(162,69,42),(247,177,141)])
    draw.polygon([xy(x+r*a,y+r*b) for a,b in [(-1,0),(.37,.23),(1,.14),(.48,.04),(.79,0),(-.7,-.14)]],(*col,int(U(3,19))))
for side in [-.94,.94]:
    for k in range(24):
        off=side+U(-.105,.105)
        coords=[]
        for i in range(541):
            t=i/540
            x=1-13*t+6*t*t;y=2-17*t**3
            coords.append(xy(x-off*t+U(-.027,.027),y+off*(1-t*t)+U(-.027,.027)))
        draw.line(coords,pick([(122,55,33,23),(255,201,138,26)]),width=pick([1,2,4]))
for x,y,r in [(1,2,2.5),(-3.43,2,1.44),(0,-1.22,.81),(3,-1.33,.81)]:
    for j in range(32):
        d=r*(1-j/39)
        draw.ellipse([xy(x-d,y+d*.72),xy(x+d,y-d*.72)],(83,32,27,6))
for i in range(12500):
    x,y=U(-16,16),U(-16,16)
    draw.line([xy(x,y),xy(x+U(.012,.139),y+U(-.016,.028))],pick([(115,46,22,55),(255,221,162,48)]),width=pick([1,1,2,3]))
im.save('sand.png')
tex=Image.new('L',(512,512),128);brush=ImageDraw.Draw(tex,'L')
for i in range(24000):
    x=U(0,512);y=U(0,512);r=U(2,34)
    brush.polygon([(x-r,y),(x,y-r*.12),(x+r,y-2),(x+r*.41,y),(x,y+.084*r)],int(U(58,203)))
tex.filter(ImageFilter.GaussianBlur(.82)).save('brush.png')
