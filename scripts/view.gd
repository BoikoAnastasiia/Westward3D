extends Node3D
@onready var cam: Camera3D = $Camera3D
const START_YAW := 40.0
const START_SIZE := 16.0
var yaw := START_YAW
var pitch := 34.0
var dragging := false
func _ready() -> void:
	update_camera()
func update_camera() -> void:
	var y := deg_to_rad(yaw)
	var p := deg_to_rad(pitch)
	cam.position = Vector3(sin(y)*cos(p),sin(p),cos(y)*cos(p))*40.0
	cam.look_at(global_position,Vector3.UP)
func reset_view() -> void:
	position = Vector3.ZERO
	yaw = START_YAW
	cam.size = START_SIZE
	update_camera()
func zoom_by(factor: float) -> void:
	cam.size = clampf(cam.size*factor,7.0,23.0)
func _process(delta: float) -> void:
	var d := Input.get_vector("ui_left","ui_right","ui_up","ui_down")
	var turn := float(Input.is_physical_key_pressed(KEY_E))-float(Input.is_physical_key_pressed(KEY_Q))
	if turn != 0:
		yaw += 75.0*turn*delta
		update_camera()
	if d != Vector2.ZERO:
		var right := cam.global_basis.x
		var forward := -cam.global_basis.z
		forward.y = 0
		position += (right*d.x-forward.normalized()*d.y)*delta*cam.size*0.68
		position.x=clampf(position.x,-10,10)
		position.z=clampf(position.z,-10,10)
func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseButton:
		if event.button_index in [MOUSE_BUTTON_RIGHT,MOUSE_BUTTON_MIDDLE]:
			dragging = event.pressed
		elif event.pressed and event.button_index==MOUSE_BUTTON_WHEEL_UP:
			zoom_by(0.9)
		elif event.pressed and event.button_index==MOUSE_BUTTON_WHEEL_DOWN:
			zoom_by(1.1)
	elif event is InputEventMouseMotion and dragging:
		yaw -= event.relative.x*0.25
		pitch=clampf(pitch+event.relative.y*.16,24,70)
		update_camera()
	elif event is InputEventMagnifyGesture:
		zoom_by(1.0/event.factor)
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_SPACE: reset_view()
			KEY_EQUAL, KEY_PLUS, KEY_KP_ADD: zoom_by(0.9)
			KEY_MINUS, KEY_KP_SUBTRACT: zoom_by(1.1)
func _notification(what: int) -> void:
	if what==NOTIFICATION_WM_WINDOW_FOCUS_OUT:
		dragging=false
