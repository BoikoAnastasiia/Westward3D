"""Pair of stationary draft horses. X points towards the wagon, Z up.
UV.x is a surface code: 9 coat, 10 hair, 11 hide, 12 face, 13 reins.
"""
from math import cos,sin,tau,pi
from random import Random

def build(api,idx,root):
    node,add,sub,mul,face,bridge,rod,lathe,blob,box,hoop=[api[k] for k in
        'node add sub mul face bridge rod lathe blob box hoop'.split()]
    rng=Random(76+idx)
    chestnut=idx==0
    bay='a4522b:9' if chestnut else '69321f:9'
    dark='723321:9' if chestnut else '40211d:9'
    hair='41221a:10' if chestnut else '21191a:10'
    gloss='653526:10' if chestnut else '382324:10'
    hoof='352422:11'
    sock='e4c698:9'
    strap='45241a:11'
    edge='98603b:11'
    brass='c58d47'
    muzzle='534040:12'
    def cord(points,width,c):
        for a,b in zip(points,points[1:]):rod(a,b,width,c,n=6)
    def loft(sections):
        for i,(ring,c) in enumerate(sections):
            if i:bridge(last,ring,c)
            else:face(ring[::-1],c)
            last=ring
        face(last,c)
    def strip(points,offset,c):
        for a,b in zip(points,points[1:]):
            face([sub(a,offset),sub(b,offset),add(b,offset),add(a,offset)],c)
            for s in (-1,1):
                rod(add(a,mul(offset,s)),add(b,mul(offset,s)),.0038,edge,n=4)
    def buckle(x,y,z):
        box((x,y,z),.075,.022,.069,brass)
        box((x,y+(.014 if y>0 else -.014),z),.052,.014,.045,strap)
    # Continuous thorax: shoulder, withers, barrel, tucked flank and rump.
    sections=[]
    for x,w,base,top in [(-.855,.055,1.08,1.24),(-.81,.171,.983,1.39),(-.71,.262,.896,1.515),
            (-.53,.309,.851,1.62),(-.36,.321,.82,1.635),(-.21,.346,.79,1.581),
            (.015,.355,.791,1.535),(.21,.325,.85,1.519),(.35,.294,.927,1.551),
            (.515,.333,.918,1.595),(.655,.323,.916,1.574),(.784,.253,.942,1.5),
            (.865,.148,1.063,1.393),(.886,.052,1.182,1.312)]:
        sections.append(([(x,w*cos(a*tau/32),(base+top)/2+(top-base)/2*sin(a*tau/32)) for a in range(32)],bay))
    loft(sections)
    # Leg profiles are ordered from fetlock up to shoulder or haunch.
    for s in [-1,1]:
        for back in [False,True]:
            y=s*(.198 if back else .188)
            dx=s*(.092 if back else -.056)*(-1 if idx else 1)
            x=(.548 if back else -.555)+dx
            white=(back and (s<0 or chestnut)) or (not back and s<0 and chestnut)
            low=sock if white else dark
            lathe((x,y,0),[(.006,.113,.09,-.053,0),(.031,.115,.091,-.051,0),(.116,.083,.073,-.03,0)],hoof,16)
            lathe((x,y,0),[(.101,.081,.072,-.033,0),(.14,.069,.062,-.026,0),(.2,.064,.06,.008,0),
                (.223,.074,.065,.016,0),(.254,.061,.054,.021,0),(.315,.051,.047,.03,0),
                (.376,.05,.046,.039 if back else .024,0),(.49,.057,.053,.092 if back else .013,0),
                (.559,.072,.062,.141 if back else .002,0),(.603,.079,.065,.134 if back else .002,0),
                (.672,.074,.065,.082 if back else .012,0),(.746,.106,.086,.029 if back else .012,0),
                (.859,.143,.112,-.039 if back else .021,0),(.954,.175,.13,-.049 if back else .013,-s*.01),
                (1.11,.224,.145,-dx,-s*.029),(1.256,.221,.143,-dx,-s*.04),
                (1.39,.166,.127,-dx,-s*.059),(1.478,.093,.076,-dx,-s*.089)],
                [low]*5+[dark]*4+[bay]*8,18)
    # Harness straps, pads, stitching, terrets and traces.
    for x,w,z,h,tilt,r in [(-.52,.343,1.237,.461,.135,.05),(-.058,.362,1.17,.392,.018,.026)]:
        def band(a,shift=0):return (x+tilt*sin(a)+shift,w*cos(a),z+h*sin(a))
        angles=[tau*i/48 for i in range(49)]
        cord([band(a) for a in angles],r,strap)
        for side in (-1,1):cord([band(a,side*r*.83) for a in angles],r*.25,edge)
    for s in [-1,1]:
        strip([(-.568,s*.364,1.096),(-.194,s*.372,1.052),(.31,s*.355,1.078),(.73,s*.365,1.122),(1.24,s*.355,1.014)],(0,0,.026),strap)
        strip([(-.48,s*.33,1.395),(-.103,s*.343,1.371),(.275,s*.31,1.386),(.58,s*.316,1.387),(.862,s*.194,1.274)],(0,0,.02),strap)
        strip([(.31,s*.313,1.37),(.355,s*.355,1.086)],(.019,0,0),strap)
        for x,y,z in [(-.558,.39,1.096),(-.056,.383,1.052),(.351,.369,1.088)]:
            buckle(x,y*s,z)
        hoop((-.425,.36*s,1.406),.048,.009,brass,n=16)
        for j in range(6):blob((-.505+j*.083,s*.351,1.39),.008,.008,.008,brass,5)
    # Tail locks pivot together; a second joint lets the ends lag behind.
    tail=node('Dock'+str(idx),(.745,0,1.457),root)
    lathe((0,0,0),[(-.41,.078,.083,.209,0),(-.26,.092,.096,.167,0),(-.09,.096,.106,.1,0),(.025,.079,.074,.02,0)],hair)
    node('Tail'+str(idx),(.206,0,-.363),tail)
    for j in range(15):
        a=tau*j/15
        h=rng.uniform(.644,.869)
        dx=.061*cos(a);dy=.064*sin(a)
        lathe((0,0,0),[(-h,.004,.004,.125+dx*1.52,dy*1.6),(-h*.83,.028,.027,.142+dx*1.31,dy*1.42),
            (-h*.55,.039,.037,.103+dx*1.34,dy*1.37),(-h*.27,.045,.04,.058+dx,dy),
            (0,.039,.033,dx*.79,dy*.79),(.067,.017,.02,dx*.57-.024,dy*.6)],gloss if j%5==1 else hair,7)
    neck=node('Neck'+str(idx),(-.48,0,1.31),root)
    lathe((0,0,0),[(-.214,.172,.165,-.118,0),(-.074,.304,.225,-.097,0),(.096,.335,.268,-.077,0),
         (.222,.319,.242,-.139,0),(.369,.278,.208,-.201,0),(.486,.238,.172,-.272,0),
         (.593,.201,.153,-.347,0),(.67,.169,.138,-.413,0),(.718,.128,.116,-.472,0)],bay,24)
    # Tapered overlapping mane locks on the crest, falling to the near side.
    for j in range(26):
        t=j/25
        x=.198-.609*t;z=.272+.499*t-.079*t*t+.029*sin(pi*t)
        h=rng.uniform(.138,.221)*(1-.24*t)
        lathe((x,0,z),[(-h,.003,.004,.054,-.218+.075*t),(-.62*h,.034,.027,.03,-.163+.054*t),
              (-.22*h,.044,.042,.016,-.095+.035*t),(.016,.052,.059,0,-.034),(.063,.039,.041,-.015,.008),
              (.079,.016,.018,-.029,.026)],gloss if j%5==0 else hair,8)
    # Face axis from poll down towards nose. Cross-sections are elliptical.
    def head(d,y,v):return (-.474-.64*d+.768*v,y,.693-.768*d-.64*v)
    def oval(d,w,h,off=0):return [head(d,w*cos(a*tau/32),off+h*sin(a*tau/32)) for a in range(32)]
    loft([(oval(d,w,h,o),c) for d,w,h,o,c in [
        (-.138,.061,.065,.015,bay),(-.107,.11,.129,.012,bay),(-.016,.158,.162,.021,bay),
        (.088,.171,.194,.034,bay),(.18,.15,.187,.041,bay),(.258,.116,.147,.009,bay),
        (.374,.099,.119,-.007,bay),(.471,.109,.123,-.006,dark),(.51,.119,.124,-.006,muzzle),
        (.561,.103,.101,-.008,muzzle),(.59,.065,.062,-.024,muzzle)]])
    marks=[(.016,-.147,.007),(.07,-.165,.039),(.12,-.162,.031),(.181,-.149,.018),
           (.26,-.141,.017),(.374,-.13,.027),(.463,-.132,.033),(.508,-.134,.014)]
    if not chestnut:marks=marks[:4]
    for j,(d,v,w) in enumerate(marks):
        left=head(d,-w,v-.004);right=head(d,w,v-.004)
        if j:face([l,r,right,left],sock)
        l,r=left,right
    for s in [-1,1]:
        blob(head(.516,s*.095,-.07),.026,.018,.034,'271a18')
        cord([head(.575,s*.068,.048),head(.548,s*.101,.057),head(.508,s*.11,.063)],.005,'2a1716')
        cord([head(.041,s*.16,-.074),head(.066,s*.176,-.04),head(.112,s*.169,-.022)],.013,dark)
        # Cheek piece and bit.
        pts=[head(-.082,s*.124,.01),head(.037,s*.178,.048),head(.193,s*.162,.075),
             head(.277,s*.131,.056),head(.414,s*.116,.065),head(.497,s*.119,.074)]
        strip(pts,(.011,0,-.01),strap)
        hoop(pts[-1],.035,.007,brass,n=16)
        blob(pts[2],.021,.013,.022,brass,8)
    for d,w,h,o in [(-.048,.158,.167,.018),(.426,.114,.129,-.006)]:
        for delta in [-.008,.008]:
            ring=oval(d+delta,w,h,o)
            cord(ring+[ring[0]],.01,strap)
    for i in range(7):
        a=i*.014-.042
        rod(head(-.091,a,-.099),head(.043+abs(a),a-.023,-.174),.026,hair,.004)
    for s in [-1,1]:
        suffix=str(idx)+('L' if s<0 else 'R')
        node('Ear'+suffix,(-.456,s*.092,.797),neck)
        lathe((0,0,0),[(-.031,.049,.043),(.041,.059,.046,-.003,s*.012),
            (.127,.047,.031,-.018,s*.033),(.193,.009,.006,-.047,s*.052)],bay,12)
        face([(-.061,0,.039),(-.058,s*.047,.057),(-.058,s*.049,.166)],'552c21')
        node('Eye'+suffix,head(.109,s*.155,-.054),neck)
        blob((0,0,0),.033,.019,.023,'2a1712',12)
        blob((-.005,.013*s,.001),.019,.009,.016,'100d0b',10)
        blob((-.012,.021*s,.008),.006,.003,.005,'fbe2b8',6)
