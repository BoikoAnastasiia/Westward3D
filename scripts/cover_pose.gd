extends RefCounted

const Stride = preload("res://scripts/stride.gd")
var amount := 0.
var wanted := false
var origins: Array[Vector3] = []
var thighs: Array
var legs: Array

func _init(joints: Array, lower: Array) -> void:
	thighs = joints
	legs = lower
	for i in range(2):
		origins.append(thighs[i].position)

# Apply after the breathing pose. Keep each ankle fixed while folding the leg.
func apply_pose(t: float, rig) -> void:
	var drop := .435*t
	var back := .202*t
	var offset := Vector3(0,-drop,-back)
	var down := Stride.THIGH+Stride.SHIN-drop
	var bend := acos(clampf((down*down+back*back-Stride.THIGH*Stride.THIGH-Stride.SHIN*Stride.SHIN)/(2.*Stride.THIGH*Stride.SHIN),-1.,1.))
	var hip := -atan2(back,down)-atan2(Stride.SHIN*sin(bend),Stride.THIGH+Stride.SHIN*cos(bend))
	for side in range(2):
		thighs[side].position = origins[side]+offset
		thighs[side].rotation.x = hip
		legs[side*2].rotation.x = bend
		legs[side*2+1].rotation.x = -hip-bend
	var chest: Basis = Basis(Vector3.RIGHT,.42*t)*rig.torso.basis
	rig.torso.transform = Transform3D(chest,rig.HIPS+offset-chest*rig.HIPS)
	var gaze: Basis = Basis(Vector3.RIGHT,-.33*t)*rig.head.basis
	rig.head.transform = Transform3D(gaze,rig.NECK-gaze*rig.NECK)
