# Builds Assets/_Project/Data/Classes/passives.csv: six branches, keystones, suggested paths (Docs/ClassW0.md P1).
# python3 DevTools/PassiveTree/build.py Assets/_Project/Data/Classes/passives.csv
import sys
nodes = {}   # id -> dict
order = []
pos = {}

def add(id, name, x, y, links, stats='', kind='', effects='', path=''):
    assert id not in nodes, id
    assert (x, y) not in pos, (id, x, y, pos.get((x, y)))
    nodes[id] = dict(id=id, name=name, x=x, y=y, links=links, stats=stats, kind=kind, effects=effects, path=path)
    pos[(x, y)] = id
    order.append(id)

def chain(parent, step, items, path=''):
    """items: (id, name, stats, kind, effects); each one step from the last."""
    x0, y0 = nodes[parent]['x'], nodes[parent]['y']
    dirs = [step] + [(dx, dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (dx, dy) != (0, 0)]
    chosen = None
    for scale in (1, 2):
        for d in dirs:
            spots = [(x0 + d[0] * scale * (i + 1), y0 + d[1] * scale * (i + 1)) for i in range(len(items))]
            if all(p not in pos for p in spots):
                chosen = (d[0] * scale, d[1] * scale)
                break
        if chosen: break
    pass
    step = chosen
    px, py = x0, y0
    last = parent
    for it in items:
        id, name, stats = it[0], it[1], it[2]
        kind = it[3] if len(it) > 3 else ''
        eff = it[4] if len(it) > 4 else ''
        px, py = px + step[0], py + step[1]
        add(id, name, px, py, last, stats, kind, eff, path)
        last = id
    return last

W, M, F, A, S, R = 'warrior', 'fire_mage', 'archer', 'summoner', 'storm_caller', ''
add('start', '시작', 0, 0, '', kind='start')

chain('start', (-1, 1), [('grd1', '방비', 'Armor+6%'), ('grd2', '굳은 다짐', 'MaxHealth+4%')], path=W)
chain('grd2', (-1, 1), [('grd3', '방패의 마음', 'Armor+10%'), ('grd4', '수호자', 'Armor+15%;MaxHealth+5%', 'notable'),
                        ('grd5', '단단한 뜻', 'Armor+8%'), ('grd6', '성채', 'Armor+12%;HealthRegen+1', 'notable'),
                        ('grd_k1', '철벽', 'Armor*30%;Damage-10%', 'keystone')], path=W)
chain('start', (1, 1), [('exp1', '길잡이', 'MoveSpeed+2%'), ('exp2', '살피기', 'ItemRarity+4%')])
chain('exp2', (1, 1), [('mine1', '곡괭이질', 'MiningSpeed+15%'), ('mine2', '광부', 'MiningSpeed+25%;ItemRarity+5%', 'notable'),
                       ('mine3', '단단한 팔', 'MiningSpeed+15%'), ('exp_k1', '광부의 혼', 'MiningSpeed+60%;AttackSpeed-5%', 'keystone')])
# 힘 (west): body, melee, regen. Old ids kept where the tree had them.
chain('start', (-1, 0), [('str1', '단련', 'MaxHealth+5%'), ('str2', '근력', 'Melee:Damage+8%'), ('str3', '두꺼운 가죽', 'Armor+10%'),
                         ('str4', '강철 피부', 'MaxHealth+10%;Armor+15%', 'notable'), ('str12', '끈기', 'SkillDuration+15%'),
                         ('str13', '굵은 뼈', 'MaxHealth+6%'), ('str14', '거인의 핏줄', 'MaxHealth+8%;Melee:Damage+6%', 'notable'),
                         ('str_k1', '거인', 'MaxHealth*25%;MoveSpeed-10%;AttackSpeed-5%', 'keystone')], path=W)
chain('str2', (0, -1), [('str5', '베기 연습', 'Melee:Damage+8%')], path=W)
chain('str5', (-1, 0), [('str6', '빠른 손', 'Melee:AttackSpeed+6%'), ('str7', '광전사', 'Melee:Damage+15%;AttackSpeed+5%', 'notable'),
                        ('str11', '무기 숙련', 'Melee:SkillRank+1', 'notable'), ('str15', '칼날 춤', 'Melee:AttackSpeed+6%'),
                        ('str_k2', '광전사의 피', 'Armor-30%', 'keystone', 'low_health:50/30/0')], path=W)
chain('str7', (0, -1), [('str16', '짓누르기', 'Melee:Damage+8%'), ('str17', '분쇄', 'Melee:Damage+10%;CritDamage+10', 'notable')])
chain('str2', (0, 1), [('str8', '숨 고르기', 'HealthRegen+1')])
chain('str8', (-1, 0), [('str9', '질긴 몸', 'HealthRegen+1;MaxHealth+3%'), ('str10', '재생', 'HealthRegen+2;MaxHealth+5%', 'notable'),
                        ('str18', '버티기', 'Armor+10%'), ('str_k3', '불굴', 'Armor+30%;Damage-10%', 'keystone', 'thorns:30')])

# 민첩 (east): ranged, crit, speed.
chain('start', (1, 0), [('dex1', '날렵함', 'AttackSpeed+4%'), ('dex2', '겨누기', 'Ranged:Damage+8%'), ('dex3', '눈썰미', 'CritChance+2'),
                        ('dex4', '명사수', 'Ranged:Damage+15%;CritChance+2', 'notable'), ('dex12', '재빠른 손놀림', 'CooldownRecovery+8%'),
                        ('dex13', '긴 시위', 'Ranged:Damage+8%'), ('dex14', '저격', 'Ranged:Damage+12%;CritDamage+15', 'notable'),
                        ('dex_k1', '유리 대포', 'Damage*20%;MaxHealth-25%', 'keystone')], path=F)
chain('dex2', (0, -1), [('dex5', '가벼운 발', 'MoveSpeed+3%')], path=F)
chain('dex5', (1, 0), [('dex6', '도약', 'MoveSpeed+3%'), ('dex7', '바람 걸음', 'MoveSpeed+6%;AttackSpeed+5%', 'notable'),
                       ('dex11', '연사', 'Ranged:SkillRank+1', 'notable'), ('dex15', '날랜 몸', 'MoveSpeed+4%'),
                       ('dex_k2', '바람의 춤', 'MoveSpeed+15%;Armor-25%', 'keystone', 'roll_ward:8/2/5')], path=F)
chain('dex7', (0, -1), [('dex16', '속사', 'Ranged:AttackSpeed+6%'), ('dex17', '화살 세례', 'Ranged:AttackSpeed+8%;Ranged:Damage+6%', 'notable')])
chain('dex2', (0, 1), [('dex8', '급소 노리기', 'CritDamage+10')])
chain('dex8', (1, 0), [('dex9', '깊은 상처', 'CritDamage+10'), ('dex10', '급소', 'CritChance+3;CritDamage+20', 'notable'),
                       ('dex18', '첫 화살', 'CritChance+2'), ('dex_k3', '사냥꾼의 눈', 'CritChance+8;Damage-10%', 'keystone', 'first_strike:40')])

# 지능 (north): magic, the three elements, mana.
chain('start', (0, -1), [('int1', '집중', 'Magic:Damage+6%;MaxMana+15'), ('int2', '주문 연구', 'Magic:Damage+6%;ManaRegen+1')], path=M + '|' + S)
chain('int2', (-1, -1), [('int3', '불씨', 'Fire:Damage+10%')], path=M)
chain('int3', (0, -1), [('int4', '업화', 'Fire:Damage+20%', 'notable'), ('int9', '화염 숙련', 'Fire:SkillRank+1', 'notable'),
                        ('int13', '잿불', 'Fire:Damage+10%'), ('int_k1', '업화의 군주', 'Fire:Damage+20%;Cold:Damage-30%', 'keystone', 'vs_burning:25;crit_burn:20')], path=M)
chain('int2', (0, -1), [('int5', '서리', 'Cold:Damage+10%'), ('int6', '혹한', 'Cold:Damage+20%;Armor+5%', 'notable'),
                        ('int10', '냉기 숙련', 'Cold:SkillRank+1', 'notable'), ('int14', '얼음 핏줄', 'Cold:Damage+10%'),
                        ('int_k2', '원소 폭주', 'Fire:Damage+20%;Cold:Damage+20%;Lightning:Damage+20%;MaxMana-30;MaxHealth-10%', 'keystone')], path=S)
chain('int2', (1, -1), [('int7', '전류', 'Lightning:Damage+10%')], path=S)
chain('int7', (0, -1), [('int8', '벼락', 'Lightning:Damage+20%;AttackSpeed+3%', 'notable'), ('int11', '번개 숙련', 'Lightning:SkillRank+1', 'notable'),
                        ('int15', '정전기', 'Lightning:Damage+10%'), ('int_k3', '시간 왜곡', 'CooldownRecovery+20%;SkillDuration-25%', 'keystone')], path=S)
chain('int2', (-1, 0), [('int12', '명상', 'CooldownRecovery+10%')], path=M)
chain('int12', (-1, 0), [('wfire1', '불꽃 깃든 무기', 'FireDamage+3'), ('wfire2', '타오르는 무기', 'FireDamage+5;Fire:Damage+10%', 'notable')])
chain('int2', (1, 0), [('wcold1', '서리 깃든 무기', 'ColdDamage+3'), ('wcold2', '얼어붙은 무기', 'ColdDamage+5;Cold:Damage+10%', 'notable')])
chain('int1', (1, 0), [('int16', '마나 샘', 'MaxMana+20')])
chain('int16', (1, 0), [('int17', '깊은 샘', 'ManaRegen+2', 'notable'), ('int18', '흐르는 마나', 'ManaRegen+1'),
                        ('int_k4', '마나 순환', 'ManaRegen+3;MaxHealth-10%', 'keystone', 'kill_mana:6')])
chain('int1', (-1, 0), [('int19', '주문 다듬기', 'Magic:Damage+6%')])
chain('int19', (-1, 0), [('int20', '비전', 'Magic:Damage+10%', 'notable')])

# 소환 (south).
chain('start', (0, 1), [('sum1', '교감', 'Summon:Damage+8%;MaxMana+10'), ('sum2', '부름', 'Summon:Damage+8%'),
                        ('sum3', '정령의 벗', 'Summon:Damage+15%;MaxHealth+5%', 'notable'), ('sum4', '정령 군주', 'Summon:SkillRank+1;SkillDuration+10%', 'notable'),
                        ('sum5', '긴 부름', 'SkillDuration+10%'), ('sum6', '무리의 힘', 'Summon:Damage+12%', 'notable'),
                        ('sum_k1', '군주의 명령', 'Summon:SkillRank+1;Summon:Damage+20%;MaxHealth-15%', 'keystone')], path=A)
chain('sum2', (1, 1), [('sum7', '정령 다루기', 'Summon:Damage+6%'), ('sum8', '맺은 약속', 'SkillDuration+12%', 'notable'),
                       ('sum_k2', '영원한 계약', 'SkillDuration+40%;CooldownRecovery-15%', 'keystone')])
chain('sum3', (-1, 1), [('sum9', '정령의 숨', 'HealthRegen+1;MaxMana+10'), ('sum10', '빛의 결속', 'Summon:Damage+8%;HealthRegen+1', 'notable')], path=A)

# 수호 (west-south): guarding, wards, lasting. Hangs off the start like the others.
chain('grd2', (-1, 2), [('grd7', '보호의 손', 'HealthRegen+1')])
chain('grd7', (0, 1), [('grd8', '돌보는 손길', 'HealthRegen+1;MaxHealth+3%'), ('grd9', '되살아남', 'HealthRegen+2', 'notable'),
                       ('grd_k2', '끈질긴 생명', 'HealthRegen+6;MaxMana-20', 'keystone', 'kill_heal:3')], path=A)
chain('grd2', (-2, 1), [('grd10', '보호막 다루기', 'MaxHealth+3%')])
chain('grd10', (-1, 0), [('grd11', '빛의 방패', 'Armor+6%', '', 'roll_ward:6/2/8'), ('grd12', '방벽', 'MaxHealth+5%', 'notable'),
                         ('grd_k3', '수호자의 맹세', 'MoveSpeed-5%', 'keystone', 'roll_ward:15/4/6;ward_damage:20')])

# 탐험 (east-south): mining, finding, wandering.
chain('exp2', (1, 2), [('luck1', '행운', 'ItemRarity+5%')])
chain('luck1', (0, 1), [('luck2', '보물 사냥꾼', 'ItemRarity+15%', 'notable'), ('luck3', '반짝이는 눈', 'ItemRarity+6%'),
                        ('exp_k2', '황금 손', 'ItemRarity+30%;Damage-10%', 'keystone')])
chain('exp2', (2, 1), [('exp3', '먼 길', 'MoveSpeed+3%')])
chain('exp3', (1, 0), [('exp4', '방랑의 발', 'MoveSpeed+4%;HealthRegen+1', 'notable'), ('exp5', '바람 냄새', 'MoveSpeed+3%'),
                       ('exp_k3', '방랑자', 'MoveSpeed+12%;MaxHealth-10%', 'keystone', 'kill_heal:2')])

# Rings joining branch ends so a build can cross between neighbours.
def link(a, b):
    nodes[a]['links'] += ('|' if nodes[a]['links'] else '') + b

chain('str13', (0, 1), [('str19', '두꺼운 팔', 'Melee:Damage+6%'), ('str20', '전장의 함성', 'MaxHealth+5%;Melee:Damage+8%', 'notable'), ('str21', '갑주 다루기', 'Armor+6%')], path=W)
chain('dex13', (0, 1), [('dex19', '날카로운 눈', 'CritChance+2'), ('dex20', '사냥꾼', 'Ranged:Damage+10%;MoveSpeed+3%', 'notable'), ('dex21', '손놀림', 'AttackSpeed+4%')], path=F)
chain('int4', (-1, 0), [('int21', '불길', 'Fire:Damage+8%'), ('int22', '화염 학자', 'Fire:Damage+12%;Magic:Damage+6%', 'notable'), ('int23', '타는 마나', 'MaxMana+15')], path=M)
chain('sum5', (1, 0), [('sum11', '정령 길들이기', 'Summon:Damage+6%'), ('sum12', '정령왕의 벗', 'Summon:Damage+10%;MaxHealth+5%', 'notable'), ('sum13', '오랜 부름', 'SkillDuration+8%')], path=A)
chain('grd4', (0, 1), [('grd13', '버틸 힘', 'MaxHealth+4%'), ('grd14', '굳건함', 'MaxHealth+8%;Armor+8%', 'notable'), ('grd15', '숨 돌리기', 'HealthRegen+1')])
chain('mine2', (0, 1), [('exp6', '깊이 파기', 'MiningSpeed+10%'), ('exp7', '보물 지도', 'MoveSpeed+4%;ItemRarity+6%', 'notable'), ('exp8', '눈썰미 좋은', 'ItemRarity+4%')])
for id in ['int12', 'wfire1', 'wfire2', 'int19', 'int20']: nodes[id]['path'] = M
for id in ['int16', 'int17']: nodes[id]['path'] = S
for id in ['grd1', 'grd2']: nodes[id]['path'] = W + '|' + A
nodes['grd7']['path'] = A

rows = ['id,name,x,y,links,stats,kind,effects,path',
        '# 특성 트리(Docs/ClassW0.md P1). 갈래 여섯: 힘(서) 민첩(동) 지능(북) 소환(남) 수호(남서) 탐험(남동). kind는 start·notable·keystone(규칙을 뒤집는 큰 점, 대가가 있다). effects는 장비 효과 문법(Docs/Gear.md). path는 그 점이 추천 길에 있는 클래스 id(|로 나눔)']
for id in order:
    n = nodes[id]
    rows.append(','.join(str(n[k]) for k in ['id', 'name', 'x', 'y', 'links', 'stats', 'kind', 'effects', 'path']))
open(sys.argv[1], 'w', encoding='utf-8').write('\n'.join(rows) + '\n')
ks = [n for n in nodes.values() if n['kind'] == 'keystone']
print(len(nodes), 'points,', len(ks), 'keystones,', sum(1 for n in nodes.values() if n['kind'] == 'notable'), 'notables')
for c in [W, M, F, A, S]:
    print(c, sum(1 for n in nodes.values() if c in n['path'].split('|')))
