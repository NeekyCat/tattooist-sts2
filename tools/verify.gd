extends SceneTree
# Run from an empty project so loose source files cannot hide missing pack entries.
func _initialize() -> void:
	call_deferred("_verify")

func _verify() -> void:
	var pack := OS.get_cmdline_user_args()[0]
	if not ProjectSettings.load_resource_pack(pack):
		push_error("Cannot mount " + pack)
		quit(1)
		return
	var loaded := 0
	var portraits := 0
	var power_icons := 0
	var art_hashes := {}
	for filename in DirAccess.get_files_at("res://Scar/images"):
		if not filename.ends_with(".png.import"): continue
		var path := "res://Scar/images/" + filename.trim_suffix(".import")
		var texture := load(path) as CompressedTexture2D
		if not texture or texture.get_width() <= 0 or texture.get_height() <= 0:
			push_error(path)
			quit(1)
			return
		var ancient := filename == "VantomBlood.png.import"
		if ancient and texture.get_size() != Vector2(606, 852):
			push_error("Vantom Blood needs a full-height Ancient portrait")
			quit(1)
			return
		if ancient or texture.get_size() == Vector2(408, 303):
			portraits += 1
			var art_hash := hash(texture.get_image().get_data())
			if art_hashes.has(art_hash):
				push_error("Duplicate card art in " + path + " and " + str(art_hashes[art_hash]))
				quit(1)
				return
			art_hashes[art_hash] = path
		if filename in ["ReverseRune.png.import","KintsugiRune.png.import","PollutionRune.png.import"]:
			var rune := texture.get_image()
			if rune.is_compressed(): rune.decompress()
			if rune.get_size() != Vector2i(192,192) or rune.get_used_rect().get_area() < 16000 or rune.get_pixel(0,0).a > 0.01:
				push_error("Invalid rune icon " + path)
				quit(1)
				return
		if filename.ends_with("Power.png.import"):
			power_icons += 1
			var badge := texture.get_image()
			if badge.is_compressed(): badge.decompress()
			var used := badge.get_used_rect()
			if badge.get_size() != Vector2i(192,192) or used.get_area() < 12000 or badge.get_pixel(0,0).a > 0.01:
				push_error("Invalid transparent power sprite " + path)
				quit(1)
				return
		if filename in ["select.png.import", "face.png.import", "face_outline.png.import", "marker.png.import"]:
			var expected := Vector2i(132,195) if filename.begins_with("select") else Vector2i(85,85)
			if filename.begins_with("marker"): expected = Vector2i(64,64)
			var icon := texture.get_image()
			if icon.is_compressed(): icon.decompress()
			var full_bleed := filename.begins_with("select")
			if icon.get_size() != expected or (icon.get_pixel(0,0).a > 0.99) != full_bleed or icon.get_pixel(expected.x/2, expected.y/2).a < 0.9:
				push_error("Icon dimensions or transparency: " + path)
				quit(1)
				return
		loaded += 1
	for item in ["UnfinishedWill","UnfinishedWillPower","Mastery","MasteryPower","ResonantInk","ResonantInkPower","Unfazed","UnfazedPower","ReverseRune","KintsugiRune","InkCookie","InkCookie_outline","VantomBlood","VantomBloodPower","PocketAtelier","PocketAtelier_outline","AstralInk","AstralInk_outline","Facsimile","ManaSiphon","PrimeScript","PrismaticInk","SeedWard","Bookmark","Shatterproof","LiquidForm","TripleNeedle","DoubleVeil","FireEtching","LostPages","SpiteShell","Starfall","FireEtchingPower","SpiteShellPower","CelestialNib","CelestialNib_outline","InkCounter","InkEnergy","InkEnergyText","ClearLayer"]:
		var texture := load("res://Scar/images/%s.png" % item) as Texture2D
		if not texture or (item.begins_with("Ink") and texture.get_image().get_pixel(0,0).a > 0.1):
			push_error("Bad texture " + item)
			quit(1)
			return
	if portraits != 82:
		push_error("Expected 82 distinct card portraits, found %d" % portraits)
		quit(1)
		return
	if power_icons != 17:
		push_error("Expected 17 power icons, found %d" % power_icons)
		quit(1)
		return
	if FileAccess.file_exists("res://Scar/images/InkHourglass.png.import") or FileAccess.file_exists("res://Scar/images/InkHourglass_outline.png.import"):
		push_error("Retired hourglass textures are still in the pack")
		quit(1)
		return
	if not ResourceLoader.exists("res://Scar/images/PollutionRune.png") or ResourceLoader.exists("res://Scar/images/RiftRune.png") or ResourceLoader.exists("res://Scar/images/DuskRune.png"):
		push_error("Unexpected Ink Blot rune icons")
		quit(1)
		return
	if loaded != 136:
		push_error("Wrong texture count: %d" % loaded)
		quit(1)
		return
	for scene in ["icon", "select", "battle", "shop", "camp"]:
		var packed := load("res://Scar/" + scene + ".tscn") as PackedScene
		var root := packed.instantiate()
		if scene == "select":
			if root.texture.resource_path != "res://Scar/images/splash.png" or root.texture.get_size() != Vector2(1672,941):
				push_error("Missing character selection painting or unexpected crop dimensions")
				quit(1)
				return
		if scene == "icon" and not verify_ui(root):
			push_error("Scar portrait or energy layout check failed")
			quit(1)
			return
		if scene == "camp":
			if not verify_camp(root as Sprite2D):
				push_error("Invalid seated rest site sprite or ground alignment")
				quit(1)
				return
		if scene == "battle":
			for part in ["%Visuals", "%Bounds", "%IntentPos", "%CenterPos", "%FormVfx"]:
				if not root.has_node(part):
					push_error("Missing " + part)
					quit(1)
					return
			if not verify_motion(root):
				push_error("Battle animation state failed")
				quit(1)
				return
		root.free()
		if scene in ["battle","shop"] and not verify_abandon(packed, scene == "shop"):
			push_error("Abandon defeat failed in " + scene)
			quit(1)
			return
	for table in ["cards", "enchantments", "relics", "characters", "powers", "ancients", "potions", "rest_site_ui"]:
		var keys := []
		for lang in ["jpn", "eng", "zhs", "kor"]:
			var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://Scar/localization/%s/%s.json" % [lang, table]))
			if data.is_empty() or (not keys.is_empty() and data.keys() != keys):
				push_error("Localization mismatch: " + lang + "/" + table)
				quit(1)
				return
			keys = data.keys()
	print("[Scar] PASS mounted PCK, 136 textures, 5 scenes, 32 localization files")
	quit()

func verify_camp(sprite: Sprite2D) -> bool:
	if not sprite or sprite.material or not sprite.centered or not sprite.texture: return false
	if sprite.texture.resource_path != "res://Scar/images/camp.png": return false
	var image := sprite.texture.get_image()
	if image.is_compressed(): image.decompress()
	var bounds := image.get_used_rect()
	if bounds.size.y < 154 or bounds.size.y > 160 or bounds.size.x < 112: return false
	if bounds.position.x < 2 or bounds.end.x > image.get_width()-2: return false
	if absf(sprite.get_rect().position.y + bounds.end.y - 96.) > 2.: return false
	print("[Scar] PASS seated rest site pose, transparent margins and floor alignment")
	return true

# Reproduce the game's UI containers without loading a game or user profile.
func verify_ui(portrait: TextureRect) -> bool:
	var layout: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(OS.get_cmdline_user_args()[1]))
	if portrait.texture.resource_path != "res://Scar/images/face.png" or portrait.flip_h: return false
	var face := portrait.texture.get_image()
	var outline := (load("res://Scar/images/face_outline.png") as Texture2D).get_image()
	# Scar's cyan iris should be left of center in both UI paths.
	var iris_x := 0.0
	var iris_pixels := 0
	for y in face.get_height():
		for x in face.get_width():
			var pixel := face.get_pixel(x,y)
			if absf(pixel.a-outline.get_pixel(x,y).a) > .005: return false
			if pixel.a > .75 and pixel.r < .55 and pixel.g > .57 and pixel.b > .69:
				iris_x += x
				iris_pixels += 1
	if not iris_pixels or iris_x / iris_pixels >= face.get_width() * .5: return false
	print("[Scar] PASS left-facing collection, top bar and stats portrait with matching outline")
	var holder := Control.new()
	get_root().add_child(holder)
	holder.add_child(portrait)
	for side in [48,54,68]:
		holder.size = Vector2(side,side)
		if portrait.get_rect() != Rect2(0,0,side,side): return false
	holder.remove_child(portrait)
	var inline_icon := load("res://Scar/images/InkEnergyText.png") as Texture2D
	if inline_icon.get_size() != Vector2(24,24): return false

	var energy := TextureRect.new()
	holder.add_child(energy)
	energy.texture = load("res://Scar/images/InkEnergy.png")
	energy.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	energy.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	energy.set_anchors_preset(Control.PRESET_CENTER)
	var pad := float(layout.cardPadding)
	var lift := float(layout.cardLift)
	energy.offset_left = -166 - pad
	energy.offset_top = -227 - pad - lift
	energy.offset_right = -102 + pad
	energy.offset_bottom = -163 + pad - lift
	energy.expand_mode = TextureRect.EXPAND_FIT_WIDTH
	if energy.size != Vector2(72,72) or energy.get_rect().get_center() != holder.size/2 + Vector2(-134,-202): return false
	var number := Control.new()
	energy.add_child(number)
	number.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	number.position.y += lift
	if number.global_position != holder.global_position + holder.size/2 + Vector2(-134,-195): return false
	var drop := energy.texture.get_image()
	if drop.is_compressed(): drop.decompress()
	var label_y := roundi(number.position.y / energy.size.y * drop.get_height())
	var max_width := 0
	var label_width := 0
	for y in drop.get_height():
		var width := 0
		for x in drop.get_width():
			if drop.get_pixel(x,y).a > 0.5: width += 1
		max_width = maxi(max_width, width)
		if y == label_y: label_width = width
	if max_width == 0 or label_width < 0.97 * max_width: return false
	print("[Scar] PASS card drop lifted %d px, label at %d/%d width" % [lift,label_width,max_width])
	holder.size = Vector2(128,128)
	var counter := TextureRect.new()
	holder.add_child(counter)
	counter.texture = load("res://Scar/images/InkCounter.png")
	counter.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	counter.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	counter.offset_top = -float(layout.counterLift)
	counter.offset_bottom = -float(layout.counterLift)
	if counter.size != holder.size: return false
	# At label height the silhouette should be virtually as wide as its widest row.
	var pixels := counter.texture.get_image()
	var row := roundi((64-counter.position.y)*pixels.get_height()/counter.size.y)
	var widest := 0
	var actual := 0
	for y in pixels.get_height():
		var width := 0
		for x in pixels.get_width():
			if pixels.get_pixel(x,y).a > 0.5: width += 1
		widest = maxi(widest,width)
		if y == row: actual = width
	if widest < 1 or actual < 0.97*widest: return false
	print("[Scar] PASS portrait anchors, 24px inline, 72px card, counter label at %d/%d width" % [actual,widest])
	holder.free()
	return true

func verify_shop(sprite: Sprite2D) -> bool:
	var body := sprite.get_node_or_null("Thinking") as Sprite2D
	var crown := sprite.get_node_or_null("Crown") as Sprite2D
	if not body or not crown or sprite.material or body.material or crown.material: return false
	if not body.texture or body.texture.resource_path != "res://Scar/images/shop.png": return false
	if crown.texture != body.texture or body.region_rect.intersects(crown.region_rect): return false
	if sprite.has_node("Arm") or sprite.has_node("Tail"): return false
	var atlas := body.texture.get_image()
	if atlas.is_compressed(): atlas.decompress()
	var figure := atlas.get_region(Rect2i(body.region_rect)).get_used_rect()
	var diamonds := atlas.get_region(Rect2i(crown.region_rect)).get_used_rect()
	var top := crown.to_global(crown.get_rect().position + Vector2(diamonds.position)).y
	var bottom := body.to_global(body.get_rect().position + Vector2(figure.end)).y
	var height := bottom - top
	var floor_y: float = bottom - sprite.get_parent().global_position.y
	if height < 530. or height > 555. or absf(floor_y - 36.) > 4.: return false
	if figure.size.x * body.global_scale.x < 270. or diamonds.size.x < 195: return false
	print("[Scar] PASS dedicated merchant painting, %.1f px tall at room scale" % height)
	return true

# The game uses a fresh battle scene for map/event/rest, and reparents
# the existing actor for combat and the merchant. Simulate both transfers.
func verify_abandon(packed: PackedScene, shop: bool) -> bool:
	var layer := Control.new()
	get_root().add_child(layer)
	var actor := packed.instantiate()
	if shop:
		# A converted merchant may wrap the shop scene in a Node2D. Look up
		# the marker before reparenting, just as the death request does.
		var merchant := Node2D.new()
		merchant.add_child(actor)
		actor = merchant
	get_root().add_child(actor)
	if shop:
		var visual := actor.find_child("Visuals", true, false) as Sprite2D
		if visual == null or not visual.has_meta("scar_shop"): return false
		visual.get_node("AnimationPlayer").play("die")
		visual.get_node("AnimationPlayer").advance(0.0)
	actor.reparent(layer)
	if not shop:
		layer.add_child(packed.instantiate())
	var sprites := layer.find_children("Visuals", "Sprite2D", true, false)
	if sprites.size() != (1 if shop else 2): return false
	for sprite in sprites:
		if not sprite.has_meta("scar_defeat") or sprite.has_meta("scar_shop") != shop: return false
		var player := sprite.get_node("AnimationPlayer") as AnimationPlayer
		if not player.has_animation("die") or player.animation_get_next("die") != &"": return false
		if shop and (player.autoplay != &"" or not verify_shop(sprite)): return false
		if shop:
			if player.current_animation != &"die": return false
		else:
			player.play("die")
			player.advance(0.0)
		player.advance(0.85)
		var pool := sprite.get_node("Pool") as Sprite2D
		var crown := sprite.get_node("Crown") as Sprite2D
		# The crest must land above the pool, without escaping above later UI.
		if crown.z_index != 0 or not crown.z_as_relative or crown.get_index() <= pool.get_index(): return false
		if shop and sprite.get_node("Thinking").modulate.a > .001: return false
		if player.current_animation != &"die" or pool.modulate.a < .99: return false
		if pool.region_rect.position != Vector2(384,248) or crown.position.y > -90.: return false
		player.advance(1.5)
		if player.is_playing() or sprite.self_modulate.a > 0.001: return false
		if crown.modulate.a < .99 or pool.modulate.a < .99 or not crown.texture: return false
		var floor_y: float = sprite.get_parent().global_position.y + (36. if shop else 0.)
		if absf(pool.global_position.y-floor_y) > 4.: return false
		if not is_equal_approx(crown.position.y, 88.): return false
		for child in sprite.get_children():
			if child is CanvasItem and child != crown and child != pool and child.modulate.a > 0.01: return false
	layer.free()
	print("[Scar] PASS abandon, mud and falling crest in ", "shop" if shop else "combat and fresh game-over actors")
	return true

func verify_motion(actor: Node) -> bool:
	get_root().add_child(actor)
	var sprite := actor.get_node("%Visuals") as Sprite2D
	if not sprite.material is ShaderMaterial or "float rim" in sprite.material.shader.code or sprite.find_child("Edge", true, false):
		push_error("Unexpected character outline or missing battle animation material")
		return false
	var player := sprite.get_node("AnimationPlayer") as AnimationPlayer
	if not player or player.autoplay != &"idle": return false
	var layout: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(OS.get_cmdline_user_args()[1]))
	if not is_equal_approx(player.get_animation("die").length,layout.deathTime):
		push_error("BaseLib death wait does not match the defeat animation")
		return false
	for label in ["idle", "attack", "cast", "hurt", "die", "revive"]:
		if not player.has_animation(label): return false
		if label not in ["idle", "die"] and player.animation_get_next(label) != &"idle": return false
	var head := sprite.get_node("Head") as Sprite2D
	var arm := sprite.get_node("Arm") as Sprite2D
	var tail := sprite.get_node("Tail") as Sprite2D
	var crown := sprite.get_node("Crown") as Sprite2D
	var pool := sprite.get_node("Pool") as Sprite2D
	var lash := arm.get_node("Lash") as Node2D
	var spray := sprite.get_node("Spray") as Node2D
	if sprite.texture.get_size() != Vector2(768,496) or sprite.region_rect != Rect2(576,0,192,248): return false
	player.play("idle")
	player.advance(0.)
	# Measure the extended stance in the actor's frame, including the hanging
	# curve below the hand. The straight blade and the fingers stay rigid.
	var arc := tail.get_node("Arc") as Polygon2D
	var forearm := arm.get_node("Forearm") as Polygon2D
	var hand := arm.get_node("Hand") as Sprite2D
	if not arc or not forearm or not hand or not tail.show_behind_parent: return false
	if arc.uv.size() != arc.polygon.size() or forearm.uv.size() != forearm.polygon.size(): return false
	# These four plus the two in the original stinger make six.
	var spots := tail.find_children("Spot*", "Sprite2D", false)
	if spots.size() != 4: return false
	var centerline := PackedVector2Array()
	for i in range(0,arc.polygon.size(),2):
		centerline.append((arc.polygon[i]+arc.polygon[i+1])*.5)
	var previous := Vector2(-98,-20.5)
	for spot: Sprite2D in spots:
		if not spot.region_enabled or spot.texture != tail.texture: return false
		var center := spot.position + tail.position
		# The shop painting's pitch is about 4% of the figure's height.
		if absf(center.distance_to(previous) - 9.4) > .6: return false
		previous = center
		var on_tail := false
		for point in centerline:
			if spot.position.distance_to(point) < 1.5: on_tail = true
		if not on_tail: return false
	# A single strip runs all the way to the hip, underneath the hand.
	var root_joint := (arc.polygon[-2] + arc.polygon[-1]) * .5
	if root_joint.length() > 1. or absf(tail.position.x) > 10.: return false
	var atlas := sprite.texture.get_image()
	# Sample the gap between the thumb and torso in the two body tiles.
	if atlas.get_pixel(78,145).a < .9 or atlas.get_pixel(576+78,145).a > .05: return false
	# The cut between the hand and hip must blend into the dark tail below.
	for y in range(110, 152):
		for x in range(623, 662):
			var c := atlas.get_pixel(x, y)
			if c.a > .05 and c.a < .95 and minf(c.r, minf(c.g, c.b)) > .35:
				push_error("Pale fringe on the hanging hand at %d, %d" % [x,y])
				return false
	var left := tail.position.x + tail.get_rect().position.x
	var right := arm.position.x + hand.position.x + hand.get_rect().end.x
	var bounds := (actor.get_node("%Bounds") as Control).get_rect()
	if left < bounds.position.x or right > bounds.end.x or left > -100. or right < 100.: return false
	var lowest := 0.
	for point in arc.polygon: lowest = maxf(lowest, point.y)
	if lowest < 25. or not hand.position.is_equal_approx(lash.position): return false
	print("[Scar] PASS wide combat stance, low tail curve, six closely spaced spots and extended hand")
	var start := sprite.position
	var crest := crown.position
	var feet := sprite.to_global(Vector2(0,116))
	player.advance(.925)
	if absf(arm.rotation) < .05 or absf(tail.rotation) < .05 or crown.position.y > crest.y-5.: return false
	if sprite.to_global(Vector2(0,116)).distance_to(feet) > .03: return false
	player.advance(1.60)
	if head.material.get_shader_parameter("blink") < .95: return false
	player.advance(1.175)
	if sprite.position.distance_to(start) > .02 or crest.distance_to(crown.position) > .02: return false
	if absf(tail.rotation)+absf(arm.rotation)+absf(head.rotation) > .01: return false
	print("[Scar] PASS grounded idle, articulated tail, blink, floating crest and seamless loop")
	player.play("attack")
	player.advance(.09)
	if arm.rotation > -.85: return false
	player.advance(.14)
	if sprite.position.x < start.x+10 or lash.modulate.a < .95 or lash.get_child_count() != 3: return false
	if not lash.global_position.is_equal_approx(hand.global_position): return false
	for finger: Line2D in lash.get_children():
		if finger.points.size() < 3 or finger.points[-1].x-finger.points[0].x < 125.: return false
		var bend := 0.
		for point in finger.points:
			var nearest := Geometry2D.get_closest_point_to_segment(point, finger.points[0], finger.points[-1])
			bend = maxf(bend,point.distance_to(nearest))
		if bend < 8.: return false
	player.advance(.15)
	var tip := lash.get_child(0) as Line2D
	if tip.points[-1].distance_to(tip.points[0]) > 22.: return false
	player.play("cast")
	player.advance(.22)
	if sprite.get_node("Sigil").modulate.a < .75 or lash.modulate.a > .01: return false
	player.play("hurt")
	player.advance(.10)
	if sprite.position.x >= start.x or head.material.get_shader_parameter("blink") < .99: return false
	if spray.modulate.a < .99 or spray.get_child_count() < 6: return false
	var dot := spray.get_node("Drop0") as Node2D
	var pos := dot.position
	player.advance(.09)
	if dot.position.distance_to(pos) < 12.: return false
	player.play("die")
	player.advance(.32)
	if spray.modulate.a > .01 or sprite.self_modulate.a > .01 or pool.modulate.a < .99: return false
	if pool.region_rect.position != Vector2(384,0): return false
	player.advance(.19)
	if pool.region_rect.position != Vector2(0,248): return false
	player.advance(.18)
	if pool.region_rect.position != Vector2(192,248): return false
	player.advance(.19)
	if pool.region_rect.position != Vector2(384,248) or crown.position.y > -90.: return false
	player.advance(.30)
	if crown.position.y < 80.: return false
	player.advance(.11)
	if crown.position.y > 80.: return false
	player.advance(.4)
	if player.is_playing() or not is_equal_approx(crown.position.y,88.): return false
	player.play("revive")
	player.advance(.71)
	if pool.modulate.a > .01 or sprite.self_modulate.a < .99 or arm.modulate.a < .99: return false
	if crown.position.distance_to(crest) > .1 or head.material.get_shader_parameter("blink") > .01: return false
	print("[Scar] PASS three whips, cast, recoil and ink spray, four melt stages, delayed crest fall, revive")
	return true
