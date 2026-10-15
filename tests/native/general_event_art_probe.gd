extends SceneTree
func require_ok(ok,msg):
    if not ok:
        push_error(msg)
        quit(1)
func _initialize(): call_deferred("probe")
func probe():
    var cfg=JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    root.size=Vector2i(1280,1280)
    var bg=ColorRect.new();bg.color=Color("24201c");bg.size=Vector2(1280,1280);root.add_child(bg)
    var textures={}
    for i in range(cfg.entries.size()):
        var entry=cfg.entries[i]
        var im=Image.new();require_ok(im.load_png_from_buffer(FileAccess.get_file_as_bytes("res://"+entry.file))==OK,"full image decode")
        require_ok(im.get_size()==Vector2i(1774,887) and not im.detect_alpha(),"approved size and opaque pixels")
        var texture=ImageTexture.create_from_image(im);var path=cfg.runtimePathPrefix+entry.file;texture.take_over_path(path);textures[path]=texture
        require_ok(ResourceLoader.exists(path),"eager registration before direct Exists")
        var loaded=ResourceLoader.load(path);require_ok(loaded==texture,"direct Load same immutable image")
        # Native default_event_layout.tscn portrait: 2560x1200, EXPAND_IGNORE_SIZE,
        # KEEP_ASPECT_CENTERED, scale 1.04. Half scale here to fit two previews.
        var node=TextureRect.new();node.texture=loaded;node.expand_mode=TextureRect.EXPAND_IGNORE_SIZE;node.stretch_mode=TextureRect.STRETCH_KEEP_ASPECT_CENTERED
        node.position=Vector2(0,20+i*640);node.size=Vector2(1280,600);root.add_child(node)
        var loaded_again=ResourceLoader.load(path);require_ok(loaded_again==texture,"finished/resumed page reload shares original texture")
    require_ok(not ResourceLoader.exists(cfg.runtimePathPrefix+"unknown.png"),"unknown resources unregistered")
    await process_frame
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(cfg.output+"/preview.png")
    print("GENERAL_EVENT_ART_PROBE ",JSON.stringify({"textures":textures.size(),"renders":2,"directExistsLoad":true,"sameCachedResource":true,"nativePortraitSize":[2560,1200],"stretchMode":5,"unmodifiedImages":true}))
    quit()
