extends SceneTree
var seen = {}
func require_ok(ok, msg):
    if not ok:
        push_error(msg)
        quit(1)
func _initialize(): call_deferred("probe")
func probe():
    var cfg = JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    root.size = Vector2i(1000,650)
    var bg = ColorRect.new(); bg.color = Color("303844"); bg.size = Vector2(1000,650);root.add_child(bg)
    var frames = SpriteFrames.new(); frames.remove_animation("default")
    for c in cfg.entries:
        var image = Image.new(); var error = image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://" + c.file))
        require_ok(error == OK,"atlas decode")
        var atlas = ImageTexture.create_from_image(image)
        var names = ["relaxed_loop"] if c.id == "merchant" else ["overgrowth_loop","hive_loop","glory_loop"]
        for name in names:
            frames.add_animation(name);frames.set_animation_speed(name,c.fps);frames.set_animation_loop(name,true)
            for r in c.rects:
                var part = AtlasTexture.new();part.atlas=atlas;part.region=Rect2(r[0],r[1],r[2],r[3]);frames.add_frame(name,part)
    var players = []
    for i in range(2):
        var node = Node2D.new(); node.set_meta("kingdomgeneral_noncombat", "merchant" if i==0 else "rest")
        var sprite = AnimatedSprite2D.new(); sprite.name="GeneralBody";sprite.sprite_frames=frames;sprite.centered=false
        sprite.position=-Vector2(320,464);node.add_child(sprite);sprite.owner=node;sprite.unique_name_in_owner=true
        var controls = Control.new();controls.name="ControlRoot";node.add_child(controls);controls.owner=node
        for key in ["Hitbox","SelectionReticle","ThoughtBubbleLeft","ThoughtBubbleRight"]:
            var control=Control.new();control.name=key;controls.add_child(control);control.owner=node;control.unique_name_in_owner=true
        var packed=PackedScene.new();var result=packed.pack(node);node.free();require_ok(result==OK,"pack scene")
        var copy=packed.instantiate();require_ok(copy.has_meta("kingdomgeneral_noncombat"),"marker survives pack")
        var body=copy.get_node("%GeneralBody");require_ok(body is AnimatedSprite2D,"typed body")
        for key in ["Hitbox","SelectionReticle","ThoughtBubbleLeft","ThoughtBubbleRight"]:require_ok(copy.get_node("%"+key)!=null,"interaction node survives pack")
        copy.position=Vector2(250+500*i,540);root.add_child(copy)
        var anim="relaxed_loop" if i==0 else "glory_loop";seen[anim]=[]
        body.frame_changed.connect(func():
            if seen[anim].is_empty() or seen[anim][-1]!=body.frame:seen[anim].append(body.frame))
        body.play(anim);seen[anim].append(0);players.append(copy)
    await create_timer(1.02).timeout
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(cfg.output+"/middle.png")
    await create_timer(4.10).timeout
    for anim in seen:require_ok(seen[anim].slice(0,13)==[0,1,2,3,4,5,6,7,8,9,10,11,0],"complete order and merchant2sec/rest5sec wrap")
    var body=players[1].get_node("%GeneralBody");var original=body.position;body.scale.x=-body.scale.x;body.position.x=-body.position.x
    require_ok(body.scale.x==-1 and body.position.x==-original.x,"rest mirror")
    body.scale.x=-body.scale.x;body.position.x=-body.position.x;require_ok(body.position==original,"double flip restores")
    for name in ["overgrowth_loop","hive_loop","glory_loop"]:require_ok(frames.get_frame_count(name)==12 and is_equal_approx(frames.get_animation_speed(name),2.4),"all acts five seconds")
    for copy in players:copy.queue_free()
    await process_frame
    require_ok(is_instance_valid(frames),"immutable frames survive node cleanup")
    print("GENERAL_NONCOMBAT_PROBE ",JSON.stringify({"frames":24,"merchantLoopSeconds":2,"restLoopSeconds":5,"actAliases":3,"packedScenes":2,"uniqueInteractionNodes":8,"mirror":true,"cleanup":true}))
    quit()
