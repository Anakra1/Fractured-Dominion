"""Compile the verbatim, browser-retrieved skill tables; never invent catalogue rows."""
import json, re
from pathlib import Path

root = Path(__file__).resolve().parent.parent
source = json.loads((root / 'docs/SKILL_CHAT_SOURCE.json').read_text(encoding='utf-8-sig'))
slug = lambda s: re.sub(r'[^a-z0-9]+', '_', s.lower()).strip('_')
levels = {'I': 1, 'II': 2, 'III': 3, 'IV': 4, 'V': 5}
categories, skills = [], []
for table in source['tables']:
    if table['rows'][0][0] != 'Skill':
        continue
    faction = table['section'] == 'Faction ship specialisations'
    category = 'Spaceship command' if faction else table['section']
    category_id = slug(category)
    if not any(c['Id'] == category_id for c in categories):
        categories.append({'Id': category_id, 'Name': category})
    for row in table['rows'][1:]:
        name, rank = row[:2]
        prerequisites = []
        if not faction and row[2] != 'None':
            for requirement in row[2].split(', '):
                match = re.fullmatch(r'(.+) (I|II|III|IV|V)', requirement)
                if not match:
                    raise ValueError(requirement)
                prerequisites.append({'SkillId': slug(match[1]), 'Level': levels[match[2]]})
        bonus = row[2] if faction else row[3] if len(row) > 3 else ''
        modifier = re.fullmatch(r'([+-]\d+)(%?) (.+)', bonus)
        modifiers = [] if not modifier else [{'Stat': slug(modifier[3]), 'PerLevel': int(modifier[1]) / (100 if modifier[2] else 1), 'Percentage': bool(modifier[2])}]
        skills.append({'Id': slug(name), 'Name': name, 'CategoryId': category_id, 'Rank': int(rank), 'MaxLevel': 5, 'Prerequisites': prerequisites, 'Description': bonus or f'{name} qualification.', 'BonusText': bonus, 'Modifiers': modifiers, 'Available': True, 'Version': 1, 'Faction': name.split()[0] if faction else None, 'Icon': 'skill', 'EquipmentCategories': [], 'ShipClasses': []})
assert len(skills) == 362 and len(categories) == 25
assert len({s['Id'] for s in skills}) == 362
known = {s['Id'] for s in skills}
assert all(p['SkillId'] in known for s in skills for p in s['Prerequisites'])
target = root / 'src/Core/Data/skills.json'
target.parent.mkdir(parents=True, exist_ok=True)
target.write_text(json.dumps({'Version': 1, 'Categories': categories, 'Skills': skills}, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
# Presentation-only whitespace/math cleanup; every source table remains unchanged.
markdown = source['markdown'].replace('- \n\n', '- ').replace('T=BL×RT = B_L \\times RT=BL​×R', 'T = B_L × R').replace('TTT =', 'T =').replace('BLB_LBL​ =', 'B_L =').replace('RRR =', 'R =')
(root / 'docs/SKILL_TRAINING_SECTIONS_1_TO_8.txt').write_text(markdown + '\n', encoding='utf-8')
print(f'CATALOGUE VERIFIED: {len(skills)} skills / {len(categories)} categories / complete sections 1–8')
