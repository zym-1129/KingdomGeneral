extends SceneTree

func _initialize() -> void:
	call_deferred("run")

# Same Node2D operation as installed SurroundedPower.FlipScale. The Python
# runner checks the installed method before starting this isolated engine pack.
func face(body: Node2D, left: bool) -> void:
	if (left and body.scale.x > 0) or (not left and body.scale.x < 0):
		body.scale *= Vector2(-1, 1)

func run() -> void:
	var config = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
	var failures: Array = []
	var checks := 0
	var bg := ColorRect.new()
	bg.color = Color("343b41")
	bg.size = Vector2(1920, 1080)
	root.add_child(bg)
	var bodies: Array = []
	for i in config.entries.size():
		var item = config.entries[i]
		var image := Image.new()
		if image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://" + item.file)) != OK:
			quit(2)
			return
		var texture := AtlasTexture.new()
		texture.atlas = ImageTexture.create_from_image(image)
		texture.region = Rect2(item.rect[0], item.rect[1], item.rect[2], item.rect[3])
		var frames := SpriteFrames.new()
		frames.add_animation("idle")
		frames.add_frame("idle", texture)
		var holder := Node2D.new()
		holder.position = Vector2(450 + (i % 3) * 580, 340 + (i / 3) * 330)
		root.add_child(holder)
		var body := AnimatedSprite2D.new()
		body.name = "Visuals"
		body.sprite_frames = frames
		body.animation = "idle"
		body.centered = false
		var pivot := Vector2(item.pivot[0], item.pivot[1])
		body.scale = Vector2.ONE * item.scale
		if item.drawOffsetAnchor:
			body.offset = -pivot
		else:
			body.position = -pivot * item.scale
		holder.add_child(body)
		body.owner = holder
		body.unique_name_in_owner = true
		var label := Label.new()
		label.text = item.id
		label.position = Vector2(-50, 15)
		holder.add_child(label)
		bodies.append(body)
		# These are draw-space ground anchors, transformed by real Godot nodes.
		# The holder represents the original creature/formation slot and cannot move.
		var slot = holder.position
		for parent_scale in [Vector2.ONE, Vector2(0.76, 0.76), Vector2(1.2, 0.8)]:
			holder.scale = parent_scale
			for left in [false, true, false, true, true, false]:
				face(body, left)
				var feet = body.to_global(pivot + body.offset)
				checks += 1
				if feet.distance_to(holder.global_position) > 0.01 or holder.position != slot:
					failures.append({"unit": item.id, "left": left,
						"drift": [feet.x - holder.global_position.x, feet.y - holder.global_position.y]})
			holder.scale = Vector2.ONE
		face(body, true)
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(config.output + "/facing-left.png")
	for body in bodies:
		face(body, false)
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(config.output + "/facing-right.png")
	print("GENERAL_FACING_PROBE " + JSON.stringify({"checks": checks, "failures": failures}))
	quit(0 if failures.is_empty() else 1)
