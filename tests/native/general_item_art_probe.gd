extends SceneTree
func require_ok(ok,msg):
    if not ok:
        push_error(msg)
        quit(1)
func _initialize(): call_deferred("probe")
func probe():
    var cfg=JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    root.size=Vector2i(1200,780)
    var bg=ColorRect.new();bg.color=Color("303844");bg.size=Vector2(1200,780);root.add_child(bg)
    var textures={}
    var prefix=cfg.runtimePathPrefix
    for entry in cfg.entries:
        var im=Image.new();require_ok(im.load_png_from_buffer(FileAccess.get_file_as_bytes("res://"+entry.file))==OK,"decode "+entry.file)
        require_ok(im.get_size()==Vector2i(entry.size[0],entry.size[1]) and im.get_format()==Image.FORMAT_RGBA8,"native dimensions/alpha")
        var texture=ImageTexture.create_from_image(im);texture.take_over_path(prefix+entry.file);textures[entry.file]=texture
    var groups=[]
    for e in cfg.entries:
        if not groups.has(e.id):groups.append(e.id)
    var rendered=0
    for i in range(groups.size()):
        var origin=Vector2(i%3*400,i/3*260)
        var label=Label.new();label.text=groups[i];label.position=origin+Vector2(18,12);root.add_child(label)
        for j in range(3):
            var variant=["small","outline","large"][j];var file=groups[i]+"-"+variant+".png";var path=prefix+file
            require_ok(ResourceLoader.exists(path),"direct Exists accepts eagerly registered inventory resource")
            var loaded=ResourceLoader.load(path)
            require_ok(loaded is Texture2D and loaded==textures[file],"direct Load returns same immutable texture")
            var node=TextureRect.new();node.texture=loaded;node.expand_mode=TextureRect.EXPAND_IGNORE_SIZE;node.stretch_mode=TextureRect.STRETCH_KEEP_ASPECT_CENTERED
            node.position=origin+Vector2(20+j*110,65);node.size=Vector2(42,42) if j<2 else Vector2(128,128);root.add_child(node);rendered+=1
    await process_frame
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(cfg.output+"/preview.png")
    print("GENERAL_ITEM_ART_PROBE ",JSON.stringify({"items":9,"textures":textures.size(),"renders":rendered,"directExistsLoad":true,"sameCachedResource":true,"smallDisplay":42,"largeDisplay":128}))
    quit()
