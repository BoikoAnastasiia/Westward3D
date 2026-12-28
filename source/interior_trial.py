"""Small placement trial. Run the file to draw a first-floor layout on macOS."""
from pathlib import Path
from collections import deque
from copy import deepcopy
ROOT=Path(__file__).resolve().parents[1]
ROOMS={'office':'Кабинет','store':'Кладовая','hall':'Общая комната','bed':'Спальня'}
DOORS={'office':{(4,6),(8,3)},'store':{(0,3),(4,6)},
       'hall':{(4,0),(4,6),(8,3),(0,3)},'bed':{(4,0),(0,3),(8,3)}}
STAIR={(0,0),(1,0),(0,1),(1,1),(0,2),(1,2)}
LAYOUT={
 'desk':('office',3,1,3,1,'Стол'),
 'chest':('store',2,1,5,1,'Стеллаж'),
 'crate':('store',7,4,1,2,''),
 'shelf':('hall',1,1,2,1,'Шкаф'),
 'dining':('hall',2,4,2,1,'Стол'),
 'cot':('hall',7,0,1,3,''),
 'cot2':('hall',7,4,1,3,''),
 'bed':('bed',6,1,2,2,'Кровать'),
 'trunk':('bed',2,5,2,1,'Сундук')}
def cells(x,y,w,h):
    return {(i,j) for i in range(x,x+w) for j in range(y,y+h)}

def valid(layout):
    if any(v[0] not in ROOMS for v in layout.values()):
        return False
    for room,doors in DOORS.items():
        free=cells(0,0,9,7)
        if room=='office':
            free-=STAIR
        pieces=[]
        for r,x,y,w,h,_ in layout.values():
            if room!=r:
                continue
            block=cells(x,y,w,h)
            if not block or not block<=free or block&doors:
                return False
            free-=block
            pieces.append(block)
        reached=set()
        todo=deque([min(doors)])
        def neighbours(i,j):
            return {(i+1,j),(i-1,j),(i,j-1),(i,j+1)}
        while todo:
            point=todo.popleft()
            if point not in reached:
                reached.add(point)
                todo.extend((neighbours(*point)&free)-reached)
        if not doors<=reached or (room=='office' and (1,3) not in reached):
            return False
        if any(not any(neighbours(*cell)&reached for cell in piece) for piece in pieces):
            return False
    return True

def move(layout,key,room,x,y,rotate=False):
    candidate=deepcopy(layout)
    _,_,_,w,h,name=layout[key]
    if rotate:
        w,h=h,w
    candidate[key]=(room,x,y,w,h,name)
    return candidate if valid(candidate) else layout

def draw():
    from PIL import Image,ImageDraw,ImageFont
    im=Image.new('RGB',(1610,960),'#faf3e4')
    g=ImageDraw.Draw(im)
    ink='#392c25';red='#98462b';green='#47614b';teal='#356972'
    def text(x,y,label,sz=22,col=ink,bold=False,anchor='la'):
        f=ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial'+(' Bold' if bold else '')+'.ttf',sz)
        g.text((x,y),label,font=f,fill=col,anchor=anchor)
    text(55,34,'Ранчо   /   Первый этаж',40,ink,True)
    text(55,94,'Пример расстановки после ремонта. Вход с крыльца внизу слева.',23)
    after=move(LAYOUT,'shelf','bed',1,1)
    assert valid(LAYOUT) and after!=LAYOUT
    u=49
    for i,(r,title) in enumerate(ROOMS.items()):
        x=60+i%2*460;y=155+i//2*362
        def box(a,b,w,h,c,edge=None,l=0,margin=0):
            g.rectangle((x+a*u+margin,y+b*u+margin,x+(a+w)*u-margin,y+(b+h)*u-margin),c,edge,l)
        box(0,0,9,7,'#eee0c7')
        for a,b in cells(0,0,9,7):
            box(a,b,1,1,None,'#e1cfb1',1)
        box(0,0,9,7,None,ink,7)
        for a,b in DOORS[r]:
            box(a,b,1,1,'#faf3e4')
            g.ellipse((x+(a+.42)*u,y+(b+.42)*u,x+(a+.58)*u,y+(b+.58)*u),fill='#b69a76')
        if r=='office':
            box(0,0,2,3,'#b29575',margin=8)
            for k in range(7):
                box(.2,.3+k*.36,1.6,.02,'#fff5dc')
        text(x+4.5*u,y+3.45*u,title,25,ink,True,'mm')
        for key,(room,a,b,w,h,name) in after.items():
            if room!=r:continue
            box(a,b,w,h,green if key=='shelf' else '#996442',margin=6)
            if name:
                text(x+(a+w/2)*u,y+(b+h/2)*u,name,18,'white',True,'mm')
            else:
                box(a+.25,b+.27,.5,.5,'#edd5a9')
        if r=='hall':
            box(1,1,2,1,None,teal,3,6)
            text(x+2*u,y+1.5*u,'Было',18,teal,True,'mm')
    text(278,901,'↑   Крыльцо',22,red,True,'mm')
    text(1050,172,'Перенос шкафа',34,red,True)
    for i,(a,b,c) in enumerate([('Выбрать','Шкаф в общей комнате.','Книги остаются на полках.'),('Перенести','Выбрать спальню на плане.','Повернуть шкаф при необходимости.'),('Проверить','Можно ли пройти к двери,','лестнице и остальной мебели?'),('Поставить','Шкаф занимает новое место.','Отмена вернёт прежнюю расстановку.')]):
        y=271+i*147
        text(1050,y,f'0{i+1}   {a}',25,green,True)
        text(1050,y+42,b,22)
        text(1050,y+72,c,22)
    text(1050,888,'Сетка видна только при расстановке.',20,teal)
    im.save(ROOT/'design/ROOMS.png')
if __name__=='__main__':
    draw()
