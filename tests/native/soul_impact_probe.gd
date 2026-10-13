extends SceneTree
# Independent native renderer/force model. This does not execute the C# mod or
# constitute in-game acceptance. Exercises one fixed echo and two real targets.
var assets := {}
var frames := {}
var stage: Node2D
var live: Array = []
var bolts: Array = []
var impacts: Array = []
var rays: Array = []
var clock := 0.0
var elapsed := 0.0
var emitted := {}
var count := 0
var cleaned := 0
var running := false
var targets := [Vector2(860,610),Vector2(1170,610)]

func _initialize() -> void: call_deferred("run")

func require_ok(ok: bool, message: String) -> void:
	if not ok:
		push_error(message)
		quit(1)

func make(key: String, point: Vector2, at: float, duration: float, kind: String = "", loop: bool = false) -> Dictionary:
	if not frames.has(key):
		var a = assets[key]
		var f := SpriteFrames.new()
		f.remove_animation("default")
		f.add_animation("effect")
		var textures := {}
		for page in a.files:
			var im := Image.new()
			require_ok(im.load_png_from_buffer(FileAccess.get_file_as_bytes("res://"+page.file))==OK,"Original PNG decode")
			textures[page.file]=ImageTexture.create_from_image(im)
		for item in a.frames:
			var tex := AtlasTexture.new()
			tex.atlas=textures[item.file]
			tex.region=Rect2(item.rect[0],item.rect[1],item.rect[2],item.rect[3])
			f.add_frame("effect",tex)
		frames[key]=f
	var sprite := AnimatedSprite2D.new()
	sprite.sprite_frames=frames[key]
	sprite.animation="effect"
	sprite.centered=false
	sprite.z_index=-2 if key=="SoulCrater" else (-1 if key=="SoulSpiritTrail" else 0)
	stage.add_child(sprite)
	var v := {"sprite":sprite,"key":key,"point":point,"pivot":point,"born":at,"duration":duration,"kind":kind,"loop":loop,"rotation":0.0}
	live.append(v)
	count+=1
	emitted[key]=emitted.get(key,0)+1
	return v

func shoot(shot: Dictionary) -> void:
	var point: Vector2 = shot.point
	make("SoulRay",point,shot.at,.566+.766,"ray",true)
	for i in 7:
		var v := make("SoulFall",point,shot.at,.566+.766,"tile",true)
		v.point.y-=i*306*4
	make("SoulHit",point,shot.at,39.0/30)
	make("SoulCrater",point,shot.at+.6,2,"crater")
	impacts.append(shot)

func emit(shot: Dictionary) -> void:
	for i in targets.size():
		var point: Vector2 = shot.point/4
		var direction: Vector2 = (targets[i]/4-point).normalized().rotated((-1 if i==0 else 1)*PI/4)
		direction.y=-abs(direction.y)
		var v := make("SoulSpirit",shot.point,shot.at+.566,6,"",true)
		bolts.append({"position":point,"target":targets[i]/4,"velocity":Vector2.ZERO,"impulse":direction*Vector2(200,300),"age":0.0,"trail":.03,"visual":v})

func step() -> void:
	clock+=1.0/60
	while rays.size()>0 and rays[0].at<=clock: shoot(rays.pop_front())
	while impacts.size()>0 and impacts[0].at+.566<=clock: emit(impacts.pop_front())
	for b in bolts.duplicate():
		b.age+=1.0/60
		var delta: Vector2 = b.target-b.position
		var force: Vector2 = ((delta.normalized()*5-b.velocity)*10).limit_length(120)+b.impulse*max(0,1-b.age/.5)
		b.velocity=(b.velocity+force/60).limit_length(5)
		var next: Vector2 = b.position+b.velocity
		var arrived: bool = delta.length()<=2 or Geometry2D.get_closest_point_to_segment(b.target,b.position,next).distance_to(b.target)<=2
		b.position=b.target if arrived else next
		b.visual.point=b.position*4
		b.visual.rotation=b.velocity.angle()
		while b.trail<=b.age and not arrived:
			var v := make("SoulSpiritTrail",b.visual.point,clock,.25,"trail")
			v.rotation=b.visual.rotation
			b.trail+=.03
		if arrived or b.age>6:
			b.visual.duration=clock-b.visual.born
			if arrived: make("SoulSpiritHit",b.visual.point,clock,assets.SoulSpiritHit.frames.size()/30.0)
			bolts.erase(b)

func _process(delta: float) -> bool:
	if not running: return false
	elapsed+=delta
	while clock+1.0/60<=elapsed+.00001: step()
	for v in live.duplicate():
		var age: float = clock-v.born
		if age>=v.duration:
			v.sprite.queue_free()
			live.erase(v)
			cleaned+=1
			continue
		v.sprite.visible=age>=0
		if age<0: continue
		var a = assets[v.key]
		var scale := Vector2.ONE*2
		var point: Vector2 = v.point
		var alpha := 1.0
		if v.kind in ["ray","tile"]:
			var shrink: float = 1 if age<.566 else 1-pow(min(1,(age-.566)/.766),3)
			scale*=shrink
			if v.kind=="ray":
				var t: float = fmod(age,.6)
				var width: float = lerp(1.0,.5,t/.2) if t<.2 else (lerp(.5,1.6,(t-.2)/.2) if t<.4 else lerp(1.6,1.0,(t-.4)/.2))
				scale*=Vector2(width,400)
				alpha=lerp(1.0,200.0/255,t/.3) if t<.3 else lerp(200.0/255,1.0,(t-.3)/.3)
				v.sprite.visible=fmod(age,.183)<.15
			else: point=v.pivot+(v.point-v.pivot)*shrink
		if v.kind=="trail":
			scale.y*=lerp(1.0,.1,age/.25)
			alpha=lerp(1.0,12.0/255,age/.25)
		if v.kind=="crater": alpha=min(1,(v.duration-age)/.3)
		var index: int = int(age*30)
		v.sprite.frame=index%a.frames.size() if v.loop else min(index,a.frames.size()-1)
		v.sprite.position=point
		v.sprite.scale=scale
		v.sprite.offset=-Vector2(a.origin[0],a.origin[1])
		v.sprite.rotation=v.rotation
		v.sprite.modulate.a=alpha
	return false

func run() -> void:
	var cfg = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
	for a in cfg.entries: assets[a.id]=a
	var background := ColorRect.new()
	background.color=Color("2b2520")
	background.size=Vector2(1500,1750)
	root.add_child(background)
	stage=Node2D.new()
	root.add_child(stage)
	var line := Line2D.new()
	line.points=PackedVector2Array([Vector2(300,740),Vector2(1450,740)])
	line.width=2
	line.default_color=Color("b7ab81")
	stage.add_child(line)
	for point in targets:
		var cross := Polygon2D.new()
		cross.polygon=PackedVector2Array([Vector2(-18,0),Vector2(0,-18),Vector2(18,0),Vector2(0,18)])
		cross.color=Color("b7ab81")
		cross.position=point
		stage.add_child(cross)
	var times := [0.0,.8,1.6,2.4,.8,1.2]
	for i in times.size(): rays.append({"at":times[i],"point":Vector2(860+(i%3-1)*96,740)})
	rays.append({"at":1.0,"point":rays[0].point}) # Exercise a native 25% echo branch.
	rays.sort_custom(func(a,b): return a.at<b.at)
	running=true
	var previous := 0.0
	var captures := [.2,.6,.9,1.2,1.7,2.6,3.6,7.2]
	for time in captures:
		await create_timer(time-previous).timeout
		previous=time
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png(cfg.output+"/time-"+str(time)+".png")
	require_ok(emitted.get("SoulRay",0)==7 and emitted.get("SoulHit",0)==7,"All six max-level rays and one echo")
	require_ok(emitted.get("SoulSpirit",0)==14 and emitted.get("SoulSpiritHit",0)==14,"Distinct targets, all force-integrated bolts arrive")
	require_ok(count==cleaned and live.is_empty() and bolts.is_empty(),"All native-controller presentation nodes cleaned")
	print("COMBAT_SEQUENCE_PROBE "+JSON.stringify({"shots":7,"particleTiles":49,"spirits":14,"nodes":count,"cleaned":cleaned,"captures":captures.size(),"independentGDScript":true}))
	quit()
