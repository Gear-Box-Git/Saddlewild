extends SceneTree
## Writes the licence of the running engine, and of every part inside it, to the file named after "--".
func _init() -> void:
	var f := FileAccess.open(OS.get_cmdline_user_args()[0], FileAccess.WRITE)
	f.store_string("Godot Engine " + Engine.get_version_info().string + "\nhttps://godotengine.org/license\n\n" + Engine.get_license_text() + "\n\nPARTS OF THE ENGINE\n")
	for part in Engine.get_copyright_info():
		f.store_string("\n" + part.name + "\n")
		for p in part.parts:
			for c in p.copyright: f.store_string("  Copyright " + c + "\n")
			f.store_string("  Licence: " + p.license + "\n")
	var texts := Engine.get_license_info()
	for id in texts: f.store_string("\n\n===== " + id + " =====\n\n" + texts[id] + "\n")
	f.close()
	quit()
