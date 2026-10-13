"""Source-based regression: fire rain is a barrage, not a single hit per enemy."""
import json,re,sys,subprocess
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
def main():
    source=Path('C:/Users/Lenovo/Desktop/王国保卫战反编译文件/王国保卫战1/反编译脚本/all/templates.lua').read_text('utf8')
    block=source.split('E:register_t("power_fireball_control")',1)[1].split('E:register_t("power_fireball",',1)[0]
    native_count=int(re.search(r'fireball_count\s*=\s*(\d+)',block)[1])
    data=json.loads((Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'src/KingdomGeneral/Assets/CombatEffects/sources.json').read_text('utf8'))
    recipe=next(r for r in data['cards'] if r['cardId']=='GENERAL_RAIN_OF_FIRE')
    sequence=recipe.get('sequence',[])
    meteors=[s for s in sequence if s['effect']=='Fireball']
    assert len(meteors)>=native_count, f'INCOMPLETE: original fire rain emits {native_count}+ meteors per cast; current sequence has {len(meteors)} explicit meteors, old route repeats only once per enemy.'
    required={'Fireball','FireballTrail','FireballShadow','FireballHit','FireballCrater','ScorchedBase','ScorchedFire'}
    assert required<={s['effect'] for s in sequence},'Fire rain missing original projectile, particles, shadow, impact or scorched ground layers'
    assert max(s['at']+s.get('travelTime',0) for s in meteors)>=1.8,'Barrage ends before 2 seconds'
    assert all(s.get('duration',0)>=.6 for s in sequence if s['effect'] in ['ScorchedBase','ScorchedFire']),'No finite original scorched-ground hold'
    phases={
      'SOUL_IMPACT':{'SoulFall','SoulHit','SoulCrater','SoulSpirit','SoulSpiritHit','SoulSpiritTrail'},
      'ICE_LANCE':{'FrostSpikes','FrostSpikes2','FrostSpikes3','WinterTornadoIn','WinterTornadoLoop','WinterTornadoOut','WinterGroundIn','WinterGroundLoop','WinterGroundOut','WinterFlake','WinterGust'},
      'RUNE_SHIELD':{'RoyalKingIn','RoyalKingLoop','RoyalKingOut','RoyalRugIn','RoyalRugLoop','RoyalRugOut','RoyalAreaLoop','RoyalConfettiRun','RoyalEdict','RoyalBuffLoop'},
      'HOLY_AEGIS':{'TeleportSigilIn','TeleportSigilLoop','TeleportSigilOut','TeleportParticlesIn','TeleportParticlesLoop','TeleportParticlesOut','Teleport'},
      'DRAGON_BREATH':{'StormCloudTravel','StormCloud','StormBolt','StormHit'},
      'FOUR_FRONT_ASSAULT':{'BombParent','BombSplit','BombFragment','ClusterHit','FireballCrater'},
      'THUNDER_STRIKE':{'ThunderRay','ThunderRayAlt','ThunderHit','ThunderDecal','ThunderRainDrop','ThunderSplash'},
      'GARRISON':{'SanctuaryHit','SanctuaryDecal','SanctuaryShield','SanctuaryShieldHold','SanctuaryShieldOut','SanctuaryHeal'},
      'ARTILLERY_COVER':{'LavaPulse','LavaSmoke','LavaGround'},
      'FINISHING_FIRE':{'FinalBolt','FinalTrail','FinalHit'},
      'FOCUS_FIRE':{'ArrowLaser','RevealHit'},
    }
    routes={r['cardId']:r for r in data['cards']}
    for id,required in phases.items():
        assert required <= {c['effect'] for c in routes['GENERAL_'+id].get('sequence',[])},id+' is missing original phases'
    teleport=routes['GENERAL_HOLY_AEGIS']['sequence']
    assert all(c['duration']>=121/30 for c in teleport if c['effect'] in ['TeleportSigilLoop','TeleportParticlesLoop']),'Teleport loop truncated before its full original frame cycle'
    assert routes['GENERAL_RAIN_OF_ARROWS']['effects']==['ArcherArrowFlight','BulletHit'],'Ultimate arrow must not reuse armor-breaker laser'
    # The user's accepted boss effects are byte-identical to the previous package.
    before=json.loads(subprocess.check_output(['git','show','HEAD:src/KingdomGeneral/Assets/CombatEffects/sources.json'],cwd=ROOT))
    for a in data['entries']:
        if a['id'].startswith('Overseer'):
            assert a==next(x for x in before['entries'] if x['id']==a['id']),'Accepted boss effect changed'
            for f in a['files']:
                assert (ROOT/'src/KingdomGeneral/Assets/CombatEffects'/f['file']).read_bytes()==subprocess.check_output(['git','show','HEAD:src/KingdomGeneral/Assets/CombatEffects/'+f['file']],cwd=ROOT)
    print(json.dumps({'originalBaseMeteors':native_count,'castMeteors':len(meteors),'completeFireRain':True,'multilayerRoutes':len(phases)+1,'bossUnchanged':True}))
if __name__=='__main__':main()
