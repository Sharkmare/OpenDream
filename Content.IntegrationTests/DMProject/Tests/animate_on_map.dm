// Reading transform back after animate() must see the animated value when the object is on the map
/datum/unit_test/animate_on_map/RunTest()
	var/obj/animated = new(locate(2, 2, 1))
	var/matrix/turned = matrix()
	turned.Turn(180)
	animate(animated, transform = turned, time = 1)
	ASSERT(abs(animated.transform.a + 1) < 0.0005)
	ASSERT(abs(animated.transform.e + 1) < 0.0005)
	del(animated)
