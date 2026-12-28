extends Node3D
# Temporary gag. Allocated only on request, released after the last wisp.
var actor: Node3D
var age := 0.0
const OFFSETS := [Vector3.ZERO,Vector3(.09,.11,.08),Vector3(-.12,.06,.12),Vector3(.02,-.08,.14)]
func _init(unit: Node3D) -> void:
	actor = unit
	var sphere := SphereMesh.new()
	sphere.radial_segments = 12
	sphere.rings = 6
	var shader := Shader.new()
	shader.code = """
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never;
uniform float opacity;
void fragment(){
	float density = max(dot(NORMAL,VIEW),0.);
	ALBEDO = mix(vec3(.68,.72,.31),vec3(.95,.91,.61),density);
	ALPHA = density*density*opacity;
}"""
	for offset in OFFSETS:
		var cloud := MeshInstance3D.new()
		cloud.mesh = sphere
		cloud.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		var m := ShaderMaterial.new()
		m.shader = shader
		cloud.material_override = m
		cloud.hide()
		add_child(cloud)

func advance(delta: float) -> bool:
	age += delta
	for i in range(get_child_count()):
		var cloud := get_child(i) as MeshInstance3D
		var t := clampf((age-.42-.063*i)/1.13,0.,1.)
		cloud.visible = t>0. and t<1.
		if not cloud.visible:
			continue
		var spread := 1.-pow(1.-t,3.)
		cloud.position = Vector3(.26*spread,.88+.42*t*t,-.21-.79*spread)+OFFSETS[i]*spread
		cloud.scale = Vector3(.54,.44,.53)*(.1+spread)*(1.-.11*i)
		cloud.material_override.set_shader_parameter("opacity",.72*smoothstep(0.,.1,t)*(1.-smoothstep(.24,1.,t)))
	return age>=1.8
