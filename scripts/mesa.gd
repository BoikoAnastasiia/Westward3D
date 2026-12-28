extends "res://scripts/canyon.gd"

const ITEMS := {
	"Wagon":["Повозка","Под тентом лежат ящики и бочка."],
	"Horse_A":["Рыжая лошадь","В ближней упряжке."],
	"Horse_B":["Гнедая лошадь","В дальней упряжке."],
	"Camp":["Костёр","Над огнём висит котелок."],
	"Crate":["Ящик","Деревянный ящик с припасами."],
	"Water":["Бочка","Запас воды для перехода."],
	"Roll":["Свёрток","Походная постель на ремнях."]
}
const MASK_LAYER := 1 << 18
var surfaces := []
var outlines := {}
var mask := SubViewport.new()
var observer := Camera3D.new()
var effect := ShaderMaterial.new()
var tooltip := Label.new()
var trail := Node3D.new()
var last_cell := Vector2i(99,99)
var last_actor: Node3D
var panel: PanelContainer
var hovered: Node3D
var show_all := false
var shaded := true
var leg_parts := {}
var teams := []
var idle := {}
const ENABLE_PUFF := true
const Puff = preload("res://scripts/puff.gd")
var puff: Puff
const Stride = preload("res://scripts/stride.gd")

var active_until := 0
var last_camera := Transform3D.IDENTITY
var last_zoom := 0.0
var last_party := PackedVector3Array()
var last_boots := PackedVector3Array()
var shadow_dirty := true

func _input(event: InputEvent) -> void:
	if event is InputEventKey or event is InputEventMouseButton or event is InputEventGesture or $CameraRig.dragging:
		active_until = Time.get_ticks_msec() + 1200

func update_budget(moving_camera: bool) -> void:
	if DisplayServer.get_name() == "headless":
		return
	if moving_camera:
		active_until = Time.get_ticks_msec() + 1200
	var active := Time.get_ticks_msec() < active_until or (travel != null and travel.is_running())
	var limit := 60 if active else 30
	if not get_window().has_focus() or get_window().mode == Window.MODE_MINIMIZED:
		limit = 5
	if Engine.max_fps != limit:
		Engine.max_fps = limit

func _ready() -> void:
	get_window().title = "Путь на Запад — Красный каньон · Привал"
	super()
	camera.near = 21.0
	camera.far = 59.0
	panel = status.get_parent().get_parent()
	panel.scale = Vector2.ONE
	var style := panel.get_theme_stylebox("panel").duplicate() as StyleBoxFlat
	style.bg_color = Color("32262bea")
	style.border_color = Color("cda3799e")
	panel.add_theme_stylebox_override("panel",style)
	status.get_parent().get_child(0).hide()
	var hint := status.get_parent().get_child(2) as Label
	hint.text = "⌥ Alt  объекты    ·    ЛКМ  действие    ·    H  интерфейс\nQ/E  поворот    ·    G  сетка    ·    L  свет    ·    Пробел  сброс    ·    B  тени"
	hint.modulate = Color("e6cba8")
	hint.add_theme_font_size_override("font_size",14)
	status.text = RUS_NAMES["Guide"]+"   ·   Выбери цель"
	tooltip.mouse_filter = Control.MOUSE_FILTER_IGNORE
	tooltip.add_theme_stylebox_override("normal",style)
	tooltip.add_theme_color_override("font_color",Color("ffebbf"))
	tooltip.add_theme_font_size_override("font_size",16)
	panel.get_parent().add_child(tooltip)
	tooltip.hide()
	add_child(trail)
	for kind in range(7):
		var mat := ShaderMaterial.new()
		mat.shader = preload("res://scripts/mesa.gdshader")
		mat.set_shader_parameter("strokes",preload("res://art/brush.png"))
		mat.set_shader_parameter("grain_map", preload("res://art/grain.png"))
		if kind in [4,6]:
			mat.set_shader_parameter("textiles",preload("res://art/textiles.png"))
		mat.set_shader_parameter("sand",preload("res://art/sand.png"))
		mat.set_shader_parameter("kind",kind)
		mat.set_shader_parameter("contact",preload("res://art/contact.png"))
		surfaces.append(mat)
	$Basin.material_override = surfaces[0]
	models.find_child("Canyon",true,false).material_override = surfaces[1]
	var scrub := models.find_child("Scrub",true,false) as MeshInstance3D
	scrub.material_override = surfaces[2]
	scrub.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var grass := models.find_child("Grass",true,false) as MeshInstance3D
	var wind := surfaces[2].duplicate() as ShaderMaterial
	wind.set_shader_parameter("grass",true)
	surfaces.append(wind)
	grass.material_override = wind
	grass.extra_cull_margin = .1
	grass.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	setup_mask()
	apply_light()
	for actor in actors:
		idle[actor] = preload("res://scripts/camp_idle.gd").new(actor,idle.size())
		register_target(actor,4)
		leg_parts[actor] = []
		for part in ["KneeL","BootL","KneeR","BootR"]:
			leg_parts[actor].append(actor.find_child(str(actor.name)+part,true,false))
	for key in ITEMS:
		register_target(models.find_child(key,true,false),3 if key=="Wagon" else (6 if key.begins_with("Horse") else 5))
	for i in range(necks.size()):
		teams.append(preload("res://scripts/team.gd").new(necks[i],i))
	# Keep previews off the outcrops along the clearing.
	fixed_blocked.append_array([Vector2i(-5,-5),Vector2i(5,-5),Vector2i(5,3),Vector2i(5,4),Vector2i(3,5),Vector2i(4,5),Vector2i(-5,3)])
	selection_marker.scale = Vector3.ONE*.84
	var base_ring := make_marker(Color("674735"),.45)
	base_ring.mesh.inner_radius = .38
	selection_marker.add_child(base_ring)
	base_ring.scale = Vector3.ONE*1.21
	base_ring.position.y = -.027
	selection_marker.material_override = marker_material(Color("fff1b1"))

func setup_mask() -> void:
	camera.cull_mask &= ~MASK_LAYER
	mask.transparent_bg = true
	mask.render_target_update_mode = SubViewport.UPDATE_DISABLED
	mask.size = Vector2i(get_viewport().get_visible_rect().size)
	add_child(mask)
	observer.projection = Camera3D.PROJECTION_ORTHOGONAL
	observer.cull_mask = MASK_LAYER
	mask.add_child(observer)
	var layer := CanvasLayer.new()
	layer.layer = 0
	add_child(layer)
	var screen := ColorRect.new()
	screen.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(screen)
	screen.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	effect.shader = preload("res://scripts/edges.gdshader")
	effect.set_shader_parameter("silhouette",mask.get_texture())
	screen.material = effect

func register_target(target: Node3D, kind: int) -> void:
	outlines[target] = []
	var parts := target.find_children("*","MeshInstance3D",true,false)
	if target is MeshInstance3D:
		parts.append(target)
	for part in parts:
		part.material_override = surfaces[kind]
		var body := StaticBody3D.new()
		body.collision_layer = 2 if kind==4 else 4
		body.collision_mask = 0
		body.set_meta("target",target)
		part.add_child(body)
		var shape := CollisionShape3D.new()
		shape.shape = part.mesh.create_trimesh_shape()
		shape.shape.backface_collision = true
		body.add_child(shape)
		var proxy := MeshInstance3D.new()
		proxy.mesh = part.mesh
		proxy.layers = MASK_LAYER
		proxy.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		proxy.material_override = marker_material(Color.WHITE)
		proxy.hide()
		part.add_child(proxy)
		outlines[target].append(proxy)

func pick_target(pos: Vector2) -> Node3D:
	var start := camera.project_ray_origin(pos)
	var end := start + camera.project_ray_normal(pos)*100
	for layer in [2,4]:
		var query := PhysicsRayQueryParameters3D.create(start,end,layer)
		var result := get_world_3d().direct_space_state.intersect_ray(query)
		if not result.is_empty():
			return result.collider.get_meta("target")
	return null

func title(target: Node3D) -> String:
	if target in actors:
		return RUS_NAMES[target.name]
	return ITEMS[target.name][0]

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT:
		if travel and travel.is_running():
			return
		var target := pick_target(event.position)
		if target in actors:
			select_actor(target)
		elif target:
			panel.show()
			selection_marker.show()
			status.text = title(target)+"   ·   "+ITEMS[target.name][1]
		else:
			var hit: Variant = ground_hit(event.position)
			if hit is Vector3:
				walk_to(get_cell(hit))
				if travel and travel.is_running():
					status.text = title(selection)+"   ·   В пути"
		return
	super(event)
	if event is InputEventKey and event.pressed and not event.echo:
		if ENABLE_PUFF and event.physical_keycode == KEY_F and selection and not puff and not (travel and travel.is_running()):
			puff = Puff.new(selection)
			add_child(puff)
			puff.global_transform = selection.global_transform
		elif event.physical_keycode == KEY_B:
			shaded = not shaded
			apply_light()
		elif event.physical_keycode == KEY_L:
			apply_light()

func apply_light() -> void:
	var sun := $Sun as DirectionalLight3D
	var sky := $WorldEnvironment.environment as Environment
	$Basin.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF if shaded else GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	sun.rotation_degrees = Vector3(-46,-63,0) if shaded else Vector3(-47,-58,0)
	sun.shadow_blur = 4.2 if shaded else 3.2
	sun.shadow_bias = .095 if shaded else .1
	sun.shadow_normal_bias = 1.3 if shaded else 2.
	sun.light_energy = (.15 if night else .431) if shaded else (.18 if night else .32)
	sun.light_color = Color("879cd5") if night else Color("ffedd8")
	sky.ambient_light_color = (Color("c7cfee") if night else Color("e2d5cf")) if shaded else Color(.865,.89,.99)
	sky.ambient_light_energy = (.32 if night else .466) if shaded else (.35 if night else .615)
	for mat in surfaces:
		mat.set_shader_parameter("shaded",shaded)
		mat.set_shader_parameter("dusk",float(night))
	effect.set_shader_parameter("dusk",float(night))

func marker_material(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = color
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	return mat

func preview(cell: Vector2i) -> void:
	if last_cell == cell and last_actor == selection:
		return
	last_cell = cell
	last_actor = selection
	for dot in trail.get_children():
		dot.queue_free()
	var route := route_to(cell)
	if route.size()<2:
		return
	var bead := CylinderMesh.new()
	bead.top_radius = .047
	bead.bottom_radius = .047
	bead.height = .015
	bead.material = marker_material(Color("fff3c0"))
	for j in range(1,route.size()):
		var start := world_at(route[j-1])
		var end := world_at(route[j])
		for i in range(1,5):
			var dot := MeshInstance3D.new()
			dot.mesh = bead
			dot.position = start.lerp(end,i*.25)+Vector3.UP*.046
			dot.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			trail.add_child(dot)
	var goal := make_marker(Color("fff3c0"),.29)
	goal.position = world_at(cell)+Vector3.UP*.049
	trail.add_child(goal)

func _process(delta: float) -> void:
	super(delta)
	if puff and puff.advance(delta):
		puff.queue_free()
		puff = null
	var busy := travel != null and travel.is_running()
	for actor in actors:
		idle[actor].pose(elapsed,delta,busy and actor==selection,puff.age if puff and puff.actor==actor else 0.)
	var camera_changed := camera.global_transform != last_camera or camera.size != last_zoom
	update_budget(camera_changed)
	if busy or shadow_dirty:
		shadow_dirty = busy
		var positions := PackedVector3Array()
		var boots := PackedVector3Array()
		for actor in actors:
			positions.append(actor.global_position)
			for side in range(2):
				boots.append(leg_parts[actor][side*2+1].to_global(Vector3(0,-.049,.058)))
		if boots != last_boots:
			last_boots = boots
			surfaces[0].set_shader_parameter("boots",boots)
		if positions != last_party:
			last_party = positions
			for i in [0,1,2,3,7]:
				surfaces[i].set_shader_parameter("party",positions)
	if camera_changed:
		last_camera = camera.global_transform
		last_zoom = camera.size
		for i in [1,2,3,7]:
			surfaces[i].set_shader_parameter("eye", camera.global_position)
	update_focus(get_viewport().get_mouse_position())

func update_focus(pos: Vector2) -> void:
	var screen := get_viewport().get_visible_rect()
	var busy: bool = travel and travel.is_running()
	var alt := Input.is_key_pressed(KEY_ALT) and panel.visible
	var enabled: bool = panel.visible and not busy and screen.has_point(pos) and not $CameraRig.dragging
	var target := pick_target(pos) if enabled else null
	if target != hovered or show_all != alt:
		hovered = target
		show_all = alt
		for obj in outlines:
			for proxy in outlines[obj]:
				proxy.visible = alt or obj == target
		var active := alt or target!=null
		mask.render_target_update_mode = SubViewport.UPDATE_ALWAYS if active else SubViewport.UPDATE_DISABLED
		effect.set_shader_parameter("active",active)
	if alt or target:
		mask.size = Vector2i(screen.size)
		observer.global_transform = camera.global_transform
		observer.size = camera.size
	tooltip.visible = target!=null
	if target:
		tooltip.text = title(target)+("   ·   Выбрать" if target in actors else "   ·   Осмотреть")
		tooltip.reset_size()
		tooltip.position = (pos+Vector2(18,18)).min(screen.size-tooltip.size-Vector2(8,8))
	cursor_marker.hide()
	trail.visible = enabled and not target and not alt
	if busy:
		last_actor = null
	if trail.visible:
		preview(hover_cell)

# Stride owns legs and arm swing. The torso is blended separately in _process.
func animate_people() -> void:
	pass

func walk_to(cell: Vector2i) -> void:
	if not selection or (travel and travel.is_running()):
		return
	var route := route_to(cell)
	if route.size()<2:
		status.text="Выбери другую клетку"
		return
	var unit := selection
	var gait := Stride.new(unit,limbs[unit],leg_parts[unit],route)
	if puff and puff.actor==unit and puff.age<.42:
		puff.queue_free()
		puff = null
	shadow_dirty = true
	travel=create_tween()
	travel.tween_method(gait.pose,0.,gait.duration,gait.duration)
	travel.finished.connect(func(): status.text=title(unit)+"   ·   Готово")

func animate_horses() -> void:
	for team in teams:
		team.pose(elapsed)
