// A filter is not an instance of any type, though /dm_filter is a subtype of /datum
/proc/RunTest()
	var/F = filter(type="angular_blur", x=1, y=1, size=1)
	ASSERT(!istype(F, /datum))
	ASSERT(!istype(F, /dm_filter))
	var/dm_filter/typed = F
	ASSERT(!istype(typed))
	ASSERT(isnull(astype(F, /datum)))
	ASSERT(ispath(/dm_filter, /datum))
