extends Node3D

@export var grid_material: StandardMaterial3D
@onready var models: Node3D = $Models
@onready var camera: Camera3D = $CameraRig/Camera3D
const GRID_MIN := -10
const GRID_SIZE := 20
const ACTOR_NAMES := ["Guide","Guard","Settler","Traveler"]
const RUS_NAMES := {"Guide":"Охранник, траппер","Guard":"Охранник, бывший солдат","Settler":"Переселенка","Traveler":"Переселенец"}
var actors: Array[Node3D] = []
var fixed_blocked: Array[Vector2i] = []
var paths := AStarGrid2D.new()
var selection: Node3D
var cursor_marker: MeshInstance3D
var selection_marker: MeshInstance3D
var grid: MeshInstance3D
var travel: Tween
var status: Label
var night := false
var hover_cell := Vector2i(99,99)

func _ready() -> void:
	var stream := models.find_child("Stream",true,false) as MeshInstance3D
	if stream:
		var water := ShaderMaterial.new()
		water.shader=preload("res://scripts/water.gdshader")
		stream.material_override=water
	for actor_name in ACTOR_NAMES:
		var actor := models.find_child(actor_name,true,false) as Node3D
		assert(actor!=null,"Missing actor "+actor_name)
		actors.append(actor)
	# Obstacles are registered in logical map cells independently of their models.
	# Each region approximates the space occupied by its 3D model.
	for name_and_radius in [["Wagon",2.5],["Horse_A",1.3],["Horse_B",1.3],["Camp",1.3]]:
		var body := models.find_child(name_and_radius[0],true,false) as Node3D
		assert(body!=null)
		for x in range(GRID_MIN,GRID_MIN+GRID_SIZE):
			for z in range(GRID_MIN,GRID_MIN+GRID_SIZE):
				var point := Vector2(x,z)
				if point.distance_to(Vector2(body.global_position.x,body.global_position.z)) < float(name_and_radius[1]):
					fixed_blocked.append(Vector2i(x,z))
	# Stream and edge features are unwalkable in this small demo.
	for z in range(-10,10):
		var source_y := -float(z)
		var center := 10.1+1.25*sin(source_y*.23)+.55*cos(source_y*.52)
		for x in range(-10,10):
			if absf(float(x)-center)<2.25:
				fixed_blocked.append(Vector2i(x,z))
	for x in range(-10,-7):
		for z in range(-10,-4):
			fixed_blocked.append(Vector2i(x,z))
	for cell in [Vector2i(6,8),Vector2i(7,9),Vector2i(-9,7),Vector2i(3,-10),Vector2i(4,-10),Vector2i(7,-6),Vector2i(-6,-7)]:
		fixed_blocked.append(cell)
	paths.region = Rect2i(GRID_MIN,GRID_MIN,GRID_SIZE,GRID_SIZE)
	paths.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_ONLY_IF_NO_OBSTACLES
	paths.update()
	grid = build_grid()
	add_child(grid)
	grid.visible = false
	selection_marker = make_marker(Color(0.95,0.74,0.30,1.0),0.50)
	add_child(selection_marker)
	cursor_marker = make_marker(Color(0.95,0.87,0.6,0.70),0.46)
	add_child(cursor_marker)
	cursor_marker.hide()
	create_ui()
	select_actor(actors[0])

func build_grid() -> MeshInstance3D:
	var mesh := ImmediateMesh.new()
	mesh.surface_begin(Mesh.PRIMITIVE_LINES,grid_material)
	for i in range(-10,11):
		mesh.surface_add_vertex(Vector3(float(i)-.5,.065,-10.5))
		mesh.surface_add_vertex(Vector3(float(i)-.5,.065,9.5))
		mesh.surface_add_vertex(Vector3(-10.5,.065,float(i)-.5))
		mesh.surface_add_vertex(Vector3(9.5,.065,float(i)-.5))
	mesh.surface_end()
	var mi := MeshInstance3D.new()
	mi.name="Grid"
	mi.mesh=mesh
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return mi

func make_marker(color: Color,radius: float) -> MeshInstance3D:
	var material := StandardMaterial3D.new()
	material.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
	material.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
	material.albedo_color=color
	var torus := TorusMesh.new()
	torus.inner_radius=radius-.035
	torus.outer_radius=radius
	torus.rings=32
	torus.ring_segments=6
	torus.material=material
	var mi:=MeshInstance3D.new()
	mi.mesh=torus
	mi.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return mi

func get_cell(p: Vector3) -> Vector2i:
	return Vector2i(roundi(p.x),roundi(p.z))

func world_at(cell: Vector2i) -> Vector3:
	return Vector3(cell.x,.05,cell.y)

func select_actor(actor: Node3D) -> void:
	if travel and travel.is_running():return
	selection=actor
	selection_marker.position = Vector3(actor.global_position.x,.079,actor.global_position.z)
	status.text = str(RUS_NAMES.get(actor.name,"Персонаж"))+"  ·  Выбери свободную клетку"

func update_solids() -> void:
	paths.fill_solid_region(paths.region,false)
	for c in fixed_blocked:
		if paths.region.has_point(c): paths.set_point_solid(c)
	for a in actors:
		var c:=get_cell(a.global_position)
		if a!=selection and paths.region.has_point(c):paths.set_point_solid(c)
	if selection:
		var c:=get_cell(selection.global_position)
		if paths.region.has_point(c):paths.set_point_solid(c,false)

func route_to(cell: Vector2i) -> Array[Vector2i]:
	update_solids()
	if not selection or not paths.region.has_point(cell) or paths.is_point_solid(cell):return []
	return paths.get_id_path(get_cell(selection.global_position),cell)

func walk_to(cell: Vector2i) -> void:
	if not selection or (travel and travel.is_running()):return
	var route:=route_to(cell)
	if route.size()<2:
		status.text="Выбери другую клетку"
		return
	var unit:=selection
	travel=create_tween()
	for i in range(1,route.size()):
		var end:=world_at(route[i])
		var start:=world_at(route[i-1])
		# Model faces local -X. Projected path direction determines body rotation.
		var dir:=end-start
		var angle:=atan2(dir.z,-dir.x)
		travel.tween_property(unit,"rotation:y",angle-yaw_normalize(unit.rotation.y,angle),.085)
		travel.tween_property(unit,"global_position",end,0.24*dir.length()).set_trans(Tween.TRANS_LINEAR)
	travel.finished.connect(func(): status.text=str(RUS_NAMES.get(unit.name))+"  ·  Готово")
func yaw_normalize(current: float, desired: float) -> float:
	var nearest := current+wrapf(desired-current,-PI,PI)
	return desired-nearest

func ground_hit(screen: Vector2) -> Variant:
	var origin:=camera.project_ray_origin(screen)
	var direction:=camera.project_ray_normal(screen)
	return Plane(Vector3.UP,0.05).intersects_ray(origin,direction)

func _process(_delta: float) -> void:
	if not is_instance_valid(selection):return
	selection_marker.position=Vector3(selection.global_position.x,.085,selection.global_position.z)
	var hit: Variant=ground_hit(get_viewport().get_mouse_position())
	if hit is Vector3:
		hover_cell=get_cell(hit)
		cursor_marker.visible=grid.visible and paths.region.has_point(hover_cell)
		if cursor_marker.visible:cursor_marker.position=world_at(hover_cell)+Vector3(0,.033,0)
	else:cursor_marker.hide()

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT:
		if travel and travel.is_running():return
		var candidate: Node3D
		var best:=999.0
		for actor in actors:
			var mid:=camera.unproject_position(actor.global_position+Vector3.UP*.95)
			var feet:=camera.unproject_position(actor.global_position)
			var distance: float=event.position.distance_to(mid)
			var radius:=maxf(17.0,mid.distance_to(feet)*.63)
			if distance<radius and distance<best:
				best=distance
				candidate=actor
		if candidate:
			select_actor(candidate)
			return
		var hit: Variant=ground_hit(event.position)
		if hit is Vector3:walk_to(get_cell(hit))
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_G: grid.visible=not grid.visible
			KEY_L:
				night=not night
				$Sun.light_energy=.24 if night else 1.18
				$Sun.light_color=Color(.62,.73,1) if night else Color(1,.86,.67)
				$WorldEnvironment.environment.ambient_light_energy=.39 if night else .68

func create_ui() -> void:
	var layer:=CanvasLayer.new()
	add_child(layer)
	var panel:=PanelContainer.new()
	panel.position=Vector2(22,22)
	panel.mouse_filter=Control.MOUSE_FILTER_IGNORE
	var style:=StyleBoxFlat.new()
	style.bg_color=Color(.08,.11,.08,.91)
	style.border_color=Color(.68,.53,.30,.8)
	style.set_border_width_all(1)
	style.set_corner_radius_all(7)
	style.content_margin_left=15
	style.content_margin_right=15
	style.content_margin_top=12
	style.content_margin_bottom=12
	panel.add_theme_stylebox_override("panel",style)
	layer.add_child(panel)
	var column:=VBoxContainer.new()
	column.mouse_filter=Control.MOUSE_FILTER_IGNORE
	panel.add_child(column)
	var heading:=Label.new()
	heading.text="Путь на Запад  /  тест 3D"
	heading.add_theme_font_size_override("font_size",22)
	heading.modulate=Color(.99,.88,.67)
	column.add_child(heading)
	status=Label.new()
	status.add_theme_font_size_override("font_size",17)
	column.add_child(status)
	var help:=Label.new()
	help.text="ЛКМ — выбрать / идти   ·   Q/E — поворот   ·   колесо — масштаб\nСтрелки — камера   ·   G — сетка   ·   L — свет   ·   Пробел — сброс"
	help.add_theme_font_size_override("font_size",13)
	help.modulate=Color(.86,.87,.79)
	column.add_child(help)
