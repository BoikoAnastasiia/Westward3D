extends SceneTree

func _init() -> void:
	call_deferred("test_demo")
func test_demo() -> void:
	var scene := (load("res://Frontier.tscn") as PackedScene).instantiate()
	root.add_child(scene)
	await process_frame
	assert(scene.actors.size()==4)
	assert(scene.selection.name=="Guide")
	assert(scene.route_to(Vector2i(1,-1)).is_empty(),"Wagon cell must be blocked")
	assert(not scene.route_to(Vector2i(-5,4)).is_empty(),"Free cell must be reachable")
	scene.walk_to(Vector2i(-5,4))
	await create_timer(2.0).timeout
	assert(scene.get_cell(scene.selection.global_position)==Vector2i(-5,4),"Guide must reach free cell")
	var cam := scene.get_node("CameraRig")
	cam.yaw+=90
	cam.update_camera()
	cam.zoom_by(.8)
	assert(cam.cam.size<16)
	cam.reset_view()
	assert(is_equal_approx(cam.cam.size,16))
	scene.select_actor(scene.actors[1])
	assert(scene.selection.name=="Guard")
	print("PASS: 4 actors, blocked path, free path, completed move, switching selection, orbit and zoom")
	quit()
