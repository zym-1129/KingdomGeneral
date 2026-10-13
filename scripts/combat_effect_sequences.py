"""Original effect layers and finite StS2 presentation timelines.

Timing adaptations are explicit. Cosmetic emissions never cause extra damage.
The fire rain uses KR1's fully researched 5 primary + 5 cataclysm meteors,
0.33s native burst interval. No tower/soldier actors are imported.
"""
SPRITES=[
 ('FireballTrail',1,'fireball_particle',80),
 ('FireballShadow',1,'fireball_shadow',180),
 ('FireballCrater',1,'@decal_bomb_crater',230),
 ('ScorchedBase',1,'@decal_scorched_earth_base',270),
 ('ScorchedFire',1,'@decal_scorched_earth_fire',270),
 ('LavaPulse',2,'@EarthquakeTower_HitDecal3',270),
 ('BombParent',1,'@bombs_0005',90),
 ('BombFragment',1,'@bombs_0006',60),
 ('BombSplit',1,'explosion_air',180),
 ('ShrapnelBullet',1,'@bombs_0007',80),
 ('OakSpear',3,'@forestKeeper_proySpecial_0002-f',150),
 ('BulletHit',2,'blood_splat_red',135),
 ('ThunderRayAlt',3,'@ray_0002',620),
 ('ThunderDecal',3,'decal_power_thunder_explosion',270),
 ('ThunderRainDrop',3,'@lightning_storm_rain_drop',55),
 ('ThunderSplash',3,'fx_power_thunder_rain_splash',65),
 ('FireColumnParticle',5,'dwarven_flamespitter_tower_scorching_torches_particle_idle',90),
 ('FinalTrail',5,'ballista_tower_special_arrow_fx_idle',100),
 ('FrostSpikes2',6,'elora_multi_spiker_2_in',310),
 ('FrostSpikes3',6,'elora_multi_spiker_3_in',310),
 ('WinterTornadoIn',6,'elora_multi_tornado_in',330),
 ('WinterTornadoLoop',6,'elora_multi_tornado_loop',330),
 ('WinterTornadoOut',6,'elora_multi_tornado_out',330),
 ('WinterGroundIn',6,'elora_multi_decal_elora_in',340),
 ('WinterGroundLoop',6,'elora_multi_decal_elora_loop',340),
 ('WinterGroundOut',6,'elora_multi_decal_elora_out',340),
 ('WinterFlake',6,'elora_multi_snowflake_small',25),
 ('WinterGust',6,'elora_multi_gust',240),
 ('WinterHit',6,'elora_multi_hit_in',200),
 ('SanctuaryHit',6,'light_priestess_FX_skill_a_hit_action',190),
 ('SanctuaryDecal',6,'light_priestess_FX_skill_a_hit_decal_action',230),
 ('SanctuaryShieldHold',6,'light_priestess_FX_skill_a_shield_big_idle',200),
 ('SanctuaryShieldOut',6,'light_priestess_FX_skill_a_shield_big_out',200),
]
PLISTS=[
 ('StormCloudTravel','deep_devils_reef_tower_storm_cloud_animations.plist','deep_devils_reef_tower_storm_cloud_travel',260),
 ('StormHit','deep_devils_reef_tower_storm_bolt_hit_animations.plist','deep_devils_reef_tower_storm_bolt_hit_run',190),
 ('SoulCrater','@power_soul_impact_explosion_decal.png','',300),
 ('SoulSpirit','power_soul_impact_proyectile_animations.plist','power_soul_impact_bolt_travel',80),
 ('SoulSpiritHit','power_soul_impact_proyectile_animations.plist','power_soul_impact_bolt_hit',130),
 ('SoulSpiritTrail','power_soul_impact_proyectile_particle_animations.plist','power_soul_impact_bolt_particle_1',60),
]
EXOS=[]
for key,path,clips,size in [
 ('RoyalKing','go_power_royal_edict/royal_edictDef.exo3',[('In','lvl1run'),('Loop','lvl1loop'),('Out','lvl1loopend')],210),
 ('RoyalRug','go_power_royal_edict/royal_edict_underDef.exo3',[('In','lvl1run'),('Loop','lvl1loop'),('Out','lvl1loopend')],210),
 ('RoyalArea','go_power_royal_edict/royal_edict_decalDef.exo3',[('Loop','loop')],360),
 ('RoyalConfetti','go_power_royal_edict/royal_edict_confettiDef.exo3',[('Run','run')],160),
 ('RoyalBuff','go_power_royal_edict/royal_edict_towerbuffDef.exo3',[('Loop','loop')],310),
 ('TeleportSigil','go_power_teleportation_sigil/sigil_lvl1Def.exo3',[('In','in'),('Loop','loop'),('Out','out')],340),
 ('TeleportParticles','go_power_teleportation_sigil/portal_particlesDef.exo3',[('In','in'),('Loop','idle'),('Out','out')],340),
 ('ArcherArrow','go_towers_archers/archerarrow2Def.exo3',[('Flight','idle')],110),
]:
 for suffix,clip in clips:EXOS.append((key+suffix,path,clip,size))

def cue(effect,at=0,duration=0,**kw):
 return dict(effect=effect,at=round(at,4),duration=duration,**kw)
def flight(effect,at=0,time=.55,origin='owner',**kw):
 return cue(effect,at,time,travelTime=time,origin=origin,loop=True,**kw)
def ground(effect,at=0,duration=0,**kw):return cue(effect,at,duration,ground=True,**dict(dict(z=-2),**kw))
def trail(effect,at,time,origin='sky',count=12,**kw):
 # Deterministic sample positions along the same original projectile path.
 return [cue(effect,at+(i/count)*time,.32,origin=origin,pathFraction=i/count,opacity=.7,fade=.25,**kw) for i in range(1,count)]

def sequences():
 result={}
 def put(id,seq,wait=None):result['GENERAL_'+id]=dict(sequence=seq,wait=wait)
 put('SWORD_THRUST',[cue('ArterialBlood')])
 put('FOCUS_FIRE',[cue('ArrowLaser',duration=23/30,beam='owner'),cue('RevealHit',1/30)],.1)
 put('ANTI_CAVALRY',[flight('OakSpear',time=.5),cue('OakSpearHit',.5)],.5)
 put('FOREST_AMBUSH',[cue('AssassinHit')])
 put('CLEAR_STRAGGLERS',[flight('ShrapnelBullet',time=.6,arc=110),cue('Shrapnel',.6),ground('FireballCrater',.65,2.5,fade=1.5)],.6)
 put('REPEATING_CROSSBOW',[flight('CrossbowBolt',time=16/30),cue('BulletHit',16/30)],.55)
 put('BRAVE_CHARGE',[cue('BladeHit')])
 put('ARTILLERY_COVER',[ground('LavaPulse',duration=.32,grow=2.4,fade=.32),ground('LavaSmoke',.05),ground('LavaGround',.1,3.6,fade=.6)],.35)
 fire=[]
 fall=.3 # User-requested faster descent; waves and original clip FPS stay unchanged.
 # KR1 all/templates.lua and all/scripts.lua: same source-pixel scale for
 # every layer, paired 0.33s waves, accelerating vertical fall, 60Hz particles.
 # Cosmetic scatter is deterministic; no gameplay random stream is consumed.
 for i in range(5):
  for broad in [False,True]:
   at=i*.33
   lane=([-.22,.13,-.05,.23,0][i] if not broad else [-.95,.7,-.6,.9,.35][i])
   y=([-18,12,-5,19,-14][i] if not broad else [28,-24,18,-18,34][i])
   kw=dict(lane=lane,y=y,sourceScale=2.2)
   fire += [ground('FireballShadow',at,fall,z=-3,fade=0,loop=True,**kw),flight('Fireball',at,fall,'verticalSky',ground=True,motion='kr1Fireball',startY=-215,fade=0,**kw)]
   for j in range(1,30):
    fire.append(cue('FireballTrail',at+j/30*fall,.3,origin='verticalSky',pathFraction=j/30,motion='kr1Fireball',startY=-215,ground=True,
      size=.4+((j*17+i*7)%51)/100,grow=2.5,opacity=1,fade=.3,**kw))
   fire += [ground('FireballHit',at+fall,z=0,fade=0,**kw),ground('FireballCrater',at+fall,1,fade=.4,**kw),
     ground('ScorchedBase',at+fall,1,z=-4,fadeIn=10/30,fade=.4,**kw),ground('ScorchedFire',at+fall,1,z=-3,pulse=True,fadeIn=10/30,fade=.4,**kw)]
 put('RAIN_OF_FIRE',fire,1.32+fall+.6)
 put('LIGHTNING_BOLT',[ground('FlashLightning',duration=10/30,z=0)],.18)
 # Native one-loop presentation: no source frames are sped up or skipped.
 winter=[ground('WinterGroundIn',.5),ground('WinterTornadoIn',1/30),ground('WinterGroundLoop',.5+16/30,10/30,loop=True),
   ground('WinterTornadoLoop',1/30+.5,10/30,loop=True),ground('WinterTornadoOut',1/30+.5+10/30),ground('WinterGroundOut',.5+16/30+10/30)]
 for i,key in enumerate(['FrostSpikes','FrostSpikes2','FrostSpikes3']):winter += [ground(key,.05+i*.1,x=(i-1)*65),cue('WinterHit',.25+i*.1)]
 for i in range(25):winter.append(cue('WinterFlake',i*.055,.65,x=((i*37)%250)-125,y=-170,driftX=-65,driftY=150,fade=.35,spin=1))
 for i in range(4):winter.append(cue('WinterGust',.3+i*.3,.8,x=-130,y=-45,driftX=260,opacity=.3,fade=.3))
 put('ICE_LANCE',winter,1.5)
 soul=[]
 for i in range(3):
  at=i*.8;kw=dict(lane=[-.7,0,.7][i]);soul += [ground('SoulFall',at,z=0,**kw),ground('SoulHit',at+16/30,**kw),ground('SoulCrater',at+16/30+.6,.7,fade=.3,**kw)]
  for j in range(2):
   # Both spectres emerge from the impact, rather than converge from space.
   emit=at+16/30;target=dict(targetIndex=(i+j),motion='soulHoming',startX=(j*2-1)*18,startY=-18,**kw)
   soul += [flight('SoulSpirit',emit,.22,'impact',**target),cue('SoulSpiritHit',emit+.22,**target)]
   soul += trail('SoulSpiritTrail',emit,.22,'impact',count=8,**target)
 put('SOUL_IMPACT',soul,2*.8+16/30)
 royal=[ground('RoyalAreaLoop',duration=1,loop=True),ground('RoyalRugIn'),ground('RoyalKingIn',z=0),
   ground('RoyalRugLoop',34/30,16/30,loop=True),ground('RoyalKingLoop',34/30,16/30,loop=True,z=0),
   ground('RoyalRugOut',50/30),ground('RoyalKingOut',50/30,z=0),ground('RoyalEdict',z=0),ground('RoyalBuffLoop',35/30,19/30,loop=True,z=0)]
 put('RUNE_SHIELD',royal,1.2)
 teleport=[ground('TeleportSigilIn'),ground('TeleportSigilLoop',.7,121/30,loop=True),ground('TeleportSigilOut',.7+121/30),ground('TeleportParticlesIn',z=0),ground('TeleportParticlesLoop',.7,121/30,loop=True,z=0),ground('TeleportParticlesOut',.7+121/30,z=0),ground('Teleport',.8,z=0),ground('Teleport',.7+121/30,z=0)]
 put('HOLY_AEGIS',teleport,1.0)
 put('GARRISON',[ground('SanctuaryDecal',.55),cue('SanctuaryHit',.55),cue('SanctuaryShield',.55),cue('SanctuaryShieldHold',1.15,1.5),cue('SanctuaryHeal',.55,2.1,loop=True),cue('SanctuaryShieldOut',2.65)],.55)
 thunder=[ground('ThunderRay',duration=.14,z=0),ground('ThunderRayAlt',.14,.16,z=0),ground('ThunderHit',.04),ground('ThunderDecal',.06)]
 for i in range(10):thunder += [flight('ThunderRainDrop',i*.035,.22,'sky',x=(i*23)%160-80,opacity=.6),ground('ThunderSplash',i*.035+.22,x=(i*23)%160-80)]
 put('THUNDER_STRIKE',thunder,.25)
 column=[flight('FireColumnParticle',time=.6,arc=95),ground('FireColumn',.6)]
 for i in range(10):column.append(cue('FireColumnParticle',.6+i*.08,.7,y=-35,driftY=-170,driftX=((i*17)%60)-30,fade=.35,loop=True))
 put('HELLFIRE_PILLAR',column,1.1)
 # Original cloud follow_target: one full shoot cycle, ray lifetime .633s,
 # hit delay .066s. User requests one complete persistent-field cycle.
 storm=[ground('StormCloudTravel',y=-155,z=0),ground('StormCloud',32/30,32/30,loop=True,y=-155,z=0),
   cue('StormBolt',32/30,.633,beam='cloud'),cue('StormHit',32/30+.066)]
 put('DRAGON_BREATH',storm,32/30+.066)
 final=[flight('FinalBolt',time=.65),cue('FinalHit',.65)]+trail('FinalTrail',0,.65,'owner',count=12)
 put('FINISHING_FIRE',final,.65)
 put('RAIN_OF_ARROWS',[flight('ArcherArrowFlight',time=.45,arc=50),cue('BulletHit',.45)],.45)
 cluster=[flight('BombParent',time=29/30,arc=150,y=-85),cue('BombSplit',29/30,y=-85)]
 for i in range(6):
  lane=(i-2.5)/2.5;at=29/30
  cluster += [flight('BombFragment',at,10/30,'split',lane=lane,arc=35,ground=True),ground('ClusterHit',at+10/30,lane=lane),ground('FireballCrater',at+10/30,2.5,lane=lane,fade=1.5)]
 put('FOUR_FRONT_ASSAULT',cluster,1.35)
 return result
