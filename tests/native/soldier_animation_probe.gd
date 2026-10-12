extends SceneTree

var sprites: Array[AnimatedSprite2D] = []
var clips: Array[String] = []
var advances := 0
var finishes := 0
var output: String

func _initialize() -> void:
	call_deferred("run")

func require_ok(condition: bool, reason: String) -> void:
	if not condition:
		push_error(reason)
		quit(1)

func shot(name: String) -> void:
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(output + "/" + name + ".png")

func run() -> void:
	var config = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
	output = config.output
	var entries = config.entries
	var background := ColorRect.new()
	background.color = Color("2b2520")
	background.size = Vector2(1140, 720)
	root.add_child(background)
	for i in entries.size():
		var entry = entries[i]
		var owner_node := Node2D.new()
		root.add_child(owner_node)
		owner_node.position = Vector2(190 + (i % 3) * 380, 190 + int(i / 3) * 230)
		var frames := SpriteFrames.new()
		frames.remove_animation("default")
		var image := Image.new()
		require_ok(image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://" + entry.file)) == OK, "PNG decoder")
		var texture := ImageTexture.create_from_image(image)
		for clip_name in entry.animations:
			var clip = entry.animations[clip_name]
			frames.add_animation(clip_name)
			frames.set_animation_speed(clip_name, entry.fps)
			frames.set_animation_loop(clip_name, clip.loop)
			for index in clip.indices:
				var rect = entry.frames[index].rect
				var atlas := AtlasTexture.new()
				atlas.atlas = texture
				atlas.region = Rect2(rect[0], rect[1], rect[2], rect[3])
				frames.add_frame(clip_name, atlas)
		var sprite := AnimatedSprite2D.new()
		sprite.name = "Visuals"
		owner_node.add_child(sprite)
		sprite.owner = owner_node
		sprite.unique_name_in_owner = true
		require_ok(owner_node.get_node("%Visuals") == sprite, "Native unique owner lookup")
		sprite.sprite_frames = frames
		sprite.centered = false
		sprite.scale = Vector2.ONE * entry.displayScale
		sprite.position = Vector2(-entry.canvas[0] * entry.anchor[0], -entry.canvas[1] * (1.0 - entry.anchor[1])) * entry.displayScale
		sprite.frame_changed.connect(func(): advances += 1)
		sprite.animation_finished.connect(func():
			finishes += 1
			if frames.has_animation("idle") and sprite.animation != "death": sprite.play("idle")
		)
		var label := Label.new()
		label.text = entry.id
		label.position = Vector2(-100, 22)
		owner_node.add_child(label)
		sprites.append(sprite)
		var clip_name: String = "holystrike" if entry.id == "Paladin" else "effect" if entry.id == "HolyStrike" else "attack" if entry.animations.has("attack") else "attack1"
		clips.append(clip_name)
		sprite.play("idle" if frames.has_animation("idle") else "effect")
	await shot("idle")
	for i in sprites.size():
		sprites[i].stop()
		sprites[i].play(clips[i])
	await create_timer(0.22).timeout
	await shot("attack")
	await create_timer(0.33).timeout
	await shot("holystrike")
	await create_timer(0.8).timeout
	for i in sprites.size():
		if entries[i].id != "HolyStrike": require_ok(sprites[i].animation == "idle", "Attack returns to idle: " + entries[i].id)
	require_ok(advances > 120 and finishes >= 9, "All native frame sequences advance and finish")
	# Actual scene destruction midway through a clip must not wait on completion.
	for sprite in sprites:
		sprite.play(clips[sprites.find(sprite)])
		sprite.get_parent().queue_free()
	await process_frame
	print("SOLDIER_ANIMATION_PROBE " + JSON.stringify({"bodies": 8, "holyStrikeEffect": true, "advances": advances, "finishes": finishes, "nativePlayback": true, "fullGameUi": false}))
	quit(0)
