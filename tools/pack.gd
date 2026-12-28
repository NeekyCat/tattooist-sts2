extends SceneTree
# Godot 4.5 asset-only PCK v3. No project.binary, global imports, scripts or game files.
const DEST := "res://dist/mods/Scar/Scar.pck"
var files := {}
var positions := {}
var failed := false

func require(ok: bool, message: String) -> void:
	if not ok:
		push_error(message)
		failed = true

func include_file(path: String) -> void:
	var bytes := FileAccess.get_file_as_bytes("res://" + path)
	require(not bytes.is_empty(), "Missing resource: " + path)
	files[path] = bytes

func _initialize() -> void:
	for lang in ["jpn", "eng", "zhs", "kor"]:
		for table in ["cards", "relics", "characters", "enchantments", "powers", "ancients", "potions", "rest_site_ui"]:
			include_file("Scar/localization/%s/%s.json" % [lang, table])
	for scene in ["icon", "select", "battle", "camp", "shop"]:
		include_file("Scar/%s.tscn" % scene)
	var textures := 0
	for filename in DirAccess.get_files_at("res://Scar/images"):
		if not filename.ends_with(".png.import"): continue
		# Incremental builds may retain the retired models' cached imports.
		if filename in ["InkHourglass.png.import", "InkHourglass_outline.png.import", "SpringRune.png.import", "SpringScript.png.import", "RiftRune.png.import", "DuskRune.png.import"]: continue
		var path := "Scar/images/" + filename
		var info := ConfigFile.new()
		require(info.load("res://" + path) == OK, "Missing import for " + path)
		var resource: String = info.get_value("remap", "path", "")
		require(resource.ends_with(".ctex"), "Expected compressed texture: " + path)
		include_file(resource.trim_prefix("res://"))
		files[path] = ('[remap]\nimporter="texture"\ntype="CompressedTexture2D"\npath="%s"\n' % resource).to_utf8_buffer()
		textures += 1
	require(textures == 136, "Expected 136 imported textures, found %d" % textures)
	if failed:
		quit(1)
		return
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(DEST.get_base_dir()))
	var pack := FileAccess.open(DEST, FileAccess.WRITE)
	require(pack != null, "Cannot open " + DEST)
	if failed:
		quit(1)
		return
	pack.store_buffer("GDPC".to_ascii_buffer())
	for field in [3, 4, 5, 1, 2]: pack.store_32(field)
	pack.store_64(112)
	pack.store_64(0)
	while pack.get_position() < 112: pack.store_8(0)
	var names := files.keys()
	names.sort()
	for path in names:
		positions[path] = pack.get_position() - 112
		pack.store_buffer(files[path])
		while pack.get_position() % 16 != 0: pack.store_8(0)
	var index := pack.get_position()
	pack.store_32(names.size())
	for path in names:
		var name_bytes: PackedByteArray = path.to_utf8_buffer()
		while name_bytes.size() % 4 != 0: name_bytes.append(0)
		pack.store_32(name_bytes.size())
		pack.store_buffer(name_bytes)
		pack.store_64(positions[path])
		pack.store_64(files[path].size())
		var md5 := HashingContext.new()
		md5.start(HashingContext.HASH_MD5)
		md5.update(files[path])
		pack.store_buffer(md5.finish())
		pack.store_32(0)
	pack.seek(32)
	pack.store_64(index)
	pack.close()
	print("[Scar] %d entries packaged in %s" % [names.size(), DEST])
	quit()
