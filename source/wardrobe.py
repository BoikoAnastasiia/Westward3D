"""Costumes for the four Mesa travellers. Metres, facing -Y.
Material numbers go into the first UV component, constant per triangle.
"""
from math import sin, cos, tau, pi, sqrt
from random import Random
from PIL import Image

def textiles():
    # A seamless weave, rough leather pores and herringbone wool, packed by channel.
    rng=Random(76)
    im=Image.new('RGB',(512,512))
    def byte(v):return max(0,min(255,round(v)))
    for y in range(512):
        for x in range(512):
            u,v=x*tau/8,y*tau/8
            fibre=rng.gauss(0,12)
            weave=126+36*cos(u)+29*cos(v)+34*sin(.5*u)*sin(.5*v)+fibre
            pore=131+rng.gauss(0,31)-58*(rng.random()<.08)
            wool=127+51*sin(.5*v+abs(x%32-16)*pi/4)+fibre
            im.putpixel((x,y),(byte(weave),byte(pore),byte(wool)))
    im.save('textiles.png')

def costume(api,k,name,root,jacket,hat,skin,trousers):
    face,rod,box,lathe,blob,bridge,node,add,sub,mul,unit,cross = [api[key] for key in
        'face rod box lathe blob bridge node add sub mul unit cross'.split()]
    armed=api.get("battle",False) and name!="Miner"
    torso=node(name+'Torso',(0,0,0),root)
    def fabric(col,index):return col+':'+str(index)
    leather=fabric('653924',2)
    dark=fabric('412722',2)
    thread='d09a5e'
    brass='d6a253'
    iron='433d3a'
    hair=fabric(['47332a','312424','542b1c','703823'][k],5)
    skin=fabric(skin,4)
    jacket=fabric(jacket,[3,3,1,6][k])
    pants=fabric(trousers,3)
    hat=fabric(hat,7)
    scarf=fabric(['b43a23','ae7643','835027','453035'][k],8)
    female=k==2
    def line(points,r,col):
        for a,b in zip(points,points[1:]):rod(a,b,r,col,n=5)
    def loop(z,w,d,r,col):
        line([(w*cos(a*tau/40),d*sin(a*tau/40),z) for a in range(41)],r,col)
    def ribbon(points,width,col,edging=None):
        for i,p in enumerate(points):
            l=add(p,(-width/2,0,0));h=add(p,(width/2,0,0))
            if i:
                face([a,b,h,l],col)
                if edging:
                    rod(a,l,.0023,edging,n=4);rod(b,h,.0023,edging,n=4)
            a,b=l,h
    def garment(profile,col,folds=0,n=48):
        for j,(z,x,y,amp) in enumerate(profile):
            ring=[]
            for i in range(n):
                a=tau*i/n
                f=1+amp*(cos(a*folds+.7*z)+.27*sin(a*folds*2+z*2))
                ring.append((x*cos(a)*f,y*sin(a)*f,z+.003*sin(4*a)))
            if j:bridge(prev,ring,col)
            else:face(ring[::-1],col)
            prev=ring
        face(prev,col)
    # A gathered waist, raised hem and alternating broad and fine folds.
    garment([(.81,.221,.16,.02),(.867,.212,.158,.025),(.954,.174,.133,.01),
             (1.01,.188,.144,.02),(1.044,.205,.157,.028),(1.063,.193,.147,.024),
             (1.17,.213,.16,.015),(1.25,.236,.163,.012),(1.337,.256,.14,.006),
             (1.386,.227,.119,.01),(1.442,.101,.091,0)],jacket,10)
    if female:
        garment([(.111,.39,.33,.057),(.142,.398,.333,.053),(.21,.382,.324,.054),
                 (.46,.34,.284,.06),(.76,.272,.216,.054),(.931,.194,.151,.03)],pants,14,84)
        for z,r in [(.157,.401),(.186,.395),(.232,.387)]:
            garment([(z,r,r*.846,.053),(z+.009,r-.001,r*.846-.001,.053)],'a6a18b' if z<.2 else '70828c',14,84)
        # Half apron with a stitched narrow border, tied at the back.
        for j,(z,w,d) in enumerate([(.364,.409,.351),(.51,.381,.324),(.75,.31,.254),(.922,.224,.183)]):
            band=[]
            for i in range(25):
                a=(i/24-.5)*1.95
                f=1+.012*cos(a*14+z)
                band.append((w*sin(a)*f,-d*cos(a)*f,z+.032*a*a))
            if j:
                for i in range(24):face([prev[i],prev[i+1],band[i+1],band[i]],fabric('c8ab80',1))
                for i in [0,-1]:rod(prev[i],band[i],.006,'f7e2bb')
            else:line(band,.006,'f6dcb1')
            prev=band
        for s in [-1,1]:
            ribbon([(s*.114,.238,.607),(s*.058,.21,.797),(0,.164,.958)],.046,fabric('b8976f',1))
            blob((s*.056,.164,.954),.062,.037,.036,'c5a176')
    if k==0:
        garment([(.493,.303,.236,.024),(.535,.302,.232,.021),(.815,.235,.176,.02),(.96,.187,.142,0)],jacket,9)
        loop(.521,.308,.241,.006,'756455')
        ribbon([(0,-.242,.496),(0,-.188,.79),(0,-.151,.942)],.016,'231f29')
    # Brass fasteners, placket, leather belt with raised welt and keeper loops.
    ribbon([(0,-.149,1.005),(0,-.165,1.058),(0,-.169,1.217),(0,-.15,1.339)],.034,jacket,'8d694e' if female else '432927')
    for z in [1.052,1.134,1.216,1.298]:
        blob((0,-.171,z),.014,.009,.014,brass if not female else 'ae7949',8)
    lathe((0,0,0),[(.917,.213,.165),(.992,.202,.156)],leather,32)
    for z,w,d in [(.922,.213,.165),(.986,.204,.158)]:loop(z,w,d,.0034,'b47a45')
    box((0,-.167,.955),.093,.017,.066,brass)
    box((0,-.179,.955),.069,.01,.042,dark)
    rod((-.046,-.186,.955),(.014,-.186,.955),.006,brass)
    for s in [-1,1]:
        box((s*.119,-.135,.956),.023,.024,.087,dark)
        if k in [1,3]:
            ribbon([(s*.114,-.142,.992),(s*.125,-.142,1.075),(s*.143,-.139,1.235),
                    (s*.158,-.123,1.337),(s*.166,-.089,1.384),(s*.157,0,1.418),
                    (s*.15,.105,1.37),(s*.113,.15,1.248),(s*.015,.169,1.101),
                    (s*.042,.158,.987)],.047,leather,'bc8751')
            box((s*.142,-.148,1.198),.055,.011,.036,brass)
            box((s*.142,-.155,1.198),.039,.006,.02,dark)
        if k==0:
            face([(s*.168,-.098,1.384),(s*.12,-.16,1.285),(s*.132,-.164,1.252),(0,-.178,1.101),(s*.047,-.169,1.305)],fabric('494654',3))
            line([(s*.131,-.166,1.256),(0,-.18,1.1)],.004,'ae8a5e')
    if k in [0,1]:
        box((-.211,-.074,.89),.132,.093,.147,leather)
        box((-.211,-.126,.917),.138,.025,.076,'895130')
        blob((-.211,-.143,.901),.013,.008,.013,brass,6)
    if k==1 and not armed:
        rod((-.316,.18,.62),(.356,.18,1.81),.035,iron,.019)
        rod((-.32,.18,.61),(.019,.18,1.213),.068,'945231',.037)
    # Neck, turned down collar and a knotted printed neckerchief.
    rod((0,0,1.375),(0,0,1.55),.087,skin)
    for s in [-1,1]:
        face([(s*.153,-.086,1.406),(s*.108,-.172,1.297),(0,-.173,1.38)],fabric('e4cba3',1))
    lathe((0,0,0),[(1.36,.137,.135),(1.392,.163,.152),(1.416,.149,.153),(1.432,.158,.143),(1.464,.122,.113)],scarf,32)
    blob((.025,-.155,1.38),.047,.042,.044,scarf)
    for s in [-1,1]:
        ribbon([(.02+s*.057,-.184,1.265+s*.025),(.019+s*.035,-.193,1.328),(.025,-.18,1.38)],.046,scarf,'d9a565')
    node(name+'Head',(0,0,0),torso)
    # Face, eyelids, cheek colour and hair.
    lathe((0,-.018,1.63),[(-.153,.068,.084,0,-.031),(-.116,.104,.112,0,-.02),
            (-.042,.132,.136),(.012,.139,.147),(.046,.137,.144),(.085,.14,.149),(.168,.103,.119)],skin,28)
    blob((0,.048,1.714),.153,.148,.148,hair)
    blob((0,-.167,1.609),.025,.032,.048,skin)
    blob((0,-.186,1.588),.031,.024,.021,skin)
    lip='8f4132' if female else '683326'
    line([(-.039,-.149,1.539),(0,-.156,1.534),(.04,-.149,1.54)],.005,lip)
    for s in [-1,1]:
        blob((s*.057,-.153,1.642),.028,.009,.012,'dfc2a0',8)
        blob((s*.056,-.162,1.642),.011,.006,.012,'241b1b',8)
        blob((s*.053,-.168,1.647),.0035,.002,.0035,'ffead0',6)
        rod((s*.034,-.164,1.652),(s*.084,-.151,1.655),.0038,hair)
        line([(s*.029,-.164,1.675),(s*.068,-.151,1.684),(s*.095,-.128,1.68)],.007,hair)
        blob((s*.132,-.003,1.609),.026,.03,.044,skin)
        blob((s*.151,-.015,1.609),.009,.017,.024,'9b5039',8)
        blob((s*.134,-.029,1.702),.019,.046,.069,hair)
        if female:
            blob((s*.145,-.015,1.568),.011,.011,.014,brass,6)
            blob((s*.121,.014,1.711),.054,.129,.095,hair)
        else:
            rod((s*.01,-.173,1.563),(s*.072,-.146,1.537),.019,hair,.008)
            if k!=3:
                rod((s*.121,-.046,1.606),(s*.068,-.109,1.496),.025,hair,.044)
    if female:
        blob((0,.183,1.659),.12,.105,.114,hair)
        blob((0,.002,1.766),.163,.169,.108,hair)
        for i in range(13):
            a=i*tau/13
            p=(.1*cos(a),.228,.065*sin(a)+1.653)
            rod(p,add(p,(-.027*sin(a),.027,.023*cos(a))),.019,'683a25',.011)
        rod((-.119,.18,1.732),(.125,.18,1.631),.006,brass)
    else:
        if k!=3:
            blob((0,-.087,1.485),.108,.087,.089 if k==1 else .05,hair)
            for i in range(9):
                x=(i-4)*.021
                rod((x,-.144,1.515),(x*.73,-.153,1.423+abs(x)*.68+(0 if k==1 else .04)),.016,hair,.006)
        # Curled felt brim and a pinched crown with a recessed centre.
        for j,(r,z,bend) in enumerate([(.174,1.748,0),(.251,1.742,.011),(.313,1.738,.037),(.317,1.751,.038),(.25,1.757,.012),(.178,1.768,0),(.169,1.827,0),(.158,1.907,0),(.136,1.923,0),(.094,1.901,0),(.056,1.883,0)]):
            ring=[]
            for i in range(48):
                a=tau*i/48
                ring.append((r*cos(a)*(1-.13*max(0,-sin(a)) if j>6 else 1),r*sin(a)*1.018,z+bend*cos(2*a)*.69+.006*cos(3*a)))
            if j:bridge(prev,ring,hat if j!=3 else fabric(['c69a68','503329','503329','663618'][k],7))
            if j==3:line(ring+[ring[0]],.0033,'bc8758')
            prev=ring
        face(prev,hat)
        lathe((0,0,0),[(1.765,.183,.186),(1.813,.177,.181)],dark,32)
        loop(1.775,.185,.187,.0028,'b78753')
        box((-.18,-.034,1.791),.018,.059,.037,brass)
        box((-.19,-.034,1.791),.009,.041,.023,leather)
    # Pivots remain compatible with canyon.gd's procedural walk.
    for s in [-1,1]:
        side='L' if s<0 else 'R'
        thigh=node(name+'Leg'+side,(s*.109,0,.852),root)
        lathe((0,0,0),[(-.425,.085,.087,s*.012,0),(-.388,.09,.093,s*.012,0),
            (-.36,.091,.096,s*.011,0),(-.141,.105,.114,0,0),(0,.111,.119)],pants)
        line([(s*.106,.0,-.124),(s*.101,0,-.374),(s*.1,0,-.412)],.0035,'907153')
        knee=node(name+'Knee'+side,(0,0,-.412),thigh)
        blob((s*.012,0,0),.089,.091,.078,pants)
        lathe((0,0,0),[(-.196,.073,.073,s*.023,0),(-.112,.083,.086,s*.02,0),
            (-.089,.095,.092,s*.019,0),(-.055,.079,.081,s*.016,0),(-.02,.091,.092,s*.014,0),
            (.013,.084,.085,s*.012,0)],pants)
        lathe((s*.026,0,0),[(-.33,.077,.081),(-.29,.074,.081),(-.271,.079,.086),
            (-.249,.072,.077),(-.136,.09,.092),(-.107,.094,.093)],leather)
        rod((s*.026,0,-.139),(s*.026,0,-.107),.095,dark)
        rod((s*.026,0,-.126),(s*.026,0,-.121),.096,'b8804a')
        node(name+'Boot'+side,(s*.026,0,-.316),knee)
        blob((0,0,0),.074,.078,.073,leather)
        blob((0,-.058,-.049),.085,.162,.073,dark)
        lathe((0,-.058,0),[(-.123,.087,.159),(-.099,.088,.161)],'302223')
        node(name+'Arm'+side,(s*.217,0,1.313),root if k==0 and s==1 and not armed else torso)
        elbow=(s*.081,.032,-.286)
        wrist=(s*.064,-.127,-.51)
        if female or (k==0 and s==1):wrist=(-s*.129,-.208,-.201)
        if k==1 and s<0:wrist=(-s*.117,-.122,-.399)
        if armed:
            elbow=(s*.06,.006,-.28)
            wrist=(-s*.125,-.265 if s>0 else -.41,-.24 if s>0 else -.17)
        # Continuous sleeve, rounded elbow, compression folds at the bend.
        blob((0,0,0),.094,.099,.094,jacket)
        blob(elbow,.081,.082,.085,jacket)
        for origin,end,profile in [
            ((0,0,0),elbow,[(0,.095),(.21,.097),(.29,.094),(.64,.082),(.71,.089),(.783,.081),(.849,.089),(.95,.078),(1,.076)]),
            (elbow,wrist,[(0,.079),(.105,.085),(.169,.077),(.27,.083),(.55,.073),(.69,.069),(.72,.076),(.816,.066),(.86,.06),(1,.058)])]:
            diff=sub(end,origin)
            for (a,ra),(b,rb) in zip(profile,profile[1:]):
                rod(add(origin,mul(diff,a)),add(origin,mul(diff,b)),ra,jacket,rb,16)
        delta=unit(sub(wrist,elbow))
        def cuff(t):return add(wrist,mul(delta,t))
        rod(cuff(-.055),cuff(.001),.069,jacket,.064)
        rod(cuff(-.055),cuff(-.049),.07,leather)
        rod(cuff(-.009),cuff(-.004),.066,'d5b27e')
        blob(add(cuff(-.028),(s*.067,0,0)),.011,.011,.011,brass,6)
        hand=cuff(.053)
        blob(hand,.046,.056,.061,skin)
        for i in range(4):
            start=add(hand,(-s*.015,(i-1.5)*.021,-.021))
            rod(start,add(start,(-s*.022,-.007,-.039+.006*abs(i-1))),.015,skin,.012)
        blob(add(hand,(-s*.029,-.038,.014)),.022,.032,.036,skin)
        if female and s<0:
            rod(add(hand,(.06,-.06,-.023)),add(hand,(.06,-.06,.105)),.064,iron)
            lathe(add(hand,(.06,-.06,.105)),[(0,.065,.065),(.007,.065,.065)],'efdfc0')
            rod(add(hand,(.06,-.06,.112)),add(hand,(.06,-.06,.114)),.056,'341e18',n=20)
        if name=="Miner" and s==-1:
            # Wire handle and brass oil lamp.
            lamp=add(hand,(-.045,0,-.335))
            for side in (-1,1):
                rod(hand,add(lamp,(.081*side,0,.202)),.009,iron)
                rod(add(lamp,(.081*side,0,.014)),add(lamp,(.081*side,0,.207)),.008,iron)
            lathe(lamp,[(0,.089,.089),(.037,.095,.095),(.168,.067,.067),(.192,.091,.091),(.224,.039,.039)],[iron,'ffcc61',iron,brass])
        if armed and s==1:
            # Rifle carried diagonally across the chest.
            def point(t):return add(hand,(-.65*t,-.55*t,.31*t))
            rod(point(-.34),point(.44),.044,'633423',.033)
            rod(point(-.37),point(-.16),.079,'834a2a',.046)
            rod(point(-.39),point(-.36),.08,iron)
            rod(point(.02),point(.19),.052,'bc8947')
            rod(add(point(.12),(0,0,.039)),add(point(.92),(0,0,.039)),.029,iron)
            for t in [.36,.54,.88]:rod(add(point(t),(0,0,.039)),add(point(t+.024),(0,0,.039)),.033,'b89b72')
        if k==0 and s==1 and not armed:
            rod(add(hand,(0,-.037,-1.13)),add(hand,(0,-.037,.134)),.022,'9a582b',.032)
            for i in range(6):
                z=.063+i*.011
                rod(add(hand,(0,-.037,z)),add(hand,(0,-.037,z+.008)),.034,leather)
