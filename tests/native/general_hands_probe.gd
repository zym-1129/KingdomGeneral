extends SceneTree
func _initialize():
    call_deferred("run_probe")
func run_probe():
    var cfg=JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    var root=Node2D.new()
    get_root().add_child(root)
    var keys=["Point","Rock","Paper","Scissors","UnitedFront"]
    var sizes=[]
    for i in range(keys.size()):
        var raw=FileAccess.get_file_as_bytes("res://"+keys[i]+".png")
        var image=Image.new()
        var err=image.load_png_from_buffer(raw)
        if err!=OK: push_error("PNG decode failed"); quit(1); return
        var sprite=Sprite2D.new()
        sprite.texture=ImageTexture.create_from_image(image)
        sprite.position=Vector2(65+i*125,170)
        sprite.scale=Vector2(.22,.22) if i<4 else Vector2(.5,.5)
        root.add_child(sprite)
        sizes.append([image.get_width(),image.get_height()])
    await process_frame
    await process_frame
    get_root().get_texture().get_image().save_png(cfg.output+"/preview.png")
    print("GENERAL_HAND_PROBE "+JSON.stringify({"textures":5,"sizes":sizes,"nativeRoomTested":false}))
    quit()

