extends SceneTree

func _init() -> void:
	call_deferred("run")

func run() -> void:
	var scene = load("res://Canyon.tscn").instantiate()
	root.add_child(scene)
	await process_frame
	assert(scene.actors.size()==4 and scene.necks.size()==2)
	for actor in scene.actors:
		assert(scene.limbs[actor].size()==4 and not scene.limbs[actor].has(null))
	for cell in [Vector2i(1,-2), Vector2i(-3,-2), Vector2i(0,1), Vector2i(3,2)]:
		assert(scene.route_to(cell).is_empty())
	var goal := Vector2i(1,-4)
	var path = scene.route_to(goal)
	assert(path.size()>8)
	for cell in path:
		assert(not scene.fixed_blocked.has(cell))
	scene.walk_to(goal)
	await scene.travel.finished
	assert(scene.get_cell(scene.selection.position)==goal)
	var rig = scene.get_node("CameraRig")
	rig.yaw=90
	rig.zoom_by(.6)
	rig.reset_view()
	assert(is_equal_approx(rig.cam.size,10.8))
	print("PASS Canyon: actors, horses, obstacles, movement around wagon, camera reset")
	quit()
