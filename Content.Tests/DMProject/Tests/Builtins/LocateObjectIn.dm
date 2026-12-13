// locate(object) in a list searches by the object's type, whether or not the object itself is there
/datum/thing
/datum/thing/sub
/datum/unrelated

/proc/RunTest()
	var/datum/thing/sub/held = new
	var/datum/thing/absent = new
	var/datum/unrelated/stranger = new
	var/list/things = list(1, "a", held)
	ASSERT((locate(held) in things) == held)
	ASSERT((locate(absent) in things) == held)
	ASSERT(isnull(locate(stranger) in things))
	ASSERT(isnull(locate(new /datum/thing/sub) in list(absent)))
	ASSERT((locate(1) in things) == 1)
	ASSERT(isnull(locate(2) in things))
	ASSERT(isnull(locate(absent) in world))
