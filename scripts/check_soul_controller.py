"""Regression for the missing KR4 max-level controller and beam layer."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def check():
    data=json.loads((ROOT/'src/KingdomGeneral/Assets/CombatEffects/sources.json').read_text('utf8'))
    assets={a['id']:a for a in data['entries']}
    route=next(r for r in data['cards'] if r['cardId']=='GENERAL_SOUL_IMPACT')
    assert 'SoulRay' in assets,'Original static ray layer is missing; particles alone are not the native beam'
    assert route.get('controller')=='kr4SoulImpact','Soul spell still uses the generic approximation'
    assert [c['at'] for c in route['sequence'] if c['effect']=='SoulHit']==[0,.8,1.6,2.4,.8,1.2]
    assert len(assets['SoulSpiritTrail']['frames'])==1,'Original projectile uses the static bolt_particle, not another animation'
    assert assets['SoulHit']['source']['anchor']==[.5,.5]
    source=(ROOT/'src/KingdomGeneral/Mechanics/GeneralSoulImpactEffects.cs').read_text('utf8')
    for key in ['Plan(', 'Step(', '120', '.03f', '.566f','SoulRay','SoulSpiritHit']:
        assert key in source,key
    assert 'soulHoming' not in (ROOT/'src/KingdomGeneral/Mechanics/GeneralCombatEffects.cs').read_text('utf8')
    print('KR4 Soul controller routing, full-level schedule, original beam/particle/pivot and obsolete path removal verified')
if __name__=='__main__':check()
