extends RefCounted

var torso: Node3D
var head: Node3D
var phase: float
var frequency: float
var weight := 1.0
const HIPS := Vector3(0,.852,0)
const NECK := Vector3(0,1.486,0)

func _init(actor: Node3D, index: int) -> void:
	torso = actor.find_child(str(actor.name)+"Torso",true,false)
	head = torso.find_child(str(actor.name)+"Head",true,false)
	phase = index*2.33
	frequency = [1.49,1.28,1.63,1.4,1.35][index]

func pose(time: float, delta: float, walking: bool, joke: float) -> void:
	weight = move_toward(weight,0. if walking else 1.,delta*4.)
	if walking and weight==0. and torso.transform==Transform3D.IDENTITY:
		return
	var t := time*frequency+phase
	var breath := sin(t-.21*cos(t))
	var shift := sin(t*.43)*sin(t*.72)
	var look := sin(t*.53)*smoothstep(-.25,.84,sin(t*.81))
	var bend := smoothstep(.02,.42,joke)*(1.-smoothstep(.48,1.1,joke))
	var startle := smoothstep(.38,.51,joke)*(1.-smoothstep(.51,.89,joke))
	var lean := Vector3(.013*breath+.21*bend-.08*startle,.042*shift,.027*shift+.09*bend)
	var chest := Basis.from_euler(lean*weight)*Basis.from_scale(Vector3.ONE+Vector3(.009,.014,.024)*breath*weight)
	torso.transform = Transform3D(chest,HIPS-chest*HIPS)
	var gaze := Basis.from_euler(Vector3(.035*sin(t*.71)-.09*bend,.23*look-.52*startle,.026*sin(t*.54))*weight)
	head.transform = Transform3D(gaze,NECK-gaze*NECK)
