extends SceneTree

func _init() -> void:
	call_deferred("run")

func run() -> void:
	var scene = load("res://Mesa.tscn").instantiate()
	root.add_child(scene)
	await process_frame
	var stride = preload("res://scripts/stride.gd")
	var route: Array[Vector2i] = [Vector2i(1,3),Vector2i(0,3),Vector2i(-1,3),Vector2i(-1,4),Vector2i(-2,4),Vector2i(-3,4)]
	for unit in scene.actors:
		for fps in [30,60,120]:
			unit.position=Vector3(1,0,3)
			unit.rotation.y=PI/2
			var motion = stride.new(unit,scene.limbs[unit],scene.leg_parts[unit],route)
			for i in range(ceili(motion.duration*fps)+1):
				var t := minf(float(i)/fps,motion.duration)
				var prev: Vector3 = unit.position
				var yaw: float = unit.rotation.y
				motion.pose(t)
				var speed: float = Vector2(unit.position.x-prev.x,unit.position.z-prev.z).length()*fps
				assert(speed < 1.71)
				if t>.36 and t<motion.duration-.36:
					assert(speed > 1.58)
				assert(absf(angle_difference(yaw,unit.rotation.y))*fps < 13.)
				for side in [1,3]:
					var sole: Vector3 = scene.leg_parts[unit][side].to_global(Vector3(0,-.123,.058))
					assert(sole.y > -.004 and sole.y < .13)
			assert(unit.position.distance_to(Vector3(-3,0,4))<.001)
			for joint in scene.limbs[unit]+scene.leg_parts[unit]:
				assert(joint.rotation.length()<.001)
	print("PASS: four characters at 30, 60 and 120 fps, U-turn, corners, sole height, rest pose")
	quit()
