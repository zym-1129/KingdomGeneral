# Focused native rendering fixture for the card scene's layer/alpha pattern.
# Full NCard routing, artwork scope and reuse are checked by the C# smoke test.
extends SceneTree

func _initialize():
    call_deferred("probe")

func probe():
    var config = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    root.size = Vector2i(270, 210)
    var highlight = ColorRect.new()
    highlight.color = Color(config.highlight)
    highlight.size = Vector2(270, 210)
    root.add_child(highlight)
    var group = CanvasGroup.new()
    root.add_child(group)
    var image = Image.new()
    image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://art.png"))
    var portrait = TextureRect.new()
    portrait.texture = ImageTexture.create_from_image(image)
    portrait.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
    portrait.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
    portrait.size = Vector2(250, 190)
    portrait.position = Vector2(10, 10)
    group.add_child(portrait)
    var backing_enabled = "--backdrop" in OS.get_cmdline_user_args()
    if backing_enabled:
        set_backdrop(portrait, config, true)
        set_backdrop(portrait, config, true)
        assert(portrait.get_child_count() == 1, "Repeated refresh must reuse the backing")
    await process_frame
    await process_frame
    await RenderingServer.frame_post_draw
    var rendered = root.get_texture().get_image()
    var mode = "after" if backing_enabled else "before"
    rendered.save_png(config.output + "/" + mode + ".png")
    var p = rendered.get_pixel(11, 11)
    var exterior = rendered.get_pixel(1, 1)
    var leaks = p.b > 0.7 and p.g > 0.7
    assert(exterior.b > 0.7 and exterior.g > 0.7, "Exterior playable highlight remains")
    if backing_enabled:
        set_backdrop(portrait, config, false)
        assert(not portrait.get_child(0).visible, "Reused non-art card hides its backing")
    print("PORTRAIT_PROBE ", mode, " pixel=", p, " cyan_leak=", leaks)
    quit(1 if leaks else 0)

func set_backdrop(portrait, config, visible):
    var backing = portrait.get_node_or_null(NodePath(config.backdrop_name))
    if visible and backing == null:
        backing = ColorRect.new()
        backing.name = config.backdrop_name
        backing.color = Color(config.backdrop)
        backing.mouse_filter = Control.MOUSE_FILTER_IGNORE
        backing.show_behind_parent = true
        portrait.add_child(backing)
        backing.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    if backing != null:
        backing.visible = visible
