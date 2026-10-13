"""Controller regressions: ordered callbacks, original flight and finite fields."""
import json, math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def main():
 d=json.loads((ROOT/'src/KingdomGeneral/Assets/CombatEffects/sources.json').read_text('utf8'))
 routes={r['cardId'].removeprefix('GENERAL_'):r for r in d['cards']}
 def seq(id,key):return [c for c in routes[id]['sequence'] if c['effect']==key]
 def near(a,b):return abs(a-b)<.0002
 assert seq('FOCUS_FIRE','EagleMarkBird'), 'Wrong skill: Mark of the Eagle must not use the armor-breaker laser'
 assert near(seq('FOCUS_FIRE','EagleMarkIn')[0]['at'],28/30)
 assert near(seq('FOCUS_FIRE','EagleMarkLoop')[0]['at'],47/30)
 assert len(seq('CLEAR_STRAGGLERS','ShrapnelBullet'))==6,'Native simultaneous six-bullet shrapnel volley'
 assert all(4/30<=c['travelTime']<=8/30 for c in seq('CLEAR_STRAGGLERS','ShrapnelBullet'))
 columns=seq('HELLFIRE_PILLAR','FireColumnParticle')
 assert len(columns)==6 and all(near(c['at'],i*2/30) for i,c in enumerate(columns))
 assert all(c.get('ground') and 'travelTime' not in c and c.get('lineFraction')==(i+1)/6 for i,c in enumerate(columns))
 assert near(seq('HELLFIRE_PILLAR','FireColumn')[0]['at'],12/30)
 assert seq('FINISHING_FIRE','FinalBolt')[0].get('beam')=='owner'
 assert not seq('FINISHING_FIRE','FinalTrail'),'Native final shot is a ray, not a flying bolt with trails'
 assert near(seq('FINISHING_FIRE','FinalHit')[0]['at'],3/30)
 fragments=seq('FOUR_FRONT_ASSAULT','BombFragment')
 assert len(fragments)==7 and len({c['travelTime'] for c in fragments})>=4
 assert all(near(c['travelTime'],10/30+(i+1)/30*(1+(i+1)%2)) for i,c in enumerate(fragments))
 assert near(seq('ANTI_CAVALRY','OakSpear')[0]['travelTime'],14/30)
 assert seq('REPEATING_CROSSBOW','CrossbowBolt')[0].get('speed')==600
 assert near(routes['REPEATING_CROSSBOW']['gap'],3/30)
 assert near(routes['RAIN_OF_ARROWS']['gap'],.3)
 assert seq('ICE_LANCE','WinterEloraIn') and seq('ICE_LANCE','WinterEloraLoop') and seq('ICE_LANCE','WinterEloraOut')
 assert seq('ICE_LANCE','WinterFumeLoop')
 assert len([c for c in routes['ICE_LANCE']['sequence'] if c['effect'] in ['FrostSpikes','FrostSpikes2','FrostSpikes3']])==18
 ps=seq('HOLY_AEGIS','TeleportParticlesLoop')[0]
 assert ps['at']==0 and not seq('HOLY_AEGIS','TeleportParticlesIn')
 po=seq('HOLY_AEGIS','TeleportParticlesOut')[0]
 so=seq('HOLY_AEGIS','TeleportSigilOut')[0]
 assets={a['id']:a for a in d['entries']}
 assert near(so['at'],po['at']+len(assets['TeleportParticlesOut']['frames'])/30),'Particles must finish before sigil closes'
 assert seq('DRAGON_BREATH','StormCloud')[0]['at']==0 and seq('DRAGON_BREATH','StormBolt')[0]['at']==0
 assert all(r['playbackRate']==1 and r['originalSpeed'] for r in routes.values()),'Controller/clip time must not be silently rescaled'
 print(json.dumps(dict(controllerRoutes=len(routes),sourceOrder=True,gameplayUnchanged=True)))
if __name__=='__main__':main()
