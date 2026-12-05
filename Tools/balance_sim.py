"""밸런스 시뮬: 평범한 플레이어가 웨이브마다 낼 수 있는 필드 DPS (시너지 제외) 중앙값.
결과를 Editor/WaveTableGenerator.cs 의 PowerCurve 에 반영.  python3 Tools/balance_sim.py"""
import csv, random, statistics, sys
import os
ROOT=os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Data", "characters.csv")
rows=[r for r in csv.reader(open(ROOT,encoding='utf-8-sig')) if r and not r[0].startswith('#')][1:]
TIERS=['Common','Uncommon','Rare','Epic','Legend']
chars=[dict(id=r[0],tier=TIERS.index(r[3]),dps=float(r[7])*float(r[8]),atk=float(r[7])) for r in rows]
# 버퍼(dps 낮은 지원형)는 팀 전체를 올려 주므로 대략 팀 DPS 기여로 환산
for c in chars:
    if c['dps']<8 and c['tier']==0: c['dps']=8
ODDS=[[100,0,0,0,0]]*3+[[65,25,10,0,0],[45,33,20,2,0],[30,40,25,5,0],[19,30,40,10,1],[18,25,32,22,3],[15,20,25,30,10],[5,10,20,40,25]]
XP=[2,2,6,10,20,36,48,72,84,0]
STAR=[0,1,2.2,5]
def run(seed, prep=True):
    rng=random.Random(seed)
    coins=10; lvl=3; xp=0; units={}  # id -> list of stars
    out=[]
    def roll():
        o=ODDS[lvl-1]; x=rng.randrange(100); a=0
        for i,p in enumerate(o):
            a+=p
            if x<a: return rng.choice([c for c in chars if c['tier']==i])
    def add(c):
        units.setdefault(c['id'],[]).append(1)
        s=units[c['id']]
        for st in (1,2):
            while s.count(st)>=3:
                for _ in range(3): s.remove(st)
                s.append(st+1)
    def field():
        allu=[(c['dps']*STAR[s],c) for c in chars for s in units.get(c['id'],[])]
        allu.sort(key=lambda t:-t[0])
        return allu[:lvl]
    def count(): return sum(len(v) for v in units.values())
    for w in range(1,101):
        # 웨이브 시작 전 쇼핑
        for _ in range(30):
            reserve = 0 if w<5 else (50 if w>15 else 20)
            shop=[roll() for _ in range(5)]
            f=field(); weakest=f[-1][0] if len(f)>=lvl else 0
            bought=False
            for c in sorted(shop,key=lambda c:-c['tier']):
                cost=c['tier']+1
                if coins-cost<reserve and not (w<5 and coins>=cost): continue
                own=c['id'] in units
                if own or c['dps']>weakest*0.9 or count()<lvl+3:
                    if count()>=lvl+9 and not own: continue
                    coins-=cost; add(c); bought=True
            if lvl<10 and coins-4>=reserve and (w>=4 or coins>=12):
                coins-=4; xp+=4
                while lvl<10 and xp>=XP[lvl-1]: xp-=XP[lvl-1]; lvl+=1
                bought=True
            if coins-2<reserve+ (0 if w<10 else 10): break
            coins-=2
        dps=sum(d for d,_ in field())
        out.append((w,lvl,dps,coins))
        # 웨이브 끝: 수입
        coins+= 4+min(coins//10,5)+8 + (10 if w%10==0 else 0)
        xp+=2
        while lvl<10 and xp>=XP[lvl-1]: xp-=XP[lvl-1]; lvl+=1
    return out
runs=[run(s) for s in range(40)]
med=[ (w, statistics.median(r[w-1][1] for r in runs), statistics.median(r[w-1][2] for r in runs)) for w in range(1,101)]
if __name__=='__main__':
    for w,l,d in med:
        if w in (1,2,3,4,5,6,8,10,15,20,25,30,40,50,60,70,80,90,100): print(w,l,round(d))
