"""Independent Python model of the C# offer rules; not execution of the plugin."""
import collections, csv, random, pathlib
root=pathlib.Path(__file__).resolve().parents[1]
perks=list(csv.DictReader((root/'PerkCatalog.csv').open(encoding='utf-8-sig')))
names={p['Ability'].lower():p['Ability'] for p in perks if p['Ability']!='General'}; weapons=[names[r['Serialized name'].lower()] for r in csv.DictReader((root/'AbilityRoster.csv').open())]
assert len(weapons)==29 and len(perks)==70
assert all(sum(p['Ability']==w for p in perks)>=2 for w in weapons)
weights={'Common':35,'Rare':30,'Epic':23,'Legendary':12}
attack={'Rock','Bow','Grenade','Drill','Beam','Meteor','Roll','Mine','Missile','Throw','Black Hole'}
assert attack<=set(weapons)
assert all(p['Rarity'] in ('Epic','Legendary') or p['Level I tradeoff']=='None' for p in perks)
byname={p['Perk']:p for p in perks}
checks=drafts=0
rarity=collections.Counter()
def check(x):
 global checks
 checks+=1
 assert x

def offer(rng,owned,levels,previous=(),initial=False):
 result=[]; excluded=set(previous)
 eligible=[p for p in perks if levels.get(p['Perk'],0)<2 and (p['Ability']=='General' or p['Ability'] in owned)]
 upgrades=[p for p in eligible if levels.get(p['Perk'],0)>0]
 def weapon(offensive=False):
  pool=[('W',w) for w in weapons if w not in owned and (not offensive or w in attack) and ('W',w) not in result]
  if not pool:return False
  result.append(rng.choice([w for w in pool if w not in excluded] or pool));return True
 def perk(pool,allow_repeat):
  pool=[p for p in pool if ('P',p['Perk']) not in result and (allow_repeat or ('P',p['Perk']) not in excluded)]
  if not pool:return False
  groups=sorted(set(p['Rarity'] for p in pool));g=rng.choices(groups,[weights[g] for g in groups])[0]
  result.append(('P',rng.choice([p for p in pool if p['Rarity']==g])['Perk']));return True
 if initial:
  weapon(True)
  while len(result)<3 and weapon():pass
 else:
  perk(upgrades,False) or perk(upgrades,True)
  cap=1 if len(owned)==3 else 2
  desired=int(rng.randrange(100)<65) if len(owned)==3 else 1+int(rng.randrange(100)<25)
  while len(result)<4 and sum(k=='W' for k,n in result)<desired and weapon():pass
  while len(result)<4:
   if perk(eligible,False) or perk(eligible,True):continue
   if sum(k=='W' for k,n in result)<cap and weapon():continue
   break
  check(len(result)==min(4,len(eligible)+cap));check(sum(k=='W' for k,n in result)<=cap)
  if upgrades:check(any(k=='P' and levels.get(n,0)>0 for k,n in result))
  check(all(k=='W' or byname[n] in eligible for k,n in result))
 check(len(set(result))==len(result));check(all(k!='W' or n not in owned for k,n in result))
 rng.shuffle(result);return result
for seed in range(2000):
 r=random.Random(seed);owned=[];levels={};credits=1
 initial=offer(r,owned,levels,initial=True);check(len(initial)==3 and any(n in attack for k,n in initial));credits-=1
 initial=offer(r,owned,levels,initial,True);check(len(initial)==3 and any(n in attack for k,n in initial));owned.append(r.choice(initial)[1])
 for round in range(1,25):
  if round%2==0:credits+=1
  cards=offer(r,owned,levels);drafts+=1
  if credits and r.randrange(3)==0:
   credits-=1;cards=offer(r,owned,levels,cards);drafts+=1
  for k,n in cards:
   if k=='P' and n not in levels:rarity[byname[n]['Rarity']]+=1
  if not cards:continue
  k,n=r.choice(cards);before=levels.copy()
  if k=='W':
   if len(owned)<3:owned.append(n)
   else:owned[r.randrange(3)]=n
  else:levels[n]=levels.get(n,0)+1
  check(len(owned)<=3 and len(set(owned))==len(owned));check(all(levels[n]>=v for n,v in before.items()));check(all(1<=v<=2 for v in levels.values()));check(credits>=0)
# Exhaustion: all perks at max and 3 weapons -> exactly one weapon offer.
check(len(offer(random.Random(1),weapons[:3],{p['Perk']:2 for p in perks}))==1)
print(f'PASS: {checks:,} independent model assertions, {drafts:,} later drafts.')
print('New perk offers: '+', '.join(f'{k} {v/sum(rarity.values()):.1%}' for k,v in sorted(rarity.items())))
print('Model check only; C# suite and Unity gameplay require Windows installation.')
