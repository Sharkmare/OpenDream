/datum/thing

/proc/RunTest()
	var/nothing = null
	ASSERT(ispath(/datum/thing))
	ASSERT(ispath(/datum/thing, /datum))
	ASSERT(!ispath(/datum, /datum/thing))
	ASSERT(!ispath(/datum/thing, null))
	ASSERT(!ispath(/datum/thing, nothing))
	ASSERT(!ispath(/datum/thing, text2path("/datum/missing")))
	ASSERT(!ispath(/datum/thing, "/datum"))
	ASSERT(!ispath(/datum/thing, 0))
	ASSERT(!ispath(5, null))
