extends SceneTree

var sprites: Array[AnimatedSprite2D] = []
var entries: Array = []
var output: String
var advances := 0
var finishes := 0
var played := 0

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
	entries = config.entries
	var music := AudioStreamOggVorbis.load_from_buffer(FileAccess.get_file_as_bytes("res://overseer.ogg"))
	require_ok(music != null and music.get_length() > 96 and music.get_length() < 97, "Original 96-second music decodes")
	music.loop = true
	music.loop_offset = 0
	var audio := AudioStreamPlayer.new()
	audio.stream = music
	audio.volume_db = linear_to_db(0.4)
	root.add_child(audio)
	audio.play()
	await create_timer(0.15).timeout
	require_ok(audio.playing and audio.get_playback_position() > 0, "Music player advances")
	audio.seek(music.get_length() - 0.1)
	await create_timer(0.4).timeout
	require_ok(audio.playing and audio.get_playback_position() < 1, "Original BGM loops")
	audio.stop()
	require_ok(not audio.playing, "Stopping BGM releases playback")
	audio.queue_free()
	var background := ColorRect.new()
	background.color = Color("2b2520")
	background.size = Vector2(1140, 720)
	root.add_child(background)
	for i in entries.size():
		var entry = entries[i]
		var owner_node := Node2D.new()
		root.add_child(owner_node)
		var slot := Vector2(1400, 720) if entry.id == "Overseer" else (Vector2(1040, 760) if entry.id == "Acolyte" else Vector2(1770, 760))
		owner_node.position = slot - Vector2(830, 150)
		var textures := {}
		for file in entry.files:
			var image := Image.new()
			require_ok(image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://" + file.file)) == OK, "PNG decoder")
			textures[file.file] = ImageTexture.create_from_image(image)
		var frames := SpriteFrames.new()
		frames.remove_animation("default")
		for clip_name in entry.animations:
			var clip = entry.animations[clip_name]
			frames.add_animation(clip_name)
			frames.set_animation_speed(clip_name, entry.fps)
			frames.set_animation_loop(clip_name, clip.loop)
			for index in clip.indices:
				var frame = entry.frames[index]
				var r = frame.rect
				var atlas := AtlasTexture.new()
				atlas.atlas = textures[frame.file]
				atlas.region = Rect2(r[0], r[1], r[2], r[3])
				frames.add_frame(clip_name, atlas)
		var sprite := AnimatedSprite2D.new()
		sprite.name = "Visuals"
		owner_node.add_child(sprite)
		sprite.owner = owner_node
		sprite.unique_name_in_owner = true
		require_ok(owner_node.get_node("%Visuals") == sprite, "Native unique owner lookup")
		sprite.sprite_frames = frames
		sprite.centered = false
		sprite.flip_h = entry.id != "Overseer"
		sprite.scale = Vector2.ONE * entry.displayScale
		sprite.position = -Vector2(entry.origin[0], entry.origin[1]) * entry.displayScale
		sprite.frame_changed.connect(func(): advances += 1)
		sprite.animation_finished.connect(func():
			finishes += 1
			if sprite.animation != "death" and sprite.animation != "sacrifice": sprite.play("idle")
		)
		var label := Label.new()
		label.text = entry.id
		label.position = Vector2(-80, 20)
		owner_node.add_child(label)
		sprites.append(sprite)
		sprite.play("idle")
	await create_timer(0.1).timeout
	await shot("idle")
	# Play every non-idle source clip, including sacrifice, emergence, both
	# tentacle swings and full boss death. No gameplay script runs in this probe.
	for clip in ["attack", "attack2", "slam", "summon", "raise", "sacrifice", "death"]:
		var duration := 0.0
		var expected_finishes := finishes
		for i in sprites.size():
			if entries[i].animations.has(clip):
				sprites[i].stop()
				sprites[i].play(clip)
				duration = max(duration, entries[i].animations[clip].indices.size() / float(entries[i].fps))
				played += 1
				expected_finishes += 1
		if duration > 0:
			await create_timer(min(0.4, duration / 2)).timeout
			await shot(clip)
			await create_timer(duration + 0.1).timeout
			require_ok(finishes >= expected_finishes, "Original clips finish: " + clip)
			for i in sprites.size():
				if entries[i].animations.has(clip):
					if clip != "death" and clip != "sacrifice": require_ok(sprites[i].animation == "idle", "Returns to idle: " + entries[i].id + clip)
					else: require_ok(sprites[i].frame == entries[i].animations[clip].indices.size() - 1, "Death/sacrifice holds last frame")
	require_ok(advances > 600 and played == 11, "All eleven non-idle clips advance")
	for sprite in sprites:
		sprite.play("attack")
		sprite.get_parent().queue_free()
	await process_frame
	print("EVENT_MONSTER_ANIMATION_PROBE " + JSON.stringify({"bodies": 3, "nonIdleClips": played, "advances": advances, "finishes": finishes, "nativePlayback": true, "musicDecodesLoopsStops": true, "musicSeconds": music.get_length(), "fullGameUi": false}))
	quit(0)
