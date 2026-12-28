extends "res://scripts/canyon_view.gd"

func reset_view() -> void:
	position = Vector3(0,.76,0)
	yaw = 21
	pitch = 41
	cam.size = 12.85
	update_camera()
