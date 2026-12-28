extends RefCounted

# A continuous distance domain for the grid path. Each corner stays inside
# the waypoint's cell, even when both adjoining cells contain obstacles.
const SPEED := 1.68
const RAMP := .29
const THIGH := .412
const SHIN := .316
var path := Curve3D.new()
var length: float
var duration: float
var start_yaw: float
var first_turn: float
var stride: float
var actor: Node3D
var joints: Array
var knees: Array
var boots: Array
var carrying: bool
var staff: bool

func _init(unit: Node3D, limbs: Array, legs: Array, route: Array[Vector2i]) -> void:
	actor = unit
	joints = limbs
	knees = [legs[0],legs[2]]
	boots = [legs[1],legs[3]]
	carrying = actor.name == &"Settler"
	staff = actor.name == &"Guide"
	start_yaw = actor.rotation.y
	path.bake_interval = .025
	path.add_point(Vector3(actor.position.x,0,actor.position.z))
	for i in range(1,route.size()-1):
		var mid := Vector3(route[i].x,0,route[i].y)
		var prev := Vector3(route[i-1].x,0,route[i-1].y)
		var next := Vector3(route[i+1].x,0,route[i+1].y)
		var a := mid.direction_to(prev)*.35
		var b := mid.direction_to(next)*.35
		if (a+b).length_squared() > .001:
			path.add_point(mid+a,Vector3.ZERO,-a*.66)
			path.add_point(mid+b,-b*.66,Vector3.ZERO)
	path.add_point(Vector3(route[-1].x,0,route[-1].y))
	length = path.get_baked_length()
	var initial := path.sample_baked(.4)-path.sample_baked(0.)
	first_turn = angle_difference(start_yaw,atan2(initial.x,initial.z))
	duration = length/SPEED+RAMP
	stride = length / maxf(1.,roundf(length/(1.04 if carrying else 1.22)))

func distance_at(t: float) -> float:
	if t < RAMP:
		return SPEED*t*t/(2.*RAMP)
	if t > duration-RAMP:
		return length-SPEED*pow(duration-t,2)/(2.*RAMP)
	return SPEED*(t-.5*RAMP)

func pose(t: float) -> void:
	var d := distance_at(t)
	var here := path.sample_baked(d)
	var before := path.sample_baked(maxf(d-.35,0.))
	var after := path.sample_baked(minf(d+.35,length))
	var heading := atan2(after.x-before.x,after.z-before.z)
	# Choose the initial turn once, even when the target is exactly behind.
	var start_heading := start_yaw+first_turn
	actor.rotation.y = start_yaw + smoothstep(0.,.38,t)*(first_turn+angle_difference(start_heading,heading))
	var blend := smoothstep(0.,RAMP,minf(t,duration-t))
	var phase := TAU*d/stride
	var swing := sin(phase)
	var reach := minf(.28,stride*.224)*blend
	var extension := reach*swing*(.84+.16*swing*swing)
	# Lower the hips at double support. Shorter steps under the skirt.
	var drop := .009*blend*blend + .74*extension*extension
	here.y = -drop
	actor.position = here
	for side in range(2):
		var sign_side := 1. if side==0 else -1.
		var forward := extension*sign_side
		var lift := .087*blend*pow(maxf(0.,cos(phase)*sign_side),2)
		var down := THIGH+SHIN-drop-lift
		var bend := acos(clampf((down*down+forward*forward-THIGH*THIGH-SHIN*SHIN)/(2.*THIGH*SHIN),-1.,1.))
		var hip := -atan2(forward,down)-atan2(SHIN*sin(bend),THIGH+SHIN*cos(bend))
		joints[side].rotation.x = hip
		knees[side].rotation.x = bend
		boots[side].rotation.x = -hip-bend+.13*lift/.087
		var amplitude := .025 if carrying else (.037 if staff and side==1 else .275)
		joints[side+2].rotation.x = sign_side*amplitude*sin(phase-.17)*blend
		joints[side+2].rotation.z = sign_side*.026*blend
