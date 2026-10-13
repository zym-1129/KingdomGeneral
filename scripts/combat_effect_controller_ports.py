"""Controller-derived visual programs, not damage/summoning programs.

Original source callbacks are recorded in kr-effect-controllers.json. Static StS2
targets replace paths; deterministic spread replaces cosmetic U.frandom calls.
The accepted KR1 rain and KR4 Soul Impact programs are deliberately untouched.
"""
import math
from combat_effect_sequences import cue,flight,ground

SPRITES=[('ShrapnelSmoke',1,'fx_rifle_smoke',150),
 ('LavaGroundAlt',2,'@EarthquakeTower_Lava2',260),
 ('LavaCrack1',2,'@EarthquakeTower_HitDecal1',230),
 ('LavaCrack2',2,'@EarthquakeTower_HitDecal2',230)]
EXOS=[]
for key,path,clips,size in [
 ('EagleMarkBird','go_towers_archers/archer_markbirdDef.exo3',[('','start')],300),
 ('EagleMark','go_towers_archers/archer_markDef.exo3',[('In','start'),('Loop','idle'),('Out','fade')],170),
 ('WinterElora','go_power_wintersongs_wrath/eloraDef.exo3',[('In','in'),('Loop','loop'),('Out','out')],220),
 ('WinterFume','go_power_wintersongs_wrath/fumeDef.exo3',[('Loop','loop')],310),
]:
 for suffix,clip in clips:EXOS.append((key+suffix,path,clip,size))

def apply(recipes,entries):
 assets={a['id']:a for a in entries}
 def seconds(key):return len(assets[key]['frames'])/assets[key]['fps']
 def put(key,sequence,wait):recipes['GENERAL_'+key]=dict(sequence=sequence,wait=wait)
 # Eagle is queued BEFORE the 28-frame cast wait; mark has start/idle/fade.
 put('FOCUS_FIRE',[ground('EagleMarkBird',fade=0),ground('EagleMarkIn',28/30,fade=0),
   ground('EagleMarkLoop',47/30,seconds('EagleMarkLoop'),loop=True,fade=0),
   ground('EagleMarkOut',47/30+seconds('EagleMarkLoop'),fade=0)],28/30)
 # The former image was the missed spear stuck in the ground, not the projectile.
 put('ANTI_CAVALRY',[flight('OakSpear',time=14/30,gravity=900,fade=0),cue('OakSpearHit',14/30,fade=0)],14/30)
 # Musketeer fires six bullets simultaneously, each random 4--8 source frames.
 shrapnel=[cue('ShrapnelSmoke',origin='ownerPoint',face='target',fade=0)]
 for i in range(6):
  t=(4+((i*3)%7)/6*4)/30
  kw=dict(x=math.cos(i*math.tau/6)*24,y=math.sin(i*math.tau/6)*12)
  shrapnel += [flight('ShrapnelBullet',time=t,gravity=900,fade=0,**kw),ground('Shrapnel',t,fade=0,**kw)]
 put('CLEAR_STRAGGLERS',shrapnel,8/30)
 # Original shotgun.update is straight motion at 20*FPS units/s, not a parabola.
 put('REPEATING_CROSSBOW',[flight('CrossbowBolt',time=16/30,speed=600,fade=0),
   cue('BulletHit',16/30,afterFlight='CrossbowBolt',face='target',fade=0)],16/30)
 # DWAARP creates cracked earth, smoke and a 0/.1/3/3.6 alpha lava decal.
 lava=[ground('LavaPulse',duration=.32,grow=2.4,fade=.32)]
 for i in range(6):
  kw=dict(x=math.cos(i*math.tau/6)*85,y=math.sin(i*math.tau/6)*35)
  lava += [ground('LavaCrack1' if i%2==0 else 'LavaCrack2',duration=3.6,fadeIn=.1,fade=.6,**kw),
    ground('LavaSmoke',((i*7)%10)/10,fade=0,**kw),
    ground('LavaGround' if i%2==0 else 'LavaGroundAlt',duration=3.6,fadeIn=.1,fade=.6,**kw)]
 put('ARTILLERY_COVER',lava,.32)
 # The attack's decal spawns at release. Its sixth frame inserts hit decal/aura.
 si=seconds('SanctuaryShield');sl=seconds('SanctuaryShieldHold');heal=seconds('SanctuaryHeal')
 put('GARRISON',[ground('SanctuaryHit',fade=0),ground('SanctuaryDecal',6/30,fade=0),
   ground('SanctuaryShield',6/30,fade=0),ground('SanctuaryShieldHold',6/30+si,sl,loop=True,fade=0),
   ground('SanctuaryShieldOut',6/30+si+sl,fade=0),ground('SanctuaryHeal',6/30,heal,loop=True,fade=0)],6/30)
 # Six stationary ground segments at i/6. No flying torches or rising filler.
 column=[ground('FireColumnParticle',i*2/30,10/30,origin='ownerFeet',lineFraction=(i+1)/6,exactDuration=True,fade=0) for i in range(6)]
 column.append(ground('FireColumn',12/30,sourceScale=.75,fade=0))
 put('HELLFIRE_PILLAR',column,24/30)
 # Native ballista final-shot branch is a ray with width=162.5, not a missile.
 put('FINISHING_FIRE',[cue('FinalBolt',duration=11/30,beam='owner',beamWidth=162.5,exactDuration=True,fade=0),
   cue('FinalHit',3/30,face='source',fade=0)],3/30)
 # 1+2*3 fragments. Each gets 10/30 + i/30*random(1,2), per bomb_cluster.update.
 cluster=[flight('BombParent',time=29/30,gravity=900,ground=True,y=-85,spin=math.radians(20)*30,fade=0),
   ground('BombSplit',29/30,y=-85,fade=0)]
 for i in range(1,8):
  t=10/30+i/30*(1+i%2)
  kw=dict(lane=(i-4)/3)
  cluster += [flight('BombFragment',29/30,t,'split',gravity=900,ground=True,rotation=math.radians(i*17%100),fixedRotation=True,fade=0,**kw),
    ground('ClusterHit',29/30+t,fade=0,**kw),ground('FireballCrater',29/30+t,2.5,fade=1.5,**kw)]
 put('FOUR_FRONT_ASSAULT',cluster,29/30+max(c.get('travelTime',0) for c in cluster))
 # Wintersong: shared expiry AFTER every persistent layer has shown one loop.
 # Full researched spikes: six rings, alternating four/two subpath placements.
 ti=1/30;gi=15/30;ei=seconds('WinterEloraIn')
 end=max(ti+seconds('WinterTornadoIn')+seconds('WinterTornadoLoop'),
   gi+seconds('WinterGroundIn')+seconds('WinterGroundLoop'),ei+seconds('WinterEloraLoop'),ei+seconds('WinterFumeLoop'))
 winter=[]
 for prefix,at,kw in [('WinterElora',0,dict(z=0)),('WinterTornado',ti,dict(x=-6,y=46,z=1)),('WinterGround',gi,dict(x=-6,y=56,z=-3,size=.75))]:
  fade=0;start=at+seconds(prefix+'In')
  winter += [ground(prefix+'In',at,fade=fade,**kw),ground(prefix+'Loop',start,end-start,holdLastFrame=True,fade=0,**kw),ground(prefix+'Out',end,fade=0,**kw)]
 winter.append(ground('WinterFumeLoop',ei,end-ei+1,holdLastFrame=True,y=-20,fadeIn=1,fade=1))
 for i in range(1,7):
  key=['FrostSpikes','FrostSpikes2','FrostSpikes3'][(i-1)//2]
  for sign in [-1,1]:
   for depth in ([0] if i%2==0 else [-1,1]):
    winter.append(ground(key,.05+(i-1)*.1,x=sign*i*32,y=depth*22,fade=0))
 for i in range(math.ceil(end*20)):
  winter.append(cue('WinterFlake',i/20,3+(i%3),x=(i*97%760)-380,y=-300,driftX=-150,driftY=260,fade=.5,spin=1,exactDuration=True))
 for i in range(math.ceil(end*2)):
  winter.append(cue('WinterGust',i/2,1,x=-450,y=(i*77%240)-180,driftX=800,opacity=.3,fade=.2,exactDuration=True))
 put('ICE_LANCE',winter,.65)
 # Royal field fade is independent of the king. No user-excluded confetti.
 kingend=seconds('RoyalKingIn')+seconds('RoyalKingLoop')
 areaLife=seconds('RoyalAreaLoop')+2 # one full visible loop plus in/out alpha
 royal=[ground('RoyalAreaLoop',duration=areaLife,holdLastFrame=True,fadeIn=1,fade=1)]
 for prefix,kw in [('RoyalRug',{}),('RoyalKing',dict(z=0))]:
  royal += [ground(prefix+'In',fade=0,**kw),ground(prefix+'Loop',seconds(prefix+'In'),seconds(prefix+'Loop'),loop=True,fade=0,**kw),ground(prefix+'Out',kingend,fade=0,**kw)]
 royal += [ground('RoyalEdict',z=0,size=.95,fade=0),ground('RoyalBuffLoop',seconds('RoyalEdict'),seconds('RoyalBuffLoop')+1,holdLastFrame=True,z=0,size=.95,fade=1)]
 put('RUNE_SHIELD',royal,1.2)
 # PS starts directly in idle. End callback awaits PS-out before sigil-out.
 ps=seconds('TeleportParticlesLoop');sigilin=seconds('TeleportSigilIn');sigilloop=seconds('TeleportSigilLoop')
 end=max(ps,sigilin+sigilloop)
 kw=dict(sourceScale=1.6,fade=0)
 teleport=[ground('TeleportSigilIn',**kw),ground('TeleportSigilLoop',sigilin,end-sigilin,holdLastFrame=True,**kw),
   ground('TeleportParticlesLoop',0,end,holdLastFrame=True,y=40,z=0,**kw),
   ground('TeleportParticlesOut',end,y=40,z=0,**kw),ground('TeleportSigilOut',end+seconds('TeleportParticlesOut'),**kw)]
 # Actual enemy teleport FX is independent; no position change in this mod.
 teleport += [ground('Teleport',z=0,fade=0),ground('Teleport',3/30+.34,z=0,fade=0)]
 put('HOLY_AEGIS',teleport,1)
 # KRCOFollowTarget (native): cooldown/action_time=0 => shoot immediately,
 # then travel loop; bob +/-3 in .5s, fade in .3/out .5; no clip-length wait.
 shoot=seconds('StormCloud');travel=seconds('StormCloudTravel')
 storm=[ground('StormCloud',duration=shoot,sourceScale=2,y=-130,z=0,fadeIn=.3,fade=0,bob=6,bobPeriod=1),
   ground('StormCloudTravel',shoot,travel+.5,holdLastFrame=True,sourceScale=2,y=-130,z=0,fade=.5,bob=6,bobPeriod=1),
   ground('StormBolt',duration=.633,beam='cloud',exactDuration=True,fade=0),ground('StormHit',.066,fade=0)]
 put('DRAGON_BREATH',storm,.066)
 # Archer ultimate reuses normal arrow projectile; native attack CD=.3s.
 arrowtime=2*math.sqrt(2*35/900)
 put('RAIN_OF_ARROWS',[flight('ArcherArrowFlight',time=arrowtime,gravity=900,fade=0),cue('BulletHit',arrowtime,face='target',fade=0)],arrowtime)
 # Each StS2 random damage command has already selected its target. Play ONE
 # original thunder variant per command; do not invent additional hits/RNG.
 # Storm rain (20 drops/.1s, each .2s flight) is a finite cosmetic cycle here.
 thunder=[ground('ThunderRay',duration=.2,exactDuration=True,z=0,fade=.1),ground('ThunderHit',fade=0),ground('ThunderDecal',fade=0)]
 for i in range(20):
  at=(i*17%20)/100;x=(i*67%300)-150;y=(i*37%60)-30
  thunder += [flight('ThunderRainDrop',at,.2,'local',startX=-150,startY=-470,ground=True,x=x,y=y,opacity=.8,fade=0),
    ground('ThunderSplash',at+.2,x=x,y=y,fade=0)]
 put('THUNDER_STRIKE',thunder,.3)
