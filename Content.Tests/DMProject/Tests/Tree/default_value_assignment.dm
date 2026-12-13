/datum/default_value_assignment
	var/number = 5
	var/text = "five"
	var/zero = 0
	var/nothing = null
	var/path = /datum/default_value_assignment

/datum/default_value_assignment/child
	number = 7

/proc/RunTest()
	var/datum/default_value_assignment/child/first = new
	var/datum/default_value_assignment/child/second = new
	first.number = 7
	first.text = "five"
	first.zero = 0
	first.nothing = null
	first.path = /datum/default_value_assignment
	ASSERT(first.number == 7)
	ASSERT(first.text == "five")
	ASSERT(first.zero == 0)
	ASSERT(isnull(first.nothing))
	ASSERT(first.path == /datum/default_value_assignment)
	first.number = 8
	ASSERT(first.number == 8)
	first.number = 7
	ASSERT(first.number == 7)
	first.vars["text"] = "six"
	first.vars["text"] = "five"
	ASSERT(first.text == "five")
	first.zero = -0
	ASSERT(first.zero == 0)
	first.nothing = 1
	first.nothing = null
	ASSERT(isnull(first.nothing))
	ASSERT(first.vars["nothing"] == null)
	ASSERT(initial(first.number) == 7)
	second.number = 9
	ASSERT(first.number == 7)
	ASSERT(second.number == 9)
	var/datum/default_value_assignment/parent = new
	parent.number = 7
	ASSERT(parent.number == 7)
	ASSERT(initial(parent.number) == 5)
