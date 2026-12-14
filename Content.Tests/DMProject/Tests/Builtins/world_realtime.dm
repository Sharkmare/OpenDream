// world.realtime counts deciseconds since 2000-01-01 UTC, so it reaches the current year
/proc/RunTest()
	ASSERT(world.realtime > 7.8e9)
	ASSERT(text2num(time2text(world.realtime, "YYYY", 0)) >= 2025)
