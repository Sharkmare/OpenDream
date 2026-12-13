// A movable's contents keep arrival order, and a movable with no loc has no position
/obj/contents_box

/datum/unit_test/movable_contents/RunTest()
	var/turf/box_turf = locate(2, 2, 1)
	var/obj/contents_box/box = new(box_turf)
	var/obj/first = new(box)
	var/obj/second = new(box)
	var/obj/inner = new(first)
	ASSERT(length(box.contents) == 2)
	ASSERT(box.contents[1] == first && box.contents[2] == second)
	ASSERT(box.contents.Find(second) == 2)
	ASSERT(inner in first.contents)
	first.loc = null
	ASSERT(first.x == 0 && first.y == 0 && first.z == 0)
	ASSERT(length(box.contents) == 1 && box.contents[1] == second)
	first.loc = box
	ASSERT(box.contents[1] == second && box.contents[2] == first)
	var/obj/loose = new
	ASSERT(loose.x == 0 && loose.y == 0 && loose.z == 0)
	del(box)
