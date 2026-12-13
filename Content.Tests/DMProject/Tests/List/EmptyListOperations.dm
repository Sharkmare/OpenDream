// Every list operation must work on a list that has never stored a value
/proc/RunTest()
	var/list/empty = list()
	ASSERT(length(empty) == 0)
	empty -= 1
	ASSERT(empty.Find(1) == 0)
	empty.Cut()
	ASSERT(length(empty.Copy()) == 0)
	ASSERT(length(empty | list()) == 0)
	ASSERT(json_encode(empty) == "\[]")
	for(var/item in empty)
		CRASH("an empty list has no items")

	var/index_error = FALSE
	try
		ASSERT(isnull(empty[1]))
	catch
		index_error = TRUE
	ASSERT(index_error)

	var/list/grown = new /list()
	grown.len = 3
	ASSERT(length(grown) == 3)
	ASSERT(isnull(grown[2]))
	grown[2] = "middle"
	ASSERT(grown[2] == "middle")

	var/list/inserted = list()
	inserted.Insert(1, "first")
	ASSERT(inserted[1] == "first")

	var/list/assoc = list()
	assoc["key"] = "value"
	ASSERT(assoc["key"] == "value")
	ASSERT(length(assoc) == 1)

	var/list/appended = list()
	appended += "added"
	ASSERT(appended.Find("added") == 1)
	appended -= "added"
	ASSERT(length(appended) == 0)
	appended += "again"
	ASSERT(appended[1] == "again")

	var/list/sized = new /list(3)
	ASSERT(length(sized) == 3)
