extends SceneTree

func _init() -> void:
	call_deferred("run")

func run() -> void:
	var scene = load("res://Mesa.tscn").instantiate()
	root.add_child(scene)
	await process_frame
	assert(scene.actors.size()==4 and scene.necks.size()==2)
	assert(scene.teams.size()==2)
	for horse in scene.teams:
		horse.pose(0.)
		var initial = horse.bit(1.)
		var previous = initial
		var excursion := 0.
		for frame in range(1,481):
			horse.pose(frame/60.)
			var current = horse.bit(1.)
			assert(current.is_finite() and previous.distance_to(current)<.025)
			excursion = maxf(excursion,initial.distance_to(current))
			previous = current
		assert(excursion>.1)
	scene.animate_horses()
	for actor in scene.actors:
		assert(scene.limbs[actor].size()==4 and not scene.limbs[actor].has(null))
	for cell in [Vector2i(1,-2), Vector2i(-3,-2), Vector2i(0,1), Vector2i(3,2)]:
		assert(scene.route_to(cell).is_empty())
	await physics_frame
	await physics_frame
	for actor in scene.actors:
		var screen = scene.camera.unproject_position(actor.global_position+Vector3.UP*1.14)
		assert(scene.pick_target(screen)==actor)
	for key in ["Wagon","Crate","Roll","Water","Camp","Horse_A","Horse_B"]:
		var part = scene.models.find_child(key,true,false)
		var bounds = part.get_aabb()
		var hit := false
		for i in range(1,10):
			var screen = scene.camera.unproject_position(part.to_global(bounds.position+bounds.size*Vector3(.5,i*.1,.5)))
			if scene.pick_target(screen)==part:
				var click := InputEventMouseButton.new()
				click.pressed=true
				click.button_index=MOUSE_BUTTON_LEFT
				click.position=screen
				scene._unhandled_input(click)
				assert(scene.status.text.begins_with(scene.title(part)))
				hit=true
				break
		assert(hit,key)
	scene.preview(Vector2i(-4,3))
	assert(scene.trail.get_child_count()>0)
	var key := InputEventKey.new()
	key.pressed = true
	key.physical_keycode = KEY_B
	var energy: float = scene.get_node("Sun").light_energy
	scene._unhandled_input(key)
	assert(not scene.shaded and scene.get_node("Sun").light_energy != energy)
	scene._unhandled_input(key)
	assert(scene.shaded and is_equal_approx(scene.get_node("Sun").light_energy,energy))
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
	var boots: PackedVector3Array = scene.surfaces[0].get_shader_parameter("boots")
	assert(boots.size()==8 and boots[0].distance_to(scene.selection.position)<.4)
	print("PASS Mesa: shadows, picking, inspection and preview, actors, horses, obstacles, movement around wagon, camera reset")
	quit()
