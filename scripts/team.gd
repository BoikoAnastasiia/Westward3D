extends RefCounted

var horse: Node3D
var neck: Node3D
var ears: Array[Node3D] = []
var eyes: Array[Node3D] = []
var dock: Node3D
var tail: Node3D
var index: int
var reins := ImmediateMesh.new()
var hide_material := StandardMaterial3D.new()

func _init(pivot: Node3D, number: int) -> void:
	index = number
	neck = pivot
	horse = pivot.get_parent()
	for side in ["L","R"]:
		ears.append(neck.find_child("Ear"+str(index)+side,true,false))
		eyes.append(neck.find_child("Eye"+str(index)+side,true,false))
	dock = horse.find_child("Dock"+str(index),true,false)
	tail = horse.find_child("Tail"+str(index),true,false)
	var lines := MeshInstance3D.new()
	lines.name = "Reins"
	lines.mesh = reins
	lines.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	hide_material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	hide_material.albedo_color = Color("503225")
	hide_material.cull_mode = BaseMaterial3D.CULL_DISABLED
	horse.add_child(lines)
	pose(0.)

func bit(side: float) -> Vector3:
	return neck.transform * Vector3(-.735,.264,side*.119)

func draw_reins() -> void:
	reins.clear_surfaces()
	reins.surface_begin(Mesh.PRIMITIVE_TRIANGLES,hide_material)
	for side in [-1.,1.]:
		var start := bit(side)
		var guide := Vector3(-.425,1.406,.36*side)
		var prev := start
		for i in range(1,17):
			var t := minf(1.,i/12.)
			var point := start.lerp(guide,t)
			point.y -= .107*sin(PI*t)
			point.z += side*.111*sin(PI*t)
			if i>12:
				t = (i-12)/4.
				point = guide.lerp(Vector3(2.57,1.55,side*.215 + (.68 if index==1 else -.68)),t)
				point.y -= .094*sin(PI*t)
				point.z += side*.05*sin(PI*t)
			var width := Vector3.UP*.009
			for v in [prev-width,point-width,point+width,prev-width,point+width,prev+width]:
				reins.surface_add_vertex(v)
			prev = point
	reins.surface_end()

func pose(seconds: float) -> void:
	var t := seconds*(1.0 if index==0 else .837)+index*4.27
	var nod := pow(maxf(0.,sin(.82*t-.8)),5)
	neck.rotation.z = .025*sin(t*1.83)+.207*nod-.038
	neck.rotation.y = .076*sin(t*1.12+.4)+.034*sin(t*2.15)
	neck.position.y = 1.31+.008*sin(t*2.2)
	var blink := 1.-.94*pow(maxf(0.,sin(1.38*t-.37)),225)
	for i in range(2):
		var flick := pow(maxf(0.,sin(t*1.55+i*2.17)),14)
		ears[i].rotation.z = .095*sin(t*1.57+i)+.54*flick
		ears[i].rotation.x = (1 if i==0 else -1)*(.08+.27*flick)
		eyes[i].scale.y = blink
	var swish := pow(maxf(0.,sin(t*1.14+.24)),3)
	dock.rotation.x = .064*sin(t*2.)+.5*swish*sin(t*5.25)
	dock.rotation.z = .028+.102*swish
	tail.rotation.x = .09*sin(t*2.-.54)+.48*swish*sin(t*5.25-1.08)
	tail.rotation.z = .053*sin(t*2.2)+.066*swish
	draw_reins()
