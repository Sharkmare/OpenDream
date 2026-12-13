// Image and mutable_appearance vars, lists and animate read back what was set
/datum/unit_test/image_appearances/RunTest()
	var/image/first = image(icon_state = "one", layer = 5)
	var/image/second = image(icon_state = "one", layer = 5)
	ASSERT(first.icon_state == "one" && first.layer == 5)
	second.icon_state = "two"
	ASSERT(first.icon_state == "one" && second.icon_state == "two")
	ASSERT(length(first.overlays) == 0)
	first.overlays += second
	ASSERT(length(first.overlays) == 1)
	ASSERT(length(second.overlays) == 0)

	animate(first, alpha = 50, time = 0)
	ASSERT(first.alpha == 50)

	var/mutable_appearance/look = new
	look.icon_state = "three"
	look.alpha = 128
	ASSERT(look.icon_state == "three" && look.alpha == 128)
	var/mutable_appearance/copy = new(look)
	ASSERT(copy.icon_state == "three" && copy.alpha == 128)
	copy.alpha = 64
	ASSERT(look.alpha == 128 && copy.alpha == 64)
	look.overlays += first
	ASSERT(length(look.overlays) == 1)
	ASSERT(length(copy.overlays) == 0)

	var/image/from_look = image(look)
	ASSERT(from_look.icon_state == "three" && from_look.alpha == 128)
