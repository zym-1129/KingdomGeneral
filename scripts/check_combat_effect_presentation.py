"""Regression for user-reported undersized card FX and slow Soul Impact."""
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]

def main():
    data=json.loads((ROOT/'src/KingdomGeneral/Assets/CombatEffects/sources.json').read_text('utf8'))
    assets={a['id']:a for a in data['entries']}
    routes={r['cardId']:r for r in data['cards']}
    soul=routes['GENERAL_SOUL_IMPACT']
    scale=soul.get('visualScale',1)
    rate=soul.get('playbackRate',1)
    hit=assets['SoulHit']
    size=max(hit['canvas'])*hit['displayScale']*scale
    landings=[c['at']/rate for c in soul['sequence'] if c['effect']=='SoulHit']
    assert size>=600, f'UNDERSIZED Soul Impact: peak diameter {size:.1f}px; expected at least 600px after user feedback'
    assert max(landings)<=2.2, f'SLOW Soul Impact: last main impact {max(landings):.3f}s; expected <=2.2s at source 0.8s intervals'
    assert soul['impactDelay']/rate<=2.2,'Soul spell still blocks the card queue for too long'
    for r in data['cards']:
        assert r.get('visualScale',1)>=1.5,'Undersized card route: '+r['cardId']
        assert 1<=r.get('playbackRate',1)<=4,'Invalid playback rate'
        end=0
        for c in r['sequence']:
            a=assets[c['effect']];n=len(a['frames']);duration=c.get('duration',0)
            life=duration if c.get('loop',False) else max(duration,(n if n>1 else (0 if duration>0 else 10))/a['fps'])
            end=max(end,c['at']+life)
        total=(end+(r['repeat']-1)*r['gap'])/r.get('playbackRate',1)
        assert r.get('originalSpeed') or total<=2.5, f"OVERLONG {r['cardId']}: {total:.3f}s including exit and ground"
    assert sum(r.get('originalSpeed',False) for r in routes.values())==9,'All nine animated spells retain original speed'
    assert all(r['playbackRate']==1 for r in routes.values() if r.get('originalSpeed')),'Do not speed up source spell animations'
    rain=routes['GENERAL_RAIN_OF_FIRE']
    assert all(c.get('origin')=='verticalSky' and c.get('arc',0)==0 for c in rain['sequence'] if c['effect'] in ['Fireball','FireballTrail']),'Rain must fall vertically, with matching trails'
    # KR1 template proportions must survive the StS2 overall enlargement.
    layers=[c for c in rain['sequence'] if c['effect'] in ['Fireball','FireballTrail','FireballShadow','FireballHit','FireballCrater','ScorchedBase','ScorchedFire']]
    assert all(c.get('sourceScale')==2.2 for c in layers),'KR1 rain layers were independently resized, breaking source proportions'
    assert all(c.get('motion')=='kr1Fireball' for c in layers if c['effect'] in ['Fireball','FireballTrail']),'Missing original accelerating descent'
    assert sum(c['effect']=='FireballTrail' for c in layers)==290,'KR1 60Hz continuous particle emission missing'
    assert assets['FireballHit']['source'].get('anchor')==[.5,.15],'Explosion must use original ground anchor'
    balls=[c for c in layers if c['effect']=='Fireball']
    assert [round(c['at'],2) for c in balls]==[round(i*.33,2) for i in range(5) for _ in range(2)],'KR1 primary/cataclysm waves must be simultaneous'
    royal=routes['GENERAL_RUNE_SHIELD']
    assert all(c.get('ground') for c in royal['sequence']),'Royal king and buff layers must all use the foot anchor'
    assert all(c.get('ground') and c.get('y',0)==0 for c in soul['sequence'] if c['effect']=='SoulFall'),'Soul beam must end on the ground, not the body center'
    balls=[c for c in soul['sequence'] if c['effect']=='SoulSpirit']
    assert all(c['travelTime']==.22 for c in balls),'Soul spirits must use user-requested .22-second flight'
    assert [round(c['at'],3) for c in soul['sequence'] if c['effect']=='SoulFall']==[0,.8,1.6],'Native soul rain delay must not be compressed'
    assert all(c.get('origin')=='impact' and c.get('targetIndex',-1)>=0 for c in balls),'Spectres must split from the impact and seek an enemy'
    assert all(c.get('ground') for c in routes['GENERAL_HOLY_AEGIS']['sequence']),'Portal layers must share the floor pivot'
    assert not any(c['effect']=='RoyalConfettiRun' for c in royal['sequence']),'User requested no royal cannon confetti'
    assert all(c['travelTime']<=.3 for c in rain['sequence'] if c['effect']=='Fireball'),'Meteor descent is still slower than the requested .3-second pass'
    assert assets['SoulHit']['source'].get('anchor')==[.5,.5],'Soul shockwave still uses the cropped bottom instead of original ground pivot'
    print(json.dumps(dict(routes=len(routes),soulImpactPixels=round(size),soulLastLanding=round(max(landings),3),soulCardWait=soul['impactDelay']/rate)))

if __name__=='__main__':main()
