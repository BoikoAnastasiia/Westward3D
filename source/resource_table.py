"""Generate the readable draft from data/design/resources.json."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
def render(data):
    items = data['items']
    lines = ['# Ресурсы и работы на ранчо', '',
             '[Дом и уборка](HOME.md) · [Ранчо](RANCH.md) · [Данные](../data/design/resources.json)', '',
             'Черновик для обсуждения. Числа обозначают игровые порции, связки и наборы. На ранчо продаём в любой день, покупателя не ждём. Последний столбец — только подпись. Прочерк означает, что прямую продажу пока не предлагаем. Вещи с единственным источником «Находка» не возобновляются при уборке.', '']
    group = None
    def names(values):
        return ', '.join(f"{items[key]['name']} × {n}" for key,n in values.items())
    for key,item in items.items():
        if group != item['group']:
            if group:
                lines.append('')
            group = item['group']
            lines += ['## '+group, '', '| Предмет | Как получить | Где искать | Применение | Кто купит |','|---|---|---|---|---|']
        sources = ', '.join(data['sources'][s] for s in item['sources'])
        lines.append(' | '.join(['',item['name'],sources,item['where'],item['use'],item['buyer'] or '—','']).strip())
    lines += ['', '## Распределение добычи', '', 'Каждая строка означает выбор между едой и продажей одной партии. После переработки выручки за неё нет.', '']
    for k,n in data['food_yield'].items():
        lines.append(f"- {items[k]['name']} → {n} порц. еды")
    lines += ['', '## Пробные работы', '', 'Работы расходуют часы [дня ветерана](TIME.md). Ноль означает, что действие выполняется сразу. Для стекла сначала нужна выправленная рама. Косметические изменения сохраняются за выбранным местом.', '', '| Действие | Расход | Результат | Часов |','|---|---|---|---:|']
    for job in data['jobs'].values():
        result = names(job['output']) if 'output' in job else 'Меняется вид дома или двора'
        lines.append(f"| {job['name']} | {names(job['cost'])} | {result} | {job['hours']} |")
    return '\n'.join(lines)+'\n'

if __name__ == '__main__':
    data = json.loads((ROOT/'data/design/resources.json').read_text(encoding='utf-8'))
    (ROOT/'design/RESOURCES.md').write_text(render(data),encoding='utf-8')
