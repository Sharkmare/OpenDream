// fcopy() from a missing source returns 0 and leaves an empty destination
/proc/RunTest()
	var/dst = "fcopy_missing_source.txt"
	text2file("hello", dst)
	ASSERT(fcopy("fcopy_no_such_file.txt", dst) == 0)
	ASSERT(fexists(dst))
	ASSERT(length(file(dst)) == 0)
	ASSERT(md5(file(dst)) == "d41d8cd98f00b204e9800998ecf8427e")
	fdel(dst)

	ASSERT(fcopy(file("fcopy_no_such_file.txt"), dst) == 0)
	ASSERT(fexists(dst))
	fdel(dst)
