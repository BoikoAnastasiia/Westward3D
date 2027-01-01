"""Значки предметов: маленькие живописные натюрморты. Модели — в папке source/icons, свет и отделка — в kit.py.

Запуск: [ONLY=имя,имя] [PX=768] [SPP=64] [SAVE=1] /Applications/Blender.app/Contents/MacOS/Blender -b -t 4 --python-exit-code 1 --python source/icons.py -- лист.png
Считает процессор, чтобы не занимать видеокарту; GPU=1 — быстрее, но игра рядом будет тормозить. Без SAVE=1 картинки остаются в .work/icons/raw. С SAVE=1 попадают в unity/Assets/Resources/Icons, 256 точек. Новый предмет — новая функция с его именем.
"""
import os, sys, time, traceback
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent / 'icons'))
import kit, food, stuff, kitbag, arms, extra

OUT = kit.ROOT / 'unity/Assets/Resources/Icons'; RAW = kit.WORK / 'raw'
ALL = {**food.ALL, **stuff.ALL, **kitbag.ALL, **arms.ALL, **extra.ALL}

SPARK = {'money': 3, 'nugget': 2, 'dust': 1, 'revolver_master': 2, 'rifle_master': 2, 'shotgun_master': 2, 'bow_master': 1, 'knife_master': 2, 'revolver_tuned': 2, 'knife_fine': 1}  # искры: полированный металл


def main():
    RAW.mkdir(parents=True, exist_ok=True); px, spp = int(os.environ.get('PX', 768)), int(os.environ.get('SPP', 64)); names = os.environ['ONLY'].split(',') if os.environ.get('ONLY') else list(ALL); pics, bad = [], 0
    for n in names:
        t = time.time(); kit.studio(px, spp); kit.MATTE = n in food.ALL; path = RAW / (n + '_big.png'); 
        try: kit.shoot(ALL[n], n, path)
        except Exception: traceback.print_exc(); print('Error in', n, flush=True); bad += 1; continue
        pic = kit.finish(kit.read(path)); pic = kit.glints(pic, SPARK[n]) if n in SPARK else pic; kit.write(RAW / (n + '.png'), pic); pics.append(pic); print('ICON', n, round(time.time() - t, 1), flush=True)
        if os.environ.get('SAVE') == '1' and n != 'revolver_tuned': kit.write(OUT / (n + '.png'), pic)
    if '--' in sys.argv: kit.proof(sys.argv[sys.argv.index('--') + 1], pics, int(os.environ.get('COLS', 4)))
    if bad: sys.exit(1)


main()
