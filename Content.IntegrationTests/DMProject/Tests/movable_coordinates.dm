// A movable has x, y and z only on a turf, and setting one off a turf counts the others as 1
/area/coordinates_probe

/datum/unit_test/movable_coordinates/RunTest()
	var/turf/start = locate(4, 2, 1)
	var/obj/box = new(start)
	var/obj/inside = new(box)
	var/obj/deeper = new(inside)
	var/mob/holder = new(start)
	var/obj/carried = new(holder)
	var/obj/in_area = new(new /area/coordinates_probe)
	var/obj/loose = new
	ASSERT(box.x == 4 && box.y == 2 && box.z == 1)
	ASSERT(inside.x == 0 && inside.y == 0 && inside.z == 0)
	ASSERT(deeper.x == 0 && deeper.y == 0 && deeper.z == 0)
	ASSERT(holder.x == 4 && carried.x == 0 && carried.z == 0)
	ASSERT(in_area.x == 0 && in_area.y == 0 && in_area.z == 0)
	ASSERT(loose.x == 0 && loose.y == 0 && loose.z == 0)

	inside.x = 3
	ASSERT(inside.loc == locate(3, 1, 1))
	loose.y = 2
	ASSERT(loose.loc == locate(1, 2, 1))
	box.y = 4
	ASSERT(box.loc == locate(4, 4, 1))
	box.x = 99
	ASSERT(isnull(box.loc))
	holder.y = 0
	ASSERT(isnull(holder.loc))
	carried.z = 9
	ASSERT(isnull(carried.loc))

	for (var/atom/movable/made in list(box, inside, deeper, holder, carried, in_area, loose))
		del(made)
