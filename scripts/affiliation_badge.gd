extends Node2D

enum Team { PARTY, HOSTILE, CIVILIAN }
var team: Team

func _init(group: Team) -> void:
	team = group
	hide()

func _draw() -> void:
	var ink := Color("391b19")
	var paper := Color("fff1cb")
	if team==Team.CIVILIAN:
		draw_circle(Vector2.ZERO,11.,ink,true,-1.,true)
		draw_circle(Vector2.ZERO,9.,paper,true,-1.,true)
		draw_circle(Vector2.ZERO,7.5,Color("665043"),true,-1.,true)
		draw_line(Vector2(-4,0),Vector2(4,0),paper,2.7,true)
		return
	var sign_y := -1. if team==Team.PARTY else 1.
	var shape := PackedVector2Array([Vector2(-11,-9),Vector2(11,-9),Vector2(11,2),Vector2(0,13),Vector2(-11,2)])
	for i in range(shape.size()):shape[i].y *= sign_y
	draw_colored_polygon(shape,Color("126765") if team==Team.PARTY else Color("a52d23"))
	shape.append(shape[0])
	draw_polyline(shape,ink,4.,true)
	draw_polyline(shape,Color("a7ffed") if team==Team.PARTY else Color("ffcea0"),1.45,true)
	draw_polyline(PackedVector2Array([Vector2(-6,-2*sign_y),Vector2(0,4*sign_y),Vector2(6,-2*sign_y)]),paper,3.2,true)
