// C# lookups over a turf's movables must agree with its contents list
/obj/contents_probe

/datum/unit_test/turf_contents_lookups/RunTest()
	var/turf/probed_turf = locate(3, 3, 2)
	var/obj/contents_probe/probe = new(probed_turf)
	ASSERT(probe in range(0, probed_turf))
	ASSERT(probe in orange(1, locate(4, 3, 2)))
	var/area/probed_area = probed_turf.loc
	ASSERT(probe in probed_area.contents)
	var/found_by_index = FALSE
	for(var/index in 1 to length(probed_area.contents))
		if(probed_area.contents[index] == probe)
			found_by_index = TRUE
	ASSERT(found_by_index)
	ASSERT(length(probed_turf.contents) == 1)
	ASSERT(probed_turf.contents[1] == probe)
	del(probe)
	ASSERT(length(probed_turf.contents) == 0)
