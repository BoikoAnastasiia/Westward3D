"""Abandoned silver workings. The approach runs along the mine rails."""
from random import seed,uniform as u,choice
from math import sin,cos,tau

def build(api):
    node,box,rod,blob,rock,crate,barrel,face,lathe=[api[k] for k in
        'node box rod blob rock crate barrel face lathe'.split()]
    seed(284)
    wood=['805039','945733','af7044','965937','724332']
    iron='433537'
    node('Bluffs')
    for x,y,r,h in [(-4.3,6.6,1.9,3.54),(-2,8.1,2.3,4.14),(.1,6.64,1.6,3.18),
                    (-.34,.4,.82,1.29),(.34,.14,.56,.77),(.83,.22,.38,.43),
                    (-4.95,-.64,.7,.87),(4.86,-1,.86,1.13),(4.22,-1.23,.52,.52),
                    (-1.36,-4.76,.94,.64)]:
        rock(x,y,r,h)
        for i in range(12):
            a=u(0,tau)
            rock(x+r*cos(a),y+r*sin(a),u(.065,.19),u(.09,.24))
    node('Mine')
    # Recessed portal, receding frames and oil lamps.
    box((-2,5.07,1.22),2.46,.17,2.51,'21191e')
    for j in range(3):
        y=4.75+.28*j
        for x in [-3.24,-.76]:
            box((x,y,1.25),.26,.27,2.56,choice(wood) if j==0 else '51312a')
            rod((x,y-.16,1.76),(x+(.52 if x<-2 else -.52),y-.16,2.44),.115,'643722')
        box((-2,y,2.56),3.12,.33,.32,'93542d' if j==0 else '492926')
    for x in [-3.23,-.77]:
        for z in [.26,1.56,2.57]:
            box((x,4.56,z),.265,.078,.154,iron)
            for dx in [-.071,.071]:blob((x+dx,4.51,z),.025,.025,.025,'c19457',6)
        rod((x,4.54,1.95),(x,4.21,1.95),.024,iron)
        rod((x,4.24,1.95),(x,4.24,1.82),.013,iron)
        lathe((x,4.24,1.63),[(0,.106,.106),(.035,.106,.106),(.18,.087,.087),(.23,.044,.044)],[iron,'ffca65',iron])
    box((-2,4.532,2.57),2.01,.102,.41,'52322a')
    for s in (-1,1):
        for z in [2.44,2.7]:blob((-2+.935*s,4.474,z),.026,.018,.026,'ba8c52',6)
    for i in range(22):
        box((-2+u(-.06,.06),5.51-i*.34,.023),1.39,.145,.082,choice(wood))
    for x in [-2.43,-1.57]:
        box((x,1.91,.091),.063,7.43,.094,iron)
        box((x,1.91,.144),.09,7.43,.024,'a68970')
    # Iron-bound ore cart.
    for x in [-2.43,-1.57]:
        for y in [.65,1.35]:
            rod((x-.087,y,.323),(x+.087,y,.323),.176,iron,n=16)
            rod((x-.095,y,.323),(x+.095,y,.323),.082,'ae6737',n=12)
    box((-2,1,.48),1.07,1.27,.14,iron)
    for i in range(4):box((-2,1,.61+.157*i),1.04+.052*i,1.21+.047*i,.153,choice(wood))
    for z in [.57,1.18]:box((-2,1,z),1.24,1.41,.061,iron)
    for x in [-2.56,-1.44]:
        for y in [.32,1.68]:box((x,y,.88),.094,.092,.62,iron)
    for i in range(42):
        x,y=u(-.49,.49),u(-.51,.51)
        blob((-2+x,1+y,1.37-.39*(x*x+y*y)),.135,.121,.113,choice(['504043','74564b','604c45']),6)
    # Stack of cut timbers and short split-rail fences.
    for x,y in [(-3.55,-2),(2.54,2)]:
        for dy,z in [(-.18,.18),(.18,.18),(0,.48)]:
            rod((x-.91,y+dy,z),(x+.91,y+dy,z),.171,choice(wood),n=14)
            for side in [-1,1]:
                rod((x+side*.91,y+dy,z),(x+side*.925,y+dy,z),.143,'d69555',n=14)
        for dx in [-.65,.65]:
            for dy in [-.39,.39]:rod((x+dx,y+dy,0),(x+dx,y+dy,.69),.047,'533028')
    for x,y in [(2,-3),(-5,3),(4,4)]:
        for dx in [-1,0,1]:box((x+dx,y,.5),.12,.14,1+u(-.08,.12),choice(wood))
        for z in [.34,.75]:box((x,y-.08,z),2.29,.087,.132,choice(wood))
    for x,y in [(0,3),(1,3),(-4,2),(3,0)]:
        crate((x,y,.239),.89)
        if x in [0,-4,3]:crate((x-.03,y,.714),.79)
    crate((1,3,.714),.69)
    for x,y in [(2,3),(-5,2),(4,3),(0,-3)]:barrel((x,y,0))
    # A weathered water tank against the eastern cliff.
    x,y=5.99,4.93
    for s in [-1,1]:
        for t in [-1,1]:
            box((x+.64*s,y+.64*t,1.09),.16,.16,2.18,'693a2a')
            rod((x+.64*s,y+.64*t,.26),(x-.64*s,y+.64*t,2),.062,choice(wood))
    box((x,y,2.13),1.94,1.94,.17,'87432a')
    for i in range(28):
        a,b=i*tau/28,(i+1)*tau/28
        face([(x+.87*cos(t),y+.87*sin(t),z) for t,z in [(a,2.2),(b,2.2),(b,3.73),(a,3.73)]],choice(wood))
    for i in range(28):
        a=i*tau/28
        for z in [2.38,3.54]:
            blob((x+.873*cos(a),y+.873*sin(a),z),.016,.016,.016,'392824',6)
    for dx in [-.22,.22]:
        rod((x+dx,y-1.04,0),(x+dx,y-1.04,2.6),.033,'b88654')
    for i in range(9):rod((x-.22,y-1.04,.18+i*.265),(x+.22,y-1.04,.18+i*.265),.023,'ae7445')
    for z in [2.28,2.71,3.23,3.66]:lathe((x,y,z),[(0,.89,.89),(.07,.89,.89)],iron,32)
    lathe((x,y,3.74),[(0,1.04,1.04),(.07,1.04,1.04),(.46,.13,.13),(.51,.09,.09)],['453833','55716b','354442'],32)
