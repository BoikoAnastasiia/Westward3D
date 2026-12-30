"""One activation in the alternative combat draft. Caller checks map and target."""
from dataclasses import dataclass, replace

from battle_trial import COMBAT as RULES, COST, SKILL, focus_gain

@dataclass(frozen=True)
class Turn:
    focus: int = 6
    initiative: int = 5
    mobility: int = 3
    steps: int = None
    belt: tuple = ()
    quartermaster: bool = False
    perks: tuple = ()
    action: bool = True
    loaded: int = 6
    capacity: int = 6
    spare: int = 6
    used: frozenset = frozenset()
    closed: bool = False

    def __post_init__(self):
        if len(self.perks)>4 or len(set(self.perks))!=len(self.perks):
            raise ValueError('Перки')
        if type(self.mobility) is not int or not 1 <= self.mobility <= 10 or len(self.belt)>1+int(self.quartermaster):
            raise ValueError('Подвижность или пояс')
        if self.steps is None:
            object.__setattr__(self,'steps',2+(self.mobility-1)//2)

    def throw(self, item, distance, clear=True):
        if (self.closed or not self.action or item not in self.belt or
                item not in ('smoke','flash','powder','nail','fire') or not clear or not 1<=distance<=4 or self.focus < COST['bomb']):
            raise ValueError('Бросок недоступен')
        belt=list(self.belt)
        belt.remove(item)
        return replace(self,action=False,focus=self.focus-COST['bomb'],belt=tuple(belt))

    def play(self, move):
        if self.closed:
            raise ValueError('Ход завершён')
        if move == 'step' and self.steps:
            return replace(self, steps=self.steps-1)
        if move == 'end':
            return replace(self, closed=True)
        cost = SKILL['aim'] + COST['shot'] if move == 'aim' else SKILL.get(move, COST.get(move))
        if cost is None or self.focus < cost or move in self.used:
            raise ValueError('Приём недоступен')
        if move in SKILL and move not in self.perks:
            raise ValueError('Приём не изучен')
        main = move == 'aim' or move in RULES['big_actions']
        if main and not self.action:
            raise ValueError('Большое действие уже было')
        if move in ('shot','aim','watch','hip') and not self.loaded:
            raise ValueError('Нужно зарядить оружие')
        if move=='hip' and self.capacity!=6:
            raise ValueError('Нужен револьвер')
        load = 0
        if move in ('reload','fast_reload'):
            load = min(self.capacity-self.loaded,self.spare)
            if not load:
                raise ValueError('Нечего заряжать')
        return replace(self,focus=self.focus-cost, steps=self.steps+2*(move=='dash'),
                       action=self.action and not main,used=self.used|{move},closed=move=='watch',
                       loaded=self.loaded+load-int(move in ('shot','aim','hip')),spare=self.spare-load)

    def next_turn(self):
        return Turn(perks=self.perks,mobility=self.mobility,belt=self.belt,quartermaster=self.quartermaster,
                    initiative=self.initiative,focus=min(RULES['focus']['carry'],self.focus)+focus_gain(self.initiative),loaded=self.loaded,capacity=self.capacity,
                    spare=self.spare,used=self.used & {'sand'})


def progression(people, xp, stats, spent=(), chosen=(), learned=()):
    limits=people['limits']
    if not 0<=xp<=limits['rank_xp'][-1]:
        raise ValueError('Опыт')
    rank=sum(xp>=v for v in limits['rank_xp'])
    total=limits['points_per_rank']*(rank-1)
    slots=sum(rank>=v for v in limits['perk_ranks'])
    if len(spent)>total or len(chosen)>slots:
        raise ValueError('Недостаточно рангов')
    for values,library in ((chosen,'perks'),(learned,'passives')):
        if len(values)!=len(set(values)) or not set(values)<=set(people[library]):
            raise ValueError('Недоступное умение')
    out=stats.copy()
    for key in spent:
        if key not in out or out[key]>=limits['stat_caps'][key]:
            raise ValueError('Характеристика')
        out[key]+=1
    return dict(rank=rank,stats=out,points=total-len(spent),slots=slots-len(chosen),
                perks=tuple(chosen),passives=tuple(learned))
