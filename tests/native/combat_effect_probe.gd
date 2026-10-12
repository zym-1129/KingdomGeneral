extends SceneTree
var changes := 0
var finished := 0
var removed := 0
var items: Array[Node2D] = []
var output: String

func _initialize() -> void:
	call_deferred("run")

func require_ok(condition: bool, reason: String) -> void:
	if not condition:
		push_error(reason)
		quit(1)

func run() -> void:
	var config = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
	output = config.output
	var background := ColorRect.new()
	background.size = Vector2(1500, 1750)
	background.color = Color("2b2520")
	root.add_child(background)
	for i in config.entries.size():
		var a = config.entries[i]
		var textures := {}
		for page in a.files:
			var im := Image.new()
			require_ok(im.load_png_from_buffer(FileAccess.get_file_as_bytes("res://" + page.file)) == OK, "PNG decoder")
			textures[page.file] = ImageTexture.create_from_image(im)
		var frames := SpriteFrames.new()
		frames.remove_animation("default")
		frames.add_animation("effect")
		frames.set_animation_speed("effect", a.fps)
		frames.set_animation_loop("effect", false)
		for f in a.frames:
			var atlas := AtlasTexture.new()
			atlas.atlas = textures[f.file]
			atlas.region = Rect2(f.rect[0], f.rect[1], f.rect[2], f.rect[3])
			frames.add_frame("effect", atlas, 10.0 if a.frames.size() == 1 else 1.0)
		var item := Node2D.new()
		root.add_child(item)
		item.position = Vector2((i % 5) * 300 + 150, (i / 5) * 250 + 130)
		var sprite := AnimatedSprite2D.new()
		item.add_child(sprite)
		sprite.sprite_frames = frames
		sprite.centered = false
		sprite.scale = Vector2.ONE * min(a.displayScale, 210.0 / max(a.canvas[0], a.canvas[1]))
		sprite.position = -Vector2(a.canvas[0], a.canvas[1]) * sprite.scale / 2
		sprite.frame_changed.connect(func(): changes += 1)
		sprite.animation_finished.connect(func(): finished += 1)
		var label := Label.new()
		label.text = a.id
		label.position = Vector2(-140, -115)
		item.add_child(label)
		item.tree_exited.connect(func(): removed += 1)
		items.append(item)
		sprite.play("effect")
		var duration: float = max(10.0 / a.fps, float(a.frames.size()) / a.fps)
		var tween := item.create_tween()
		tween.tween_interval(duration)
		tween.tween_property(item, "modulate:a", 0.0, 0.1)
		tween.tween_callback(item.queue_free)
	await create_timer(0.15).timeout
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(output + "/start.png")
	await create_timer(0.18).timeout
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(output + "/impact.png")
	await create_timer(2.2).timeout
	require_ok(changes > 500 and finished == config.entries.size() and removed == config.entries.size(), "Frames advance, finish and free")
	# Room disposal cancels a delayed, bound tween and frees its effect children.
	var room := Node2D.new()
	root.add_child(room)
	var delayed := Node2D.new()
	room.add_child(delayed)
	var tween := delayed.create_tween()
	var fired := [false]
	tween.tween_interval(0.5)
	tween.tween_callback(func(): fired[0] = true)
	room.queue_free()
	await create_timer(0.6).timeout
	require_ok(not fired[0] and not is_instance_valid(delayed), "Room exit cancels delayed tween")
	print("COMBAT_EFFECT_PROBE " + JSON.stringify({"effects": config.entries.size(), "changes": changes, "finished": finished, "cleaned": removed, "roomExitCancelsDelay": true}))
	quit()
