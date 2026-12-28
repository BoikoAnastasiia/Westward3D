extends SceneTree

func _initialize():
	call_deferred("run")

func run():
	var data = JSON.parse_string(FileAccess.get_file_as_string("res://data/design/rules.json"))
	var proto = data.prototype
	var errors := 0
	for key in ["camp","battle"]:
		var scene = load("res://"+proto[key]).instantiate()
		root.add_child(scene)
		await process_frame
		var records = proto[key+"_models"]
		if scene.actors.size()!=records.size():errors+=1
		for i in range(scene.actors.size()):
			var model := str(scene.actors[i].name)
			if not records.has(model):
				printerr("Unknown model ",model)
				errors+=1
			elif key=="battle" and records[model]!=scene.Badge.Team.keys()[scene.TEAM[i]].to_lower():
				printerr("Side mismatch ",model)
				errors+=1
		if key=="battle":
			var grid = proto.battle_grid
			if scene.paths.region.size!=Vector2i(int(grid[0]),int(grid[1])):errors+=1
		scene.free()
	if errors==0:print("PASS Design: scene rosters, sides and battlefield size")
	else:printerr("Design mismatches ",errors)
	quit(1 if errors else 0)
