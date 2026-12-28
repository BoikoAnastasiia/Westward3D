extends SceneTree
func _initialize():
	call_deferred("run")
func run():
	var scene = load("res://Battle.tscn").instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	for i in range(4):
		var unit = scene.actors[i]
		var point = scene.camera.unproject_position(unit.position+Vector3.UP)
		assert(scene.under_mouse(point)==i)
		assert(not scene.fixed_blocked.has(scene.get_cell(unit.position)))
	var alt := InputEventKey.new()
	alt.keycode = KEY_ALT
	alt.pressed = true
	Input.parse_input_event(alt)
	for frame in range(3):await process_frame
	for i in range(5):
		assert(scene.badges[i].visible and scene.under_mouse(scene.badges[i].position)==i)
	alt.pressed = false
	Input.parse_input_event(alt)
	for frame in range(3):await process_frame
	for badge in scene.badges:assert(not badge.visible)
	scene.choose(4)
	assert(scene.selection==scene.actors[0] and scene.status.text.contains("Шахтёр"))
	assert(scene.route_to(scene.get_cell(scene.actors[4].position)).is_empty())
	var key := InputEventKey.new()
	key.pressed = true
	key.physical_keycode = KEY_C
	var before = scene.hat(0)
	var foot = scene.legs[0][1].global_transform
	scene._unhandled_input(key)
	for frame in range(32):
		await process_frame
		assert(foot.is_equal_approx(scene.legs[0][1].global_transform))
	assert(scene.hat(0).y < before.y-.39)
	for i in [0,1]:
		scene.choose(i)
		for obstacle in [Vector2i(-4,-2),Vector2i(-5,-2),Vector2i(5,4),Vector2i(-2,-1),Vector2i(0,0),Vector2i(-3,-3),Vector2i(3,-3),Vector2i(3,0)]:
			assert(scene.route_to(obstacle).is_empty())
		for destination in [Vector2i(-4,-1),Vector2i(4,-2),Vector2i(-2,1)]:
			var path = scene.route_to(destination)
			assert(path.size()>1)
			for cell in path:assert(not scene.fixed_blocked.has(cell))
		var goal = [Vector2i(-3,-2),Vector2i(4,-2)][i]
		scene.preview(goal)
		assert(scene.trail.visible)
		scene.walk_to(goal)
		await scene.travel.finished
		for frame in range(32):await process_frame
		assert(scene.stances[i].amount==1.)
		assert(scene.get_cell(scene.selection.position)==goal)
	print("PASS Battle: selection, both flanks, ore cart, cover and movement")
	quit()
