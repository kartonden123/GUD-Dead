extends Node
## Global touch input state. Filled by Hud, read by Player.
## One-shot flags (jump/crouch/reload/nade) are set true on press and
## cleared by the consumer.

var move := Vector2.ZERO
var look_delta := Vector2.ZERO
var fire := false
var ads := false
var sprint := false
var jump := false
var crouch := false
var reload := false
var nade := false
var enabled := true


func consume(flag: String) -> bool:
	var v: bool = get(flag)
	set(flag, false)
	return v
