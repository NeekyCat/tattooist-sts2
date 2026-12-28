extends SceneTree
# Build an animation library made only of native Godot resources.
# The generated battle scene has no script dependency in the game.
const AQUA := Color("73ffeb")
const GOLD := Color("ffda85")
const BASE := Vector2(0, -118.5)
var scene: Node2D
var visual: Sprite2D
var bank: AnimationLibrary

func attach(parent: Node, node: Node, title: String) -> void:
	node.name = title
	parent.add_child(node)
	node.owner = scene

func stroke(parent: Node, title: String, points: PackedVector2Array, color: Color, width: float) -> Line2D:
	var line := Line2D.new()
	line.points = points
	line.width = width
	line.default_color = color
	line.joint_mode = Line2D.LINE_JOINT_ROUND
	line.begin_cap_mode = Line2D.LINE_CAP_ROUND
	line.end_cap_mode = Line2D.LINE_CAP_ROUND
	line.antialiased = true
	attach(parent, line, title)
	return line

func diamond(parent: Node, title: String, at: Vector2, color: Color, size: float):
	var node := Polygon2D.new()
	node.position = at
	node.color = color
	node.polygon = PackedVector2Array([Vector2(0,-size),Vector2(size*0.49,0),Vector2(0,size),Vector2(-size*0.49,0)])
	attach(parent, node, title)

func export_camp() -> bool:
	var sprite := Sprite2D.new()
	sprite.texture = load("res://Scar/images/camp.png")
	sprite.name = "ScarCamp"
	var packed := PackedScene.new()
	var ok := packed.pack(sprite) == OK and ResourceSaver.save(packed, "res://Scar/camp.tscn") == OK
	sprite.free()
	return ok

# Atlas landmarks in local combat pixels. Each tile is 192 × 248.
const TILE := Vector2(192, 248)
const HEAD := Vector2(5, -62)
const ARM := Vector2(18, -45)
const TAIL := Vector2(-54, -22)
const HAND_REACH := Vector2(35, -8)
const TAIL_ROOT := Vector2(-4, 7)
const STINGER := Vector2(-98, -22)
const CROWN := Vector2(6, -107)
const FLOOR_Y := 116.0
const FINGERS := [Vector2(53,23), Vector2(46,33), Vector2(41,26)]
const SPLASH_COUNT := 11

func part_shader() -> Shader:
	var shader := Shader.new()
	shader.code = """
shader_type canvas_item;
uniform float blink = 0.0;
uniform float pulse = 0.0;
uniform bool tail_spot = false;
varying vec4 sprite_tint;
void vertex() {
	sprite_tint = COLOR;
}
void fragment() {
	vec4 ink = texture(TEXTURE, UV);
	if (tail_spot) ink.a *= smoothstep(.11,.28,ink.r);
	if (blink > 0.) {
		vec2 px = UV/TEXTURE_PIXEL_SIZE;
		vec2 eye = px - vec2(298.6,52.);
		eye.y += eye.x*0.225;
		float face = (1.-smoothstep(11.,12.6,abs(eye.x))) * (1.-smoothstep(5.3,6.6,abs(eye.y)));
		float lid = eye.y - 1.65 + eye.x*eye.x*0.026;
		float shut = 1.-smoothstep(0.,1.,(1.-blink)*8.-abs(lid));
		vec3 crease = mix(vec3(.028,.024,.06), vec3(.30,.34,.59),
			(1.-smoothstep(.25,1.,abs(lid)))*(1.-smoothstep(8.,10.5,abs(eye.x))));
		ink.rgb = mix(ink.rgb, crease, face * shut * smoothstep(0.,.25,blink));
	}
	float flecks = smoothstep(.12,.48,ink.b-ink.r);
	ink.rgb += vec3(.06,.16,.32)*pulse*flecks;
	COLOR = ink * sprite_tint;
}
"""
	return shader

func paint(sprite: CanvasItem, shader: Shader, tail_spot := false):
	var mat := ShaderMaterial.new()
	mat.resource_local_to_scene = true
	mat.shader = shader
	mat.set_shader_parameter("tail_spot", tail_spot)
	sprite.material = mat

func layer_sprite(title: String, area: Rect2, pivot: Vector2) -> Sprite2D:
	var sprite := Sprite2D.new()
	sprite.texture = visual.texture
	sprite.region_enabled = true
	sprite.region_rect = Rect2(area.position + Vector2(TILE.x,0), area.size)
	sprite.position = pivot
	sprite.offset = area.get_center() - TILE/2 - pivot
	attach(visual, sprite, title)
	return sprite

func draw_rig():
	visual.region_enabled = true
	visual.region_rect = Rect2(Vector2(3*TILE.x,0), TILE)
	# Only the pulsing body, blinking eye and masked tail spots need a shader.
	paint(visual, part_shader())
	layer_sprite("Tail", Rect2(22,11,43,99), TAIL)
	var head := layer_sprite("Head", Rect2(72,29,62,40.5), HEAD)
	paint(head, visual.material.shader)
	layer_sprite("Arm", Rect2(106,69.5,18,60), ARM)
	draw_pool()
	layer_sprite("Crown", Rect2(73,1,62,28), CROWN)
	draw_lash()
	extend_stance()
	draw_splash()
	draw_sigil()

func draw_pool():
	var pool := Sprite2D.new()
	pool.texture = load("res://Scar/images/battle.png")
	pool.region_enabled = true
	pool.region_rect = Rect2(384,0,192,248)
	pool.position.y = FLOOR_Y
	pool.offset.y = -FLOOR_Y
	pool.modulate.a = 0.
	attach(visual, pool, "Pool")

# Skin a curved segment with cross-sections from the painted atlas. Each
# pair of vertices shares one station on the limb, in local and atlas pixels.
func skin(parent: Sprite2D, title: String, stations: Array, origin: Vector2):
	var mesh := Polygon2D.new()
	var points := PackedVector2Array()
	var uv := PackedVector2Array()
	var faces := []
	for i in stations.size():
		var s: Array = stations[i]
		for side in [-1., 1.]:
			points.append(s[0] + side*s[1] - parent.position)
			uv.append(origin + s[2] + side*s[3])
		if i > 0:
			var v := 2*i
			faces.append(PackedInt32Array([v-2,v-1,v+1,v]))
	mesh.polygon = points
	mesh.uv = uv
	mesh.polygons = faces
	mesh.texture = parent.texture
	mesh.show_behind_parent = true
	attach(parent, mesh, title)

func extend_stance():
	# Keep the stinger rigid. The lower arc hangs well below its root and
	# swings behind the hand instead of crossing in front of it.
	var tail := visual.get_node("Tail") as Sprite2D
	tail.position = TAIL_ROOT
	tail.offset += STINGER - TAIL_ROOT
	tail.show_behind_parent = true
	var bend := Curve2D.new()
	bend.bake_interval = 1.0
	bend.add_point(STINGER+Vector2(0,-2), Vector2.ZERO, Vector2(-6,32))
	bend.add_point(Vector2(-77,44), Vector2(-26,0), Vector2(24,0))
	bend.add_point(TAIL_ROOT, Vector2(-25,1))
	# The continuous blue-black shaft carries its markings separately.
	var segments := []
	var length := bend.get_baked_length()
	for i in 97:
		var u := i/96.
		var sample := bend.sample_baked_with_rotation(length*u, true)
		var center := Vector2(38.5+3.*sin(TAU*u),-29.7)
		segments.append([sample.origin, sample.x.orthogonal() * (7.7+6.4*u), center, Vector2(0,9)])
	skin(tail, "Arc", segments, Vector2(288,124))
	# Two spots are painted into the blade joint. Reuse a painted spot from
	# the short tail four more times, following the tangent without stretching it.
	# Shop painting: roughly 60 px between centers over a 1506 px figure.
	# The second painted dot lies 3.5 px along the curve in battle coordinates.
	var pitch := 60.0 * 236.0 / 1506.0
	for i in 4:
		var sample := bend.sample_baked_with_rotation(3.5 + (i+1)*pitch, true)
		var spot := Sprite2D.new()
		spot.texture = tail.texture
		spot.region_enabled = true
		spot.region_rect = Rect2(38,110,5.5,8)
		spot.position = sample.origin - TAIL_ROOT
		spot.rotation = sample.get_rotation() - PI/2.
		spot.scale = Vector2.ONE * (.95 + .08*i)
		paint(spot, visual.material.shader, true)
		attach(tail, spot, "Spot%d" % i)
	var arm := visual.get_node("Arm") as Sprite2D
	var stations := []
	for i in 21:
		var joint := Vector2(28+i,-31)
		var t := smoothstep(0.,20.,i)
		var elbow := joint + HAND_REACH*t + Vector2.DOWN * 5.*sin(PI*t)
		stations.append([elbow, Vector2(0,18), joint, Vector2(0,18)])
	skin(arm, "Forearm", stations, Vector2(288,124))
	var hand := Sprite2D.new()
	hand.texture = arm.texture
	hand.region_enabled = true
	hand.region_rect = Rect2(336,69.5,31,60)
	hand.offset = hand.region_rect.get_center() - Vector2(288,124) - ARM
	hand.position = HAND_REACH
	attach(arm, hand, "Hand")
	arm.get_node("Lash").position = HAND_REACH

func draw_lash():
	var lash := Node2D.new()
	lash.modulate.a = 0.
	attach(visual.get_node("Arm"), lash, "Lash")
	for i in 3:
		var taper := Curve.new()
		taper.add_point(Vector2(0,0.50))
		taper.add_point(Vector2(0.14,1.))
		taper.add_point(Vector2(0.55,0.75))
		taper.add_point(Vector2(1,0.11))
		var finger := stroke(lash, "Finger%d"%i, PackedVector2Array(), Color("0a0b21"), 7.2)
		finger.width_curve = taper
		var shine := stroke(finger, "Glint", PackedVector2Array(), Color("515da2"), 1.6)
		shine.width_curve = taper
		shine.position.y = -1.35

func draw_splash():
	var spray := Node2D.new()
	attach(visual, spray, "Spray")
	spray.modulate.a = 0.
	for i in SPLASH_COUNT:
		var drop := Polygon2D.new()
		var edge := PackedVector2Array()
		var r := 1.8 + fmod(i*1.7, 3.0)
		for j in 16:
			var a := TAU*j/16.
			edge.append(Vector2(cos(a)*r*(1.+sin(a)*0.33),sin(a)*r*1.75))
		drop.polygon = edge
		drop.color = Color("0a0a20")
		attach(spray, drop, "Drop%d"%i)
		diamond(drop, "Light", Vector2(-r*0.25,r*0.6), Color("99bfff"), r*0.54)

func draw_sigil():
	var sigil := Node2D.new()
	attach(visual, sigil, "Sigil")
	sigil.position = Vector2(141,-65)
	sigil.modulate.a = 0.
	for i in 4:
		var pts := PackedVector2Array()
		for j in 29:
			var angle := i*PI/2.0 + 0.09 + j*1.39/28.0
			pts.append(Vector2.from_angle(angle)*28.0)
		stroke(sigil,"Arc%d" % i,pts,AQUA,1.9)
		diamond(sigil,"Star%d" % i,Vector2.from_angle(i*PI/2.0)*28.0,GOLD,5.2)
	stroke(sigil,"Rune",PackedVector2Array([Vector2(0,-21),Vector2(14,0),Vector2(0,21),Vector2(-14,0),Vector2(0,-21),Vector2(0,21)]),GOLD,2.1)

func track(clip: Animation, path: String, times: Array, values: Array, stepped := false):
	var idx := clip.add_track(Animation.TYPE_VALUE)
	clip.track_set_path(idx, NodePath(path))
	if stepped:
		clip.track_set_interpolation_type(idx, Animation.INTERPOLATION_NEAREST)
		clip.value_track_set_update_mode(idx,Animation.UPDATE_DISCRETE)
	for i in times.size(): clip.track_insert_key(idx, float(times[i])*clip.length, values[i])

# The fingers move in the palm's frame. A travelling bend runs from the
# knuckles to the tips after the shoulder has already changed direction.
func animate_lash(a: Animation):
	track(a,"Arm/Lash:modulate:a",[0,.17,.23,.7,.8,1],[0.,0.,1.,1.,0.,0.])
	for i in 3:
		var times := []
		var shapes := []
		for j in 31:
			var t := .16 + .65*j/30.
			var reach := smoothstep(.19,.45,t)*(1.-smoothstep(.53,.81,t))
			var length: float = reach * [149.,164.,135.][i]
			var start: Vector2 = FINGERS[i]
			var shape := PackedVector2Array()
			for k in 25:
				var u := k/24.
				var wave := sin(TAU*(u*.91 - t*1.73 + i*.035))
				var lag := sin(PI*(t-.46)*3.9)
				var tip: float = [-23.,22.,-1.][i] + (37. if lag < 0. else 48.)*lag
				var bend := 23.*wave*sin(PI*u) + tip*u*u + 14.*sin(PI*u)
				shape.append(start + Vector2(length*u,reach*bend))
			times.append(t)
			shapes.append(shape)
		var path := "Arm/Lash/Finger%d"%i
		track(a,path+":points",times,shapes)
		track(a,path+"/Glint:points",times,shapes)

# The splash follows ballistic arcs. Velocity also controls the angle and
# stretch of each flying droplet. Keep the result deterministic across peers.
func animate_spray(a: Animation):
	track(a,"Spray:modulate:a",[0,.06,.11,.66,1],[0.,0.,1.,1.,0.])
	for i in SPLASH_COUNT:
		var path := "Spray/Drop%d:"%i
		var times := []
		var pts := []
		var angles := []
		var scales := []
		var sign_x := -1. if i%2 else 1.
		var start := Vector2(6.+sign_x*14.,-75.+(i%4)*10.)
		var velocity := Vector2(sign_x*(69.+fmod(37.*i,66.)), -41.-fmod(i*29.,88.))
		for j in 13:
			var u := j/12.
			times.append(.06+.94*u)
			pts.append(start + velocity*u + Vector2.DOWN*139.*u*u)
			angles.append((velocity+Vector2.DOWN*278.*u).angle()-PI/2.)
			scales.append(Vector2(.86,1.45-.67*u)*(1.-.56*u))
		track(a,path+"position",times,pts)
		track(a,path+"rotation",times,angles)
		track(a,path+"scale",times,scales)

func animate_melt(a: Animation, revive: bool, crest_start := CROWN):
	# The body has already become mud at 52%. Only then does the hovering
	# ornament lose its lift. It hits the mound, bounces once and settles.
	var regions := []
	for pose in range(2,6):
		regions.append(Rect2(Vector2(pose%3,pose/3)*TILE,TILE))
	if revive:
		regions.reverse()
		track(a,"Pool:region_rect",[0,.28,.47,.64],regions,true)
		track(a,"Pool:scale",[0,.28,.64,.82,1],[Vector2.ONE,Vector2(1.,1.12),Vector2.ONE,Vector2(1.,1.15),Vector2.ONE])
		track(a,"Crown:position",[0,.25,.65,.88,1],[Vector2(6,88),Vector2(9,38),CROWN+Vector2.UP*9.,CROWN,CROWN])
		track(a,"Crown:rotation",[0,.67,1],[-.31,.1,0.])
	else:
		track(a,"Pool:region_rect",[0,.29,.40,.52],regions,true)
		# Let each painted pose sink towards the height of the next one.
		track(a,"Pool:scale",[0,.16,.287,.29,.398,.40,.518,.52,.58,.77,.84,.92,1.],
			[Vector2.ONE,Vector2(.97,1.14),Vector2(1.03,.82),Vector2(1.,1.12),
			Vector2(1.04,.91),Vector2(1.,1.11),Vector2(1.04,.76),Vector2(1.,1.11),
			Vector2.ONE,Vector2(1.05,.87),Vector2(.99,1.04),Vector2.ONE,Vector2.ONE])
		var fall_times := [0.,.18,.38,.52,.58]
		var release := crest_start + Vector2(4,3)
		var fall := [crest_start,crest_start+Vector2(2,-3),crest_start+Vector2(5,3),crest_start+Vector2(4,1),release]
		for j in range(1,13):
			var u := j/12.
			fall_times.append(.58+.19*u)
			fall.append(Vector2(lerpf(release.x, 5., u), lerpf(release.y, 93., u*u)))
		fall_times.append_array([.805,.84,.88,.92,1.])
		fall.append_array([Vector2(5,81),Vector2(5,78),Vector2(6,81),Vector2(6,88),Vector2(6,88)])
		track(a,"Crown:position",fall_times,fall)
		track(a,"Crown:rotation",[0,.53,.77,.84,.92,1],[0.,.07,-.38,-.16,-.31,-.31])

func make_clip(label: String, duration: float):
	var a := Animation.new()
	a.length = duration
	a.resource_name = label
	var idle := label == "idle"
	var death := label == "die"
	var revive := label == "revive"
	var cast := label == "cast"
	var attack := label == "attack"
	var hurt := label == "hurt"
	var beats := [0.,.2,.4,.65,1.]
	var lean := [0.,0.,0.,0.,0.]
	var arm := [0.,0.,0.,0.,0.]
	var head := [0.,0.,0.,0.,0.]
	var tail := [0.,0.,0.,0.,0.]
	var blink := [0.,0.,0.,0.,0.]
	if idle:
		a.loop_mode = Animation.LOOP_LINEAR
		beats = []
		lean = []
		arm = []
		head = []
		tail = []
		for j in 49:
			var u := j/48.
			var phase := TAU*u
			beats.append(u)
			lean.append(.012*sin(phase))
			arm.append(.077*(sin(phase-.7)+sin(.7)))
			head.append(.061*(cos(phase)-1.))
			tail.append(.095*(sin(phase-1.1)+sin(1.1)))
		track(a,"Head:material:shader_parameter/blink",[0,.655,.678,.691,.713,1],[0.,0.,1.,1.,0.,0.])
	elif attack:
		beats = [0.,.18,.33,.47,.68,.83,1.]
		lean = [0.,-.047,.018,.098,.048,-.012,0.]
		arm = [0.,-1.03,-.65,-.28,.24,.09,0.]
		head = [0.,-.13,-.07,.13,.03,-.04,0.]
		tail = [0.,.16,.09,-.19,-.12,.07,0.]
		blink = [0.,0.,0.,0.,0.,0.,0.]
		animate_lash(a)
	elif hurt:
		beats = [0.,.12,.3,.53,.83,1.]
		lean = [0.,-.069,-.113,-.065,.012,0.]
		head = [0.,-.15,-.32,-.18,.04,0.]
		arm = [0.,.12,.32,.2,-.06,0.]
		tail = [0.,.1,.24,.13,-.06,0.]
		blink = [0.,1.,1.,1.,0.,0.]
		animate_spray(a)
	elif cast:
		arm = [0.,-.24,-.57,-.51,0.]
		head = [0.,.04,.1,.07,0.]
		tail = [0.,-.04,-.11,-.05,0.]
	elif death:
		head = [0.,.38,0.,0.,0.]
		arm = [0.,.46,0.,0.,0.]
		tail = [0.,-.34,0.,0.,0.]
		blink = [0.,1.,1.,1.,1.]
		lean = [0.,.062,0.,0.,0.]
	if not idle:
		track(a,"Head:material:shader_parameter/blink",beats,blink)
	var positions := []
	var crowns := []
	for i in beats.size():
		var theta: float = lean[i]
		# Lean around the floor line. The pools under the feet stay planted.
		positions.append(BASE + visual.scale.y*FLOOR_Y*Vector2(sin(theta),1.-cos(theta)))
		var drift := sin(TAU*beats[i]) if idle else 0.
		var lift := 3.0*(cos(TAU*beats[i]*2.)-1.) if idle else 0.
		crowns.append(CROWN+Vector2(1.7*drift+34.*head[i],lift))
	track(a,".:position",beats,positions)
	track(a,".:skew",beats,lean)
	track(a,"Arm:rotation",beats,arm)
	track(a,"Head:rotation",beats,head)
	track(a,"Tail:rotation",beats,tail)
	track(a,".:material:shader_parameter/pulse",[0,.42,1],[0.,1. if cast or attack else .55 if idle else 0.,0.])
	if not attack: track(a,"Arm/Lash:modulate:a",[0],[0.])
	if not hurt: track(a,"Spray:modulate:a",[0],[0.])
	track(a,"Sigil:modulate:a",[0,.2,.4,.65,1],[0.,.25,1.,.85,0.] if cast else [0.,0.,0.,0.,0.])
	track(a,"Sigil:scale",[0,.4,1],[Vector2.ONE*.08,Vector2.ONE,Vector2.ONE*1.35])
	track(a,"Sigil:rotation",[0,1],[-.64,.84])
	var switches := [0.,.149,.15,1.] if death else [0.,.799,.8,1.]
	var standing := [1.,1.,0.,0.] if death else [0.,0.,1.,1.] if revive else [1.,1.,1.,1.]
	for path in [".:self_modulate:a","Head:modulate:a","Arm:modulate:a","Tail:modulate:a"]:
		track(a,path,switches,standing)
	track(a,"Pool:modulate:a",switches,[0.,0.,1.,1.] if death else [1.,1.,0.,0.] if revive else [0.,0.,0.,0.])
	if death or revive:
		animate_melt(a,revive)
	else:
		track(a,"Crown:position",beats,crowns)
		track(a,"Crown:rotation",beats,head)
	bank.add_animation(label,a)

# The merchant's character slot is near the feet. At the base game's scene
# scale the six poses span about 432–598 px, with a median height of 548 px.
func draw_shop():
	visual.scale = Vector2.ONE * 2.30
	visual.position.y = 36.0 - FLOOR_Y * visual.scale.y
	var unit := 0.48 / visual.scale.y
	var texture := load("res://Scar/images/shop.png") as Texture2D
	var body := Sprite2D.new()
	body.texture = texture
	body.region_enabled = true
	body.region_rect = Rect2(0,150,768,1050)
	body.position.y = FLOOR_Y
	# The floor is at row 1138.5 in the painting, plus a 48 px atlas gutter.
	body.offset.y = body.region_rect.get_center().y - (1138.5 + 48.)
	body.scale = Vector2.ONE * unit
	attach(visual, body, "Thinking")
	draw_pool()
	# Sibling order keeps the ornament on the mud, behind the shop UI.
	var crest := Sprite2D.new()
	crest.texture = texture
	crest.region_enabled = true
	crest.region_rect = Rect2(225,0,225,150)
	crest.scale = body.scale
	crest.position = body.position + (crest.region_rect.get_center() - Vector2(384,1138.5)) * unit
	attach(visual, crest, "Crown")

	# Abandoning a run reuses this actor. Collapse the thinking pose directly
	# into the shared melt sequence, without flashing the combat stance.
	var death := Animation.new()
	death.resource_name = "die"
	death.length = 1.54
	track(death,"Thinking:scale",[0,.15],[body.scale,body.scale*Vector2(1.045,.79)])
	for path in [".:self_modulate:a","Thinking:modulate:a"]:
		track(death,path,[0,.15],[1.,0.],true)
	track(death,"Pool:modulate:a",[0,.15],[0.,1.],true)
	animate_melt(death,false,crest.position)
	bank.add_animation("die",death)

func export_animated(shop: bool) -> bool:
	var path := "res://Scar/shop.tscn" if shop else "res://Scar/battle.tscn"
	bank = AnimationLibrary.new()
	if shop:
		scene = Node2D.new()
		scene.name = "ScarShop"
		visual = Sprite2D.new()
		attach(scene, visual, "Visuals")
		visual.unique_name_in_owner = true
		visual.set_meta("scar_shop", true)
		draw_shop()
	else:
		scene = load("res://tools/battle_base.tscn").instantiate()
		visual = scene.get_node("Visuals")
		draw_rig()
		for spec in [["die",1.54],["idle",3.7],["attack",0.49],["cast",0.56],["revive",0.72],["hurt",0.36]]:
			make_clip(spec[0],spec[1])
	visual.set_meta("scar_defeat", true)
	var player := AnimationPlayer.new()
	attach(visual,player,"AnimationPlayer")
	player.add_animation_library("",bank)
	if not shop:
		player.autoplay = "idle"
		for name in ["attack","cast","hurt","revive"]: player.animation_set_next(name,"idle")
	var packed := PackedScene.new()
	var ok := packed.pack(scene) == OK and ResourceSaver.save(packed,path) == OK
	# Godot 4.6 serializes library names as individual properties. Keep
	# the dictionary syntax for game builds that use the 4.5 loader.
	if ok:
		var text := FileAccess.get_file_as_string(path)
		var library := RegEx.new()
		library.compile("(?m)^libraries/ = (SubResource\\(.*\\))$")
		text = library.sub(text, 'libraries = {&"": $1}', true)
		var output := FileAccess.open(path, FileAccess.WRITE)
		ok = output != null and output.store_string(text)
		if output != null: output.close()
	scene.free()
	return ok

func _initialize():
	var ok := export_camp() and export_animated(false) and export_animated(true)
	if ok: print("[Scar] Battle scene exported with 6 animations and shop defeat")
	else: push_error("Cannot export Scar poses")
	quit(0 if ok else 1)
