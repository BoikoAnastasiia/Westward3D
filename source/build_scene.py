import bpy, math, random, os
from mathutils import Vector
from mathutils.noise import noise_vector, noise
from math import sin,cos,pi,sqrt
random.seed(31)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
D=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
M={}
def mat(n,c,rough=.86,metal=0):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;m.diffuse_color=(*c,1);M[n]=m;return m
for n,c in {
'soil':(.42,.27,.12),'sand':(.65,.44,.23),'edge':(.33,.22,.11),'stone':(.29,.30,.25),'stone2':(.47,.44,.35),'stone3':(.39,.34,.26),
'grass1':(.35,.34,.11),'grass2':(.52,.44,.17),'grass3':(.66,.53,.26),'sage':(.28,.39,.30),
'trunk':(.24,.127,.065),'bark':(.34,.19,.085),'pine1':(.085,.20,.14),'pine2':(.14,.28,.18),'pine3':(.21,.36,.19),'pine4':(.30,.39,.19),
'wood':(.31,.15,.055),'plank':(.46,.25,.10),'woodlight':(.56,.35,.15),'iron':(.105,.115,.106),'canvas':(.83,.73,.52),'seam':(.59,.48,.30),
'horse':(.29,.105,.043),'horse2':(.40,.18,.075),'dark':(.064,.046,.035),'cream':(.83,.77,.59),'leather':(.16,.085,.043),
'skin':(.59,.36,.22),'shirt':(.75,.64,.44),'coat':(.36,.14,.065),'blue':(.10,.23,.26),'olive':(.24,.29,.17),'pants':(.22,.19,.15),'hat':(.26,.17,.10),
'fire':(1,.27,.035),'ash':(.11,.10,.08),'red':(.53,.19,.10),'strap':(.095,.065,.037),'water':(.065,.31,.29),'waterline':(.37,.65,.53)
}.items(): mat(n,c)
M['iron'].node_tree.nodes.get('Principled BSDF').inputs['Metallic'].default_value=.55
p=M['water'].node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.22;p.inputs['Metallic'].default_value=.2
p=M['fire'].node_tree.nodes.get('Principled BSDF');p.inputs['Emission Color'].default_value=(1,.18,.015,1);p.inputs['Emission Strength'].default_value=1.6
def assign(obj,m):
    obj.data.materials.append(M[m] if isinstance(m,str) else m);return obj
def parent(o,root):
    if root: o.parent=root
    return o
def empty(n,loc=(0,0,0)):
    o=bpy.data.objects.new(n,None);bpy.context.collection.objects.link(o);o.location=loc;return o
def smooth(obj):
    for p in obj.data.polygons:p.use_smooth=True
def primitive(n,loc,scale,m,root,vs,fs,smooth_faces=True):
    data=bpy.data.meshes.new(n);data.from_pydata(vs,[],fs);data.update()
    o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o);o.location=loc;o.scale=scale
    if smooth_faces:
        for poly in data.polygons:poly.use_smooth=True
    return parent(assign(o,m),root)
def cube(n,loc,dimensions,m,root=None,bevel=.035):
    v=[(x*.5,y*.5,z*.5) for z in [-1,1] for y in [-1,1] for x in [-1,1]]
    f=[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)]
    return primitive(n,loc,dimensions,m,root,v,f,False)
def ell(n,loc,scale,m,root=None,ico=False,sub=2):
    seg=12 if ico and sub==1 else 16
    rings=6 if ico and sub==1 else 10
    v=[(0,0,-1)];f=[]
    for i in range(1,rings):
        phi=-pi/2+i*pi/rings
        for j in range(seg):
            theta=j*2*pi/seg
            rr=1 if not ico else 1+.08*sin(j*8.21+i*4.6)
            v.append((rr*cos(phi)*cos(theta),rr*cos(phi)*sin(theta),sin(phi)))
    v.append((0,0,1));top=len(v)-1
    for j in range(seg):
        k=(j+1)%seg;f.append((0,1+k,1+j))
        for i in range(rings-2):
            a=1+i*seg+j;b=1+i*seg+k;f.append((a,b,b+seg,a+seg))
        a=1+(rings-2)*seg+j;b=1+(rings-2)*seg+k;f.append((a,b,top))
    return primitive(n,loc,scale,m,root,v,f)
def rod(n,a,b,r1,r2,m,root=None,verts=12):
    a,b=Vector(a),Vector(b);d=b-a
    if d.length<.0001:return
    v=[];f=[]
    for z,r in [(-.5,r1),(.5,r2)]:
        for j in range(verts):theta=j*2*pi/verts;v.append((r*cos(theta),r*sin(theta),z))
    for j in range(verts):k=(j+1)%verts;f.append((j,k,k+verts,j+verts))
    f.extend([tuple(reversed(range(verts))),tuple(range(verts,2*verts))])
    o=primitive(n,(a+b)/2,(1,1,d.length),m,root,v,f);o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return o
def ring(n,c,r,t,m,root=None,axis='Y'):
    n1,n2=32,8;v=[];f=[]
    for i in range(n1):
        a=i*2*pi/n1
        for j in range(n2):
            b=j*2*pi/n2
            v.append(((r+t*cos(b))*cos(a),(r+t*cos(b))*sin(a),t*sin(b)))
    for i in range(n1):
        for j in range(n2):
            a=i*n2+j;b=((i+1)%n1)*n2+j;k=(j+1)%n2
            f.append((a,b,((i+1)%n1)*n2+k,i*n2+k))
    o=primitive(n,c,(1,1,1),m,root,v,f)
    if axis=='Y':o.rotation_euler.x=pi/2
    elif axis=='X':o.rotation_euler.y=pi/2
    return o
def mesh(n,vs,fs,m,root=None):
    data=bpy.data.meshes.new(n);data.from_pydata(vs,[],fs);data.update();o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o);assign(o,m);return parent(o,root)
def groundheight(x,y):
    # Main clearing is flat enough for a tactical grid.
    d=max(abs(x)-9,abs(y)-9,0)
    return .03*sin(x*.7)*cos(y*.54)+min(1.0,d/10)*(.40*sin(x*.32)*cos(y*.28)+.45)
def rivercenter(y):return 10.1+1.25*sin(y*.23)+.55*cos(y*.52)
def roadcenter(x):return .36*x+.8*sin(x*.21)
def pointz(x,y):
    z=groundheight(x,y)
    dist=abs(x-rivercenter(y))
    if dist<2.1:z-=.65*max(0,1-(dist/2.1)**3)
    return z
world=empty('Landscape')
# Vertex colors carry the terrain variation into Godot.
N=112; radius=26
vs=[];cols=[]
def mix(a,b,t):return tuple(a[i]*(1-t)+b[i]*t for i in range(3))
for j in range(N+1):
    y=-radius+j*2*radius/N
    for i in range(N+1):
        x=-radius+i*2*radius/N;z=pointz(x,y);vs.append((x,y,z))
        n=noise(Vector((x*.28,y*.28,3.8)));n2=noise(Vector((x*.95,y*.95,1.5)));n3=noise(Vector((x*.09,y*.09,7.2)))
        grass=mix((.31,.31,.12),(.59,.46,.20),max(0,min(1,.5+n*.45+n3*.55)))
        road=mix((.58,.40,.22),(.73,.55,.31),.5+.25*n2)
        d=abs(y-roadcenter(x))
        t=1-max(0,min(1,(d-1.6+n*.5)/1.2))
        c=mix(grass,road,t)
        if abs(x-rivercenter(y))<2.6:c=mix(c,(.35,.31,.19),.5)
        c=tuple(max(0,v*(1+.14*n2)) for v in c);cols.append((*c,1))
faces=[]
for y in range(N):
    for x in range(N):
        a=y*(N+1)+x;faces.append((a,a+1,a+N+2,a+N+1))
terrain=mesh('Terrain',vs,faces,'soil',world);smooth(terrain)
a=terrain.data.color_attributes.new(name='COLOR_0',type='FLOAT_COLOR',domain='POINT')
for i,c in enumerate(cols):a.data[i].color=c
terrain.data.color_attributes.active_color=a
tmat=mat('Terrain finish',(.8,.8,.8));nodes=tmat.node_tree.nodes;vc=nodes.new('ShaderNodeVertexColor');vc.layer_name='COLOR_0';tmat.node_tree.links.new(vc.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color']);terrain.data.materials.clear();terrain.data.materials.append(tmat)
# broad, shallow meandering stream
vs=[];fs=[]
for i in range(151):
    y=-26+i*52/150
    for j in range(7):
        x=rivercenter(y)-1.9+j*3.8/6;vs.append((x,y,-.235+.012*sin(y*5+j*2)))
for i in range(150):
    for j in range(6):
        a=i*7+j;fs.append((a,a+1,a+8,a+7))
water=mesh('Stream',vs,fs,'water',world);smooth(water)
# water ripples and stone edges
for i in range(95):
    y=random.uniform(-25,25);x=rivercenter(y)+random.uniform(-1.6,1.6)
    if pointz(x,y)<-.27:
        e=ell('Ripples',(x,y,-.215),(random.uniform(.045,.15),random.uniform(.14,.53),.008),'waterline',world);e.rotation_euler.z=random.uniform(-.35,.35)
for i in range(123):
    y=random.uniform(-24,24);x=rivercenter(y)+random.choice([-1,1])*random.uniform(1.7,2.4);s=random.uniform(.12,.49);z=pointz(x,y)
    o=ell('River stone',(x,y,z+.04),(s*random.uniform(.8,1.5),s,s*.55),random.choice(['stone','stone2','stone3']),world,True,1);o.rotation_euler.z=random.uniform(0,pi)
# Wagon ruts marked as thin mesh ribbons.
for off in (-.87,.87):
    vs=[];fs=[]
    for i in range(150):
        x=-25+50*i/149;y=roadcenter(x)+off
        for delta in [-.11,.11]:vs.append((x,y+delta,pointz(x,y+delta)+.014))
    for i in range(149):a=2*i;fs.append((a,a+2,a+3,a+1))
    mesh('Wheel ruts',vs,fs,'edge',world)
# grass clump meshes batched into 4 material sets. A few tuft types with bent tapered blades.
grass_batches={k:([],[]) for k in ['grass1','grass2','grass3','sage']}
for i in range(4300):
    x=random.uniform(-25,25);y=random.uniform(-25,25)
    if abs(y-roadcenter(x))<2.35 or abs(x-rivercenter(y))<1.95 or (abs(x)<5.9 and abs(y)<5.2 and random.random()<.93):continue
    z=pointz(x,y)-.015
    k=random.choices(list(grass_batches),[.28,.34,.26,.12])[0]
    vv,ff=grass_batches[k]
    height=random.uniform(.12,.46)*(1.3 if abs(x-rivercenter(y))<3 else 1)
    for blade in range(random.randint(4,8)):
        ang=random.uniform(0,2*pi);d=Vector((cos(ang),sin(ang),0));side=Vector((-sin(ang),cos(ang),0))
        start=Vector((x,y,z))+d*random.uniform(.005,.08);h=height*random.uniform(.45,1.25);w=random.uniform(.012,.036);mid=start+d*h*.24+Vector((0,0,h*.57));tip=start+d*h*.58+Vector((0,0,h));a=len(vv)
        vv.extend([start-side*w,start+side*w,mid+side*w*.58,mid-side*w*.58,tip]);ff.extend([(a,a+1,a+2,a+3),(a+3,a+2,a+4)])
for k,(vv,ff) in grass_batches.items():
    obj=mesh('Grass '+k,vv,ff,k,world)
    obj.data.materials[0].use_backface_culling=False
# Rock clusters around edges
for x,y,s in [(-9,6,1.6),(-10,5,1.0),(-11,7,1.25),(6,-8,1.0),(7,-9,1.35),(-9,-7,.85),(3,10,1.1),(4,10,.7),(-14,2,1.2),(15,8,1.5),(7,6,.45),(-6,7,.55)]:
    o=ell('Sandstone',(x,y,pointz(x,y)+s*.23),(s*1.25,s,s*.65),random.choice(['stone','stone2','stone3']),world,True,2);o.rotation_euler.z=random.uniform(0,pi)
# Trees: tapered trunks with branching and organically lobed cones
def pine(name,x,y,h):
    root=empty(name,(x,y,pointz(x,y)))
    r=h*.055
    rod('Trunk',(0,0,0),(0,0,h*.93),r,r*.28,'trunk',root)
    for i in range(4):
        ang=i*pi/2+.4;rod('Root',(0,0,.24),(cos(ang)*r*3,sin(ang)*r*3,.035),r*.48,.035,'bark',root)
    for i in range(5):
        z=h*(.34+.13*i);rad=h*(.295-i*.042)
        if i==4:rad*=.85
        # branch tips fan away from trunk, overlapping foliage creates layered silhouette
        for j in range(7):
            ang=j*2*pi/7+i*.83+random.uniform(-.18,.18)
            dx,dy=cos(ang),sin(ang)
            tip=(dx*rad*.82,dy*rad*.82,z-.10*h)
            rod('Bough',(0,0,z+.025*h),tip,r*.32,.014,'bark',root,7)
            o=ell('Needles',(dx*rad*.52,dy*rad*.52,z), (rad*.69,rad*.34,h*.09),random.choice(['pine1','pine2','pine2','pine3']),root,True,2);o.rotation_euler.z=ang
            o.rotation_euler.y=random.uniform(-.16,.16)
        # core upward cone, soft
        rod('Crown',(0,0,z-.045*h),(0,0,z+h*.23),rad*.61,.018,'pine2' if i<3 else 'pine3',root,10)
    rod('Top',(0,0,h*.79),(0,0,h*1.06),h*.12,.008,'pine3',root,10)
    return root
trees=[(-9,8,5.6),(-12,10,7.3),(-7,10,5.1),(-13,5,6.1),(-14,-3,6.7),(-11,-9,5.5),(-8,-11,5.9),(-14,-11,7.1),(-17,13,6.4),(4,11,5.3),(7,12,6.7),(1,15,7),(15,8,5.2),(16,2,6.2),(17,-8,7.0),(13,-12,5.5),(-4,-15,6.9),(5,-16,5.9),(20,-7,7.1),(22,7,6.7),(-20,0,7.8)]
for i,(x,y,h) in enumerate(trees):pine('Tree_%02d'%i,x,y,h)
# Cart points along -X. Can be moved as a single object in Godot.
wagon=empty('Wagon',(1.0,.62,.045)); wagon.rotation_euler.z=math.radians(16)
cube('Bed',(0,0,1.15),(3.55,1.65,.23),'wood',wagon,.07)
for side in [-1,1]:
    cube('Side frame',(0,side*.77,1.51),(3.52,.105,.67),'wood',wagon)
    for i in range(9):cube('Side board',(-1.57+i*.39,side*.835,1.50),(.37,.048,.61),'plank' if i%2 else 'woodlight',wagon,.014)
    for xx in [-1.6,-.55,.55,1.6]:cube('Vertical rail',(xx,side*.88,1.50),(.078,.06,.78),'wood',wagon,.012)
    cube('Upper trim',(0,side*.88,1.88),(3.65,.08,.105),'woodlight',wagon)
for xx in [-1.72,1.72]:
    cube('End gate',(xx,0,1.46),(.10,1.51,.64),'plank',wagon)
    for y in [-.49,.49]:cube('Gate brace',(xx+.015,y,1.46),(.13,.10,.70),'wood',wagon)
# shafts, axles, wheels
for y in [-.34,.34]:rod('Drawbar',(-1.65,y,.85),(-3.39,y*.83,.71),.075,.045,'wood',wagon)
for xx,r in [(-1.20,.69),(1.18,.84)]:
    rod('Axle',(xx,-1.16,r),(xx,1.16,r),.09,.09,'iron',wagon)
    for y in [-1.03,1.03]:
        c=(xx,y,r);ring('Wheel rim',c,r-.045,.062,'woodlight',wagon);ring('Iron tire',c,r+.005,.035,'iron',wagon)
        rod('Hub',(xx,y-.13,r),(xx,y+.13,r),.145,.145,'wood',wagon)
        for k in range(12):
            ang=k*2*pi/12;rod('Spoke',(xx+.11*cos(ang),y,r+.11*sin(ang)),(xx+(r-.09)*cos(ang),y,r+(r-.09)*sin(ang)),.033,.026,'woodlight',wagon,6)
# canvas shell with subtle gathered folds and hoop ribs
vs=[];fs=[];L=50;A=28
for i in range(L+1):
    x=-1.85+3.7*i/L
    for j in range(A+1):
        a=pi*j/A; wrinkle=.027*cos(x*8)+.013*sin(x*17+a*5); y=(.88+wrinkle)*cos(a);z=1.79+(1.19+wrinkle)*sin(a)
        vs.append((x,y,z))
for i in range(L):
    for j in range(A):k=i*(A+1)+j;fs.append((k,k+1,k+A+2,k+A+1))
cloth=mesh('Canvas hood',vs,fs,'canvas',wagon);smooth(cloth);M['canvas'].use_backface_culling=False
for x in [-1.85,-1.18,-.43,.43,1.18,1.85]:
    for j in range(20):
        a=pi*j/20;b=pi*(j+1)/20
        rod('Hoop seam',(x,.898*cos(a),1.79+1.21*sin(a)),(x,.898*cos(b),1.79+1.21*sin(b)),.015,.015,'seam',wagon,5)
# crates and rolled bedding at wagon opening
def crate(root,loc,scale=1):
    x,y,z=loc;cube('Crate',(x,y,z+.255*scale),(.56*scale,.72*scale,.51*scale),'plank',root,.028)
    for dx in [-.21,.21]:cube('Crate band',(x+dx*scale,y,z+.263*scale),(.066*scale,.75*scale,.54*scale),'woodlight',root,.014)
crate(wagon,(-1.39,-.27,1.25),.8)
ell('Bedding',(-1.33,.38,1.44),(.34,.32,.18),'blue',wagon)
# Horses rendered as smoothly contoured 3D bodies, facing -X.
def horse(n,x,y,body):
    root=empty(n,(x,y,.04));root.rotation_euler.z=math.radians(16)
    ell('Barrel',(.17,0,1.16),(.88,.365,.50),body,root)
    ell('Chest',(-.48,0,1.15),(.39,.33,.52),body,root);ell('Rump',(.73,0,1.18),(.44,.35,.48),body,root)
    neck=ell('Neck',(-.72,0,1.59),(.30,.255,.65),body,root);neck.rotation_euler.y=-.55
    head=ell('Head',(-1.09,0,1.99),(.38,.20,.255),body,root);head.rotation_euler.y=-.48
    snout=ell('Muzzle',(-1.38,0,1.80),(.24,.175,.18),'dark',root);snout.rotation_euler.y=-.48
    ell('Blaze',(-1.25,0,2.06),(.075,.12,.17),'cream',root)
    for side in [-1,1]:
        rod('Ear',(-1.03,.12*side,2.14),(-1.09,.16*side,2.42),.075,.025,body,root)
        ell('Eye',(-1.17,.184*side,2.04),(.042,.023,.042),'dark',root)
        for idx,(xx,shift) in enumerate([(-.48,-.10),(.72,.15)]):
            yy=.225*side;hip=(xx,yy,1.10);knee=(xx+shift,yy,.66);ank=(xx+(shift*.34)+(.08 if side>0 else -.04),yy,.16)
            rod('Upper leg',hip,knee,.125 if idx else .11,.071,body,root)
            ell('Knee',knee,(.08,.078,.09),body,root)
            rod('Lower leg',knee,ank,.069,.055,body,root)
            rod('Pastern',ank,(ank[0]-.06,yy,.065),.060,.073,'cream' if side>0 else body,root)
            ell('Hoof',(ank[0]-.07,yy,.075),(.11,.083,.073),'dark',root)
        # harness straps
        rod('Harness',(-.82,side*.235,1.68),(.68,side*.32,1.23),.034,.034,'leather',root,8)
        rod('Breast strap',(-.65,side*.29,1.51),(-.54,side*.31,.91),.045,.045,'leather',root,8)
        rod('Nose band',(-1.39,side*.17,1.80),(-1.11,side*.18,2.09),.023,.023,'leather',root,8)
    for i in range(8):
        ell('Mane',(-.45-i*.063,0,1.55+i*.075),(.14,.20,.21),'dark',root,True,2)
    tail=ell('Tail',(1.16,0,.78),(.13,.19,.57),'dark',root);tail.rotation_euler.y=-.23
    return root
horse('Horse_A',-3.1,-.02,'horse');horse('Horse_B',-2.65,-1.28,'horse2')
# human proportions are stylized only slightly, with full bodies, separate clothing and hats
def human(n,x,y,coat,trousers,hat,angle,dress=False):
    rt=empty(n,(x,y,.035));rt.rotation_euler.z=math.radians(angle)
    if dress:
        rod('Skirt',(0,0,.08),(0,0,.99),.39,.19,'blue',rt,20)
        ell('Skirt folds',(0,0,.55),(.32,.23,.49),'blue',rt)
        for j in range(9):a=j*2*pi/9;rod('Skirt fold',(.32*cos(a),.32*sin(a),.12),(.17*cos(a),.17*sin(a),.87),.028,.012,'blue',rt,6)
    else:
        for side in [-1,1]:
            yy=side*.13
            rod('Thigh',(0,yy,.89),(-.025,yy,.47),.115,.092,trousers,rt);rod('Shin',(-.025,yy,.47),(0,yy,.15),.085,.071,trousers,rt)
            ell('Boot',(-.08,yy,.105),(.155,.09,.10),'leather',rt)
            rod('Boot top',(0,yy,.10),(0,yy,.39),.085,.088,'leather',rt)
    ell('Torso',(0,0,1.16),(.18,.235,.30),coat,rt)
    rod('Waist',(0,0,.87),(0,0,1.09),.19,.18,coat,rt)
    rod('Belt',(0,0,.97),(0,0,1.014),.203,.203,'leather',rt)
    cube('Buckle',(-.19,0,.99),(.035,.09,.067),'iron',rt,.012)
    for side in [-1,1]:
        shoulder=(0,.22*side,1.40);elbow=(.02,.29*side,1.17);hand=(-.075,.28*side,.94)
        rod('Sleeve',shoulder,elbow,.103,.08,coat,rt);rod('Forearm',elbow,hand,.079,.055,coat,rt)
        ell('Hand',hand,(.065,.047,.085),'skin',rt)
    rod('Neck',(0,0,1.37),(0,0,1.54),.075,.08,'skin',rt)
    ell('Head',(-.015,0,1.65),(.137,.124,.17),'skin',rt)
    ell('Nose',(-.143,0,1.64),(.053,.038,.045),'skin',rt)
    if dress:
        ell('Bonnet',(.033,0,1.71),(.15,.16,.135),'cream',rt)
        ring('Bonnet brim',(-.063,0,1.69),.153,.024,'cream',rt,axis='X')
    else:
        ell('Hair',(.05,0,1.69),(.103,.13,.115),'dark',rt)
        ell('Beard',(-.083,0,1.565),(.086,.098,.064),'dark',rt)
        rod('Hat brim',(0,0,1.775),(0,0,1.808),.253,.253,hat,rt,28)
        rod('Hat crown',(0,0,1.79),(0,0,1.965),.135,.111,hat,rt,20);ring('Hatband',(0,0,1.818),.137,.017,'leather',rt,axis='Z')
    if not dress:
        ell('Neckerchief',(-.085,0,1.46),(.10,.125,.055),'blue',rt)
        for z in [1.35,1.24,1.12]:ell('Button',(-.183,0,z),(.016,.017,.017),'woodlight',rt)
    return rt
human('Guide',-4.1,-2.5,'coat','pants','hat',-23)
human('Guard',2.2,-2.55,'olive','pants','dark',88)
human('Settler',4.6,3.45,'shirt','pants','hat',150,True)
human('Traveler',3.65,1.2,'blue','pants','hat',72)
# campsite nearby: logs and unlit fire area
camp=empty('Camp',(5.6,-3.85,.04))
for i in range(11):
    ang=i*2*pi/11;ell('Fire ring',(.56*cos(ang),.56*sin(ang),.07),(.16,.14,.12),'stone2',camp,True,1)
for i in range(5):
    ang=i*pi*.4;rod('Firewood',(-.35*cos(ang),-.35*sin(ang),.08),(.35*cos(ang),.35*sin(ang),.12),.065,.063,'wood',camp)
for i in range(3):
    crate(camp,(-1.11-i*.05,-.65+i*.62,0),.78)
# Join component geometry directly without repeatedly updating the dependency graph.
bpy.context.view_layer.update()
def merge(root,parts,name):
    if not parts:return
    vs=[];fs=[];materials=[];mi=[];sm=[]
    for o in parts:
        matrix=o.matrix_local
        base=len(vs)
        vs.extend([matrix@v.co for v in o.data.vertices])
        arr=[]
        for m in o.data.materials:
            if m not in materials:materials.append(m)
            arr.append(materials.index(m))
        for p in o.data.polygons:
            fs.append(tuple(base+i for i in p.vertices));mi.append(arr[p.material_index]);sm.append(p.use_smooth)
    data=bpy.data.meshes.new(name);data.from_pydata(vs,[],fs);data.update()
    ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob);ob.parent=root
    for m in materials:data.materials.append(m)
    for p,i,shade in zip(data.polygons,mi,sm):p.material_index=i;p.use_smooth=shade
    for o in parts:bpy.data.objects.remove(o,do_unlink=True)
for root in [o for o in bpy.context.scene.objects if o.type=='EMPTY']:
    if root==world:continue
    merge(root,[o for o in root.children if o.type=='MESH'],root.name+'_Mesh')
merge(world,[o for o in world.children if o.type=='MESH' and o not in [terrain,water] and not o.name.startswith('Grass ')],'Landscape_Details')
print('Geometry merged',flush=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.gltf(filepath=os.path.join(D,'art','frontier.glb'),export_format='GLB',export_apply=True,export_yup=True,export_cameras=False,export_lights=False)
# reference camera: same direction and scale as the playable Godot camera.
bpy.ops.object.camera_add(location=(21,-25,22));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,0))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=25.7;bpy.context.scene.camera=cam
bpy.ops.object.light_add(type='SUN',location=(-8,-5,13));sun=bpy.context.object;sun.rotation_euler=Vector((.65,.48,-1)).to_track_quat('-Z','Y').to_euler();sun.data.energy=3;sun.data.color=(1,.81,.62);sun.data.angle=math.radians(7)
bpy.context.scene.world.color=(.29,.34,.43)
bpy.ops.object.light_add(type='AREA',location=(0,-5,15));l=bpy.context.object;l.data.energy=1350;l.data.shape='DISK';l.data.size=18;l.data.color=(.68,.78,1);l.rotation_euler=(0,0,0)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=False;scene.render.resolution_x=1440;scene.render.resolution_y=900;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast';scene.render.image_settings.file_format='PNG';scene.render.filepath=os.path.join(os.path.dirname(D),'Westward-3D-Preview.png')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(D,'source','frontier.blend'))
bpy.ops.render.render(write_still=True)
