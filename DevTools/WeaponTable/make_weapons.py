#!/usr/bin/env python3
"""무기 종류 15(부메랑은 모든 곳에서 숨긴다) × 착용 구간 7 × 얻는 곳 4의 빈 칸을 채우는 줄을 만든다(Docs/WeaponTable.md).

item_bases.csv와 recipes.csv의 "# >>> weapon table"과 "# <<< weapon table" 사이를 다시 쓴다. 그 밖의 줄은 건드리지 않는다.
숫자의 기준은 같은 종류의 광석 무기다. 돌리기: python3 DevTools/WeaponTable/make_weapons.py
"""
import csv, os, re

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Data", "Loot")
KINDS = ["sword", "dagger", "gauntlet", "greatsword", "spear", "hammer", "bow", "crossbow", "throwing", "gun", "cannon", "staff", "lute", "wand", "orb"]
KO = dict(zip(KINDS, ["검", "단검", "권갑", "대검", "창", "망치", "활", "석궁", "부메랑", "총", "대포", "지팡이", "류트", "완드", "수정구"]))
TAG = {k: "melee" for k in KINDS[:6]} | {k: "ranged" for k in KINDS[6:11]} | {k: "magic" for k in KINDS[11:]}
METALS = ["copper", "iron", "mithril", "obsidian", "void", "stardust", "orichalcum"]
STEPS = [1, 10, 20, 30, 40, 50, 60]
WEAR = [1, 5, 15, 25, 35, 45, 55]
BEGIN, END = "# >>> weapon table (DevTools/WeaponTable/make_weapons.py)", "# <<< weapon table"

# 특성이 더해 주는 몫(%, 적 하나를 칠 때). 기본 피해를 그만큼 낮춘다. CoreSandbox --traits로 잰 값.
GAIN = {}
gain_file = os.path.join(os.path.dirname(os.path.abspath(__file__)), "trait_gain.csv")
if os.path.exists(gain_file):
    for line in open(gain_file, encoding="utf-8"):
        if line.strip() and not line.startswith("#"):
            name, value = line.strip().split(",")[:2]
            GAIN[name] = float(value)

# 사냥 세트: 구간, 이름 앞부분, 색, 세트에 이미 있는 종류(표 밖의 apart는 세지 않는다), 재료
SETS = [
    ("beetle", 0, "딱정벌레 껍질", "#6E8A4A", "sword"), ("slime", 0, "슬라임 젤", "#7CD94D", "staff"),
    ("frostwolf", 1, "서리 늑대", "#C8E4F0", "bow"), ("scorpion", 1, "전갈 독침", "#C8962E", ""),
    ("crab", 2, "게 껍데기", "#D2603C", "hammer"), ("salamander", 2, "불도롱뇽 비늘", "#E8502A", ""),
    ("shadow", 3, "그림자 비단", "#4A3A6E", "bow"), ("voideye", 3, "공허 눈", "#8C5AE8", "staff"),
    ("silk", 4, "거미 비단", "#E8E0D0", ""), ("rift", 4, "균열 정수", "#5AE8D2", ""),
    ("comet", 5, "혜성 조각", "#F0A060", "sword"), ("nebula", 5, "성운 비단", "#9AB8FF", "bow"),
    ("starlion", 6, "별사자 갈기", "#F2B84A", "greatsword"), ("corona", 6, "해무리 비단", "#FFE6A8", "staff"),
]
# 표 밖의 지팡이(apart, 옛 속성 지팡이 자리)가 이미 있는 세트: 그 id와, 이름이 겹치지 않게 부르는 표의 지팡이.
FIRST_STAFF = {"scorpion": "scorpion_tail_staff", "salamander": "salamander_spine_staff", "silk": "silk_wheel_staff", "rift": "rift_edge_staff"}
PLAIN_STAFF = {"scorpion": "전갈 꼬리 지팡이", "salamander": "불도롱뇽 뼈 지팡이", "silk": "거미 다리 지팡이", "rift": "균열 조각 지팡이"}

# 정예 고유: 구간마다 종류 순서대로 이름(이미 있는 칸은 "-"), 색
ELITE = [
    ("#C8B090", ["쥐왕의 앞니검", "-", "쥐왕의 발톱", "쥐왕의 식칼", "쥐왕의 꼬챙이", "하수구 뚜껑망치", "쥐꼬리 활", "쥐덫 석궁", "쥐왕의 접시날", "쥐왕의 딱총", "깡통 대포", "촛농 지팡이", "찍찍이 류트", "쥐왕의 성냥", "훔친 유리구슬"]),
    ("#D8C8A0", ["늑대왕의 엄니검", "전갈 꼬리 단검", "무리 우두머리의 발톱", "뼈톱 대검", "독침 창", "두개골 망치", "우두머리의 힘줄활", "집게 석궁", "갈비뼈 부메랑", "무리 사냥총", "해골 대포", "해골 토템", "울음뼈 류트", "독샘 완드", "늑대왕의 눈"]),
    ("#E86A4A", ["-", "따개비 단검", "집게발 권갑", "등딱지 대검", "성게 가시창", "소라 망치", "수염 활", "가재 석궁", "조개날 부메랑", "따개비 소총", "소라 나팔포", "산호 지팡이", "파도 소리 류트", "진주 완드", "용암 진주"]),
    ("#8C5AA8", ["그늘 가르는 검", "눈먼 자의 단검", "빨판 권갑", "심연의 톱날", "먹물 창", "눈알 망치", "촉수 활", "먹물 석궁", "그림자 낫날", "그림자 단총", "심연의 아가리", "-", "속삭이는 류트", "깜박이는 완드", "감기지 않는 눈"]),
    ("#D8C8FF", ["틈새 송곳검", "거미 여섯째 다리", "틈새 할퀴개", "허물 대검", "실잣개 창", "고치 망치", "-", "거미턱 석궁", "틈새 고리날", "틈새 바늘총", "고치 대포", "허물 지팡이", "거미줄 류트", "실끝 완드", "알주머니 수정구"]),
    ("#F0A060", ["꼬리별 검", "별똥 단검", "운석 권갑", "혜성핵 대검", "유성 창", "-", "성운 활", "별찌 석궁", "공전하는 날", "별똥 권총", "운석 대포", "떠돌이별 지팡이", "먼지구름 류트", "섬광 완드", "작은 성운"]),
    ("#FFD25A", ["한낮의 검", "해그림자 단검", "사자왕의 앞발", "정오의 대검", "-", "해시계 망치", "노을 활", "햇살 석궁", "해바퀴", "한낮의 장총", "해무리 대포", "별지기의 지팡이", "사자 갈기 류트", "불씨 완드", "별지기의 눈동자"]),
]
# 정예 고유의 특이 기능: 종류마다 둘을 구간마다 번갈아 쓴다. {}에 구간의 세기가 든다. 속성에 걸린 기능은 쓰지 않는다.
FIRST, LOW, KILL, MANA = [50, 55, 60, 65, 70, 80, 90], [30, 30, 35, 40, 40, 45, 50], [3, 3, 3, 4, 4, 5, 5], [4, 5, 6, 8, 8, 9, 10]
WARD, THORN = [8, 9, 10, 12, 14, 17, 20], [30, 35, 40, 45, 50, 55, 60]
def effect(name, b):
    return {"first": f"first_strike:{FIRST[b]}", "low": f"low_health:40/{LOW[b]}/0", "kill": f"kill_heal:{KILL[b]}", "mana": f"kill_mana:{MANA[b]}",
            "ward": f"roll_ward:{WARD[b]}/4/6", "thorn": f"thorns:{THORN[b]}"}[name]
ELITE_EFFECTS = {"sword": ("low", "ward"), "dagger": ("first", "ward"), "gauntlet": ("low", "kill"), "greatsword": ("kill", "thorn"), "spear": ("first", "low"),
                 "hammer": ("thorn", "first"), "bow": ("first", "ward"), "crossbow": ("first", "kill"), "throwing": ("ward", "kill"), "gun": ("first", "low"), "cannon": ("kill", "first"), "staff": ("mana", "first"),
                 "lute": ("mana", "ward"), "wand": ("mana", "low"), "orb": ("first", "mana")}

# 균열 전설: 구간(2~7)마다 출처, 이름 앞부분, 치명타 확률, 치명타 피해, 마나, 이미 있는 종류, 색
RIFT = [
    (1, "rift_first", "첫 균열의", 3, 15, 10, (), "#9ED8C8"), (2, "rift_split", "갈라진 틈의", 4, 20, 15, (), "#8CC8E8"),
    (3, "rift_deep", "깊은 균열의", 5, 25, 20, (), "#7E8CE8"), (4, "rift_twisted", "뒤틀린 균열의", 5, 30, 25, (), "#B070E0"),
    (5, "rift", "끝없는 균열의", 6, 40, 30, ("sword", "orb"), "#D8C0FF"), (6, "rift_star", "별빛 균열의", 7, 50, 40, ("sword",), "#F2D27A"),
]
RIFT_NOUN = dict(zip(KINDS, ["칼날", "송곳", "주먹", "대도", "가시창", "철퇴", "장궁", "쇠뇌", "고리날", "총열", "포구", "지팡이", "현", "마법봉", "눈동자"]))

# 보스 무기: 보스마다 착용 레벨, 배수, 나올 확률, 세트, 덤 능력, 제 기능(세트가 없는 것), 특성, 무기(종류: 이름)
BOSSES = [
    ("cave_warden", 10, 1.575, 12.5, "warden", "Armor+8~10", "", "trait_wave:60/5", dict(
        sword="수호자의 돌칼", dagger="수호자의 부싯돌", gauntlet="수호자의 돌주먹", greatsword="수호자의 비석검", spear="수호자의 석순창", bow="수호자의 돌활",
        crossbow="수호자의 투석 석궁", throwing="수호자의 돌접시", gun="수호자의 돌총", cannon="수호자의 석굴 대포", staff="수호자의 석주 지팡이", lute="수호자의 돌북 류트", wand="수호자의 조약돌 완드", orb="수호자의 맥동석")),
    ("antlion", 20, 1.575, 12.5, "antlion", "CritChance+4", "", "trait_sandpit:55/1.8", dict(
        gauntlet="개미귀신의 앞턱", greatsword="모래 구덩이 대검", spear="유사의 창", crossbow="개미지옥 석궁", cannon="모래 분출 대포")),
    ("crystal_queen", 20, 1.575, 12.5, "queen", "CritChance+4", "", "trait_seed:50/1.2", dict(
        bow="여왕의 수정현", staff="여왕의 수정 가지", lute="여왕의 유리 류트", orb="여왕의 알")),
    ("mad_general", 20, 1.575, 12.5, "general", "CritDamage+20", "", "trait_plague:110/1.8", dict(
        sword="모르그의 지휘도", hammer="모르그의 군기망치", gun="모르그의 권총", wand="모르그의 지휘봉")),
    ("tide_serpent", 30, 1.575, 12.5, "serpent", "CritChance+4", "", "trait_tide:30/3", dict(
        spear="파도 뱀의 삼지창", throwing="파도 뱀의 지느러미", lute="파도 뱀의 물결 류트")),
    ("crown_wraith", 30, 1.575, 12.5, "wraith", "CritChance+4", "", "trait_soul:90/6", dict(
        dagger="망령의 비수", bow="망령의 곡궁", gun="망령의 화승총", orb="망령의 왕관석")),
    ("lava_titan", 30, 1.575, 12.5, "titan", "Armor+22~28", "", "trait_lava:160/1.3/2.5", dict(
        gauntlet="거인의 용암 주먹", greatsword="거인의 쇳물 대검", hammer="거인의 모루", cannon="거인의 용암 대포", wand="거인의 부지깽이")),
    ("vein_eater", 30, 1.575, 12.5, "vein", "MiningSpeed+40%", "", "trait_gnaw:5/6", dict(
        sword="포식자의 앞니", crossbow="포식자의 뱉는 턱")),
    ("shrine_samurai", 40, 1.575, 12.5, "samurai", "CritChance+5", "", "trait_iai:150/2", dict(
        dagger="벚꽃 비수", bow="벚꽃 화궁", spear="벚꽃 장창", throwing="벚꽃 수리검", gun="벚꽃 조총", lute="벚꽃 비파", wand="벚꽃 부채")),
    ("void_lord", 40, 1.575, 12.5, "voidlord", "CritChance+6", "", "trait_echo:60", dict(
        gauntlet="공허 군주의 손아귀", greatsword="공허 군주의 단죄", hammer="공허 군주의 옥새", crossbow="공허 군주의 사출기", cannon="공허 군주의 포구", staff="공허 군주의 지팡이", orb="공허 군주의 눈")),
    ("black_knight", 50, 1.575, 12.5, "knight", "Armor+50~60", "", "trait_grudge:170/1.8", dict(
        sword="흑철 장검", hammer="흑철 전투망치", crossbow="흑철 중석궁", cannon="흑철 대포")),
    ("silk_mother", 50, 1.575, 12.5, "mother", "CritChance+5", "", "trait_thread:22/4.5", dict(
        dagger="실 끊는 비수", bow="명주실 활", wand="물레 가락")),
    ("royal_colossus", 50, 1.575, 5, "", "MaxHealth+60~75", "thorns:40", "trait_stand:28/1.5", dict(
        gauntlet="거신의 주먹", orb="거신의 핵")),
    ("plague_marshal", 50, 1.575, 5, "", "CritChance+5", "kill_heal:4", "trait_rats:22/3", dict(
        throwing="쥐 떼의 바퀴", gun="쥐 떼의 나팔총", lute="쥐 부르는 류트")),
    ("gate_twins", 55, 1.575, 5, "", "CritChance+5", "first_strike:60", "trait_twin:45", dict(
        dagger="마주 선 단검", crossbow="두 문의 석궁")),
    ("hero_kyle", 55, 1.575, 5, "", "CritChance+5", "first_strike:90;roll_ward:14/3/5", "trait_dawn:220/4", dict(
        greatsword="내려놓은 대검")),
    ("old_demon_king", 55, 1.65, 5, "", "MaxMana+40", "kill_heal:30", "trait_sentence:30/3", dict(
        hammer="무너진 왕좌의 망치", orb="재가 된 왕관석")),
    ("void_devourer", 60, 1.7, 5, "", "MaxMana+40", "first_strike:60", "trait_breath:45/4", dict(
        lute="별고래의 갈비 류트")),
    ("fallen_apostle", 60, 1.7, 5, "", "CritChance+5", "ward_damage:45;roll_ward:12/3/5", "trait_feather:40", dict(
        bow="꺾인 날개의 활", throwing="검은 깃 고리")),
    ("red_dragon", 60, 1.7, 5, "", "CritDamage+30", "kill_heal:30", "trait_star:95/2", dict(
        spear="별을 꿰는 뿔", cannon="용의 목구멍", wand="용의 눈썹뼈")),
    ("black_hydra", 60, 1.7, 5, "", "CritChance+5", "roll_ward:14/3/5", "trait_heads:85", dict(
        gauntlet="아홉 머리의 턱", gun="아홉 머리의 연발총")),
]
# 이미 있던 보스 무기에도 그 보스의 특성을 주고 기본 피해를 같은 규칙으로 맞춘다. 표 밖의 무기(apart)는 그대로 둔다.
OLD_BOSS = ["warden_maul", "queen_fang", "antlion_mandible", "vein_staff", "sakura_blade", "knight_greatsword", "mother_staff", "rat_king_spear",
            "star_breath_staff", "unswung_sword", "nameless_sword"]


def read(name):
    return open(os.path.join(ROOT, name), encoding="utf-8").read().split("\n")


def outside(lines):
    if BEGIN not in lines: return lines
    a, b = lines.index(BEGIN), lines.index(END)
    return lines[:a] + lines[b + 1:]


def main():
    lines = outside(read("item_bases.csv"))
    header = lines[0].split(",")
    rows = {r[0]: dict(zip(header, r + [""] * 99)) for r in csv.reader(l for l in lines[1:] if l and not l.startswith("#"))}

    def ore(b, kind):
        return rows[f"{METALS[b]}_{'boomerang' if kind == 'throwing' else kind}"]

    def stats(b, kind, times, extra="", magic_more=0):
        """광석 무기의 피해에 배수를 곱하고, 그 종류의 나머지 능력은 그대로 둔다."""
        parts = []
        for part in ore(b, kind)["implicit"].split(";"):
            m = re.fullmatch(r"Damage\+(\d+)~(\d+)", part)
            if m:
                low, high = int(m[1]), int(m[2])
                middle = (low + high) / 2 * times
                # 낮은 레벨의 굵은 반올림이 배수를 흐리지 않게 폭을 좁힌다.
                spread = max(0.5, middle * 0.075)
                # 가운데 값이 목표에 가장 가까운 두 정수를 고른다(가운데는 0.5 단위로 맞는다).
                both = max(3, int(middle * 2 + 0.5))
                a = max(1, int(both / 2 - spread + 0.5))
                a = min(a, (both - 1) // 2)
                parts.append(f"Damage+{a}~{both - a}")
            elif part.startswith("Magic:Damage+"):
                parts.append(f"Magic:Damage+{int(part[13:-1]) + magic_more}%")
            else:
                parts.append(part)
        for one in filter(None, extra.split(";")):
            m = re.fullmatch(r"(CritChance)\+(\d+)", one)
            same = next((i for i, p in enumerate(parts) if m and p.startswith(m[1] + "+")), None)
            if same is None: parts.append(one)
            else: parts[same] = f"{m[1]}+{int(parts[same].split('+')[1]) + int(m[2])}"
        return ";".join(parts)

    def row(**v):
        return ",".join(str(v.get(h, "")) for h in header).rstrip(",")

    out, made = [], []
    recipes = outside(read("recipes.csv"))
    recipe_of = {l.split(",")[0]: l.split(",") for l in recipes if l and not l.startswith("#")}
    crafts = []

    out.append("# 사냥 세트: 세트마다 15종 가운데 하나를 골라 만든다. 세트 효과는 같다")
    for set_id, b, prefix, tint, have in SETS:
        base = recipe_of[FIRST_STAFF.get(set_id, set_id + "_weapon")]
        trophies = base[3].split("|")
        for kind in KINDS:
            if kind == have: continue
            id = f"{set_id}_weapon_{kind}"
            name = PLAIN_STAFF.get(set_id) if kind == "staff" else None
            out.append(row(id=id, name=name or f"{prefix} {KO[kind]}", slot="weapon", level=STEPS[b], tags=TAG[kind],
                           implicit=stats(b, kind, 1.15, magic_more=2 if b < 6 else 0), sockets=3, weight=0, require=WEAR[b], set=set_id, tint=tint, kind=kind))
            # 주괴 수는 그 단계 그 종류의 광석 무기를 따른다(대검·망치는 둘 더).
            ore_bars = recipe_of[ore(b, kind)["id"]][3].split("|")[0]
            crafts.append(",".join([id, id, "1", "|".join([ore_bars] + trophies[1:]), base[4]]))
            made.append("hunt")

    out.append("# 정예 고유(착용 구간마다 15종)")
    for b, (tint, names) in enumerate(ELITE):
        for kind, name in zip(KINDS, names):
            if name == "-": continue
            out.append(row(id=f"elite{WEAR[b]}_{kind}", name=name, slot="weapon", level=STEPS[b], tags=TAG[kind], implicit=stats(b, kind, 1.30, magic_more=5 if b < 6 else 0),
                           sockets=3, weight=0, legendary="elite", chance=10, require=WEAR[b], effects=effect(ELITE_EFFECTS[kind][b % 2], b), tint=tint, kind=kind))
            made.append("elite")
        # 늑대 송곳니 활은 표 밖의 무기(apart)라 표의 활이 따로 있다.

    out.append("# 균열 전설(착용 5부터 구간마다 15종)")
    for b, source, prefix, crit, damage, mana, have, tint in RIFT:
        for kind in KINDS:
            if kind in have: continue
            extra = f"CritChance+{crit};" + (f"MaxMana+{mana}" if TAG[kind] == "magic" else f"CritDamage+{damage}")
            out.append(row(id=f"{source}_{kind}", name=f"{prefix} {RIFT_NOUN[kind]}", slot="weapon", level=WEAR[b], tags=TAG[kind], implicit=stats(b, kind, 1.15, extra),
                           sockets=3, weight=0, legendary=source, chance=4, tint=tint, kind=kind))
            made.append("rift")

    out.append("# 보스 무기(특성: Docs/WeaponTable.md)")
    trait_of = {}
    for boss, level, times, chance, set_id, extra, own, trait, weapons in BOSSES:
        trait_of[boss] = (level, times, trait, own)
        for kind, name in weapons.items():
            b = min(6, STEPS.index(level) if level in STEPS else 6)
            gain = 1 + GAIN.get(trait.split(":")[0], 0) / 100
            out.append(row(id=f"{boss}_{kind}", name=name, slot="weapon", level=level, tags=TAG[kind], implicit=stats(b, kind, times / gain, extra),
                           sockets=2 if set_id else 3, weight=0, legendary=boss, chance=chance, set=set_id, effects=";".join(filter(None, [trait, own])), kind=kind))
            made.append("boss")

    # 이미 있던 보스 무기: 특성과 낮춘 피해
    for i, line in enumerate(lines):
        id = line.split(",")[0]
        if id not in OLD_BOSS: continue
        r = rows[id]
        level, times, trait, _ = trait_of[r["legendary"]]
        kind = r["kind"] or {"melee": "sword", "ranged": "bow", "magic": "staff"}[r["tags"]]
        b = min(6, STEPS.index(level) if level in STEPS else 6)
        gain = 1 + GAIN.get(trait.split(":")[0], 0) / 100
        damage = stats(b, kind, times / gain).split(";")[0]
        r["implicit"] = ";".join([damage] + r["implicit"].split(";")[1:])
        r["effects"] = ";".join([trait] + [e for e in r["effects"].split(";") if e and not e.startswith("trait_")])
        lines[i] = row(**r)

    def write(name, body, added):
        while body and body[-1] == "": body.pop()
        with open(os.path.join(ROOT, name), "w", encoding="utf-8", newline="") as f:
            f.write("\n".join(body + [BEGIN] + added + [END, ""]))

    write("item_bases.csv", lines, out)
    write("recipes.csv", recipes, crafts)
    print({k: made.count(k) for k in ("hunt", "elite", "rift", "boss")}, len(made))


main()
