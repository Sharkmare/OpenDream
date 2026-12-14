/client/verb/automation_echo(message as text)
	set name = "automation-echo"
	src << "echo: [message]"

/client/verb/automation_key_down()
	set name = "automation-key-down"
	src << "automation key down"

/client/verb/automation_key_up()
	set name = "automation-key-up"
	src << "automation key up"

/client/verb/automation_count(count as num, words as text)
	set name = "automation-count"
	src << "count [count]: [words]"
