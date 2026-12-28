extends "res://scripts/view.gd"

func reset_view() -> void:
	position = Vector3.ZERO
	yaw = -25
	pitch = 38
	cam.size = 10.8
	update_camera()

func _ready() -> void:
	reset_view()

func zoom_by(factor: float) -> void:
	cam.size = clampf(cam.size * factor, 4.2, 14)

func _process(delta: float) -> void:
	super(delta)
	position.x = clampf(position.x, -4, 4)
	position.z = clampf(position.z, -4, 4)
