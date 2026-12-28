extends "res://scripts/demo.gd"

var elapsed := 0.0
var limbs := {}
var flames := MultiMesh.new()
var necks: Array[Node3D] = []
var firelight := OmniLight3D.new()

func _ready() -> void:
	super()
	fixed_blocked.clear()
	for x in range(-10,10):
		for z in range(-10,10):
			var cell := Vector2i(x,z)
			if abs(x)>5 or abs(z)>5 or (z<=-1 and z>=-3 and x>=-4 and x<=3):
				fixed_blocked.append(cell)
	fixed_blocked.append_array([Vector2i(0,1),Vector2i(2,2),Vector2i(3,2),Vector2i(4,1),Vector2i(-5,-4),Vector2i(5,-4)])
	var paint := ShaderMaterial.new()
	paint.shader = preload("res://scripts/ochre.gdshader")
	paint.set_shader_parameter("strokes",preload("res://art/brush.png"))
	for mesh in models.find_children("*","MeshInstance3D",true,false):
		mesh.material_override = paint
		mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_DOUBLE_SIDED
	for actor in actors:
		limbs[actor] = []
		for part in ["LegL","LegR","ArmL","ArmR"]:
			limbs[actor].append(actor.find_child(str(actor.name)+part,true,false))
	for i in range(2):
		necks.append(models.find_child("Neck"+str(i),true,false))
	actors[0].rotation.y = 0.43
	actors[1].rotation.y = -1.25
	actors[2].rotation.y = 0.92
	actors[3].rotation.y = -1.97
	var camp := models.find_child("Camp",true,false)
	camp.add_child(firelight)
	firelight.position.y = .46
	firelight.omni_range = 4.4
	firelight.light_color = Color("ff8734")
	# One instanced draw for the same nine flames and six sparks.
	var cone := CylinderMesh.new()
	cone.radial_segments = 6
	cone.rings = 1
	cone.top_radius = .001
	cone.bottom_radius = .088
	cone.height = 1
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.vertex_color_use_as_albedo = true
	m.vertex_color_is_srgb = true
	cone.material = m
	flames.transform_format = MultiMesh.TRANSFORM_3D
	flames.use_colors = true
	flames.mesh = cone
	flames.instance_count = 15
	for i in range(flames.instance_count):
		flames.set_instance_color(i,Color(["ff631e","ffc236","fff298"][i%3]))
	var fire := MultiMeshInstance3D.new()
	fire.multimesh = flames
	fire.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	camp.add_child(fire)
	var panel := status.get_parent().get_parent() as PanelContainer
	panel.scale = Vector2(.88,.88)
	(status.get_parent().get_child(0) as Label).text = "Путь на Запад   /   Красный каньон"
	status.get_parent().get_child(2).text = "ЛКМ  выбрать и идти    ·    Q/E  поворот    ·    +/−  масштаб\nG  сетка    ·    L  свет    ·    Пробел  сброс камеры    ·    H  интерфейс"

func _unhandled_input(event: InputEvent) -> void:
	super(event)
	if event is InputEventKey and event.pressed and not event.echo:
		if event.physical_keycode == KEY_H:
			var panel := status.get_parent().get_parent() as PanelContainer
			panel.visible = not panel.visible
			selection_marker.visible = panel.visible
		if event.physical_keycode == KEY_L:
			$Sun.light_energy = .30 if night else .45
			$Sun.light_color = Color("91a6e0") if night else Color("fff9ef")
			$WorldEnvironment.environment.ambient_light_energy = .31 if night else .54

# Canyon people face local +Z, while the original demonstration faced -X.
func yaw_normalize(current: float, desired: float) -> float:
	return desired - (current + wrapf(desired - PI/2 - current,-PI,PI))

func _process(delta: float) -> void:
	super(delta)
	elapsed += delta
	animate_people()
	animate_horses()
	firelight.light_energy = (2.1 if night else .27) + .11*sin(13*elapsed)
	for i in range(flames.instance_count):
		var phase := elapsed*8+i*12.23
		var h := .28+.106*sin(phase)+.055*cos(phase*1.7)
		var spark := fmod(elapsed*.64+i*.18,1.)
		var radius := 1.0 if i<9 else .012/.088
		var basis_f := Basis(Vector3.BACK,.28*sin(phase))*Basis.from_scale(Vector3(radius,h if i<9 else .036,radius))
		var pos := Vector3(.186*cos(i*2.39),.148+h*.5 if i<9 else .28+spark,.19*sin(i*2.39))
		flames.set_instance_transform(i,Transform3D(basis_f,pos))

func animate_people() -> void:
	for actor in actors:
		var moving: bool = actor == selection and travel and travel.is_running()
		var step := sin(elapsed*12)*.48 if moving else 0.
		for i in range(4):
			limbs[actor][i].rotation.x = step if i in [0,3] else -step
			if (actor == actors[0] and i == 3) or (actor == actors[2] and i >= 2):
				limbs[actor][i].rotation.x *= .13
		actor.position.y = abs(step)*.076

func animate_horses() -> void:
	for i in range(necks.size()):
		necks[i].rotation.z = .04*sin(elapsed*1.66+i)+.18*pow(maxf(0,sin(elapsed*.67+3*i)),6)
