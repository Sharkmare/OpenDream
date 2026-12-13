// in, for-in and locate on a turf or movable see its contents in arrival order
/obj/contents_probe
/obj/contents_probe/special

/datum/unit_test/atom_contents_ops/RunTest()
	probe_contents_ops(locate(4, 3, 1))

/proc/probe_contents_ops(turf/probe_turf)
	var/obj/contents_probe/first = new(probe_turf)
	var/obj/contents_probe/special/second = new(probe_turf)
	var/obj/inside = new(first)
	var/obj/elsewhere = new

	var/list/seen = list()
	for (var/atom/movable/thing in probe_turf)
		seen += thing
	ASSERT(seen.len == 2 && seen[1] == first && seen[2] == second)
	seen = list()
	for (var/obj/contents_probe/special/thing in probe_turf)
		seen += thing
	ASSERT(seen.len == 1 && seen[1] == second)

	ASSERT(first in probe_turf)
	ASSERT(!(inside in probe_turf))
	ASSERT(!(elsewhere in probe_turf))
	ASSERT(!(probe_turf in probe_turf))
	ASSERT((locate(/obj/contents_probe) in probe_turf) == first)
	ASSERT((locate(/obj/contents_probe/special) in probe_turf) == second)
	ASSERT((locate("\ref[second]") in probe_turf) == second)
	ASSERT((locate(elsewhere) in probe_turf) == first)
	ASSERT((locate(second) in probe_turf) == second)
	ASSERT((locate(second) in first) == null)
	ASSERT((locate(elsewhere) in first) == inside)
	ASSERT(isnull(locate("\ref[inside]") in probe_turf))

	ASSERT(inside in first)
	ASSERT(!(second in first))
	ASSERT((locate(/obj) in first) == inside)
	ASSERT(isnull(locate(/obj/contents_probe) in first))
	seen = list()
	for (var/obj/thing in first)
		seen += thing
	ASSERT(seen.len == 1 && seen[1] == inside)

	del(first)
	del(second)
	del(elsewhere)
