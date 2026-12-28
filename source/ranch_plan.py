"""Generate the schematic site plan and bill of materials with Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import json
root = Path(__file__).resolve().parents[1]
def read(n):
    return json.loads((root/'data/design'/f'{n}.json').read_text())
d=read('ranch')
items=read('resources')['items']
out=root/'design'
p=d['projects']
lines=['# Смета застройки', '', '[План ранчо](RANCH.md) · [Ресурсы](RESOURCES.md) · [Исходные данные](../data/design/ranch.json)', '',
       'Пробные цены в центах за работы сверх материалов. Часы означают занятость ветерана. Покупка материалов и время их заготовки считаются отдельно. Этапы главного квеста накопительные. В таблице приведены прямые зависимости.', '']
for chapter in [None,*d['milestones']]:
    lines+=['## '+(chapter+' · '+d['milestones'][chapter]['name'] if chapter else 'С первых дней'), '',
            '| Проект | Уже построено | Материалы | Центы | Часы | Результат |','|---|---|---|---:|---:|---|']
    for k,j in p.items():
        if j['chapter']!=chapter:continue
        needs=', '.join(p[x]['name'] for x in j['requires']) or '—'
        mats=', '.join(f"{items[x]['name']} × {n}" for x,n in j['materials'].items())
        lines.append(f"| {j['name']} | {needs} | {mats} | {j['cost_cents']} | {j['hours']} | {j['effect']} |")
    lines.append('')
lines+=['## Весь участок','',f"Всего {len(p)} проектов, {sum(x['cost_cents'] for x in p.values())} центов и {sum(x['hours'] for x in p.values())} часов работы. В итог не входят огород, мебель и декор.",'']
for k in sorted(set().union(*(j['materials'] for j in p.values()))):
    lines.append(f"- {items[k]['name']} × {sum(j['materials'].get(k,0) for j in p.values())}")
(out/'BUILDINGS.md').write_text('\n'.join(lines)+'\n')

im=Image.new('RGB',(1740,2050),'#faf3e4')
g=ImageDraw.Draw(im)
ink='#362b25'; light='#fff9ed'; rust='#994625';green='#47614b';teal='#3f676d';gold='#94651f'
def text(x,y,s,size=22,color=ink,font='Arial',anchor='la'):
    f=ImageFont.truetype('/System/Library/Fonts/Supplemental/'+font+'.ttf',size)
    g.text((x,y),s,font=f,anchor=anchor,fill=color)
text(60,37,'Путь на Запад   /   Ранчо ветерана',48,ink,'Georgia Bold')
text(60,111,'Генплан при полной застройке     •     64 × 104 условных клеток     •     Север вверху',24)
def rect(x,y,w,h,fill,border=ink):
    g.rectangle((x,y,x+w,y+h),fill,outline=border,width=2)
x0,y0,u=60,180,17
rect(x0,y0,64*u,104*u,'#ede1c5')
for x in range(1,64):
    g.line((x0+x*u,y0,x0+x*u,y0+104*u),fill='#dbceae' if x%4==0 else '#e6d9bb')
for y in range(1,104):
    g.line((x0,y0+y*u,x0+64*u,y0+y*u),fill='#dbceae' if y%4==0 else '#e6d9bb')
for pts in [[(32,50),(32,30),(13.5,30),(13.5,11),(49,11)],[(32,30),(48.5,30),(48.5,11)],[(32,30),(32,12)],[(11,30),(14,30)]]:
    g.line([(x0+int(x*u),y0+int(y*u)) for x,y in pts],fill='#d4b68c',width=17)
labels={'meadow':('Ближний выгон|до 4 лошадей',green),'stud':('Племенной|двор • до 6',rust),'range':('Восточный выгон|до 8 лошадей',green),'house':('Главный дом|3 уровня',rust),'west':('Жилое крыло|+2 места',gold),'east':('Мастерская',gold),'clinic':('Лазарет',gold),'yard':('Учебный|двор',green),'bunks':('Казарма|+3 места',ink),'extension':('Крыло|+2 места',ink),'garden':('Большое поле    /    16 участков',green),'coop':('Курятник|и выгул',green),'stable':('Конюшня|до 2 лошадей',green),'depot':('Склад',teal),'reserve':('Резерв', '#827864'),'spring':('Родник',teal),'court':('Свободный двор', '#867052'),'gate':('Ворота', '#867052')}
for k,(a,b,w,h) in d['plot']['areas'].items():
    x,y,w,h=x0+a*u,y0+b*u,w*u,h*u
    name,color=labels[k]
    rect(x,y,w,h,color,light)
    if k=='garden':
        for i in range(4):
            for j in range(4):
                left,top=x+14+i*251,y+60+j*205
                base,row=[('#b68042','#f1c778'),('#52693f','#97ac66'),('#85502f','#d98949'),('#647542','#b4c680')][(i+j*3)%4]
                rect(left,top,238,192,base,light)
                for z in range(12):
                    g.line((left+7,top+9+z*15,left+230,top+9+z*15),fill=row,width=7)
                g.ellipse((left+9,top+8,left+53,top+52),fill=ink)
                text(left+31,top+30,str(1+j*4+i),21,light,'Arial Bold','mm')
    parts=name.split('|')
    for j,line in enumerate(parts):
        text(x+w/2,y+(26 if k=='garden' else h/2)+(j-(len(parts)-1)/2)*29,line,
             18 if w<170 else 21,light,'Arial Bold' if j==0 else 'Arial','mm')
text(60,1980,'Цветом отмечены зоны строительства. Светлые дорожки связывают дворы.',21)
x=1205
text(x,177,'Дом в разрезе',34,ink,'Georgia Bold')
for y,title,parts,color in [(260,'03   Мансарда',['Читальня','Сундуки'],teal),(448,'02   Второй этаж',['Зал карт','Кабинет старших'],teal),(640,'01   Первый этаж',['Кабинет','Кладовая','Общая комната','Спальня'],rust)]:
    text(x,y,title,24,color,'Arial Bold')
    for i,part in enumerate(parts):
        xx=x+i%2*232; yy=y+44+i//2*91
        rect(xx,yy,229,88,color,light)
        text(xx+115,yy+44,part,21,light,'Arial','mm')
text(x,910,'Штат по мере строительства',23,ink,'Arial Bold')
text(x,956,'2   →   3   →   5   →   8   →   10',32,rust,'Arial Bold')
text(x,1034,'До четырёх наёмников на один рейс.',21)
text(x,1150,'Своя конюшня',34,green,'Georgia Bold')
text(x,1220,'1   →   2   →   4   →   6   →   8',31,rust,'Arial Bold')
text(x,1290,'Ветеран копит на лошадей',23)
text(x,1325,'и сам выбирает их у заводчиков.',23)
text(x,1390,'Выпас для четырёх лошадей.',23)
text(x,1530,'Большое поле',34,green,'Georgia Bold')
text(x,1600,'1   →   4   →   9   →   16',31,rust,'Arial Bold')
text(x,1680,'Каждый участок засеваем целиком.',23)
text(x,1730,'Внутри — длинные ряды посевов.',23)
text(x,1780,'Отдельные растения поливать',23)
text(x,1815,'и собирать вручную не нужно.',23)
im.save(out/'RANCH_PLAN.png')
