# Builds Assets/_Project/Data/Classes/passives.csv: six branches spread round the start, keystones at the strand
# ends, bridge points between neighbouring branches, suggested paths (Docs/ClassW0.md P1, P1b).
# The six resistance points at the end of the sheet (int_rf int_rc int_rl str_rp str_rd str_rh, 2027-01-02) were added
# by hand and are not made here: keep those lines when the sheet is written again.
# python3 DevTools/PassiveTree/build.py Assets/_Project/Data/Classes/passives.csv [preview.png]
import math, sys

nodes = {}   # id -> dict
order = []
pos = {}

W, M, F, A, S = 'warrior', 'fire_mage', 'archer|gunner|hunter|artillery|alchemist', 'summoner', 'storm_caller'
P = 'priest'

# Branch angles on the screen (y grows down, so the angle turns clockwise): 지능 east, then round the clock.
ANGLE = {'int': 0, 'dex': 60, 'exp': 120, 'str': 180, 'grd': 240, 'sum': 300}
SCALE = 1.3
RING = ['int', 'dex', 'exp', 'str', 'grd', 'sum']   # each one's next is its clockwise neighbour

def spot(branch, r, off):
    a = math.radians(ANGLE[branch] + off)
    r *= SCALE
    return r * math.cos(a), r * math.sin(a)

def _cross(p, q, r, s):
    def o(a, b, c): return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    return o(p, q, r) * o(p, q, s) < 0 and o(r, s, p) * o(r, s, q) < 0

def _fits(cell, links, kind=''):
    if cell in pos: return False
    # A keystone's big ring keeps clear of its neighbours (drawn a third bigger than a notable's).
    for q, other in pos.items():
        big = kind == 'keystone' or nodes[other]['kind'] == 'keystone'
        if big and math.dist(cell, q) < (2 if kind == 'keystone' and nodes[other]['kind'] == 'keystone' else 1.4): return False
    others = [(nodes[o]['x'], nodes[o]['y']) for o in filter(None, links.split('|'))]
    if any(math.dist(cell, o) > 2.3 for o in others): return False
    for o in others:
        for n in nodes.values():
            for m in filter(None, n['links'].split('|')):
                a, b2 = (n['x'], n['y']), (nodes[m]['x'], nodes[m]['y'])
                if o in (a, b2): continue
                if _cross(cell, o, a, b2): return False
    # the new point does not sit on a link already drawn
    for n in nodes.values():
        for m in filter(None, n['links'].split('|')):
            a, b2 = (n['x'], n['y']), (nodes[m]['x'], nodes[m]['y'])
            d = math.dist(a, b2); t = ((cell[0] - a[0]) * (b2[0] - a[0]) + (cell[1] - a[1]) * (b2[1] - a[1])) / (d * d)
            if 0 < t < 1 and math.dist(cell, (a[0] + t * (b2[0] - a[0]), a[1] + t * (b2[1] - a[1]))) < 0.45: return False
    # no other point sits on the new links
    for o in others:
        for q in pos:
            if q == o: continue
            d = math.dist(cell, o); t = ((q[0] - cell[0]) * (o[0] - cell[0]) + (q[1] - cell[1]) * (o[1] - cell[1])) / (d * d)
            if 0 < t < 1 and math.dist(q, (cell[0] + t * (o[0] - cell[0]), cell[1] + t * (o[1] - cell[1]))) < 0.45: return False
    return True

def add(id, name, at, links, stats='', kind='', effects='', path=''):
    """at: where the point would like to be; it takes the nearest free cell whose links stay short and clear."""
    assert id not in nodes, id
    cells = sorted(((round(at[0]) + dx, round(at[1]) + dy) for dx in range(-2, 3) for dy in range(-2, 3)), key=lambda c: math.dist(c, at))
    cell = next((c for c in cells if _fits(c, links, kind)), None)
    assert cell, (id, at)
    x, y = cell
    nodes[id] = dict(id=id, name=name, x=x, y=y, links=links, stats=stats, kind=kind, effects=effects, path=path)
    pos[(x, y)] = id
    order.append(id)
    return id

def strand(branch, parent, off, r0, items, path='', dr=1.0):
    """items: (id, name, stats[, kind[, effects]]); one after another outwards along the angle off."""
    last, r = parent, r0
    for it in items:
        if it is None:
            r += dr
            continue
        kind = it[3] if len(it) > 3 else ''
        eff = it[4] if len(it) > 4 else ''
        last = add(it[0], it[1], spot(branch, r, off), last, it[2], kind, eff, path)
        r += dr
    return last

def tip(branch, parent, r, off, item, path=''):
    kind = item[3] if len(item) > 3 else ''
    eff = item[4] if len(item) > 4 else ''
    return add(item[0], item[1], spot(branch, r, off), parent, item[2], kind, eff, path)

# P1c (Docs/PassiveTreeP1c.md): longer ways to the keystones. One more small point before each side strand's keystone,
# three before each keystone of a middle strand's fork, all of the strand's own stat. New ids count on from 30.
EXTRA = {
    'str_k2': [('칼끝 세우기', 'Melee:Damage+6%;AttackSpeed+3%')],
    'str_k3': [('버티는 몸', 'Armor+8%;MaxHealth+3%')],
    'str_k1': [('큰 걸음', 'MaxHealth+5%'), ('두꺼운 목', 'MaxHealth+4%;Armor+5%'), ('거구', 'MaxHealth+6%')],
    'str_k4': [('발 디딤', 'Melee:Damage+6%'), ('칼 뽑기', 'Melee:Damage+5%;CritChance+1'), ('한 호흡', 'Melee:Damage+8%')],
    'str_k5': [('거친 숨', 'Melee:Damage+5%;MaxHealth+2%'), ('짐승 발톱', 'Melee:Damage+7%'), ('피 냄새', 'Melee:AttackSpeed+5%')],
    'grd_k1': [('굳은 성벽', 'Armor+10%')],
    'grd_k2': [('맑은 숨', 'HealthRegen+1;MaxHealth+2%')],
    'grd_k3': [('맹세의 빛', 'Armor+6%'), ('굳센 결의', 'MaxHealth+4%'), ('빛의 방벽', 'Armor+6%;MaxHealth+2%')],
    'grd_k5': [('결계 다루기', 'Armor+5%;HealthRegen+1'), ('나누는 힘', 'MaxHealth+4%'), ('희생의 각오', 'Armor+8%')],
    'grd_k4': [('북소리', 'SkillDuration+6%'), ('함성', 'SkillDuration+5%;HealthRegen+1'), ('전장의 가락', 'SkillDuration+8%')],
    'sum_k3': [('넋 부르기', 'Summon:Damage+6%;MaxMana+5')],
    'sum_k2': [('긴 약속', 'SkillDuration+8%')],
    'sum_k5': [('정령 맞이', 'Summon:Damage+5%;MaxHealth+2%'), ('깃드는 힘', 'Melee:Damage+5%'), ('하나 되기', 'MaxHealth+4%;Summon:Damage+4%')],
    'sum_k1': [('호령', 'Summon:Damage+8%'), ('정령 무리', 'Summon:Damage+6%'), ('군주의 위엄', 'Summon:Damage+10%')],
    'sum_k4': [('받침대', 'Summon:Damage+6%'), ('단단한 포신', 'Summon:Damage+5%;Armor+4%'), ('포대 손질', 'Summon:Damage+8%')],
    'int_k1': [('불길', 'Fire:Damage+8%')],
    'int_k6': [('번개 줄기', 'Lightning:Damage+8%')],
    'int_k2': [('원소 섞기', 'Fire:Damage+5%;Cold:Damage+5%'), ('원소 흐름', 'Lightning:Damage+5%;Magic:Damage+4%'), ('넘치는 힘', 'Magic:Damage+8%')],
    'int_k4': [('마나 물길', 'ManaRegen+1'), ('맑은 정신', 'MaxMana+15'), ('돌아오는 마나', 'ManaRegen+1;Magic:Damage+4%')],
    'int_k3': [('시곗바늘', 'CooldownRecovery+5%'), ('느린 모래', 'SkillDuration+6%'), ('시간 다루기', 'CooldownRecovery+6%;Magic:Damage+4%')],
    'int_k5': [('찬 바람', 'Cold:Damage+8%'), ('얼음 결정', 'Cold:Damage+6%;Magic:Damage+3%'), ('얼어붙은 땅', 'Cold:Damage+10%')],
    'dex_k3': [('노려보기', 'CritChance+2')],
    'dex_k2': [('바람 타기', 'MoveSpeed+3%;AttackSpeed+2%')],
    'dex_k1': [('날 선 화살촉', 'Damage+5%'), ('힘껏 당기기', 'Ranged:Damage+8%'), ('꿰뚫기', 'Damage+6%')],
    'dex_k4': [('빠른 장전', 'Ranged:AttackSpeed+5%'), ('손놀림', 'Ranged:AttackSpeed+4%;Ranged:Damage+3%'), ('연속 사격', 'Ranged:AttackSpeed+6%')],
    'dex_k5': [('발소리 죽이기', 'CritChance+2'), ('그늘', 'CritDamage+10'), ('어둠 속 칼날', 'CritChance+2;CritDamage+10')],
    'exp_k3': [('먼 지평선', 'MoveSpeed+3%')],
    'exp_k1': [('곡괭이 날', 'MiningSpeed+15%')],
    'exp_k4': [('지도 읽기', 'CooldownRecovery+4%'), ('여행 감각', 'ItemRarity+5%'), ('낯선 길', 'CooldownRecovery+5%;MoveSpeed+2%')],
    'exp_k2': [('금빛 먼지', 'ItemRarity+6%'), ('보석 감별', 'ItemRarity+5%'), ('손재주', 'ItemRarity+8%')],
}
_next = {}
def more(kid):
    """The small points before a keystone (EXTRA), with new ids."""
    b = kid[:3]
    out = []
    for name, stats in EXTRA[kid]:
        _next[b] = _next.get(b, 30)
        out.append((f'{b}{_next[b]}', name, stats))
        _next[b] += 1
    return out

def fork(branch, parent, off, r0, item, path=''):
    """A keystone at the end of its own short strand off a middle strand: the EXTRA points at r0, r0+1.. then it."""
    return strand(branch, parent, off, r0, more(item[0]) + [item], path=path)

SIDE = {'int': 22}   # the side strands' angle; wider than the middle fork's

def link(a, b):
    nodes[a]['links'] += ('|' if nodes[a]['links'] else '') + b

add('start', '시작', (0, 0), '', kind='start')

# Each branch: a trunk of three (the third a notable hub), then three strands at -16°, 0 and +16° whose ends carry
# the keystones; the middle one forks. Mixed near the start, the branch's own stat nearer the ends.

# ---- 힘 (west): melee. -: toward 탐험, +: toward 수호.
b = 'str'
strand(b, 'start', 0, 1.7, [('str1', '단련', 'MaxHealth+5%'), ('str2', '근력', 'Melee:Damage+8%'), ('str4', '강철 피부', 'MaxHealth+10%;Armor+10%', 'notable')], path=W)
strand(b, 'str4', -SIDE.get(b, 20), 5, [('str5', '베기 연습', 'Melee:Damage+8%'), ('str6', '빠른 손', 'Melee:AttackSpeed+6%'), ('str7', '광전사', 'Melee:Damage+15%;AttackSpeed+5%', 'notable'),
                           ('str15', '칼날 춤', 'Melee:AttackSpeed+6%'), *more('str_k2'), ('str_k2', '광전사의 피', 'Armor-30%', 'keystone', 'berserk_blood:50/30')], path=W)
c = strand(b, 'str4', 0, 5, [('str3', '두꺼운 가죽', 'Armor+8%;Melee:Damage+4%'), ('str11', '무기 숙련', 'Melee:SkillRank+1', 'notable'), ('str16', '짓누르기', 'Melee:Damage+10%')], path=W)
fork(b, c, -10, 8, ('str_k1', '거인', 'MaxHealth*25%;MoveSpeed-10%;AttackSpeed-5%', 'keystone'), path=W)
fork(b, c, 0, 8, ('str_k4', '일섬', 'Melee:Damage+10%;AttackSpeed-10%', 'keystone', 'first_strike:60'))
fork(b, c, 10, 8, ('str_k5', '야수화', 'Melee:Damage*20%;MaxHealth+10%;MaxMana-40;Magic:Damage-30%', 'keystone'))
strand(b, 'str4', SIDE.get(b, 20), 5, [('str8', '숨 고르기', 'HealthRegen+1;MaxHealth+3%'), ('str13', '굵은 뼈', 'MaxHealth+6%'), ('str14', '거인의 핏줄', 'MaxHealth+8%;Melee:Damage+6%', 'notable'),
                          ('str17', '분쇄', 'Melee:Damage+10%;CritDamage+10'), *more('str_k3'), ('str_k3', '불굴', 'Armor+30%;Damage-10%', 'keystone', 'thorns:30')])

# ---- 수호 (north-west): armour, wards, healing. -: toward 힘, +: toward 소환.
b = 'grd'
strand(b, 'start', 0, 1.7, [('grd1', '방비', 'Armor+6%'), ('grd2', '굳은 다짐', 'MaxHealth+4%'), ('grd4', '수호자', 'Armor+12%;MaxHealth+5%', 'notable')], path=W + '|' + A + '|' + P)
strand(b, 'grd4', -SIDE.get(b, 20), 5, [('grd3', '방패의 마음', 'Armor+10%'), ('grd5', '단단한 뜻', 'Armor+8%;MaxHealth+3%'), ('grd6', '성채', 'Armor+12%;HealthRegen+1', 'notable'),
                           ('grd13', '버틸 힘', 'Armor+10%'), *more('grd_k1'), ('grd_k1', '철벽', 'Armor*30%;Damage-10%', 'keystone')])
c = strand(b, 'grd4', 0, 5, [('grd10', '보호막 다루기', 'MaxHealth+4%'), ('grd11', '빛의 방패', 'Armor+6%', '', 'roll_ward:6/2/8'), ('grd12', '방벽', 'MaxHealth+6%;Armor+6%', 'notable')], path=P)
fork(b, c, -10, 8, ('grd_k3', '수호자의 맹세', 'MoveSpeed-5%', 'keystone', 'roll_ward:15/4/6;ward_damage:20'))
fork(b, c, 0, 8, ('grd_k5', '희생의 결계', 'MaxHealth-10%', 'keystone', 'roll_ward:10/3/5;ward_damage:30'))
fork(b, c, 10, 8, ('grd_k4', '전장의 노래', 'SkillDuration+30%;HealthRegen+3;Damage-10%', 'keystone'))
strand(b, 'grd4', SIDE.get(b, 20), 5, [('grd7', '보호의 손', 'HealthRegen+1'), ('grd8', '돌보는 손길', 'HealthRegen+1;MaxHealth+3%'), ('grd9', '되살아남', 'HealthRegen+2', 'notable'),
                          ('grd15', '숨 돌리기', 'HealthRegen+1;MaxHealth+3%'), *more('grd_k2'), ('grd_k2', '끈질긴 생명', 'HealthRegen+6;MaxMana-20', 'keystone', 'kill_heal:3')], path=A + '|' + P)

# ---- 소환 (north-east): spirits, things set down, souls. -: toward 수호, +: toward 지능.
b = 'sum'
strand(b, 'start', 0, 1.7, [('sum1', '교감', 'Summon:Damage+8%;MaxMana+10'), ('sum2', '부름', 'Summon:Damage+8%'), ('sum3', '정령의 벗', 'Summon:Damage+12%;MaxHealth+5%', 'notable')], path=A)
strand(b, 'sum3', -SIDE.get(b, 20), 5, [('sum9', '정령의 숨', 'HealthRegen+1;MaxMana+10'), ('sum10', '빛의 결속', 'Summon:Damage+8%;HealthRegen+1', 'notable'), ('sum14', '넋 거두기', 'MaxMana+15;Summon:Damage+5%'),
                           ('sum15', '혼불', 'Summon:Damage+8%'), *more('sum_k3'), ('sum_k3', '영혼 수확', 'MaxHealth-10%', 'keystone', 'kill_heal:2;kill_mana:6')])
c = strand(b, 'sum3', 0, 5, [('sum4', '정령 군주', 'Summon:SkillRank+1;SkillDuration+10%', 'notable'), ('sum6', '무리의 힘', 'Summon:Damage+12%'), ('sum12', '정령왕의 벗', 'Summon:Damage+10%;MaxHealth+5%', 'notable')], path=A)
fork(b, c, -10, 8, ('sum_k5', '정령 빙의', 'Melee:Damage*20%;MaxHealth+10%;Summon:Damage-40%', 'keystone'))
fork(b, c, 0, 8, ('sum_k1', '군주의 명령', 'Summon:SkillRank+1;Summon:Damage+20%;MaxHealth-15%', 'keystone'), path=A)
fork(b, c, 10, 8, ('sum_k4', '포대 장인', 'Summon:Damage*25%;MoveSpeed-15%', 'keystone'))
strand(b, 'sum3', SIDE.get(b, 20), 5, [('sum5', '긴 부름', 'SkillDuration+10%'), ('sum7', '정령 다루기', 'Summon:Damage+6%'), ('sum8', '맺은 약속', 'SkillDuration+12%', 'notable'),
                          ('sum13', '오랜 부름', 'SkillDuration+8%;Summon:Damage+5%'), *more('sum_k2'), ('sum_k2', '영원한 계약', 'SkillDuration+40%;CooldownRecovery-15%', 'keystone')], path=A)

# ---- 지능 (east): the three elements, mana, time. -: toward 소환, +: toward 민첩.
b = 'int'
strand(b, 'start', 0, 1.7, [('int1', '집중', 'Magic:Damage+6%;MaxMana+15'), ('int2', '주문 연구', 'Magic:Damage+6%;ManaRegen+1'), ('int20', '비전', 'Magic:Damage+10%;MaxMana+10', 'notable')], path=M + '|' + S)
strand(b, 'int20', -SIDE.get(b, 20), 5, [('int3', '불씨', 'Fire:Damage+10%'), ('wfire1', '불꽃 깃든 무기', 'FireDamage+3;Fire:Damage+5%'), ('int4', '업화', 'Fire:Damage+20%', 'notable'),
                            ('int9', '화염 숙련', 'Fire:SkillRank+1', 'notable'), *more('int_k1'), ('int_k1', '업화의 군주', 'Fire:Damage+20%;Cold:Damage-30%', 'keystone', 'vs_burning:25;crit_burn:20')], path=M)
c = strand(b, 'int20', 0, 5, [('int12', '명상', 'CooldownRecovery+10%'), ('int16', '마나 샘', 'MaxMana+20;Magic:Damage+5%'), ('int17', '깊은 샘', 'ManaRegen+2;Magic:Damage+6%', 'notable')], path=M + '|' + S)
add('int18', '흐르는 마나', spot(b, 8, -7), c, 'ManaRegen+1;Magic:Damage+5%', path=M)
add('int19', '주문 다듬기', spot(b, 8, 7), c, 'Magic:Damage+6%;CooldownRecovery+4%', path=S)
fork(b, 'int18', -15, 9, ('int_k2', '원소 폭주', 'Fire:Damage+10%;Cold:Damage+10%;Lightning:Damage+10%;MaxMana-30;MaxHealth-10%', 'keystone', 'vs_triple:40'), path=M)
fork(b, 'int18', -5, 9, ('int_k4', '마나 순환', 'ManaRegen+3;MaxHealth-10%', 'keystone', 'kill_mana:6'))
fork(b, 'int19', 5, 9, ('int_k3', '시간 왜곡', 'CooldownRecovery+20%;SkillDuration-25%', 'keystone'), path=S)
fork(b, 'int19', 15, 9, ('int_k5', '영구 동토', 'Cold:Damage+20%;Fire:Damage-30%', 'keystone', 'crit_chill:2;vs_chilled:25'))
strand(b, 'int20', SIDE.get(b, 20), 5, [('int7', '전류', 'Lightning:Damage+10%'), ('int5', '서리', 'Cold:Damage+10%'), ('int8', '벼락', 'Lightning:Damage+20%;AttackSpeed+3%', 'notable'),
                           ('int11', '번개 숙련', 'Lightning:SkillRank+1', 'notable'), *more('int_k6'), ('int_k6', '천둥의 사슬', 'CritChance+3;Cold:Damage-30%', 'keystone', 'paralyze_more:100;vs_paralyzed:25')], path=S)

# ---- 민첩 (south-east): shooting, criticals, speed. -: toward 지능, +: toward 탐험.
b = 'dex'
strand(b, 'start', 0, 1.7, [('dex1', '날렵함', 'AttackSpeed+4%'), ('dex2', '겨누기', 'Ranged:Damage+8%'), ('dex4', '명사수', 'Ranged:Damage+12%;CritChance+2', 'notable')], path=F)
strand(b, 'dex4', -SIDE.get(b, 20), 5, [('dex3', '눈썰미', 'CritChance+2'), ('dex8', '급소 노리기', 'CritDamage+10;Ranged:Damage+4%'), ('dex10', '급소', 'CritChance+3;CritDamage+20', 'notable'),
                           ('dex18', '첫 화살', 'CritChance+2;Ranged:Damage+5%'), *more('dex_k3'), ('dex_k3', '사냥꾼의 눈', 'CritChance+8;Damage-10%', 'keystone', 'first_strike:40')], path=F)
c = strand(b, 'dex4', 0, 5, [('dex13', '긴 시위', 'Ranged:Damage+8%'), ('dex11', '연사', 'Ranged:SkillRank+1', 'notable'), ('dex17', '화살 세례', 'Ranged:AttackSpeed+8%;Ranged:Damage+6%', 'notable')], path=F)
fork(b, c, -10, 8, ('dex_k1', '유리 대포', 'Damage*20%;MaxHealth-25%', 'keystone'), path=F)
fork(b, c, 0, 8, ('dex_k4', '연발 탄창', 'Ranged:AttackSpeed*20%;MoveSpeed-10%', 'keystone'))
fork(b, c, 10, 8, ('dex_k5', '그림자 걸음', 'CritChance+5;CritDamage+40;MaxHealth-15%', 'keystone'))
strand(b, 'dex4', SIDE.get(b, 20), 5, [('dex5', '가벼운 발', 'MoveSpeed+3%'), ('dex6', '도약', 'MoveSpeed+3%;AttackSpeed+3%'), ('dex7', '바람 걸음', 'MoveSpeed+6%;AttackSpeed+5%', 'notable'),
                          ('dex15', '날랜 몸', 'MoveSpeed+4%'), *more('dex_k2'), ('dex_k2', '바람의 춤', 'MoveSpeed+15%;Armor-25%', 'keystone', 'roll_ward:8/2/5')])

# ---- 탐험 (south-west): mining, finding, wandering. -: toward 민첩, +: toward 힘.
b = 'exp'
strand(b, 'start', 0, 1.7, [('exp1', '길잡이', 'MoveSpeed+2%'), ('exp2', '살피기', 'ItemRarity+4%'), ('exp7', '보물 지도', 'MoveSpeed+4%;ItemRarity+6%', 'notable')])
strand(b, 'exp7', -SIDE.get(b, 20), 5, [('exp3', '먼 길', 'MoveSpeed+3%'), ('exp4', '방랑의 발', 'MoveSpeed+4%;HealthRegen+1', 'notable'), ('exp5', '바람 냄새', 'MoveSpeed+3%'),
                           ('exp9', '지름길', 'MoveSpeed+4%;CooldownRecovery+4%'), *more('exp_k3'), ('exp_k3', '방랑자', 'MoveSpeed+12%;MaxHealth-10%', 'keystone', 'kill_heal:2')])
c = strand(b, 'exp7', 0, 5, [('luck1', '행운', 'ItemRarity+5%'), ('luck2', '보물 사냥꾼', 'ItemRarity+12%', 'notable'), ('luck3', '반짝이는 눈', 'ItemRarity+6%')])
fork(b, c, -6, 8, ('exp_k4', '모험가의 감', 'CooldownRecovery+15%;ItemRarity+10%;Damage-10%', 'keystone'))
fork(b, c, 6, 8, ('exp_k2', '황금 손', 'ItemRarity+30%;Damage-10%', 'keystone'))
strand(b, 'exp7', SIDE.get(b, 20), 5, [('mine1', '곡괭이질', 'MiningSpeed+15%'), ('exp6', '깊이 파기', 'MiningSpeed+10%;ItemRarity+3%'), ('mine2', '광부', 'MiningSpeed+25%;ItemRarity+5%', 'notable'),
                          ('mine3', '단단한 팔', 'MiningSpeed+15%;MaxHealth+3%'), *more('exp_k1'), ('exp_k1', '광부의 혼', 'MiningSpeed+60%;AttackSpeed-5%', 'keystone')])

# ---- Bridges: between each branch and its clockwise neighbour, a point about the middle of the strands and two
# near their ends, mixing both. (anchor on this branch's + strand, anchor on the next one's - strand, points)
bridges = {
    ('int', 'dex'): ('int7', 'dex3', [('br_id1', '번개 화살', 'Lightning:Damage+6%;Ranged:Damage+6%')],
                     'int11', 'dex18', [('br_id2', '마법 화살', 'Magic:Damage+6%;CritChance+2'), ('br_id3', '원소 사수', 'Ranged:Damage+8%;Cold:Damage+6%', 'notable')]),
    ('dex', 'exp'): ('dex5', 'exp3', [('br_de1', '발 빠른 사냥꾼', 'MoveSpeed+4%;Ranged:Damage+4%')],
                     'dex15', 'exp9', [('br_de2', '추적', 'MoveSpeed+3%;CritChance+2'), ('br_de3', '사냥길', 'ItemRarity+6%;Ranged:Damage+6%', 'notable')]),
    ('exp', 'str'): ('mine1', 'str5', [('br_es1', '곡괭이 휘두르기', 'MiningSpeed+10%;Melee:Damage+5%')],
                     'mine3', 'str15', [('br_es2', '광산 노동', 'MaxHealth+4%;MiningSpeed+10%'), ('br_es3', '광부의 주먹', 'Melee:Damage+10%;ItemRarity+4%', 'notable')]),
    ('str', 'grd'): ('str8', 'grd3', [('br_sg1', '버티기', 'Armor+8%;MaxHealth+3%')],
                     'str17', 'grd13', [('br_sg2', '방패 밀치기', 'Melee:Damage+6%;Armor+6%'), ('br_sg3', '선봉', 'MaxHealth+6%;Armor+8%', 'notable')]),
    ('grd', 'sum'): ('grd7', 'sum9', [('br_gs1', '보살핌', 'HealthRegen+1;Summon:Damage+5%')],
                     'grd15', 'sum15', [('br_gs2', '수호령', 'Summon:Damage+6%;Armor+6%'), ('br_gs3', '지키는 정령', 'Summon:Damage+8%;HealthRegen+1', 'notable')]),
    ('sum', 'int'): ('sum5', 'int3', [('br_si1', '불 정령', 'Summon:Damage+5%;Fire:Damage+6%')],
                     'sum13', 'int9', [('br_si2', '부르는 주문', 'Magic:Damage+5%;SkillDuration+6%'), ('br_si3', '정령 마법', 'Summon:Damage+8%;Magic:Damage+8%', 'notable')]),
}
for (a, b2), (ia, ib, inner, oa, ob, outer) in bridges.items():
    base = ANGLE[a] + 30
    # inner: one point on the border between the strands' 2nd points
    (pid, pname, pstats, *rest) = inner[0]
    add(pid, pname, spot(a, 6, 30), ia + '|' + ib, pstats, *rest)
    # outer: two points either side of the border, between the 4th points
    p1, p2 = outer
    add(p1[0], p1[1], spot(a, 8.3, 25), oa, p1[2], *p1[3:])
    add(p2[0], p2[1], spot(a, 8.3, 35), p1[0] + '|' + ob, p2[2], *p2[3:])

rows = ['id,name,x,y,links,stats,kind,effects,path',
        '# 특성 트리(Docs/ClassW0.md P1·P1b, DevTools/PassiveTree/build.py가 만든다). 갈래 여섯을 시작점 둘레에: 지능(동) 민첩(남동) 탐험(남서) 힘(서) 수호(북서) 소환(북동). 이웃 갈래 사이의 br_ 점이 다리. kind는 start·notable·keystone(규칙을 뒤집는 큰 점, 대가가 있다). effects는 장비 효과 문법(Docs/Gear.md). path는 그 점이 추천 길에 있는 클래스 id(|로 나눔)']
for id in order:
    n = nodes[id]
    rows.append(','.join(str(n[k]) for k in ['id', 'name', 'x', 'y', 'links', 'stats', 'kind', 'effects', 'path']))
open(sys.argv[1], 'w', encoding='utf-8').write('\n'.join(rows) + '\n')

# ---- Checks: links short, no two links crossing, nothing too close.
edges = set()
for n in nodes.values():
    for o in filter(None, n['links'].split('|')):
        edges.add(tuple(sorted((n['id'], o))))
def xy(i): return nodes[i]['x'], nodes[i]['y']
long = [(a, b, round(math.dist(xy(a), xy(b)), 2)) for a, b in edges if math.dist(xy(a), xy(b)) > 2.3]
def cross(e, f):
    if set(e) & set(f): return False
    p, q, r, s = xy(e[0]), xy(e[1]), xy(f[0]), xy(f[1])
    def o(a, b, c): return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    return o(p, q, r) * o(p, q, s) < 0 and o(r, s, p) * o(r, s, q) < 0
el = sorted(edges)
crossing = [(e, f) for i, e in enumerate(el) for f in el[i + 1:] if cross(e, f)]
# a point lying on a link it is not part of
onlink = []
for e in el:
    for n in nodes:
        if n in e: continue
        p, q, r = xy(e[0]), xy(e[1]), xy(n)
        d = math.dist(p, q)
        t = ((r[0] - p[0]) * (q[0] - p[0]) + (r[1] - p[1]) * (q[1] - p[1])) / (d * d)
        if 0 < t < 1 and math.dist(r, (p[0] + t * (q[0] - p[0]), p[1] + t * (q[1] - p[1]))) < 0.45: onlink.append((n, e))
ks = [n for n in nodes.values() if n['kind'] == 'keystone']
print(len(nodes), 'points,', len(ks), 'keystones,', sum(1 for n in nodes.values() if n['kind'] == 'notable'), 'notables,', len(edges), 'links')
print('long links', long)
print('crossing', crossing)
print('point on a link', onlink)
for c in [W, M, F, A, S]:
    print(c, sum(1 for n in nodes.values() if c in n['path'].split('|')))

if len(sys.argv) > 2:
    from PIL import Image, ImageDraw
    s, pad = 28, 30
    xs = [n['x'] for n in nodes.values()]; ys = [n['y'] for n in nodes.values()]
    img = Image.new('RGB', ((max(xs) - min(xs)) * s + 2 * pad, (max(ys) - min(ys)) * s + 2 * pad), (16, 18, 34))
    d = ImageDraw.Draw(img)
    P = lambda i: ((nodes[i]['x'] - min(xs)) * s + pad, (nodes[i]['y'] - min(ys)) * s + pad)
    for a, b in edges: d.line([P(a), P(b)], fill=(90, 90, 140), width=2)
    col = {'str': (220, 80, 60), 'dex': (80, 200, 90), 'int': (80, 140, 240), 'sum': (190, 110, 230), 'grd': (230, 200, 80), 'exp': (90, 200, 200), 'br_': (240, 240, 240), 'sta': (255, 255, 255)}
    for i, n in nodes.items():
        key = 'br_' if i.startswith('br_') else ('exp' if i[:4] in ('mine', 'luck') else ('int' if i.startswith('w') else i[:3]))
        r = 9 if n['kind'] == 'keystone' else 6 if n['kind'] == 'notable' else 4
        x, y = P(i)
        d.ellipse([x - r, y - r, x + r, y + r], fill=col.get(key, (255, 0, 255)))
    img.save(sys.argv[2])
