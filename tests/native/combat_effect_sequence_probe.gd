extends SceneTree
# Independent engine probe of the source timelines (not a C# gameplay test).
var assets := {}
var cache := {}
var emitted := {}
var cleaned := 0
var count := 0
var container: Node2D

func _initialize() -> void:
	call_deferred("run")

func require_ok(condition: bool, reason: String) -> void:
	if not condition:
		push_error(reason)
		quit(1)

func path_point(start: Vector2, end: Vector2, arc: float, t: float) -> Vector2:
	return start.lerp(end,t)+Vector2(0,-4*arc*t*(1-t))

func travel_fraction(c: Dictionary, t: float) -> float:
	if c.get("motion","")!="kr1Fireball": return t
	t=clamp(t,0,1)*15
	var n: int = int(t)
	var k: int = min(n,5)
	return (10*k+k*(k+1)/2.0+15*max(0,n-5)+(t-n)*min(15,11+n))/215.0

func projectile_position(c: Dictionary, start: Vector2, end: Vector2, scale: float, t: float) -> Vector2:
	var arc: float = c.get("gravity",0)*pow(c.get("travelTime",0),2)/8 if c.get("gravity",0)>0 else c.get("arc",0)
	return path_point(start,end,arc*scale,travel_fraction(c,t))

func projectile_direction(c: Dictionary, start: Vector2, end: Vector2, scale: float, t: float) -> Vector2:
	var arc: float = c.get("gravity",0)*pow(c.get("travelTime",0),2)/8 if c.get("gravity",0)>0 else c.get("arc",0)
	return end-start+Vector2(0,-4*arc*scale*(1-2*t))

func spawn(c: Dictionary, delay: float, rate: float, scale: float) -> void:
	var a = assets[c.effect]
	var key: String = c.effect + (":loop" if c.get("loop",false) else ":once")
	if not cache.has(key):
		var frames := SpriteFrames.new()
		frames.remove_animation("default")
		frames.add_animation("effect")
		frames.set_animation_loop("effect",c.get("loop",false))
		frames.set_animation_speed("effect",a.fps)
		var textures := {}
		for page in a.files:
			var im := Image.new()
			require_ok(im.load_png_from_buffer(FileAccess.get_file_as_bytes("res://"+page.file)) == OK,"PNG decoder")
			textures[page.file]=ImageTexture.create_from_image(im)
		for f in a.frames:
			var atlas := AtlasTexture.new()
			atlas.atlas=textures[f.file]
			atlas.region=Rect2(f.rect[0],f.rect[1],f.rect[2],f.rect[3])
			frames.add_frame("effect",atlas,10 if a.frames.size()==1 else 1)
		cache[key]=frames
	var duration: float = c.get("duration",0)
	if not c.get("loop",false) and not c.get("holdLastFrame",false) and not c.get("exactDuration",false):
		duration=max(duration,float(a.frames.size() if a.frames.size()>1 else (0 if duration>0 else 10))/a.fps)
	duration/=rate
	var arc: float = c.get("arc",0)*scale
	var point := Vector2(220+c.get("x",0)*scale+c.get("lane",0)*120,260+c.get("y",0)*scale+(60 if c.get("ground",false) else 0))
	if c.get("origin","")=="ownerPoint": point=Vector2(-100,260)
	if c.get("lineFraction",-1)>=0: point=Vector2(-100,320).lerp(point,c.lineFraction)
	if c.get("targetIndex",-1)>=0: point=Vector2(220+(int(c.targetIndex)%2)*100,260)
	var start := point
	match c.get("origin",""):
		"sky": start=point+Vector2(-100,-450)*scale
		"verticalSky": start=point+Vector2(0,c.get("startY",0)*c.get("sourceScale",1) if c.get("startY",0)!=0 else -450)*scale
		"impact": start=Vector2(220+c.get("lane",0)*120,320)
		"owner": start=Vector2(-100,260)
		"local": start=point+Vector2(c.get("startX",0),c.get("startY",0))*scale
		"split": start=Vector2(220,320-85*scale)
	var item := Node2D.new()
	item.visible=false
	item.z_index=10+c.get("z",0)
	item.modulate=Color(1,1,1,c.get("opacity",1))
	container.add_child(item)
	var sprite := AnimatedSprite2D.new()
	item.add_child(sprite)
	sprite.sprite_frames=cache[key]
	sprite.centered=false
	sprite.scale=Vector2.ONE*c.get("sourceScale",a.displayScale)*scale*c.get("size",1)
	sprite.speed_scale=rate
	sprite.position=-Vector2(a.origin[0],a.origin[1])*c.get("sourceScale",a.displayScale)*scale*c.get("size",1)
	item.position=projectile_position(c,start,point,scale,c.pathFraction) if c.get("pathFraction",0)>0 else (start if c.get("travelTime",0)>0 else point)
	item.rotation=c.get("rotation",0)
	if c.get("face","")!="":
		item.rotation=(Vector2(-100,260)-point if c.face=="source" else (Vector2(220,260) if c.get("origin","")=="ownerPoint" else point)-Vector2(-100,260)).angle()
	if c.get("pathFraction",0)>0: item.rotation=projectile_direction(c,start,point,scale,c.pathFraction).angle()
	if c.get("beam","")!="":
		var beam_start := Vector2(220,320-130*scale) if c.beam=="cloud" else Vector2(-100,260)
		var delta := point-beam_start
		var vertical: bool = a.canvas[1]>a.canvas[0]
		item.position=(point+beam_start)/2
		sprite.scale=Vector2(a.displayScale*scale,delta.length()/a.canvas[1]) if vertical else Vector2(delta.length()/c.get("beamWidth",a.canvas[0]),a.displayScale*scale)
		sprite.position=-Vector2(a.canvas[0],a.canvas[1])*sprite.scale/2
		item.rotation=delta.angle()-(PI/2 if vertical else 0)
	var initial := item.position
	count+=1
	item.tree_exited.connect(func(): cleaned+=1)
	var tween := item.create_tween()
	if delay>0: tween.tween_interval(delay)
	tween.tween_callback(func():
		item.visible=true
		sprite.play("effect")
		emitted[c.effect]=emitted.get(c.effect,0)+1)
	tween.tween_method(func(t: float):
		if c.get("travelTime",0)>0:
			var u: float = min(1,t*duration*rate/c.travelTime)
			item.position=projectile_position(c,start,point,scale,u)
			if not c.get("fixedRotation",false): item.rotation=projectile_direction(c,start,point,scale,u).angle()
		else: item.position=initial+Vector2(c.get("driftX",0),c.get("driftY",0))*scale*t
		item.scale=Vector2.ONE*lerpf(1,c.get("grow",1),t)
		if c.get("spin",0)!=0: item.rotation=c.spin*t*duration*rate
		if c.get("bob",0)!=0: item.position=initial+Vector2(0,c.bob*scale*sin(t*duration*rate*TAU/c.get("bobPeriod",1)))
		var alpha: float = c.get("opacity",1)
		if c.get("pulse",false): alpha*=1-abs(fmod(t*duration*rate,1)*2-1)
		if c.get("fadeIn",0)>0: alpha*=min(1,t*duration*rate/c.fadeIn)
		var fade: float = c.get("fade",.1)/rate
		if fade>0 and t*duration>duration-fade: alpha*=clamp((1-t)*duration/fade,0,1)
		item.modulate.a=alpha,0.0,1.0,duration)
	tween.tween_callback(item.queue_free)

func run() -> void:
	var config = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
	var background := ColorRect.new()
	background.size=Vector2(1500,1750)
	background.color=Color("2b2520")
	root.add_child(background)
	for a in config.entries: assets[a.id]=a
	for i in config.cards.size():
		var route = config.cards[i]
		container=Node2D.new()
		root.add_child(container)
		container.position=Vector2((i%4)*375+60,(i/4)*285+70)
		container.scale=Vector2.ONE*.6
		var label := Label.new()
		label.text=route.cardId.trim_prefix("GENERAL_")
		label.position=Vector2(-60,-65)
		container.add_child(label)
		if route.cardId=="GENERAL_SOUL_IMPACT":
			var ground_line := Line2D.new()
			ground_line.points=PackedVector2Array([Vector2(-20,320),Vector2(450,320)])
			ground_line.default_color=Color("b7ab81")
			ground_line.width=1
			container.add_child(ground_line)
			continue # Dedicated source-controller probe: soul_impact_probe.gd.
		var seq: Array = route.sequence.duplicate(true)
		for c in seq:
			if c.get("speed",0)>0:
				var old: float = c.travelTime
				c.travelTime=320/(c.speed*route.visualScale)
				c.duration=c.travelTime
				for hit in seq:
					if hit.get("afterFlight","")==c.effect: hit.at+=c.travelTime-old
		for r in int(route.repeat):
			for c in seq: spawn(c,(c.at+r*route.gap)/route.playbackRate,route.playbackRate,route.visualScale)
	var previous := 0.0
	var times: Array = [.5,1.0,1.5,2.0,2.5,2.8,5.5,11.5]
	for time in times:
		await create_timer(time-previous).timeout
		previous=time
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png(config.output+"/time-"+str(time)+".png")
		if time==2.5:
			require_ok(emitted.get("Fireball",0)==10 and emitted.get("FireballHit",0)==10,"Full rain barrage reached all ten landings")
	require_ok(cleaned==count,"All timeline layers finish and free")
	print("COMBAT_SEQUENCE_PROBE "+JSON.stringify({"routes":config.cards.size()-1,"soulDelegatedToDedicatedProbe":true,"nodes":count,"cleaned":cleaned,"rainMeteors":emitted.get("Fireball",0),"rainHits":emitted.get("FireballHit",0),"captures":times.size()}))
	quit()
