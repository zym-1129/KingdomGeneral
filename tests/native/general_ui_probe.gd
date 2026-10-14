extends SceneTree
var pinned = {}
func _initialize():
    call_deferred("probe")
func probe():
    var cfg = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    root.size = Vector2i(640, 360)
    var bg = ColorRect.new()
    bg.color = Color("302e38")
    bg.size = Vector2(640, 360)
    root.add_child(bg)
    var i = 0
    for key in ["Selection", "SelectionLocked", "Small", "SmallOutline", "Counter", "Inline", "Cost", "Blank"]:
        var image = Image.new()
        var error = image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://" + key + ".png"))
        if error != OK:
            push_error("PNG decode failed")
            quit(1)
            return
        var texture = ImageTexture.create_from_image(image)
        var virtual_path = "res://KingdomGeneral/ui/" + key + ".png"
        texture.take_over_path(virtual_path)
        pinned[key] = texture
        if ResourceLoader.load(virtual_path) != texture:
            push_error("virtual cache lookup failed")
            quit(1)
            return
        if i < 7:
            var node = TextureRect.new()
            node.texture = texture
            node.position = Vector2(15 + (i % 4) * 155, 15 + int(i / 4) * 200)
            node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
            node.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
            node.size = Vector2(132, 195) if i < 2 else Vector2(128, 128)
            if key == "Inline": node.size = Vector2(24, 24)
            if key == "Cost": node.size = Vector2(74, 74)
            root.add_child(node)
        i += 1
    var text = RichTextLabel.new()
    text.bbcode_enabled = true
    text.position = Vector2(190, 315)
    text.size = Vector2(440, 42)
    text.text = "Energy [img]res://KingdomGeneral/ui/Inline.png[/img] [color=green][img]res://KingdomGeneral/ui/Inline.png[/img][/color]"
    root.add_child(text)
    var label = Label.new()
    label.position = Vector2(55, 247)
    label.add_theme_font_size_override("font_size", 30)
    label.text = "3/3"
    root.add_child(label)
    for amount in ["0/3", "4/3", "3/3"]:
        label.text = amount
        await process_frame
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(cfg.output + "/preview.png")
    text.queue_free()
    await process_frame
    for key in pinned:
        if not is_instance_valid(pinned[key]) or ResourceLoader.load("res://KingdomGeneral/ui/" + key + ".png") != pinned[key]:
            push_error("pinned resource lost after node free")
            quit(1)
            return
    print("GENERAL_UI_PROBE ", JSON.stringify({"virtualResources": 8, "inlineRichText": true, "pinnedAfterNodeFree": true, "hudTextStates": 3}))
    quit()
