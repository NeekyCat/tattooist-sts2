extends SceneTree
# Card and power atlases have independent layouts.
const TILES := ["NeedleStrike","Defend","Linework","Spatter","Blindfold","TigerClaw","RedBreaker","SharedCracks","SharedKnot","Shard","Veil","IronBell","PaperCrane","LooseEnds","Apprentice","GhostBlade","FeatherShield","BurningCharm","BrokenMirror","TwoInks","AmberSeal","InkWard","FrailWard","DexterScript","MightScript","RiftScript","DuskScript","EdgeScript","GuardScript","InkSpear","BurdenScript","MirrorScript","MemoryScript","FeatherScript","BindingCut","VeiledStudy","SplitShield","PaleStrike","SharedBlight","Runesmith","ThousandNeedles","ThornCrown","SecondWind","TwinKoi","BloodPact","PainJournal","ThunderDrum","Overpaint","SparkScript","HeartScript","TitanScript","LostAlphabet","BlackStar","TwinOath","FinalVerse"]
const POWERS := ["ApprenticePower","InkWardPower","FrailWardPower","EchoPower","PainJournalPower",
	"ThunderDrumPower","OverpaintPower","FireEtchingPower","SpiteShellPower","BookmarkPower"]
const ICONS := ["StarlitNib","","","EchoPrism","PocketAtelier","AstralInk","GraceRune","MightRune","PollutionRune","","EdgeRune","GuardRune","","SparkRune","HeartRune","BurdenRune","MirrorRune","","FeatherRune","TitanRune"]
const OUT := "res://Scar/images/"
var art_sources: Dictionary = {}

func source_png(key: String) -> Image:
	var img := Image.new()
	var path := "Scar/art/" + key + ".png"
	var data := FileAccess.get_file_as_bytes("res://" + path)
	if img.load_png_from_buffer(data) != OK:
		push_error("Cannot decode art source " + key)
		quit(1)
	else:
		art_sources[path] = true
	return img

func write_png(key: String, img: Image, w: int = 0, h: int = 0) -> void:
	if w > 0:
		img.resize(w, h if h > 0 else w, Image.INTERPOLATE_LANCZOS)
	if img.save_png(OUT + key + ".png") != OK:
		push_error("Cannot save " + key)
		quit(1)

func outline(img: Image) -> Image:
	var mask := Image.create(img.get_width(), img.get_height(), false, Image.FORMAT_RGBA8)
	mask.fill(Color.WHITE)
	var border := Image.create(img.get_width(), img.get_height(), false, Image.FORMAT_RGBA8)
	for i in 12:
		var angle := TAU * i / 12.0
		border.blit_rect_mask(mask, img, Rect2i(Vector2i.ZERO, img.get_size()), Vector2i(round(3*cos(angle)), round(3*sin(angle))))
	return border

func cell_from(sheet: Image, i: int, columns: int = 4, rows: int = 4) -> Image:
	var cell := Vector2(sheet.get_size()) / Vector2(columns, rows)
	var start := (Vector2(i%columns, i/columns) * cell).round()
	var end := (start + cell).round()
	return sheet.get_region(Rect2i(Vector2i(start), Vector2i(end-start)).grow(-5))

func inklet_cards() -> Dictionary:
	# Two by two in reading order. Empty cells are retired illustrations.
	var pages := {
		"inklet-a": ["NeedleStrike", "Defend", "", ""],
		"inklet-b": ["Facsimile", "LooseEnds", "Spatter", "BindingCut"],
		"inklet-c": ["Veil", "BrokenMirror", "VeiledStudy", ""],
		"inklet-d": ["FeatherShield", "", "Blindfold", ""],
		"inklet-e": ["", "Apprentice", "BlackStar", "TitanScript"],
		"inklet-f": ["LostAlphabet", "HeartScript", "", "Unfazed"],
		"inklet-g": ["TigerClaw", "ManaSiphon", "", ""],
		"inklet-h": ["SharedBlight", "InkWard", "StoneGaze", ""],
	}
	var portraits := {
		"TwoInks": source_png("inklet-pain"),
		"Overpaint": source_png("inklet-mirrors"),
		"PaleStrike": source_png("inklet-hollow"),
	}
	for page in pages:
		var sheet := source_png(page)
		for i in 4:
			var key: String = pages[page][i]
			if not key.is_empty(): portraits[key] = cell_from(sheet, i, 2, 2)
	return portraits

func card_art() -> void:
	var inklet := inklet_cards()
	for key in inklet: write_png(key, inklet[key], 408, 303)
	# AncientPortrait uses the full height of the card behind the text.
	write_png("VantomBlood", source_png("inklet-vantom"), 606, 852)
	var sheets := [source_png("flat-a"), source_png("flat-b"), source_png("flat-c"), source_png("flat-d")]
	var extra := source_png("flat-e")
	var replacements := ["Overpaint", "TwoInks", "SparkScript", "LiquidForm", "TripleNeedle", "DoubleVeil",
		"FireEtching", "LostPages", "SpiteShell", "Starfall", "PrimeScript", "Shatterproof"]
	var individual := {"GhostBlade": "improvised-inscription", "RiftScript": "ink-stain", "InkSpear": "ink-spear"}
	for i in TILES.size():
		if TILES[i] in inklet: continue
		if TILES[i] in individual:
			write_png(TILES[i], source_png(individual[TILES[i]]), 408, 303)
		elif TILES[i] not in replacements and TILES[i] != "FinalVerse":
			write_png(TILES[i], cell_from(sheets[i/16], i%16), 408, 303)
	for i in replacements.size():
		if replacements[i] in inklet: continue
		var portrait := source_png("reversion") if replacements[i] == "LiquidForm" else cell_from(extra, i, 3)
		write_png(replacements[i], portrait, 408, 303)
	var rites := source_png("ink-rites")
	var names := ["Backstroke", "GildedGuard", "IronCarapace", "InkShard", "ToxicQuills",
		"FlourishingStrike", "StoneGaze", "BurntOffering", "FinalVerse"]
	for i in names.size():
		if names[i] in inklet: continue
		write_png(names[i], cell_from(rites, i, 3, 3), 408, 303)
	write_png("UnfinishedWill", source_png("testament"), 408, 303)
	write_png("Mastery", source_png("mastery"), 408, 303)
	write_png("ResonantInk", source_png("resonance"), 408, 303)
	var skills := source_png("three-lessons")
	var cell := Vector2i(skills.get_width()/2, skills.get_height()/2)
	write_png("Bookmark", source_png("bookmark-ribbon"), 408, 303)
	write_png("PrismaticInk", skills.get_region(Rect2i(Vector2i(cell.x, 0), cell).grow(-6)), 408, 303)
	write_png("SeedWard", skills.get_region(Rect2i(Vector2i(0, cell.y), cell).grow(-6)), 408, 303)

func standalone_icon(key: String, source: String, is_relic: bool) -> void:
	var icon := source_png(source)
	icon.convert(Image.FORMAT_RGBA8)
	var box := icon.get_used_rect()
	var side := maxi(box.size.x, box.size.y)
	var padding := roundi(side * 0.055)
	var square := Image.create(side + padding*2, side + padding*2, false, Image.FORMAT_RGBA8)
	square.blit_rect(icon, box, (square.get_size()-box.size)/2)
	write_png(key, square, 192)
	if is_relic:
		# Ignore nearly transparent stray pixels when making the relic's hover silhouette.
		for y in square.get_height():
			for x in square.get_width():
				if square.get_pixel(x, y).a < 0.4: square.set_pixel(x, y, Color.TRANSPARENT)
		write_png(key + "_outline", outline(square))

func power_icons() -> void:
	var sheet := source_png("status-symbols")
	sheet.convert(Image.FORMAT_RGBA8)
	var cell := Vector2i(sheet.get_width()/4, sheet.get_height()/3)
	for i in POWERS.size():
		var tile := sheet.get_region(Rect2i(Vector2i(i%4, i/4)*cell, cell))
		# Find the opaque silhouette, ignoring stray nearly-transparent pixels.
		var min_pos := cell
		var max_pos := Vector2i.ZERO
		for y in cell.y:
			for x in cell.x:
				if tile.get_pixel(x,y).a < 0.45: continue
				min_pos = min_pos.min(Vector2i(x,y))
				max_pos = max_pos.max(Vector2i(x,y))
		var bounds := Rect2i(min_pos, max_pos - min_pos + Vector2i.ONE).grow(3)
		var side := maxi(bounds.size.x,bounds.size.y) + 18
		var icon := Image.create(side,side,false,Image.FORMAT_RGBA8)
		icon.blit_rect(tile,bounds,(icon.get_size()-bounds.size)/2)
		write_png(POWERS[i], icon, 192)

func energy() -> void:
	var icons := source_png("ink-orb")
	icons.convert(Image.FORMAT_RGBA8)
	var width := icons.get_width()/2
	for i in 2:
		var half := icons.get_region(Rect2i(i*width,0,width,icons.get_height()))
		# Ignore transparent fringe pixels in the original icon atlas when centering.
		var used := Rect2i(180,122,541,665) if i == 0 else half.get_used_rect()
		if i == 0 and icons.get_width() != 1776:
			used = Rect2i(int(width*0.198),int(half.get_height()*0.13),int(width*0.62),int(half.get_height()*0.77))
		var side := maxi(used.size.x,used.size.y)+24
		var icon := Image.create(side,side,false,Image.FORMAT_RGBA8)
		icon.blit_rect(half,used,(icon.get_size()-used.size)/2)
		if i == 0:
			write_png("InkEnergy",icon.duplicate(),192)
			write_png("InkEnergyText",icon.duplicate(),24)
			write_png("InkCounter",icon,256)
			var empty := Image.create(8,8,false,Image.FORMAT_RGBA8)
			empty.fill(Color.TRANSPARENT)
			write_png("ClearLayer",empty)
		else:
			write_png("CelestialNib",icon,192)
			write_png("CelestialNib_outline",outline(icon))

func shop_art() -> void:
	var painting := source_png("inklet-shop")
	painting.convert(Image.FORMAT_RGBA8)
	if painting.get_size() != Vector2i(1024, 1536):
		push_error("Update the merchant pose's crown landmarks")
		quit(1)
		return
	# The tilted diamonds dip below the top of the bob on the left. Separate
	# them along the gap, then add a gutter for the falling crest animation.
	var shop := Image.create(1024, 1600, false, Image.FORMAT_RGBA8)
	var gutter := Vector2i(0, 64)
	shop.blit_rect(painting, Rect2i(Vector2i.ZERO, painting.get_size()), gutter)
	for strip in [Rect2i(300, 0, 118, 200), Rect2i(418, 0, 57, 169), Rect2i(475, 0, 125, 154)]:
		shop.fill_rect(Rect2i(strip.position + gutter, strip.size), Color(0, 0, 0, 0))
		shop.blit_rect(painting, strip, strip.position)
	write_png("shop", shop, 768, 1200)

func inklet_art() -> void:
	var sprite := source_png("inklet")
	sprite.convert(Image.FORMAT_RGBA8)
	if sprite.get_size() != Vector2i(1024, 1536):
		push_error("Update the Inklet rig landmarks for the new standing pose")
		quit(1)
		return
	shop_art()

	# Center the separate seated painting including the curled tail. Keep the
	# original floor 96 px below the rest site's centered character anchor.
	var seated := source_png("inklet-camp").get_region(Rect2i(149, 3, 900, 1200))
	seated.convert(Image.FORMAT_RGBA8)
	seated.resize(120, 160, Image.INTERPOLATE_LANCZOS)
	var camp := Image.create(126, 198, false, Image.FORMAT_RGBA8)
	camp.blit_rect(seated, Rect2i(Vector2i.ZERO, seated.get_size()), Vector2i(3, 37))
	write_png("camp", camp)

	# Keep the torso and the four articulated parts in matching coordinate
	# systems. Small overlaps inside the neck, shoulder and tail hide the joints.
	# Color.TRANSPARENT carries white RGB, which bleeds into the cut edges
	# when Lanczos samples both sides of a joint while shrinking the atlas.
	var clear_ink := Color(0, 0, 0, 0)
	var parts := Image.create(1024, 1536, false, Image.FORMAT_RGBA8)
	for y in 780:
		for x in 1024:
			var overlap := false
			if x < 312 and y < 650:
				overlap = y >= 609
			elif x > 354 and y < 418:
				overlap = x >= 520 and x <= 566 and y >= 350
				if overlap and y >= 386: continue
			elif y >= 420 and x >= maxi(593, 1080-y) and (y < 585 or x > 682):
				overlap = x+y < 1133
			else:
				continue
			parts.set_pixel(x, y, sprite.get_pixel(x, y))
			if not overlap: sprite.set_pixel(x, y, clear_ink)
	# The merchant keeps the short painted tail. For combat, separate the
	# hanging hand and hip at source resolution so the long tail can pass
	# behind both, with no trace of the old join between the fingers.
	var combat := sprite.duplicate() as Image
	var cuts := [
		[Vector2(75,605),Vector2(249,605),Vector2(232,748),Vector2(265,797),
			Vector2(243,828),Vector2(222,869),Vector2(202,927),Vector2(75,927)],
		[Vector2(315,818),Vector2(344,825),Vector2(344,869),Vector2(349,880),
			Vector2(358,881),Vector2(365,870),Vector2(377,823),Vector2(445,790),
			Vector2(445,845),Vector2(449,910),Vector2(445,943),Vector2(435,964),
			Vector2(285,974),Vector2(284,918),
			Vector2(294,857)]
	]
	for cut in cuts:
		var polygon := PackedVector2Array(cut)
		for y in range(605,975):
			for x in range(75,450):
				if Geometry2D.is_point_in_polygon(Vector2(x,y),polygon):
					combat.set_pixel(x,y,clear_ink)
	var atlas := Image.create(4*192, 2*248, false, Image.FORMAT_RGBA8)
	var layers := {0: sprite, 1: parts, 3: combat}
	for column in layers:
		var tile: Image = layers[column]
		tile.resize(160, 240, Image.INTERPOLATE_LANCZOS)
		atlas.blit_rect(tile, Rect2i(0, 0, 160, 240), Vector2i(16+column*192, 4))
	var melt := source_png("inklet-melt")
	melt.convert(Image.FORMAT_RGBA8)
	for i in 4:
		var pose := cell_from(melt, i, 2, 2)
		# Ignore nearly invisible pixels in the gutters when finding the floor.
		var mask := BitMap.new()
		mask.create_from_image_alpha(pose, 0.35)
		var bounds := Rect2i()
		for contour in mask.opaque_to_polygons(Rect2i(Vector2i.ZERO, pose.get_size())):
			var box := Rect2(contour[0], Vector2.ZERO)
			for pt in contour: box = box.expand(pt)
			if box.get_area() > 45: bounds = bounds.merge(Rect2i(box)) if bounds.has_area() else Rect2i(box)
		pose = pose.get_region(bounds.grow(2))
		var width: int = [145, 151, 163, 176][i]
		pose.resize(width, roundi(width * float(pose.get_height()) / pose.get_width()), Image.INTERPOLATE_LANCZOS)
		var origin := Vector2i((i+2)%3*192, (i+2)/3*248)
		atlas.blit_rect(pose, Rect2i(Vector2i.ZERO, pose.get_size()), origin+Vector2i(96-width/2, 240-pose.get_height()))
	write_png("battle", atlas)

func _initialize() -> void:
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(OUT))
	card_art()
	var pair := source_png("reversal-runes")
	pair.convert(Image.FORMAT_RGBA8)
	var pair_size := Vector2i(pair.get_width()/2, pair.get_height())
	for i in 2:
		var rune := pair.get_region(Rect2i(Vector2i(i*pair_size.x,0),pair_size))
		var bounds := rune.get_used_rect()
		var side := maxi(bounds.size.x, bounds.size.y) + 56
		var canvas := Image.create(side, side, false, Image.FORMAT_RGBA8)
		canvas.blit_rect(rune, bounds, (canvas.get_size()-bounds.size)/2)
		write_png("ReverseRune" if i == 0 else "KintsugiRune", canvas, 192)
	var symbols := source_png("insignia")
	var rows := [0, 280, 558, 824, 1122]
	var cols := [[0, 287, 555, 860, 1117, 1402], [0, 285, 555, 838, 1128, 1402],
		[0, 280, 548, 827, 1100, 1402], [0, 272, 550, 832, 1114, 1402]]
	for i in ICONS.size():
		if ICONS[i] == "": continue  # Retired atlas slot. Keep the other symbols aligned.
		var row := i / 5
		var col := i % 5
		var xs: Array = cols[row]
		var img := symbols.get_region(Rect2i(xs[col], rows[row], xs[col+1]-xs[col], rows[row+1]-rows[row]))
		var box := img.get_used_rect()
		var size := maxi(box.size.x, box.size.y) + 24
		var square := Image.create(size, size, false, Image.FORMAT_RGBA8)
		square.blit_rect(img, box, (square.get_size()-box.size)/2)
		write_png(ICONS[i], square, 192)
		if i < 6:
			write_png(ICONS[i] + "_outline", outline(square))
	standalone_icon("InkCookie", "ink-cookie", true)
	var legacy := source_png("legacy-icons")
	legacy.convert(Image.FORMAT_RGBA8)
	var legacy_names := ["UnfinishedWillPower", "MasteryPower", "ResonantInkPower"]
	for i in legacy_names.size():
		write_png(legacy_names[i], cell_from(legacy, i, 3, 1), 192)
	standalone_icon("UnfazedPower", "unfazed-icon", false)
	standalone_icon("VantomBloodPower", "vantom-drop", false)
	inklet_art()
	var art := source_png("splash")
	write_png("splash", art)
	# Match the roster's tight headshots, with the eye just below center.
	var portrait := art.get_region(Rect2i(1074, 109, 308, 455))
	write_png("select", portrait, 132, 195)
	# The collection reads the texture directly. The top bar and character
	# stats use it via icon.tscn. Mirror once before deriving the outline.
	var head := source_png("portrait")
	head.convert(Image.FORMAT_RGBA8)
	var square := Image.create(85, 85, false, Image.FORMAT_RGBA8)
	head.resize(79, 79, Image.INTERPOLATE_LANCZOS)
	square.blit_rect(head, Rect2i(Vector2i.ZERO, head.get_size()), Vector2i(3, 3))
	square.flip_x()
	write_png("face", square)
	# Supply the game with a matching alpha mask, without extending the border.
	var silhouette := Image.create(85, 85, false, Image.FORMAT_RGBA8)
	for y in square.get_height():
		for x in square.get_width():
			silhouette.set_pixel(x, y, Color(1, 1, 1, square.get_pixel(x, y).a))
	write_png("face_outline", silhouette)
	# The map pin keeps the whole floating diamond inside its dark rim.
	var face := art.get_region(Rect2i(945, 0, 576, 576))
	face.convert(Image.FORMAT_RGBA8)
	var center := (Vector2(face.get_size()) - Vector2.ONE) / 2.
	for y in face.get_height():
		for x in face.get_width():
			var d := Vector2(x, y).distance_to(center)
			if d > 271: face.set_pixel(x, y, Color.TRANSPARENT)
			elif d > 260: face.set_pixel(x, y, Color("f4c16c"))
			elif d > 253: face.set_pixel(x, y, Color("431b1e"))
	write_png("marker", face, 64)
	power_icons()
	standalone_icon("CollapsePower", "collapse-debuff", false)
	standalone_icon("ForbiddenCursePower", "forbidden-curse", false)
	energy()
	# Local inventory for the artist. Original images are excluded from release archives.
	var manifest := FileAccess.open("res://.local/art-sources.txt", FileAccess.WRITE)
	if manifest == null:
		push_error("Cannot write the art source list")
		quit(1)
		return
	for path in art_sources:
		manifest.store_line(path)
	manifest.close()
	print("[Scar] 82 card illustrations, 17 unframed power icons, relic and energy art exported")
	quit()
