extends SceneTree
var pinned = []
func _initialize(): call_deferred("probe")
func probe():
    var cfg=JSON.parse_string(FileAccess.get_file_as_string("res://config.json"))
    var path="res://KingdomGeneral/noncombat/rest.tscn"
    # Same Exists -> Load<PackedScene> gate as the installed world-scene resolver.
    if cfg.prepare:
        var root_node=Node2D.new();root_node.set_meta("kingdomgeneral_noncombat","rest")
        var body=AnimatedSprite2D.new();body.name="GeneralBody";root_node.add_child(body);body.owner=root_node;body.unique_name_in_owner=true
        var scene=PackedScene.new();var error=scene.pack(root_node);root_node.free()
        if error!=OK:push_error("pack failed");quit(2);return
        scene.take_over_path(path);pinned.append(scene)
    var exists=ResourceLoader.exists(path)
    var loaded=ResourceLoader.load(path) if exists else null
    var accepted=loaded is PackedScene
    var general=false
    if accepted:
        var node=loaded.instantiate();general=node.has_meta("kingdomgeneral_noncombat") and node.get_node_or_null("%GeneralBody") is AnimatedSprite2D;node.free()
    print("REST_SITE_RESOLUTION ",JSON.stringify({"startupPrepared":cfg.prepare,"exists":exists,"acceptedPackedScene":accepted,"generalBody":general,"fallbackToIronclad":not general}))
    quit(0 if general else 1)
