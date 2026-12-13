/obj/bounds_test
/obj/bounds_test/tall
	bound_height = 64
/obj/bounds_test/square
	bound_width = 64
	bound_height = 64
/obj/bounds_test/shifted
	bound_x = 32
/mob/bounds_holder

/proc/bounds_test_coords(list/turfs)
	var/list/parts = list()
	for(var/turf/T in turfs)
		parts += "[T.x],[T.y]"
	return jointext(parts, " ")

/datum/unit_test/movable_tile_bounds/RunTest()
	var/obj/bounds_test/tall/tall = new(locate(1, 1, 3))
	ASSERT(tall.bound_height == 64)
	ASSERT(tall.bound_width == world.icon_size)
	ASSERT(bounds_test_coords(tall.locs) == "1,1 1,2")

	var/turf/above = locate(1, 2, 3)
	ASSERT(tall in above)
	ASSERT(tall in above.contents)
	ASSERT(length(above.contents) == 1)
	var/found = 0
	for(var/obj/bounds_test/O in above)
		found++
	ASSERT(found == 1)

	var/obj/bounds_test/own = new(above)
	ASSERT(above.contents[1] == own)
	ASSERT(above.contents[2] == tall)

	var/obj/bounds_test/square/square = new(locate(3, 3, 3))
	ASSERT(bounds_test_coords(square.locs) == "3,3 4,3 3,4 4,4")

	var/obj/bounds_test/shifted/shifted = new(locate(1, 4, 3))
	ASSERT(bounds_test_coords(shifted.locs) == "2,4")
	ASSERT(shifted in locate(1, 4, 3))
	ASSERT(shifted in locate(2, 4, 3))

	var/obj/bounds_test/edge = new(locate(world.maxx, 1, 3))
	edge.bound_width = 64
	ASSERT(bounds_test_coords(edge.locs) == "[world.maxx],1")

	tall.loc = locate(2, 1, 3)
	ASSERT(!(tall in above))
	ASSERT(tall in locate(2, 2, 3))
	tall.bound_height = 70
	ASSERT(bounds_test_coords(tall.locs) == "2,1 2,2 2,3")
	tall.bound_height = 16
	ASSERT(bounds_test_coords(tall.locs) == "2,1")
	ASSERT(!(tall in locate(2, 2, 3)))

	var/mob/bounds_holder/holder = new(locate(5, 5, 3))
	square.loc = holder
	ASSERT(length(square.locs) == 1)
	ASSERT(square.locs[1] == holder)
	ASSERT(!(square in locate(4, 4, 3)))
	square.loc = null
	ASSERT(length(square.locs) == 0)

	for(var/atom/movable/placed in list(tall, own, square, shifted, edge, holder))
		del(placed)
	ASSERT(length(above.contents) == 0)
	var/turf/shifted_cover = locate(2, 4, 3)
	ASSERT(length(shifted_cover.contents) == 0)
