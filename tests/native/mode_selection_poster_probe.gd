extends SceneTree

func _initialize():
    call_deferred("probe")

func probe():
    var cfg = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    var image = Image.new()
    if image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://poster.png")) != OK:
        push_error("Cannot decode approved poster")
        quit(1)
        return
    var texture = ImageTexture.create_from_image(image)
    var cases = []
    for mode in ["blitz", "dread"]:
        for extent in [Vector2i(1280, 720), Vector2i(1024, 768)]:
            root.size = extent
            var parent = Control.new()
            root.add_child(parent)
            parent.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
            # Load the actual installed screen's AnimatedBg properties without its lobby script.
            var container = load("res://" + mode + "-background.tscn").instantiate()
            parent.add_child(container)
            var before_transform = container.transform
            var previous = Control.new()
            container.add_child(previous)
            var poster = TextureRect.new()
            poster.texture = texture
            poster.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
            poster.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
            poster.mouse_filter = Control.MOUSE_FILTER_IGNORE
            container.remove_child(previous)
            previous.queue_free()
            container.add_child(poster)
            poster.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
            await process_frame
            await RenderingServer.frame_post_draw
            if container.transform != before_transform or poster.size != container.size or poster.mouse_filter != Control.MOUSE_FILTER_IGNORE:
                push_error("Poster changed native container or input/layout")
                quit(1)
                return
            var name = mode + "-" + str(extent.x) + "x" + str(extent.y)
            var shot = root.get_texture().get_image()
            shot.save_png(cfg.output + "/" + name + ".png")
            cases.append({"mode":mode,"viewport":[extent.x,extent.y],"parentTransformPreserved":true,"fillsContainer":true})
            parent.queue_free()
            await process_frame
    print("MODE_POSTER_PROBE ", JSON.stringify({"cases":cases,"approvedPngLoaded":true,"fullScreenUiTested":false}))
    quit()
