extends SceneTree

var output: String
var sprites: Array[AnimatedSprite2D] = []
var seen: Array = []
var finished: Array = []
var timings: Array = []
var start: int

func require_ok(condition: bool, reason: String) -> void:
	if not condition:
		push_error(reason)
		quit(1)

func _initialize() -> void:
	call_deferred("run")

func shot(name: String) -> void:
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(output + "/" + name + ".png")

func run() -> void:
	var config = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
	output = config.output
	var background := ColorRect.new()
	background.color = Color("343b41")
	background.size = Vector2(1920,1080)
	root.add_child(background)
	for i in config.entries.size():
		var clip = config.entries[i]
		var image := Image.new()
		require_ok(image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://" + clip.file)) == OK, "PNG decoder " + clip.id)
		var sheet := ImageTexture.create_from_image(image)
		var frames := SpriteFrames.new()
		frames.remove_animation("default")
		frames.add_animation(clip.id)
		frames.set_animation_speed(clip.id, clip.fps)
		frames.set_animation_loop(clip.id, clip.loop)
		for rect in clip.rects:
			var texture := AtlasTexture.new()
			texture.atlas = sheet
			texture.region = Rect2(rect[0],rect[1],rect[2],rect[3])
			frames.add_frame(clip.id, texture)
		var owner_node := Node2D.new()
		owner_node.position = Vector2(240 + (i % 4)*480, 440 + (i / 4)*500)
		root.add_child(owner_node)
		var sprite := AnimatedSprite2D.new()
		sprite.name = "Visuals"
		sprite.sprite_frames = frames
		sprite.centered = false
		sprite.scale = Vector2.ONE*config.displayScale
		sprite.position = -Vector2(clip.pivot[0],clip.pivot[1])*config.displayScale
		owner_node.add_child(sprite)
		sprite.owner = owner_node
		sprite.unique_name_in_owner = true
		require_ok(owner_node.get_node("%Visuals") == sprite, "native unique body lookup")
		var label := Label.new()
		label.text = clip.id + "  " + str(clip.fps) + " FPS"
		label.position = Vector2(-150, 30)
		owner_node.add_child(label)
		sprites.append(sprite)
		seen.append([0])
		finished.append(false)
		timings.append(0.0)
		sprite.frame_changed.connect(func():
			if not seen[i].has(sprite.frame): seen[i].append(sprite.frame)
		)
		sprite.animation_finished.connect(func():
			if finished[i]: return
			finished[i] = true
			timings[i] = (Time.get_ticks_usec()-start)/1000000.0
		)
	# Warm up texture uploads/shader compilation before measuring playback.
	await shot("ready")
	# The first process delta after synchronous readback includes that stall.
	# Let several empty frames pass before starting the timed animations.
	for _warmup in 4: await process_frame
	start = Time.get_ticks_usec()
	for sprite in sprites: sprite.play()
	# Do not stall the render thread for image readback during the timed run.
	await create_timer(1.40).timeout
	await shot("finished")
	for i in sprites.size():
		var clip = config.entries[i]
		require_ok(seen[i] == range(12), "every frame in order, no missing frame " + clip.id)
		if clip.loop:
			require_ok(sprites[i].is_playing() and not finished[i], "idle/relaxed keep looping " + clip.id)
		else:
			require_ok(finished[i] and sprites[i].frame == 11, "one-shot finishes on frame11 " + clip.id)
			require_ok(abs(timings[i] - 12.0/clip.fps) < 0.12, "original complete duration " + clip.id + " got " + str(timings[i]))
	var attack := sprites[2]
	attack.stop()
	attack.play()
	await create_timer(0.30).timeout
	require_ok(abs(attack.frame - 6) <= 1, "downstroke frame at0.30 seconds")
	await shot("impact")
	# Fast mode mirrors the native attack/cast waiting ratio, without changing frame order.
	attack.stop()
	attack.speed_scale = 2.0
	attack.play()
	await create_timer(0.15).timeout
	require_ok(abs(attack.frame-6) <= 1, "fast-mode impact at0.15 seconds")
	await create_timer(0.20).timeout
	require_ok(attack.frame == 11, "fast-mode attack completes")
	# An action can be restarted at frame zero; queued deletion during it is safe.
	attack.stop()
	attack.play()
	require_ok(attack.frame == 0, "same action restarts from first frame")
	for sprite in sprites: sprite.get_parent().queue_free()
	await process_frame
	print("GENERAL_CHARACTER_ANIMATION_PROBE " + JSON.stringify({"clips":7,"framesObserved":84,"timings":timings,"nativeSpritePlayback":true,"fullGameUi":false,"cleanup":true,"fastImpact":true}))
	quit(0)
