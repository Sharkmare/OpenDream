// savefile.dir.Find() returns the index of a directory name, or 0
/proc/RunTest()
	var/path = "dir_find_test.sav"
	fdel(path)
	var/savefile/S = new(path)
	S["beta"] << 1
	S["alpha"] << 2
	S.dir.Add("gamma")

	for(var/name in list("alpha", "beta", "gamma"))
		var/index = S.dir.Find(name)
		ASSERT(index >= 1 && index <= length(S.dir))
		ASSERT(S.dir[index] == name)
		ASSERT(S.dir.Find(name, index + 1) == 0)

	ASSERT(S.dir.Find("missing") == 0)
	ASSERT(S.dir.Find(5) == 0)
	ASSERT(S.dir.Find(null) == 0)
	del(S)
	fdel(path)
