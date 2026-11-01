extends SceneTree
func _initialize(): call_deferred("probe")
func probe():
    var cfg = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    root.size = Vector2i(480, 520)
    var bg = ColorRect.new()
    bg.color = Color("292933")
    bg.size = Vector2(480, 520)
    root.add_child(bg)
    var row = 0
    for key in ["Cooldown", "DualHero", "UnitedFront", "Curse"]:
        var image = Image.new()
        var error = image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://" + key + ".png"))
        if error != OK or image.get_format() != Image.FORMAT_RGBA8:
            push_error("Mechanism PNG decode/alpha failed")
            quit(1)
            return
        var texture = ImageTexture.create_from_image(image)
        var index = 0
        for edge in [32,64,128]:
            var node = TextureRect.new()
            node.texture = texture
            node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
            node.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
            node.position = Vector2(20 + index * 150, 8 + row * 130)
            node.size = Vector2(edge,edge)
            root.add_child(node)
            index += 1
        row += 1
    await process_frame
    await process_frame
    await RenderingServer.frame_post_draw
    var rendered = root.get_texture().get_image()
    rendered.save_png(cfg.output + "/preview.png")
    print("MECHANISM_POWER_ICONS_PROBE ",JSON.stringify({"textures":4,"sizes":[32,64,128],"rgba":true,"renders":12}))
    quit()
