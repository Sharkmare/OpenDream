// Map objects with the same var edits may share a definition, but each keeps its own edited list
/obj/map_edit
	var/flavor = 1

/obj/map_edit/listed
	var/list/contents_list

/datum/unit_test/map_var_edits/RunTest()
	var/edited_count = 0
	var/list/listed_objects = list()
	for(var/obj/map_edit/edited in world)
		if(istype(edited, /obj/map_edit/listed))
			listed_objects += edited
			continue

		ASSERT(edited.flavor == 2)
		ASSERT(edited.name == "edited")
		edited_count++

	ASSERT(edited_count == 3)
	ASSERT(length(listed_objects) == 2)
	var/obj/map_edit/listed/first = listed_objects[1]
	var/obj/map_edit/listed/second = listed_objects[2]
	ASSERT(length(first.contents_list) == 2)
	ASSERT(first.contents_list != second.contents_list)
	first.contents_list += 3
	ASSERT(length(second.contents_list) == 2)
	first.flavor = 5
	for(var/obj/map_edit/other in world)
		if(other != first && !istype(other, /obj/map_edit/listed))
			ASSERT(other.flavor == 2)
