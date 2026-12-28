extends "res://scripts/demo.gd"

const NAMES := ["Guide","Guard","Bandit","Raider","Miner"]
const ROLES := ["Охранник, траппер","Охранник, бывший солдат","Стрелок у шахты","Стрелок у башни","Шахтёр"]
const Stride = preload("res://scripts/stride.gd")
const SAND := Color("ffe6a1")
const FRIEND := Color("7cdcd8")
const FOE := Color("ff7856")
const Badge = preload("res://scripts/affiliation_badge.gd")
const TEAM := [Badge.Team.PARTY,Badge.Team.PARTY,Badge.Team.HOSTILE,Badge.Team.HOSTILE,Badge.Team.CIVILIAN]
const COLORS := [FRIEND,FOE,Color("fff2d6")]
const LABELS := ["Ваш отряд","Противник","Мирный житель"]
var last_focus := -2
var show_all := false
var idle := []
var limbs := []
var legs := []
var paints := []
var markers := []
var stances := []
var badges := []
# Solid cover in map coordinates, with positive Z toward the near edge.
const COVER := [
	Vector2i(-4,-2),Vector2i(-5,-2),Vector2i(0,-3),Vector2i(1,-3),Vector2i(2,-3),Vector2i(4,-3),
	Vector2i(3,0),Vector2i(0,3),Vector2i(-2,-1),Vector2i(-2,0),
	Vector2i(-4,2),Vector2i(-3,2),Vector2i(2,-2),Vector2i(3,-2),
	Vector2i(-1,0),Vector2i(0,0),Vector2i(1,0),Vector2i(0,-1),Vector2i(4,1),Vector2i(5,1),
	Vector2i(-5,1),Vector2i(-5,0),Vector2i(1,3),Vector2i(2,3),Vector2i(3,3)
]
var hud := CanvasLayer.new()
var trail := MeshInstance3D.new()
var elapsed := 0.
var previous := Vector2i(99,99)
var awake := 0
var eye := Vector3.ZERO
var dirty := true

func _ready() -> void:
	get_window().title = "Путь на Запад — Серебряная жила"
	camera.near = 21.
	camera.far = 59.
	$Sun.rotation_degrees = Vector3(-46,-63,0)
	$Sun.shadow_blur = 4.2
	$Sun.shadow_bias = .095
	$Sun.shadow_normal_bias = 1.3
	$Sun.light_energy = .431
	$Sun.light_color = Color("ffedd8")
	$WorldEnvironment.environment.ambient_light_color = Color("e2d5cf")
	$WorldEnvironment.environment.ambient_light_energy = .466
	for kind in [0,1,2,3,4,2]:
		var mat := ShaderMaterial.new()
		mat.shader = preload("res://scripts/mesa.gdshader")
		mat.set_shader_parameter("kind",kind)
		mat.set_shader_parameter("sand",preload("res://art/sand.png"))
		mat.set_shader_parameter("grain_map",preload("res://art/grain.png"))
		mat.set_shader_parameter("strokes",preload("res://art/brush.png"))
		mat.set_shader_parameter("contact",preload("res://art/battle_contact.png"))
		mat.set_shader_parameter("textiles",preload("res://art/textiles.png"))
		paints.append(mat)
	paints[5].set_shader_parameter("grass",true)
	$Basin.material_override = paints[0]
	$Basin.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for part in models.find_children("*","MeshInstance3D",true,false):
		var kind: int = {"Canyon":1,"Bluffs":1,"Scrub":2,"Mine":3,"Grass":5}.get(str(part.name),4)
		part.material_override = paints[kind]
		part.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF if kind in [2,5] else GeometryInstance3D.SHADOW_CASTING_SETTING_DOUBLE_SIDED
		if kind==5: part.extra_cull_margin = .1
	for i in range(NAMES.size()):
		var unit := models.get_node(NAMES[i]) as Node3D
		actors.append(unit)
		unit.rotation.y = [2.41,-2.61,.39,-.66,-.83][i]
		idle.append(preload("res://scripts/camp_idle.gd").new(unit,i))
		limbs.append(parts(unit,["LegL","LegR","ArmL","ArmR"]))
		legs.append(parts(unit,["KneeL","BootL","KneeR","BootR"]))
		var ring := make_marker(COLORS[TEAM[i]],.47)
		add_child(ring)
		markers.append(ring)
		var stance := preload("res://scripts/cover_pose.gd").new(limbs[i],legs[i])
		stances.append(stance)
		stance.wanted = i==3
		stance.amount = float(stance.wanted)
		var badge := Badge.new(TEAM[i])
		hud.add_child(badge)
		badges.append(badge)
	paths.region = Rect2i(-5,-4,11,9)
	paths.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_ONLY_IF_NO_OBSTACLES
	paths.update()
	fixed_blocked.assign(COVER)
	for row in [[-4,-5,-4,-3,-2,-1,0,1,3,4,5],[-3,-5,-4,5],[-1,-5],[1,0,1],[2,5],[3,5],[4,-2,-1,5]]:
		for j in range(1,row.size()):
			fixed_blocked.append(Vector2i(row[j],row[0]))
	grid = tactical_grid()
	add_child(grid)
	grid.hide()
	trail.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(trail)
	cursor_marker = make_marker(SAND,.29)
	add_child(cursor_marker)
	cursor_marker.hide()
	var sign := Label3D.new()
	sign.text = "S I L V E R   C R E E K"
	sign.font_size = 60
	sign.pixel_size = .0026
	sign.outline_size = 0
	sign.modulate = Color("f6ce8c")
	sign.position = Vector3(-2,2.56,-4.47)
	add_child(sign)
	setup_hud()
	choose(0)

func parts(unit: Node3D, names: Array) -> Array:
	var result := []
	for suffix in names:
		result.append(unit.find_child(str(unit.name)+suffix,true,false))
	return result

func setup_hud() -> void:
	var wash := ColorRect.new()
	wash.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var layer := CanvasLayer.new()
	layer.layer = 0
	add_child(layer)
	layer.add_child(wash)
	wash.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var effect := ShaderMaterial.new()
	effect.shader = preload("res://scripts/edges.gdshader")
	wash.material = effect
	add_child(hud)
	var top := plaque(20,18)
	var title := Label.new()
	title.text = "Серебряная жила"
	title.add_theme_font_size_override("font_size",22)
	title.modulate = SAND
	top.add_child(title)
	status = Label.new()
	status.add_theme_font_size_override("font_size",15)
	top.add_child(status)
	var bottom := plaque(20,0)
	var panel := bottom.get_parent() as PanelContainer
	panel.anchor_top = 1.
	panel.anchor_bottom = 1.
	panel.offset_top = -61
	panel.offset_bottom = -18
	var hint := Label.new()
	hint.text = "ЛКМ   Выбрать / идти      ⌥ Alt   Кто есть кто      C   Присесть / встать      Q E   Поворот      G   Сетка      H   Интерфейс      Пробел   Обзор"
	hint.add_theme_font_size_override("font_size",14)
	hint.modulate = Color("ffedd4")
	bottom.add_child(hint)

func plaque(x: int,y: int) -> VBoxContainer:
	var panel := PanelContainer.new()
	panel.position = Vector2(x,y)
	var style := StyleBoxFlat.new()
	style.bg_color = Color("2c1e1cf0")
	style.border_color = Color("edbd73")
	style.border_width_left = 3
	style.set_corner_radius_all(5)
	style.content_margin_top = 9
	style.content_margin_bottom = 9
	style.content_margin_left = 16
	style.content_margin_right = 16
	panel.add_theme_stylebox_override("panel",style)
	hud.add_child(panel)
	var column := VBoxContainer.new()
	panel.add_child(column)
	return column

func choose(i: int) -> void:
	if TEAM[i]==Badge.Team.PARTY:
		selection = actors[i]
		previous = Vector2i(99,99)
	last_focus = -2
	update_affiliations(show_all,i)

func update_affiliations(reveal: bool, focus: int) -> void:
	if last_focus==focus and show_all==reveal:return
	last_focus = focus
	show_all = reveal
	var info := focus if focus>=0 else actors.find(selection)
	status.text = LABELS[TEAM[info]]+"   /   "+ROLES[info]
	status.modulate = COLORS[TEAM[info]]
	for i in range(actors.size()):
		var selected := actors[i]==selection
		var tint: Color = COLORS[TEAM[i]]
		tint.a = 1. if reveal or focus==i else .48
		markers[i].scale = Vector3.ONE*(1.21 if selected else 1.)
		markers[i].mesh.material.albedo_color = SAND if selected else tint
		badges[i].visible = reveal

func hat(i: int) -> Vector3:
	return idle[i].head.to_global(Vector3(0,1.93,0))

func under_mouse(pos: Vector2) -> int:
	if hud.visible:
		for j in range(badges.size()):
			if badges[j].visible and pos.distance_to(badges[j].position)<15.:return j
	for i in range(NAMES.size()):
		var base := camera.unproject_position(actors[i].position)
		var top := camera.unproject_position(hat(i))
		if pos.distance_to(Geometry2D.get_closest_point_to_segment(pos,base,top)) < .32*get_viewport().get_visible_rect().size.y/camera.size:
			return i
	return -1

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_C:
				if not (travel and travel.is_running()):
					var i := actors.find(selection)
					choose(i)
					stances[i].wanted = not stances[i].wanted
					awake = Time.get_ticks_msec()+650
			KEY_G: grid.visible = not grid.visible
			KEY_H:
				hud.visible = not hud.visible
				for ring in markers: ring.visible = hud.visible
			KEY_1,KEY_2:
				if not (travel and travel.is_running()): choose(event.physical_keycode-KEY_1)
	if event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT:
		if travel and travel.is_running():return
		var i := under_mouse(event.position)
		if i>=0:
			choose(i)
			return
		var point: Variant = ground_hit(event.position)
		if point is Vector3: walk_to(get_cell(point))

func walk_to(cell: Vector2i) -> void:
	if travel and travel.is_running():return
	var route := route_to(cell)
	if route.size()<2:return
	var i := actors.find(selection)
	var gait := Stride.new(selection,limbs[i],legs[i],route)
	choose(i)
	gait.carrying = true
	travel = create_tween()
	var stance = stances[i]
	stance.wanted = false
	if stance.amount>0.:
		travel.tween_interval(stance.amount*.43+.03)
	travel.tween_method(gait.pose,0.,gait.duration,gait.duration)
	travel.tween_callback(func():
		for dir in [Vector2i.UP,Vector2i.DOWN,Vector2i.LEFT,Vector2i.RIGHT]:
			if cell+dir in COVER:
				stance.wanted = true
				break
	)
	dirty = true

func preview(cell: Vector2i) -> void:
	if previous==cell:return
	previous = cell
	trail.hide()
	cursor_marker.hide()
	var route := route_to(cell)
	if route.size()<2:return
	var mesh := ImmediateMesh.new()
	mesh.surface_begin(Mesh.PRIMITIVE_TRIANGLES,cursor_marker.mesh.material)
	for i in range(1,route.size()):
		for j in range(1,5):
			var p := world_at(route[i-1]).lerp(world_at(route[i]),j*.25)
			p.y = .195 if absf(p.x+2)<.55 and p.z<2 else .06
			for k in range(8):
				mesh.surface_add_vertex(p)
				for m in [k,k+1]:
					mesh.surface_add_vertex(p+Vector3(cos(m*PI/4),0,sin(m*PI/4))*.047)
	mesh.surface_end()
	trail.mesh = mesh
	trail.show()
	cursor_marker.position = world_at(cell)
	cursor_marker.position.y = .19 if cell.x==-2 else .063
	cursor_marker.show()

func _process(delta: float) -> void:
	elapsed += delta
	var busy := travel != null and travel.is_running()
	var moving := eye!=camera.global_position
	if moving:
		eye = camera.global_position
		for mat in paints:mat.set_shader_parameter("eye",eye)
		awake = Time.get_ticks_msec()+750
	if DisplayServer.get_name()!="headless":
		var fps := 60 if busy or Time.get_ticks_msec()<awake else 30
		if not get_window().has_focus() or get_window().mode==Window.MODE_MINIMIZED:fps=5
		if Engine.max_fps!=fps:Engine.max_fps=fps
	for i in range(NAMES.size()):
		idle[i].pose(elapsed,delta,busy and actors[i]==selection,0.)
		var stance = stances[i]
		if stance.wanted or stance.amount>0.:
			stance.amount = move_toward(stance.amount,float(stance.wanted),delta/.43)
			stance.apply_pose(smoothstep(0.,1.,stance.amount),idle[i])
		if hud.visible and Input.is_key_pressed(KEY_ALT):
			var gap := 21.+.17*get_viewport().get_visible_rect().size.y/camera.size
			badges[i].position = camera.unproject_position(hat(i))-Vector2(0,gap)
	if dirty or busy:
		var party := PackedVector3Array()
		var boots := PackedVector3Array()
		for i in range(NAMES.size()):
			var pos := actors[i].position
			markers[i].position = Vector3(pos.x,.07,pos.z)
			# The stationary miner is already baked into battle_contact.
			if TEAM[i]==Badge.Team.CIVILIAN:continue
			party.append(pos)
			for j in [1,3]:boots.append(legs[i][j].to_global(Vector3(0,-.049,.058)))
		for mat in paints:mat.set_shader_parameter("party",party)
		paints[0].set_shader_parameter("boots",boots)
		dirty = busy
	var mouse := get_viewport().get_mouse_position()
	var reveal := hud.visible and Input.is_key_pressed(KEY_ALT)
	var focus := under_mouse(mouse) if hud.visible and not $CameraRig.dragging else -1
	update_affiliations(reveal,focus)
	if hud.visible and not reveal and not busy and not $CameraRig.dragging and focus<0:
		var point: Variant = ground_hit(mouse)
		if point is Vector3:
			preview(get_cell(point))
			return
	previous = Vector2i(99,99)
	trail.hide()
	cursor_marker.hide()

func tactical_grid() -> MeshInstance3D:
	var mesh := ImmediateMesh.new()
	mesh.surface_begin(Mesh.PRIMITIVE_LINES,grid_material)
	for x in range(-5,6):
		for z in range(-4,5):
			var cell := Vector2i(x,z)
			if cell in fixed_blocked:continue
			for dir in [Vector2i.UP,Vector2i.LEFT,Vector2i.DOWN,Vector2i.RIGHT]:
				var neighbor: Vector2i = cell+dir
				if (dir.x+dir.y)>0 and paths.region.has_point(neighbor) and not neighbor in fixed_blocked:continue
				var center := Vector3(x,.055,z)+Vector3(dir.x,0,dir.y)*.5
				var tangent := Vector3(dir.y,0,-dir.x)*.5
				mesh.surface_add_vertex(center-tangent)
				mesh.surface_add_vertex(center+tangent)
	mesh.surface_end()
	var result := MeshInstance3D.new()
	result.mesh = mesh
	result.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return result
