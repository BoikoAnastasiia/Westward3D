extends SceneTree

func _initialize():
	call_deferred("run")

func run():
	var scene = load("res://Mesa.tscn").instantiate()
	root.add_child(scene)
	scene.set_process(false)
	var f := InputEventKey.new()
	f.pressed = true
	f.physical_keycode = KEY_F
	for unit in scene.actors:
		scene.select_actor(unit)
		var foot = scene.leg_parts[unit][1].global_transform
		var rig = scene.idle[unit]
		var start = rig.head.global_position
		var moved := false
		for i in range(120):
			scene._process(1./30.)
			assert(scene.leg_parts[unit][1].global_transform == foot)
			if start.distance_to(rig.head.global_position)>.005:
				moved = true
		assert(moved)
		if scene.ENABLE_PUFF:
			scene._unhandled_input(f)
			var puff = scene.puff
			scene._unhandled_input(f)
			assert(scene.puff==puff and puff.actor==unit)
			for i in range(57):
				scene._process(1./30.)
				if i==18:
					assert(puff.get_child(0).visible)
			assert(scene.puff==null)
			await process_frame
			assert(not is_instance_valid(puff))
	scene.set_process(true)
	scene._unhandled_input(f)
	scene.walk_to(Vector2i(-4,4))
	assert(scene.puff==null)
	scene._unhandled_input(f)
	assert(scene.puff==null)
	await scene.travel.finished
	await process_frame
	assert(scene.get_cell(scene.selection.position)==Vector2i(-4,4))
	print("PASS idle: four characters, planted feet, F, cleanup and walk transition")
	quit()
